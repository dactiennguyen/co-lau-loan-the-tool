//! Túi đồ, đồ đang mặc, điểm tiềm năng, kỹ năng, bán cho NPC. Luật: docs/rules/items.md
//! Hàm chỉ đổi `Player`; server chạy chúng trong `Store::update_player` (một transaction).

use std::time::{SystemTime, UNIX_EPOCH};

use crate::data::{Catalog, EquipSlot, NpcDef, TALK_RANGE};
use crate::items;
use crate::model::{BagItem, Character, Equipped, Player, STATS};
use crate::quests::Outcome;
use crate::stats;
use crate::wallet::{self, Currency};

pub const TRADE_MAX: u16 = 999;

pub const EXP_X2: u64 = 2;
pub const HOUR_MS: u64 = 3_600_000;

pub fn now_ms() -> u64 {
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map_or(0, |d| d.as_millis() as u64)
}

pub fn exp_x2_left(c: &Character, now: u64) -> u64 {
    c.exp_x2_until.saturating_sub(now)
}

pub fn duration_text(ms: u64) -> String {
    let m = ms / 60_000;
    format!("{} giờ {:02} phút", m / 60, m % 60)
}

pub fn use_item(cat: &Catalog, p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), String> {
    use_item_at(cat, p, slot, now_ms(), out)
}

/// Bình chỉ có nội lực bị từ chối: nội lực không giữ qua trận (`server::fight::use_item`).
pub fn use_item_at(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    now: u64,
    out: &mut Outcome,
) -> Result<(), String> {
    let it = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
    let def = cat
        .item(it.item_id)
        .ok_or("Vật phẩm không còn trong dữ liệu")?;
    let effect = def
        .use_effect
        .as_ref()
        .ok_or(format!("{} không dùng được", def.name))?;
    if effect.bag_level > 0 {
        let before = items::capacity(&p.character);
        let cap = items::expand(&mut p.character, effect.bag_level)?;
        out.notices.push(format!(
            "Đã dùng {}: hành trang thêm {} ô ({cap}/{} ô)",
            def.name,
            cap - before,
            items::BAG_MAX
        ));
        out.character_changed = true;
        return consume(p, slot, out);
    }
    if effect.reset_points {
        let n = reset_points(cat, p)?;
        out.notices
            .push(format!("Đã dùng {}: nhận lại {n} điểm tiềm năng", def.name));
        out.character_changed = true;
        return consume(p, slot, out);
    }
    if effect.reset_skills {
        let n = reset_skills(cat, p)?;
        out.notices
            .push(format!("Đã dùng {}: nhận lại {n} điểm kỹ năng", def.name));
        out.character_changed = true;
        out.skills_changed = true;
        return consume(p, slot, out);
    }
    if effect.auto_minutes > 0 {
        crate::auto::add_minutes(&mut p.welfare.auto, effect.auto_minutes);
        let left = crate::auto::left(&cat.auto, &p.welfare.auto, now);
        out.notices.push(format!(
            "Đã dùng {}: giờ tự động còn {}",
            def.name,
            crate::auto::clock_text(left)
        ));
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
        out.notices.push(format!(
            "Đã dùng {}: x2 EXP còn {}",
            def.name,
            duration_text(exp_x2_left(c, now))
        ));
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
            out.notices.push(heal_text(&def.name, hp, 0));
            out.character_changed = true;
            used = true;
        } else if !used {
            return Err("HP đã đầy".into());
        }
    }
    if !used {
        return Err(format!("{} chỉ dùng được trong trận", def.name));
    }
    consume(p, slot, out)
}

fn consume(p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), String> {
    items::take_at(&mut p.bag, slot, 1);
    out.bag_changed = true;
    Ok(())
}

/// Tẩy Tủy Đan: điểm đã cộng vào bốn tiềm năng về lại điểm chưa cộng; Thể Lực tự cộng theo cấp giữ nguyên.
/// Trả số điểm nhận lại. docs/rules/characters.md#tẩy-điểm
pub fn reset_points(cat: &Catalog, p: &mut Player) -> Result<u32, String> {
    let c = &mut p.character;
    let n: u32 = c.alloc.iter().map(|&v| v as u32).sum();
    if n == 0 {
        return Err("Chưa cộng điểm tiềm năng nào".into());
    }
    c.alloc = [0; 4];
    c.points = c.points.saturating_add(n);
    stats::clamp(cat, p);
    Ok(n)
}

/// Tẩy Kinh Đan: mọi kỹ năng về cấp 0, trả lại đủ điểm đã tốn cho từng cấp đã học. Kỹ năng không còn trong dữ
/// liệu thì giữ nguyên (không biết đã tốn bao nhiêu). docs/rules/characters.md#tẩy-điểm
pub fn reset_skills(cat: &Catalog, p: &mut Player) -> Result<u32, String> {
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
        return Err("Chưa học kỹ năng nào".into());
    }
    let c = &mut p.character;
    c.skill_points = c.skill_points.saturating_add(n);
    Ok(n)
}

