//! Nhiệm vụ: server quyết định hết (client không bao giờ báo "đã xong"; riêng bước `open` client báo đã mở bảng nào).
//! Luật: docs/rules/quests.md
//! Hàm chỉ đổi `Player` và `Outcome`; server chạy chúng trong `Store::update_player` (một transaction).

use crate::characters;
use crate::data::{Catalog, MobDef, Panel, QuestDef, Step};
use crate::items;
use crate::model::{Player, QuestProgress};

use crate::action::{CommonNotice, GameError, Notice, Outcome};

mod messages;
pub use messages::{QuestNotice, Say};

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
                .push((step.npc().unwrap_or(q.giver), Say::Content(say.to_string())));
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
        let quest = q.name.clone();
        out.notices.push(match cat.npc(q.giver) {
            Some(n) => QuestNotice::BagFull {
                giver: n.name.clone(),
                quest,
            },
            None => QuestNotice::BagFullNoGiver { quest },
        });
        return false;
    }
    let mut lines: Vec<Notice> = Vec::new();
    if !gifts.is_empty() {
        out.bag_changed = true;
    }
    if q.reward.exp > 0 {
        lines.push(CommonNotice::RewardExp { exp: q.reward.exp }.into());
        // Lên cấp không hồi máu: docs/rules/characters.md
        let up = characters::gain_exp(&mut p.character, q.reward.exp, cat);
        if up > 0 {
            out.notices.push(CommonNotice::LevelUp {
                level: p.character.level,
            });
        }
        out.character_changed = true;
    }
    if q.reward.xu > 0 {
        lines.push(QuestNotice::RewardXuKhoa { xu: q.reward.xu }.into());
        crate::wallet::gain(
            &mut p.character,
            crate::wallet::Currency::XuKhoa,
            q.reward.xu,
        );
        out.character_changed = true;
    }
    for &(item, qty) in &gifts {
        lines.push(
            QuestNotice::RewardItem {
                qty,
                item: cat.item_name(item),
            }
            .into(),
        );
    }
    p.quests[i].done = true;
    out.completed.push((q.id, lines));
    out.quests_changed = true;
    true
}

pub fn talk(
    cat: &Catalog,
    p: &mut Player,
    npc_id: u32,
    out: &mut Outcome,
) -> Result<(), GameError> {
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
                        Say::Quest(QuestNotice::NotEnough {
                            have,
                            count: *count,
                            item: cat.item_name(*item),
                        }),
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

/// Bước "Đạt cấp N" gợi ý quái cao hơn cấp nhân vật tối đa ngần này cấp ([`level_step_mob`]).
pub const LEVEL_STEP_MOB_ABOVE: u16 = 2;

/// Đang chờ bước "Đạt cấp N" ở một nhiệm vụ: lên cấp thì quái gợi ý ([`level_step_mob`]) có thể đổi, server gửi lại đích.
pub fn waits_for_level(cat: &Catalog, p: &Player) -> bool {
    p.quests.iter().filter(|q| !q.done).any(|q| {
        cat.quest(q.quest_id)
            .and_then(|d| d.steps.get(q.step as usize))
            .is_some_and(|s| matches!(s, Step::Level { .. }))
    })
}

/// Quái gợi ý cho bước "Đạt cấp N" và các bản đồ có nó mà nhân vật vào được (theo thứ tự `[[spawn]]`), để bấm nhiệm vụ thì
/// tự tìm đường tới đó đánh lên cấp (bản làm lại, khác gốc có chủ ý 08/12: game gốc báo "Bước này không tự tìm đường được").
/// Xét quái thường (không boss) có ô sinh ở bản đồ vào được ([`crate::travel::can_enter`]); lấy con cấp cao nhất không quá
/// cấp nhân vật + [`LEVEL_STEP_MOB_ABOVE`] (cùng cấp: mã nhỏ hơn), không có con nào thì con cấp thấp nhất. Không có quái
/// nào: `None`. docs/rules/quests.md#bước-đạt-cấp
pub fn level_step_mob(cat: &Catalog, p: &Player) -> Option<(u32, Vec<u16>)> {
    let mut found: Vec<(&MobDef, Vec<u16>)> = Vec::new();
    for s in &cat.spawns {
        // Quái thủ thành của 12 châu chỉ có ở khu Công thành: không gợi ý.
        let Some(m) = cat
            .mob(s.mob)
            .filter(|m| !m.boss && !cat.clan_siege.is_guard(m.id))
        else {
            continue;
        };
        if !crate::travel::can_enter(cat, p, s.map) {
            continue;
        }
        match found.iter_mut().find(|(f, _)| f.id == m.id) {
            Some((_, maps)) if !maps.contains(&s.map) => maps.push(s.map),
            Some(_) => {}
            None => found.push((m, vec![s.map])),
        }
    }
    let cap = p.character.level.saturating_add(LEVEL_STEP_MOB_ABOVE);
    let pick = found
        .iter()
        .filter(|(m, _)| m.level <= cap)
        .max_by_key(|(m, _)| (m.level, std::cmp::Reverse(m.id)))
        .or_else(|| found.iter().min_by_key(|(m, _)| (m.level, m.id)))?;
    Some((pick.0.id, pick.1.clone()))
}

#[cfg(test)]
mod tests;
