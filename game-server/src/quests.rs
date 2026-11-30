//! Nhiệm vụ: bộ xử lý sự kiện. Dữ liệu nhiệm vụ ở `world` (`data/world.toml`).
//!
//! Server quyết định hết: client chỉ báo việc mình làm (nói chuyện với NPC…), không bao giờ báo "đã xong".
//! Mỗi sự kiện (nói chuyện, thắng trận, vào bản đồ, lên cấp) đi qua các nhiệm vụ đang làm: bước hiện tại khớp thì
//! cộng tiến độ, đủ thì sang bước sau; bước đã thoả sẵn (đủ cấp, đang ở bản đồ đó) thì bỏ qua luôn; hết bước thì
//! trả thưởng. Nhiệm vụ tự nhận khi đủ điều kiện (cấp, nhiệm vụ trước), như nhiệm vụ chính trong game.
//!
//! Nói chuyện với NPC phải đứng gần NPC (`world::TALK_RANGE`), không có báo cáo từ xa. Vị trí là vị trí server
//! giữ (gói Move đã kiểm), không phải vị trí client tự khai lúc nói chuyện.
//!
//! Các hàm xử lý chỉ đổi `Player` trong bộ nhớ và ghi lại việc đã xảy ra vào `Outcome`; server chạy chúng trong
//! `Store::update_player` nên mọi thay đổi (tiến độ, EXP, Xu, túi) được lưu cùng một transaction.

use crate::characters;
use crate::items;
use crate::stats;
use crate::store::{Player, QuestProgress};
use crate::world::{near, Catalog, QuestDef, Step, TALK_RANGE};

/// Việc đã xảy ra trong một lần xử lý, để server gửi gói tương ứng.
#[derive(Debug, Default, Clone, PartialEq, Eq)]
pub struct Outcome {
    /// Lời NPC: `(mã NPC, lời)`.
    pub says: Vec<(u32, String)>,
    /// Nhiệm vụ vừa nhận.
    pub accepted: Vec<u32>,
    /// Nhiệm vụ vừa trả: `(mã, các dòng phần thưởng)`.
    pub completed: Vec<(u32, Vec<String>)>,
    /// Thông báo ngắn cho người chơi (túi đầy, chưa đủ vật phẩm…).
    pub notices: Vec<String>,
    /// Danh sách nhiệm vụ đang làm có đổi (nhận mới, sang bước, tiến độ, trả).
    pub quests_changed: bool,
    pub character_changed: bool,
    pub bag_changed: bool,
    /// Đồ đang mặc có đổi.
    pub equipment_changed: bool,
    /// Kỹ năng đã học có đổi.
    pub skills_changed: bool,
    /// Độ bền của đồ có đổi (hao sau trận, sửa) ngoài các lần túi hay đồ đang mặc đổi.
    pub durability_changed: bool,
    /// Hiệu ứng có hạn giờ (x2 EXP) có đổi.
    pub effects_changed: bool,
    /// Bước tỷ thí: vào trận với quái `(mã NPC, mã quái)` của NPC.
    pub duel: Option<(u32, u32)>,
    /// Nhiệm vụ ngày: nhận, hủy, trả, tiến độ (`daily.rs`), mỗi mục một gói DailyQuest.
    pub daily: Vec<crate::daily::News>,
    /// Túi trước lần xử lý (server điền khi `bag_changed`), để chỉ gửi các ô đổi (gói BagSlots).
    pub bag_before: Option<Vec<crate::store::BagItem>>,
}

