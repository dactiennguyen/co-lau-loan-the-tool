//! Cải trang: hạn dùng, Ẩn Cải Trang. Chỉ số bốc theo `[gear.costume]` như cánh (`crate::gear`), nâng cấp ở Pháp sư
//! (`crate::smith`). Luật: docs/rules/items.md#cải-trang

use crate::action::{GameError, Outcome};
use crate::data::{Catalog, EquipSlot};
use crate::inventory::InventoryNotice;
use crate::items;
use crate::model::{BagItem, Equipped, Player, Term};
use crate::stats;

/// Món nhận hạn được: chỉ cải trang.
pub fn can_expire(cat: &Catalog, item_id: u32) -> bool {
    items::is_costume(cat, item_id)
}

/// Tên món kèm số ngày khi hạn chưa bắt đầu đếm: "Ninja Ảnh Sát (7 ngày)". Dùng ở lời báo và tên gửi cho Chợ, thư.
pub fn name(cat: &Catalog, item_id: u32, term: Term) -> String {
    let name = cat.item_name(item_id);
    match term {
        Term::Days(n) => format!("{name} ({n} ngày)"),
        _ => name,
    }
}

/// Hạn sớm nhất đang đếm, mặc, để trong túi hay trong kho: lúc server phải xét lại (`server::handlers::titles`).
pub fn next_expiry(p: &Player) -> Option<u64> {
    let until = |t: Term| match t {
        Term::Until(at) => Some(at),
        _ => None,
    };
    p.equipment
        .iter()
        .filter_map(|e| until(e.term))
        .chain(p.bag.iter().filter_map(|b| until(b.term)))
        .chain(p.stash.iter().filter_map(|b| until(b.term)))
        .min()
}

/// Ghi "đã hết hạn" cho các món quá hạn lúc `now`. Món đang mặc được cất vào túi; túi đầy thì ở lại trên người mà không cộng
/// chỉ số, không hiện hình. Trả `false` khi không có món nào.
pub fn expire_now(cat: &Catalog, p: &mut Player, now: u64, out: &mut Outcome) -> bool {
    let mut any = false;
    for b in p.bag.iter_mut().filter(|b| b.term.past(now)) {
        b.term = Term::Ended;
        out.bag_changed = true;
        any = true;
        out.notices.push(InventoryNotice::CostumeExpired {
            item: cat.item_name(b.item_id),
        });
    }
    for b in p.stash.iter_mut().filter(|b| b.term.past(now)) {
        b.term = Term::Ended;
        out.stash_changed = true;
        any = true;
        out.notices.push(InventoryNotice::CostumeExpired {
            item: cat.item_name(b.item_id),
        });
    }
    let worn: Vec<u8> = p
        .equipment
        .iter()
        .filter(|e| e.term.past(now))
        .map(|e| e.slot)
        .collect();
    for slot in worn {
        any = true;
        out.equipment_changed = true;
        out.character_changed = true;
        let free = items::free_slot(&p.bag, items::capacity(&p.character));
        let Some(i) = p.equipment.iter().position(|e| e.slot == slot) else {
            continue;
        };
        p.equipment[i].term = Term::Ended;
        let item = cat.item_name(p.equipment[i].item_id);
        match free {
            Some(free) => {
                let old = p.equipment.remove(i);
                p.bag.push(BagItem::unequipped(free, &old));
                p.bag.sort_by_key(|b| b.slot);
                out.bag_changed = true;
                out.notices.push(InventoryNotice::CostumeStored { item });
            }
            None => out.notices.push(InventoryNotice::CostumeExpired { item }),
        }
    }
    if any {
        stats::clamp(cat, p);
    }
    any
}

/// Ẩn Cải Trang (docs/rules/items.md#ẩn-cải-trang): chỉ đổi cách vẽ, cải trang vẫn mặc và vẫn cộng chỉ số.
pub fn hide(p: &mut Player, hide: bool, out: &mut Outcome) -> Result<(), GameError> {
    p.character.hide_costume = hide;
    out.character_changed = true;
    // Gói Costume (cờ ẩn, hạn từng món) đi cùng gói đồ mặc.
    out.equipment_changed = true;
    Ok(())
}

/// Có cải trang trong túi hay trên người: chỉ khi đó client mới cần gói Costume.
pub fn any(cat: &Catalog, p: &Player) -> bool {
    p.equipment
        .iter()
        .map(|e| e.item_id)
        .chain(p.bag.iter().map(|b| b.item_id))
        .any(|id| items::is_costume(cat, id))
}

/// Cải trang đang mặc còn tác dụng (chưa hết hạn).
pub fn worn(equipment: &[Equipped]) -> Option<&Equipped> {
    equipment
        .iter()
        .find(|e| e.slot == EquipSlot::Costume.index() && !e.term.ended())
}

#[cfg(test)]
mod tests;
