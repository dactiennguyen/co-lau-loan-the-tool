//! Số liệu vận hành: mẫu số người online mỗi 5 phút, ngày tài khoản vào game (`docs/rules/admin.md#số-liệu-vận-hành`).

use crate::prelude::*;
use crate::session::Conn;

/// Khoảng giữa hai mẫu; mẫu lấy ở mốc bội số của khoảng này (giờ thật).
pub const SAMPLE_MS: u64 = 5 * 60_000;

/// Lấy mẫu ở mỗi mốc 5 phút. Mẫu đầu tiên ở mốc kế tiếp sau lúc khởi động, không lấy ngay: lúc đó người chơi chưa kịp
/// vào lại, mẫu 0 sẽ ghi đè mẫu thật của mốc trước khi khởi động lại.
pub(crate) async fn run(shared: Shared) {
    loop {
        let now = (shared.clock)();
        tokio::time::sleep(Duration::from_millis(SAMPLE_MS - now % SAMPLE_MS)).await;
        sample(&shared, (shared.clock)()).await;
    }
}

/// Ghi một mẫu lúc `now` (ms), làm tròn tới mốc gần nhất (giấc ngủ có thể thức sớm hay muộn vài ms). Lỗi database chỉ
/// ghi log.
pub(crate) async fn sample(shared: &Shared, now: u64) {
    let at = (now + SAMPLE_MS / 2) / SAMPLE_MS * SAMPLE_MS;
    let online = shared.presence.online().min(u32::MAX as usize) as u32;
    if let Err(e) = shared.store.sample_online(at, online).await {
        eprintln!("không ghi được mẫu số người online: {e:?}");
    }
}

/// Đánh dấu tài khoản vừa đăng nhập hôm nay (`Shared::today`); `signup` là vừa đăng ký (đăng ký xong là đã đăng nhập
/// nên cũng tính vào game). Lỗi database chỉ ghi log, không chặn đăng nhập.
pub(crate) async fn mark(shared: &Shared, conn: &mut Conn, username: &str, signup: bool) {
    let day = (shared.today)().days();
    conn.active_day = day;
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

/// Gọi mỗi gói: kết nối đã đăng nhập còn gửi gói sang ngày mới (chơi qua nửa đêm, không đăng nhập lại) thì cũng tính
/// vào game ngày mới. Ghi ở tác vụ riêng, không làm chậm gói.
pub(crate) fn still_active(shared: &Shared, conn: &mut Conn) {
    let Some(user) = &conn.user else { return };
    let day = (shared.today)().days();
    if day == conn.active_day {
        return;
    }
    conn.active_day = day;
    let (store, user) = (shared.store.clone(), user.clone());
    tokio::spawn(async move {
        if let Err(e) = store.mark_active(&user, day).await {
            eprintln!("không ghi được ngày hoạt động của {user}: {e:?}");
        }
    });
}
