//! Thao tác của người chơi trên túi đồ, đồ đang mặc, điểm tiềm năng, bán cho NPC (mua ở `shops.rs`). Mỗi hàm đổi
//! `Player` trong bộ nhớ và trả câu từ chối nếu không hợp lệ; server chạy chúng trong `Store::update_player` (một
//! transaction). Mua bán phải đứng gần NPC có cửa hàng, như nói chuyện (không có mua bán từ xa).

use std::time::{SystemTime, UNIX_EPOCH};

use crate::items::{self, BAG_CAPACITY};
use crate::quests::Outcome;
use crate::stats;
use crate::store::{BagItem, Character, Equipped, Player, STATS};
use crate::wallet::{self, Currency};
use crate::world::{near, Catalog, EquipSlot, NpcDef, TALK_RANGE};

/// Số lượng lớn nhất một lần mua hay bán.
pub const TRADE_MAX: u16 = 999;

/// x2 EXP nhân EXP thắng trận (EXP gốc lẫn sao, giọt nước) với số này; Xu không đổi (07-auto-battle.md).
pub const EXP_X2: u64 = 2;
pub const HOUR_MS: u64 = 3_600_000;

/// Giờ hiện tại, ms Unix.
pub fn now_ms() -> u64 {
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map_or(0, |d| d.as_millis() as u64)
}

/// x2 EXP còn bao nhiêu ms lúc `now` (0 là không có).
pub fn exp_x2_left(c: &Character, now: u64) -> u64 {
    c.exp_x2_until.saturating_sub(now)
}

/// "24 giờ 00 phút", như nhật ký của app với game gốc.
pub fn duration_text(ms: u64) -> String {
    let m = ms / 60_000;
    format!("{} giờ {:02} phút", m / 60, m % 60)
}

/// Dùng món ở ô `slot` ngoài trận, lúc này.
pub fn use_item(cat: &Catalog, p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), String> {
    use_item_at(cat, p, slot, now_ms(), out)
}

/// Dùng món ở ô `slot` ngoài trận lúc `now` (ms Unix): hồi HP tới mức tối đa (`hp`, `hp_percent`), bật x2 EXP
/// (`exp_hours`; đang có thì cộng dồn thời gian, như Tăng Kinh Nghiệm của game gốc: monoko dùng khi còn 8 giờ 23 phút
/// thì còn 32 giờ 23 phút). Nội lực không giữ qua trận, nên bình chỉ có nội lực thì chỉ dùng được trong trận
/// (`server::fight::use_item`).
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
    items::take_at(&mut p.bag, slot, 1);
    out.bag_changed = true;
    Ok(())
}

/// Sửa món ở ô `slot` (`place` 0: đồ đang mặc, như `c2s/48 (0, ô)` của game gốc; 1: món trong túi) về đầy độ bền,
/// tốn 1 búa (`repair = true`, lấy ở ô số lớn nhất), không tốn Xu. Món còn nguyên độ bền thì không sửa (khỏi mất búa).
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
    if durability >= max {
        return Err(format!("{name} còn nguyên độ bền ({max}/{max})"));
    }
    let hammer = p
        .bag
        .iter()
        .rev()
        .find(|b| cat.item(b.item_id).is_some_and(|i| i.repair))
        .map(|b| b.slot)
        .ok_or("Cần 1 búa để sửa chữa")?;
    items::take_at(&mut p.bag, hammer, 1);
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

/// Vứt bỏ cả ô `slot` của túi, như `c2s/1186` action 2 của game gốc (K3): món bị huỷ, không rơi xuống đất.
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

/// Nút Sắp xếp (`c2s/1257` của game gốc): dồn các món về đầu túi, giữ thứ tự. Server gửi các ô đổi (BagSlots), đổi nhiều thì cả túi.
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

/// Mặc món ở ô `slot`. Ô trang bị đang có đồ thì đồ cũ về đúng ô túi vừa trống. Độ bền đi theo món (mặc món hỏng
/// vẫn được, như game gốc, nhưng nó không cộng gì).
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
    // Đồ nam / đồ nữ (Nón Nam, Giáp Nữ… của game gốc): giới tính là lựa chọn đầu của ngoại hình (0 nam, 1 nữ).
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

/// Cởi món ở ô trang bị `slot` vào ô túi trống nhỏ nhất, giữ độ bền.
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
    let free = (0..BAG_CAPACITY)
        .find(|s| p.bag.iter().all(|b| b.slot != *s))
        .ok_or("Túi đầy, không cởi được")?;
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