/// Nhận các nhiệm vụ đủ điều kiện và bỏ qua các bước đã thoả. Gọi lúc vào game và sau mỗi thay đổi lớn.
pub fn refresh(cat: &Catalog, p: &mut Player, out: &mut Outcome) {
    // Mỗi lần trả thưởng có thể lên cấp và mở nhiệm vụ mới, nên lặp tới khi không còn gì đổi.
    // Giới hạn số vòng phòng khi dữ liệu có chuỗi nhiệm vụ tự xong liên tiếp quá dài.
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

/// Bỏ qua các bước đã thoả của nhiệm vụ thứ `i`; hết bước thì trả thưởng nếu túi đủ chỗ.
/// Trả `true` nếu có gì đổi.
fn settle(cat: &Catalog, p: &mut Player, i: usize, out: &mut Outcome) -> bool {
    let Some(q) = cat.quest(p.quests[i].quest_id) else {
        return false; // nhiệm vụ đã bị xoá khỏi dữ liệu: giữ nguyên tiến độ, không làm gì
    };
    let mut changed = false;
    while let Some(step) = q.steps.get(p.quests[i].step as usize) {
        let met = match step {
            Step::Level { level, .. } => p.character.level >= *level,
            Step::Reach { map, .. } => p.character.map == *map,
            // Như game gốc: đã học kỹ năng nào từ trước thì bước này xong ngay.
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

/// Xong bước hiện tại của nhiệm vụ thứ `i`: lời NPC của bước (nếu có) rồi sang bước sau.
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

/// Đồ thưởng của nhiệm vụ `q` cho nhân vật này: `female` thay `items` khi là nữ (hàng Giới Tính = 1), cộng một món
/// của `one_of`. Món ngẫu nhiên chọn theo mã nhân vật và nhiệm vụ, để lần nhận lại sau khi túi đầy ra cùng món.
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

/// Trả thưởng nhiệm vụ thứ `i`. Túi không đủ chỗ thì giữ nhiệm vụ ở trạng thái chờ nhận thưởng.
fn complete(cat: &Catalog, p: &mut Player, i: usize, q: &QuestDef, out: &mut Outcome) -> bool {
    let gifts = reward_items(p, q);
    if !gifts.is_empty() && !items::add(cat, &mut p.bag, &gifts) {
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
        let up = characters::gain_exp(&mut p.character, q.reward.exp, cat);
        if up > 0 {
            stats::refill(cat, p);
            out.notices.push(format!("Lên cấp {}!", p.character.level));
        }
        out.character_changed = true;
    }
    if q.reward.xu > 0 {
        lines.push(format!("{} Xu", q.reward.xu));
        p.character.xu = p.character.xu.saturating_add(q.reward.xu);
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

/// Người chơi nói chuyện với NPC `npc_id`. Lỗi (NPC không có, không cùng bản đồ) trả câu báo.
pub fn talk(cat: &Catalog, p: &mut Player, npc_id: u32, out: &mut Outcome) -> Result<(), String> {
    let npc = cat
        .npc(npc_id)
        .ok_or_else(|| format!("Không có NPC {npc_id}"))?;
    let c = &p.character;
    if npc.map != c.map {
        return Err(format!(
            "Hãy đến {} để gặp {}",
            cat.map_name(npc.map),
            npc.name
        ));
    }
    if !near(c.x, c.y, npc.x, npc.y, TALK_RANGE) {
        return Err(format!("Hãy lại gần {} để nói chuyện", npc.name));
    }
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
        out.says.push((
            npc_id,
            format!("{}: Chào cậu. Hôm nay trời đẹp nhỉ.", npc.name),
        ));
    }
    refresh(cat, p, out);
    Ok(())
}

/// Hết một trận với quái `mob_id`, người chơi đã gây `dealt` sát thương: bước "Gây N sát thương" cộng dồn (thắng
/// hay thua), bước diệt quái và tỷ thí chỉ tính khi thắng.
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

/// Bước hiện tại là `kind` (Nâng điểm tiềm năng, Sử dụng điểm kỹ năng) thì xong.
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

/// Người chơi vừa cộng điểm tiềm năng.
pub fn added_points(cat: &Catalog, p: &mut Player, out: &mut Outcome) {
    did(cat, p, out, |s| matches!(s, Step::Stat { .. }));
}

/// Người chơi vừa học hay nâng một kỹ năng.
pub fn learned_skill(cat: &Catalog, p: &mut Player, out: &mut Outcome) {
    did(cat, p, out, |s| matches!(s, Step::Skill { .. }));
}

/// Nhân vật vừa sang bản đồ `map` ở `(x, y)` (qua cổng).
pub fn entered_map(cat: &Catalog, p: &mut Player, map: u16, x: u16, y: u16, out: &mut Outcome) {
    let c = &mut p.character;
    if (c.map, c.x, c.y) != (map, x, y) {
        (c.map, c.x, c.y) = (map, x, y);
        out.character_changed = true;
    }
    refresh(cat, p, out);
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::items::starter_bag;
    use crate::store::{BagItem, Character};

    /// Đứng cạnh NPC rồi nói chuyện.
    fn talk_near(cat: &Catalog, p: &mut Player, npc: u32, out: &mut Outcome) -> Result<(), String> {
        let n = cat.npc(npc).unwrap();
        if n.map == p.character.map {
            (p.character.x, p.character.y) = (n.x + 40, n.y);
        }
        talk(cat, p, npc, out)
    }

    fn player() -> Player {
        Player {
            character: Character {
                id: 1,
                username: "an".into(),
                name: "Lý Công Uẩn".into(),
                element: 1,
                level: 1,
                exp: 0,
                hp: 100,
                xu: 0,
                map: 1,
                x: 200,
                y: 400,
                appearance: [0; 6],
                ..Default::default()
            },
            bag: starter_bag(&Catalog::sample()),
            quests: Vec::new(),
            equipment: Vec::new(),
            skills: Vec::new(),
            daily: Default::default(),
        }
    }

    /// Bốn loại bước của game gốc: nâng điểm tiềm năng, dùng điểm kỹ năng, gây N sát thương, tỷ thí với NPC.
    #[test]
    fn stat_skill_damage_and_duel_steps() {
        use crate::world::{Requires, Reward};
        let mut cat = Catalog::sample();
        let npc = cat.npcs.iter().find(|n| n.map == 1).unwrap().id;
        let (mob, other) = (cat.mobs[0].id, cat.mobs[1].id);
        let say = |t: &str| Some(t.to_string());
        cat.quests = vec![QuestDef {
            id: 900,
            name: "Thử Bước".into(),
            description: String::new(),
            giver: npc,
            requires: Requires::default(),
            steps: vec![
                Step::Stat {
                    text: "Nâng điểm tiềm năng".into(),
                    say: say("Sức mạnh không chỉ đến từ thể lực."),
                },
                Step::Skill {
                    text: "Sử dụng điểm kỹ năng".into(),
                    say: None,
                },
                Step::Damage {
                    mob,
                    amount: 100,
                    text: "Gây 100 sát thương lên quái".into(),
                    say: None,
                },
                Step::Duel {
                    npc,
                    mob,
                    text: "Tỷ thí".into(),
                    say: say("Khá lắm."),
                },
            ],
            reward: Reward {
                exp: 10,
                ..Default::default()
            },
        }];
        let mut p = player();
        refresh(&cat, &mut p, &mut Outcome::default());
        assert_eq!(state(&p, 900), Some((0, 0, false)));
        // Thắng trận hay học kỹ năng không làm xong bước nâng điểm.
        battle_over(&cat, &mut p, mob, 500, true, &mut Outcome::default());
        assert_eq!(state(&p, 900), Some((0, 0, false)));
        let mut out = Outcome::default();
        added_points(&cat, &mut p, &mut out);
        assert_eq!(
            out.says,
            [(npc, "Sức mạnh không chỉ đến từ thể lực.".to_string())]
        );
        assert_eq!(state(&p, 900), Some((1, 0, false)));
        learned_skill(&cat, &mut p, &mut Outcome::default());
        assert_eq!(state(&p, 900), Some((2, 0, false)));
        // Sát thương cộng dồn qua các trận, kể cả trận thua; quái khác không tính.
        battle_over(&cat, &mut p, mob, 60, false, &mut Outcome::default());
        battle_over(&cat, &mut p, other, 90, true, &mut Outcome::default());
        assert_eq!(state(&p, 900), Some((2, 60, false)));
        battle_over(&cat, &mut p, mob, 60, true, &mut Outcome::default());
        assert_eq!(state(&p, 900), Some((3, 0, false)));
        // Tỷ thí: nói chuyện với NPC thì vào trận với quái của NPC; chỉ thắng mới xong.
        let mut out = Outcome::default();
        talk_near(&cat, &mut p, npc, &mut out).unwrap();
        assert_eq!(
            (out.duel, state(&p, 900)),
            (Some((npc, mob)), Some((3, 0, false)))
        );
        battle_over(&cat, &mut p, mob, 0, false, &mut Outcome::default());
        assert_eq!(state(&p, 900), Some((3, 0, false)));
        let mut out = Outcome::default();
        battle_over(&cat, &mut p, mob, 0, true, &mut out);
        assert_eq!(state(&p, 900), Some((4, 0, true)));
        assert_eq!(out.says, [(npc, "Khá lắm.".to_string())]);
        assert_eq!(out.completed, [(900, vec!["10 kinh nghiệm".to_string()])]);

        // Như game gốc: đã học kỹ năng từ trước thì bước dùng điểm kỹ năng xong ngay.
        cat.quests[0].steps.remove(0);
        let mut p = player();
        p.skills.push(crate::store::SkillLevel {
            skill_id: 1000,
            level: 1,
        });
        refresh(&cat, &mut p, &mut Outcome::default());
        assert_eq!(state(&p, 900), Some((1, 0, false)));
    }

    /// Chạy trọn chuỗi nhiệm vụ chính 2–45 của game gốc trên thế giới thật (`data/world.toml`): mỗi bước làm đúng
    /// việc của nó (nói chuyện tận nơi, lên cấp, diệt quái, gây sát thương boss, tỷ thí, cộng điểm, học kỹ năng).
    #[test]
    fn the_original_main_chain_runs_from_2_to_45() {
        let cat = Catalog::builtin();
        for female in [false, true] {
            let mut p = player();
            p.character.appearance[0] = female as u8;
            p.bag.clear();
            let mut out = Outcome::default();
            refresh(&cat, &mut p, &mut out);
            assert_eq!(out.accepted, [2]);
            let mut gifts: Vec<(u32, Vec<String>)> = Vec::new();
            for _ in 0..2000 {
                let Some(i) = p.quests.iter().position(|s| !s.done) else {
                    break;
                };
                let q = cat.quest(p.quests[i].quest_id).unwrap();
                let step = q.steps[p.quests[i].step as usize].clone();
                let mut out = Outcome::default();
                match &step {
                    Step::Level { level, .. } => {
                        let need = (p.character.level..*level)
                            .map(|l| cat.exp_to_next(l))
                            .sum::<u64>();
                        characters::gain_exp(&mut p.character, need, &cat);
                        refresh(&cat, &mut p, &mut out);
                    }
                    Step::Talk { npc, .. } | Step::Give { npc, .. } => {
                        p.character.map = cat.npc(*npc).unwrap().map;
                        talk_near(&cat, &mut p, *npc, &mut out).unwrap();
                    }
                    Step::Kill { mob, count, .. } => {
                        for _ in 0..*count {
                            battle_over(&cat, &mut p, *mob, 0, true, &mut out);
                        }
                    }
                    Step::Damage { mob, amount, .. } => {
                        // Boss trăm nghìn HP: thua mà vẫn cộng dồn sát thương.
                        battle_over(&cat, &mut p, *mob, *amount as u64 / 2, false, &mut out);
                        battle_over(&cat, &mut p, *mob, *amount as u64, false, &mut out);
                    }
                    Step::Duel { npc, mob, .. } => {
                        p.character.map = cat.npc(*npc).unwrap().map;
                        talk_near(&cat, &mut p, *npc, &mut out).unwrap();
                        assert_eq!(out.duel, Some((*npc, *mob)));
                        battle_over(&cat, &mut p, *mob, 0, true, &mut out);
                    }
                    Step::Stat { .. } => added_points(&cat, &mut p, &mut out),
                    Step::Skill { .. } => learned_skill(&cat, &mut p, &mut out),
                    Step::Reach { map, .. } => entered_map(&cat, &mut p, *map, 100, 100, &mut out),
                }
                gifts.extend(out.completed);
            }
            let done: Vec<u32> = p
                .quests
                .iter()
                .filter(|s| s.done)
                .map(|s| s.quest_id)
                .collect();
            assert_eq!(done, (2..=45).collect::<Vec<_>>(), "nữ: {female}");
            // Thưởng như game gốc: nhiệm vụ 2 một vũ khí, nhiệm vụ 3 bộ đồ theo giới tính, nhiệm vụ 4 nhẫn và dây chuyền.
            let q2 = &gifts.iter().find(|g| g.0 == 2).unwrap().1;
            assert_eq!(&q2[..2], ["88 kinh nghiệm", "630 Xu"]);
            assert_eq!(q2.len(), 3, "một vũ khí: {q2:?}");
            let q3 = &gifts.iter().find(|g| g.0 == 3).unwrap().1[2..];
            if female {
                assert_eq!(q3, ["1 Áo Lụa", "1 Giày Lụa", "1 Khăn Vòng"]);
            } else {
                assert_eq!(q3, ["1 Áo Hào Kiệt", "1 Giày Hào Kiệt", "1 Nón Lá"]);
            }
            let q4 = &gifts.iter().find(|g| g.0 == 4).unwrap().1[2..];
            assert_eq!(q4, ["1 Nhẫn Trơn", "1 Dây Chuyền Trơn"]);
            assert!(p.character.level >= 90, "cấp {}", p.character.level);
        }
    }

    fn state(p: &Player, id: u32) -> Option<(u8, u32, bool)> {
        p.quests
            .iter()
            .find(|q| q.quest_id == id)
            .map(|q| (q.step, q.progress, q.done))
    }

    #[test]
    fn the_sample_chain_runs_until_the_battle_step() {
        let cat = Catalog::sample();
        let mut p = player();
        let mut out = Outcome::default();
        refresh(&cat, &mut p, &mut out);
        assert_eq!(out.accepted, [1]);
        assert_eq!(state(&p, 1), Some((0, 0, false)));

        // Nói với Thợ Rèn trước khi tới bước đó: chỉ là lời chào.
        let mut out = Outcome::default();
        talk_near(&cat, &mut p, 2, &mut out).unwrap();
        assert_eq!(state(&p, 1), Some((0, 0, false)));
        assert!(out.says[0].1.contains("Chào cậu"));

        for npc in [1, 2] {
            talk_near(&cat, &mut p, npc, &mut Outcome::default()).unwrap();
        }
        assert_eq!(state(&p, 1), Some((2, 0, false)));
        let mut out = Outcome::default();
        talk_near(&cat, &mut p, 1, &mut out).unwrap();
        // Xong nhiệm vụ 1: 100 EXP lên cấp 2, 500 Xu, 5 bình máu; nhận luôn nhiệm vụ 2 và bỏ qua bước "Đạt cấp 2".
        assert_eq!(state(&p, 1), Some((3, 0, true)));
        assert_eq!(
            out.completed,
            [(
                1,
                vec![
                    "100 kinh nghiệm".into(),
                    "500 Xu".into(),
                    "5 Bình máu nhỏ".into()
                ]
            )]
        );
        assert_eq!((p.character.level, p.character.xu), (2, 500));
        assert_eq!(items::count(&p.bag, 1), 15);
        assert_eq!(out.accepted, [2]);
        assert_eq!(state(&p, 2), Some((1, 0, false)));
        assert!(out.character_changed && out.bag_changed && out.quests_changed);

        // Đưa bình máu: thiếu thì NPC báo và không trừ.
        talk_near(&cat, &mut p, 2, &mut Outcome::default()).unwrap();
        items::remove(&mut p.bag, 1, 12);
        let mut out = Outcome::default();
        talk_near(&cat, &mut p, 2, &mut out).unwrap();
        assert!(out.says[0].1.contains("3/5"));
        assert_eq!(state(&p, 2), Some((2, 0, false)));
        items::add(&cat, &mut p.bag, &[(1, 2)]);
        talk_near(&cat, &mut p, 2, &mut Outcome::default()).unwrap();
        assert_eq!(items::count(&p.bag, 1), 0);
        talk_near(&cat, &mut p, 1, &mut Outcome::default()).unwrap();
        assert_eq!(state(&p, 2), Some((4, 0, true)));
        assert_eq!(p.character.level, 3);

        // Nhiệm vụ 3: gặp Trưởng Làng, tới Rừng Tre, diệt 5 Lợn Rừng.
        talk_near(&cat, &mut p, 1, &mut Outcome::default()).unwrap();
        assert_eq!(state(&p, 3), Some((1, 0, false)));
        battle_over(&cat, &mut p, 1, 0, true, &mut Outcome::default());
        assert_eq!(state(&p, 3), Some((1, 0, false)), "chưa tới bước diệt quái");
        entered_map(&cat, &mut p, 2, 96, 400, &mut Outcome::default());
        assert_eq!(state(&p, 3), Some((2, 0, false)));
        assert_eq!(
            talk_near(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
            "Hãy đến Làng Khởi Đầu để gặp Trưởng Làng"
        );
        assert_eq!(state(&p, 3), Some((2, 0, false)));
        for _ in 0..4 {
            battle_over(&cat, &mut p, 1, 0, true, &mut Outcome::default());
        }
        battle_over(&cat, &mut p, 2, 0, true, &mut Outcome::default());
        assert_eq!(state(&p, 3), Some((2, 4, false)), "quái khác không tính");
        battle_over(&cat, &mut p, 1, 0, true, &mut Outcome::default());
        assert_eq!(state(&p, 3), Some((3, 0, false)));
    }

    #[test]
    fn no_reporting_from_afar() {
        let cat = Catalog::sample();
        let mut p = player(); // đứng ở (200, 400), Trưởng Làng ở (320, 400): cách 120 > 96
        refresh(&cat, &mut p, &mut Outcome::default());
        assert_eq!(
            talk(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
            "Hãy lại gần Trưởng Làng để nói chuyện"
        );
        assert_eq!(state(&p, 1), Some((0, 0, false)));
        p.character.x = 224; // cách 96: vừa đủ gần
        talk(&cat, &mut p, 1, &mut Outcome::default()).unwrap();
        assert_eq!(state(&p, 1), Some((1, 0, false)));
    }

    #[test]
    fn a_full_bag_keeps_the_reward_waiting() {
        let cat = Catalog::sample();
        let mut p = player();
        p.bag = (0..items::BAG_CAPACITY)
            .map(|slot| BagItem {
                slot,
                item_id: 3,
                qty: 1,
                durability: 60,
                ..Default::default()
            })
            .collect();
        refresh(&cat, &mut p, &mut Outcome::default());
        for npc in [1, 2] {
            talk_near(&cat, &mut p, npc, &mut Outcome::default()).unwrap();
        }
        let mut out = Outcome::default();
        talk_near(&cat, &mut p, 1, &mut out).unwrap();
        assert_eq!(state(&p, 1), Some((3, 0, false)), "chờ nhận thưởng");
        assert!(out.notices[0].starts_with("Túi đầy"));
        assert_eq!((p.character.level, p.character.xu), (1, 0));

        // Dọn một ô rồi nói chuyện với người giao nhiệm vụ: nhận thưởng.
        p.bag.pop();
        let mut out = Outcome::default();
        talk_near(&cat, &mut p, 1, &mut out).unwrap();
        assert_eq!(state(&p, 1), Some((3, 0, true)));
        assert_eq!(out.completed.len(), 1);
        assert_eq!(p.character.level, 2);
    }
}
