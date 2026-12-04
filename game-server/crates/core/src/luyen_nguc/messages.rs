//! Lời của Luyện Ngục. Câu: `crates/i18n/locales/luyen-nguc/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum LuyenNgucError {
    /// Thách đấu (hay bắt đầu tự động) ở tầng `floor` mà thiếu nhẫn.
    NeedRing { floor: u8 },
}

impl Msg for LuyenNgucError {
    fn key(&self) -> &'static str {
        match self {
            Self::NeedRing { .. } => "luyen-nguc.need_ring",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NeedRing { floor } => vec![("floor", floor.to_string())],
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum LuyenNgucNotice {
    /// Vừa tới tầng `floor` mà thiếu nhẫn: cùng câu với `LuyenNgucError::NeedRing` (game gốc gửi `s2c/1256` lúc vào).
    NeedRing { floor: u8 },
}

impl Msg for LuyenNgucNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::NeedRing { .. } => "luyen-nguc.need_ring",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NeedRing { floor } => vec![("floor", floor.to_string())],
        }
    }
}
