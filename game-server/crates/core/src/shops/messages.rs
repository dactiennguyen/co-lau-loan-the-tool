//! Lời của cửa hàng NPC và Đổi lượng. Câu: `crates/i18n/locales/shops/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Tên NPC, món lấy từ world.toml; `currency` là tên tiền (`Currency::name`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ShopsError {
    NoShop,
    NoRow,
    BadQty,
    NotEnough { currency: String },
    BagFull,
    NoExchange { npc: String },
    ComeCloser { npc: String },
    NoOption,
}

impl Msg for ShopsError {
    fn key(&self) -> &'static str {
        match self {
            Self::NoShop => "shops.no_shop",
            Self::NoRow => "shops.no_row",
            Self::BadQty => "shops.bad_qty",
            Self::NotEnough { .. } => "shops.not_enough",
            Self::BagFull => "shops.bag_full",
            Self::NoExchange { .. } => "shops.no_exchange",
            Self::ComeCloser { .. } => "shops.come_closer",
            Self::NoOption => "shops.no_option",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NotEnough { currency } => vec![("currency", currency.clone())],
            Self::NoExchange { npc } | Self::ComeCloser { npc } => vec![("npc", npc.clone())],
            Self::NoShop | Self::NoRow | Self::BadQty | Self::BagFull | Self::NoOption => {
                Vec::new()
            }
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ShopsNotice {
    Bought {
        qty: u16,
        item: String,
    },
    /// `amount`: số tiền đã viết thành chữ (`wallet::amount_text`), `currency`: tên tiền.
    Exchanged {
        amount: String,
        currency: String,
    },
}

impl Msg for ShopsNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Bought { .. } => "shops.bought",
            Self::Exchanged { .. } => "shops.exchanged",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Bought { qty, item } => vec![("qty", qty.to_string()), ("item", item.clone())],
            Self::Exchanged { amount, currency } => {
                vec![("amount", amount.clone()), ("currency", currency.clone())]
            }
        }
    }
}
