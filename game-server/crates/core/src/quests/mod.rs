//! Nhiệm vụ: server quyết định hết (client không bao giờ báo "đã xong"; riêng bước `open` client báo đã mở bảng nào).
//! Luật: docs/rules/quests.md
//! Hàm chỉ đổi `Player` và `Outcome`; server chạy chúng trong `Store::update_player` (một transaction).

use crate::characters;
use crate::data::{Catalog, Panel, QuestDef, Step};
use crate::items;
use crate::model::{Player, QuestProgress};

#[derive(Debug, Default, Clone, PartialEq, Eq)]
pub struct Outcome {
    /// Lời NPC của nhiệm vụ `(mã NPC, lời)`; hộp thoại chỉ có nút OK.
    pub says: Vec<(u32, String)>,
    /// NPC không có việc nhiệm vụ: server gửi lời và menu gốc của NPC này (`npc_menu::root`), sau các lời trong `says`.
    pub greeted: Option<u32>,
    pub accepted: Vec<u32>,
    /// `(mã, các dòng phần thưởng)`.
    pub completed: Vec<(u32, Vec<String>)>,
    pub notices: Vec<String>,
    pub quests_changed: bool,
    pub character_changed: bool,
    pub bag_changed: bool,
    pub equipment_changed: bool,
    pub skills_changed: bool,
    /// Hao sau trận, sửa: ngoài các lần túi hay đồ đang mặc đổi.
    pub durability_changed: bool,
    pub effects_changed: bool,
    /// Giờ tự động đổi (Bùa Tự Động): server gửi AutoStatus (docs/rules/auto.md#bùa-tự-động).
    pub auto_changed: bool,
    /// Bước tỷ thí: `(mã NPC, mã quái)`.
    pub duel: Option<(u32, u32)>,
    pub daily: Vec<crate::daily::News>,
    /// Server điền khi `bag_changed`, để chỉ gửi các ô đổi (gói BagSlots).
    pub bag_before: Option<Vec<crate::model::BagItem>>,
}

pub fn refresh(cat: &Catalog, p: &mut Player, out: &mut Outcome) {
    // Trả thưởng có thể lên cấp và mở nhiệm vụ mới nên lặp; giới hạn vòng phòng chuỗi tự xong quá dài.
    for _ in 0..64 {
        let mut changed = false;
        for q in &cat.quests {
            if p.quests.iter().any(|s| s.quest_id == q.id) {
                continue;
            }
            let level_ok = p.character.level >= q.requires.level;
            let prev_ok = q
                .requires
                .quest
                .is_none_or(|r| p.quests.iter().any(|s| s.quest_id == r && s.done));
            if level_ok && prev_ok {
                p.quests.push(QuestProgress {
                    quest_id: q.id,
                    step: 0,
                    progress: 0,
                    done: false,
                });
                out.accepted.push(q.id);
                out.quests_changed = true;
                changed = true;
            }
        }
        for i in 0..p.quests.len() {
            if !p.quests[i].done && settle(cat, p, i, out) {
                changed = true;
            }
        }
        if !changed {
            break;
        }
    }
}

fn settle(cat: &Catalog, p: &mut Player, i: usize, out: &mut Outcome) -> bool {
    let Some(q) = cat.quest(p.quests[i].quest_id) else {
        return false; // nhiệm vụ đã bị xoá khỏi dữ liệu: giữ nguyên tiến độ, không làm gì
    };
    let mut changed = false;
    while let Some(step) = q.steps.get(p.quests[i].step as usize) {
        let met = match step {
            Step::Level { level, .. } => p.character.level >= *level,
            Step::Reach { map, .. } => p.character.map == *map,
            Step::Skill { .. } => !p.skills.is_empty(),
            _ => false,
        };
        if !met {
            break;
        }
        finish_step(p, i, q, out);
        changed = true;
    }
    if p.quests[i].step as usize >= q.steps.len() && complete(cat, p, i, q, out) {
        changed = true;
    }
    changed
}

