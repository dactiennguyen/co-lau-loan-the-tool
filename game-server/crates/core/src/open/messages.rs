//! Lời của đập trứng, mở rương. Câu: `crates/i18n/locales/open/vi.toml`.

use strum::EnumIter;

use crate::action::{GameError, List, Msg};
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
    /// Hộp chọn loại đồ mở bằng OpenItem: client chưa có cửa sổ chọn.
    ChooseNeedsUpdate {
        item: String,
    },
    /// Hộp không có loại đã chọn cho nhân vật (bảng vừa đổi).
    NotOffered,
    /// Hộp chọn món mở bằng OpenItem: client chưa có cửa sổ chọn món.
    PickNeedsUpdate {
        item: String,
    },
    /// Hộp không còn món đã chọn (bảng vừa đổi).
    NotPickable,
}

impl Msg for OpenError {
    fn key(&self) -> &'static str {
        match self {
            Self::NotOpenable { .. } => "open.not_openable",
            Self::LevelToOpen { .. } => "open.level_to_open",
            Self::NeedRoom { .. } => "open.need_room",
            Self::LackFee { .. } => "open.lack_fee",
            Self::ChooseNeedsUpdate { .. } => "open.choose_needs_update",
            Self::NotOffered => "open.not_offered",
            Self::PickNeedsUpdate { .. } => "open.pick_needs_update",
            Self::NotPickable => "open.not_pickable",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NotOpenable { item }
            | Self::ChooseNeedsUpdate { item }
            | Self::PickNeedsUpdate { item } => {
                vec![("item", item.clone())]
            }
            Self::LevelToOpen { level, item } => {
                vec![("level", level.to_string()), ("item", item.clone())]
            }
            Self::NeedRoom { slots } => vec![("slots", slots.to_string())],
            Self::LackFee { .. } | Self::NotOffered | Self::NotPickable => Vec::new(),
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
    /// Mở nhiều (project đặt): quà đã gộp, "Nhận: 3 × Huyết Thạch, 1.250 Xu".
    ReceivedMany {
        list: List<OpenRow>,
    },
    /// Mở nhiều món phí 0: "Mở 5 Rương Đá Nâng Cấp thành công".
    OpenedMany {
        count: u32,
        item: String,
    },
    /// Mở nhiều: "Đập 5 Trứng Gà thành công, trừ 2.500 Xu" (`fee`: tổng phí).
    SmashedMany {
        count: u32,
        item: String,
        fee: String,
        currency: Currency,
    },
    /// Mở nhiều dừng giữa chừng: `reason` là lỗi của món không mở được, `after` số món đã mở trên `asked` món định mở.
    Stopped {
        reason: Box<GameError>,
        after: u32,
        asked: u32,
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
            Self::ReceivedMany { .. } => "open.received_many",
            Self::OpenedMany { .. } => "open.opened_many",
            Self::SmashedMany { .. } => "open.smashed_many",
            Self::Stopped { .. } => "open.stopped",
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
            Self::ReceivedMany { .. } => Vec::new(),
            Self::OpenedMany { count, item } => {
                vec![("count", count.to_string()), ("item", item.clone())]
            }
            Self::SmashedMany {
                count, item, fee, ..
            } => vec![
                ("count", count.to_string()),
                ("item", item.clone()),
                ("fee", fee.clone()),
            ],
            Self::Stopped { after, asked, .. } => {
                vec![("after", after.to_string()), ("asked", asked.to_string())]
            }
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::ReceivedMoney { currency, .. }
            | Self::Smashed { currency, .. }
            | Self::SmashedMany { currency, .. } => {
                vec![("currency", Box::new(*currency))]
            }
            Self::ReceivedMany { list } => vec![("list", Box::new(list))],
            Self::Stopped { reason, .. } => vec![("reason", Box::new(reason.as_ref()))],
            _ => Vec::new(),
        }
    }
}

/// Một dòng quà gộp của mở nhiều. `qty`, `amount`: số đã viết thành chữ (`wallet::amount_text`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum OpenRow {
    /// "3 × Huyết Thạch".
    Item { qty: String, item: String },
    /// "1 × Nón Thần Long +12".
    GearPlus { qty: String, item: String, plus: u8 },
    /// "1.250 Xu".
    Money { amount: String, currency: Currency },
}

impl Default for OpenRow {
    fn default() -> Self {
        Self::Item {
            qty: String::new(),
            item: String::new(),
        }
    }
}

impl Msg for OpenRow {
    fn key(&self) -> &'static str {
        match self {
            Self::Item { .. } => "open.row",
            Self::GearPlus { .. } => "open.row_plus",
            Self::Money { .. } => "open.row_money",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Item { qty, item } => vec![("qty", qty.clone()), ("item", item.clone())],
            Self::GearPlus { qty, item, plus } => vec![
                ("qty", qty.clone()),
                ("item", item.clone()),
                ("plus", plus.to_string()),
            ],
            Self::Money { amount, .. } => vec![("amount", amount.clone())],
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Money { currency, .. } => vec![("currency", Box::new(*currency))],
            _ => Vec::new(),
        }
    }
}
