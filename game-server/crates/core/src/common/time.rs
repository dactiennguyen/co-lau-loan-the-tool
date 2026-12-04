//! Thời gian của server: mili giây Unix. Hàm nghiệp vụ nhận `now` làm tham số để test đoán trước được; chỉ tầng
//! server (và vài hàm bọc `*_now` cũ) gọi `now_ms()`.

use std::time::{SystemTime, UNIX_EPOCH};

pub const SECOND_MS: u64 = 1_000;
pub const MINUTE_MS: u64 = 60 * SECOND_MS;
pub const HOUR_MS: u64 = 60 * MINUTE_MS;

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
