use super::*;
use crate::action::Notice;
use crate::items::starter_bag;
use crate::model::{BagItem, Character};

fn talk_near(cat: &Catalog, p: &mut Player, npc: u32, out: &mut Outcome) -> Result<(), GameError> {
    let n = cat.npc(npc).unwrap();
    if n.map == p.character.map {
        (p.character.x, p.character.y) = (n.x + 40, n.y);
    }
    talk(cat, p, npc, out)
}

fn content(s: &str) -> Say {
    Say::Content(s.to_string())
}

fn exp(exp: u64) -> Notice {
    crate::action::CommonNotice::RewardExp { exp }.into()
}

fn xu(xu: u64) -> Notice {
    QuestNotice::RewardXu { xu }.into()
}

fn item(qty: u16, item: &str) -> Notice {
    QuestNotice::RewardItem {
        qty,
        item: item.to_string(),
    }
    .into()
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
        welfare: Default::default(),
        titles: Vec::new(),
        stash: Vec::new(),
        outbox: Vec::new(),
    }
}

#[test]
fn stat_skill_damage_and_duel_steps() {
    use crate::data::{Requires, Reward};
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
                count: 1,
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
    battle_over(&cat, &mut p, mob, 500, true, &mut Outcome::default());
    assert_eq!(state(&p, 900), Some((0, 0, false)));
    let mut out = Outcome::default();
    added_points(&cat, &mut p, &mut out);
    assert_eq!(
        out.says,
        [(npc, content("Sức mạnh không chỉ đến từ thể lực."))]
    );
    assert_eq!(state(&p, 900), Some((1, 0, false)));
    learned_skill(&cat, &mut p, &mut Outcome::default());
    assert_eq!(state(&p, 900), Some((2, 0, false)));
    battle_over(&cat, &mut p, mob, 60, false, &mut Outcome::default());
    battle_over(&cat, &mut p, other, 90, true, &mut Outcome::default());
    assert_eq!(state(&p, 900), Some((2, 60, false)));
    battle_over(&cat, &mut p, mob, 60, true, &mut Outcome::default());
    assert_eq!(state(&p, 900), Some((3, 0, false)));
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
    assert_eq!(out.says, [(npc, content("Khá lắm."))]);
    assert_eq!(out.completed, [(900, vec![exp(10)])]);

    cat.quests[0].steps.remove(0);
    let mut p = player();
    p.skills.push(crate::model::SkillLevel {
        skill_id: 1000,
        level: 1,
    });
    refresh(&cat, &mut p, &mut Outcome::default());
    assert_eq!(state(&p, 900), Some((1, 0, false)));
}

