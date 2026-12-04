//! Lời của cửa hàng NPC và Đổi lượng. Câu: `crates/i18n/locales/shops/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;
use crate::wallet::Currency;

/// Tên NPC, món lấy từ world.toml; `currency`: tên tiền (`names.currency.*`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ShopsError {
    NoShop,
    NoRow,
    BadQty,
    NotEnough {
        currency: Currency,
    },
    NoExchange {
        npc: String,
    },
    ComeCloser {
        npc: String,
    },
    NoOption,
    /// Admin vừa đổi cửa hàng hay Đổi Lượng sau lúc client mở (gói Buy không có giá, nên không mua theo giá mới mà
    /// người chơi chưa thấy).
    Stale,
}

impl Msg for ShopsError {
    fn key(&self) -> &'static str {
        match self {
            Self::NoShop => "shops.no_shop",
            Self::NoRow => "shops.no_row",
            Self::BadQty => "shops.bad_qty",
            Self::NotEnough { .. } => "shops.not_enough",
            Self::NoExchange { .. } => "shops.no_exchange",
            Self::ComeCloser { .. } => "shops.come_closer",
            Self::NoOption => "shops.no_option",
            Self::Stale => "shops.stale",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NoExchange { npc } | Self::ComeCloser { npc } => vec![("npc", npc.clone())],
            Self::NotEnough { .. }
            | Self::NoShop
            | Self::NoRow
            | Self::BadQty
            | Self::NoOption
            | Self::Stale => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::NotEnough { currency } => vec![("currency", Box::new(*currency))],
            _ => Vec::new(),
        }
    }
}

/// Thông báo, và chữ trong gói (tên cửa hàng, lời và nút của menu Đổi lượng).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ShopsNotice {
    Bought {
        qty: u16,
        item: String,
    },
    /// `amount`: số tiền đã viết thành chữ (`wallet::amount_text`).
    Exchanged {
        amount: String,
        currency: Currency,
    },
    /// Tên cửa hàng `shop = [...]` của NPC (gói ShopList).
    NpcShopName,
    /// Lời NPC của menu Đổi lượng.
    ExchangeText,
    /// Nút một dòng đổi của menu Đổi lượng; `amount` đã viết thành chữ (`wallet::amount_text`).
    ExchangeLabel {
        luong: u64,
        amount: String,
        currency: Currency,
    },
}

impl Msg for ShopsNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Bought { .. } => "shops.bought",
            Self::Exchanged { .. } => "shops.exchanged",
            Self::NpcShopName => "shops.npc_shop_name",
            Self::ExchangeText => "shops.exchange_text",
            Self::ExchangeLabel { .. } => "shops.exchange_label",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Bought { qty, item } => vec![("qty", qty.to_string()), ("item", item.clone())],
            Self::Exchanged { amount, .. } => vec![("amount", amount.clone())],
            Self::ExchangeLabel { luong, amount, .. } => {
                vec![("luong", luong.to_string()), ("amount", amount.clone())]
            }
            Self::NpcShopName | Self::ExchangeText => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Exchanged { currency, .. } | Self::ExchangeLabel { currency, .. } => {
                vec![("currency", Box::new(*currency))]
            }
            Self::Bought { .. } | Self::NpcShopName | Self::ExchangeText => Vec::new(),
        }
    }
}
