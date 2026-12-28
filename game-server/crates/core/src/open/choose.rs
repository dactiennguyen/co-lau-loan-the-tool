//! Hộp chọn loại đồ (`choose` của `[[open]]`): người chơi chọn loại trang bị, món trong loại đó vẫn bốc ngẫu nhiên.
//! Hộp chọn món (`pick`): người chơi chọn đúng một quà trong bảng.
//! Luật: docs/rules/open.md#hộp-chọn-loại-đồ, docs/rules/open.md#hộp-chọn-món

use super::{
    affordable, give_gear, give_item, openable, pick_gear, Dice, GearGift, OpenDef, OpenError,
    OpenGift, Opened,
};
use crate::action::{CommonError, GameError, Outcome};
use crate::data::{Catalog, EquipSlot};
use crate::model::Player;

fn slot_of(cat: &Catalog, id: u32) -> Option<EquipSlot> {
    Some(cat.item(id)?.equip.as_ref()?.slot)
}

/// Các loại trang bị có trong hộp, mọi bảng theo cấp gộp lại; rỗng khi không phải hộp chọn loại.
pub fn kinds(cat: &Catalog, o: &OpenDef) -> Vec<EquipSlot> {
    let pools = o.gifts.iter().filter(|_| o.choose);
    let pools = pools.filter_map(|g| g.gear.as_ref()).flat_map(|g| &g.pools);
    let held: Vec<EquipSlot> = pools
        .flat_map(|p| &p.items)
        .filter_map(|&id| slot_of(cat, id))
        .collect();
    let all = EquipSlot::ALL.into_iter();
    all.filter(|s| held.contains(s)).collect()
}

/// Mở hộp `boxed` ở ô `slot`, nhận một món ngẫu nhiên loại `kind`. Ô không còn hộp đó, hay hộp không có loại đó cho nhân vật,
/// thì từ chối và không mất gì.
pub fn choose(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    boxed: u32,
    kind: EquipSlot,
    dice: Dice,
    out: &mut Outcome,
) -> Result<Opened, GameError> {
    let (held, name, o) = openable(cat, p, slot)?;
    if held != boxed {
        return Err(CommonError::SlotEmpty.into());
    }
    // `config::def_problems` giữ đúng một quà, là quà `gear`.
    let gift = o.gifts.first().filter(|_| o.choose);
    let (g, gear) = gift
        .and_then(|g| Some((g, g.gear.as_ref()?)))
        .ok_or(OpenError::NotOpenable { item: name })?;
    let id = pick(cat, p, gear, kind, dice.1).ok_or(OpenError::NotOffered)?;
    affordable(p, o)?;
    give_gear(cat, p, slot, (o, g, gear), id, dice.2, out)
}

/// Bốc một món loại `kind` như [`pick_gear`]: đúng bảng theo cấp, đúng giới tính, mã lặp thì nhiều phần hơn.
fn pick(cat: &Catalog, p: &Player, gear: &GearGift, kind: EquipSlot, dice: u64) -> Option<u32> {
    let c = &p.character;
    let of_kind = |id| slot_of(cat, id) == Some(kind);
    pick_gear(cat, gear, c.level, c.appearance[0], of_kind, dice)
}

/// Các quà người chơi chọn được trong hộp chọn món; rỗng khi không phải hộp chọn món.
pub fn picks(o: &OpenDef) -> Vec<&OpenGift> {
    let items = o.gifts.iter().filter(|g| g.item.is_some());
    items.filter(|_| o.pick).collect()
}

/// Mở hộp chọn món `boxed` ở ô `slot`, nhận quà món `item` (số lượng bốc trong `min..=max` của quà, như mở thường). Ô
/// không còn hộp đó, hay hộp không còn quà đó hay thôi chọn món (bảng vừa đổi), thì từ chối và không mất gì.
pub fn pick_item(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    boxed: u32,
    item: u32,
    dice: Dice,
    out: &mut Outcome,
) -> Result<Opened, GameError> {
    let (held, name, o) = openable(cat, p, slot)?;
    if held != boxed {
        return Err(CommonError::SlotEmpty.into());
    }
    // Admin vừa tắt chọn món: hộp mở thường được, người chơi mở lại là đúng.
    if !o.pick {
        return Err(OpenError::NotPickable.into());
    }
    let g = o
        .gifts
        .iter()
        .find(|g| g.item == Some(item) && g.gear.is_none())
        .ok_or(OpenError::NotPickable)?;
    affordable(p, o)?;
    let span = g.max.saturating_sub(g.min) as u64 + 1;
    let qty = g.min + (dice.1 % span) as u32;
    give_item(cat, p, (slot, held, &name), o, (g, qty), dice.2, out)
}
