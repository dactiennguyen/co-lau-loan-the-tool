//! Túi đồ, đồ đang mặc, điểm tiềm năng, kỹ năng, bán cho NPC. Luật: docs/rules/items.md
//! Hàm chỉ đổi `Player`; server chạy chúng trong `Store::update_player` (một transaction).

use crate::action::{CommonError, GameError, Outcome};
use crate::common::time::hours_minutes;
use crate::common::ItemPlace;
use crate::data::{Catalog, EquipSlot, NpcDef, TALK_RANGE};
use crate::items;
use crate::model::{BagItem, Character, Equipped, Player, STATS};
use crate::stats;
use crate::wallet::{self, Currency};

pub const TRADE_MAX: u16 = 999;

pub const EXP_X2: u64 = 2;
/// Giữ tạm cho `server/handlers/auth.rs` (nhánh web-register đang sửa file đó); code mới dùng `common::time::now_ms`.
pub use crate::common::time::now_ms;
use crate::common::time::HOUR_MS;

mod messages;
pub use messages::{InventoryError, InventoryNotice};

pub fn exp_x2_left(c: &Character, now: u64) -> u64 {
    c.exp_x2_until.saturating_sub(now)
}

pub fn use_item(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    out: &mut Outcome,
) -> Result<(), GameError> {
    use_item_at(cat, p, slot, crate::common::time::now_ms(), out)
}

/// Bình chỉ có nội lực bị từ chối: nội lực không giữ qua trận (`server::fight::use_item`).
pub fn use_item_at(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    now: u64,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let def = cat.item(it.item_id).ok_or(CommonError::ItemGone)?;
    let effect = def.use_effect.as_ref().ok_or(InventoryError::NotUsable {
        item: def.name.clone(),
    })?;
    if effect.bag_level > 0 {
        let before = items::capacity(&p.character);
        let cap = items::expand(&mut p.character, effect.bag_level)?;
        out.notices.push(InventoryNotice::BagExpanded {
            item: def.name.clone(),
            added: (cap - before) as u32,
            cap: cap as u32,
            max: items::BAG_MAX as u32,
        });
        out.character_changed = true;
        return consume(p, slot, out);
    }
    if effect.reset_points {
        let n = reset_points(cat, p)?;
        out.notices.push(InventoryNotice::PointsReset {
            item: def.name.clone(),
            points: n,
        });
        out.character_changed = true;
        return consume(p, slot, out);
    }
    if effect.reset_skills {
        let n = reset_skills(cat, p)?;
        out.notices.push(InventoryNotice::SkillsReset {
            item: def.name.clone(),
            points: n,
        });
        out.character_changed = true;
        out.skills_changed = true;
        return consume(p, slot, out);
    }
    if effect.auto_minutes > 0 {
        crate::auto::add_minutes(&mut p.welfare.auto, effect.auto_minutes);
        let left = crate::auto::left(&cat.auto, &p.welfare.auto, now);
        out.notices.push(InventoryNotice::AutoTime {
            item: def.name.clone(),
            left: crate::auto::clock_text(left),
        });
        out.auto_changed = true;
        return consume(p, slot, out);
    }
    let mut used = false;
    if effect.exp_hours > 0 {
        let c = &mut p.character;
        c.exp_x2_until = c
            .exp_x2_until
            .max(now)
            .saturating_add(effect.exp_hours as u64 * HOUR_MS);
        let (hours, minutes) = hours_minutes(exp_x2_left(c, now));
        out.notices.push(InventoryNotice::ExpX2 {
            item: def.name.clone(),
            hours,
            minutes,
        });
        out.effects_changed = true;
        out.character_changed = true;
        used = true;
    }
    if effect.heals() {
        let st = stats::of(cat, p);
        let c = &mut p.character;
        let hp = effect.heal(st.max_hp).min(st.max_hp.saturating_sub(c.hp));
        if hp > 0 {
            c.hp += hp;
            out.notices.push(InventoryNotice::Healed {
                item: def.name.clone(),
                hp,
            });
            out.character_changed = true;
            used = true;
        } else if !used {
            return Err(InventoryError::HpFull.into());
        }
    }
    if !used {
        return Err(InventoryError::BattleOnly {
            item: def.name.clone(),
        }
        .into());
    }
    consume(p, slot, out)
}

