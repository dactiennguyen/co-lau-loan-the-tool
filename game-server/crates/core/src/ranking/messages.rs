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
