//! Lời của đồ rơi trên đất (nhặt đồ). Câu: `crates/i18n/locales/drops/vi.toml` (docs/rules/drops.md).

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, Copy, PartialEq, Eq, EnumIter)]
pub enum GroundError {
    /// Món đã có người nhặt, hết hạn hay không có.
    Gone,
    /// Còn trong thời gian giữ cho người hạ quái.
    NotYours,
    /// Túi đầy [Đo: 373 lần trong log app 01–27/11]. Chế tạo dùng cùng câu.
    BagFull,
}

impl Msg for GroundError {
    fn key(&self) -> &'static str {
        match self {
            Self::Gone => "drops.gone",
            Self::NotYours => "drops.not_yours",
            Self::BagFull => "drops.bag_full",
        }
    }
}

/// Tên món lấy từ world.toml (tiền: tên tiền).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum GroundNotice {
    Received {
        item: String,
    },
    ReceivedMany {
        qty: u32,
        item: String,
    },
    /// `amount`: số tiền đã viết thành chữ (`wallet::amount_text`), `currency`: tên tiền.
    ReceivedMoney {
        amount: String,
        currency: String,
    },
}

impl Msg for GroundNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Received { .. } => "drops.received",
            Self::ReceivedMany { .. } => "drops.received_many",
            Self::ReceivedMoney { .. } => "drops.received_money",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Received { item } => vec![("item", item.clone())],
            Self::ReceivedMany { qty, item } => {
                vec![("qty", qty.to_string()), ("item", item.clone())]
            }
            Self::ReceivedMoney { amount, currency } => {
                vec![("amount", amount.clone()), ("currency", currency.clone())]
            }
        }
    }
}
