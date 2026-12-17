use super::*;
use crate::action::{CommonNotice, Notice};
use crate::battle::{BattleNotice, Fighter};
use crate::model::Character;
use crate::rng::Rng;

fn player(level: u16, hp: u32) -> Player {
    Player {
        character: Character {
            id: 1,
            username: "an".into(),
            name: "An".into(),
            element: 1,
            level,
            exp: 0,
            hp,
            xu: 0,
            map: 2,
            x: 800,
            y: 400,
            appearance: [0; 6],
            ..Default::default()
        },
        bag: crate::items::starter_bag(&Catalog::sample()),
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

fn battle_with(cat: &Catalog, result: BattleResult, hp: u32) -> Battle {
    let mob = cat.mob(1).unwrap();
    let f = Fighter {
        hp,
        max_hp: 100,
        mp: 7,
        max_mp: 100,
        rage: 0,
        level: 1,
        attack: 20,
        defense: 0,
        accuracy: 0,
        evasion: 0,
        crit: 0,
        heart: 3.0,
        yin: 2.0,
        peach: 5.0,
        ..Fighter::default()
    };
    let mut b = Battle::new(1, mob, f, Rng::new(1));
    b.exp = 10;
    b.gold = 2;
    b.result = Some(result);
    b
}

#[test]
fn a_win_pays_exp_and_gold_points_but_drops_stay_off_the_bag() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap().clone();
    let mut p = player(1, 100);
    let b = battle_with(&cat, BattleResult::Won, 42);
    let mut out = Outcome::default();
    let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
    assert_eq!(
        r,
        Rewards {
            exp: 11,
            xu: 0,
            lost_exp: 0,
            gold_bar: 4
        }
    );
    assert_eq!(
        (p.character.exp, p.character.xu, p.character.hp),
        (11, 0, 42)
    );
    assert_eq!((p.character.gold_bar, out.gold_bar), (4, 4));
    assert_eq!(crate::items::count(&p.bag, 1), 10);
    assert!(out.character_changed && !out.bag_changed);
}

// Đo: quái cấp 40 cho 305 EXP gốc.
#[test]
fn the_level_gap_scales_the_base_exp() {
    let cat = Catalog::sample();
    let mut mob = cat.mob(1).unwrap().clone();
    mob.level = 40;
    assert_eq!(cat.mob_exp(&mob), 305);
    let b = battle_with(&cat, BattleResult::Won, 50);
    let exp_at = |level| {
        let mut p = player(level, 50);
        let mut out = Outcome::default();
        let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
        (r.exp, r.gold_bar, out.notices)
    };
    assert_eq!(exp_at(40).0, 305 + 10);
    assert_eq!(exp_at(45).0, 290 + 10, "cao hơn 5 cấp: 95%");
    assert_eq!(exp_at(60).0, 244 + 10, "cao hơn 20 cấp: 80%");
    assert_eq!(exp_at(38).0, 320 + 10, "thấp hơn 2 cấp: 105%");
    assert_eq!(
        exp_at(28).0,
        366 + 10,
        "thấp hơn 12 cấp: chỉ tính 8 cấp, 120%"
    );
    assert_eq!(exp_at(60).1, 4);
    let (exp, gold, notices) = exp_at(61);
    assert_eq!((exp, gold), (0, 0), "cao hơn quá 20 cấp: không được gì");
    assert_eq!(
        notices,
        [Notice::from(BattleNotice::NoReward {
            mob: "Lợn Rừng".into(),
            gap: 20
        })]
    );
}

#[test]
fn a_loss_refills_hp_and_costs_exp() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap().clone();
    // Đo: cấp 22 thua mất 41 EXP.
    let mut p = player(22, 10);
    p.character.exp = 100;
    let b = battle_with(&cat, BattleResult::Lost, 0);
    let mut out = Outcome::default();
    let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
    assert_eq!(
        r,
        Rewards {
            lost_exp: 41,
            ..Default::default()
        }
    );
    assert_eq!(
        (p.character.hp, p.character.exp, p.character.xu),
        (186, 59, 0)
    );
    assert_eq!((p.character.gold_bar, out.gold_bar), (0, 0));
    assert_eq!(
        out.notices,
        [Notice::from(BattleNotice::LostExp { exp: 41 })]
    );
    p.character.exp = 3;
    apply_result(&cat, &mut p, &b, &mob, &mut Outcome::default());
    assert_eq!((p.character.level, p.character.exp), (22, 0));
}