#[test]
/// 1–62 của game gốc, 63–80 chuỗi Thiên Môn – Mẫu Sơn, 81–88 chuỗi Tuyết Lĩnh, 89–96 chuỗi Hỏa Diệm Sơn, 97–104 chuỗi Vạn Độc
/// Trạch, 105–112 chuỗi Bích Hải Đảo của project.
fn the_main_chain_runs_from_1_to_112() {
    let cat = Catalog::measured();
    for female in [false, true] {
        let mut p = player();
        p.character.appearance[0] = female as u8;
        p.bag.clear();
        let mut out = Outcome::default();
        refresh(&cat, &mut p, &mut out);
        assert_eq!(out.accepted, [1], "nhân vật mới: Nhiệm vụ tân thủ");
        let mut gifts: Vec<(u32, Vec<Notice>)> = Vec::new();
        let mut duels_53 = 0;
        let mut camp_duels = 0;
        let mut snow_duels = 0;
        let mut fire_duels = 0;
        let mut swamp_duels = 0;
        let mut coast_duels = 0;
        for _ in 0..3000 {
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
                    battle_over(&cat, &mut p, *mob, *amount as u64 / 2, false, &mut out);
                    battle_over(&cat, &mut p, *mob, *amount as u64, false, &mut out);
                }
                Step::Duel { npc, mob, .. } => {
                    p.character.map = cat.npc(*npc).unwrap().map;
                    talk_near(&cat, &mut p, *npc, &mut out).unwrap();
                    assert_eq!(out.duel, Some((*npc, *mob)));
                    if *npc == 139 {
                        duels_53 += 1;
                    }
                    if *npc == 178 {
                        camp_duels += 1;
                    }
                    if *npc == 183 {
                        snow_duels += 1;
                    }
                    if *npc == 188 {
                        fire_duels += 1;
                    }
                    if *npc == 193 {
                        swamp_duels += 1;
                    }
                    if *npc == 198 {
                        coast_duels += 1;
                    }
                    battle_over(&cat, &mut p, *mob, 0, true, &mut out);
                }
                Step::Stat { .. } => added_points(&cat, &mut p, &mut out),
                Step::Skill { .. } => learned_skill(&cat, &mut p, &mut out),
                Step::Reach { map, .. } => entered_map(&cat, &mut p, *map, 100, 100, &mut out),
                Step::Open { panel, .. } => opened(&cat, &mut p, *panel, &mut out),
            }
            gifts.extend(out.completed);
        }
        let done: Vec<u32> = p
            .quests
            .iter()
            .filter(|s| s.done)
            .map(|s| s.quest_id)
            .collect();
        assert_eq!(done, (1..=112).collect::<Vec<_>>(), "nữ: {female}");
        assert_eq!(
            duels_53, 3,
            "nhiệm vụ 53: thắng Lính Tân Trạch 3 lần (count = 3)"
        );
        assert_eq!(camp_duels, 3, "nhiệm vụ 78: thắng Tàn Binh Vệ Xích 3 lần");
        let q80 = &gifts.iter().find(|g| g.0 == 80).unwrap().1;
        assert_eq!(&q80[..2], [exp(30_890), xu(12_560)]);
        assert_eq!(snow_duels, 3, "nhiệm vụ 86: thắng Hộ Quân Tuyết Lĩnh 3 lần");
        let q88 = &gifts.iter().find(|g| g.0 == 88).unwrap().1;
        assert_eq!(&q88[..2], [exp(34_200), xu(13_660)]);
        assert_eq!(fire_duels, 3, "nhiệm vụ 95: thắng Hỏa Vệ Binh 3 lần");
        let q96 = &gifts.iter().find(|g| g.0 == 96).unwrap().1;
        assert_eq!(&q96[..2], [exp(44_830), xu(14_770)]);
        assert_eq!(
            swamp_duels, 3,
            "nhiệm vụ 103: thắng Kiếm Khách Rừng Tre 3 lần"
        );
        let q104 = &gifts.iter().find(|g| g.0 == 104).unwrap().1;
        assert_eq!(&q104[..2], [exp(56_640), xu(15_870)]);
        assert_eq!(coast_duels, 3, "nhiệm vụ 111: thắng Nữ Hiệp Sóng Bạc 3 lần");
        let q112 = &gifts.iter().find(|g| g.0 == 112).unwrap().1;
        assert_eq!(&q112[..2], [exp(68_920), xu(16_840)]);
        assert_eq!(
            p.character.map, 16,
            "nhiệm vụ 112 kết ở Bạch Vân Tiên Ông (M16)"
        );
        let q2 = &gifts.iter().find(|g| g.0 == 2).unwrap().1;
        assert_eq!(&q2[..2], [exp(88), xu(630)]);
        assert_eq!(q2.len(), 3, "một vũ khí: {q2:?}");
        let q3 = &gifts.iter().find(|g| g.0 == 3).unwrap().1[2..];
        if female {
            assert_eq!(
                q3,
                [item(1, "Áo Lụa"), item(1, "Giày Lụa"), item(1, "Khăn Vòng")]
            );
        } else {
            assert_eq!(
                q3,
                [
                    item(1, "Áo Hào Kiệt"),
                    item(1, "Giày Hào Kiệt"),
                    item(1, "Nón Lá")
                ]
            );
        }
        let q4 = &gifts.iter().find(|g| g.0 == 4).unwrap().1[2..];
        assert_eq!(q4, [item(1, "Nhẫn Trơn"), item(1, "Dây Chuyền Trơn")]);
        assert!(p.character.level >= 90, "cấp {}", p.character.level);
    }
}

