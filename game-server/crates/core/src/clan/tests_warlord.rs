//! Phỉ tướng (`raid.rs`, docs/rules/clan.md#phỉ-tướng), Hiệu triệu và Uy danh (`camp.rs`, docs/rules/clan.md#binh-pháp).

use super::*;
use crate::common::time::SECOND_MS;
use crate::data::Catalog;
use crate::npc_menu::{self, Action};

/// Thứ Hai 2026-12-07 09:40 giờ Việt Nam (ms), như DP1.
const NOW: u64 = 1_796_611_200_000;
/// Mã Binh pháp trong world.toml: Hiệu triệu, Uy danh.
const RALLY: u8 = 5;
const RENOWN: u8 = 7;

fn actor(id: i64, level: u16) -> Actor {
    Actor {
        id,
        name: format!("NguoiChoi{id}"),
        level,
    }
}

/// Sổ có sứ quân 1 "SuQuanA" cấp `level`: nhân vật 1 Chủ soái, 2 Quân sĩ, 3 Thống lĩnh.
fn book(level: u8) -> Book {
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
    b.clans.get_mut(&1).unwrap().level = level;
    b
}

/// Catalog thật, Phỉ tướng 3 khí lực cho test.
fn cat() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.clan_raid.warlord_hits = 3;
    cat
}

fn start(b: &mut Book, cat: &Catalog, who: i64, now: u64) -> Plan {
    let plan = b.start_warlord(cat, who, now).unwrap();
    b.apply(&plan);
    plan
}

/// Thách đấu Phỉ tướng như server (ghi sổ của lần thách đấu) rồi thắng.
fn hit(b: &mut Book, cat: &Catalog, who: i64, now: u64) -> Option<RaidWin> {
    let c = b
        .raid_fight(cat, who, cat.clan_raid.warlord, 100, now)
        .unwrap();
    assert_eq!(c.mob.level, 100, "Phỉ tướng mang cấp người đánh");
    b.apply(&c.plan);
    b.raid_won(cat, who, c.ticket, now)
}

#[test]
fn the_builtin_warlord_is_on_m27_and_reachable_from_the_entrance() {
    let cat = Catalog::builtin();
    let r = &cat.clan_raid;
    assert!(r.warlord_enabled());
    let m = cat.mob(r.warlord).unwrap();
    assert_eq!(
        (m.name.as_str(), m.level, m.boss),
        ("Phỉ Tướng", 124, false)
    );
    let chief = cat.mob(r.chief).unwrap();
    assert!(m.hp >= 2 * chief.hp - 2 && m.attack > chief.attack && m.defense > chief.defense);
    assert_ne!(m.sprite, chief.sprite);
    let s = cat
        .spawns
        .iter()
        .find(|s| s.mob == r.warlord && s.map == r.map)
        .unwrap();
    // Cùng làn quái với chỗ vào: đi bộ từ chỗ vào tới được.
    let all = crate::layout::Layouts::builtin();
    let l = all.get(r.map).unwrap();
    let (left, right) = l.mob_lane(s.x, s.y);
    assert!(
        left <= r.enter_x && r.enter_x < right,
        "{:?}",
        (left, right)
    );
    assert_eq!(
        (r.warlord_hits, r.warlord_minutes, r.warlord_battles),
        (40, 30, 6)
    );
    assert_eq!((r.warlord_prestige, r.warlord_fund), (800, 8_000));
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
}

#[test]
fn problems_catch_a_bad_warlord() {
    let mut c = Catalog::builtin();
    c.spawns.retain(|s| s.mob != c.clan_raid.warlord);
    c.clan_raid.warlord_hits = 0;
    c.clan_raid.warlord_reward = vec![(999_999, 1).into()];
    c.clan_raid.warlord_label = c.clan_raid.start_label.clone();
    let p = c.problems().join("\n");
    for want in [
        "warlord 49005 cần ít nhất một spawn",
        "warlord_hits cần",
        "warlord_reward: quà 999999",
        "warlord_label phải khác",
    ] {
        assert!(p.contains(want), "thiếu {want:?} trong {p}");
    }
}

