//! Lời của tài khoản: form đăng ký, đăng nhập, khoá tài khoản, bắt tay phiên bản, API web. Câu:
//! `crates/i18n/locales/accounts/vi.toml`.

use strum::EnumIter;

use super::{FULL_NAME_MAX, FULL_NAME_MIN, PASSWORD_MAX, PASSWORD_MIN, USERNAME_MAX, USERNAME_MIN};
use crate::action::Msg;

/// Câu báo cùng câu với `AccountRules.cs` bên Unity (form đăng ký) và cổng game (đăng nhập, khoá).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum AccountError {
    UsernameLength,
    UsernameChars,
    PasswordLength,
    ConfirmMismatch,
    FullNameEmpty,
    FullNameLength,
    BirthDateEmpty,
    BirthDateInvalid,
    BirthDateFuture,
    EmailEmpty,
    EmailNotGmail,
    EmailInvalid,
    /// Hòm Gmail đã lập đủ số tài khoản (khi bật xác minh Gmail, `core::verify`).
    EmailUsed,
    UsernameTaken,
    WrongLogin,
    EmptyLogin,
    /// IP đã đăng ký đủ số lần trong khoảng (`GAME_REGISTERS_PER_IP`).
    TooManyRegisters,
    /// Gói Login sai quá `MAX_LOGIN_FAILS` lần trên một kết nối: server đóng kết nối.
    TooManyLoginFails,
    /// Quản trị viên vừa đặt lại mật khẩu hay người chơi đổi mật khẩu trên web: đẩy người đang chơi ra, chặn EnterGame của phiên đăng nhập trước đó.
    PasswordChanged,
    /// Gói LoginToken với mã ghi nhớ máy sai, hết hạn hay đã thu hồi (`docs/rules/remember.md`): người chơi phải gõ lại mật
    /// khẩu.
    RememberExpired,
    /// Đổi mật khẩu trong game: gõ sai mật khẩu hiện tại đủ số lần trong một giờ.
    TooManyWrongPasswords {
        minutes: u64,
    },
    LockedForever,
    /// `reason`: lý do quản trị viên ghi lúc khoá.
    LockedForeverReason {
        reason: String,
    },
    /// `until`: giờ hết khoá đã viết thành chữ (`HH:mm dd/MM/yyyy` giờ Việt Nam).
    LockedUntil {
        until: String,
    },
    LockedUntilReason {
        until: String,
        reason: String,
    },
    /// Client gửi Hello với giao thức cũ hơn server (`server`: giao thức của server).
    OldClient {
        server: u16,
    },
    /// Client gửi Hello với giao thức mới hơn server hay gói Hello sai.
    UnsupportedProtocol {
        server: u16,
    },
}

impl Msg for AccountError {
    fn key(&self) -> &'static str {
        match self {
            Self::UsernameLength => "accounts.username_length",
            Self::UsernameChars => "accounts.username_chars",
            Self::PasswordLength => "accounts.password_length",
            Self::ConfirmMismatch => "accounts.confirm_mismatch",
            Self::FullNameEmpty => "accounts.full_name_empty",
            Self::FullNameLength => "accounts.full_name_length",
            Self::BirthDateEmpty => "accounts.birth_date_empty",
            Self::BirthDateInvalid => "accounts.birth_date_invalid",
            Self::BirthDateFuture => "accounts.birth_date_future",
            Self::EmailEmpty => "accounts.email_empty",
            Self::EmailNotGmail => "accounts.email_not_gmail",
            Self::EmailInvalid => "accounts.email_invalid",
            Self::EmailUsed => "accounts.email_used",
            Self::UsernameTaken => "accounts.username_taken",
            Self::WrongLogin => "accounts.wrong_login",
            Self::EmptyLogin => "accounts.empty_login",
            Self::TooManyRegisters => "accounts.too_many_registers",
            Self::TooManyLoginFails => "accounts.too_many_login_fails",
            Self::PasswordChanged => "accounts.password_changed",
            Self::RememberExpired => "accounts.remember_expired",
            Self::TooManyWrongPasswords { .. } => "accounts.too_many_wrong_passwords",
            Self::LockedForever => "accounts.locked_forever",
            Self::LockedForeverReason { .. } => "accounts.locked_forever_reason",
            Self::LockedUntil { .. } => "accounts.locked_until",
            Self::LockedUntilReason { .. } => "accounts.locked_until_reason",
            Self::OldClient { .. } => "accounts.old_client",
            Self::UnsupportedProtocol { .. } => "accounts.unsupported_protocol",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        let range =
            |min: usize, max: usize| vec![("min", min.to_string()), ("max", max.to_string())];
        match self {
            Self::UsernameLength => range(USERNAME_MIN, USERNAME_MAX),
            Self::PasswordLength => range(PASSWORD_MIN, PASSWORD_MAX),
            Self::FullNameLength => range(FULL_NAME_MIN, FULL_NAME_MAX),
            Self::TooManyWrongPasswords { minutes } => vec![("minutes", minutes.to_string())],
            Self::LockedForeverReason { reason } => vec![("reason", reason.clone())],
            Self::LockedUntil { until } => vec![("until", until.clone())],
            Self::LockedUntilReason { until, reason } => {
                vec![("until", until.clone()), ("reason", reason.clone())]
            }
            Self::OldClient { server } | Self::UnsupportedProtocol { server } => {
                vec![("server", server.to_string())]
            }
            Self::UsernameChars
            | Self::ConfirmMismatch
            | Self::FullNameEmpty
            | Self::BirthDateEmpty
            | Self::BirthDateInvalid
            | Self::BirthDateFuture
            | Self::EmailEmpty
            | Self::EmailNotGmail
            | Self::EmailInvalid
            | Self::EmailUsed
            | Self::UsernameTaken
            | Self::WrongLogin
            | Self::EmptyLogin
            | Self::TooManyRegisters
            | Self::TooManyLoginFails
            | Self::PasswordChanged
            | Self::RememberExpired
            | Self::LockedForever => Vec::new(),
        }
    }
}

