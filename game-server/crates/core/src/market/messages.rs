//! Lời của Chợ trời. Câu: `crates/i18n/locales/market/vi.toml`.
//!
//! Còn là câu ghép sẵn (`String`): lỗi và thư của `list_item`, `buy`, `extend`, `cancel`, `sale_mail`, `expired_mail`
//! và `GONE`, vì `game-storage` gọi chúng trong transaction và trả `Done = Result<Trade, String>`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum MarketError {
    NoCategory,
    NoSort,
    QueryTooLong { max: usize },
}

impl Msg for MarketError {
    fn key(&self) -> &'static str {
        match self {
            Self::NoCategory => "market.no_category",
            Self::NoSort => "market.no_sort",
            Self::QueryTooLong { .. } => "market.query_too_long",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::QueryTooLong { max } => vec![("max", max.to_string())],
            Self::NoCategory | Self::NoSort => Vec::new(),
        }
    }
}

/// Tên món lấy từ world.toml.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum MarketNotice {
    Listed,
    /// Thu hồi mà túi đầy: món về hòm thư [Đoán].
    CancelledToMail {
        item: String,
    },
    Cancelled {
        item: String,
    },
    Extended,
}

impl Msg for MarketNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Listed => "market.listed",
            Self::CancelledToMail { .. } => "market.cancelled_to_mail",
            Self::Cancelled { .. } => "market.cancelled",
            Self::Extended => "market.extended",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::CancelledToMail { item } | Self::Cancelled { item } => {
                vec![("item", item.clone())]
            }
            Self::Listed | Self::Extended => Vec::new(),
        }
    }
}

/// Chữ trong thân gói MarketInfo, MarketPage.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum MarketLabel {
    /// Luật chợ: `fee` đã viết thành chữ (`wallet::amount_text`).
    Rules {
        fee: String,
        hours: u64,
        percent: u64,
    },
    /// Mục `MINE`: món của chính mình.
    Selling,
}

impl Msg for MarketLabel {
    fn key(&self) -> &'static str {
        match self {
            Self::Rules { .. } => "market.rules",
            Self::Selling => "market.selling",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Rules {
                fee,
                hours,
                percent,
            } => vec![
                ("fee", fee.clone()),
                ("hours", hours.to_string()),
                ("percent", percent.to_string()),
            ],
            Self::Selling => Vec::new(),
        }
    }
}

/// Mục của chợ theo thứ tự client vẽ (mã mục = chỉ số trong `CATEGORIES`).
#[derive(Debug, Clone, Copy, PartialEq, Eq, EnumIter)]
pub enum MarketCategory {
    Weapon,
    Hat,
    Shoes,
    Armor,
    Necklace,
    Ring,
    Other,
    Gems,
    Supplies,
}

impl Msg for MarketCategory {
    fn key(&self) -> &'static str {
        match self {
            Self::Weapon => "market.category.weapon",
            Self::Hat => "market.category.hat",
            Self::Shoes => "market.category.shoes",
            Self::Armor => "market.category.armor",
            Self::Necklace => "market.category.necklace",
            Self::Ring => "market.category.ring",
            Self::Other => "market.category.other",
            Self::Gems => "market.category.gems",
            Self::Supplies => "market.category.supplies",
        }
    }
}