/// `place` 0: đồ đang mặc; 1: món trong túi.
pub fn repair(
    cat: &Catalog,
    p: &mut Player,
    place: u8,
    slot: u8,
    out: &mut Outcome,
) -> Result<(), String> {
    let (item_id, durability) = match place {
        0 => {
            let label = EquipSlot::from_index(slot)
                .ok_or("Ô trang bị không có")?
                .label();
            let e = p
                .equipment
                .iter()
                .find(|e| e.slot == slot)
                .ok_or(format!("Ô {label} đang trống"))?;
            (e.item_id, e.durability)
        }
        1 => {
            let b = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
            (b.item_id, b.durability)
        }
        _ => return Err("Chỉ sửa được đồ đang mặc (0) hoặc trong túi (1)".into()),
    };
    let name = cat.item_name(item_id);
    let max = cat.max_durability(item_id);
    if max == 0 {
        return Err(format!("{name} không có độ bền"));
    }
    let need = cat.hammers(item_id);
    if need == 0 {
        return Err("Không thể sửa chữa".into());
    }
    if durability >= max {
        return Err(format!("{name} còn nguyên độ bền ({max}/{max})"));
    }
    let mut stacks: Vec<(u8, u16)> = p
        .bag
        .iter()
        .filter(|b| cat.item(b.item_id).is_some_and(|i| i.repair))
        .map(|b| (b.slot, b.qty))
        .collect();
    stacks.sort_by_key(|&(at, _)| std::cmp::Reverse(at));
    if stacks.iter().map(|&(_, q)| q as u32).sum::<u32>() < need {
        return Err(format!("Cần {need} búa để sửa chữa"));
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
        0 => {
            if let Some(e) = p.equipment.iter_mut().find(|e| e.slot == slot) {
                e.durability = max;
            }
            out.character_changed = true;
            out.equipment_changed = true;
        }
        _ => {
            if let Some(b) = p.bag.iter_mut().find(|b| b.slot == slot) {
                b.durability = max;
            }
        }
    }
    out.notices.push(format!("Đã sửa {name} ({max}/{max})"));
    out.bag_changed = true;
    out.durability_changed = true;
    Ok(())
}

/// Món bị huỷ, không rơi xuống đất.
pub fn drop_item(cat: &Catalog, p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), String> {
    let it = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
    p.bag.retain(|b| b.slot != slot);
    let name = cat.item_name(it.item_id);
    out.notices.push(if it.qty > 1 {
        format!("Đã vứt bỏ {name} ×{}", it.qty)
    } else {
        format!("Đã vứt bỏ {name}")
    });
    out.bag_changed = true;
    Ok(())
}

pub fn sort_bag(p: &mut Player, out: &mut Outcome) -> Result<(), String> {
    items::sort(&mut p.bag);
    out.bag_changed = true;
    Ok(())
}

pub fn heal_text(name: &str, hp: u32, mp: u32) -> String {
    match (hp, mp) {
        (h, 0) => format!("Dùng {name}: +{h} HP"),
        (0, m) => format!("Dùng {name}: +{m} nội lực"),
        (h, m) => format!("Dùng {name}: +{h} HP, +{m} nội lực"),
    }
}

