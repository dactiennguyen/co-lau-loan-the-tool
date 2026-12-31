//! Lời của Thập Nhị Ải. Câu: `crates/i18n/locales/trials/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum TrialError {
    Closed,
    LevelTooLow {
        need: u16,
    },
    /// Chưa xuất trận hay lượt leo đã xong.
    NoRun,
    /// Đang có lượt leo dở mà lại xuất trận.
    AlreadyRunning,
    /// Hôm nay đã leo xong.
    DoneToday,
    /// Chưa hết lượt, đã nhận, hay đã sang ngày khác.
    NoGifts,
    /// Đã hết số lần trả Kim đánh tiếp ở ải này.
    NoContinues,
    /// Quản trị vừa đổi giá đánh tiếp, khác giá người chơi đã đồng ý.
    PriceChanged,
    /// Gói không hợp với bước hiện tại (chọn thẻ lúc chưa thắng…).
    WrongStep,
    NoSuchCard,
    /// Tay đã đầy mà chưa chọn thẻ phải bỏ.
    HandFull,
    /// Đấu Trường, Tranh Bá, Tiễu phỉ, Công thành.
    NotHere,
    NoPotions,
}

impl Msg for TrialError {
    fn key(&self) -> &'static str {
        match self {
            Self::Closed => "trials.closed",
            Self::LevelTooLow { .. } => "trials.level_too_low",
            Self::NoRun => "trials.no_run",
            Self::AlreadyRunning => "trials.already_running",
            Self::DoneToday => "trials.done_today",
            Self::NoGifts => "trials.no_gifts",
            Self::NoContinues => "trials.no_continues",
            Self::PriceChanged => "trials.price_changed",
            Self::WrongStep => "trials.wrong_step",
            Self::NoSuchCard => "trials.no_such_card",
            Self::HandFull => "trials.hand_full",
            Self::NotHere => "trials.not_here",
            Self::NoPotions => "trials.no_potions",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::LevelTooLow { need } => vec![("need", need.to_string())],
            Self::Closed
            | Self::NoRun
            | Self::AlreadyRunning
            | Self::DoneToday
            | Self::NoGifts
            | Self::NoContinues
            | Self::PriceChanged
            | Self::WrongStep
            | Self::NoSuchCard
            | Self::HandFull
            | Self::NotHere
            | Self::NoPotions => Vec::new(),
        }
    }
}

/// Báo khi vào lại sau lúc rớt mạng giữa trận.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum TrialNotice {
    /// Đánh lại ải đó; `left`: còn được đánh lại bao nhiêu lần nữa.
    Replay { left: u32 },
    /// Hết số lần đánh lại nên tính là thua ải đó.
    Dropped,
}

impl Msg for TrialNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Replay { .. } => "trials.replay",
            Self::Dropped => "trials.dropped",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Replay { left } => vec![("left", left.to_string())],
            Self::Dropped => Vec::new(),
        }
    }
}