fn consume(p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), GameError> {
    items::take_at(&mut p.bag, slot, 1);
    out.bag_changed = true;
    Ok(())
}

/// Tẩy Tủy Đan: điểm đã cộng vào bốn tiềm năng về lại điểm chưa cộng; Thể Lực tự cộng theo cấp giữ nguyên.
/// Trả số điểm nhận lại. docs/rules/characters.md#tẩy-điểm
pub fn reset_points(cat: &Catalog, p: &mut Player) -> Result<u32, GameError> {
    let c = &mut p.character;
    let n: u32 = c.alloc.iter().map(|&v| v as u32).sum();
    if n == 0 {
        return Err(InventoryError::NoPointsSpent.into());
    }
    c.alloc = [0; 4];
    c.points = c.points.saturating_add(n);
    stats::clamp(cat, p);
    Ok(n)
}

/// Tẩy Kinh Đan: mọi kỹ năng về cấp 0, trả lại đủ điểm đã tốn cho từng cấp đã học. Kỹ năng không còn trong dữ
/// liệu thì giữ nguyên (không biết đã tốn bao nhiêu). docs/rules/characters.md#tẩy-điểm
pub fn reset_skills(cat: &Catalog, p: &mut Player) -> Result<u32, GameError> {
    let mut n: u32 = 0;
    let mut any = false;
    p.skills.retain(|s| {
        let Some(k) = cat.skill(s.skill_id) else {
            return true;
        };
        any = true;
        n = (1..=s.level).fold(n, |n, l| n.saturating_add(k.points.at(l)));
        false
    });
    if !any {
        return Err(InventoryError::NoSkillsLearned.into());
    }
    let c = &mut p.character;
    c.skill_points = c.skill_points.saturating_add(n);
    Ok(n)
}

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

/// Đồ cũ của ô trang bị về đúng ô túi vừa trống.
pub fn equip(cat: &Catalog, p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), GameError> {
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let def = cat.item(it.item_id).ok_or(CommonError::ItemGone)?;
    let item = || def.name.clone();
    let eq = def
        .equip
        .as_ref()
        .ok_or_else(|| InventoryError::NotWearable { item: item() })?;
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
    p.equipment.push(Equipped::worn(to, &it));
    p.equipment.sort_by_key(|e| e.slot);
    stats::clamp(cat, p);
    out.notices.push(InventoryNotice::Equipped { item: item() });
    out.equipment_changed = true;
    out.bag_changed = true;
    out.character_changed = true;
    Ok(())
}

