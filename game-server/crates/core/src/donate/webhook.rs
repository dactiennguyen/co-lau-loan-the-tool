//! Khoá webhook SieuThiCode (docs/rules/donate.md#webhook): SieuThiCode gửi nguyên khoá ở header `signature`. Đặt trên
//! trang quản trị (server chỉ giữ SHA-256) hay bằng biến môi trường `GAME_PUBLIC_DONATE_SECRET`; khoá đặt trên trang
//! quản trị được dùng trước.

use super::DonateError;

/// Độ dài khoá (ký tự), ngắn nhất.
pub const WEBHOOK_KEY_MIN: usize = 16;
/// Độ dài khoá (ký tự), dài nhất.
pub const WEBHOOK_KEY_MAX: usize = 200;
/// Số ký tự cuối của khoá hiện trên trang quản trị để nhận ra khoá nào đang dùng.
pub const WEBHOOK_KEY_HINT: usize = 4;

/// Khoá phải là chữ, số, ký hiệu ASCII thấy được (không dấu cách, không dấu tiếng Việt) vì nằm trong header HTTP.
pub fn check_webhook_key(key: &str) -> Result<(), DonateError> {
    let n = key.chars().count();
    if !(WEBHOOK_KEY_MIN..=WEBHOOK_KEY_MAX).contains(&n) {
        return Err(DonateError::WebhookKeyLength {
            min: WEBHOOK_KEY_MIN,
            max: WEBHOOK_KEY_MAX,
        });
    }
    if !key.bytes().all(|b| b.is_ascii_graphic()) {
        return Err(DonateError::WebhookKeyChars);
    }
    Ok(())
}

/// `WEBHOOK_KEY_HINT` ký tự cuối (khoá đã qua `check_webhook_key` nên là ASCII).
pub fn webhook_key_hint(key: &str) -> String {
    let start = key.len().saturating_sub(WEBHOOK_KEY_HINT);
    key.get(start..).unwrap_or_default().to_string()
}
