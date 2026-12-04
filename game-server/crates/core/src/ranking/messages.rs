//! Lời của Bảng xếp hạng. Câu: `crates/i18n/locales/ranking/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, Copy, PartialEq, Eq, EnumIter)]
pub enum RankingError {
    /// Hỏi tab không có, như `s2c/1256` của game gốc.
    BadTab,
}

impl Msg for RankingError {
    fn key(&self) -> &'static str {
        match self {
            Self::BadTab => "ranking.bad_tab",
        }
    }
}

/// Tên tab và tên cột số của gói RankingTabs (`TABS`), như game gốc.
#[derive(Debug, Clone, Copy, PartialEq, Eq, EnumIter)]
pub enum RankingLabel {
    Masters,
    Lords,
    Provinces,
    Plus,
    Fire,
    Thunder,
    Water,
    /// Cột "Cấp độ".
    LevelColumn,
    /// Cột "Cấp".
    LevelShortColumn,
    /// Cột "Tổng cấp" (cường hoá).
    PlusColumn,
}

impl Msg for RankingLabel {
    fn key(&self) -> &'static str {
        match self {
            Self::Masters => "ranking.tab.masters",
            Self::Lords => "ranking.tab.lords",
            Self::Provinces => "ranking.tab.provinces",
            Self::Plus => "ranking.tab.plus",
            Self::Fire => "ranking.tab.fire",
            Self::Thunder => "ranking.tab.thunder",
            Self::Water => "ranking.tab.water",
            Self::LevelColumn => "ranking.column.level",
            Self::LevelShortColumn => "ranking.column.level_short",
            Self::PlusColumn => "ranking.column.plus",
        }
    }
}
