//! Thời gian của server: mili giây Unix. Hàm nghiệp vụ nhận `now` làm tham số để test đoán trước được; chỉ tầng
//! server (và vài hàm bọc `*_now` cũ) gọi `now_ms()`.

use std::time::{SystemTime, UNIX_EPOCH};

pub const SECOND_MS: u64 = 1_000;
pub const MINUTE_MS: u64 = 60 * SECOND_MS;
pub const HOUR_MS: u64 = 60 * MINUTE_MS;
pub const DAY_MS: u64 = 24 * HOUR_MS;
/// Giờ Việt Nam = UTC+7 (không đổi giờ mùa hè): mọi "ngày", "tuần" của luật game tính theo giờ này.
pub const VN_OFFSET_MS: u64 = 7 * HOUR_MS;

/// Ngày theo giờ Việt Nam (số ngày từ 1970-01-01).
pub fn vn_day(now: u64) -> i64 {
    ((now + VN_OFFSET_MS) / DAY_MS) as i64
}

/// 00:00 giờ Việt Nam của ngày chứa `now`.
pub fn vn_day_start(now: u64) -> u64 {
    ((now + VN_OFFSET_MS) / DAY_MS * DAY_MS).saturating_sub(VN_OFFSET_MS)
}

/// Phút trong ngày (giờ Việt Nam) của `now`.
pub fn vn_minute_of_day(now: u64) -> u64 {
    ((now + VN_OFFSET_MS) % DAY_MS) / MINUTE_MS
}

pub fn now_ms() -> u64 {
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map_or(0, |d| d.as_millis() as u64)
}

/// `(giờ, phút)` của `ms`, làm tròn xuống phút: câu "X giờ YY phút" nằm trong file ngôn ngữ (ví dụ `inventory.exp_x2`).
pub fn hours_minutes(ms: u64) -> (u64, u64) {
    let m = ms / MINUTE_MS;
    (m / 60, m % 60)
}
