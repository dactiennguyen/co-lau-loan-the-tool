//! Lời của đổi bản đồ. Câu: `crates/i18n/locales/movement/vi.toml` (luật ở docs/rules/movement.md).

use strum::EnumIter;

use crate::action::Msg;

/// Bốn lời đầu đúng từng byte chữ của `s2c/1256` game gốc (captures MT1, HB1, MP1–MP3, B6).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum TravelError {
    Closed,
    Quest,
    Blocked,
    /// "Bạn phải đạt cấp 130 mới vào được Cổ Phong": `map` là tên bản đồ đến.
    Level {
        level: u16,
        map: String,
    },
    NoPortal {
        id: u32,
    },
    ComeCloser {
        portal: String,
    },
}

impl Msg for TravelError {
    fn key(&self) -> &'static str {
        match self {
            Self::Closed => "movement.closed",
            Self::Quest => "movement.quest",
            Self::Blocked => "movement.blocked",
            Self::Level { .. } => "movement.level",
            Self::NoPortal { .. } => "movement.no_portal",
            Self::ComeCloser { .. } => "movement.come_closer",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Level { level, map } => vec![("level", level.to_string()), ("map", map.clone())],
            Self::NoPortal { id } => vec![("id", id.to_string())],
            Self::ComeCloser { portal } => vec![("portal", portal.clone())],
            Self::Closed | Self::Quest | Self::Blocked => Vec::new(),
        }
    }
}
