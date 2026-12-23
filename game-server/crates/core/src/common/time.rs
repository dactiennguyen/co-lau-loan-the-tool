//! Thời gian của server: mili giây Unix. Hàm nghiệp vụ nhận `now` làm tham số để test đoán trước được; chỉ tầng
//! server (và vài hàm bọc `*_now` cũ) gọi `now_ms()`.

use std::time::{SystemTime, UNIX_EPOCH};

use super::Date;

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

/// Giờ Việt Nam viết `yyyy-MM-dd HH:mm` thành ms Unix; sai dạng hay trước 1970 thì `None`.
pub fn vn_date_minute(s: &str) -> Option<u64> {
    let (day, clock) = s.split_once(' ')?;
    let (h, m) = clock.split_once(':')?;
    let two = |v: &str, max: u64| -> Option<u64> {
        let digits = v.len() == 2 && v.bytes().all(|c| c.is_ascii_digit());
        v.parse().ok().filter(|&n| digits && n <= max)
    };
    let (h, m) = (two(h, 23)?, two(m, 59)?);
    Some(vn_date_start(Date::parse(day)?)? + h * HOUR_MS + m * MINUTE_MS)
}

/// 00:00 giờ Việt Nam của ngày `d`, ms Unix; trước 1970 thì `None`.
pub fn vn_date_start(d: Date) -> Option<u64> {
    (u64::try_from(d.days()).ok()? * DAY_MS).checked_sub(VN_OFFSET_MS)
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

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn vietnam_clock_text_becomes_unix_ms() {
        // 2026-12-14 20:30 giờ Việt Nam = 13:30 UTC.
        let at = vn_date_minute("2026-12-14 20:30").unwrap();
        assert_eq!(at, 1_797_255_000_000);
        assert_eq!(vn_minute_of_day(at), 20 * 60 + 30);
        assert_eq!(
            vn_day_start(at),
            vn_date_minute("2026-12-14 00:00").unwrap()
        );
        for bad in [
            "2026-12-14",
            "2026-12-14 24:00",
            "2026-12-14 20:60",
            "2026-12-14 8:00",
            "2026-12-14 +8:00",
            "2026-12-14T20:00",
            "2026-12-14 20:00:00",
            "2026-13-14 20:00",
            "1970-01-01 00:00",
            "0000-01-01 00:00",
            "ngày mai lúc",
        ] {
            assert_eq!(vn_date_minute(bad), None, "{bad}");
        }
    }
}
