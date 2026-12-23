//! Hàng việc đổi sổ sứ quân từ đường nóng (docs/rules/clan.md#ghi-và-mất-kết-nối): trận thắng quái, điểm năng động, trận
//! thắng ở ải Tiễu phỉ và quái thủ thành, cấp và tên mới lúc vào game. Những việc này phải vào sổ nhưng người làm không cần
//! chờ kết quả, mà khoá sổ có thể đang bị một lệnh sứ quân giữ suốt lúc ghi database. Thay vì chờ khoá ngay trên đường vào
//! game hay hết trận, phiên xếp việc vào đây rồi đi tiếp; một task ([`run`], `serve` trông như mọi việc nền) lấy khoá sổ và
//! làm lần lượt **đúng thứ tự xếp**.
//!
//! Ai khoá sổ qua [`super::Clans::lock`] thì chờ mọi việc đã xếp trước đó vào sổ xong ([`Queue::settled`]), nên lệnh sứ
//! quân, quản trị, việc nền luôn thấy trận vừa thắng. Chưa có task (test gọi thẳng handler, không qua `serve`) thì việc
//! làm ngay tại chỗ như trước.

use std::future::Future;
use std::panic::{catch_unwind, AssertUnwindSafe};
use std::pin::Pin;
use std::sync::atomic::{AtomicBool, AtomicU64, Ordering};
use std::sync::Mutex;
use std::task::{Context, Poll};

use tokio::sync::{mpsc, watch};

use game_core::clan::raid::RaidTicket;
use game_core::clan::siege::SiegeTicket;
use game_core::clan::Actor;

use crate::prelude::*;

tokio::task_local! {
    /// Đang chạy trong task làm việc của hàng: khoá sổ không chờ hàng (chờ chính mình là kẹt mãi).
    static WORKING: ();
}

/// Một việc đổi sổ không cần trả lời người làm. Việc có hạn giờ hay tính theo lúc xảy ra mang `at`: giờ server
/// (`Shared::clock`, ms) lúc **xếp hàng**, tức lúc trận vừa thắng. Luật dùng giờ đó, không dùng giờ lúc task làm tới việc
/// (task chậm sau một lần ghi database thì trận thắng sát giờ chót vẫn tính, thứ tự "đạt trước" vẫn đúng).
#[derive(Debug)]
pub(super) enum Job {
    /// Cấp, tên mới của nhân vật lúc vào game.
    Touch(Actor),
    /// Một trận thắng quái: Thanh thế, mục tiêu tuần.
    BattleWon { character: i64, at: u64 },
    /// Điểm năng động vừa nhận: mục tiêu tuần 2.
    Activity {
        character: i64,
        points: u32,
        at: u64,
    },
    /// Một trận thắng trong ải Tiễu phỉ.
    RaidWon {
        character: i64,
        ticket: RaidTicket,
        at: u64,
    },
    /// Một trận thắng quái thủ thành của 12 châu.
    SiegeWon {
        character: i64,
        ticket: SiegeTicket,
        at: u64,
    },
    /// Lịch sử kênh sứ quân lúc vào game, khi lúc đó sổ đang bận: gửi sau qua kênh của người đó.
    History(i64),
    /// Việc panic (test: task của hàng phải làm tiếp việc sau).
    #[cfg(test)]
    Crash,
}

/// Chạy một việc, bắt panic của nó: `false` khi việc panic. Trước khi có hàng việc, panic ở đây chỉ làm rớt kết nối của
/// người gây ra; giữ như vậy (bỏ việc đó, ghi log) thay vì để cả task của hàng chết và server phải dừng.
struct Guarded<'a>(Pin<Box<dyn Future<Output = ()> + Send + 'a>>);

impl Future for Guarded<'_> {
    type Output = bool;

    fn poll(mut self: Pin<&mut Self>, cx: &mut Context<'_>) -> Poll<bool> {
        let job = self.0.as_mut();
        match catch_unwind(AssertUnwindSafe(|| job.poll(cx))) {
            Ok(Poll::Ready(())) => Poll::Ready(true),
            Ok(Poll::Pending) => Poll::Pending,
            Err(_) => Poll::Ready(false),
        }
    }
}

pub(super) struct Queue {
    tx: mpsc::UnboundedSender<Job>,
    rx: Mutex<Option<mpsc::UnboundedReceiver<Job>>>,
    /// Số việc đã xếp và số việc đã làm xong từ lúc chạy.
    pushed: AtomicU64,
    done: watch::Sender<u64>,
    /// Task làm việc đang chạy; chưa chạy (hay đã chết) thì việc làm ngay tại chỗ.
    working: AtomicBool,
}

