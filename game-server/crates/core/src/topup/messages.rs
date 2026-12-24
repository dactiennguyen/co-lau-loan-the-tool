//! Lời của Mốc nạp. Câu: `crates/i18n/locales/topup/vi.toml`. Nhận quà dùng chung lời của Phúc lợi (`WelfareNotice`).

use strum::EnumIter;

use crate::action::Msg;
use crate::wallet::amount_text;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum TopupError {
    /// Ngoài đợt.
    Closed,
    NoMilestone {
        id: u32,
    },
}

impl Msg for TopupError {
    fn key(&self) -> &'static str {
        match self {
            Self::Closed => "topup.closed",
            Self::NoMilestone { .. } => "topup.no_milestone",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Closed => Vec::new(),
            Self::NoMilestone { id } => vec![("id", id.to_string())],
        }
    }
}

/// Chữ của thư trả quà (ghi vào database lúc gửi) và dòng ghi chú trong gói TopupInfo.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum TopupText {
    MailTitle { need: u32 },
    MailBody { need: u32 },
    Note,
}

impl Msg for TopupText {
    fn key(&self) -> &'static str {
        match self {
            Self::MailTitle { .. } => "topup.mail_title",
            Self::MailBody { .. } => "topup.mail_body",
            Self::Note => "topup.note",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::MailTitle { need } | Self::MailBody { need } => {
                vec![("need", amount_text(*need as u64))]
            }
            Self::Note => Vec::new(),
        }
    }
}
