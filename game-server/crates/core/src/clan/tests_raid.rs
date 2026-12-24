//! Tiễu phỉ (`raid.rs`, docs/rules/clan.md#tiễu-phỉ).

use super::*;
use crate::common::time::SECOND_MS;
use crate::data::{BattleRules, Catalog};

/// Thứ Hai 2026-12-07 09:40 giờ Việt Nam (ms), như DP1.
const NOW: u64 = 1_796_611_200_000;

fn actor(id: i64, level: u16) -> Actor {
    Actor {
        id,
        name: format!("NguoiChoi{id}"),
        level,
    }
}

/// Sổ có sứ quân 1 "SuQuanA": nhân vật 1 Chủ soái, 2 Quân sĩ, 3 Thống lĩnh.
fn book() -> Book {
    let mut b = Book::default();
    let plan = b.create(&actor(1, 124), "SuQuanA", 2, 1, NOW).unwrap();
    b.apply(&plan);
    for id in [2, 3] {
        let plan = b.apply_to(&actor(id, 100), 1, NOW).unwrap();
        b.apply(&plan);
        let plan = b.approve(1, id, NOW).unwrap();
        b.apply(&plan);
    }
    let plan = b.set_role(1, 3, Role::Commander, NOW).unwrap();
    b.apply(&plan);
    b
}

/// Catalog thật, ải nhỏ cho test: 2 con, 1 con, rồi Thủ lĩnh.
fn cat() -> Catalog {
    let mut cat = Catalog::measured();
    cat.clan_raid.stages = vec![2, 1];
    cat
}

fn start(b: &mut Book, cat: &Catalog, actor: i64, now: u64) -> Plan {
    let plan = b.start_raid(cat, actor, now).unwrap();
    b.apply(&plan);
    plan
}

fn err(r: Result<Plan, GameError>) -> GameError {
    r.unwrap_err()
}

/// Thách đấu như server: ghi sổ của lần thách đấu rồi trả vé của trận.
fn fight(b: &mut Book, cat: &Catalog, who: i64, mob: u32, level: u16, now: u64) -> RaidTicket {
    let c = b.raid_fight(cat, who, mob, level, now).unwrap();
    assert_eq!(c.mob.level, level);
    b.apply(&c.plan);
    c.ticket
}

fn fight_err(b: &Book, cat: &Catalog, who: i64, mob: u32, now: u64) -> GameError {
    b.raid_fight(cat, who, mob, 124, now).unwrap_err()
}

/// Thách đấu rồi thắng ngay.
fn fight_won(b: &mut Book, cat: &Catalog, who: i64, mob: u32, now: u64) -> Option<RaidWin> {
    let t = fight(b, cat, who, mob, 100, now);
    b.raid_won(cat, who, t, now)
}

#[test]
fn the_builtin_rules_are_the_measured_ones() {
    let cat = Catalog::measured();
    let r = &cat.clan_raid;
    assert!(r.is_raid(27));
    assert_eq!(
        (r.minutes, r.battles, r.weekly, r.return_secs),
        (60, 12, 2, 10)
    );
    assert_eq!(&r.stages[..2], &[20, 30]);
    let base = cat.mob(r.mob).unwrap();
    assert_eq!(base.name, "Sơn Tặc");
    // Cấp 124 như DP1: 2.617 HP, quái mang cấp người đánh, không Xu, không đồ.
    let m = raid::mob_for(r, base, 124);
    assert_eq!((m.level, m.hp, m.xu, m.drops.len()), (124, 2617, 0, 0));
    let low = raid::mob_for(r, base, 60);
    assert_eq!(low.level, 60);
    assert!(low.hp < 2617 && low.attack < m.attack && low.defense <= m.defense);
    // EXP gốc của quái cấp 124 (1.709, đường EXP đo trên game gốc) × 27,8% như 12 trận DP1 (486–500 với sao, giọt
    // nước, Luyện binh 1).
    let mut measured = cat.clone();
    measured.battle = BattleRules::default();
    assert_eq!(measured.mob_exp(&m) * r.exp_permille as u64 / 1000, 475);
    // world.toml: đường EXP quái chủ game chọn (admin production 12/12, 0,5 × cấp^1,5 = 690) × 27,8%.
    assert_eq!(cat.mob_exp(&m) * r.exp_permille as u64 / 1000, 191);
}

