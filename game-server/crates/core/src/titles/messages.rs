//! Lời của Sổ danh hiệu (Đeo, Tháo, hết hạn). Câu: `crates/i18n/locales/arena/vi.toml` (khoá `arena.title_*`). Lời dùng thẻ
//! danh hiệu ở `inventory::InventoryNotice` (`TitleWorn`, `TitleSwitched`).

use strum::EnumIter;

use crate::action::Msg;

/// Từ chối của Đeo / Tháo [project đặt: game gốc chưa đo].
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum TitlesError {
    /// Mã không phải danh hiệu nào của `[[arena.titles]]` và cũng không có trong sổ.
    Unknown,
    /// Danh hiệu chưa có trong sổ, hay đã hết hạn.
    NotOwned { title: String },
    /// Tháo khi không đeo danh hiệu nào.
    NotWearing,
}

impl Msg for TitlesError {
    fn key(&self) -> &'static str {
        match self {
            Self::Unknown => "arena.title_unknown",
            Self::NotOwned { .. } => "arena.title_not_owned",
            Self::NotWearing => "arena.title_not_wearing",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NotOwned { title } => vec![("title", title.clone())],
            Self::Unknown | Self::NotWearing => Vec::new(),
        }
    }
}

/// Thông báo của Sổ danh hiệu [project đặt].
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum TitlesNotice {
    /// Đeo một danh hiệu trong sổ.
    Worn { title: String },
    /// Tháo danh hiệu đang đeo (danh hiệu vẫn ở trong sổ).
    Unworn { title: String },
    /// Danh hiệu đang đeo vừa hết hạn (`titles::expire_now`).
    Expired { title: String },
}

impl Msg for TitlesNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Worn { .. } => "arena.title_worn",
            Self::Unworn { .. } => "arena.title_unworn",
            Self::Expired { .. } => "arena.title_expired",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Worn { title } | Self::Unworn { title } | Self::Expired { title } => {
                vec![("title", title.clone())]
            }
        }
    }
}
