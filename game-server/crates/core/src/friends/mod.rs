//! Bạn bè và chat riêng (`docs/rules/friends.md`): luật thuần, không database, không gói tin.
//!
//! Đo trên game gốc (PL1, `docs/app/events/18-players-checkin.md`): kết bạn một chiều, không hỏi người kia;
//! danh sách gồm mã, tên, cấp, đang online; chat riêng gửi mã người nhận và chữ. Các câu báo và giới hạn
//! không đo được ghi `[project]`.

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

pub const SELF: &str = "Không thể kết bạn với chính mình"; // [project]
pub const NOT_FOUND: &str = "Không tìm thấy nhân vật này"; // [project]
pub const NOT_ONLINE: &str = "Người này không trực tuyến"; // [project]
pub const WHISPER_SELF: &str = "Không thể chat riêng với chính mình"; // [project]

/// "Đã thêm X vào danh sách bạn bè." [Đo PL1, `s2c/1256`]
pub fn added(name: &str) -> String {
    format!("Đã thêm {name} vào danh sách bạn bè.")
}

/// [project]
pub fn already(name: &str) -> String {
    format!("{name} đã có trong danh sách bạn bè")
}

/// [project]
pub fn full() -> String {
    format!("Danh sách bạn bè đã đủ {FRIENDS_MAX} người")
}

/// [project]
pub fn removed(name: &str) -> String {
    format!("Đã xóa {name} khỏi danh sách bạn bè")
}

/// [project]
pub const NOT_A_FRIEND: &str = "Người này không có trong danh sách bạn bè";

/// Câu báo của một lần thêm bạn.
pub fn added_notice(r: &Added) -> String {
    match r {
        Added::Added(n) => added(n),
        Added::Already(n) => already(n),
        Added::Full => full(),
        Added::NoSuchCharacter => NOT_FOUND.into(),
    }
}

/// Thứ tự gửi cho client: người online trước, rồi theo tên (không phân biệt hoa thường), rồi mã. [project]
pub fn order(list: &mut [Friend], online: impl Fn(i64) -> bool) {
    list.sort_by_cached_key(|f| (!online(f.id), f.name.to_lowercase(), f.id));
}

#[cfg(test)]
mod tests;
