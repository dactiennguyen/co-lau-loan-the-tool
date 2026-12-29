//! Túi đồ, đồ đang mặc, điểm tiềm năng, kỹ năng, bán cho NPC. Luật: docs/rules/items.md
//! Hàm chỉ đổi `Player`; server chạy chúng trong `Store::update_player` (một transaction).
//!
//! - `use_item`: dùng vật phẩm ngoài trận.
//! - `equip`: mặc, cởi, Ẩn Nón.
//! - `bag`: sửa độ bền, vứt bỏ, sắp xếp.
//! - `points`, `skills`: điểm tiềm năng, kỹ năng (cộng, học, tẩy).
//! - `trade`: bán cho NPC.
//! - `messages`: lỗi và thông báo (i18n `inventory.*`).

/// Số lượng tối đa một lần mua/bán.
pub const TRADE_MAX: u16 = 999;

/// Hệ số EXP khi còn giờ x2 EXP.
pub const EXP_X2: u64 = 2;

mod bag;
mod equip;
mod messages;
mod points;
mod skills;
mod trade;
mod use_item;

pub use bag::{drop_item, repair, sort_bag};
pub use equip::{equip, equip_at, hide_hat, unequip};
pub use messages::{InventoryError, InventoryNotice, PointStat};
pub use points::{add_points, reset_points};
pub use skills::{learn_skill, reset_skills};
pub use trade::{sell, shop_near};
pub use use_item::{end_exp_lock, exp_lock_left, exp_x2_left, use_item, use_item_at, use_many};

#[cfg(test)]
mod tests;