#[test]
fn only_a_commander_or_higher_starts_and_only_one_round_at_a_time() {
    let cat = cat();
    let mut b = book();
    assert_eq!(
        err(b.start_raid(&cat, 2, NOW)),
        GameError::from(ClanError::RaidNeedRole)
    );
    assert_eq!(
        err(b.start_raid(&cat, 9, NOW)),
        GameError::from(ClanError::NotInClan)
    );
    let plan = start(&mut b, &cat, 3, NOW);
    assert_eq!(plan.notice, Some(ClanNotice::RaidStarted));
    assert_eq!(
        plan.says,
        vec![(
            1,
            ClanSay::RaidStarted {
                name: "NguoiChoi3".into(),
                stages: 2
            }
        )]
    );
    assert_eq!(
        err(b.start_raid(&cat, 1, NOW + 1)),
        GameError::from(ClanError::RaidRunning)
    );
    let s = b.raid_status(&cat, 2).unwrap();
    assert_eq!(
        s,
        RaidStatus {
            kind: RaidKind::Bandits,
            stage: 1,
            left: 2,
            total: 2,
            ends_at: NOW + 60 * MINUTE_MS,
            fought: 0,
            max: 12,
            stages: 2,
            starter: "NguoiChoi3".into(),
        }
    );
    assert_eq!(
        b.raid_turns(&cat, 2, NOW),
        RaidTurns {
            left: 1,
            total: 2,
            warlord_left: 0,
            warlord_total: 0
        }
    );
}

/// Bảng đọc không khoá (`sync::view_raiding`, server hỏi lúc vào game) luôn bằng `Book::raid_running`: lúc khởi binh, lúc
/// hạ Thủ lĩnh (đổi ngay trong bộ nhớ, chưa ghi), lúc hết giờ và lúc lượt bị xoá.
#[test]
fn the_lock_free_view_follows_the_raid() {
    use std::sync::{Arc, RwLock};
    let cat = cat();
    let r = &cat.clan_raid;
    let view: SharedView = Arc::new(RwLock::new(TacticView::default()));
    let mut b = book();
    b.share_view(view.clone());
    let same = |b: &Book| {
        let v = view.read().unwrap();
        for id in 0..=4 {
            assert_eq!(view_raiding(&v, id), b.raid_running(id), "{id}");
        }
    };
    same(&b);
    start(&mut b, &cat, 1, NOW);
    assert!(view_raiding(&view.read().unwrap(), 2));
    same(&b);
    // Phá hết ải rồi hạ Thủ lĩnh: lượt kết thúc ngay ở trận thắng cuối.
    for _ in 0..3 {
        assert!(fight_won(&mut b, &cat, 2, r.mob, NOW)
            .unwrap()
            .end
            .is_none());
        same(&b);
    }
    let win = fight_won(&mut b, &cat, 1, r.chief, NOW).unwrap();
    assert!(win.end.is_some());
    assert!(!view_raiding(&view.read().unwrap(), 2));
    same(&b);
    // Lượt thứ hai hết giờ, rồi bị xoá sau `return_secs`.
    let mut now = NOW + 61 * MINUTE_MS;
    b.raid_tick(&cat, now);
    same(&b);
    start(&mut b, &cat, 1, now);
    same(&b);
    now += 61 * MINUTE_MS;
    b.raid_tick(&cat, now);
    assert!(!view_raiding(&view.read().unwrap(), 1));
    same(&b);
    b.raid_tick(&cat, now + 10 * SECOND_MS);
    same(&b);
}

#[test]
fn two_rounds_a_week_then_none_until_next_week() {
    let cat = cat();
    let mut b = book();
    let mut now = NOW;
    for _ in 0..2 {
        start(&mut b, &cat, 1, now);
        now += 61 * MINUTE_MS;
        let (ev, says) = b.raid_tick(&cat, now);
        assert!(matches!(ev[..], [RaidEvent::Ended(_)]));
        assert_eq!(says, vec![(1, ClanSay::RaidEnded { stages: 0 })]);
        assert!(!b.raid_running(1));
        // Đang chờ về: chưa khởi binh lại được, lượt vẫn còn trong sổ.
        assert_eq!(
            err(b.start_raid(&cat, 1, now)),
            GameError::from(ClanError::RaidRunning)
        );
        now += 10 * SECOND_MS;
        let (ev, _) = b.raid_tick(&cat, now);
        assert_eq!(ev, vec![RaidEvent::Return { clan: 1 }]);
        assert!(b.clan(1).unwrap().raid.current.is_none());
    }
    assert_eq!(
        err(b.start_raid(&cat, 1, now)),
        GameError::from(ClanError::RaidNoTurns)
    );
    assert_eq!(b.raid_turns(&cat, 1, now).left, 0);
    // Tuần sau (thứ Hai kế) có lại 2 lượt.
    let next = NOW + 7 * DAY_MS;
    assert_eq!(b.raid_turns(&cat, 1, next).left, 2);
    start(&mut b, &cat, 1, next);
}

