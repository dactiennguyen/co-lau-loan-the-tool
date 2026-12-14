//! Lời của Ủng hộ (khoá `donate.*`, `crates/i18n/locales/donate/vi.toml`). Thư cảm ơn (`DonateText`) được dịch lúc tạo
//! thư: database lưu câu đã dịch.

use strum::EnumIter;

use crate::action::Msg;

/// Từ chối của webhook (dịch vụ ngân hàng đọc) và của trang quản trị.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum DonateError {
    /// Chưa có khoá webhook (trang quản trị hay `GAME_PUBLIC_DONATE_SECRET`).
    WebhookOff,
    BadSignature,
    /// Không có giao dịch mã này.
    NoDonation {
        id: u64,
    },
    /// Giao dịch đã có người nhận hay đã gửi quà: không chọn người nhận khác được.
    NotAssignable {
        status: String,
    },
    /// Giao dịch không ở trạng thái gửi lại được.
    NotRetryable {
        status: String,
    },
    /// Giao dịch đã gửi quà hay đã bỏ qua: không bỏ qua được nữa.
    NotIgnorable {
        status: String,
    },
    /// Dòng lỗi đã có nhân vật: thư có thể đã tới (lỗi sau khi gửi), phải gửi lại thay vì bỏ qua.
    MaybeSent,
    NoAccount {
        username: String,
    },
    NoCharacter {
        username: String,
    },
    LuongTooMuch {
        max: u64,
    },
    NoteTooLong {
        max: usize,
    },
    /// Khoá webhook dài ngoài khoảng cho phép.
    WebhookKeyLength {
        min: usize,
        max: usize,
    },
    /// Khoá webhook có ký tự không phải ASCII thấy được.
    WebhookKeyChars,
}

impl Msg for DonateError {
    fn key(&self) -> &'static str {
        match self {
            Self::WebhookOff => "donate.webhook_off",
            Self::BadSignature => "donate.bad_signature",
            Self::NoDonation { .. } => "donate.no_donation",
            Self::NotAssignable { .. } => "donate.not_assignable",
            Self::NotRetryable { .. } => "donate.not_retryable",
            Self::NotIgnorable { .. } => "donate.not_ignorable",
            Self::MaybeSent => "donate.maybe_sent",
            Self::NoAccount { .. } => "donate.no_account",
            Self::NoCharacter { .. } => "donate.no_character",
            Self::LuongTooMuch { .. } => "donate.luong_too_much",
            Self::NoteTooLong { .. } => "donate.note_too_long",
            Self::WebhookKeyLength { .. } => "donate.webhook_key_length",
            Self::WebhookKeyChars => "donate.webhook_key_chars",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NoDonation { id } => vec![("id", id.to_string())],
            Self::NotAssignable { status }
            | Self::NotRetryable { status }
            | Self::NotIgnorable { status } => vec![("status", status.clone())],
            Self::NoAccount { username } | Self::NoCharacter { username } => {
                vec![("username", username.clone())]
            }
            Self::LuongTooMuch { max } => vec![("max", max.to_string())],
            Self::NoteTooLong { max } => vec![("max", max.to_string())],
            Self::WebhookKeyLength { min, max } => {
                vec![("min", min.to_string()), ("max", max.to_string())]
            }
            Self::WebhookOff | Self::BadSignature | Self::MaybeSent | Self::WebhookKeyChars => {
                Vec::new()
            }
        }
    }
}

/// Thư cảm ơn, thư quà mốc tích luỹ và Notice khi Ken được cộng thẳng (`DonateRules::via_mail` tắt). `amount`: số đồng đã
/// viết thành chữ (`wallet::amount_text`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum DonateText {
    MailTitle,
    MailBody {
        amount: String,
    },
    /// Lần ủng hộ trong đợt khuyến mại `promo` (tên đợt của cấu hình).
    MailBodyPromo {
        amount: String,
        promo: String,
    },
    MilestoneTitle,
    /// `amount`: mốc tổng ủng hộ vừa đạt.
    MilestoneBody {
        amount: String,
    },
    /// Notice cho người đang online khi Ken được cộng thẳng.
    Credited {
        amount: String,
        luong: String,
    },
    /// Như `Credited`, lần ủng hộ trong đợt khuyến mại `promo`.
    CreditedPromo {
        amount: String,
        luong: String,
        promo: String,
    },
}

impl Msg for DonateText {
    fn key(&self) -> &'static str {
        match self {
            Self::MailTitle => "donate.mail.title",
            Self::MailBody { .. } => "donate.mail.body",
            Self::MailBodyPromo { .. } => "donate.mail.body_promo",
            Self::MilestoneTitle => "donate.mail.milestone_title",
            Self::MilestoneBody { .. } => "donate.mail.milestone_body",
            Self::Credited { .. } => "donate.notice.credited",
            Self::CreditedPromo { .. } => "donate.notice.credited_promo",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::MailTitle | Self::MilestoneTitle => Vec::new(),
            Self::MailBody { amount } | Self::MilestoneBody { amount } => {
                vec![("amount", amount.clone())]
            }
            Self::MailBodyPromo { amount, promo } => {
                vec![("amount", amount.clone()), ("promo", promo.clone())]
            }
            Self::Credited { amount, luong } => {
                vec![("amount", amount.clone()), ("luong", luong.clone())]
            }
            Self::CreditedPromo {
                amount,
                luong,
                promo,
            } => vec![
                ("amount", amount.clone()),
                ("luong", luong.clone()),
                ("promo", promo.clone()),
            ],
        }
    }
}
