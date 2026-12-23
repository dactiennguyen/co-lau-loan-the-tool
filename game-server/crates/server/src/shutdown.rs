//! Dừng server có trật tự và trông các việc nền (README.md, mục "Dừng server").
//!
//! `net::serve` dừng khi [`Shutdown::stop`] được gọi (tín hiệu SIGINT / SIGTERM ở `crates/bin`, hay một việc nền chết):
//! thôi nhận kết nối, mọi kết nối nhận gói Kicked "server bảo trì" rồi tự rời game như khi bị đẩy ra (`leave_game`: vị
//! trí, phút online, giờ tự động, rời trận, dòng lịch sử đăng nhập), chờ chúng xong tối đa [`CONNECTIONS_WAIT`], ghi
//! phần sổ sứ quân chỉ có trong bộ nhớ, gửi nốt thư quà boss đang chờ trong bộ nhớ và chờ các việc gửi dở
//! ([`Shutdown::job`]) tối đa [`FLUSH_WAIT`], rồi ghi nốt hàng đợi lịch sử (thêm tối đa [`FLUSH_WAIT`]).
//!
//! Việc nền chạy suốt đời server nằm trong [`Supervisor`]: việc nào panic hay tự thoát thì `serve` ghi `error!` có tên
//! việc và câu panic, rồi dừng server đúng như trên với [`Stop::TaskEnded`]; `crates/bin` thoát mã khác 0 để Docker
//! (`restart: unless-stopped`) chạy lại cả server, thay vì chạy tiếp mà thiếu việc đó mãi.

use std::collections::HashMap;
use std::future::Future;
use std::sync::atomic::{AtomicUsize, Ordering};
use std::sync::Arc;
use std::time::Duration;

use tokio::sync::{watch, Notify};
use tokio::task::{Id, JoinError, JoinSet};

/// Chờ mọi kết nối rời game (lưu vị trí, phút online…) tối đa chừng này sau khi báo dừng; quá thì đi tiếp, kết nối còn
/// lại mất phần chưa lưu như khi server bị tắt ngang.
pub const CONNECTIONS_WAIT: Duration = Duration::from_secs(15);

/// Hạn của bước ghi sổ sứ quân và gửi nốt thư quà, rồi của bước ghi nốt hàng đợi lịch sử (mỗi bước chừng này). Hai bước
/// cùng `CONNECTIONS_WAIT` phải nhỏ hơn `stop_grace_period` của Docker (docker-compose.yml: 45 giây), không thì Docker
/// gửi SIGKILL giữa chừng.
pub const FLUSH_WAIT: Duration = Duration::from_secs(10);

/// Hạn ghi gói Kicked "server bảo trì" lúc dừng, thay cho `WRITE_TIMEOUT` (10 giây) của mọi gói khác: client không đọc
/// (mạng treo, app ở nền) không được ăn gần hết `CONNECTIONS_WAIT` trước khi kết nối đó kịp lưu (`leave_game` chạy sau
/// gói này).
pub const KICK_WRITE: Duration = Duration::from_secs(2);

// Sau gói Kicked, mỗi kết nối còn phần lớn `CONNECTIONS_WAIT` để rời game.
const _: () = assert!(KICK_WRITE.as_secs() * 4 <= CONNECTIONS_WAIT.as_secs());

/// Vì sao server dừng.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Stop {
    /// Người vận hành dừng (SIGINT, SIGTERM), hay test gọi [`Shutdown::stop`].
    Asked,
    /// Một việc nền chạy suốt đời server kết thúc ngoài ý muốn (panic, tự thoát), hay không nhận được kết nối nữa.
    TaskEnded { task: String, why: String },
}

impl std::fmt::Display for Stop {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        match self {
            Stop::Asked => f.write_str("được yêu cầu dừng"),
            Stop::TaskEnded { task, why } => write!(f, "việc nền \"{task}\" đã dừng ({why})"),
        }
    }
}

/// Đếm việc đang chạy (kết nối, việc gửi thư) để lúc dừng chờ được tới khi không còn việc nào.
#[derive(Debug, Default)]
struct Tracker {
    running: AtomicUsize,
    idle: Notify,
}