#[test]
fn surrender_costs_exp_like_a_loss_but_keeps_hp_and_says_so() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap().clone();
    // Đo: đầu hàng ở cấp 16 mất 27 EXP, HP giữ nguyên.
    let mut p = player(16, 10);
    p.character.exp = 100;
    let mut b = battle_with(&cat, BattleResult::Won, 33);
    b.result = None;
    b.surrender();
    assert_eq!(b.result, Some(BattleResult::Fled));
    let mut out = Outcome::default();
    let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
    assert_eq!(
        r,
        Rewards {
            lost_exp: 27,
            ..Default::default()
        }
    );
    assert_eq!((p.character.hp, p.character.exp), (33, 73));
    assert_eq!(
        out.notices,
        [Notice::from(BattleNotice::SurrenderLostExp { exp: 27 })]
    );

    let mut fled = battle_with(&cat, BattleResult::Fled, 33);
    fled.surrendered = false;
    let mut p = player(16, 10);
    p.character.exp = 100;
    let mut out = Outcome::default();
    let r = apply_result(&cat, &mut p, &fled, &mob, &mut out);
    assert!(out.notices.is_empty());
    assert_eq!(
        (r.lost_exp, p.character.exp),
        (0, 100),
        "thoát, mất kết nối: không mất EXP"
    );

    let mut boss = mob.clone();
    boss.boss = true;
    let mut p = player(16, 10);
    p.character.exp = 100;
    let mut out = Outcome::default();
    let r = apply_result(&cat, &mut p, &b, &boss, &mut out);
    assert_eq!(r.lost_exp, 0, "boss: như thua boss, không mất EXP");
    assert!(out.notices.is_empty());
}

#[test]
fn world_boss_battles_pay_no_exp_but_count_for_quests() {
    use crate::model::{DailyQuest, QuestProgress};
    let extra = r#"
[[quest]]
id = 900
name = "Săn Hổ"
description = "Gây sát thương lên Hổ Trắng."
giver = 1
steps = [{ kind = "damage", mob = 3, amount = 100, text = "Gây 100 sát thương lên Hổ Trắng" }]
"#;
    let cat = Catalog::parse(&format!("{}{extra}", crate::data::SAMPLE)).unwrap();
    assert!(cat.world_boss(6).is_some());
    let mob = cat.mob(3).unwrap().clone();
    let mut p = player(22, 10);
    p.character.exp = 100;
    p.quests = vec![QuestProgress {
        quest_id: 900,
        step: 0,
        progress: 0,
        done: false,
    }];
    p.daily.quest = Some(DailyQuest {
        quest_id: 114,
        level: 22,
        progress: 0,
        target: 1,
    });
    let mut b = battle_with(&cat, BattleResult::Lost, 0);
    (b.spawn_id, b.mob_id, b.dealt) = (6, 3, 40);
    let mut out = Outcome::default();
    let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
    assert_eq!(r, Rewards::default());
    assert!(out.notices.is_empty(), "thua boss thế giới không mất EXP");
    assert_eq!((p.character.exp, p.quests[0].progress), (100, 40));
    assert_eq!(p.daily.quest.unwrap().progress, 0);

    b.result = Some(BattleResult::Won);
    b.dealt = 70;
    let r = apply_result(&cat, &mut p, &b, &mob, &mut Outcome::default());
    assert_eq!(r, Rewards::default(), "không EXP, Xu dù đã ăn sao, vàng");
    assert_eq!((p.character.exp, p.character.xu), (100, 0));
    assert_eq!(p.character.gold_bar, 0);
    assert!(
        p.quests[0].done || p.quests[0].step == 1,
        "đủ 100 sát thương"
    );
    assert_eq!(p.daily.quest.unwrap().progress, 1, "Tiêu diệt Boss");
}

#[test]
fn exp_x2_doubles_the_exp_but_not_the_gold_points() {
    let cat = Catalog::sample();
    let mut mob = cat.mob(1).unwrap().clone();
    mob.level = 40;
    let b = battle_with(&cat, BattleResult::Won, 50);
    let now = 1_795_000_000_000;
    let win = |until| {
        let mut p = player(40, 50);
        p.character.exp_x2_until = until;
        apply_result_at(&cat, &mut p, &b, &mob, now, &mut Outcome::default())
    };
    assert_eq!((win(0).exp, win(0).gold_bar), (305 + 10, 4));
    assert_eq!(
        (win(now + 1).exp, win(now + 1).gold_bar),
        (2 * (305 + 10), 4)
    );
    assert_eq!(win(now).exp, 305 + 10, "vừa hết hạn");
}

