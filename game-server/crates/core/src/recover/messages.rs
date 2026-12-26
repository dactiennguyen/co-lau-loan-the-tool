//! Lời của Quên mật khẩu (docs/rules/recover.md). Câu: `crates/i18n/locales/recover/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

use super::MailProvider;

/// Lỗi cho người chơi (trang web) và cho quản trị viên (trang Gửi email).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum RecoverError {
    /// Công tắc trên trang quản trị đang tắt, hay chưa có key / địa chỉ gửi.
    Off,
    UsernameEmpty,
    NoAccount,
    /// Tài khoản không có Gmail hợp lệ (tài khoản cũ giữ số điện thoại ở cột này).
    NoEmail,
    /// Gửi lại quá sớm.
    TooSoon {
        secs: u64,
    },
    /// Bảng mã đầy (`CODES_MAX` tài khoản xin mã trong giờ): không nhận tài khoản mới cho tới khi có dòng hết hạn.
    Busy,
    /// Mọi dịch vụ gửi thư đang bật đều từ chối hay không trả lời.
    SendFailed,
    CodeEmpty,
    CodeWrong,
    CodeExpired,
    TooManyWrong,
    /// Tài khoản đã xin đủ số mã, hay nhập sai mã đủ số lần, của hôm nay (`SENDS_PER_DAY`, `WRONG_PER_DAY`).
    DayLimit,
    /// IP đã xin đủ số mã của giờ này (`SENDS_PER_IP_HOUR`). `minutes`: phút còn phải chờ (làm tròn lên).
    IpLimited {
        minutes: u64,
    },
    /// Trang quản trị: key sai độ dài.
    ApiKeyLength {
        min: usize,
        max: usize,
    },
    ApiKeyChars,
    /// Bật một dịch vụ (hay gửi thử qua nó) khi chưa có key của nó.
    NoApiKey {
        provider: MailProvider,
    },
    /// Bật gửi thư (hay gửi thử) khi chưa bật dịch vụ nào.
    NoProvider,
    /// Trang quản trị: độ ưu tiên ngoài 1..=max.
    PriorityRange {
        max: u8,
    },
    /// Trang quản trị: giới hạn thư mỗi ngày / tháng quá lớn.
    SendLimitRange {
        max: u32,
    },
    FromInvalid,
    /// Gửi thử tới địa chỉ sai.
    TestToInvalid,
}

impl Msg for RecoverError {
    fn key(&self) -> &'static str {
        match self {
            Self::Off => "recover.off",
            Self::UsernameEmpty => "recover.username_empty",
            Self::NoAccount => "recover.no_account",
            Self::NoEmail => "recover.no_email",
            Self::TooSoon { .. } => "recover.too_soon",
            Self::SendFailed => "recover.send_failed",
            Self::CodeEmpty => "recover.code_empty",
            Self::CodeWrong => "recover.code_wrong",
            Self::CodeExpired => "recover.code_expired",
            Self::TooManyWrong => "recover.too_many_wrong",
            Self::DayLimit => "recover.day_limit",
            Self::IpLimited { .. } => "recover.ip_limited",
            Self::Busy => "recover.busy",
            Self::ApiKeyLength { .. } => "recover.api_key_length",
            Self::ApiKeyChars => "recover.api_key_chars",
            Self::NoApiKey { .. } => "recover.no_api_key",
            Self::NoProvider => "recover.no_provider",
            Self::PriorityRange { .. } => "recover.priority_range",
            Self::SendLimitRange { .. } => "recover.send_limit_range",
            Self::FromInvalid => "recover.from_invalid",
            Self::TestToInvalid => "recover.test_to_invalid",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::TooSoon { secs } => vec![("secs", secs.to_string())],
            Self::IpLimited { minutes } => vec![("minutes", minutes.to_string())],
            Self::ApiKeyLength { min, max } => {
                vec![("min", min.to_string()), ("max", max.to_string())]
            }
            Self::NoApiKey { provider } => vec![("provider", provider.name().to_string())],
            Self::PriorityRange { max } => vec![("max", max.to_string())],
            Self::SendLimitRange { max } => vec![("max", max.to_string())],
            _ => vec![],
        }
    }
}

/// Chữ trong thư gửi đi. Một thư = khung HTML chung (`crates/server/src/email/mail.html`) + các câu dưới đây; bản chữ
/// thường ghép đúng các câu đó theo thứ tự.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum RecoverMail {
    Subject,
    /// Tên game ở đầu và cuối thư.
    Brand,
    /// Khẩu hiệu dưới tên game ở đầu thư (như web).
    Tagline,
    /// Dòng ẩn mà hộp thư hiện ngay sau tiêu đề.
    Preheader {
        code: String,
        minutes: u64,
    },
    Heading,
    Greeting {
        username: String,
    },
    /// Câu ngay trên ô mã.
    Intro,
    Expires {
        minutes: u64,
    },
    Ignore,
    /// Dòng nhỏ cuối thư.
    Footer,
    TestSubject,
    TestHeading,
    TestBody,
}

impl Msg for RecoverMail {
    fn key(&self) -> &'static str {
        match self {
            Self::Subject => "recover.mail.subject",
            Self::Brand => "recover.mail.brand",
            Self::Tagline => "recover.mail.tagline",
            Self::Preheader { .. } => "recover.mail.preheader",
            Self::Heading => "recover.mail.heading",
            Self::Greeting { .. } => "recover.mail.greeting",
            Self::Intro => "recover.mail.intro",
            Self::Expires { .. } => "recover.mail.expires",
            Self::Ignore => "recover.mail.ignore",
            Self::Footer => "recover.mail.footer",
            Self::TestSubject => "recover.mail.test_subject",
            Self::TestHeading => "recover.mail.test_heading",
            Self::TestBody => "recover.mail.test_body",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Preheader { code, minutes } => {
                vec![("code", code.clone()), ("minutes", minutes.to_string())]
            }
            Self::Greeting { username } => vec![("username", username.clone())],
            Self::Expires { minutes } => vec![("minutes", minutes.to_string())],
            _ => vec![],
        }
    }
}