impl Tracker {
    fn enter(self: &Arc<Self>) -> Busy {
        self.running.fetch_add(1, Ordering::SeqCst);
        Busy(self.clone())
    }

    fn count(&self) -> usize {
        self.running.load(Ordering::SeqCst)
    }

    /// Chờ tới khi không còn việc nào.
    async fn wait(&self) {
        loop {
            let idle = self.idle.notified();
            tokio::pin!(idle);
            // Đăng ký trước khi đọc số đếm: việc cuối xong ngay sau lần đọc vẫn đánh thức được.
            idle.as_mut().enable();
            if self.count() == 0 {
                return;
            }
            idle.await;
        }
    }
}

/// Một việc đang chạy; bỏ đi (kể cả khi task panic) là việc đó xong.
#[derive(Debug)]
pub struct Busy(Arc<Tracker>);

impl Drop for Busy {
    fn drop(&mut self) {
        if self.0.running.fetch_sub(1, Ordering::SeqCst) == 1 {
            self.0.idle.notify_waiters();
        }
    }
}

/// Công tắc dừng của server (`Shared::shutdown`).
#[derive(Debug)]
pub struct Shutdown {
    stop: watch::Sender<Option<Stop>>,
    conns: Arc<Tracker>,
    jobs: Arc<Tracker>,
}

impl Default for Shutdown {
    fn default() -> Self {
        Shutdown {
            stop: watch::channel(None).0,
            conns: Arc::default(),
            jobs: Arc::default(),
        }
    }
}

impl Shutdown {
    /// Bắt đầu dừng server vì `why`. Lần gọi đầu thắng; `false` khi server đã đang dừng (lý do cũ giữ nguyên).
    pub fn stop(&self, why: Stop) -> bool {
        self.stop.send_if_modified(|v| {
            if v.is_some() {
                return false;
            }
            *v = Some(why);
            true
        })
    }

    /// Lý do dừng; `None` khi server đang chạy bình thường.
    pub fn stopping(&self) -> Option<Stop> {
        self.stop.borrow().clone()
    }

    /// Chờ tới khi server bắt đầu dừng; trả lý do.
    pub async fn stopped(&self) -> Stop {
        let mut rx = self.stop.subscribe();
        let seen = rx.wait_for(Option::is_some).await;
        match seen {
            Ok(v) => v.clone().unwrap_or(Stop::Asked),
            // Không xảy ra: `self` giữ đầu gửi.
            Err(_) => Stop::Asked,
        }
    }

    /// Một kết nối đang mở (`net::serve` giữ tới khi task của kết nối xong).
    pub(crate) fn connection(&self) -> Busy {
        self.conns.enter()
    }

    /// Một việc nền ngắn phải xong trước khi tắt (gửi thư quà, ghi lịch sử phiên boss): giữ tới khi việc xong.
    pub(crate) fn job(&self) -> Busy {
        self.jobs.enter()
    }

    /// Số kết nối đang mở.
    pub fn connections(&self) -> usize {
        self.conns.count()
    }

    /// Số việc nền ngắn đang chạy.
    pub fn jobs(&self) -> usize {
        self.jobs.count()
    }

    /// Chờ mọi kết nối xong, tối đa `limit`; trả số kết nối còn lại (0 là xong hết).
    pub(crate) async fn connections_done(&self, limit: Duration) -> usize {
        let _ = tokio::time::timeout(limit, self.conns.wait()).await;
        self.conns.count()
    }

    /// Chờ tới khi không còn việc nền ngắn nào đang chạy (người gọi đặt hạn giờ).
    pub(crate) async fn jobs_idle(&self) {
        self.jobs.wait().await
    }
}

/// Một việc nền chạy suốt đời server hay chỉ chạy một lần lúc khởi động.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum Life {
    /// Không bao giờ được kết thúc: kết thúc (panic hay tự thoát) là lỗi, server dừng.
    Forever,
    /// Chạy xong thì thôi (hoàn tiền khiêu chiến dở dang lúc khởi động); panic thì chỉ ghi log.
    Once,
}

/// Một việc nền chạy suốt đời server đã kết thúc ngoài ý muốn.
#[derive(Debug, Clone, PartialEq, Eq)]
pub(crate) struct Ended {
    pub(crate) task: &'static str,
    pub(crate) why: String,
}