/// Đồ cũ của ô trang bị về đúng ô túi vừa trống.
pub fn equip(cat: &Catalog, p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), String> {
    let it = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
    let def = cat
        .item(it.item_id)
        .ok_or("Vật phẩm không còn trong dữ liệu")?;
    let eq = def
        .equip
        .as_ref()
        .ok_or(format!("{} không mặc được", def.name))?;
    if p.character.level < eq.level {
        return Err(format!("Cần đạt cấp {} để mặc {}", eq.level, def.name));
    }
    // Giới tính là lựa chọn đầu của ngoại hình (0 nam, 1 nữ).
    if let Some(g) = eq.gender.filter(|&g| g != p.character.appearance[0]) {
        let who = if g == 1 { "nữ" } else { "nam" };
        return Err(format!("{} chỉ dành cho nhân vật {who}", def.name));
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
    out.notices.push(format!("Đã mặc {}", def.name));
    out.equipment_changed = true;
    out.bag_changed = true;
    out.character_changed = true;
    Ok(())
}

pub fn unequip(cat: &Catalog, p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), String> {
    let label = EquipSlot::from_index(slot)
        .ok_or("Ô trang bị không có")?
        .label();
    let i = p
        .equipment
        .iter()
        .position(|e| e.slot == slot)
        .ok_or(format!("Ô {label} đang trống"))?;
    let item = p.equipment[i].item_id;
    let free =
        items::free_slot(&p.bag, items::capacity(&p.character)).ok_or("Túi đầy, không cởi được")?;
    let old = p.equipment.remove(i);
    p.bag.push(BagItem::unequipped(free, &old));
    p.bag.sort_by_key(|b| b.slot);
    stats::clamp(cat, p);
    out.notices.push(format!("Đã cởi {}", cat.item_name(item)));
    out.equipment_changed = true;
    out.bag_changed = true;
    out.character_changed = true;
    Ok(())
}

/// Ẩn Nón (docs/rules/items.md#ẩn-nón): chỉ đổi cách vẽ, nón vẫn mặc và vẫn cộng chỉ số.
pub fn hide_hat(p: &mut Player, hide: bool, out: &mut Outcome) -> Result<(), String> {
    p.character.hide_hat = hide;
    out.character_changed = true;
    Ok(())
}

pub fn add_points(p: &mut Player, stat: u8, count: u16, out: &mut Outcome) -> Result<(), String> {
    let name = STATS.get(stat as usize).ok_or("Chỉ số không có")?;
    if count == 0 {
        return Err("Số điểm phải lớn hơn 0".into());
    }
    let c = &mut p.character;
    if c.points < count as u32 {
        return Err(format!("Chỉ còn {} điểm tiềm năng", c.points));
    }
    let v = &mut c.alloc[stat as usize];
    // Cột database là SMALLINT.
    *v = v
        .checked_add(count)
        .filter(|&n| n <= i16::MAX as u16)
        .ok_or("Chỉ số đã tối đa")?;
    c.points -= count as u32;
    out.notices.push(format!("{name} +{count}"));
    out.character_changed = true;
    Ok(())
}

/// docs/rules/characters.md#kỹ-năng-học
pub fn learn_skill(
    cat: &Catalog,
    p: &mut Player,
    skill_id: u32,
    out: &mut Outcome,
) -> Result<(), String> {
    let k = cat
        .skill(skill_id)
        .ok_or_else(|| format!("Không có kỹ năng {skill_id}"))?;
    let c = &mut p.character;
    if !k.fits(c.element) {
        return Err(format!("{} không thuộc hệ của bạn", k.name));
    }
    let level_of = |id: u32| {
        p.skills
            .iter()
            .find(|s| s.skill_id == id)
            .map_or(0, |s| s.level)
    };
    if let Some(r) = k.requires.and_then(|r| cat.skill(r)) {
        if level_of(r.id) == 0 {
            return Err(format!("Phải học {} trước", r.name));
        }
    }
    let now = level_of(skill_id);
    if now >= k.max_level {
        return Err(format!("{} đã đạt cấp tối đa", k.name));
    }
    let next = now + 1;
    let need = k.level.at(next);
    if c.level < need {
        return Err(format!("Cần đạt cấp {need} để học {} cấp {next}", k.name));
    }
    let cost = k.points.at(next);
    if c.skill_points < cost {
        return Err(format!(
            "Không đủ điểm kỹ năng: cần {cost}, có {}",
            c.skill_points
        ));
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
    out.notices.push(format!("{} cấp {next}", k.name));
    out.skills_changed = true;
    out.character_changed = true;
    Ok(())
}

pub fn shop_near<'a>(cat: &'a Catalog, p: &Player, npc_id: u32) -> Result<&'a NpcDef, String> {
    let npc = cat
        .npc(npc_id)
        .ok_or_else(|| format!("Không có NPC {npc_id}"))?;
    if !crate::shops::has_shop(cat, npc_id) {
        return Err(format!("{} không bán hàng", npc.name));
    }
    let c = &p.character;
    if npc.map != c.map || !npc.reaches(c.x, c.y, TALK_RANGE) {
        return Err(format!("Hãy lại gần {} để mua bán", npc.name));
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
) -> Result<(), String> {
    shop_near(cat, p, npc_id)?;
    let it = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
    let def = cat
        .item(it.item_id)
        .ok_or("Vật phẩm không còn trong dữ liệu")?;
    if def.sell == 0 {
        return Err(format!("{} không bán được", def.name));
    }
    if qty == 0 || qty > it.qty {
        return Err(format!("Số lượng từ 1 đến {}", it.qty));
    }
    // Món khoá bán ra Xu khóa: không đổi được đồ khoá thành Xu.
    let cur = if it.locked {
        Currency::XuKhoa
    } else {
        Currency::Xu
    };
    let gain = def.sell.saturating_mul(qty as u64);
    if !wallet::fits(&p.character, cur, gain) {
        return Err(wallet::over_cap(cur));
    }
    items::take_at(&mut p.bag, slot, qty);
    wallet::gain(&mut p.character, cur, gain);
    out.notices.push(format!(
        "Đã bán {qty} {} được {} {}",
        def.name,
        wallet::amount_text(gain),
        cur.name()
    ));
    out.character_changed = true;
    out.bag_changed = true;
    Ok(())
}

#[cfg(test)]
mod tests;
