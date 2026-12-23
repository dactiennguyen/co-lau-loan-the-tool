use super::{Notice, Notices};

/// Kết quả của một thao tác: lời, thông báo, và phần nào của nhân vật đã đổi (server gửi lại đúng các gói đó).
#[derive(Debug, Default, Clone, PartialEq, Eq)]
pub struct Outcome {
    /// Lời NPC của nhiệm vụ `(mã NPC, lời)`; hộp thoại chỉ có nút OK.
    pub says: Vec<(u32, crate::quests::Say)>,
    /// NPC không có việc nhiệm vụ: server gửi lời và menu gốc của NPC này (`npc_menu::root`), sau các lời trong `says`.
    pub greeted: Option<u32>,
    pub accepted: Vec<u32>,
    /// `(mã, các dòng phần thưởng)`: `CommonNotice::RewardExp`, `QuestNotice::Reward*`.
    pub completed: Vec<(u32, Vec<Notice>)>,
    /// Gói Notice theo thứ tự.
    pub notices: Notices,
    pub quests_changed: bool,
    pub character_changed: bool,
    pub bag_changed: bool,
    pub equipment_changed: bool,
    pub skills_changed: bool,
    /// Hao sau trận, sửa: ngoài các lần túi hay đồ đang mặc đổi.
    pub durability_changed: bool,
    pub effects_changed: bool,
    /// Giờ tự động đổi (Bùa Tự Động): server gửi AutoStatus (docs/rules/auto.md#bùa-tự-động).
    pub auto_changed: bool,
    /// Sổ danh hiệu đổi (dùng thẻ, Đeo, Tháo, hết hạn): server gửi Titles (docs/rules/arena.md#danh-hiệu).
    pub titles_changed: bool,
    /// Kho đồ đổi: server gửi Stash (docs/rules/stash.md).
    pub stash_changed: bool,
    /// Bước tỷ thí: `(mã NPC, mã quái)`.
    pub duel: Option<(u32, u32)>,
    pub daily: Vec<crate::daily::News>,
    /// Server điền khi `bag_changed`, để chỉ gửi các ô đổi (gói BagSlots).
    pub bag_before: Option<Vec<crate::model::BagItem>>,
    /// Điểm năng động vừa nhận (`events::apply`): server cộng vào mục tiêu tuần 2 của sứ quân (docs/rules/clan.md).
    pub activity: u32,
    /// Điểm thanh vàng vừa cộng (trận thắng quái): server xét đổi thưởng khi thanh đầy (docs/rules/gold-bar.md).
    pub gold_bar: u64,
}