#[test]
fn the_npc_line_starts_the_warlord_only_when_it_is_on() {
    let mut cat = Catalog::builtin();
    let npc = cat.clan_raid.start_npc;
    let label = cat.clan_raid.warlord_label.clone();
    assert_eq!(
        npc_menu::action(&cat, npc, &label),
        Some(Action::WarlordStart)
    );
    assert_eq!(
        npc_menu::action(&cat, npc, &cat.clan_raid.start_label.clone()),
        Some(Action::RaidStart)
    );
    cat.clan_raid.warlord = 0;
    assert_eq!(npc_menu::action(&cat, npc, &label), None, "tắt: chưa mở");
    let b = book(3);
    assert_eq!(
        b.start_warlord(&cat, 1, NOW).unwrap_err(),
        GameError::from(ClanError::NotYet)
    );
}

#[test]
fn starting_needs_a_commander_a_level_3_clan_and_a_free_slot() {
    let cat = cat();
    let low = book(2);
    assert_eq!(
        low.start_warlord(&cat, 2, NOW).unwrap_err(),
        GameError::from(ClanError::RaidNeedRole)
    );
    assert_eq!(
        low.start_warlord(&cat, 1, NOW).unwrap_err(),
        GameError::from(ClanError::WarlordClanLevel { level: 3 })
    );
    assert_eq!(
        low.raid_turns(&cat, 1, NOW),
        RaidTurns {
            left: 2,
            total: 2,
            warlord_left: 0,
            warlord_total: 0
        }
    );
    let mut b = book(3);
    let plan = start(&mut b, &cat, 3, NOW);
    assert_eq!(plan.notice, Some(ClanNotice::WarlordStarted));
    assert_eq!(
        plan.says,
        vec![(
            1,
            ClanSay::WarlordStarted {
                name: "NguoiChoi3".into()
            }
        )]
    );
    let s = b.raid_status(&cat, 2).unwrap();
    assert_eq!(
        s,
        RaidStatus {
            kind: RaidKind::Warlord,
            stage: 1,
            left: 3,
            total: 3,
            ends_at: NOW + 30 * MINUTE_MS,
            fought: 0,
            max: 6,
            stages: 0,
            starter: "NguoiChoi3".into(),
        }
    );
    // Tiễu phỉ và Phỉ tướng dùng chung chỗ lượt đang chạy; lượt Tiễu phỉ không bị trừ.
    assert_eq!(
        b.start_raid(&cat, 1, NOW).unwrap_err(),
        GameError::from(ClanError::RaidRunning)
    );
    assert_eq!(
        b.start_warlord(&cat, 1, NOW).unwrap_err(),
        GameError::from(ClanError::RaidRunning)
    );
    assert_eq!(
        b.raid_turns(&cat, 1, NOW),
        RaidTurns {
            left: 2,
            total: 2,
            warlord_left: 0,
            warlord_total: 1
        }
    );
    // Hết giờ, về trại: hết lượt Phỉ tướng tuần này, Tiễu phỉ vẫn khởi binh được.
    let end = NOW + 30 * MINUTE_MS;
    b.raid_tick(&cat, end);
    b.raid_tick(&cat, end + 10 * SECOND_MS);
    assert_eq!(
        b.start_warlord(&cat, 1, end + 11 * SECOND_MS).unwrap_err(),
        GameError::from(ClanError::WarlordNoTurns)
    );
    let p = b.start_raid(&cat, 1, end + 11 * SECOND_MS).unwrap();
    b.apply(&p);
    assert_eq!(
        b.raid_status(&cat, 2).unwrap().kind,
        RaidKind::Bandits,
        "Phỉ Tướng không đánh được trong lượt Tiễu phỉ"
    );
    assert_eq!(
        b.raid_fight(&cat, 2, cat.clan_raid.warlord, 100, end + 12 * SECOND_MS)
            .unwrap_err(),
        GameError::from(ClanError::RaidWrongMob)
    );
    // Tuần sau có lại lượt.
    let next = NOW + 7 * DAY_MS;
    assert_eq!(b.raid_turns(&cat, 1, next).warlord_left, 1);
}