#[test]
fn twelve_battles_a_round_counted_at_the_challenge() {
    let cat = cat();
    let mut b = book();
    let r = &cat.clan_raid;
    assert_eq!(
        fight_err(&b, &cat, 1, r.mob, NOW),
        GameError::from(ClanError::RaidNone)
    );
    start(&mut b, &cat, 1, NOW);
    assert_eq!(
        fight_err(&b, &cat, 1, r.chief, NOW),
        GameError::from(ClanError::RaidWrongMob)
    );
    // Số trận nằm trong sổ phải ghi, sổ chỉ đổi khi server ghi được (khởi động lại không mất trận đã tính).
    let c = b.raid_fight(&cat, 2, r.mob, 100, NOW).unwrap();
    assert_eq!(b.raid_status(&cat, 2).unwrap().fought, 0);
    assert_eq!(c.plan.save[0].raid.current.as_ref().unwrap().fights[&2], 1);
    for i in 1..=12 {
        fight(&mut b, &cat, 2, r.mob, 100, NOW);
        assert_eq!(b.raid_status(&cat, 2).unwrap().fought, i);
    }
    assert_eq!(
        fight_err(&b, &cat, 2, r.mob, NOW),
        GameError::from(ClanError::RaidBattlesFull { max: 12 })
    );
    // Nạp lại sổ từ bản đã ghi (khởi động lại server): vẫn đủ 12 trận.
    let reloaded = Book::load(b.clans().cloned().collect(), Vec::new());
    assert_eq!(
        fight_err(&reloaded, &cat, 2, r.mob, NOW),
        GameError::from(ClanError::RaidBattlesFull { max: 12 })
    );
    // Người khác vẫn đánh được; hết giờ thì không.
    assert!(b.raid_fight(&cat, 1, r.mob, 124, NOW).is_ok());
    assert_eq!(
        fight_err(&b, &cat, 1, r.mob, NOW + 60 * MINUTE_MS),
        GameError::from(ClanError::RaidNone)
    );
}

#[test]
fn stages_fall_to_the_whole_clan_then_the_chief_ends_the_round() {
    let cat = cat();
    let mut b = book();
    let r = &cat.clan_raid;
    let before = b.clan(1).unwrap().clone();
    start(&mut b, &cat, 1, NOW);
    let win = |b: &mut Book, who: i64| {
        let mob = if b.clan(1).unwrap().raid.current.as_ref().unwrap().stage > 2 {
            r.chief
        } else {
            r.mob
        };
        let t = fight(b, &cat, who, mob, 124, NOW);
        b.raid_won(&cat, who, t, NOW + MINUTE_MS).unwrap()
    };
    let w = win(&mut b, 1);
    assert_eq!(w.says, vec![]);
    assert!(!w.broke);
    assert_eq!(b.raid_status(&cat, 2).unwrap().left, 1);
    assert_eq!(win(&mut b, 2).says, vec![ClanSay::StageBroken { stage: 1 }]);
    let s = b.raid_status(&cat, 2).unwrap();
    assert_eq!((s.stage, s.left, s.total), (2, 1, 1));
    let w = win(&mut b, 2);
    assert!(w.broke, "phá ải: server ghi ngay");
    assert_eq!(w.says, vec![ClanSay::LairReached { stage: 2 }]);
    let s = b.raid_status(&cat, 2).unwrap();
    assert_eq!((s.stage, s.left, s.total), (3, 1, 1));
    let last = win(&mut b, 1);
    assert_eq!(
        last.says,
        vec![
            ClanSay::ChiefDown,
            ClanSay::RaidCleared { stages: 2 },
            ClanSay::GoalRaid
        ]
    );
    let end = last.end.unwrap();
    assert!(end.chief);
    assert_eq!(end.stages, 2);
    assert_eq!(end.rewarded, vec![(1, 5), (2, 5)]);
    let c = b.clan(1).unwrap();
    let mails: Vec<_> = c
        .raid
        .unpaid
        .iter()
        .map(|m| (m.character, m.merit, m.stages))
        .collect();
    assert_eq!(
        mails,
        vec![(1, 5, 2), (2, 5, 2)],
        "thư chờ gửi sau khi ghi sổ"
    );
    assert_eq!(c.raid.unpaid[0].key(1), format!("clan-raid:1:{NOW}:1"));
    assert!(b.raid_status(&cat, 1).is_none());
    let prestige = 2 * r.stage_prestige + r.chief_prestige;
    assert_eq!(c.prestige, before.prestige + prestige + def().goal_prestige);
    assert_eq!(c.fund, before.fund + r.chief_fund);
    assert_eq!(
        c.logs[1].line,
        ClanLog::RaidCleared {
            stages: 2,
            prestige,
            fund: r.chief_fund
        }
    );
    assert_eq!(
        c.logs[0].line,
        ClanLog::Goal {
            prestige: def().goal_prestige
        }
    );
    // Thống lĩnh 3 không đánh: không quân công cuối lượt, không góp mục tiêu 3.
    assert_eq!(c.member(3).unwrap().merit_week, 0);
    assert_eq!(c.member(2).unwrap().merit_week, 5);
    assert_eq!(b.goals(2)[2], (GOAL_RAID, 1, 1, 1));
    assert_eq!(b.goals(3)[2], (GOAL_RAID, 1, 1, 0));
    // Trận đang dở lúc lượt kết thúc không tính.
    let t = RaidTicket {
        started_at: NOW,
        stage: 3,
        mob: r.chief,
    };
    assert_eq!(b.raid_won(&cat, 2, t, NOW + 2 * MINUTE_MS), None);
}

