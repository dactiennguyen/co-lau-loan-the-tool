//! Bạn bè và chat riêng (`docs/rules/friends.md`): luật thuần, không database, không gói tin.
//!
//! Đo trên game gốc (PL1, `docs/app/events/18-players-checkin.md`): kết bạn một chiều, không hỏi người kia;
//! danh sách gồm mã, tên, cấp, đang online; chat riêng gửi mã người nhận và chữ. Các câu báo và giới hạn
//! không đo được ghi `[project]`.

use crate::action::GameError;

mod messages;
pub use messages::{FriendsError, FriendsNotice};

/// Một dòng của danh sách bạn.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Friend {
    pub id: i64,
    pub name: String,
    pub level: u16,
}

/// Số bạn tối đa của một nhân vật. [project: game gốc chưa đo]
pub const FRIENDS_MAX: usize = 100;

/// Kết quả thêm bạn trong `FriendStore::add_friend`.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Added {
    Added(String),
    Already(String),
    Full,
    NoSuchCharacter,
}

/// Lời của một lần thêm bạn: thêm được thì thông báo, không thì lý do.
pub fn added_notice(r: &Added) -> Result<FriendsNotice, GameError> {
    match r {
        Added::Added(n) => Ok(FriendsNotice::Added { name: n.clone() }),
        Added::Already(n) => Err(FriendsError::Already { name: n.clone() }.into()),
        Added::Full => Err(FriendsError::Full { max: FRIENDS_MAX }.into()),
        Added::NoSuchCharacter => Err(FriendsError::NotFound.into()),
    }
}

/// Thứ tự gửi cho client: người online trước, rồi theo tên (không phân biệt hoa thường), rồi mã. [project]
pub fn order(list: &mut [Friend], online: impl Fn(i64) -> bool) {
    list.sort_by_cached_key(|f| (!online(f.id), f.name.to_lowercase(), f.id));
}

#[cfg(test)]
mod tests;