#[test]
fn each_win_takes_one_hit_and_the_last_one_downs_the_warlord() {
    let mut cat = cat();
    // Hiệu triệu cấp 5: +50% quân công, +1 lượt; quân công giữa lượt mỗi 2 trận thắng.
    cat.clan_raid.merit_every = 2;
    let mut b = book(3);
    b.clans.get_mut(&1).unwrap().tactics = [(RALLY, 5)].into_iter().collect();
    assert_eq!(b.raid_turns(&cat, 2, NOW).warlord_total, 2);
    let before = b.clan(1).unwrap().clone();
    start(&mut b, &cat, 1, NOW);
    let r = &cat.clan_raid;
    // Quái khác trong lượt Phỉ tướng: sai quái.
    for mob in [r.mob, r.chief] {
        assert_eq!(
            b.raid_fight(&cat, 2, mob, 100, NOW).unwrap_err(),
            GameError::from(ClanError::RaidWrongMob)
        );
    }
    // Nhân vật 3 thách đấu rồi thua: vẫn là người đã đánh.
    let lost = b.raid_fight(&cat, 3, r.warlord, 100, NOW).unwrap();
    b.apply(&lost.plan);
    let w = hit(&mut b, &cat, 2, NOW).unwrap();
    assert_eq!(
        (w.says.clone(), w.broke, w.end.is_none()),
        (vec![], false, true)
    );
    assert_eq!(b.raid_status(&cat, 1).unwrap().left, 2);
    assert_eq!(hit(&mut b, &cat, 2, NOW).unwrap().merit, 1, "merit_every");
    let last = hit(&mut b, &cat, 1, NOW + MINUTE_MS).unwrap();
    assert!(last.broke);
    assert_eq!(last.says, vec![ClanSay::WarlordDown, ClanSay::WarlordEnded]);
    let end = last.end.unwrap();
    assert_eq!(
        (end.kind, end.chief, end.stages),
        (RaidKind::Warlord, true, 0)
    );
    // 10 quân công + 50% Hiệu triệu = 15, cả người thua.
    assert_eq!(end.rewarded, vec![(1, 15), (2, 15), (3, 15)]);
    let c = b.clan(1).unwrap();
    assert_eq!(c.prestige, before.prestige + 800);
    assert_eq!(c.fund, before.fund + 8_000);
    assert_eq!(
        c.logs[0].line,
        ClanLog::WarlordDown {
            prestige: 800,
            fund: 8_000
        }
    );
    assert_eq!(c.member(2).unwrap().merit_week, 15 + 1);
    // Không tính mục tiêu tuần 3.
    assert_eq!(c.raid.cleared, 0);
    assert_eq!(b.goals(2)[2], (GOAL_RAID, 0, 1, 0));
    // Thư chờ gửi mang khoá riêng của Phỉ tướng.
    let keys: Vec<String> = c.raid.unpaid.iter().map(|m| m.key(1)).collect();
    assert_eq!(keys[0], format!("clan-warlord:1:{NOW}:1"));
    assert!(c.raid.unpaid.iter().all(|m| m.kind == RaidKind::Warlord));
    assert!(b.raid_status(&cat, 1).is_none());
    // Lượt tuần: còn 1 / 2 nhờ Hiệu triệu 5.
    assert_eq!(b.raid_turns(&cat, 2, NOW).warlord_left, 1);
}

#[test]
fn six_battles_a_round_counted_at_the_challenge() {
    let mut cat = cat();
    cat.clan_raid.warlord_hits = 100;
    let mut b = book(3);
    start(&mut b, &cat, 1, NOW);
    for _ in 0..6 {
        hit(&mut b, &cat, 2, NOW).unwrap();
    }
    assert_eq!(
        b.raid_fight(&cat, 2, cat.clan_raid.warlord, 100, NOW)
            .unwrap_err(),
        GameError::from(ClanError::RaidBattlesFull { max: 6 })
    );
    assert_eq!(b.raid_status(&cat, 2).unwrap().left, 94);
}

#[test]
fn time_out_without_the_kill_pays_nothing() {
    let cat = cat();
    let mut b = book(3);
    b.clans.get_mut(&1).unwrap().tactics = [(RALLY, 5)].into_iter().collect();
    let before = b.clan(1).unwrap().clone();
    start(&mut b, &cat, 1, NOW);
    hit(&mut b, &cat, 2, NOW).unwrap();
    let (ev, says) = b.raid_tick(&cat, NOW + 30 * MINUTE_MS - 1);
    assert!(ev.is_empty() && says.is_empty());
    let (ev, says) = b.raid_tick(&cat, NOW + 30 * MINUTE_MS);
    assert_eq!(says, vec![(1, ClanSay::WarlordFailed)]);
    let [RaidEvent::Ended(end)] = &ev[..] else {
        panic!("phải kết thúc: {ev:?}");
    };
    assert_eq!((end.kind, end.chief), (RaidKind::Warlord, false));
    assert!(end.rewarded.is_empty());
    let c = b.clan(1).unwrap();
    assert_eq!((c.prestige, c.fund), (before.prestige, before.fund));
    assert_eq!(c.logs[0].line, ClanLog::WarlordFailed);
    assert!(c.raid.unpaid.is_empty());
    assert_eq!(c.member(2).unwrap().merit_week, 0);
}