#[test]
fn time_out_pays_per_stage_and_only_fighters_get_merit() {
    let cat = cat();
    let mut b = book();
    let r = &cat.clan_raid;
    start(&mut b, &cat, 1, NOW);
    for _ in 0..2 {
        fight_won(&mut b, &cat, 2, r.mob, NOW).unwrap();
    }
    // Nhân vật 3 thách đấu rồi thua: vẫn là người đã đánh.
    fight(&mut b, &cat, 3, r.mob, 100, NOW);
    let prestige = b.clan(1).unwrap().prestige;
    let (ev, says) = b.raid_tick(&cat, NOW + 60 * MINUTE_MS - 1);
    assert!(ev.is_empty() && says.is_empty());
    let (ev, says) = b.raid_tick(&cat, NOW + 60 * MINUTE_MS);
    assert_eq!(says, vec![(1, ClanSay::RaidEnded { stages: 1 })]);
    let [RaidEvent::Ended(end)] = &ev[..] else {
        panic!("phải kết thúc: {ev:?}");
    };
    assert_eq!(end.rewarded, vec![(2, 5), (3, 5)]);
    let c = b.clan(1).unwrap();
    assert_eq!(c.prestige, prestige + r.stage_prestige);
    assert_eq!(
        c.logs[0].line,
        ClanLog::Raid {
            stages: 1,
            prestige: r.stage_prestige
        }
    );
    assert_eq!(b.goals(1)[2], (GOAL_RAID, 0, 1, 0));
}

#[test]
fn no_stage_broken_means_no_end_merit() {
    let cat = cat();
    let mut b = book();
    start(&mut b, &cat, 1, NOW);
    fight(&mut b, &cat, 2, cat.clan_raid.mob, 100, NOW);
    let (ev, _) = b.raid_tick(&cat, NOW + 60 * MINUTE_MS);
    let [RaidEvent::Ended(end)] = &ev[..] else {
        panic!("phải kết thúc");
    };
    assert!(end.rewarded.is_empty());
    assert!(b.clan(1).unwrap().raid.unpaid.is_empty());
    assert_eq!(
        b.clan(1).unwrap().logs[0].line,
        ClanLog::Raid {
            stages: 0,
            prestige: 0
        }
    );
}

#[test]
fn every_sixth_raid_win_gives_one_merit() {
    let mut cat = cat();
    cat.clan_raid.stages = vec![20];
    let mut b = book();
    start(&mut b, &cat, 1, NOW);
    let mut merit = 0;
    for _ in 0..12 {
        merit += fight_won(&mut b, &cat, 2, cat.clan_raid.mob, NOW)
            .unwrap()
            .merit;
    }
    assert_eq!(merit, 2);
    assert_eq!(b.clan(1).unwrap().member(2).unwrap().merit_week, 2);
}

