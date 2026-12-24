//! Nhận kết nối TCP, task đọc gói, ghi gói có hạn giờ (README.md, mục "Giao thức").

use std::sync::atomic::AtomicBool;

use tokio::net::TcpListener;
use tokio::sync::mpsc;

use game_protocol::{read_frame, write_frame};

use game_core::action::ProtocolError;

use crate::prelude::*;
use crate::shutdown::{Stop, Supervisor, CONNECTIONS_WAIT, FLUSH_WAIT};

/// Chạy server trên `listener` tới khi được dừng (`Shared::shutdown`, hay một việc nền chết): thôi nhận kết nối, cho
/// mọi kết nối rời game, gửi nốt thư quà đang chờ, ghi nốt lịch sử (`shutdown.rs`), rồi trả lý do dừng.
pub async fn serve(listener: TcpListener, shared: Shared) -> std::io::Result<Stop> {
    // Sổ sứ quân phải nạp đủ trước khi nhận lệnh (mã sứ quân mới tính từ sổ).
    crate::handlers::clan::load(&shared)
        .await
        .map_err(|e| std::io::Error::other(format!("không nạp được sứ quân: {e:?}")))?;
    let mut tasks = start_tasks(&shared);
    let stop = loop {
        tokio::select! {
            biased;
            stop = shared.shutdown.stopped() => break stop,
            ended = tasks.ended() => {
                tracing::error!(
                    "việc nền \"{}\" đã dừng ({}): dừng server để được chạy lại",
                    ended.task,
                    ended.why
                );
                break stop_for(&shared, ended.task, ended.why);
            }
            got = listener.accept() => match got {
                Ok((stream, peer)) => connect(&shared, stream, peer),
                Err(e) => {
                    tracing::error!("lỗi nhận kết nối: {e}: dừng server để được chạy lại");
                    break stop_for(&shared, ACCEPT, e.to_string());
                }
            },
        }
    };
    // Thôi nhận kết nối mới trước khi chờ các kết nối đang mở.
    drop(listener);
    wind_down(&shared, &mut tasks).await;
    Ok(stop)
}

/// Tên của việc nhận kết nối trong lý do dừng.
const ACCEPT: &str = "nhận kết nối";
/// Tên của task ghi lịch sử (`wind_down` chờ nó ghi nốt hàng đợi).
const HISTORY: &str = "ghi lịch sử";

/// Dừng server vì việc `task` hỏng; trả lý do đang giữ (lý do đầu tiên nếu server đã đang dừng).
fn stop_for(shared: &Shared, task: &str, why: String) -> Stop {
    let stop = Stop::TaskEnded {
        task: task.to_string(),
        why,
    };
    shared.shutdown.stop(stop.clone());
    shared.shutdown.stopping().unwrap_or(stop)
}

/// Các việc nền của server. Việc chạy suốt đời server mà panic hay tự thoát thì `serve` dừng cả server (`shutdown.rs`).
fn start_tasks(shared: &Shared) -> Supervisor {
    use crate::handlers::{arena, clan};
    let mut tasks = Supervisor::default();
    let s = || shared.clone();
    // Trận có phần thưởng dở dang lúc server tắt: hoàn tiền cho cả hai bên.
    tasks.once(
        "hoàn tiền khiêu chiến dở dang",
        arena::prize::refund_left(s(), (shared.clock)()),
    );
    tasks.forever("sứ quân: hàng việc", clan::queue::run(s()));
    tasks.forever("sứ quân: việc nền", clan::run(s()));
    tasks.forever("sứ quân: Tiễu phỉ", clan::raid::run(s()));
    tasks.forever("sứ quân: 12 châu", clan::siege::run(s()));
    tasks.forever("sứ quân: Tranh Bá", clan::war::run(s()));
    // Không có boss thế giới nào trong dữ liệu thì không có đồng hồ để chạy.
    if !shared.bosses.spawns().is_empty() {
        tasks.forever("boss thế giới", crate::tasks::boss::run(s()));
    }
    tasks.forever("boss bản đồ", crate::tasks::map_boss::run(s()));
    tasks.forever("dọn đồ trên đất", crate::tasks::ground::run(s()));
    tasks.forever("Chợ trời hết hạn", crate::tasks::market::run(s()));
    tasks.forever("Mốc tiêu Kim", crate::tasks::spend::run(s()));
    tasks.forever("Mốc nạp", crate::tasks::topup::run(s()));
    tasks.forever("sự kiện Noel", crate::tasks::snow::run(s()));
    tasks.forever("lịch sự kiện", crate::tasks::events::run(s()));
    tasks.forever("thông báo hẹn giờ", crate::tasks::announce::run(s()));
    tasks.forever("cảnh báo bất thường", crate::tasks::alerts::run(s()));
    tasks.forever(HISTORY, crate::tasks::history::run(s()));
    tasks.forever("số liệu vận hành", crate::tasks::metrics::run(s()));
    tasks.forever("Đấu Trường xếp hạng", arena::ranked::run(s()));
    tasks
}

