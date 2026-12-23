//! Lời của thông báo hẹn giờ (trang quản trị). Câu: `crates/i18n/locales/announce/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Thông báo hẹn giờ không lưu được (API quản trị trả 400, 404, 409). [project]
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum AnnounceError {
    EmptyText,
    TextTooLong {
        max: usize,
    },
    EveryRange {
        min: u32,
        max: u32,
    },
    /// Giờ hằng ngày không phải `HH:MM`.
    BadTime,
    EndForOnce,
    EndBeforeStart,
    StartPassed,
    EndPassed,
    NeedMailTitle,
    MailTitleTooLong {
        max: usize,
    },
    TooMany {
        max: usize,
    },
    NotFound {
        id: u64,
    },
    /// `repeat` không phải `once`, `every`, `daily`, hay thiếu số đi kèm.
    BadRepeat,
}

impl Msg for AnnounceError {
    fn key(&self) -> &'static str {
        match self {
            Self::EmptyText => "announce.empty_text",
            Self::TextTooLong { .. } => "announce.text_too_long",
            Self::EveryRange { .. } => "announce.every_range",
            Self::BadTime => "announce.bad_time",
            Self::EndForOnce => "announce.end_for_once",
            Self::EndBeforeStart => "announce.end_before_start",
            Self::StartPassed => "announce.start_passed",
            Self::EndPassed => "announce.end_passed",
            Self::NeedMailTitle => "announce.need_mail_title",
            Self::MailTitleTooLong { .. } => "announce.mail_title_too_long",
            Self::TooMany { .. } => "announce.too_many",
            Self::NotFound { .. } => "announce.not_found",
            Self::BadRepeat => "announce.bad_repeat",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::TextTooLong { max } | Self::MailTitleTooLong { max } | Self::TooMany { max } => {
                vec![("max", max.to_string())]
            }
            Self::EveryRange { min, max } => {
                vec![("min", min.to_string()), ("max", max.to_string())]
            }
            Self::NotFound { id } => vec![("id", id.to_string())],
            Self::EmptyText
            | Self::BadTime
            | Self::EndForOnce
            | Self::EndBeforeStart
            | Self::StartPassed
            | Self::EndPassed
            | Self::NeedMailTitle
            | Self::BadRepeat => Vec::new(),
        }
    }
}
