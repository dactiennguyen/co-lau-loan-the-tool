//! Lời của chat. Câu: `crates/i18n/locales/chat/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Tin nhắn bị từ chối.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ChatError {
    /// Trống sau khi làm sạch.
    Empty,
    /// Vượt giới hạn tần suất (chat kênh và chat riêng).
    TooFast,
    TooLong {
        max: usize,
    },
    /// Mã kênh client gửi không phải bản đồ hay thế giới.
    NoSuchChannel {
        channel: u8,
    },
}

impl Msg for ChatError {
    fn key(&self) -> &'static str {
        match self {
            Self::Empty => "chat.empty",
            Self::TooFast => "chat.too_fast",
            Self::TooLong { .. } => "chat.too_long",
            Self::NoSuchChannel { .. } => "chat.no_such_channel",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::TooLong { max } => vec![("max", max.to_string())],
            Self::NoSuchChannel { channel } => vec![("channel", channel.to_string())],
            Self::Empty | Self::TooFast => Vec::new(),
        }
    }
}
