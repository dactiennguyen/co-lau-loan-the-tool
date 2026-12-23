//! Lời của Đổi tên và Ngoại hình. Câu: `crates/i18n/locales/profile/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ProfileError {
    /// `rename_enabled = false`.
    RenameOff,
    /// `look_enabled = false`.
    LookOff,
    /// Tên mới (sau khi chuẩn hoá) giống hệt tên đang dùng.
    SameName,
    /// Khuôn mặt, kiểu tóc, màu da, màu tóc đều như cũ.
    SameLook,
}

impl Msg for ProfileError {
    fn key(&self) -> &'static str {
        match self {
            Self::RenameOff => "profile.rename_off",
            Self::LookOff => "profile.look_off",
            Self::SameName => "profile.same_name",
            Self::SameLook => "profile.same_look",
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ProfileNotice {
    /// Đã đổi tên; `name` là tên mới.
    Renamed {
        name: String,
    },
    Looked,
}

impl Msg for ProfileNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Renamed { .. } => "profile.renamed",
            Self::Looked => "profile.looked",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Renamed { name } => vec![("name", name.clone())],
            Self::Looked => Vec::new(),
        }
    }
}