#[test]
fn bandit_rounds_are_unchanged_and_their_mails_keep_the_old_key() {
    let mut cat = cat();
    cat.clan_raid.stages = vec![1];
    let mut b = book(3);
    // Hiệu triệu không cộng vào Tiễu phỉ.
    b.clans.get_mut(&1).unwrap().tactics = [(RALLY, 5)].into_iter().collect();
    let p = b.start_raid(&cat, 1, NOW).unwrap();
    b.apply(&p);
    let r = &cat.clan_raid;
    for mob in [r.mob, r.chief] {
        let c = b.raid_fight(&cat, 2, mob, 100, NOW).unwrap();
        b.apply(&c.plan);
        b.raid_won(&cat, 2, c.ticket, NOW).unwrap();
    }
    let c = b.clan(1).unwrap();
    assert_eq!(c.raid.cleared, 1);
    assert_eq!(c.raid.unpaid[0].kind, RaidKind::Bandits);
    assert_eq!(c.raid.unpaid[0].merit, 5);
    assert_eq!(c.raid.unpaid[0].key(1), format!("clan-raid:1:{NOW}:2"));
    // Tài liệu cũ (thư không có `kind`) đọc ra thư Tiễu phỉ.
    let old: RaidMail =
        serde_json::from_str(r#"{"character":2,"merit":5,"stages":1,"started_at":7}"#).unwrap();
    assert_eq!(old.kind, RaidKind::Bandits);
}

#[test]
fn the_warlord_mail_has_two_locked_eggs() {
    let cat = Catalog::builtin();
    let m = raid::warlord_mail(&cat, "Chiến", 15, crate::action::test_translate());
    assert!(m.title.starts_with("clan.mail.warlord_title"));
    assert!(m.body.starts_with("clan.mail.warlord_body"));
    assert_eq!(m.items.len(), 1);
    assert_eq!((m.items[0].item_id, m.items[0].qty), (10003, 2));
    assert!(m.items[0].locked);
    let mail = RaidMail {
        character: 2,
        merit: 15,
        stages: 0,
        started_at: NOW,
        kind: RaidKind::Warlord,
    };
    let via = raid::mail_of(&cat, "Chiến", &mail, crate::action::test_translate());
    assert_eq!(via.title, m.title);
}

#[test]
fn rally_and_renown_pause_while_the_clan_misses_upkeep() {
    let cat = cat();
    let camp = &cat.clan_camp;
    let mut b = book(10);
    b.renown_sync(camp);
    assert!(!b.tag(camp, 1).unwrap().renown);
    b.clans.get_mut(&1).unwrap().tactics = [(RALLY, 5), (RENOWN, 1)].into_iter().collect();
    assert_eq!(b.raid_turns(&cat, 1, NOW).warlord_total, 2);
    assert!(b.tag(camp, 1).unwrap().renown);
    assert!(b.tag(camp, 2).unwrap().renown, "mọi thành viên");
    let mut changed = b.renown_sync(camp);
    changed.sort();
    assert_eq!(changed, vec![1, 2, 3]);
    assert!(
        b.renown_sync(camp).is_empty(),
        "không đổi thì không gửi lại"
    );
    // Thiếu lương: Uy danh, Hiệu triệu tạm ngưng.
    b.clans.get_mut(&1).unwrap().unpaid_weeks = 1;
    assert!(!b.tag(camp, 3).unwrap().renown);
    assert_eq!(b.raid_turns(&cat, 1, NOW).warlord_total, 1);
    assert_eq!(b.renown_sync(camp).len(), 3);
    // Trả lại duy trì.
    b.clans.get_mut(&1).unwrap().unpaid_weeks = 0;
    assert_eq!(b.renown_sync(camp).len(), 3);
    // Bị trục xuất: không còn thẻ.
    let p = b.kick(1, 2, NOW).unwrap();
    b.apply(&p);
    assert!(b.tag(camp, 2).is_none());
}
