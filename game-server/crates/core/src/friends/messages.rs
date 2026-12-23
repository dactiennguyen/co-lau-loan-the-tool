//! Lời của bạn bè và chat riêng. Câu: `crates/i18n/locales/friends/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Kết bạn, xoá bạn, chat riêng bị từ chối. Các câu này là [project] (game gốc chưa đo).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum FriendsError {
    AddSelf,
    NotFound,
    NotOnline,
    WhisperSelf,
    Already { name: String },
    Full { max: usize },
    NotAFriend,
}

impl Msg for FriendsError {
    fn key(&self) -> &'static str {
        match self {
            Self::AddSelf => "friends.add_self",
            Self::NotFound => "friends.not_found",
            Self::NotOnline => "friends.not_online",
            Self::WhisperSelf => "friends.whisper_self",
            Self::Already { .. } => "friends.already",
            Self::Full { .. } => "friends.full",
            Self::NotAFriend => "friends.not_a_friend",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Already { name } => vec![("name", name.clone())],
            Self::Full { max } => vec![("max", max.to_string())],
            Self::AddSelf
            | Self::NotFound
            | Self::NotOnline
            | Self::WhisperSelf
            | Self::NotAFriend => Vec::new(),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum FriendsNotice {
    /// [Đo PL1, `s2c/1256`]
    Added { name: String },
    /// [project]
    Removed { name: String },
}

impl Msg for FriendsNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Added { .. } => "friends.added",
            Self::Removed { .. } => "friends.removed",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Added { name } | Self::Removed { name } => vec![("name", name.clone())],
        }
    }
}
