//! Lời của Chợ trời. Câu: `crates/i18n/locales/market/vi.toml`.
//!
//! Thư của Chợ trời (`MarketMail`) được dịch lúc tạo thư bằng hàm `Translate` mà server, admin truyền xuống storage:
//! database lưu câu đã dịch.

use strum::EnumIter;

use crate::action::Msg;
use crate::wallet::Currency;

/// `min`, `max` của `BadPrice`: số đã viết thành chữ (`wallet::amount_text`); `currency`: tiền của giá (Xu, Ken).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum MarketError {
    NoCategory,
    NoSort,
    QueryTooLong {
        max: usize,
    },
    BadPrice {
        min: String,
        max: String,
        currency: Currency,
    },
    /// Mã tiền của MarketSell không phải Xu hay Ken.
    NoCurrency,
    /// `luong_enabled` tắt: không đăng bán bằng Ken.
    LuongOff,
    /// Ô túi trống khi đăng bán.
    NoBagItem,
    NotEnoughQty,
    /// Món khoá hay không còn trong world.toml.
    NotListable,
    TooManyListings {
        max: usize,
    },
    OwnListing,
    /// Món đã bán, đã thu hồi hay hết hạn.
    Gone,
}

impl Msg for MarketError {
    fn key(&self) -> &'static str {
        match self {
            Self::NoCategory => "market.no_category",
            Self::NoSort => "market.no_sort",
            Self::QueryTooLong { .. } => "market.query_too_long",
            Self::BadPrice { .. } => "market.bad_price",
            Self::NoCurrency => "market.no_currency",
            Self::LuongOff => "market.luong_off",
            Self::NoBagItem => "market.no_bag_item",
            Self::NotEnoughQty => "market.not_enough_qty",
            Self::NotListable => "market.not_listable",
            Self::TooManyListings { .. } => "market.too_many_listings",
            Self::OwnListing => "market.own_listing",
            Self::Gone => "market.gone",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::QueryTooLong { max } | Self::TooManyListings { max } => {
                vec![("max", max.to_string())]
            }
            Self::BadPrice { min, max, .. } => vec![("min", min.clone()), ("max", max.clone())],
            Self::NoCategory
            | Self::NoCurrency
            | Self::LuongOff
            | Self::NoSort
            | Self::NoBagItem
            | Self::NotEnoughQty
            | Self::NotListable
            | Self::OwnListing
            | Self::Gone => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::BadPrice { currency, .. } => vec![("currency", Box::new(*currency))],
            _ => Vec::new(),
        }
    }
}

/// Tiêu đề và nội dung thư Chợ trời gửi. `item`: tên trong world.toml; `price`, `fee`, `net`: số đã viết thành chữ
/// (`wallet::amount_text`); `currency`: tiền của tin (Xu, Ken).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum MarketMail {
    CancelTitle,
    /// Thu hồi mà túi đầy.
    CancelBody {
        item: String,
        qty: u16,
    },
    SoldTitle,
    SoldBody {
        item: String,
        qty: u16,
        price: String,
        percent: u64,
        fee: String,
        net: String,
        currency: Currency,
    },
    ExpiredTitle,
    ExpiredBody {
        item: String,
        qty: u16,
    },
    /// Quản trị viên gỡ tin.
    RemovedTitle,
    RemovedBody {
        item: String,
        qty: u16,
    },
}

impl Msg for MarketMail {
    fn key(&self) -> &'static str {
        match self {
            Self::CancelTitle => "market.mail.cancel_title",
            Self::CancelBody { .. } => "market.mail.cancel_body",
            Self::SoldTitle => "market.mail.sold_title",
            Self::SoldBody { .. } => "market.mail.sold_body",
            Self::ExpiredTitle => "market.mail.expired_title",
            Self::ExpiredBody { .. } => "market.mail.expired_body",
            Self::RemovedTitle => "market.mail.removed_title",
            Self::RemovedBody { .. } => "market.mail.removed_body",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::CancelBody { item, qty }
            | Self::ExpiredBody { item, qty }
            | Self::RemovedBody { item, qty } => {
                vec![("item", item.clone()), ("qty", qty.to_string())]
            }
            Self::SoldBody {
                item,
                qty,
                price,
                percent,
                fee,
                net,
                ..
            } => vec![
                ("item", item.clone()),
                ("qty", qty.to_string()),
                ("price", price.clone()),
                ("percent", percent.to_string()),
                ("fee", fee.clone()),
                ("net", net.clone()),
            ],
            Self::CancelTitle | Self::SoldTitle | Self::ExpiredTitle | Self::RemovedTitle => {
                Vec::new()
            }
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::SoldBody { currency, .. } => vec![("currency", Box::new(*currency))],
            _ => Vec::new(),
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