fn finish_step(p: &mut Player, i: usize, q: &QuestDef, out: &mut Outcome) {
    if let Some(step) = q.steps.get(p.quests[i].step as usize) {
        if let Some(say) = step.say() {
            out.says
                .push((step.npc().unwrap_or(q.giver), say.to_string()));
        }
    }
    next_step(p, i, out);
}

fn next_step(p: &mut Player, i: usize, out: &mut Outcome) {
    p.quests[i].step += 1;
    p.quests[i].progress = 0;
    out.quests_changed = true;
}

/// `one_of` chọn theo mã nhân vật và nhiệm vụ, không ngẫu nhiên: nhận lại sau khi túi đầy ra cùng món.
fn reward_items(p: &Player, q: &QuestDef) -> Vec<(u32, u16)> {
    let r = &q.reward;
    let female = p.character.appearance[0] == 1;
    let mut items = match (&r.female, female) {
        (Some(f), true) => f.clone(),
        _ => r.items.clone(),
    };
    if !r.one_of.is_empty() {
        let pick = (p.character.id.wrapping_mul(2_654_435_761) ^ q.id as i64) as u64;
        items.push(r.one_of[(pick % r.one_of.len() as u64) as usize]);
    }
    items
}

/// Túi không đủ chỗ thì giữ nhiệm vụ ở trạng thái chờ nhận thưởng.
fn complete(cat: &Catalog, p: &mut Player, i: usize, q: &QuestDef, out: &mut Outcome) -> bool {
    let gifts = reward_items(p, q);
    if !gifts.is_empty() && !items::add(cat, &mut p.bag, items::capacity(&p.character), &gifts) {
        let giver = cat.npc(q.giver).map_or("người giao nhiệm vụ", |n| &n.name);
        out.notices.push(format!(
            "Túi đầy: hãy dọn túi rồi nói chuyện với {giver} để nhận thưởng nhiệm vụ \"{}\"",
            q.name
        ));
        return false;
    }
    let mut lines = Vec::new();
    if !gifts.is_empty() {
        out.bag_changed = true;
    }
    if q.reward.exp > 0 {
        lines.push(format!("{} kinh nghiệm", q.reward.exp));
        // Lên cấp không hồi máu: docs/rules/characters.md
        let up = characters::gain_exp(&mut p.character, q.reward.exp, cat);
        if up > 0 {
            out.notices.push(format!("Lên cấp {}!", p.character.level));
        }
        out.character_changed = true;
    }
    if q.reward.xu > 0 {
        lines.push(format!("{} Xu khóa", q.reward.xu));
        crate::wallet::gain(
            &mut p.character,
            crate::wallet::Currency::XuKhoa,
            q.reward.xu,
        );
        out.character_changed = true;
    }
    for &(item, qty) in &gifts {
        lines.push(format!("{qty} {}", cat.item_name(item)));
    }
    p.quests[i].done = true;
    out.completed.push((q.id, lines));
    out.quests_changed = true;
    true
}