/// Vị trí trong `p.equipment` của đồ đang mặc ở ô trang bị `slot`.
fn worn_at(p: &Player, slot: u8) -> Result<usize, GameError> {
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

pub fn add_points(
    p: &mut Player,
    stat: u8,
    count: u16,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let name = STATS.get(stat as usize).ok_or(InventoryError::NoSuchStat)?;
    if count == 0 {
        return Err(InventoryError::ZeroPoints.into());
    }
    let c = &mut p.character;
    if c.points < count as u32 {
        return Err(InventoryError::PointsLeft { left: c.points }.into());
    }
    let v = &mut c.alloc[stat as usize];
    // Cột database là SMALLINT.
    *v = v
        .checked_add(count)
        .filter(|&n| n <= i16::MAX as u16)
        .ok_or(InventoryError::StatMaxed)?;
    c.points -= count as u32;
    out.notices.push(InventoryNotice::PointsAdded {
        stat: name.to_string(),
        count: count as u32,
    });
    out.character_changed = true;
    Ok(())
}

/// docs/rules/characters.md#kỹ-năng-học
pub fn learn_skill(
    cat: &Catalog,
    p: &mut Player,
    skill_id: u32,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let k = cat
        .skill(skill_id)
        .ok_or(InventoryError::NoSuchSkill { skill: skill_id })?;
    let c = &mut p.character;
    if !k.fits(c.element) {
        return Err(InventoryError::WrongElement {
            skill: k.name.clone(),
        }
        .into());
    }
    let level_of = |id: u32| {
        p.skills
            .iter()
            .find(|s| s.skill_id == id)
            .map_or(0, |s| s.level)
    };
    if let Some(r) = k.requires.and_then(|r| cat.skill(r)) {
        if level_of(r.id) == 0 {
            return Err(InventoryError::LearnFirst {
                skill: r.name.clone(),
            }
            .into());
        }
    }
    let now = level_of(skill_id);
    if now >= k.max_level {
        return Err(InventoryError::SkillMaxed {
            skill: k.name.clone(),
        }
        .into());
    }
    let next = now + 1;
    let need = k.level.at(next);
    if c.level < need {
        return Err(InventoryError::LevelToLearn {
            need: need as u32,
            skill: k.name.clone(),
            next: next as u32,
        }
        .into());
    }
    let cost = k.points.at(next);
    if c.skill_points < cost {
        return Err(InventoryError::SkillPoints {
            cost,
            have: c.skill_points,
        }
        .into());
    }
    c.skill_points -= cost;
    match p.skills.iter_mut().find(|s| s.skill_id == skill_id) {
        Some(s) => s.level = next,
        None => {
            p.skills.push(crate::model::SkillLevel {
                skill_id,
                level: next,
            });
            p.skills.sort_by_key(|s| s.skill_id);
        }
    }
    out.notices.push(InventoryNotice::SkillLearned {
        skill: k.name.clone(),
        level: next as u32,
    });
    out.skills_changed = true;
    out.character_changed = true;
    Ok(())
}

pub fn shop_near<'a>(cat: &'a Catalog, p: &Player, npc_id: u32) -> Result<&'a NpcDef, GameError> {
    let npc = cat
        .npc(npc_id)
        .ok_or(CommonError::NoSuchNpc { npc: npc_id })?;
    if !crate::shops::has_shop(cat, npc_id) {
        return Err(InventoryError::NoShop {
            npc: npc.name.clone(),
        }
        .into());
    }
    let c = &p.character;
    if npc.map != c.map || !npc.reaches(c.x, c.y, TALK_RANGE) {
        return Err(InventoryError::ComeCloser {
            npc: npc.name.clone(),
        }
        .into());
    }
    Ok(npc)
}

pub fn sell(
    cat: &Catalog,
    p: &mut Player,
    npc_id: u32,
    slot: u8,
    qty: u16,
    out: &mut Outcome,
) -> Result<(), GameError> {
    shop_near(cat, p, npc_id)?;
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let def = cat.item(it.item_id).ok_or(CommonError::ItemGone)?;
    if def.sell == 0 {
        return Err(InventoryError::NotSellable {
            item: def.name.clone(),
        }
        .into());
    }
    if qty == 0 || qty > it.qty {
        return Err(InventoryError::SellQty { max: it.qty as u32 }.into());
    }
    // Món khoá bán ra Xu khóa: không đổi được đồ khoá thành Xu.
    let cur = if it.locked {
        Currency::XuKhoa
    } else {
        Currency::Xu
    };
    let gain = def.sell.saturating_mul(qty as u64);
    if !wallet::fits(&p.character, cur, gain) {
        return Err(wallet::over_cap(cur).into());
    }
    items::take_at(&mut p.bag, slot, qty);
    wallet::gain(&mut p.character, cur, gain);
    out.notices.push(InventoryNotice::Sold {
        qty: qty as u32,
        item: def.name.clone(),
        amount: wallet::amount_text(gain),
        currency: cur.name().to_string(),
    });
    out.character_changed = true;
    out.bag_changed = true;
    Ok(())
}

#[cfg(test)]
mod tests;
