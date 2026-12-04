//! Lời của tạo nhân vật. Câu: `crates/i18n/locales/characters/vi.toml`.

use strum::EnumIter;

use super::{NAME_MAX, NAME_MIN};
use crate::action::Msg;

/// Hàng của màn tạo nhân vật, theo thứ tự chỉ số trong `Appearance` (tiêu đề hàng trong gói CharacterOptions).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, EnumIter)]
pub enum OptionRow {
    #[default]
    Gender,
    Face,
    Hair,
    Skin,
    HairColour,
    Element,
}

impl OptionRow {
    /// Theo chỉ số hàng (`Appearance[row]`).
    pub const ALL: [OptionRow; super::ROWS] = [
        Self::Gender,
        Self::Face,
        Self::Hair,
        Self::Skin,
        Self::HairColour,
        Self::Element,
    ];
}

impl Msg for OptionRow {
    fn key(&self) -> &'static str {
        match self {
            Self::Gender => "characters.row.gender",
            Self::Face => "characters.row.face",
            Self::Hair => "characters.row.hair",
            Self::Skin => "characters.row.skin",
            Self::HairColour => "characters.row.hair_colour",
            Self::Element => "characters.row.element",
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum CharactersError {
    NameEmpty,
    NameLength,
    NameChars,
    /// Chỉ số của hàng `row` ngoài bảng lựa chọn.
    NotChosen {
        row: OptionRow,
    },
    /// Tài khoản đã có nhân vật (mỗi tài khoản một nhân vật).
    HasCharacter,
    NameTaken,
}

impl Msg for CharactersError {
    fn key(&self) -> &'static str {
        match self {
            Self::NameEmpty => "characters.name_empty",
            Self::NameLength => "characters.name_length",
            Self::NameChars => "characters.name_chars",
            Self::NotChosen { .. } => "characters.not_chosen",
            Self::HasCharacter => "characters.has_character",
            Self::NameTaken => "characters.name_taken",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NameLength => vec![("min", NAME_MIN.to_string()), ("max", NAME_MAX.to_string())],
            Self::NameEmpty
            | Self::NameChars
            | Self::NotChosen { .. }
            | Self::HasCharacter
            | Self::NameTaken => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::NotChosen { row } => vec![("row", Box::new(*row))],
            _ => Vec::new(),
        }
    }
}