/// Giữ mọi việc nền `serve` khởi động, kèm tên. Bỏ đi thì huỷ mọi việc còn chạy.
#[derive(Default)]
pub(crate) struct Supervisor {
    set: JoinSet<()>,
    names: HashMap<Id, (&'static str, Life)>,
}

impl Supervisor {
    /// Việc chạy suốt đời server.
    pub(crate) fn forever<F>(&mut self, name: &'static str, task: F)
    where
        F: Future<Output = ()> + Send + 'static,
    {
        let id = self.set.spawn(task).id();
        self.names.insert(id, (name, Life::Forever));
    }

    /// Việc chạy một lần lúc khởi động.
    pub(crate) fn once<F>(&mut self, name: &'static str, task: F)
    where
        F: Future<Output = ()> + Send + 'static,
    {
        let id = self.set.spawn(task).id();
        self.names.insert(id, (name, Life::Once));
    }

    /// Việc kế tiếp kết thúc: tên, loại, và câu lỗi (`None`: tự chạy xong). `None` khi không còn việc nào.
    async fn next(&mut self) -> Option<(&'static str, Life, Option<String>)> {
        let (id, why) = match self.set.join_next_with_id().await? {
            Ok((id, ())) => (id, None),
            Err(e) => (e.id(), Some(reason(e))),
        };
        let (name, life) = self.names.remove(&id).unwrap_or(("?", Life::Once));
        Some((name, life, why))
    }

    /// Chờ tới khi một việc chạy suốt đời server kết thúc (panic hay tự thoát). Việc chạy một lần xong thì bỏ qua, panic
    /// thì ghi log. Không còn việc chạy suốt nào thì chờ mãi.
    pub(crate) async fn ended(&mut self) -> Ended {
        loop {
            match self.next().await {
                None => return std::future::pending().await,
                Some((name, Life::Once, None)) => {
                    tracing::debug!("việc lúc khởi động \"{name}\" xong")
                }
                Some((name, Life::Once, Some(why))) => {
                    tracing::error!("việc lúc khởi động \"{name}\" hỏng: {why}")
                }
                Some((task, Life::Forever, why)) => {
                    let why = why.unwrap_or_else(|| "tự kết thúc".to_string());
                    return Ended { task, why };
                }
            }
        }
    }

    /// Chờ việc `name` kết thúc, tối đa `limit` (lúc tắt: task ghi lịch sử ghi nốt hàng đợi rồi tự dừng). `false` khi hết
    /// giờ. Việc khác kết thúc trong lúc chờ chỉ ghi log.
    pub(crate) async fn finished(&mut self, name: &str, limit: Duration) -> bool {
        if !self.names.values().any(|(n, _)| *n == name) {
            return true;
        }
        let wait = async {
            while let Some((n, _, why)) = self.next().await {
                if let Some(why) = &why {
                    tracing::error!("việc nền \"{n}\" hỏng lúc server đang dừng: {why}");
                }
                if n == name {
                    return;
                }
            }
        };
        tokio::time::timeout(limit, wait).await.is_ok()
    }
}

/// Câu lỗi của một task kết thúc bằng lỗi: câu panic, hay "bị huỷ".
fn reason(e: JoinError) -> String {
    if !e.is_panic() {
        return "bị huỷ".to_string();
    }
    let panic = e.into_panic();
    let text = panic
        .downcast_ref::<&'static str>()
        .map(|s| s.to_string())
        .or_else(|| panic.downcast_ref::<String>().cloned())
        .unwrap_or_else(|| "không rõ".to_string());
    format!("panic: {text}")
}

#[cfg(test)]
mod tests {
    use super::*;

    const SOON: Duration = Duration::from_secs(30);

    /// Việc nền panic: `ended` trả tên việc và câu panic; việc chạy một lần xong hay panic không tính.
    #[tokio::test]
    async fn a_panicking_task_is_reported_by_name() {
        let mut tasks = Supervisor::default();
        tasks.once("một lần", async {});
        tasks.once("một lần hỏng", async { panic!("không sao") });
        tasks.forever("chạy mãi", std::future::pending());
        let (go, wait) = tokio::sync::oneshot::channel::<()>();
        tasks.forever("ghi lịch sử", async move {
            let _ = wait.await;
            panic!("hàng đợi hỏng {}", 7);
        });
        assert!(
            tokio::time::timeout(Duration::from_millis(50), tasks.ended())
                .await
                .is_err(),
            "chưa việc chạy suốt nào kết thúc"
        );
        go.send(()).unwrap();
        let ended = tokio::time::timeout(SOON, tasks.ended()).await.unwrap();
        assert_eq!(
            ended,
            Ended {
                task: "ghi lịch sử",
                why: "panic: hàng đợi hỏng 7".into()
            }
        );
    }

    /// Việc chạy suốt đời server tự thoát (không panic) cũng là hỏng.
    #[tokio::test]
    async fn a_task_that_returns_early_is_reported() {
        let mut tasks = Supervisor::default();
        tasks.forever("đồng hồ boss", async {});
        let ended = tokio::time::timeout(SOON, tasks.ended()).await.unwrap();
        assert_eq!(ended.task, "đồng hồ boss");
        assert_eq!(ended.why, "tự kết thúc");
    }

    /// Bỏ `Supervisor` thì mọi việc còn chạy bị huỷ.
    #[tokio::test]
    async fn dropping_the_supervisor_cancels_its_tasks() {
        let alive = Arc::new(());
        let held = alive.clone();
        let mut tasks = Supervisor::default();
        tasks.forever("chạy mãi", async move {
            let _held = held;
            std::future::pending::<()>().await
        });
        tokio::task::yield_now().await;
        drop(tasks);
        tokio::time::timeout(SOON, async {
            while Arc::strong_count(&alive) > 1 {
                tokio::task::yield_now().await;
            }
        })
        .await
        .unwrap();
    }

    /// `finished` chờ đúng việc được hỏi và báo hết giờ khi việc đó không dừng.
    #[tokio::test]
    async fn finished_waits_for_the_named_task() {
        let mut tasks = Supervisor::default();
        let (go, wait) = tokio::sync::oneshot::channel::<()>();
        tasks.forever("lịch sử", async move {
            let _ = wait.await;
        });
        tasks.forever("khác", std::future::pending());
        assert!(!tasks.finished("lịch sử", Duration::from_millis(20)).await);
        go.send(()).unwrap();
        assert!(tasks.finished("lịch sử", SOON).await);
        assert!(tasks.finished("không có", SOON).await);
    }

    /// Lý do dừng đầu tiên được giữ; `stopped` trả ngay cho người hỏi sau.
    #[tokio::test]
    async fn the_first_stop_reason_wins() {
        let s = Shutdown::default();
        assert_eq!(s.stopping(), None);
        let died = Stop::TaskEnded {
            task: "ghi lịch sử".into(),
            why: "panic: hỏng".into(),
        };
        assert!(s.stop(died.clone()));
        assert!(!s.stop(Stop::Asked));
        assert_eq!(s.stopping(), Some(died.clone()));
        assert_eq!(s.stopped().await, died);
    }

    /// Chờ kết nối: xong ngay khi việc cuối bỏ dấu, hết giờ thì trả số còn lại.
    #[tokio::test]
    async fn waiting_ends_when_the_last_busy_mark_drops() {
        let s = Arc::new(Shutdown::default());
        assert_eq!(s.connections_done(SOON).await, 0);
        let (a, b) = (s.connection(), s.connection());
        assert_eq!(s.connections(), 2);
        assert_eq!(s.connections_done(Duration::from_millis(20)).await, 2);
        let waiter = {
            let s = s.clone();
            tokio::spawn(async move { s.connections_done(SOON).await })
        };
        drop(a);
        drop(b);
        assert_eq!(waiter.await.unwrap(), 0);
        let job = s.job();
        assert_eq!(s.jobs(), 1);
        assert!(
            tokio::time::timeout(Duration::from_millis(20), s.jobs_idle())
                .await
                .is_err()
        );
        drop(job);
        tokio::time::timeout(SOON, s.jobs_idle()).await.unwrap();
        assert_eq!(s.jobs(), 0);
    }
}
