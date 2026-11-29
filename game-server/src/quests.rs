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
            _ => false,
        };
        if !met {
            break;
        }
        next_step(p, i, out);
        changed = true;
    }
    if p.quests[i].step as usize >= q.steps.len() && complete(cat, p, i, q, out) {
        changed = true;
    }
    changed
}

fn next_step(p: &mut Player, i: usize, out: &mut Outcome) {
    p.quests[i].step += 1;
    p.quests[i].progress = 0;
    out.quests_changed = true;
}

/// Trả thưởng nhiệm vụ thứ `i`. Túi không đủ chỗ thì giữ nhiệm vụ ở trạng thái chờ nhận thưởng.
fn complete(cat: &Catalog, p: &mut Player, i: usize, q: &QuestDef, out: &mut Outcome) -> bool {
    if !q.reward.items.is_empty() && !items::add(cat, &mut p.bag, &q.reward.items) {
        let giver = cat.npc(q.giver).map_or("người giao nhiệm vụ", |n| &n.name);
        out.notices.push(format!(
            "Túi đầy: hãy dọn túi rồi nói chuyện với {giver} để nhận thưởng nhiệm vụ \"{}\"",
            q.name
        ));
        return false;
    }
    let mut lines = Vec::new();
    if !q.reward.items.is_empty() {
        out.bag_changed = true;
    }
    if q.reward.exp > 0 {
        lines.push(format!("{} kinh nghiệm", q.reward.exp));
        let up = characters::gain_exp(&mut p.character, q.reward.exp, &cat.character);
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
    for &(item, qty) in &q.reward.items {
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
            Some(Step::Talk { npc, say, .. }) if *npc == npc_id => {
                matched = true;
                if let Some(say) = say {
                    out.says.push((npc_id, say.clone()));
                }
                next_step(p, i, out);
            }
            Some(Step::Give {
                npc,
                item,
                count,
                say,
                ..
            }) if *npc == npc_id => {
                matched = true;
                if items::remove(&mut p.bag, *item, *count) {
                    out.bag_changed = true;
                    if let Some(say) = say {
                        out.says.push((npc_id, say.clone()));
                    }
                    next_step(p, i, out);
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

/// Người chơi thắng một trận với quái `mob_id`. Chưa có hệ thống trận đấu gọi tới; sẽ nối khi có.
pub fn won_battle(cat: &Catalog, p: &mut Player, mob_id: u32, out: &mut Outcome) {
    for i in 0..p.quests.len() {
        if p.quests[i].done {
            continue;
        }
        let Some(q) = cat.quest(p.quests[i].quest_id) else {
            continue;
        };
        if let Some(Step::Kill { mob, count, .. }) = q.steps.get(p.quests[i].step as usize) {
            if *mob == mob_id {
                p.quests[i].progress += 1;
                out.quests_changed = true;
                if p.quests[i].progress >= *count {
                    next_step(p, i, out);
                }
            }
        }
    }
    refresh(cat, p, out);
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
                mp: 50,
                xu: 0,
                map: 1,
                x: 200,
                y: 400,
                appearance: [0; 6],
                ..Default::default()
            },
            bag: starter_bag(&Catalog::builtin()),
            quests: Vec::new(),
            equipment: Vec::new(),
            skills: Vec::new(),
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
        let cat = Catalog::builtin();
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
        won_battle(&cat, &mut p, 1, &mut Outcome::default());
        assert_eq!(state(&p, 3), Some((1, 0, false)), "chưa tới bước diệt quái");
        entered_map(&cat, &mut p, 2, 96, 400, &mut Outcome::default());
        assert_eq!(state(&p, 3), Some((2, 0, false)));
        assert_eq!(
            talk_near(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
            "Hãy đến Làng Khởi Đầu để gặp Trưởng Làng"
        );
        assert_eq!(state(&p, 3), Some((2, 0, false)));
        for _ in 0..4 {
            won_battle(&cat, &mut p, 1, &mut Outcome::default());
        }
        won_battle(&cat, &mut p, 2, &mut Outcome::default());
        assert_eq!(state(&p, 3), Some((2, 4, false)), "quái khác không tính");
        won_battle(&cat, &mut p, 1, &mut Outcome::default());
        assert_eq!(state(&p, 3), Some((3, 0, false)));
    }

    #[test]
    fn no_reporting_from_afar() {
        let cat = Catalog::builtin();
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
        let cat = Catalog::builtin();
        let mut p = player();
        p.bag = (0..items::BAG_CAPACITY)
            .map(|slot| BagItem {
                slot,
                item_id: 3,
                qty: 1,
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
