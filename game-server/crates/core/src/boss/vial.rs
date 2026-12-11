//! Bình Huyết Linh: mặc Băng Kiếm, mang Bình Huyết Linh (Rỗng) trong túi khi đánh boss thế giới; mỗi `vial_damage` sát
//! thương của bậc làm đầy một bình, tối đa `vial_max` bình mỗi lần boss xuất hiện. Luật: docs/rules/boss.md#bình-huyết-linh

use super::BossNotice;
use crate::action::Outcome;
use crate::data::Catalog;
use crate::items::{self, Grant};
use crate::model::Player;

/// Bình Huyết Linh (Rỗng), Bình Huyết Linh (Đầy), Băng Kiếm (mã của bảng vật phẩm).
pub const EMPTY: u32 = 16;
pub const FULL: u32 = 17;
pub const SWORD: u32 = 292;

/// Tiến độ của một người trong một phiên boss: lấy từ `Pool::vial`, ghi lại bằng `Pool::set_vial`.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Progress {
    /// Sát thương đã dồn, chưa đủ một bình.
    pub damage: u64,
    /// Số bình đã làm đầy trong phiên.
    pub filled: u8,
    /// Sát thương cho mỗi bình (`vial_damage` của bậc); 0 là không làm đầy.
    pub per: u64,
    pub max: u8,
}

/// Sau một trận đánh boss gây `dealt` sát thương vào máu chung. Không mang bình rỗng thì không tính gì; mang bình mà
/// không mặc Băng Kiếm thì báo cần Băng Kiếm. Bình đầy giữ cờ khoá của bình rỗng; túi không còn chỗ thì sát thương vẫn
/// dồn, trận sau có chỗ thì làm đầy.
pub fn fill(cat: &Catalog, p: &mut Player, v: &mut Progress, dealt: u64, out: &mut Outcome) {
    let empties = items::count(&p.bag, EMPTY);
    // Bảng vật phẩm không có bình đầy (world thử nhỏ): không làm gì.
    if empties == 0 || v.per == 0 || v.max == 0 || cat.item(FULL).is_none() {
        return;
    }
    let (vial, sword) = (cat.item_name(EMPTY), cat.item_name(SWORD));
    if !p.equipment.iter().any(|e| e.item_id == SWORD) {
        out.notices.push(BossNotice::VialNeedSword { sword, vial });
        return;
    }
    if v.filled >= v.max {
        out.notices.push(BossNotice::VialsDone { vial, max: v.max });
        return;
    }
    v.damage = v.damage.saturating_add(dealt);
    let want = (v.damage / v.per)
        .min((v.max - v.filled) as u64)
        .min(empties as u64);
    let mut done = 0u8;
    while (done as u64) < want && swap_one(cat, p) {
        done += 1;
    }
    v.filled += done;
    v.damage -= done as u64 * v.per;
    if v.filled >= v.max {
        v.damage = 0;
    }
    if done > 0 {
        out.bag_changed = true;
        out.notices.push(BossNotice::VialFilled {
            vial,
            count: done,
            filled: v.filled,
            max: v.max,
        });
    } else if want > 0 {
        out.notices.push(BossNotice::VialBagFull { vial });
    } else {
        out.notices.push(BossNotice::VialProgress {
            vial,
            percent: (v.damage.saturating_mul(100) / v.per).min(99) as u8,
        });
    }
}

/// Một bình rỗng thành một bình đầy cùng cờ khoá (bình khoá dùng trước); `false` khi túi không còn chỗ.
fn swap_one(cat: &Catalog, p: &mut Player) -> bool {
    let Some(from) = p
        .bag
        .iter()
        .filter(|b| b.item_id == EMPTY)
        .min_by_key(|b| (!b.locked, std::cmp::Reverse(b.slot)))
        .copied()
    else {
        return false;
    };
    let cap = items::capacity(&p.character);
    let mut bag = p.bag.clone();
    items::take_at(&mut bag, from.slot, 1);
    let full = if from.locked {
        Grant::locked(FULL, 1)
    } else {
        Grant::new(FULL, 1)
    };
    if !items::add_grants(cat, &mut bag, cap, &[full]) {
        return false;
    }
    p.bag = bag;
    true
}
