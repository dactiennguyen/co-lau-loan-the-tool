//! Lịch sự kiện (`events`, docs/rules/admin.md#sự-kiện): mỗi 30 giây xem sự kiện nào vừa bắt đầu, vừa kết thúc và báo
//! cả server. Giá trị đang áp dụng không phụ thuộc việc này: `Events::effective` tính theo giờ mỗi lần dùng.

use crate::prelude::*;

pub const TICK_EVERY: Duration = Duration::from_secs(30);

pub(crate) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(TICK_EVERY);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        announce(&shared, common::time::now_ms());
    }
}

/// Báo các sự kiện vừa bắt đầu, kết thúc; trả số câu đã báo.
pub fn announce(shared: &Shared, now: u64) -> usize {
    let (_, news) = shared.events.tick(now);
    for n in &news {
        shared.presence.announce(n);
    }
    news.len()
}
