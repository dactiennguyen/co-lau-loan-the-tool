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
    /// Tab "Danh vọng" (`ranking::FAME`) [project đặt].
    Fame,
    /// Cột "Cấp độ".
    LevelColumn,
    /// Cột "Cấp".
    LevelShortColumn,
    /// Cột "Tổng cấp" (cường hoá).
    PlusColumn,
    /// Cột "Danh vọng" của tab Danh vọng.
    FameColumn,
    /// Tab Đấu Trường của bậc có cấp thấp nhất `min` ("Đấu 30+", DT5; chỉ mở từ Lôi Đài Quan).
    Arena {
        min: u16,
    },
    /// Cột "Điểm" của tab Đấu Trường (DT5), tab Tranh Bá: Chiến PK.
    PointsColumn,
    /// Tab Tranh Bá: Sát Thương Boss / Chiến PK (`ranking::WAR_BOSS`, `WAR_PK`) [project đặt].
    WarBoss,
    WarPk,
    /// Cột "Sát thương" của tab Tranh Bá: Sát Thương Boss.
    DamageColumn,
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
            Self::Fame => "ranking.tab.fame",
            Self::LevelColumn => "ranking.column.level",
            Self::LevelShortColumn => "ranking.column.level_short",
            Self::PlusColumn => "ranking.column.plus",
            Self::FameColumn => "ranking.column.fame",
            Self::Arena { .. } => "ranking.tab.arena",
            Self::PointsColumn => "ranking.column.points",
            Self::WarBoss => "ranking.tab.war_boss",
            Self::WarPk => "ranking.tab.war_pk",
            Self::DamageColumn => "ranking.column.damage",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Arena { min } => vec![("min", min.to_string())],
            _ => Vec::new(),
        }
    }
}
