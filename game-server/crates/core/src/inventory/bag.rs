//! Việc trên món trong túi hay đang mặc: sửa độ bền, vứt bỏ, sắp xếp. docs/rules/items.md

use super::equip::worn_at;
use super::{InventoryError, InventoryNotice};
use crate::action::{CommonError, GameError, Outcome};
use crate::common::ItemPlace;
use crate::data::Catalog;
use crate::items;
use crate::model::Player;

/// `place`: mã `ItemPlace` của gói Repair (0 đồ đang mặc, 1 món trong túi).
pub fn repair(
    cat: &Catalog,
    p: &mut Player,
    place: u8,
    slot: u8,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let place = ItemPlace::from_id(place).ok_or(InventoryError::BadPlace)?;
    let (item_id, durability) = match place {
        ItemPlace::Worn => {
            let e = &p.equipment[worn_at(p, slot)?];
            (e.item_id, e.durability)
        }
        ItemPlace::Bag => {
            let b = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
            (b.item_id, b.durability)
        }
    };
    let name = cat.item_name(item_id);
    let max = cat.max_durability(item_id);
    if max == 0 {
        return Err(InventoryError::NoDurability { item: name }.into());
    }
    let need = cat.hammers(item_id);
    if need == 0 {
        return Err(InventoryError::NotRepairable.into());
    }
    if durability >= max {
        return Err(InventoryError::FullyRepaired { item: name, max }.into());
    }
    let mut stacks: Vec<(u8, u16)> = p
        .bag
        .iter()
        .filter(|b| cat.item(b.item_id).is_some_and(|i| i.repair))
        .map(|b| (b.slot, b.qty))
        .collect();
    stacks.sort_by_key(|&(at, _)| std::cmp::Reverse(at));
    if stacks.iter().map(|&(_, q)| q as u32).sum::<u32>() < need {
        return Err(InventoryError::NeedHammers { need }.into());
    }
    let mut left = need;
    for (at, qty) in stacks {
        if left == 0 {
            break;
        }
        let take = (qty as u32).min(left) as u16;
        items::take_at(&mut p.bag, at, take);
        left -= take as u32;
    }
    match place {
        ItemPlace::Worn => {
            if let Some(e) = p.equipment.iter_mut().find(|e| e.slot == slot) {
                e.durability = max;
            }
            out.character_changed = true;
            out.equipment_changed = true;
        }
        ItemPlace::Bag => {
            if let Some(b) = p.bag.iter_mut().find(|b| b.slot == slot) {
                b.durability = max;
            }
        }
    }
    out.notices
        .push(InventoryNotice::Repaired { item: name, max });
    out.bag_changed = true;
    out.durability_changed = true;
    Ok(())
}

/// Món bị huỷ, không rơi xuống đất.
pub fn drop_item(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    p.bag.retain(|b| b.slot != slot);
    let item = cat.item_name(it.item_id);
    out.notices.push(if it.qty > 1 {
        InventoryNotice::DroppedMany {
            item,
            qty: it.qty as u32,
        }
    } else {
        InventoryNotice::Dropped { item }
    });
    out.bag_changed = true;
    Ok(())
}

pub fn sort_bag(p: &mut Player, out: &mut Outcome) -> Result<(), GameError> {
    items::sort(&mut p.bag);
    out.bag_changed = true;
    Ok(())
}
