//! Lời của đập trứng, mở rương. Câu: `crates/i18n/locales/open/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;
use crate::wallet::Currency;

/// Tên món lấy từ world.toml; `currency`: tên tiền (`names.currency.*`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum OpenError {
    NotOpenable {
        item: String,
    },
    /// Project đặt, theo câu Chế tạo của game gốc "Cần đạt cấp 51 mới chế tạo được Áo Bậc II".
    LevelToOpen {
        level: u16,
        item: String,
    },
    /// Game gốc: "cần 3 ô trống" trong mô tả trứng.
    NeedRoom {
        slots: usize,
    },
    LackFee {
        currency: Currency,
    },
}

impl Msg for OpenError {
    fn key(&self) -> &'static str {
        match self {
            Self::NotOpenable { .. } => "open.not_openable",
            Self::LevelToOpen { .. } => "open.level_to_open",
            Self::NeedRoom { .. } => "open.need_room",
            Self::LackFee { .. } => "open.lack_fee",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NotOpenable { item } => vec![("item", item.clone())],
            Self::LevelToOpen { level, item } => {
                vec![("level", level.to_string()), ("item", item.clone())]
            }
            Self::NeedRoom { slots } => vec![("slots", slots.to_string())],
            Self::LackFee { .. } => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::LackFee { currency } => vec![("currency", Box::new(*currency))],
            _ => Vec::new(),
        }
    }
}

/// `amount`, `fee`: số tiền đã viết thành chữ (`wallet::amount_text`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum OpenNotice {
    /// Quà trang bị không cường hoá.
    ReceivedGear {
        item: String,
    },
    ReceivedGearPlus {
        item: String,
        plus: u8,
    },
    ReceivedMoney {
        amount: String,
        currency: Currency,
    },
    Received {
        qty: u32,
        item: String,
    },
    /// Món phí 0 (project đặt: game gốc chưa đo).
    Opened {
        item: String,
    },
    /// Như game gốc: "Đập … thành công, trừ …".
    Smashed {
        item: String,
        fee: String,
        currency: Currency,
    },
}

impl Msg for OpenNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::ReceivedGear { .. } => "open.received_gear",
            Self::ReceivedGearPlus { .. } => "open.received_gear_plus",
            Self::ReceivedMoney { .. } => "open.received_money",
            Self::Received { .. } => "open.received",
            Self::Opened { .. } => "open.opened",
            Self::Smashed { .. } => "open.smashed",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::ReceivedGear { item } | Self::Opened { item } => vec![("item", item.clone())],
            Self::ReceivedGearPlus { item, plus } => {
                vec![("item", item.clone()), ("plus", plus.to_string())]
            }
            Self::ReceivedMoney { amount, .. } => vec![("amount", amount.clone())],
            Self::Received { qty, item } => vec![("qty", qty.to_string()), ("item", item.clone())],
            Self::Smashed { item, fee, .. } => vec![("item", item.clone()), ("fee", fee.clone())],
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::ReceivedMoney { currency, .. } | Self::Smashed { currency, .. } => {
                vec![("currency", Box::new(*currency))]
            }
            _ => Vec::new(),
        }
    }
}