// Đo trên máy 02/12 (captures/pn1-2026-12-02 t01–t10) và REA 1.2.0 (com.g.u.sqe): Cẩm nang, bảng Bản thân, tab Chỉ
// số, tab Kỹ năng; xong được 88 kinh nghiệm, 630 Xu, không có đồ, cấp 1 lên cấp 2; sau đó mới có "Trở Về Thanh Khê".
#[test]
fn the_newbie_quest_walks_the_guide_and_the_character_panel() {
    let cat = Catalog::measured();
    let mut p = player();
    p.bag.clear();
    let mut out = Outcome::default();
    refresh(&cat, &mut p, &mut out);
    assert_eq!(out.accepted, [1]);
    assert_eq!(cat.quest(1).unwrap().name, "Nhiệm vụ tân thủ");

    let mut out = Outcome::default();
    opened(&cat, &mut p, Panel::Character, &mut out);
    assert_eq!(
        state(&p, 1),
        Some((0, 0, false)),
        "chưa tới bước bảng nhân vật"
    );
    assert!(!out.quests_changed);

    opened(&cat, &mut p, Panel::Guide, &mut Outcome::default());
    assert_eq!(state(&p, 1), Some((1, 0, false)));
    opened(&cat, &mut p, Panel::Guide, &mut Outcome::default());
    assert_eq!(
        state(&p, 1),
        Some((1, 0, false)),
        "mở lại Cẩm nang không tính"
    );

    opened(&cat, &mut p, Panel::Character, &mut Outcome::default());
    opened(&cat, &mut p, Panel::Skills, &mut Outcome::default());
    assert_eq!(
        state(&p, 1),
        Some((2, 0, false)),
        "Kỹ năng trước Chỉ số không tính"
    );
    opened(&cat, &mut p, Panel::Stats, &mut Outcome::default());
    assert_eq!(state(&p, 1), Some((3, 0, false)));
    let mut out = Outcome::default();
    opened(&cat, &mut p, Panel::Skills, &mut out);
    assert_eq!(state(&p, 1), Some((4, 0, true)));
    assert_eq!(out.completed, [(1, vec![exp(88), xu(630)])]);
    assert_eq!(out.accepted, [2], "xong thì mở Trở Về Thanh Khê");
    assert_eq!(
        (p.character.level, p.character.exp, p.character.xu),
        (2, 38, 630),
        "EXP tính trong cấp: 88 − 50"
    );
    assert!(p.bag.is_empty() && !out.bag_changed);

    let mut out = Outcome::default();
    opened(&cat, &mut p, Panel::Skills, &mut out);
    assert!(
        out.completed.is_empty() && out.accepted.is_empty(),
        "không nhận hai lần"
    );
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

    let mut out = Outcome::default();
    talk_near(&cat, &mut p, 2, &mut out).unwrap();
    assert_eq!(state(&p, 1), Some((0, 0, false)));
    assert!(out.says.is_empty());
    assert_eq!(
        out.greeted,
        Some(2),
        "không có việc nhiệm vụ: lời và menu gốc của NPC"
    );

    for npc in [1, 2] {
        talk_near(&cat, &mut p, npc, &mut Outcome::default()).unwrap();
    }
    assert_eq!(state(&p, 1), Some((2, 0, false)));
    crate::stats::refill(&cat, &mut p);
    let hp = p.character.hp;
    let mut out = Outcome::default();
    talk_near(&cat, &mut p, 1, &mut out).unwrap();
    assert_eq!(state(&p, 1), Some((3, 0, true)));
    assert_eq!(
        out.completed,
        [(1, vec![exp(100), xu(500), item(5, "Bình máu nhỏ")])]
    );
    assert_eq!((p.character.level, p.character.xu), (2, 500));
    let max = crate::stats::of(&cat, &p).max_hp;
    assert_eq!(p.character.hp, hp, "lên cấp không hồi máu");
    assert!(hp < max, "HP tối đa tăng: {hp}/{max}");
    assert_eq!(items::count(&p.bag, 1), 15);
    assert_eq!(out.accepted, [2]);
    assert_eq!(state(&p, 2), Some((1, 0, false)));
    assert!(out.character_changed && out.bag_changed && out.quests_changed);

    talk_near(&cat, &mut p, 2, &mut Outcome::default()).unwrap();
    items::remove(&mut p.bag, 1, 12);
    let mut out = Outcome::default();
    talk_near(&cat, &mut p, 2, &mut out).unwrap();
    assert_eq!(
        out.says[0].1,
        Say::Quest(QuestNotice::NotEnough {
            have: 3,
            count: 5,
            item: cat.item_name(1)
        })
    );
    assert_eq!(state(&p, 2), Some((2, 0, false)));
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(1, 2)]);
    talk_near(&cat, &mut p, 2, &mut Outcome::default()).unwrap();
    assert_eq!(items::count(&p.bag, 1), 0);
    talk_near(&cat, &mut p, 1, &mut Outcome::default()).unwrap();
    assert_eq!(state(&p, 2), Some((4, 0, true)));
    assert_eq!(p.character.level, 3);

    talk_near(&cat, &mut p, 1, &mut Outcome::default()).unwrap();
    assert_eq!(state(&p, 3), Some((1, 0, false)));
    battle_over(&cat, &mut p, 1, 0, true, &mut Outcome::default());
    assert_eq!(state(&p, 3), Some((1, 0, false)), "chưa tới bước diệt quái");
    entered_map(&cat, &mut p, 2, 96, 400, &mut Outcome::default());
    assert_eq!(state(&p, 3), Some((2, 0, false)));
    assert_eq!(
        talk_near(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
        GameError::from(crate::action::CommonError::GoToNpc {
            map: "Làng Khởi Đầu".into(),
            npc: "Trưởng Làng".into()
        })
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
    // Đứng ở (200, 400); Trưởng Làng ở ô (320, 400), chân (336, 432): cách hơn 96.
    let mut p = player();
    refresh(&cat, &mut p, &mut Outcome::default());
    assert_eq!(
        talk(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
        GameError::from(crate::action::CommonError::TalkCloser {
            npc: "Trưởng Làng".into()
        })
    );
    assert_eq!(state(&p, 1), Some((0, 0, false)));
    (p.character.x, p.character.y) = (240, 432); // cách chân NPC đúng 96: vừa đủ gần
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
    assert!(matches!(
        &out.notices[0],
        Notice::Quest(QuestNotice::BagFull { .. })
    ));
    assert_eq!((p.character.level, p.character.xu), (1, 0));

    p.bag.pop();
    let mut out = Outcome::default();
    talk_near(&cat, &mut p, 1, &mut out).unwrap();
    assert_eq!(state(&p, 1), Some((3, 0, true)));
    assert_eq!(out.completed.len(), 1);
    assert_eq!(p.character.level, 2);
}

/// docs/rules/quests.md#bước-đạt-cấp: cấp 5 chờ "Đạt cấp độ 6" (nhiệm vụ 5) được gợi ý Heo Mọi ở M1 (M2 cần cấp 10 nên bỏ);
/// cấp 1 chỉ có Gà Điên; cấp 10 vào được Trại Vân Sơn nên lấy Sói Xám cấp 11 ở M2.
#[test]
fn a_level_step_points_at_a_mob_the_character_can_reach_and_beat() {
    let cat = Catalog::measured();
    let mut p = player();
    p.quests = (1..=5)
        .map(|id| QuestProgress {
            quest_id: id,
            step: 0,
            progress: 0,
            done: id < 5,
        })
        .collect();
    p.character.level = 5;
    assert!(waits_for_level(&cat, &p));
    assert_eq!(level_step_mob(&cat, &p), Some((1, vec![1])));
    p.character.level = 1;
    assert_eq!(level_step_mob(&cat, &p), Some((0, vec![1])));
    p.character.level = 10;
    assert_eq!(level_step_mob(&cat, &p), Some((4, vec![2])));
    p.quests[4].step = 1;
    assert!(!waits_for_level(&cat, &p), "bước nói chuyện");
}
