//! Lời của Phúc lợi. Câu: `crates/i18n/locales/welfare/vi.toml`.

use strum::EnumIter;

use super::{CHECK_IN, LEVEL, MONTH, ONLINE};
use crate::action::{GameError, Msg};

/// Tên một phần của bảng Phúc lợi (gói WelfareInfo, lời "Không có mốc … trong …").
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, EnumIter)]
pub enum PartName {
    #[default]
    CheckIn,
    Month,
    Level,
    Online,
}

impl PartName {
    pub fn of(part: u8) -> Option<Self> {
        match part {
            CHECK_IN => Some(Self::CheckIn),
            MONTH => Some(Self::Month),
            LEVEL => Some(Self::Level),
            ONLINE => Some(Self::Online),
            _ => None,
        }
    }
}

impl Msg for PartName {
    fn key(&self) -> &'static str {
        match self {
            Self::CheckIn => "welfare.part_check_in",
            Self::Month => "welfare.part_month",
            Self::Level => "welfare.part_level",
            Self::Online => "welfare.part_online",
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum WelfareError {
    Closed,
    NoPart {
        part: u8,
    },
    NoMilestone {
        id: u32,
        part: PartName,
    },
    /// Túi không đủ chỗ cho quà (cùng câu với thư, `mail::FULL_BAG`).
    FullBag,
}

impl Msg for WelfareError {
    fn key(&self) -> &'static str {
        match self {
            Self::Closed => "welfare.closed",
            Self::NoPart { .. } => "welfare.no_part",
            Self::NoMilestone { .. } => "welfare.no_milestone",
            Self::FullBag => "welfare.full_bag",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NoPart { part } => vec![("part", part.to_string())],
            Self::NoMilestone { id, .. } => vec![("id", id.to_string())],
            Self::Closed | Self::FullBag => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::NoMilestone { part, .. } => vec![("name", Box::new(*part))],
            Self::Closed | Self::NoPart { .. } | Self::FullBag => Vec::new(),
        }
    }
}

/// Thông báo, cũng là chữ của gói WelfareResult. `gift`: quà đã viết thành chữ (`Gift::text`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum WelfareNotice {
    Checked,
    Already,
    NotYet,
    Nothing,
    CheckedIn {
        day: u32,
        gift: String,
    },
    MonthReward {
        need: u32,
        gift: String,
    },
    Claimed {
        n: u32,
    },
    /// Nhận được một phần; `reason`: lý do của mốc đầu tiên không nhận được.
    ClaimedSome {
        n: u32,
        skipped: u32,
        reason: Box<GameError>,
    },
    /// Không trao được quà (túi đầy, Xu khóa vượt trần): câu của lỗi, gửi như thông báo vì phần đã trao vẫn giữ.
    Refused {
        reason: Box<GameError>,
    },
}

impl Msg for WelfareNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Checked => "welfare.checked",
            Self::Already => "welfare.already",
            Self::NotYet => "welfare.not_yet",
            Self::Nothing => "welfare.nothing",
            Self::CheckedIn { .. } => "welfare.checked_in",
            Self::MonthReward { .. } => "welfare.month_reward",
            Self::Claimed { .. } => "welfare.claimed",
            Self::ClaimedSome { .. } => "welfare.claimed_some",
            Self::Refused { reason } => reason.key(),
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::CheckedIn { day, gift } => vec![("day", day.to_string()), ("gift", gift.clone())],
            Self::MonthReward { need, gift } => {
                vec![("need", need.to_string()), ("gift", gift.clone())]
            }
            Self::Claimed { n } => vec![("n", n.to_string())],
            Self::ClaimedSome { n, skipped, .. } => {
                vec![("n", n.to_string()), ("skipped", skipped.to_string())]
            }
            Self::Refused { reason } => reason.args(),
            Self::Checked | Self::Already | Self::NotYet | Self::Nothing => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::ClaimedSome { reason, .. } => vec![("reason", Box::new(reason.as_ref()))],
            Self::Refused { reason } => reason.nested(),
            _ => Vec::new(),
        }
    }
}
