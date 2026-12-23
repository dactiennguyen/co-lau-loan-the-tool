//! Lời của chống lập nick (docs/rules/register-guard.md). Câu: `crates/i18n/locales/register-guard/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum GuardError {
    /// Captcha bắt buộc mà gói không có mã (người chơi chưa nhập).
    CaptchaMissing,
    /// Bản game cũ (chưa có ô mã) đăng ký khi captcha bắt buộc.
    CaptchaOldClient,
    /// Bản game cũ (chưa có ô mã đăng nhập) đăng nhập khi captcha đăng nhập bắt buộc.
    LoginOldClient,
    /// Login bị chặn vì mã quá nhiều lần trên một kết nối: server đóng kết nối.
    LoginTooMany,
    /// Chặn dò mật khẩu: IP hay tài khoản này đã sai tên hay mật khẩu quá nhiều lần, chưa kiểm mật khẩu lần này.
    /// `minutes`: phút còn phải chờ (làm tròn lên).
    LoginLocked { minutes: u64 },
    /// Mã sai (hay của IP khác, hay đã dùng).
    CaptchaWrong,
    /// Mã quá hạn.
    CaptchaExpired,
    /// Xin ảnh mã quá nhiều lần.
    CaptchaTooMany,
    /// IP hay dải IP đã lập đủ nick trong giờ.
    IpLimited,
    /// Cả server đã lập đủ nick trong giờ.
    TotalLimited,
    /// Trang quản trị: ô số ngoài ngưỡng.
    OutOfRange { field: String, min: u64, max: u64 },
}

impl Msg for GuardError {
    fn key(&self) -> &'static str {
        match self {
            Self::CaptchaMissing => "register-guard.captcha_missing",
            Self::CaptchaOldClient => "register-guard.captcha_old_client",
            Self::LoginOldClient => "register-guard.login_old_client",
            Self::LoginTooMany => "register-guard.login_too_many",
            Self::LoginLocked { .. } => "register-guard.login_locked",
            Self::CaptchaWrong => "register-guard.captcha_wrong",
            Self::CaptchaExpired => "register-guard.captcha_expired",
            Self::CaptchaTooMany => "register-guard.captcha_too_many",
            Self::IpLimited => "register-guard.ip_limited",
            Self::TotalLimited => "register-guard.total_limited",
            Self::OutOfRange { .. } => "register-guard.out_of_range",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::LoginLocked { minutes } => vec![("minutes", minutes.to_string())],
            Self::OutOfRange { field, min, max } => vec![
                ("field", field.clone()),
                ("min", min.to_string()),
                ("max", max.to_string()),
            ],
            _ => Vec::new(),
        }
    }
}