/// Ẩn Binh Phù: trận không cho EXP nào (cả khi đang x2), không lên cấp; Xu, điểm thanh vàng như thường.
#[test]
fn exp_lock_takes_all_battle_exp_and_nothing_else() {
    let cat = Catalog::sample();
    let mut mob = cat.mob(1).unwrap().clone();
    mob.level = 40;
    mob.xu = 7;
    let b = battle_with(&cat, BattleResult::Won, 50);
    let now = 1_795_000_000_000;
    let win = |until, x2| {
        let mut p = player(40, 50);
        p.character.exp = cat.exp_to_next(40) - 1;
        p.character.exp_lock_until = until;
        p.character.exp_x2_until = x2;
        let r = apply_result_at(&cat, &mut p, &b, &mob, now, &mut Outcome::default());
        (r, p.character.level, p.character.exp)
    };
    let (free, level, _) = win(0, 0);
    assert_eq!((free.exp, level), (305 + 10, 41));
    for x2 in [0, now + 1] {
        let (locked, level, exp) = win(now + 1, x2);
        assert_eq!((level, exp), (40, cat.exp_to_next(40) - 1));
        assert_eq!(locked, Rewards { exp: 0, ..free });
    }
    assert_eq!(win(now, 0).0.exp, 305 + 10, "vừa hết hạn");
}

#[test]
fn every_battle_wears_the_gear() {
    use crate::model::Equipped;
    let cat = Catalog::sample();
    let mut p = player(1, 80);
    p.equipment = vec![Equipped {
        slot: 1,
        item_id: 4, // Áo vải +20 HP
        durability: 2,
        ..Default::default()
    }];
    let mut out = Outcome::default();
    wear_after(&cat, &mut p, &[0; 6], &mut out);
    assert_eq!(p.equipment[0].durability, 1);
    assert!(out.durability_changed);
    let mut out = Outcome::default();
    wear_after(&cat, &mut p, &[0; 6], &mut out);
    assert_eq!(
        out.notices,
        [Notice::from(crate::inventory::InventoryNotice::Broken {
            item: "Áo vải".into()
        })]
    );
    assert_eq!(p.character.hp, 60, "HP tối đa 80 → 60");

    let mut b = battle_with(&cat, BattleResult::Won, 50);
    let rules = crate::data::BattleRules {
        wear_skill_chance: 1.0,
        wear_hit_chance: 0.0,
        ..Default::default()
    };
    b.casts = 3;
    b.mob_actions = 9;
    assert_eq!(b.roll_wear(&rules), [3, 0, 0, 0, 0, 0]);
    let rules = crate::data::BattleRules {
        wear_skill_chance: 0.0,
        wear_hit_chance: 1.0,
        ..Default::default()
    };
    assert_eq!(b.roll_wear(&rules), [0, 9, 9, 9, 9, 9]);
}

#[test]
fn exp_percent_of_an_event_multiplies_the_win_exp_only() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap().clone();
    let b = battle_with(&cat, BattleResult::Won, 42);
    let mut p = player(1, 100);
    let r = apply_result_with(&cat, &mut p, &b, &mob, 0, 200, &mut Outcome::default());
    assert_eq!(
        (r.exp, r.gold_bar),
        (22, 4),
        "EXP gấp đôi, điểm vàng như cũ"
    );
    let mut p = player(1, 100);
    let r = apply_result_with(&cat, &mut p, &b, &mob, 0, 100, &mut Outcome::default());
    assert_eq!(r.exp, 11);
}

// Đo Q3 (docs/app/events/10-quests.md): lên cấp 7 → 8 sau trận, s2c/10 báo HP 60/160.
#[test]
fn a_level_up_keeps_the_hp_left() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap().clone();
    let mut p = player(1, 100);
    p.character.exp = cat.exp_to_next(1) - 1;
    let b = battle_with(&cat, BattleResult::Won, 42);
    let mut out = Outcome::default();
    apply_result(&cat, &mut p, &b, &mob, &mut out);
    assert_eq!(p.character.level, 2);
    assert_eq!(p.character.hp, 42);
}

#[test]
fn rewarded_wins_count_for_the_activity_milestones() {
    let mut cat = Catalog::sample();
    cat.activity.npc = 102;
    let mob = cat.mob(1).unwrap().clone();
    // 03/12/2026 10:00 giờ Việt Nam.
    let now = 1_796_266_800_000;
    let mut p = player(1, 100);
    for _ in 0..10 {
        let b = battle_with(&cat, BattleResult::Won, 42);
        apply_result_at(&cat, &mut p, &b, &mob, now, &mut Outcome::default());
    }
    let a = p.welfare.activity.clone();
    assert_eq!((a.wins, a.points), (10, 2), "mốc 10 trận");
    assert_eq!(
        a.day,
        Some(crate::common::Date {
            year: 2026,
            month: 12,
            day: 3
        })
    );
    // Thua, hay cao hơn quái quá reward_max_gap cấp (không thưởng): không đếm.
    let lost = battle_with(&cat, BattleResult::Lost, 42);
    apply_result_at(&cat, &mut p, &lost, &mob, now, &mut Outcome::default());
    p.character.level = mob.level + cat.battle.reward_max_gap + 1;
    let won = battle_with(&cat, BattleResult::Won, 42);
    apply_result_at(&cat, &mut p, &won, &mob, now, &mut Outcome::default());
    assert_eq!(p.welfare.activity.wins, 10);
}

