//! Mặc, cởi trang bị, Ẩn Nón. docs/rules/items.md

use super::{InventoryError, InventoryNotice};
use crate::action::{CommonError, GameError, Outcome};
use crate::data::{Catalog, EquipSlot};
use crate::items;
use crate::model::{BagItem, Equipped, Player};
use crate::stats;

/// Đồ cũ của ô trang bị về đúng ô túi vừa trống.
pub fn equip(cat: &Catalog, p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), GameError> {
    equip_at(cat, p, slot, crate::common::time::now_ms(), out)
}

/// Mặc lúc `now` (ms Unix): cải trang có hạn bắt đầu đếm ngày từ lần mặc đầu (docs/rules/items.md#hạn-cải-trang).
pub fn equip_at(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    now: u64,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let def = cat.item(it.item_id).ok_or(CommonError::ItemGone)?;
    let item = || def.name.clone();
    let eq = def
        .equip
        .as_ref()
        .ok_or_else(|| InventoryError::NotWearable { item: item() })?;
    if it.term.ended() || it.term.past(now) {
        return Err(InventoryError::CostumeEnded { item: item() }.into());
    }
    if p.character.level < eq.level {
        return Err(InventoryError::LevelToWear {
            level: eq.level as u32,
            item: item(),
        }
        .into());
    }
    // Giới tính là lựa chọn đầu của ngoại hình (0 nam, 1 nữ).
    if let Some(g) = eq.gender.filter(|&g| g != p.character.appearance[0]) {
        return Err(if g == 1 {
            InventoryError::FemaleOnly { item: item() }
        } else {
            InventoryError::MaleOnly { item: item() }
        }
        .into());
    }
    let to = eq.slot.index();
    items::take_at(&mut p.bag, slot, 1);
    if let Some(i) = p.equipment.iter().position(|e| e.slot == to) {
        let old = p.equipment.remove(i);
        p.bag.push(BagItem::unequipped(slot, &old));
        p.bag.sort_by_key(|b| b.slot);
    }
    p.equipment.push(Equipped {
        term: it.term.started(now),
        ..Equipped::worn(to, &it)
    });
    p.equipment.sort_by_key(|e| e.slot);
    stats::clamp(cat, p);
    out.notices.push(InventoryNotice::Equipped { item: item() });
    out.equipment_changed = true;
    out.bag_changed = true;
    out.character_changed = true;
    Ok(())
}

/// Vị trí trong `p.equipment` của đồ đang mặc ở ô trang bị `slot`.
pub(super) fn worn_at(p: &Player, slot: u8) -> Result<usize, GameError> {
    let label = EquipSlot::from_index(slot)
        .ok_or(InventoryError::NoEquipSlot)?
        .label();
    p.equipment
        .iter()
        .position(|e| e.slot == slot)
        .ok_or_else(|| {
            InventoryError::EquipSlotEmpty {
                slot: label.to_string(),
            }
            .into()
        })
}

pub fn unequip(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let i = worn_at(p, slot)?;
    let item = p.equipment[i].item_id;
    let free = items::free_slot(&p.bag, items::capacity(&p.character))
        .ok_or(InventoryError::BagFullUnequip)?;
    let old = p.equipment.remove(i);
    p.bag.push(BagItem::unequipped(free, &old));
    p.bag.sort_by_key(|b| b.slot);
    stats::clamp(cat, p);
    out.notices.push(InventoryNotice::Unequipped {
        item: cat.item_name(item),
    });
    out.equipment_changed = true;
    out.bag_changed = true;
    out.character_changed = true;
    Ok(())
}

/// Ẩn Nón (docs/rules/items.md#ẩn-nón): chỉ đổi cách vẽ, nón vẫn mặc và vẫn cộng chỉ số.
pub fn hide_hat(p: &mut Player, hide: bool, out: &mut Outcome) -> Result<(), GameError> {
    p.character.hide_hat = hide;
    out.character_changed = true;
    Ok(())
}
