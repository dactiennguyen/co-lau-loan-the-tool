//! Lời của Mốc tiêu Kim. Câu: `crates/i18n/locales/spend/vi.toml`. Nhận quà dùng chung lời của Phúc lợi (`WelfareNotice`).

use strum::EnumIter;

use super::Source;
use crate::action::{List, Msg};
use crate::wallet::amount_text;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum SpendError {
    /// Ngoài đợt.
    Closed,
    NoMilestone {
        id: u32,
    },
}

impl Msg for SpendError {
    fn key(&self) -> &'static str {
        match self {
            Self::Closed => "spend.closed",
            Self::NoMilestone { .. } => "spend.no_milestone",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Closed => Vec::new(),
            Self::NoMilestone { id } => vec![("id", id.to_string())],
        }
    }
}

/// Tên một việc được tính, trong `SpendText::Note`.
impl Msg for Source {
    fn key(&self) -> &'static str {
        match self {
            Self::Shop => "spend.source_shop",
            Self::Smith => "spend.source_smith",
            Self::Open => "spend.source_open",
            Self::Craft => "spend.source_craft",
            Self::Exchange => "spend.source_exchange",
            Self::Snow => "spend.source_snow",
        }
    }
}

/// Chữ của thư trả quà (ghi vào database lúc gửi) và dòng ghi chú trong gói SpendInfo.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum SpendText {
    MailTitle { need: u32 },
    MailBody { need: u32 },
    Note { sources: List<Source> },
}

impl Msg for SpendText {
    fn key(&self) -> &'static str {
        match self {
            Self::MailTitle { .. } => "spend.mail_title",
            Self::MailBody { .. } => "spend.mail_body",
            Self::Note { .. } => "spend.note",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::MailTitle { need } | Self::MailBody { need } => {
                vec![("need", amount_text(*need as u64))]
            }
            Self::Note { .. } => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Note { sources } => vec![("sources", Box::new(sources))],
            _ => Vec::new(),
        }
    }
}