pub fn talk(cat: &Catalog, p: &mut Player, npc_id: u32, out: &mut Outcome) -> Result<(), String> {
    let c = &p.character;
    crate::npc_menu::reach(cat, c.map, c.x, c.y, npc_id)?;
    let mut matched = false;
    for i in 0..p.quests.len() {
        if p.quests[i].done {
            continue;
        }
        let Some(q) = cat.quest(p.quests[i].quest_id) else {
            continue;
        };
        let at = p.quests[i].step as usize;
        match q.steps.get(at) {
            Some(Step::Talk { npc, .. }) if *npc == npc_id => {
                matched = true;
                finish_step(p, i, q, out);
            }
            Some(Step::Duel { npc, mob, .. }) if *npc == npc_id => {
                matched = true;
                if out.duel.is_none() {
                    out.duel = Some((npc_id, *mob));
                }
            }
            Some(Step::Give {
                npc, item, count, ..
            }) if *npc == npc_id => {
                matched = true;
                if items::remove(&mut p.bag, *item, *count) {
                    out.bag_changed = true;
                    finish_step(p, i, q, out);
                } else {
                    let have = items::count(&p.bag, *item);
                    out.says.push((
                        npc_id,
                        format!(
                            "Cậu mới có {have}/{count} {}. Đủ rồi hãy quay lại nhé.",
                            cat.item_name(*item)
                        ),
                    ));
                }
            }
            // Đã xong hết bước nhưng lần trước túi đầy: nói chuyện với người giao để nhận lại.
            None if q.giver == npc_id => matched = true,
            _ => {}
        }
    }
    if !matched {
        out.greeted = Some(npc_id);
    }
    refresh(cat, p, out);
    Ok(())
}

pub fn battle_over(
    cat: &Catalog,
    p: &mut Player,
    mob_id: u32,
    dealt: u64,
    won: bool,
    out: &mut Outcome,
) {
    for i in 0..p.quests.len() {
        if p.quests[i].done {
            continue;
        }
        let Some(q) = cat.quest(p.quests[i].quest_id) else {
            continue;
        };
        let step = q.steps.get(p.quests[i].step as usize);
        let add = match step {
            Some(Step::Kill { mob, .. }) if *mob == mob_id && won => 1,
            Some(Step::Duel { mob, .. }) if *mob == mob_id && won => 1,
            Some(Step::Damage { mob, .. }) if *mob == mob_id => dealt.min(u32::MAX as u64) as u32,
            _ => 0,
        };
        if add > 0 {
            let need = step.map_or(1, |s| s.need());
            p.quests[i].progress = p.quests[i].progress.saturating_add(add).min(need);
            out.quests_changed = true;
            if p.quests[i].progress >= need {
                finish_step(p, i, q, out);
            }
        }
    }
    refresh(cat, p, out);
}

fn did(cat: &Catalog, p: &mut Player, out: &mut Outcome, kind: fn(&Step) -> bool) {
    for i in 0..p.quests.len() {
        if p.quests[i].done {
            continue;
        }
        let Some(q) = cat.quest(p.quests[i].quest_id) else {
            continue;
        };
        if q.steps.get(p.quests[i].step as usize).is_some_and(kind) {
            finish_step(p, i, q, out);
        }
    }
    refresh(cat, p, out);
}

pub fn added_points(cat: &Catalog, p: &mut Player, out: &mut Outcome) {
    did(cat, p, out, |s| matches!(s, Step::Stat { .. }));
}

pub fn learned_skill(cat: &Catalog, p: &mut Player, out: &mut Outcome) {
    did(cat, p, out, |s| matches!(s, Step::Skill { .. }));
}

/// Gói OpenPanel: xong bước `open` của đúng bảng đó; bảng khác hay không có bước nào thì không đổi gì.
pub fn opened(cat: &Catalog, p: &mut Player, panel: Panel, out: &mut Outcome) {
    for i in 0..p.quests.len() {
        if p.quests[i].done {
            continue;
        }
        let Some(q) = cat.quest(p.quests[i].quest_id) else {
            continue;
        };
        if let Some(Step::Open { panel: want, .. }) = q.steps.get(p.quests[i].step as usize) {
            if *want == panel {
                finish_step(p, i, q, out);
            }
        }
    }
    refresh(cat, p, out);
}

pub fn entered_map(cat: &Catalog, p: &mut Player, map: u16, x: u16, y: u16, out: &mut Outcome) {
    let c = &mut p.character;
    if (c.map, c.x, c.y) != (map, x, y) {
        (c.map, c.x, c.y) = (map, x, y);
        out.character_changed = true;
    }
    refresh(cat, p, out);
}

#[cfg(test)]
mod tests;
