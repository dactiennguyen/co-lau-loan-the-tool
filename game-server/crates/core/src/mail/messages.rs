//! Lời của hòm thư, gửi thư và thư quà đạt cấp. Câu: `crates/i18n/locales/mail/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;
use crate::wallet::amount_text;

/// Nhận, xoá, gửi thư bị từ chối.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum MailError {
    NoGift,
    AlreadyClaimed,
    Expired,
    NotFound,
    /// Nhận hết khi không còn thư nào có quà.
    NothingToClaim,
    /// Xoá một thư còn quà chưa nhận (chưa hết hạn). [project: game gốc cho xoá, project chặn để không mất đồ]
    HasGift,
    /// Gửi thư: món khoá, món không còn trong dữ liệu. [Code: câu của client game gốc]
    Locked,
    /// [Code: câu của client game gốc]
    NoItems,
    NoName,
    NoTitle,
    SendToSelf,
    /// Gửi thư: ô túi trống (khác `CommonError::SlotEmpty`, như Chợ trời).
    EmptySlot,
    NotEnough,
    SameSlot,
    NoSuchCharacter {
        name: String,
    },
    TooManyItems {
        max: usize,
    },
    DailyLimit {
        max: usize,
    },
}

impl Msg for MailError {
    fn key(&self) -> &'static str {
        match self {
            Self::NoGift => "mail.no_gift",
            Self::AlreadyClaimed => "mail.already_claimed",
            Self::Expired => "mail.expired",
            Self::NotFound => "mail.not_found",
            Self::NothingToClaim => "mail.nothing_to_claim",
            Self::HasGift => "mail.has_gift",
            Self::Locked => "mail.locked",
            Self::NoItems => "mail.no_items",
            Self::NoName => "mail.no_name",
            Self::NoTitle => "mail.no_title",
            Self::SendToSelf => "mail.send_to_self",
            Self::EmptySlot => "mail.empty_slot",
            Self::NotEnough => "mail.not_enough",
            Self::SameSlot => "mail.same_slot",
            Self::NoSuchCharacter { .. } => "mail.no_such_character",
            Self::TooManyItems { .. } => "mail.too_many_items",
            Self::DailyLimit { .. } => "mail.daily_limit",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NoSuchCharacter { name } => vec![("name", name.clone())],
            Self::TooManyItems { max } | Self::DailyLimit { max } => {
                vec![("max", max.to_string())]
            }
            Self::NoGift
            | Self::AlreadyClaimed
            | Self::Expired
            | Self::NotFound
            | Self::NothingToClaim
            | Self::HasGift
            | Self::Locked
            | Self::NoItems
            | Self::NoName
            | Self::NoTitle
            | Self::SendToSelf
            | Self::EmptySlot
            | Self::NotEnough
            | Self::SameSlot => Vec::new(),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum MailNotice {
    /// Nhận hết: số thư đã nhận.
    Claimed { count: usize },
    /// Nhận hết, có thư không đủ chỗ.
    ClaimedBagFull { count: usize },
    /// Xóa hết. [Đo: "Đã xoá N thư" như game gốc]
    Deleted { count: u32 },
    /// Xóa hết không xoá được thư nào. [Đoán]
    NoneDeleted,
    /// [Đo ML1, `s2c/1280`]
    Sent { to: String },
    /// Client hỏi trước khi gửi: đếm số ô, không đếm số lượng. [Đo ML1]
    ConfirmSend {
        to: String,
        attachments: usize,
        fee: u64,
    },
}

impl Msg for MailNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Claimed { .. } => "mail.claimed",
            Self::ClaimedBagFull { .. } => "mail.claimed_bag_full",
            Self::Deleted { .. } => "mail.deleted",
            Self::NoneDeleted => "mail.none_deleted",
            Self::Sent { .. } => "mail.sent",
            Self::ConfirmSend { .. } => "mail.confirm_send",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Claimed { count } | Self::ClaimedBagFull { count } => {
                vec![("count", count.to_string())]
            }
            Self::Deleted { count } => vec![("count", count.to_string())],
            Self::NoneDeleted => Vec::new(),
            Self::Sent { to } => vec![("to", to.clone())],
            Self::ConfirmSend {
                to,
                attachments,
                fee,
            } => vec![
                ("to", to.clone()),
                ("attachments", attachments.to_string()),
                ("fee", amount_text(*fee)),
            ],
        }
    }
}

/// Chữ của thư Hệ Thống gửi: dịch lúc tạo thư (server), database lưu câu đã dịch.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum MailText {
    /// Tiêu đề thư quà đạt cấp. [Đo G1]
    LevelTitle { level: u16 },
    /// Nội dung thư quà đạt cấp. [Đo G1]
    LevelBody { level: u16 },
    /// Tên người gửi của mọi thư Hệ Thống (quà cấp, boss, mã quà, Chợ trời, quản trị viên).
    Sender,
}

impl Msg for MailText {
    fn key(&self) -> &'static str {
        match self {
            Self::LevelTitle { .. } => "mail.level_title",
            Self::LevelBody { .. } => "mail.level_body",
            Self::Sender => "mail.sender",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::LevelTitle { level } | Self::LevelBody { level } => {
                vec![("level", level.to_string())]
            }
            Self::Sender => Vec::new(),
        }
    }
}