#[test]
fn tactics_add_power_turns_and_end_merit() {
    let cat = cat();
    let mut b = book();
    let c = b.clans.get_mut(&1).unwrap();
    // Trận pháp 2, Tiếp tế 5, Hậu cần 5.
    c.tactics = [(2, 2), (3, 5), (6, 5)].into_iter().collect();
    assert_eq!(b.raid_power(&cat, 2), 4);
    assert_eq!(b.raid_turns(&cat, 2, NOW).total, 3);
    start(&mut b, &cat, 1, NOW);
    fight_won(&mut b, &cat, 2, cat.clan_raid.mob, NOW).unwrap();
    fight_won(&mut b, &cat, 2, cat.clan_raid.mob, NOW).unwrap();
    let (ev, _) = b.raid_tick(&cat, NOW + 60 * MINUTE_MS);
    let [RaidEvent::Ended(end)] = &ev[..] else {
        panic!("phải kết thúc");
    };
    // 5 quân công + 10% = 5,5 → 6.
    assert_eq!(end.rewarded, vec![(2, 6)]);
    // Thiếu lương: Binh pháp không có tác dụng.
    b.clans.get_mut(&1).unwrap().unpaid_weeks = 1;
    assert_eq!(b.raid_power(&cat, 2), 0);
}

#[test]
fn the_reward_mail_has_the_measured_text_and_a_locked_egg() {
    let cat = Catalog::measured();
    let m = raid::reward_mail(&cat, "Chiến", 1, 5, crate::action::test_translate());
    assert!(m.title.starts_with("clan.mail.raid_title"));
    assert!(m.body.starts_with("clan.mail.raid_body"));
    assert_eq!(m.items.len(), 1);
    assert_eq!(m.items[0].item_id, 10003);
    assert!(m.items[0].locked);
}

#[test]
fn a_win_counts_only_for_the_stage_and_round_it_was_challenged_in() {
    let cat = cat();
    let mut b = book();
    let r = &cat.clan_raid;
    start(&mut b, &cat, 1, NOW);
    // Ba người thách đấu cùng lúc ở ải 1 (2 con): hai trận đầu phá ải, trận thứ ba thắng sau khi ải đã đổi.
    let t1 = fight(&mut b, &cat, 1, r.mob, 124, NOW);
    let t2 = fight(&mut b, &cat, 2, r.mob, 100, NOW);
    let t3 = fight(&mut b, &cat, 3, r.mob, 100, NOW);
    b.raid_won(&cat, 1, t1, NOW).unwrap();
    assert!(b.raid_won(&cat, 2, t2, NOW).unwrap().broke);
    assert_eq!(
        b.raid_won(&cat, 3, t3, NOW),
        None,
        "trận ải 1 không trừ ải 2"
    );
    let s = b.raid_status(&cat, 2).unwrap();
    assert_eq!((s.stage, s.left), (2, 1));
    // Ải 2 (1 con): hai người thách đấu, người đầu phá ải; trận Sơn Tặc của người sau thắng khi đã ở sào huyệt.
    let t1 = fight(&mut b, &cat, 1, r.mob, 124, NOW);
    let t2 = fight(&mut b, &cat, 2, r.mob, 100, NOW);
    let w = b.raid_won(&cat, 1, t1, NOW).unwrap();
    assert_eq!(w.says, vec![ClanSay::LairReached { stage: 2 }]);
    assert_eq!(
        b.raid_won(&cat, 2, t2, NOW),
        None,
        "Sơn Tặc không hạ được Thủ lĩnh"
    );
    let s = b.raid_status(&cat, 2).unwrap();
    assert_eq!((s.stage, s.left), (3, 1));
    assert!(!b.clan(1).unwrap().raid.current.as_ref().unwrap().chief_down);
    // Vé sai quái ở đúng ải cũng không tính.
    let wrong = RaidTicket {
        started_at: NOW,
        stage: 3,
        mob: r.mob,
    };
    assert_eq!(b.raid_won(&cat, 2, wrong, NOW), None);
    assert!(b.raid_running(1));
}