/// Báo làm xong một việc của tài khoản trong game (`docs/rules/security.md`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum AccountNotice {
    PasswordSaved,
}

impl Msg for AccountNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::PasswordSaved => "accounts.password_saved",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        Vec::new()
    }
}

/// Lỗi riêng của API web công khai (`crates/public`, docs/rules/public-api.md): trang web hiện thẳng cho người chơi
/// trong `{"error"}`.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum WebError {
    /// Chưa đặt `GAME_PUBLIC_SESSION_SECRET`.
    SessionsOff,
    NotLoggedIn,
    /// Token hết hạn, sai chữ ký, tài khoản đã xoá hay mật khẩu đã đổi.
    SessionEnded,
    /// Quá `GAME_PUBLIC_REQUESTS_PER_MIN` request mỗi phút.
    TooManyRequests,
    /// Quá số lần đăng nhập sai trong `LOGIN_WINDOW`.
    TooManyFails,
    TooLarge,
    NotFound,
    WrongMethod,
    /// Thiếu `Content-Type: application/json`.
    NotJson,
    /// JSON hỏng, trường lạ, sai kiểu; `detail`: lời của thư viện đọc JSON.
    BadBody {
        detail: String,
    },
    /// Mã HTTP không có tên chuẩn.
    Other,
    /// Đổi mật khẩu trên web: chưa nhập mật khẩu hiện tại.
    CurrentEmpty,
    /// Đổi mật khẩu trên web: mật khẩu hiện tại sai (tính như một lần đăng nhập sai của IP).
    CurrentWrong,
    /// Đổi mật khẩu trên web: mật khẩu mới trùng mật khẩu hiện tại.
    SamePassword,
    /// Quản trị tắt đăng nhập trên web (`[site] login`, docs/rules/site.md).
    LoginClosed,
    /// Quản trị tắt đăng ký trên web (`[site] register`).
    RegisterClosed,
}

impl Msg for WebError {
    fn key(&self) -> &'static str {
        match self {
            Self::SessionsOff => "accounts.web.sessions_off",
            Self::NotLoggedIn => "accounts.web.not_logged_in",
            Self::SessionEnded => "accounts.web.session_ended",
            Self::TooManyRequests => "accounts.web.too_many_requests",
            Self::TooManyFails => "accounts.web.too_many_fails",
            Self::TooLarge => "accounts.web.too_large",
            Self::NotFound => "accounts.web.not_found",
            Self::WrongMethod => "accounts.web.wrong_method",
            Self::NotJson => "accounts.web.not_json",
            Self::BadBody { .. } => "accounts.web.bad_body",
            Self::Other => "accounts.web.other",
            Self::CurrentEmpty => "accounts.web.current_empty",
            Self::CurrentWrong => "accounts.web.current_wrong",
            Self::SamePassword => "accounts.web.same_password",
            Self::LoginClosed => "accounts.web.login_closed",
            Self::RegisterClosed => "accounts.web.register_closed",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::BadBody { detail } => vec![("detail", detail.clone())],
            Self::SessionsOff
            | Self::NotLoggedIn
            | Self::SessionEnded
            | Self::TooManyRequests
            | Self::TooManyFails
            | Self::TooLarge
            | Self::NotFound
            | Self::WrongMethod
            | Self::NotJson
            | Self::Other
            | Self::CurrentEmpty
            | Self::CurrentWrong
            | Self::SamePassword
            | Self::LoginClosed
            | Self::RegisterClosed => Vec::new(),
        }
    }
}