/// Một kết nối mới: task riêng, đếm trong `Shared::shutdown` tới khi xong (đã rời game, đã lưu).
fn connect(shared: &Shared, stream: tokio::net::TcpStream, peer: SocketAddr) {
    let _ = stream.set_nodelay(true);
    let shared = shared.clone();
    let open = shared.shutdown.connection();
    tokio::spawn(async move {
        let _open = open;
        let (mut r, mut w) = stream.into_split();
        // `_slot` giữ chỗ của IP tới khi kết nối đóng.
        let Some(_slot) = shared.limits.connect(peer.ip()) else {
            tracing::warn!("[{peer}] đóng: quá nhiều kết nối từ một IP");
            let _ = fail_with(&mut w, &ProtocolError::TooManyConnections).await;
            return;
        };
        // Task riêng đọc trọn từng gói, để vòng chính chờ được cả đồng hồ lượt mà không cắt ngang gói đang đọc dở.
        let (tx, rx) = mpsc::channel(32);
        let reader = tokio::spawn(async move {
            loop {
                let f = read_frame(&mut r).await;
                let stop = f.is_err();
                if tx.send(f).await.is_err() || stop {
                    break;
                }
            }
        });
        if let Err(reason) = handle(rx, &mut w, &shared, peer).await {
            tracing::info!("[{peer}] đóng: {reason}");
        }
        reader.abort();
    });
}