#[test]
fn a_win_from_the_last_round_does_not_count_in_the_next() {
    let cat = cat();
    let mut b = book();
    let r = &cat.clan_raid;
    start(&mut b, &cat, 1, NOW);
    let old = fight(&mut b, &cat, 2, r.mob, 100, NOW);
    let end = NOW + 60 * MINUTE_MS;
    b.raid_tick(&cat, end);
    b.raid_tick(&cat, end + 10 * SECOND_MS);
    start(&mut b, &cat, 1, end + 11 * SECOND_MS);
    assert_eq!(b.raid_won(&cat, 2, old, end + 12 * SECOND_MS), None);
    assert_eq!(b.raid_status(&cat, 2).unwrap().left, 2);
}

#[test]
fn reward_mails_wait_until_paid_and_survive_the_return() {
    let cat = cat();
    let mut b = book();
    let r = &cat.clan_raid;
    start(&mut b, &cat, 1, NOW);
    for _ in 0..2 {
        fight_won(&mut b, &cat, 2, r.mob, NOW).unwrap();
    }
    let end = NOW + 60 * MINUTE_MS;
    b.raid_tick(&cat, end);
    // Lượt đã xoá (về doanh trại) mà thư vẫn chờ.
    b.raid_tick(&cat, end + 10 * SECOND_MS);
    assert!(b.clan(1).unwrap().raid.current.is_none());
    let [(clan, name, mails)] = &b.raid_unpaid()[..] else {
        panic!("phải còn thư chờ");
    };
    assert_eq!((*clan, name.as_str(), mails.len()), (1, "SuQuanA", 1));
    assert_eq!(mails[0].key(1), format!("clan-raid:1:{NOW}:2"));
    b.raid_paid(1, mails);
    assert!(b.raid_unpaid().is_empty());
    assert_eq!(b.dirty().len(), 1, "bỏ thư đã gửi: việc nền ghi");
}

#[test]
fn the_week_is_settled_before_a_round_ends() {
    let cat = cat();
    let mut b = book();
    start(&mut b, &cat, 1, NOW);
    fight_won(&mut b, &cat, 2, cat.clan_raid.mob, NOW).unwrap();
    fight_won(&mut b, &cat, 2, cat.clan_raid.mob, NOW).unwrap();
    // Lượt kết thúc sau khi sang tuần: quân công cuối lượt tính vào tuần mới, không bị việc nền sang tuần xoá.
    let next = NOW + 7 * DAY_MS;
    b.raid_tick(&cat, next);
    let c = b.clan(1).unwrap();
    assert_eq!(c.week, week_of(next));
    assert_eq!(c.member(2).unwrap().merit_week, 5);
    assert!(!b
        .clone()
        .tick(next)
        .save
        .iter()
        .any(|c| c.member(2).unwrap().merit_week == 0));
}

#[test]
fn the_week_is_settled_before_a_win_counts() {
    let mut cat = cat();
    cat.clan_raid.merit_every = 1;
    let mut b = book();
    // Chủ nhật 23:30 khởi binh, thắng lúc 00:10 thứ Hai tuần sau: quân công tính vào tuần mới.
    let sunday = NOW + 6 * DAY_MS + 13 * 60 * MINUTE_MS + 50 * MINUTE_MS;
    start(&mut b, &cat, 1, sunday);
    let t = fight(&mut b, &cat, 2, cat.clan_raid.mob, 100, sunday);
    let monday = sunday + 40 * MINUTE_MS;
    assert_ne!(week_of(sunday), week_of(monday));
    assert_eq!(b.raid_won(&cat, 2, t, monday).unwrap().merit, 1);
    let c = b.clan(1).unwrap();
    assert_eq!(c.week, week_of(monday));
    assert_eq!(c.member(2).unwrap().merit_week, 1);
}

#[test]
fn tactic_formulas_and_levels_above_the_data_are_capped() {
    assert_eq!(camp::drill_exp_percent(200, 10), 220);
    assert_eq!(camp::drill_exp_percent(100, 0), 100);
    assert_eq!(camp::ration_extra(1_639, 5), 81);
    let cat = cat();
    let mut b = book();
    // Trận pháp cấp 9 trong sổ, dữ liệu chỉ có 5 cấp: lấy cấp 5 (10%) thay vì 0.
    b.clans.get_mut(&1).unwrap().tactics = [(2, 9)].into_iter().collect();
    assert_eq!(b.raid_power(&cat, 2), 10);
    assert_eq!(
        b.bonus(&cat.clan_camp, 2, camp::TacticEffect::RaidPower),
        10
    );
}
