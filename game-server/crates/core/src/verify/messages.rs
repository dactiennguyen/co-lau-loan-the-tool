//! Lời của xác minh Gmail (docs/rules/verify.md). Câu: `crates/i18n/locales/verify/vi.toml`. Lỗi của mã (sai, hết hạn,
//! gửi lại quá sớm) dùng chung `core::recover::RecoverError`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum VerifyError {
    /// Người chơi: xác minh đang tắt, đăng nhập lại là vào được.
    Off,
    /// Kết nối chưa đăng nhập đúng mật khẩu (hay đã mất): đăng nhập lại rồi nhập mã.
    LoginAgain,
    /// Hòm Gmail này đã xác minh cho đủ số tài khoản.
    GmailUsed,
    /// Cả mạng (IP) hay cả hòm Gmail đã nhận đủ thư trong giờ.
    TooManySends { minutes: u64 },
    /// Tài khoản cũ không có Gmail: quản trị viên phải đặt.
    NoGmail,
    /// Trang quản trị: bật khi phần Gửi email chưa chạy.
    EmailOff,
    /// Trang quản trị: ô số ngoài ngưỡng.
    OutOfRange { field: String, min: u64, max: u64 },
}

impl Msg for VerifyError {
    fn key(&self) -> &'static str {
        match self {
            Self::Off => "verify.off",
            Self::LoginAgain => "verify.login_again",
            Self::GmailUsed => "verify.gmail_used",
            Self::TooManySends { .. } => "verify.too_many_sends",
            Self::NoGmail => "verify.no_gmail",
            Self::EmailOff => "verify.email_off",
            Self::OutOfRange { .. } => "verify.out_of_range",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::OutOfRange { field, min, max } => vec![
                ("field", field.clone()),
                ("min", min.to_string()),
                ("max", max.to_string()),
            ],
            Self::TooManySends { minutes } => vec![("minutes", minutes.to_string())],
            _ => vec![],
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum VerifyNotice {
    /// Trả lời đăng nhập của tài khoản chưa xác minh. Bản game mới hiện hộp xác minh thay câu này; bản cũ hiện câu này.
    NeedVerify,
    CodeSent {
        email: String,
    },
    Done,
}

impl Msg for VerifyNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::NeedVerify => "verify.need_verify",
            Self::CodeSent { .. } => "verify.code_sent",
            Self::Done => "verify.done",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::CodeSent { email } => vec![("email", email.clone())],
            _ => vec![],
        }
    }
}

/// Chữ trong thư mã xác minh; tên game, dòng cuối và lời chào dùng chung `RecoverMail`.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum VerifyMail {
    Subject,
    Heading,
    Intro,
    Expires { minutes: u64 },
    Ignore,
}

impl Msg for VerifyMail {
    fn key(&self) -> &'static str {
        match self {
            Self::Subject => "verify.mail.subject",
            Self::Heading => "verify.mail.heading",
            Self::Intro => "verify.mail.intro",
            Self::Expires { .. } => "verify.mail.expires",
            Self::Ignore => "verify.mail.ignore",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Expires { minutes } => vec![("minutes", minutes.to_string())],
            _ => vec![],
        }
    }
}
