//! Lịch sử đăng nhập (docs/rules/admin.md#lịch-sử-đăng-nhập): mỗi lần đăng nhập tới bước kiểm tài khoản (gói Login của
//! cổng game, `POST /account/login` của web) và mỗi gói Hello bị từ chối vì giao thức là một dòng; lúc vào game và lúc
//! kết nối đóng thì dòng của lần đăng nhập đó được ghi thêm nhân vật, giờ vào, giờ ra và lý do. Không bao giờ ghi mật
//! khẩu, token hay mã ghi nhớ máy.

use strum::EnumIter;

use crate::action::Msg;

/// Nơi đăng nhập.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, EnumIter)]
pub enum LoginChannel {
    /// Cổng game (TCP).
    Game,
    /// Trang web (`POST /api/v1/account/login`).
    Web,
}

impl LoginChannel {
    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }

    pub fn code(self) -> &'static str {
        match self {
            Self::Game => "game",
            Self::Web => "web",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        <Self as strum::IntoEnumIterator>::iter().find(|k| k.code() == s)
    }
}

impl Msg for LoginChannel {
    fn key(&self) -> &'static str {
        match self {
            Self::Game => "admin.text.login_channel.game",
            Self::Web => "admin.text.login_channel.web",
        }
    }
}

/// Kết quả: thành công (đăng nhập, đăng ký trong game), hay đúng các loại từ chối của `accounts::login_checked` (`LoginError`) và của gói Hello (`AccountError::OldClient`,
/// `UnsupportedProtocol`).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, EnumIter)]
pub enum LoginResult {
    /// Đăng nhập được bằng mật khẩu.
    Ok,
    /// Đăng nhập được bằng mã ghi nhớ máy (gói LoginToken, docs/rules/remember.md), không gửi mật khẩu.
    Token,
    /// Mã ghi nhớ máy sai, hết hạn hay đã thu hồi.
    BadToken,
    /// Đăng ký trong game thành công (vào luôn, như đăng nhập).
    Registered,
    /// Thiếu tên hay mật khẩu.
    Empty,
    /// Không có tài khoản hay sai mật khẩu (game không phân biệt hai việc này).
    Wrong,
    /// Đúng mật khẩu nhưng tài khoản đang khoá.
    Locked,
    /// Đúng mật khẩu nhưng chưa xác minh Gmail (docs/rules/verify.md).
    Unverified,
    /// Bị hỏi mã xác nhận mà thiếu, sai hay hết hạn (docs/rules/register-guard.md); chưa kiểm mật khẩu.
    Captcha,
    /// Chặn dò mật khẩu (docs/rules/register-guard.md#chặn-dò-mật-khẩu): IP hay tài khoản đã sai quá nhiều lần; chưa
    /// kiểm mật khẩu.
    TooManyFails,
    /// Lỗi database hay băm.
    ServerError,
    /// Hello với giao thức cũ hơn server ("Phiên bản game đã cũ").
    OldClient,
    /// Hello với giao thức mới hơn server hay gói Hello sai.
    BadProtocol,
    /// Đúng mật khẩu (hay mã ghi nhớ) nhưng máy có gói của nhóm App nguy hiểm không cho vào game
    /// (docs/rules/package-guard.md).
    AppBlocked,
}

impl LoginResult {
    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }

    /// Đăng nhập được, bằng mật khẩu hay bằng mã ghi nhớ máy (không tính đăng ký). Câu SQL lọc lần đăng nhập được viết
    /// hai mã `'ok', 'token'` (`postgres/admin.rs`, `postgres/alerts.rs`): thêm kết quả ở đây thì sửa cả ở đó.
    pub fn entered(self) -> bool {
        matches!(self, Self::Ok | Self::Token)
    }

    pub fn code(self) -> &'static str {
        match self {
            Self::Ok => "ok",
            Self::Token => "token",
            Self::BadToken => "bad_token",
            Self::Registered => "register",
            Self::Empty => "empty",
            Self::Wrong => "wrong",
            Self::Locked => "locked",
            Self::Unverified => "unverified",
            Self::Captcha => "captcha",
            Self::TooManyFails => "too_many_fails",
            Self::ServerError => "server_error",
            Self::OldClient => "old_client",
            Self::BadProtocol => "bad_protocol",
            Self::AppBlocked => "app_blocked",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        <Self as strum::IntoEnumIterator>::iter().find(|k| k.code() == s)
    }
}

impl Msg for LoginResult {
    fn key(&self) -> &'static str {
        match self {
            Self::Ok => "admin.text.login_result.ok",
            Self::Token => "admin.text.login_result.token",
            Self::BadToken => "admin.text.login_result.bad_token",
            Self::Registered => "admin.text.login_result.register",
            Self::Empty => "admin.text.login_result.empty",
            Self::Wrong => "admin.text.login_result.wrong",
            Self::Locked => "admin.text.login_result.locked",
            Self::Unverified => "admin.text.login_result.unverified",
            Self::Captcha => "admin.text.login_result.captcha",
            Self::TooManyFails => "admin.text.login_result.too_many_fails",
            Self::ServerError => "admin.text.login_result.server_error",
            Self::OldClient => "admin.text.login_result.old_client",
            Self::BadProtocol => "admin.text.login_result.bad_protocol",
            Self::AppBlocked => "admin.text.login_result.app_blocked",
        }
    }
}

/// Phiên (kết nối đã đăng nhập) dừng vì đâu: theo `SessionError` của server, cộng đăng nhập lại trên cùng kết nối.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, EnumIter)]
pub enum SessionEnd {
    /// Client đóng kết nối (thoát game).
    Quit,
    /// Socket lỗi (mất mạng).
    Disconnected,
    /// Client không đọc gói (ghi quá hạn).
    Timeout,
    /// Không gửi gói nào quá lâu.
    Idle,
    /// Server gửi Error rồi đóng (gói sai, bị khoá lúc vào game…); câu ở `note`.
    Refused,
    /// Bị đẩy ra (đăng nhập nơi khác, quản trị viên…); câu ở `note`.
    Kicked,
    /// Đăng nhập tài khoản khác (hay lại) trên cùng kết nối.
    Relogin,
}

impl SessionEnd {
    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }

    pub fn code(self) -> &'static str {
        match self {
            Self::Quit => "quit",
            Self::Disconnected => "disconnected",
            Self::Timeout => "timeout",
            Self::Idle => "idle",
            Self::Refused => "refused",
            Self::Kicked => "kicked",
            Self::Relogin => "relogin",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        <Self as strum::IntoEnumIterator>::iter().find(|k| k.code() == s)
    }
}

impl Msg for SessionEnd {
    fn key(&self) -> &'static str {
        match self {
            Self::Quit => "admin.text.session_end.quit",
            Self::Disconnected => "admin.text.session_end.disconnected",
            Self::Timeout => "admin.text.session_end.timeout",
            Self::Idle => "admin.text.session_end.idle",
            Self::Refused => "admin.text.session_end.refused",
            Self::Kicked => "admin.text.session_end.kicked",
            Self::Relogin => "admin.text.session_end.relogin",
        }
    }
}
