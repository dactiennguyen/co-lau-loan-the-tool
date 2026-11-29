//! Luật chat: làm sạch chữ, độ dài tối đa, giới hạn tần suất. Gửi chat cho người khác ở `server::presence`.
//!
//! Câu báo "Chưa nhập nội dung chat." và "Bạn chat quá nhanh" là chữ của game gốc (chuỗi trong .so,
//! docs/app/events/09-players-chat.md#chat). Game gốc che từ cấm bằng `*`; server này chưa có danh sách từ cấm.

use std::time::{Duration, Instant};

use unicode_normalization::UnicodeNormalization;

/// Số ký tự tối đa của một tin (sau khi làm sạch).
pub const MAX_CHARS: usize = 120;

pub const EMPTY: &str = "Chưa nhập nội dung chat.";
pub const TOO_FAST: &str = "Bạn chat quá nhanh";

/// Kênh chat. Client gửi `Map` hoặc `World`; `Server` chỉ server gửi (tin hệ thống).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Channel {
    /// Người cùng bản đồ.
    Map,
    /// Mọi người đang trong game.
    World,
    /// Tin của server.
    Server,
}

impl Channel {
    pub fn code(self) -> u8 {
        match self {
            Channel::Map => 0,
            Channel::World => 1,
            Channel::Server => 2,
        }
    }

    /// Kênh client được gửi (0 bản đồ, 1 thế giới).
    pub fn from_client(code: u8) -> Option<Channel> {
        match code {
            0 => Some(Channel::Map),
            1 => Some(Channel::World),
            _ => None,
        }
    }
}

/// Ký tự vô hình hay đảo chiều chữ: bỏ hẳn, để không giả được tin trống hay đảo tên người khác.
fn invisible(c: char) -> bool {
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

/// Làm sạch một tin: đưa về NFC, bỏ ký tự vô hình, mọi khoảng trắng và ký tự điều khiển (xuống dòng, tab…)
/// thành một dấu cách, gộp nhiều dấu cách, bỏ dấu cách hai đầu. Trống hay dài quá `MAX_CHARS` thì trả câu báo.
pub fn clean(text: &str) -> Result<String, String> {
    let out = squash(text);
    if out.is_empty() {
        return Err(EMPTY.into());
    }
    if out.chars().count() > MAX_CHARS {
        return Err(format!("Tin nhắn dài quá, tối đa {MAX_CHARS} ký tự"));
    }
    Ok(out)
}

/// Tin của server (gõ ở stdin) dài tối đa chừng này ký tự; dài hơn thì cắt.
pub const ANNOUNCE_MAX_CHARS: usize = 500;

/// Làm sạch như `clean` nhưng không từ chối: dài quá `ANNOUNCE_MAX_CHARS` thì cắt (tin của server). Trống thì rỗng.
pub fn clean_lossy(text: &str) -> String {
    squash(text).chars().take(ANNOUNCE_MAX_CHARS).collect()
}

/// NFC, bỏ ký tự vô hình, gộp khoảng trắng và ký tự điều khiển thành một dấu cách, bỏ dấu cách hai đầu.
fn squash(text: &str) -> String {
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

/// Giới hạn tần suất kiểu thùng token: được gửi liền `burst` tin, sau đó mỗi `every` thêm một lượt.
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

    /// Chat bản đồ: liền 3 tin, sau đó 1 tin mỗi 2 giây.
    pub fn map() -> Self {
        Self::new(3, Duration::from_secs(2))
    }

    /// Chat thế giới (cả server đọc): 1 tin mỗi 10 giây.
    pub fn world() -> Self {
        Self::new(1, Duration::from_secs(10))
    }

    /// Còn lượt thì dùng một lượt và trả `true`.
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
mod tests {
    use super::*;

    #[test]
    fn whitespace_is_collapsed_and_trimmed() {
        assert_eq!(
            clean("  chào \t\n  mọi   người  ").as_deref(),
            Ok("chào mọi người")
        );
        assert_eq!(clean("a\r\nb").as_deref(), Ok("a b"));
        // Chữ tổ hợp (e + dấu) về NFC.
        assert_eq!(clean("Vie\u{0302}\u{0323}t").as_deref(), Ok("Việt"));
    }

    #[test]
    fn empty_and_invisible_only_messages_are_refused() {
        assert_eq!(clean("").unwrap_err(), EMPTY);
        assert_eq!(clean("   \n\t ").unwrap_err(), EMPTY);
        assert_eq!(clean("\u{200B}\u{FEFF}\u{202E}").unwrap_err(), EMPTY);
        assert_eq!(clean("a\u{200B}b").as_deref(), Ok("ab"));
    }

    #[test]
    fn length_counts_characters_not_bytes() {
        // Ký tự trông như trống (Hangul filler, chữ nổi trống) cũng bị bỏ: không giả được tin trống.
        assert_eq!(clean("\u{3164}\u{2800} \u{FFA0}"), Err(EMPTY.into()));
        assert_eq!(clean("a\u{061C}b\u{E0041}"), Ok("ab".into()));
        assert_eq!(clean_lossy(&"x".repeat(70_000)).len(), ANNOUNCE_MAX_CHARS);
        let ok = "ệ".repeat(MAX_CHARS);
        assert_eq!(clean(&ok).as_deref(), Ok(ok.as_str()));
        assert!(clean(&"a".repeat(MAX_CHARS + 1)).is_err());
        // Khoảng trắng thừa không tính.
        let padded = format!("   {}   ", "a".repeat(MAX_CHARS));
        assert!(clean(&padded).is_ok());
    }

    #[test]
    fn rate_limit_allows_a_burst_then_refills() {
        let t0 = Instant::now();
        let mut r = RateLimit::new(3, Duration::from_secs(2));
        assert!(r.allow(t0));
        assert!(r.allow(t0));
        assert!(r.allow(t0));
        assert!(!r.allow(t0));
        assert!(!r.allow(t0 + Duration::from_millis(1500)));
        assert!(r.allow(t0 + Duration::from_secs(3)));
        assert!(!r.allow(t0 + Duration::from_secs(3)));
        // Đứng lâu cũng chỉ dồn tới `burst`.
        let later = t0 + Duration::from_secs(600);
        assert!(r.allow(later) && r.allow(later) && r.allow(later));
        assert!(!r.allow(later));
    }

    #[test]
    fn world_chat_is_one_message_per_ten_seconds() {
        let t0 = Instant::now();
        let mut r = RateLimit::world();
        assert!(r.allow(t0));
        assert!(!r.allow(t0 + Duration::from_secs(9)));
        assert!(r.allow(t0 + Duration::from_secs(20)));
    }
}
