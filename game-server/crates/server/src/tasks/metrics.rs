//! Số liệu vận hành: mẫu số người online mỗi 5 phút (`docs/rules/admin.md#số-liệu-vận-hành`).

use crate::prelude::*;

/// Khoảng giữa hai mẫu; mốc mẫu làm tròn xuống bội số của khoảng này (khởi động lại trong cùng khoảng thì ghi đè mẫu đó).
pub const SAMPLE_MS: u64 = 5 * 60_000;

pub(crate) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(Duration::from_millis(SAMPLE_MS));
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        sample(&shared, (shared.clock)()).await;
    }
}

/// Ghi một mẫu lúc `now` (ms). Lỗi database chỉ ghi log.
pub(crate) async fn sample(shared: &Shared, now: u64) {
    let at = now - now % SAMPLE_MS;
    let online = shared.presence.online().min(u32::MAX as usize) as u32;
    if let Err(e) = shared.store.sample_online(at, online).await {
        eprintln!("không ghi được mẫu số người online: {e:?}");
    }
}

/// Đánh dấu tài khoản đăng nhập hôm nay (`Shared::today`); `signup` là vừa đăng ký (đăng ký xong là đã đăng nhập nên
/// cũng tính vào game). Lỗi database chỉ ghi log, không chặn đăng nhập.
pub(crate) async fn mark(shared: &Shared, username: &str, signup: bool) {
    let day = (shared.today)().days();
    let mut r = Ok(());
    if signup {
        r = shared.store.mark_signup(username, day).await;
    }
    if r.is_ok() {
        r = shared.store.mark_active(username, day).await;
    }
    if let Err(e) = r {
        eprintln!("không ghi được ngày hoạt động của {username}: {e:?}");
    }
}
