//! Kiểm tra di chuyển. Server giữ vị trí nhân vật; client gửi vị trí mới (gói Move) và server chỉ nhận khi
//! hợp lệ: trong bản đồ, và không đi xa hơn tốc độ cho phép kể từ lần trước. Không hợp lệ thì server giữ vị trí
//! cũ và gửi lại cho client (gói Position).
//!
//! Thời gian tính từ lần Move trước được giới hạn ở `MAX_STEP`: đứng yên 10 giây rồi gửi một bước nhảy xa vẫn bị
//! từ chối, client phải gửi vị trí ít nhất mỗi `MAX_STEP` khi đang đi.
//! Chưa có dữ liệu ô cấm (tường, vực) nên chưa chặn đi xuyên vật cản.

use std::time::Duration;

/// Tốc độ đi tối đa, đơn vị server mỗi giây (5 ô/giây). Tạm.
pub const WALK_SPEED: u32 = 160;
/// Thời gian lớn nhất tính cho một lần Move.
pub const MAX_STEP: Duration = Duration::from_secs(1);
/// Cho phép lệch thêm (trễ mạng, làm tròn), đơn vị server.
pub const SLACK: u32 = 32;

/// Đi từ `from` tới `to` sau `elapsed` với tốc độ `speed` có được không (chưa xét biên bản đồ).
pub fn step_ok(from: (u16, u16), to: (u16, u16), elapsed: Duration, speed: u32) -> bool {
    let secs = elapsed.min(MAX_STEP).as_secs_f64();
    let allowed = speed as f64 * secs + SLACK as f64;
    let dx = from.0 as f64 - to.0 as f64;
    let dy = from.1 as f64 - to.1 as f64;
    (dx * dx + dy * dy).sqrt() <= allowed
}

#[cfg(test)]
mod tests {
    use super::*;

    const MS: fn(u64) -> Duration = Duration::from_millis;

    #[test]
    fn walking_at_speed_is_fine() {
        // 0,5 s: 80 đơn vị + 32 lệch.
        assert!(step_ok((200, 400), (312, 400), MS(500), WALK_SPEED));
        assert!(!step_ok((200, 400), (313, 400), MS(500), WALK_SPEED));
        // Đứng yên luôn được, kể cả gửi liên tục.
        assert!(step_ok((200, 400), (200, 400), MS(0), WALK_SPEED));
        // Chéo: 120, 160 → 200 ≤ 160 + 32? không.
        assert!(!step_ok((0, 0), (120, 160), MS(1000), WALK_SPEED));
        assert!(step_ok((0, 0), (96, 128), MS(1000), WALK_SPEED));
    }

    #[test]
    fn standing_still_does_not_bank_distance() {
        // 10 giây đứng yên chỉ tính như 1 giây.
        assert!(!step_ok(
            (200, 400),
            (1400, 400),
            Duration::from_secs(10),
            WALK_SPEED
        ));
        assert!(step_ok(
            (200, 400),
            (392, 400),
            Duration::from_secs(10),
            WALK_SPEED
        ));
    }
}