/// Server đang dừng (`shutdown.rs`): chờ mọi kết nối rời game, ghi phần sổ sứ quân chỉ có trong bộ nhớ, gửi nốt thư quà
/// boss đang chờ trong bộ nhớ, chờ các việc gửi dở, rồi cho task ghi lịch sử ghi nốt hàng đợi. Mỗi bước có hạn giờ; quá
/// hạn thì ghi log phần chưa xong và đi tiếp.
async fn wind_down(shared: &Shared, tasks: &mut Supervisor) {
    let open = shared.shutdown.connections();
    tracing::info!(
        "Đang dừng server: báo {open} kết nối, chờ tối đa {} giây.",
        CONNECTIONS_WAIT.as_secs()
    );
    let left = shared.shutdown.connections_done(CONNECTIONS_WAIT).await;
    if left > 0 {
        tracing::error!(
            "Dừng server: {left} kết nối chưa rời game sau {} giây; vị trí, phút online của chúng có thể chưa lưu.",
            CONNECTIONS_WAIT.as_secs()
        );
    }
    // Một hạn chung cho phần còn nằm trong bộ nhớ: sổ sứ quân (trận thắng, chat kênh, việc còn trong hàng việc), phần quà
    // boss thế giới, đống đồ boss lang thang, rồi các việc gửi dở. Sổ sứ quân và thư quà boss chạy cùng lúc, không chờ
    // nhau: database treo ở lần ghi sổ không làm thư quà boss mất lượt gửi (và ngược lại).
    let (book_done, boss_done) = (AtomicBool::new(false), AtomicBool::new(false));
    let flush = async {
        let book = async {
            if !crate::handlers::clan::sweep(shared).await {
                tracing::error!(
                    "Dừng server: sổ sứ quân chưa ghi được; Thanh thế, chat kênh từ lần quét nền trước bị bỏ."
                );
            }
            book_done.store(true, Ordering::SeqCst);
        };
        let bosses = async {
            crate::tasks::map_boss::flush(shared);
            crate::tasks::boss::flush(shared).await;
            boss_done.store(true, Ordering::SeqCst);
        };
        tokio::join!(book, bosses);
        // Sau cả hai: việc trong hàng việc sứ quân và hai lần gửi trên còn giao thêm việc gửi (`Shared::spawn_job`).
        shared.shutdown.jobs_idle().await;
    };
    if tokio::time::timeout(FLUSH_WAIT, flush).await.is_err() {
        let left = |done: &AtomicBool| match done.load(Ordering::SeqCst) {
            true => "xong",
            false => "chưa xong",
        };
        tracing::error!(
            "Dừng server: phần trong bộ nhớ chưa ghi và gửi hết sau {} giây (sổ sứ quân: {}, thư quà boss: {}, {} việc \
             gửi dở), bỏ phần còn lại.",
            FLUSH_WAIT.as_secs(),
            left(&book_done),
            left(&boss_done),
            shared.shutdown.jobs()
        );
    }
    // Sau cùng: các bước trên còn đẩy dòng lịch sử (đăng nhập kết thúc, nhật ký thư quà). Hàng đợi đầy mà task ghi đang kẹt
    // (database treo) thì cả việc báo dừng cũng phải chờ: chung một hạn.
    let drain = async {
        shared.history.close().await;
        tasks.finished(HISTORY, FLUSH_WAIT).await
    };
    let drained = tokio::time::timeout(FLUSH_WAIT, drain).await;
    let waiting = shared.history.queued();
    if drained != Ok(true) || waiting > 0 {
        tracing::error!(
            "Dừng server: lịch sử chưa ghi hết (hạn {} giây), còn {waiting} dòng trong hàng đợi bị bỏ.",
            FLUSH_WAIT.as_secs()
        );
    }
    tracing::info!(
        "Đã dừng: lịch sử ghi {} dòng, bỏ {} dòng từ lúc chạy.",
        shared.history.written(),
        shared.history.dropped()
    );
}

pub type Incoming = mpsc::Receiver<Result<Frame, FrameError>>;

pub async fn handle<W>(
    mut rx: Incoming,
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
) -> SessionResult
where
    W: AsyncWrite + Unpin,
{
    let mut conn = Conn {
        id: shared.next_conn.fetch_add(1, Ordering::Relaxed),
        ..Conn::default()
    };
    let r = crate::router::run(&mut rx, w, shared, peer, &mut conn).await;
    leave_game(shared, &mut conn, peer).await;
    if let Some(session) = conn.login_session.take() {
        let end = crate::history::session_end(&r);
        shared.history.login_end(session, (shared.clock)(), end);
    }
    r
}

pub(crate) async fn send<W: AsyncWrite + Unpin>(
    w: &mut W,
    opcode: u16,
    body: &[u8],
) -> SessionResult {
    send_within(w, opcode, body, WRITE_TIMEOUT).await
}

/// Như `send` với hạn ghi `limit` thay cho `WRITE_TIMEOUT` (gói Kicked lúc dừng server: `shutdown::KICK_WRITE`).
pub(crate) async fn send_within<W: AsyncWrite + Unpin>(
    w: &mut W,
    opcode: u16,
    body: &[u8],
    limit: Duration,
) -> SessionResult {
    match tokio::time::timeout(limit, write_frame(w, opcode, body)).await {
        Ok(r) => r.map_err(SessionError::Io),
        Err(_) => Err(SessionError::WriteTimeout),
    }
}