/// Thứ tự sau một trận thắng (docs/rules/code.md#sự-kiện): lời của trận (lên cấp) trước, rồi `events::apply`: nhiệm vụ
/// (xong bước, thưởng, lên cấp), nhiệm vụ ngày (tiến độ), điểm năng động.
#[test]
fn a_win_reports_battle_then_quests_then_daily_then_activity() {
    use crate::daily::{DailyKind, News};
    use crate::model::{DailyQuest, QuestProgress};
    let extra = r#"
[[quest]]
id = 900
name = "Diệt Lợn"
description = "Diệt một Lợn Rừng."
giver = 1
steps = [{ kind = "kill", mob = 1, count = 1, text = "Diệt 1 Lợn Rừng" }]
reward = { exp = 5000 }
"#;
    let mut cat = Catalog::parse(&format!("{}{extra}", crate::data::SAMPLE)).unwrap();
    let mut kill = cat.daily.quests[0].clone();
    (kill.id, kill.kind, kill.count, kill.per_level) = (117, DailyKind::Kill, 2, 0);
    cat.daily.quests.push(kill);
    cat.activity.npc = 102;
    cat.activity.win_steps = vec![1];
    let mob = cat.mob(1).unwrap().clone();
    let mut p = player(1, 100);
    p.character.exp = cat.exp_to_next(1) - 1;
    p.quests = vec![QuestProgress {
        quest_id: 900,
        step: 0,
        progress: 0,
        done: false,
    }];
    p.daily.quest = Some(DailyQuest {
        quest_id: 117,
        level: 1,
        progress: 0,
        target: 2,
    });
    let b = battle_with(&cat, BattleResult::Won, 42);
    let mut out = Outcome::default();
    apply_result_at(&cat, &mut p, &b, &mob, 1_796_266_800_000, &mut out);

    assert!(p.character.level > 2, "thưởng nhiệm vụ lên thêm cấp");
    assert_eq!(
        out.notices,
        [
            Notice::from(CommonNotice::LevelUp { level: 2 }),
            CommonNotice::LevelUp {
                level: p.character.level
            }
            .into(),
        ]
    );
    assert_eq!(
        out.completed,
        [(
            900,
            vec![Notice::from(CommonNotice::RewardExp { exp: 5000 })]
        )]
    );
    assert_eq!(
        out.daily,
        [News::Progress {
            progress: 1,
            target: 2
        }]
    );
    let a = p.welfare.activity.clone();
    assert_eq!((a.wins, a.points), (1, cat.activity.win_points));
}

/// docs/rules/gold-bar.md#cộng-điểm: thỏi vàng × `points_per_gold` vào thanh khi thắng; Xu chỉ còn Xu gốc của quái.
#[test]
fn gold_pieces_fill_the_gold_bar_and_no_longer_pay_xu() {
    let mut cat = Catalog::sample();
    cat.gold_bar.points_per_gold = 7;
    let mut mob = cat.mob(1).unwrap().clone();
    mob.xu = 30;
    let mut p = player(1, 100);
    p.character.gold_bar = 100;
    let mut b = battle_with(&cat, BattleResult::Won, 42);
    b.gold = 6;
    let mut out = Outcome::default();
    let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
    assert_eq!((r.xu, r.gold_bar), (30, 42));
    assert_eq!((p.character.xu, p.character.gold_bar), (30, 142));
    assert_eq!(out.gold_bar, 42);
    assert!(
        out.notices.is_empty(),
        "đổi thưởng là việc của server sau trận"
    );

    // Thua, bỏ chạy, đầu hàng: không điểm nào.
    for result in [BattleResult::Lost, BattleResult::Fled] {
        let mut p = player(1, 100);
        let mut b = battle_with(&cat, result, 10);
        b.gold = 6;
        let mut out = Outcome::default();
        let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
        assert_eq!((r.gold_bar, p.character.gold_bar, out.gold_bar), (0, 0, 0));
        assert_eq!(p.character.xu, 0);
    }
    // 0 điểm mỗi thỏi: thỏi vàng không cho gì.
    cat.gold_bar.points_per_gold = 0;
    let mut p = player(1, 100);
    let r = apply_result(&cat, &mut p, &b, &mob, &mut Outcome::default());
    assert_eq!((r.gold_bar, p.character.gold_bar), (0, 0));
}
