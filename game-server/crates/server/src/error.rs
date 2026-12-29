//! Lý do một phiên (kết nối TCP) dừng. Chỉ để ghi log ở `net::serve`: câu cho người chơi, nếu có, đã đi trong gói Error
//! hoặc Kicked trước khi trả lỗi này (trừ lúc server dừng: `Kicked` mang câu bảo trì chỉ để ghi lịch sử, không gửi). Luật:
//! docs/rules/code.md#log.

use std::fmt;

/// Phiên dừng vì đâu. Không phải lời cho người chơi (không i18n).
#[derive(Debug)]
pub enum SessionError {
    /// Đọc hoặc ghi socket lỗi.
    Io(std::io::Error),
    /// Ghi một gói quá `WRITE_TIMEOUT`: client không đọc.
    WriteTimeout,
    /// Không có gói nào trong `IDLE`.
    Idle,
    /// Server gửi gói Error rồi đóng (`net::fail`): câu đã gửi.
    Refused(String),
    /// Bị đẩy ra (đăng nhập nơi khác, quản trị…): câu đã gửi trong gói Kicked. Lúc server dừng thì không gửi gói nào, câu
    /// bảo trì chỉ vào lịch sử đăng nhập (client thấy đóng không kèm câu và tự nối lại).
    Kicked(String),
}

/// Kết quả của hàm xử lý gói trong phiên: `Err` thì đóng kết nối.
pub type SessionResult<T = ()> = Result<T, SessionError>;

impl fmt::Display for SessionError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        match self {
            Self::Io(e) => write!(f, "{e}"),
            Self::WriteTimeout => f.write_str("ghi gói quá lâu (client không đọc)"),
            Self::Idle => f.write_str("hết giờ chờ"),
            Self::Refused(m) => f.write_str(m),
            Self::Kicked(r) => write!(f, "bị đẩy ra: {r}"),
        }
    }
}

impl std::error::Error for SessionError {}

impl From<std::io::Error> for SessionError {
    fn from(e: std::io::Error) -> Self {
        Self::Io(e)
    }
}
