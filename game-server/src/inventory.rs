//! Thao tác của người chơi trên túi đồ, đồ đang mặc, điểm tiềm năng, cửa hàng NPC. Mỗi hàm đổi `Player` trong bộ
//! nhớ và trả câu từ chối nếu không hợp lệ; server chạy chúng trong `Store::update_player` (một transaction).
//! Mua bán phải đứng gần NPC có cửa hàng, như nói chuyện (không có mua bán từ xa).

use crate::items;
use crate::quests::Outcome;
use crate::stats;
use crate::store::{Equipped, Player, STATS};
use crate::world::{near, Catalog, EquipSlot, NpcDef, TALK_RANGE};

/// Số lượng lớn nhất một lần mua hay bán.
pub const TRADE_MAX: u16 = 999;

/// Dùng món ở ô `slot` ngoài trận: hồi HP tới mức tối đa. Nội lực không giữ qua trận, nên bình chỉ có nội lực
/// thì chỉ dùng được trong trận (`server::fight::use_item`).
pub fn use_item(cat: &Catalog, p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), String> {
    let it = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
    let def = cat
        .item(it.item_id)
        .ok_or("Vật phẩm không còn trong dữ liệu")?;
    let effect = def
        .use_effect
        .as_ref()
        .ok_or(format!("{} không dùng được", def.name))?;
    if effect.hp == 0 {
        return Err(format!("{} chỉ dùng được trong trận", def.name));
    }
    let st = stats::of(cat, p);
    let c = &mut p.character;
    let hp = effect.hp.min(st.max_hp.saturating_sub(c.hp));
    if hp == 0 {
        return Err("HP đã đầy".into());
    }
    c.hp += hp;
    items::take_at(&mut p.bag, slot, 1);
    out.notices.push(heal_text(&def.name, hp, 0));
    out.character_changed = true;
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

/// Mặc món ở ô `slot`. Ô trang bị đang có đồ thì đồ cũ về đúng ô túi vừa trống.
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
    let to = eq.slot.index();
    items::take_at(&mut p.bag, slot, 1);
    if let Some(i) = p.equipment.iter().position(|e| e.slot == to) {
        let old = p.equipment.remove(i);
        p.bag.push(crate::store::BagItem {
            slot,
            item_id: old.item_id,
            qty: 1,
        });
        p.bag.sort_by_key(|b| b.slot);
    }
    p.equipment.push(Equipped {
        slot: to,
        item_id: it.item_id,
    });
    p.equipment.sort_by_key(|e| e.slot);
    stats::clamp(cat, p);
    out.notices.push(format!("Đã mặc {}", def.name));
    out.equipment_changed = true;
    out.bag_changed = true;
    out.character_changed = true;
    Ok(())
}

/// Cởi món ở ô trang bị `slot` vào túi (cần một ô trống).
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
    if !items::add(cat, &mut p.bag, &[(item, 1)]) {
        return Err("Túi đầy, không cởi được".into());
    }
    p.equipment.remove(i);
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
    if npc.shop.is_empty() {
        return Err(format!("{} không bán hàng", npc.name));
    }
    let c = &p.character;
    if npc.map != c.map || !near(c.x, c.y, npc.x, npc.y, TALK_RANGE) {
        return Err(format!("Hãy lại gần {} để mua bán", npc.name));
    }
    Ok(npc)
}

pub fn buy(
    cat: &Catalog,
    p: &mut Player,
    npc_id: u32,
    item: u32,
    qty: u16,
    out: &mut Outcome,
) -> Result<(), String> {
    let npc = shop_near(cat, p, npc_id)?;
    if !npc.shop.contains(&item) {
        return Err(format!("{} không bán {}", npc.name, cat.item_name(item)));
    }
    if qty == 0 || qty > TRADE_MAX {
        return Err(format!("Số lượng từ 1 đến {TRADE_MAX}"));
    }
    let def = cat.item(item).ok_or("Vật phẩm không còn trong dữ liệu")?;
    let cost = def.price.saturating_mul(qty as u64);
    if p.character.xu < cost {
        return Err(format!("Không đủ Xu: cần {cost}, có {}", p.character.xu));
    }
    if !items::add(cat, &mut p.bag, &[(item, qty)]) {
        return Err("Túi đầy".into());
    }
    p.character.xu -= cost;
    out.notices
        .push(format!("Đã mua {qty} {} với {cost} Xu", def.name));
    out.character_changed = true;
    out.bag_changed = true;
    Ok(())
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
    items::take_at(&mut p.bag, slot, qty);
    let gain = def.sell.saturating_mul(qty as u64);
    p.character.xu = p.character.xu.saturating_add(gain);
    out.notices
        .push(format!("Đã bán {qty} {} được {gain} Xu", def.name));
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
        }
    }

    #[test]
    fn potions_heal_up_to_the_max() {
        let cat = Catalog::builtin();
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
        let cat = Catalog::builtin();
        let mut p = player(&cat);
        equip(&cat, &mut p, 2, &mut Outcome::default()).unwrap(); // kiếm gỗ
        equip(&cat, &mut p, 3, &mut Outcome::default()).unwrap(); // áo vải
        assert_eq!(
            p.equipment,
            [
                Equipped {
                    slot: 0,
                    item_id: 3
                },
                Equipped {
                    slot: 1,
                    item_id: 4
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

    #[test]
    fn points_go_into_stats() {
        let cat = Catalog::builtin();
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
        let cat = Catalog::builtin();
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
    fn buying_and_selling_at_a_shop() {
        let cat = Catalog::builtin();
        let mut p = player(&cat);
        p.character.xu = 250;
        assert_eq!(
            buy(&cat, &mut p, 2, 1, 1, &mut Outcome::default()).unwrap_err(),
            "Thợ Rèn không bán Bình máu nhỏ"
        );
        assert_eq!(
            buy(&cat, &mut p, 2, 6, 1, &mut Outcome::default()).unwrap_err(),
            "Không đủ Xu: cần 500, có 250"
        );
        buy(&cat, &mut p, 2, 5, 1, &mut Outcome::default()).unwrap();
        assert_eq!(p.character.xu, 100);
        assert_eq!(items::count(&p.bag, 5), 1);
        sell(&cat, &mut p, 2, 0, 4, &mut Outcome::default()).unwrap(); // 4 bình máu × 5
        assert_eq!((p.character.xu, items::count(&p.bag, 1)), (120, 6));
        // Bà Bán Thuốc ở (600, 400): xa quá.
        assert_eq!(
            buy(&cat, &mut p, 4, 1, 1, &mut Outcome::default()).unwrap_err(),
            "Hãy lại gần Bà Bán Thuốc để mua bán"
        );
        assert_eq!(
            buy(&cat, &mut p, 1, 1, 1, &mut Outcome::default()).unwrap_err(),
            "Trưởng Làng không bán hàng"
        );
    }
}