impl Default for Queue {
    fn default() -> Self {
        let (tx, rx) = mpsc::unbounded_channel();
        Queue {
            tx,
            rx: Mutex::new(Some(rx)),
            pushed: AtomicU64::new(0),
            done: watch::channel(0).0,
            working: AtomicBool::new(false),
        }
    }
}

impl Queue {
    /// Xếp `job`. Trả lại `job` khi không có task làm việc: người gọi làm ngay ([`push`]).
    fn offer(&self, job: Job) -> Option<Job> {
        if !self.working.load(Ordering::SeqCst) {
            return Some(job);
        }
        // Đếm trước khi gửi: `settled` gọi ngay sau đó chắc chắn chờ việc này.
        self.pushed.fetch_add(1, Ordering::SeqCst);
        match self.tx.send(job) {
            Ok(()) => None,
            Err(back) => {
                self.finished();
                Some(back.0)
            }
        }
    }

    /// Task làm việc đang chạy (test).
    #[cfg(test)]
    pub(super) fn working(&self) -> bool {
        self.working.load(Ordering::SeqCst)
    }

    fn finished(&self) {
        self.done.send_modify(|n| *n = n.saturating_add(1));
    }

    /// Chờ mọi việc đã xếp trước lúc gọi vào sổ xong. Trong chính task làm việc, hay khi không có task, thì không chờ.
    pub(super) async fn settled(&self) {
        if WORKING.try_with(|_| ()).is_ok() || !self.working.load(Ordering::SeqCst) {
            return;
        }
        let target = self.pushed.load(Ordering::SeqCst);
        let mut done = self.done.subscribe();
        // Task làm việc chết giữa chừng thì `Working::drop` đẩy số đã làm lên tối đa: không ai chờ mãi.
        let _ = done.wait_for(|&n| n >= target).await;
    }
}

/// Đánh dấu task làm việc đang chạy; bỏ đi (task dừng, kể cả panic) thì việc lại làm tại chỗ và người đang chờ được thả.
struct Working<'a>(&'a Queue);

impl Drop for Working<'_> {
    fn drop(&mut self) {
        self.0.working.store(false, Ordering::SeqCst);
        self.0.done.send_replace(u64::MAX);
    }
}

/// Xếp `job` cho task làm việc; chưa có task thì làm ngay (chờ khoá sổ như trước).
pub(super) async fn push(shared: &Shared, job: Job) {
    if let Some(job) = shared.clans.queue.offer(job) {
        work(shared, job).await;
    }
}

/// Task làm việc của hàng: lấy từng việc theo thứ tự xếp, làm dưới khoá sổ. Chạy suốt đời server.
pub(crate) async fn run(shared: Shared) {
    let rx = &shared.clans.queue.rx;
    let taken = rx.lock().unwrap_or_else(|e| e.into_inner()).take();
    let Some(mut rx) = taken else {
        // Hàng của `Shared` này đã có task làm việc (một `serve` khác): đứng yên, không tự thoát.
        tracing::warn!("Sứ quân: hàng việc đã có task làm, task này đứng yên");
        return std::future::pending().await;
    };
    WORKING
        .scope((), async {
            let queue = &shared.clans.queue;
            let _working = Working(queue);
            queue.working.store(true, Ordering::SeqCst);
            while let Some(job) = rx.recv().await {
                let what = format!("{job:?}");
                if !Guarded(Box::pin(work(&shared, job))).await {
                    tracing::error!("Sứ quân: việc {what} trong hàng việc panic, bỏ việc đó");
                }
                queue.finished();
            }
        })
        .await
}

async fn work(shared: &Shared, job: Job) {
    match job {
        Job::Touch(actor) => shared.clans.lock().await.touch(&actor),
        Job::BattleWon { character, at } => super::battle_won_now(shared, character, at).await,
        Job::Activity {
            character,
            points,
            at,
        } => super::ops::activity_now(shared, character, points, at).await,
        Job::RaidWon {
            character,
            ticket,
            at,
        } => super::raid::won_now(shared, character, ticket, at).await,
        Job::SiegeWon {
            character,
            ticket,
            at,
        } => super::siege::won_now(shared, character, ticket, at).await,
        Job::History(character) => {
            let body = {
                let book = shared.clans.lock().await;
                super::ops::history_of(&book, character)
            };
            if let Some(b) = body {
                shared.presence.send_to(&[character], s2c::CLAN_CHAT, &b);
            }
        }
        #[cfg(test)]
        Job::Crash => panic!("việc thử panic"),
    }
}
