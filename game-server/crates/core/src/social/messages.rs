//! Lời của Xem thông tin, Chặn chat, Báo cáo. Câu: `crates/i18n/locales/social/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Chặn, báo cáo bị từ chối: chữ đi trong ChatBlocks / ReportResult (client hiện toast). Các câu này là [project] (game
/// gốc gửi chữ của server nhưng chưa đo lần nào thất bại).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum SocialError {
    BlockSelf,
    ReportSelf,
    NotFound,
    BlockFull { max: usize },
}

impl Msg for SocialError {
    fn key(&self) -> &'static str {
        match self {
            Self::BlockSelf => "social.block_self",
            Self::ReportSelf => "social.report_self",
            Self::NotFound => "social.not_found",
            Self::BlockFull { .. } => "social.block_full",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::BlockFull { max } => vec![("max", max.to_string())],
            Self::BlockSelf | Self::ReportSelf | Self::NotFound => Vec::new(),
        }
    }
}
