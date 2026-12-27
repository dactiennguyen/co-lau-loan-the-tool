//! Lời của App nguy hiểm (docs/rules/package-guard.md). Câu: `crates/i18n/locales/package-guard/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum PackageNotice {
    /// Câu từ chối dự phòng khi nhóm chặn không có lời nhắn (cấu hình bắt buộc có, nên thường không dùng).
    Blocked,
}

impl Msg for PackageNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Blocked => "package-guard.blocked",
        }
    }
}
