//! Luật chat: làm sạch chữ, độ dài tối đa, giới hạn tần suất. Luật: docs/rules/chat.md

use std::time::{Duration, Instant};

use unicode_normalization::UnicodeNormalization;

use crate::action::GameError;

pub mod filter;
mod messages;
pub use filter::WordFilter;
pub use messages::ChatError;

/// Sau khi làm sạch.
pub const MAX_CHARS: usize = 120;

/// Client gửi `Map`, `World` hoặc `Clan`; `Server` chỉ server gửi.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Channel {
    Map,
    World,
    Server,
    /// Kênh sứ quân (docs/rules/clan.md#chat-sứ-quân): chỉ thành viên cùng sứ quân nhận.
    Clan,
}

impl Channel {
    pub fn code(self) -> u8 {
        match self {
            Channel::Map => 0,
            Channel::World => 1,
            Channel::Server => 2,
            Channel::Clan => 3,
        }
    }

    /// 0 bản đồ, 1 thế giới, 3 sứ quân.
    pub fn from_client(code: u8) -> Option<Channel> {
        match code {
            0 => Some(Channel::Map),
            1 => Some(Channel::World),
            3 => Some(Channel::Clan),
            _ => None,
        }
    }
}

/// Bỏ hẳn, để không giả được tin trống hay đảo tên người khác.
pub(crate) fn invisible(c: char) -> bool {
    matches!(c,
        '\u{00AD}'
        | '\u{034F}'
        | '\u{061C}'
        | '\u{115F}'
        | '\u{1160}'
        | '\u{180E}'
        | '\u{200B}'..='\u{200F}'
        | '\u{202A}'..='\u{202E}'
        | '\u{2060}'..='\u{206F}'
        | '\u{2800}'
        | '\u{3164}'
        | '\u{FEFF}'
        | '\u{FFA0}'
        | '\u{E0000}'..='\u{E007F}')
}

pub fn clean(text: &str) -> Result<String, GameError> {
    let out = squash(text);
    if out.is_empty() {
        return Err(ChatError::Empty.into());
    }
    if out.chars().count() > MAX_CHARS {
        return Err(ChatError::TooLong { max: MAX_CHARS }.into());
    }
    Ok(out)
}

pub const ANNOUNCE_MAX_CHARS: usize = 500;

pub fn clean_lossy(text: &str) -> String {
    squash(text).chars().take(ANNOUNCE_MAX_CHARS).collect()
}

pub(crate) fn squash(text: &str) -> String {
    let mut out = String::with_capacity(text.len().min(MAX_CHARS * 4));
    let mut space = false;
    for c in text.nfc() {
        if invisible(c) {
            continue;
        }
        if c.is_whitespace() || c.is_control() {
            space = !out.is_empty();
            continue;
        }
        if space {
            out.push(' ');
            space = false;
        }
        out.push(c);
    }
    out
}

#[derive(Debug, Clone)]
pub struct RateLimit {
    burst: f64,
    every: Duration,
    tokens: f64,
    at: Option<Instant>,
}

impl RateLimit {
    pub fn new(burst: u32, every: Duration) -> Self {
        Self {
            burst: burst as f64,
            every,
            tokens: burst as f64,
            at: None,
        }
    }

    pub fn map() -> Self {
        Self::new(3, Duration::from_secs(2))
    }

    pub fn world() -> Self {
        Self::new(1, Duration::from_secs(10))
    }

    pub fn allow(&mut self, now: Instant) -> bool {
        if let Some(at) = self.at {
            let gained = now.saturating_duration_since(at).as_secs_f64() / self.every.as_secs_f64();
            self.tokens = (self.tokens + gained).min(self.burst);
        }
        self.at = Some(now);
        if self.tokens >= 1.0 {
            self.tokens -= 1.0;
            true
        } else {
            false
        }
    }
}

#[cfg(test)]
mod tests;
