//! Lời của Kho đồ. Câu: `crates/i18n/locales/stash/vi.toml`. Túi đầy khi lấy ra là `CommonError::FullBag`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum StashError {
    /// Không đứng cạnh NPC có dòng "Kho đồ".
    TooFar,
    /// Món ở ô đó không còn như client đang thấy (câu của client gốc 1.2.1).
    Changed,
    /// Kho không đủ ô.
    Full,
    /// Sắp xếp kho rỗng (câu của client gốc 1.2.1).
    Empty,
}

impl Msg for StashError {
    fn key(&self) -> &'static str {
        match self {
            Self::TooFar => "stash.too_far",
            Self::Changed => "stash.changed",
            Self::Full => "stash.full",
            Self::Empty => "stash.empty",
        }
    }
}