pub(crate) async fn fail<W: AsyncWrite + Unpin>(w: &mut W, message: &str) -> SessionResult {
    // Qua `send` (có hạn giờ): client không đọc thì không treo phiên trong game mãi.
    let _ = send(w, s2c::ERROR, &crate::packets::auth::reason_body(message)).await;
    Err(SessionError::Refused(message.to_string()))
}

/// Như `fail` với câu của enum lời.
pub(crate) async fn fail_with<W: AsyncWrite + Unpin, M: game_core::action::Msg + ?Sized>(
    w: &mut W,
    msg: &M,
) -> SessionResult {
    fail(w, &crate::text::tr(msg)).await
}

/// Opcode không thuộc nhóm gói đang xử lý: gửi Error rồi trả `Err` để đóng kết nối.
pub(crate) async fn unknown_opcode<W: AsyncWrite + Unpin>(w: &mut W, opcode: u16) -> SessionResult {
    fail_with(w, &ProtocolError::UnknownOpcode { opcode }).await
}

/// Gói của client sai bố cục (`packet`: tên gói, ví dụ `"Challenge"`): gửi Error rồi trả `Err` để đóng kết nối.
pub(crate) async fn bad_layout<W: AsyncWrite + Unpin>(w: &mut W, packet: &str) -> SessionResult {
    let e = ProtocolError::BadLayout {
        packet: packet.to_string(),
    };
    fail_with(w, &e).await
}

#[cfg(test)]
mod tests {
    use std::pin::Pin;
    use std::task::{Context, Poll};

    use super::*;

    /// Client không đọc: mọi lần ghi đều chờ mãi.
    struct Stuck;

    impl AsyncWrite for Stuck {
        fn poll_write(
            self: Pin<&mut Self>,
            _: &mut Context<'_>,
            _: &[u8],
        ) -> Poll<std::io::Result<usize>> {
            Poll::Pending
        }

        fn poll_flush(self: Pin<&mut Self>, _: &mut Context<'_>) -> Poll<std::io::Result<()>> {
            Poll::Pending
        }

        fn poll_shutdown(self: Pin<&mut Self>, _: &mut Context<'_>) -> Poll<std::io::Result<()>> {
            Poll::Pending
        }
    }

    /// Gói ghi với hạn riêng dừng đúng hạn đó khi client không đọc (gói Kicked lúc dừng server dùng `KICK_WRITE`, ngắn
    /// hơn `WRITE_TIMEOUT`).
    #[tokio::test]
    async fn a_write_with_its_own_limit_gives_up_at_that_limit() {
        let limit = Duration::from_millis(20);
        let r = send_within(&mut Stuck, s2c::KICKED, b"x", limit).await;
        assert!(matches!(r, Err(SessionError::WriteTimeout)), "{r:?}");
        assert!(crate::shutdown::KICK_WRITE < WRITE_TIMEOUT);
    }

    /// Server đang dừng, client không đọc: gói Kicked hết hạn ghi riêng của nó (`KICK_WRITE`) thì phiên vẫn dừng với lý
    /// do "bị đẩy ra" và kết nối rời game như thường.
    #[tokio::test]
    async fn a_client_that_does_not_read_is_still_kicked_at_shutdown() {
        let store = Arc::new(game_storage::MemoryStore::default());
        let shared = Shared::with_today(store, || game_core::common::Date {
            year: 2026,
            month: 12,
            day: 8,
        });
        assert!(shared.shutdown.stop(Stop::Asked));
        let (_tx, rx) = mpsc::channel(1);
        let peer = "127.0.0.1:1".parse().unwrap();
        let began = Instant::now();
        let r = handle(rx, &mut Stuck, &shared, peer).await;
        assert!(matches!(r, Err(SessionError::Kicked(_))), "{r:?}");
        let took = began.elapsed();
        assert!(
            took >= crate::shutdown::KICK_WRITE,
            "đã chờ hết hạn ghi của gói Kicked"
        );
        assert!(
            took < WRITE_TIMEOUT,
            "gói Kicked dùng hạn ghi riêng, không chờ hết hạn ghi thường: {took:?}"
        );
    }
}
