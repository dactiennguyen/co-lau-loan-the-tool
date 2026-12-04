//! Kết quả và lỗi chung của mọi thao tác người chơi (docs/rules/code.md).
//!
//! - Hàm nghiệp vụ: `fn(&Catalog, &mut Player, …, &mut Outcome) -> Result<T, GameError>`.
//! - Lời cho người chơi là enum (lỗi: `XxxError`, thông báo: `XxxNotice`) có khoá i18n qua trait [`Msg`]; core không
//!   ghép câu. Server và admin dịch bằng `game_i18n::tr` (file `crates/i18n/locales/<nghiệp vụ>/vi.toml`).
//! - Nghiệp vụ chưa chuyển sang enum vẫn trả câu ghép sẵn: `GameError::Text`, `Notice::Text` (đang chuyển dần).

mod error;
mod list;
mod message;
mod outcome;

pub use error::{CommonError, CommonNotice, GameError, ProtocolError};
pub use list::{List, Name};
#[cfg(test)]
pub(crate) use message::test_translate;
pub use message::{Msg, Notice, Notices, Translate};
pub use outcome::Outcome;