/// Cộng `count` điểm tiềm năng vào chỉ số `stat` (0 Sức mạnh, 1 Thể lực, 2 Nội công, 3 Phòng thủ).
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

/// Học hoặc nâng một cấp kỹ năng `skill_id`, như game gốc: đúng hệ, đã học kỹ năng phải học trước, đủ cấp nhân vật
/// của cấp mới, tốn số điểm kỹ năng của cấp mới (1–5), chưa tối đa.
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
            p.skills.push(crate::store::SkillLevel {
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

/// NPC cửa hàng `npc_id`, khi người chơi đứng gần.
pub fn shop_near<'a>(cat: &'a Catalog, p: &Player, npc_id: u32) -> Result<&'a NpcDef, String> {
    let npc = cat
        .npc(npc_id)
        .ok_or_else(|| format!("Không có NPC {npc_id}"))?;
    if !crate::shops::has_shop(cat, npc_id) {
        return Err(format!("{} không bán hàng", npc.name));
    }
    let c = &p.character;
    if npc.map != c.map || !near(c.x, c.y, npc.x, npc.y, TALK_RANGE) {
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
    // Món khoá (mua bằng Xu khóa, đồ rơi, quà, đã mặc) bán ra Xu khóa: không đổi được đồ khoá thành Xu.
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
mod tests {
    use super::*;
    use crate::items::starter_bag;
    use crate::store::Character;

    fn player(cat: &Catalog) -> Player {
        Player {
            character: Character {
                element: 1, // Hỏa: HP 6 × Thể Lực, cấp 1 là 60
                level: 1,
                hp: 10,
                map: 1,
                x: 880,
                y: 400, // cạnh Thợ Rèn (900, 400)
                ..Default::default()
            },
            bag: starter_bag(cat), // ô 0 bình máu ×10, ô 1 bình nội lực ×10, ô 2 kiếm gỗ, ô 3 áo vải
            quests: Vec::new(),
            equipment: Vec::new(),
            skills: Vec::new(),
            daily: Default::default(),
        }
    }

    #[test]
    fn potions_heal_up_to_the_max() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        let mut out = Outcome::default();
        use_item(&cat, &mut p, 0, &mut out).unwrap();
        assert_eq!(
            (p.character.hp, items::count(&p.bag, 1)),
            (60, 9),
            "chỉ hồi tới mức tối đa"
        );
        assert_eq!(out.notices, ["Dùng Bình máu nhỏ: +50 HP"]);
        assert_eq!(
            use_item(&cat, &mut p, 0, &mut Outcome::default()).unwrap_err(),
            "HP đã đầy"
        );
        assert_eq!(
            use_item(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
            "Bình nội lực nhỏ chỉ dùng được trong trận"
        );
        assert_eq!(
            use_item(&cat, &mut p, 2, &mut Outcome::default()).unwrap_err(),
            "Kiếm gỗ không dùng được"
        );
        assert_eq!(items::count(&p.bag, 1), 9);
    }

    #[test]
    fn equip_swaps_and_unequip_needs_room() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        equip(&cat, &mut p, 2, &mut Outcome::default()).unwrap(); // kiếm gỗ
        equip(&cat, &mut p, 3, &mut Outcome::default()).unwrap(); // áo vải
        assert_eq!(
            p.equipment,
            [
                Equipped {
                    slot: 0,
                    item_id: 3,
                    durability: 60,
                    locked: true,
                    ..Default::default()
                },
                Equipped {
                    slot: 1,
                    item_id: 4,
                    durability: 60,
                    locked: true,
                    ..Default::default()
                }
            ]
        );
        assert_eq!(stats::of(&cat, &p).max_hp, 60 + 20);
        assert_eq!(
            equip(&cat, &mut p, 0, &mut Outcome::default()).unwrap_err(),
            "Bình máu nhỏ không mặc được"
        );
        // Kiếm sắt cần cấp 5.
        items::add(&cat, &mut p.bag, &[(6, 1)]);
        let slot = p.bag.iter().find(|b| b.item_id == 6).unwrap().slot;
        assert_eq!(
            equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap_err(),
            "Cần đạt cấp 5 để mặc Kiếm sắt"
        );
        p.character.level = 5;
        equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
        // Kiếm gỗ về đúng ô của kiếm sắt.
        assert_eq!(items::at(&p.bag, slot).unwrap().item_id, 3);
        assert_eq!(p.equipment[0].item_id, 6);

        // Cởi áo (+20 HP) ở cấp 5 (Thể Lực 14): HP tối đa 104 → 84, HP đầy bị giới hạn lại.
        p.character.hp = 104;
        unequip(&cat, &mut p, 1, &mut Outcome::default()).unwrap();
        assert_eq!(p.character.hp, 84);
        assert_eq!(
            unequip(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
            "Ô áo đang trống"
        );
        // Túi kín ô thì không cởi được.
        while items::add(&cat, &mut p.bag, &[(5, 1)]) {}
        assert_eq!(
            unequip(&cat, &mut p, 0, &mut Outcome::default()).unwrap_err(),
            "Túi đầy, không cởi được"
        );
    }

    /// Độ bền đi theo món khi mặc, cởi, đổi: cởi rồi mặc lại không làm món hỏng lành lại.
    #[test]
    fn durability_travels_with_the_item() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        p.character.level = 5;
        equip(&cat, &mut p, 2, &mut Outcome::default()).unwrap(); // kiếm gỗ
        p.equipment[0].durability = 0;
        unequip(&cat, &mut p, 0, &mut Outcome::default()).unwrap();
        assert_eq!(items::at(&p.bag, 2).unwrap().durability, 0);
        equip(&cat, &mut p, 2, &mut Outcome::default()).unwrap();
        assert_eq!(p.equipment[0].durability, 0);
        // Đổi sang kiếm sắt: kiếm gỗ hỏng về túi vẫn hỏng, kiếm sắt mới đầy.
        items::add(&cat, &mut p.bag, &[(6, 1)]);
        let slot = p.bag.iter().find(|b| b.item_id == 6).unwrap().slot;
        equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
        assert_eq!(
            items::at(&p.bag, slot).unwrap(),
            BagItem {
                slot,
                item_id: 3,
                qty: 1,
                durability: 0,
                locked: true,
                ..Default::default()
            },
            "mặc rồi thì khoá giao dịch, cởi ra vẫn khoá"
        );
        assert_eq!(p.equipment[0].durability, 60);
    }

    #[test]
    fn repair_costs_one_hammer_and_fills_the_durability() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        equip(&cat, &mut p, 3, &mut Outcome::default()).unwrap(); // áo vải (+20 HP)
        p.equipment[0].durability = 0;
        assert_eq!(stats::of(&cat, &p).max_hp, 60, "áo hỏng không cộng HP");
        let fix =
            |p: &mut Player, place, slot| repair(&cat, p, place, slot, &mut Outcome::default());
        assert_eq!(fix(&mut p, 0, 1).unwrap_err(), "Cần 1 búa để sửa chữa");
        items::add(&cat, &mut p.bag, &[(10002, 2)]);
        assert_eq!(fix(&mut p, 0, 0).unwrap_err(), "Ô vũ khí đang trống");
        assert_eq!(
            fix(&mut p, 1, 0).unwrap_err(),
            "Bình máu nhỏ không có độ bền"
        );
        let mut out = Outcome::default();
        repair(&cat, &mut p, 0, 1, &mut out).unwrap();
        assert_eq!(out.notices, ["Đã sửa Áo vải (60/60)"]);
        assert!(out.bag_changed && out.durability_changed && out.character_changed);
        assert_eq!(p.equipment[0].durability, 60);
        assert_eq!(items::count(&p.bag, 10002), 1);
        assert_eq!(stats::of(&cat, &p).max_hp, 80);
        assert_eq!(
            fix(&mut p, 0, 1).unwrap_err(),
            "Áo vải còn nguyên độ bền (60/60)"
        );
        // Món trong túi cũng sửa được.
        p.bag
            .iter_mut()
            .find(|b| b.item_id == 3)
            .unwrap()
            .durability = 5;
        let slot = p.bag.iter().find(|b| b.item_id == 3).unwrap().slot;
        fix(&mut p, 1, slot).unwrap();
        assert_eq!(items::at(&p.bag, slot).unwrap().durability, 60);
        assert_eq!(items::count(&p.bag, 10002), 0);
    }

    #[test]
    fn exp_x2_lasts_24_hours_and_stacks() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        items::add(&cat, &mut p.bag, &[(7, 2)]);
        let slot = p.bag.iter().find(|b| b.item_id == 7).unwrap().slot;
        let t0 = 1_795_297_931_886; // monoko dùng Tăng Kinh Nghiệm (F3)
        let mut out = Outcome::default();
        use_item_at(&cat, &mut p, slot, t0, &mut out).unwrap();
        assert_eq!(
            out.notices,
            ["Đã dùng Tăng Kinh Nghiệm: x2 EXP còn 24 giờ 00 phút"]
        );
        assert!(out.effects_changed && out.bag_changed && out.character_changed);
        assert_eq!(exp_x2_left(&p.character, t0), 24 * HOUR_MS);
        // Dùng thêm 15 giờ 36 phút sau (còn 8 giờ 23 phút): cộng dồn thành 32 giờ 23 phút, như game gốc.
        let t1 = 1_795_354_096_400;
        let mut out = Outcome::default();
        use_item_at(&cat, &mut p, slot, t1, &mut out).unwrap();
        assert_eq!(
            out.notices,
            ["Đã dùng Tăng Kinh Nghiệm: x2 EXP còn 32 giờ 23 phút"]
        );
        assert_eq!(items::count(&p.bag, 7), 0);
        // Hết hạn rồi mới dùng: tính lại từ lúc dùng.
        let mut p = player(&cat);
        p.character.exp_x2_until = t0;
        items::add(&cat, &mut p.bag, &[(7, 1)]);
        let slot = p.bag.iter().find(|b| b.item_id == 7).unwrap().slot;
        use_item_at(&cat, &mut p, slot, t1, &mut Outcome::default()).unwrap();
        assert_eq!(exp_x2_left(&p.character, t1), 24 * HOUR_MS);
    }

    #[test]
    fn hoan_linh_duoc_heals_a_quarter_of_max_hp() {
        let cat = Catalog::sample();
        let mut p = player(&cat); // HP 10/60
        items::add(&cat, &mut p.bag, &[(0, 1)]);
        let slot = p.bag.iter().find(|b| b.item_id == 0).unwrap().slot;
        let mut out = Outcome::default();
        use_item(&cat, &mut p, slot, &mut out).unwrap();
        assert_eq!(p.character.hp, 10 + 15, "⌊25% × 60⌋");
        assert_eq!(out.notices, ["Dùng Hoàn Linh Dược: +15 HP"]);
        items::add(&cat, &mut p.bag, &[(10001, 1)]);
        let slot = p.bag.iter().find(|b| b.item_id == 10001).unwrap().slot;
        assert_eq!(
            use_item(&cat, &mut p, slot, &mut Outcome::default()).unwrap_err(),
            "Kim Đan Dược chỉ dùng được trong trận"
        );
    }

    #[test]
    fn drop_and_sort_the_bag() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        let mut out = Outcome::default();
        drop_item(&cat, &mut p, 1, &mut out).unwrap();
        assert_eq!(out.notices, ["Đã vứt bỏ Bình nội lực nhỏ ×10"]);
        assert_eq!(
            drop_item(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
            "Ô này không có đồ"
        );
        assert_eq!(p.bag.iter().map(|b| b.slot).collect::<Vec<_>>(), [0, 2, 3]);
        let mut out = Outcome::default();
        sort_bag(&mut p, &mut out).unwrap();
        assert!(out.bag_changed);
        assert_eq!(
            p.bag
                .iter()
                .map(|b| (b.slot, b.item_id))
                .collect::<Vec<_>>(),
            [(0, 1), (1, 3), (2, 4)]
        );
    }

    #[test]
    fn points_go_into_stats() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        assert_eq!(
            add_points(&mut p, 0, 1, &mut Outcome::default()).unwrap_err(),
            "Chỉ còn 0 điểm tiềm năng"
        );
        p.character.points = 5;
        // 3 điểm Thể Lực: HP 6 × 13.
        add_points(&mut p, 3, 3, &mut Outcome::default()).unwrap();
        assert_eq!((p.character.points, p.character.alloc), (2, [0, 0, 0, 3]));
        assert_eq!(stats::of(&cat, &p).max_hp, 78);
        assert_eq!(
            add_points(&mut p, 4, 1, &mut Outcome::default()).unwrap_err(),
            "Chỉ số không có"
        );
    }

    #[test]
    fn learning_skills_follows_the_game() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        p.character.element = 1; // Hỏa
        let learn = |p: &mut Player, id| learn_skill(&cat, p, id, &mut Outcome::default());
        assert_eq!(
            learn(&mut p, 2000).unwrap_err(),
            "Xích Lôi Công không thuộc hệ của bạn"
        );
        assert_eq!(
            learn(&mut p, 1000).unwrap_err(),
            "Cần đạt cấp 2 để học Hỏa Cầu Thuật cấp 1"
        );
        p.character.level = 10;
        assert_eq!(
            learn(&mut p, 1000).unwrap_err(),
            "Không đủ điểm kỹ năng: cần 1, có 0"
        );
        p.character.skill_points = 9;
        assert_eq!(
            learn(&mut p, 1003).unwrap_err(),
            "Phải học Hỏa Cầu Thuật trước"
        );
        // Hỏa Cầu Thuật: cấp 1 cần cấp 2, cấp 2 cần cấp 7, cấp 3 cần cấp 12; mỗi cấp 1 điểm.
        learn(&mut p, 1000).unwrap();
        learn(&mut p, 1000).unwrap();
        assert_eq!(
            learn(&mut p, 1000).unwrap_err(),
            "Cần đạt cấp 12 để học Hỏa Cầu Thuật cấp 3"
        );
        // Liệt Hỏa Chi Kiếm cấp 1: cấp 10, 2 điểm.
        learn(&mut p, 1003).unwrap();
        assert_eq!(p.character.skill_points, 9 - 1 - 1 - 2);
        assert_eq!(
            p.skills
                .iter()
                .map(|s| (s.skill_id, s.level))
                .collect::<Vec<_>>(),
            [(1000, 2), (1003, 1)]
        );
        // Cấp 20 là tối đa; cấp 11–20 tốn 2 điểm.
        p.character.level = 150;
        p.character.skill_points = 100;
        for _ in 2..20 {
            learn(&mut p, 1000).unwrap();
        }
        assert_eq!(p.character.skill_points, 100 - 8 - 20);
        assert_eq!(
            learn(&mut p, 1000).unwrap_err(),
            "Hỏa Cầu Thuật đã đạt cấp tối đa"
        );
    }

    #[test]
    fn selling_at_a_shop() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        p.character.xu = 100;
        sell(&cat, &mut p, 2, 0, 4, &mut Outcome::default()).unwrap(); // 4 bình máu × 5
        assert_eq!((p.character.xu, items::count(&p.bag, 1)), (120, 6));
        // Bà Bán Thuốc ở (600, 400): xa quá.
        assert_eq!(
            sell(&cat, &mut p, 4, 0, 1, &mut Outcome::default()).unwrap_err(),
            "Hãy lại gần Bà Bán Thuốc để mua bán"
        );
        assert_eq!(
            sell(&cat, &mut p, 1, 0, 1, &mut Outcome::default()).unwrap_err(),
            "Trưởng Làng không bán hàng"
        );
        // Món khoá bán ra Xu khóa; ví đã tối đa thì không bán (không mất phần vượt).
        p.bag[0].locked = true;
        sell(&cat, &mut p, 2, 0, 2, &mut Outcome::default()).unwrap();
        assert_eq!((p.character.xu, p.character.xu_khoa), (120, 10));
        p.character.xu_khoa = crate::world::XU_MAX;
        assert_eq!(
            sell(&cat, &mut p, 2, 0, 1, &mut Outcome::default()).unwrap_err(),
            "Xu khóa đã tới mức tối đa, không nhận thêm được"
        );
        assert_eq!(items::count(&p.bag, 1), 4);
    }

    #[test]
    fn gendered_gear_needs_the_right_character() {
        let cat = Catalog::builtin();
        let mut p = player(&cat);
        p.character.level = 60;
        items::add(&cat, &mut p.bag, &[(227, 1), (179, 1)]); // Giáp Đại Tướng nữ, nam
        let slot = |p: &Player, id| p.bag.iter().find(|b| b.item_id == id).unwrap().slot;
        let s = slot(&p, 227);
        assert_eq!(
            equip(&cat, &mut p, s, &mut Outcome::default()).unwrap_err(),
            "Giáp Đại Tướng chỉ dành cho nhân vật nữ"
        );
        let s = slot(&p, 179);
        equip(&cat, &mut p, s, &mut Outcome::default()).unwrap();
        p.character.appearance[0] = 1;
        let s = slot(&p, 227);
        equip(&cat, &mut p, s, &mut Outcome::default()).unwrap();
    }
}
