//! Tranh Bá Sứ Quân (`war`, docs/rules/clan.md#tranh-bá-sứ-quân): lịch, chia khu, điểm, Liên Trảm, chống nick phụ, xếp
//! hạng, ai được quà, thư.

use super::*;
use crate::action::Msg;
use crate::arena::FirstBy;
use crate::clan::{Actor, Book};
use crate::common::time::{DAY_MS, MINUTE_MS};

/// Thứ Hai 2026-12-07 09:40 giờ Việt Nam (ms).
const MONDAY: u64 = 1_796_611_200_000;

fn rules() -> WarRules {
    WarRules {
        enabled: true,
        ..WarRules::default()
    }
}

/// `minute` phút của Chủ nhật tuần có `MONDAY` (giờ Việt Nam).
fn sunday(minute: u64) -> u64 {
    let week = week_of(MONDAY);
    crate::clan::siege::week_start(week) + 6 * DAY_MS + minute * MINUTE_MS
}

#[test]
fn builtin_rules_are_valid_and_match_the_announcement() {
    let cat = Catalog::builtin();
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
    // Bật lên với dữ liệu có sẵn cũng không lỗi (bản đồ, NPC, boss đã khai).
    let mut on = cat.clone();
    on.clan_war.enabled = true;
    let mut out = Vec::new();
    problems(&on, &mut out);
    assert!(out.is_empty(), "{out:?}");
    let r = &cat.clan_war;
    assert_eq!(
        (r.day, r.start_minute, r.switch_minute, r.end_minute),
        (6, 20 * 60, 20 * 60 + 30, 21 * 60)
    );
    assert_eq!((r.zones, r.zone_max, r.clan_zone_max), (10, 30, 10));
    assert_eq!(r.first, FirstBy::Challenger);
    assert!(r.boss_prizes.is_empty() && r.pk_prizes.is_empty());
    assert!(cat.clan_war.is_boss(r.boss_spawn));
    assert!(crate::boss::MapBosses::is_map_boss(&cat, r.boss_spawn));
    // Client ghi cứng bản đồ và quái boss (`games/.../ClanWar/ClanWarSpec.cs` `Map`, `BossMobId`: trận bị kéo vào, khung, tên
    // đỏ / xanh); admin không sửa được hai khoá này (`tuning::pinned::war`). Đổi ở world.toml thì đổi cả client.
    assert_eq!(r.map, 32);
    assert_eq!(cat.spawn(r.boss_spawn).map(|s| s.mob), Some(49020));
}

#[test]
fn phases_follow_the_clock() {
    let r = rules();
    assert_eq!(r.phase(MONDAY), WarPhase::Closed);
    assert_eq!(r.phase_end(MONDAY), sunday(19 * 60 + 55));
    assert_eq!(r.phase(sunday(19 * 60 + 54)), WarPhase::Closed);
    assert_eq!(r.phase(sunday(19 * 60 + 55)), WarPhase::Open);
    assert_eq!(r.phase_end(sunday(19 * 60 + 55)), sunday(20 * 60));
    assert_eq!(r.phase(sunday(20 * 60)), WarPhase::Boss);
    assert_eq!(r.phase_end(sunday(20 * 60 + 10)), sunday(20 * 60 + 30));
    assert_eq!(r.phase(sunday(20 * 60 + 30)), WarPhase::Slaughter);
    assert_eq!(r.phase_end(sunday(20 * 60 + 59)), sunday(21 * 60));
    assert_eq!(r.phase(sunday(21 * 60)), WarPhase::Over);
    // Hết buổi: chờ buổi tuần sau.
    assert_eq!(
        r.phase_end(sunday(21 * 60)),
        sunday(19 * 60 + 55) + 7 * DAY_MS
    );
    assert!(r.boss_on(sunday(20 * 60 + 29)) && !r.boss_on(sunday(20 * 60 + 30)));
    assert!(r.slaughter(sunday(20 * 60 + 30)) && !r.slaughter(sunday(21 * 60)));
    // Vào: 19:55 tới trước 20:55.
    assert!(!r.entry_open(sunday(19 * 60 + 54)));
    assert!(r.entry_open(sunday(19 * 60 + 55)));
    assert!(r.entry_open(sunday(20 * 60 + 54)));
    assert!(!r.entry_open(sunday(20 * 60 + 55)));
    assert!(r.running(sunday(20 * 60 + 55)) && !r.running(sunday(21 * 60)));
    // Tắt: luôn Closed.
    let off = WarRules::default();
    assert_eq!(off.phase(sunday(20 * 60 + 10)), WarPhase::Closed);
    assert!(!off.entry_open(sunday(20 * 60)) && !off.boss_on(sunday(20 * 60 + 10)));
}

#[test]
fn bad_schedules_and_tables_are_problems() {
    let check = |f: &dyn Fn(&mut WarRules)| {
        let mut cat = Catalog::builtin();
        cat.clan_war.enabled = true;
        f(&mut cat.clan_war);
        let mut out = Vec::new();
        problems(&cat, &mut out);
        out
    };
    assert!(check(&|_| {}).is_empty());
    assert!(!check(&|r| r.switch_minute = r.start_minute).is_empty());
    assert!(!check(&|r| r.end_minute = 24 * 60 + 1).is_empty());
    assert!(!check(&|r| r.entry_end_minute = r.end_minute + 1).is_empty());
    assert!(!check(&|r| r.day = 7).is_empty());
    assert!(!check(&|r| r.zones = 0).is_empty());
    assert!(!check(&|r| r.zones = ZONES_MAX + 1).is_empty());
    assert!(!check(&|r| r.clan_zone_max = r.zone_max + 1).is_empty());
    assert!(!check(&|r| r.boss_spawn = 1).is_empty());
    assert!(!check(&|r| r.map = 1).is_empty());
    assert!(!check(&|r| r.spots.clear()).is_empty());
    assert!(!check(&|r| r.spots.push([60_000, 60_000])).is_empty());
    assert!(!check(&|r| r.streak_bonus.reverse()).is_empty());
    assert!(!check(&|r| r.boss_tiers.clear()).is_empty());
    let prize = |from, to| RankPrize {
        from,
        to,
        xu: 1,
        xu_khoa: 0,
        items: Vec::new(),
    };
    assert!(check(&|r| r.pk_prizes = vec![prize(1, 1), prize(2, 3)]).is_empty());
    assert!(!check(&|r| r.pk_prizes = vec![prize(1, 2), prize(2, 3)]).is_empty());
    assert!(!check(&|r| r.boss_prizes = vec![prize(0, 1)]).is_empty());
    assert!(!check(&|r| r.boss_prizes = vec![prize(3, 2)]).is_empty());
}

#[test]
fn overlapping_the_siege_window_is_detected() {
    let cat = Catalog::builtin();
    let mut siege = cat.clan_siege.clone();
    let r = rules();
    // Công thành Chủ nhật 19:00–21:00 chồng Tranh Bá 19:55–21:00.
    assert!(siege.enabled() && r.overlaps_siege(&siege));
    siege.end_minute = 19 * 60 + 55;
    assert!(!r.overlaps_siege(&siege));
    siege.end_minute = 21 * 60;
    siege.siege_day = 5;
    assert!(!r.overlaps_siege(&siege));
}

#[test]
fn saving_either_key_warns_about_the_overlap() {
    let default = Catalog::builtin();
    let mut cat = default.clone();
    cat.clan_war = rules();
    let warns = |key: &str, cat: &Catalog| crate::tuning::warnings(key, cat, &default);
    // Công thành mặc định chồng giờ Tranh Bá của `rules()`: lưu khoá nào cũng báo.
    assert!(warns("clan_war", &cat)
        .iter()
        .any(|w| w.starts_with("clan_war: giờ Tranh Bá")));
    assert!(warns("clan_siege", &cat)
        .iter()
        .any(|w| w.starts_with("clan_siege: giờ Tranh Bá")));
    // Tranh Bá tắt: lưu Công thành không báo.
    cat.clan_war.enabled = false;
    assert!(warns("clan_siege", &cat).is_empty());
}

#[test]
fn boss_tiers_follow_the_attackers_level() {
    let r = rules();
    assert_eq!(r.tier(1), (250, 100));
    assert_eq!(r.tier(50), (250, 100));
    assert_eq!(r.tier(51), (550, 100));
    assert_eq!(r.tier(150), (1200, 100));
    assert_eq!(r.tier(200), (2000, 100));
    let def = r.boss_def();
    assert_eq!(def.spawn, r.boss_spawn);
    assert_eq!(def.hp, Some(r.boss_hp));
    assert_eq!(def.zones, (0..10).collect::<Vec<u8>>());
    assert_eq!(def.respawn_secs, Some(60));
    assert!(def.roam.is_none());
}

#[test]
fn the_boss_only_lives_during_phase_one() {
    let mut cat = Catalog::builtin();
    cat.clan_war.enabled = true;
    let spawn = cat.clan_war.boss_spawn;
    let mut b = crate::boss::MapBosses::new(1);
    let mine = |v: Vec<crate::boss::Change>| {
        v.into_iter()
            .filter(|c| match c {
                crate::boss::Change::Spawned { spawn: s, .. }
                | crate::boss::Change::Removed { spawn: s, .. } => *s == spawn,
            })
            .count()
    };
    assert_eq!(mine(b.sync(&cat, sunday(19 * 60 + 58))), 0);
    assert_eq!(mine(b.sync(&cat, sunday(20 * 60))), 10);
    assert_eq!(b.zones_of(spawn), (0..10).collect::<Vec<u8>>());
    let j = b.join(spawn, 3, 7).unwrap();
    assert_eq!(j.max_hp, cat.clan_war.boss_hp);
    // Hạ con ở khu 3: con mới ra sau 60 giây ở cùng khu (khu khác đều còn).
    let now = sunday(20 * 60 + 5);
    let hit = b.hit(&cat, spawn, 3, j.gen, 7, u64::MAX, now).unwrap();
    assert!(hit.killed && hit.credited == cat.clan_war.boss_hp);
    assert!(b.alive(spawn, 3).is_none());
    b.sync(&cat, now + 59_000);
    assert!(b.alive(spawn, 3).is_none());
    b.sync(&cat, now + 60_000);
    assert!(b.alive(spawn, 3).is_some());
    // 20:30: mọi con biến mất.
    assert_eq!(mine(b.sync(&cat, sunday(20 * 60 + 30))), 10);
    assert!(b.zones_of(spawn).is_empty());
}

fn load(total: u16, clan: u16) -> ZoneLoad {
    ZoneLoad { total, clan }
}

#[test]
fn zones_hold_thirty_people_and_ten_per_clan() {
    let r = rules();
    let mut loads = vec![ZoneLoad::default(); 10];
    // Vào lần đầu: bốc trong các khu còn chỗ.
    assert_eq!(pick_zone(&r, &loads, None, 0), Ok(0));
    assert_eq!(pick_zone(&r, &loads, None, 13), Ok(3));
    // Khu cũ còn chỗ: về khu cũ, không bốc.
    assert_eq!(pick_zone(&r, &loads, Some(7), 0), Ok(7));
    // Khu cũ đầy 30: bốc khu khác.
    loads[7] = load(30, 0);
    let z = pick_zone(&r, &loads, Some(7), 7).unwrap();
    assert_ne!(z, 7);
    // Sứ quân mình đã 10 người ở khu cũ: bốc khu khác.
    loads[7] = load(12, 10);
    assert_ne!(pick_zone(&r, &loads, Some(7), 7).unwrap(), 7);
    // Mọi khu sứ quân mình đã đủ 10 (còn chỗ cho sứ quân khác).
    let clan_full = vec![load(10, 10); 10];
    assert_eq!(
        pick_zone(&r, &clan_full, None, 0),
        Err(ZonesError::WarClanFull)
    );
    // Mọi khu đủ 30.
    let full = vec![load(30, 0); 10];
    assert_eq!(pick_zone(&r, &full, None, 0), Err(ZonesError::WarFull));
    // Chỉ khu 4 còn chỗ cho sứ quân mình.
    let mut one = vec![load(30, 0); 10];
    one[4] = load(29, 9);
    for roll in 0..20 {
        assert_eq!(pick_zone(&r, &one, None, roll), Ok(4));
    }
    // Khu ngoài số khu (cấu hình vừa giảm) không được chọn.
    let few = WarRules {
        zones: 2,
        ..rules()
    };
    for roll in 0..10 {
        assert!(pick_zone(&few, &loads, Some(7), roll).unwrap() < 2);
    }
}

#[test]
fn liên_trảm_table_matches_the_announcement() {
    let r = rules();
    let points =
        |streak_before: u16| score_win(&r, streak_before, 0, 0, false, WarEnd::Beaten).points;
    // Trận thắng liên tiếp thứ 1–4: 10; 5–6: 12; 7: 14; 8: 16; 9: 18; 10 trở lên: 20.
    let want = [10, 10, 10, 10, 12, 12, 14, 16, 18, 20, 20, 20];
    for (i, w) in want.iter().enumerate() {
        assert_eq!(points(i as u16), *w, "trận thứ {}", i + 1);
    }
    assert_eq!(points(500), 20);
}

#[test]
fn ending_a_streak_adds_five_points() {
    let r = rules();
    // Ví dụ của kế hoạch: A đang thắng 6, hạ B đang có chuỗi 7: trận thứ 7 của A = 10 + 4 + 5.
    let s = score_win(&r, 6, 7, 0, false, WarEnd::Beaten);
    assert_eq!((s.points, s.streak_bonus, s.end_bonus), (19, 4, 5));
    assert_eq!((s.streak, s.loser_streak), (7, 0));
    assert_eq!(s.void, None);
    // Chuỗi 4 của người thua chưa đủ.
    assert_eq!(score_win(&r, 0, 4, 0, false, WarEnd::Beaten).points, 10);
    assert_eq!(score_win(&r, 0, 5, 0, false, WarEnd::Beaten).points, 15);
}

#[test]
fn the_fourth_win_over_the_same_foe_and_same_device_score_nothing() {
    let r = rules();
    for beaten in 0..3 {
        assert_eq!(
            score_win(&r, 2, 0, beaten, false, WarEnd::Beaten).points,
            10
        );
    }
    let s = score_win(&r, 2, 6, 3, false, WarEnd::Beaten);
    assert_eq!(s.void, Some(NoPoints::SameFoe));
    // Không điểm: chuỗi hai bên không đổi.
    assert_eq!((s.points, s.streak, s.loser_streak), (0, 2, 6));
    let s = score_win(&r, 2, 6, 0, true, WarEnd::Beaten);
    assert_eq!(s.void, Some(NoPoints::SameDevice));
    assert_eq!((s.points, s.streak, s.loser_streak), (0, 2, 6));
    // Admin cho cùng máy tính điểm.
    let open = WarRules {
        same_device_points: true,
        ..rules()
    };
    assert_eq!(score_win(&open, 0, 0, 0, true, WarEnd::Beaten).points, 10);
}

#[test]
fn fleeing_or_going_afk_early_gives_the_winner_nothing() {
    let r = rules();
    assert_eq!(r.min_turns_for_points, 3);
    // Người thua bỏ chạy lượt đầu (hay treo máy tới lỡ đủ lượt mà chưa đi nước nào): không điểm, người thắng giữ chuỗi,
    // người thua vẫn mất chuỗi (không giữ chuỗi bằng cách bỏ chạy), kể cả không có Chấm Dứt Liên Trảm.
    for turns in 0..3 {
        let s = score_win(&r, 4, 6, 0, false, WarEnd::GaveUp { turns });
        assert_eq!(s.void, Some(NoPoints::EarlyExit), "{turns} lượt");
        assert_eq!(
            (
                s.points,
                s.streak_bonus,
                s.end_bonus,
                s.streak,
                s.loser_streak
            ),
            (0, 0, 0, 4, 0)
        );
    }
    // Đã đánh đủ 3 lượt rồi bỏ chạy: tính như thắng thường (10 + Liên Trảm 2 + Chấm Dứt 5).
    let s = score_win(&r, 4, 6, 0, false, WarEnd::GaveUp { turns: 3 });
    assert_eq!(s.void, None);
    assert_eq!((s.points, s.streak, s.loser_streak), (17, 5, 0));
    // Hạ trên bàn cờ: lúc nào cũng tính.
    assert_eq!(score_win(&r, 0, 0, 0, false, WarEnd::Beaten).points, 10);
    // Bỏ sớm đứng trước cùng máy, cùng đối thủ: người thua vẫn mất chuỗi.
    let s = score_win(&r, 2, 6, 3, true, WarEnd::GaveUp { turns: 0 });
    assert_eq!(s.void, Some(NoPoints::EarlyExit));
    assert_eq!(s.loser_streak, 0);
    // Admin đặt 0: trận nào cũng tính.
    let off = WarRules {
        min_turns_for_points: 0,
        ..rules()
    };
    let s = score_win(&off, 0, 0, 0, false, WarEnd::GaveUp { turns: 0 });
    assert_eq!((s.points, s.void), (10, None));
}

#[test]
fn an_early_quit_in_the_book_scores_nothing_but_counts_the_loss() {
    let r = rules();
    let mut b = WarBook::new(week_of(MONDAY));
    let (a, c) = (tag(1), tag(2));
    // B đang chuỗi 2.
    b.record_win(&r, (20, "B", &c), (30, "C", &a), false, WarEnd::Beaten, 1);
    b.record_win(&r, (20, "B", &c), (31, "D", &a), false, WarEnd::Beaten, 2);
    assert_eq!(b.person(20).unwrap().streak, 2);
    let w = b.record_win(
        &r,
        (10, "A", &a),
        (20, "B", &c),
        false,
        WarEnd::GaveUp { turns: 1 },
        3,
    );
    assert_eq!(w.score.void, Some(NoPoints::EarlyExit));
    let a_row = b.person(10).unwrap();
    assert_eq!((a_row.points, a_row.streak, a_row.wins), (0, 0, 1));
    let b_row = b.person(20).unwrap();
    assert_eq!((b_row.streak, b_row.losses, b_row.best_streak), (0, 1, 2));
    assert!(b.clans.get(&1).is_none_or(|c| c.points == 0));
    // Trận bỏ sớm không đếm vào giới hạn cùng đối thủ: B bỏ chạy bao nhiêu lần thì trận A hạ B thật vẫn có điểm.
    assert_eq!(w.beaten, 0);
    for at in 4..4 + r.same_foe_max as u64 + 1 {
        let quit = WarEnd::GaveUp { turns: 0 };
        b.record_win(&r, (10, "A", &a), (20, "B", &c), false, quit, at);
    }
    let w = b.record_win(&r, (10, "A", &a), (20, "B", &c), false, WarEnd::Beaten, 20);
    assert_eq!((w.score.void, w.beaten), (None, 1));
    assert_eq!(b.person(10).unwrap().points, r.win_points);
}

#[test]
fn old_saved_config_without_min_turns_reads_the_default() {
    let r: WarRules = serde_json::from_str(r#"{"enabled": true, "same_foe_max": 4}"#).unwrap();
    assert_eq!((r.same_foe_max, r.min_turns_for_points), (4, 3));
}

#[test]
fn streaks_announce_every_five() {
    let r = rules();
    let said: Vec<u16> = (0..=16).filter(|&k| announces(&r, k)).collect();
    assert_eq!(said, vec![5, 10, 15]);
    let quiet = WarRules {
        announce_every: 0,
        ..rules()
    };
    assert!(!announces(&quiet, 5));
}

fn tag(id: u32) -> ClanTag {
    ClanTag {
        id,
        name: format!("SuQuan{id}"),
        flag: id as u8,
    }
}

#[test]
fn the_book_adds_points_damage_and_streaks() {
    let r = rules();
    let mut b = WarBook::new(week_of(MONDAY));
    let (a, c) = (tag(1), tag(2));
    b.add_damage(10, "A", &a, 500, 1);
    b.add_damage(20, "B", &c, 700, 2);
    b.add_damage(10, "A", &a, 0, 3);
    assert_eq!(b.clans[&1].damage, 500);
    assert_eq!(b.clans[&1].damage_at, 1);
    // A thắng B 6 trận liên tiếp: 10×4 + 12×2; trận 4–6 vẫn với B nhưng chỉ 3 trận đầu tính.
    let mut total = 0;
    for i in 0..3 {
        let w = b.record_win(
            &r,
            (10, "A", &a),
            (20, "B", &c),
            false,
            WarEnd::Beaten,
            10 + i,
        );
        total += w.score.points;
        assert_eq!(w.beaten, i as u32 + 1);
    }
    assert_eq!(total, 30);
    let w = b.record_win(&r, (10, "A", &a), (20, "B", &c), false, WarEnd::Beaten, 20);
    assert_eq!(w.score.void, Some(NoPoints::SameFoe));
    assert_eq!(b.person(10).unwrap().streak, 3);
    assert_eq!(b.person(10).unwrap().wins, 4);
    // B thua 4 trận, chuỗi 0.
    assert_eq!(b.person(20).unwrap().losses, 4);
    // B hạ A (chuỗi 3): 10 điểm, A về 0.
    let w = b.record_win(&r, (20, "B", &c), (10, "A", &a), false, WarEnd::Beaten, 30);
    assert_eq!(w.score.points, 10);
    assert_eq!(b.person(10).unwrap().streak, 0);
    assert_eq!(b.person(10).unwrap().best_streak, 3);
    assert_eq!(b.clans[&1].points, 30);
    assert_eq!(b.clans[&2].points, 10);
    assert_eq!(b.clans[&2].points_at, 30);
    let (people, clans) = b.take_dirty();
    assert_eq!(people.len(), 2);
    assert_eq!(clans.len(), 2);
    assert!(!b.is_dirty());
    b.mark_dirty(&people, &clans);
    assert!(b.is_dirty());
    // Đọc lại từ database: như cũ.
    let again = WarBook::load(b.week, people, clans);
    assert_eq!(again.people, b.people);
    assert_eq!(again.clans, b.clans);
}

#[test]
fn boards_rank_by_value_then_who_reached_it_first() {
    let mut b = WarBook::new(1);
    b.add_damage(1, "A", &tag(1), 100, 50);
    b.add_damage(2, "B", &tag(2), 100, 40);
    b.add_damage(3, "C", &tag(3), 300, 60);
    // Sứ quân 4 chỉ vào, không có sát thương: không có hạng.
    b.entered(4, "D", &tag(4), 0);
    let board = b.board(Board::Boss);
    let order: Vec<(u16, u32)> = board.iter().map(|r| (r.rank, r.clan)).collect();
    assert_eq!(order, vec![(1, 3), (2, 2), (3, 1)]);
    assert!(b.board(Board::Pk).is_empty());
    // Bằng nhau cả lúc đạt: mã nhỏ trước.
    let tie = rank(vec![(9, "X".into(), 0, 5, 1), (8, "Y".into(), 0, 5, 1)]);
    assert_eq!(tie[0].clan, 8);
}

#[test]
fn set_zone_follows_the_player_and_marks_only_changes() {
    let mut b = WarBook::new(1);
    b.entered(1, "A", &tag(1), 0);
    let _ = b.take_dirty();
    b.set_zone(1, 0);
    assert!(!b.is_dirty());
    b.set_zone(1, 3);
    assert_eq!(b.person(1).and_then(|p| p.zone), Some(3));
    assert!(b.is_dirty());
    // Người chưa có trong sổ: bỏ qua.
    let _ = b.take_dirty();
    b.set_zone(2, 1);
    assert!(b.person(2).is_none() && !b.is_dirty());
}

fn clan_book(now: u64) -> Book {
    let mut b = Book::default();
    let actor = |id: i64| Actor {
        id,
        name: format!("NguoiChoi{id}"),
        level: 100,
    };
    let plan = b.create(&actor(1), "SuQuanA", 2, 1, now).unwrap();
    b.apply(&plan);
    for m in [2, 3] {
        let plan = b.apply_to(&actor(m), 1, now).unwrap();
        b.apply(&plan);
        let plan = b.approve(1, m, now).unwrap();
        b.apply(&plan);
    }
    b
}

#[test]
fn prizes_go_to_members_of_three_days_with_merit() {
    let r = WarRules {
        boss_prizes: vec![RankPrize {
            from: 1,
            to: 3,
            xu: 1000,
            xu_khoa: 0,
            items: Vec::new(),
        }],
        ..rules()
    };
    let week = week_of(MONDAY);
    let end = r.end_at(week);
    assert!(eligible(&r, end - 3 * DAY_MS, 1, end));
    assert!(!eligible(&r, end - 3 * DAY_MS + 1, 1, end));
    assert!(!eligible(&r, end - 10 * DAY_MS, 0, end));
    let mut book = clan_book(end - 5 * DAY_MS);
    {
        let c = book.clans.get_mut(&1).unwrap();
        c.week = week;
        for m in &mut c.members {
            m.merit_week = 1;
        }
        // Người 3: quân công 0.
        c.members.iter_mut().find(|m| m.id == 3).unwrap().merit_week = 0;
        // Người 2: vào 2 ngày trước giờ hết.
        c.members.iter_mut().find(|m| m.id == 2).unwrap().joined_at = end - 2 * DAY_MS;
    }
    let got: Vec<i64> = recipients(&r, book.clan(1).unwrap(), week)
        .into_iter()
        .map(|(id, _)| id)
        .collect();
    assert_eq!(got, vec![1]);
    // Sổ sứ quân còn giữ quân công tuần trước: coi như 0.
    book.clans.get_mut(&1).unwrap().week = week - 1;
    assert!(recipients(&r, book.clan(1).unwrap(), week).is_empty());
    book.clans.get_mut(&1).unwrap().week = week;
    // Sổ buổi chụp người đủ điều kiện trong tuần; sứ quân 2 có trong sổ buổi nhưng không còn trong sổ sứ quân.
    let named = |id: u32, name: &str| ClanTag {
        id,
        name: name.into(),
        flag: 2,
    };
    let mut war = WarBook::new(week);
    war.add_damage(1, "A", &named(1, "SuQuanA"), 50, 1);
    war.add_damage(9, "Z", &named(2, "Gone"), 40, 1);
    war.take_dirty();
    war.refresh_eligible(&r, &book);
    assert!(war.is_dirty(), "bản chụp mới thì ghi lại");
    assert_eq!(war.clans[&1].eligible, vec![(1, "NguoiChoi1".to_string())]);
    assert!(war.clans[&2].eligible.is_empty());
    war.take_dirty();
    war.refresh_eligible(&r, &book);
    assert!(!war.is_dirty(), "không đổi thì không ghi");
    // Sang tuần mới (quân công về 0): giữ bản chụp cũ, quà vẫn tới đúng người.
    book.clans.get_mut(&1).unwrap().week = week + 1;
    for m in &mut book.clans.get_mut(&1).unwrap().members {
        m.merit_week = 0;
    }
    war.refresh_eligible(&r, &book);
    assert_eq!(war.clans[&1].eligible, vec![(1, "NguoiChoi1".to_string())]);
    // Bảng boss hạng 1 có quà (sứ quân 2 không có ai đủ điều kiện: không thư); bảng PK không đặt quà.
    let (boss, pk) = (war.board(Board::Boss), war.board(Board::Pk));
    let m = war.mails(&r, &boss, &pk);
    assert_eq!(m.len(), 1);
    assert_eq!((m[0].board, m[0].rank, m[0].character), (Board::Boss, 1, 1));
    assert_eq!(m[0].key(), format!("clan-war:{week}:0:1"));
    assert!(prize_of(&r, Board::Boss, 4).is_none());
    assert!(prize_of(&r, Board::Pk, 1).is_none());
}

#[test]
fn taking_part_gives_merit_once_a_week() {
    let r = rules();
    assert_eq!(r.join_merit, 1);
    let week = week_of(MONDAY);
    let now = r.switch_at(week);
    let mut book = clan_book(r.end_at(week) - 5 * DAY_MS);
    let named = |id: u32| ClanTag {
        id,
        name: format!("SuQuan{id}"),
        flag: 1,
    };
    // Người 1 đánh boss, người 2 thắng một trận Tàn Sát (người 9 của sứ quân khác thua), người 3 chỉ vào đứng.
    let mut war = WarBook::new(week);
    war.add_damage(1, "A", &named(1), 50, now);
    war.record_win(
        &r,
        (2, "B", &named(1)),
        (9, "Z", &named(2)),
        false,
        WarEnd::Beaten,
        now,
    );
    war.entered(3, "C", &named(1), 0);
    let by_clan = |war: &WarBook| {
        let mut by: BTreeMap<u32, Vec<i64>> = BTreeMap::new();
        for (id, clan) in war.participants() {
            by.entry(clan).or_default().push(id);
        }
        by
    };
    let by = by_clan(&war);
    assert_eq!(by[&1], vec![1, 2]);
    assert_eq!(by[&2], vec![9], "người thua cũng là người tham gia");
    let (plan, granted) = book.war_merit(week, r.join_merit, &by, now);
    assert_eq!(granted, vec![1, 2]);
    assert_eq!(plan.save.len(), 1, "sứ quân 2 không có trong sổ sứ quân");
    book.apply(&plan);
    let c = book.clan(1).unwrap();
    let merit: Vec<(i64, u32, u64, i64)> = c
        .members
        .iter()
        .map(|m| (m.id, m.merit_week, m.merit_total, m.war_week))
        .collect();
    assert_eq!(merit, vec![(1, 1, 1, week), (2, 1, 1, week), (3, 0, 0, 0)]);
    // Nhờ đó người chỉ đánh Tranh Bá đủ `min_merit`; người 3 không tham gia thì không.
    let got: Vec<i64> = recipients(&r, c, week)
        .into_iter()
        .map(|(id, _)| id)
        .collect();
    assert_eq!(got, vec![1, 2]);
    // Xét lại (lần kiểm sau, khởi động lại): không cộng lần hai.
    let (plan, granted) = book.war_merit(week, r.join_merit, &by, now);
    assert!(plan.save.is_empty() && granted.is_empty());
    // Người 3 đánh sau: chỉ người đó được cộng.
    war.add_damage(3, "C", &named(1), 10, now);
    let (plan, granted) = book.war_merit(week, r.join_merit, &by_clan(&war), now);
    assert_eq!((plan.save.len(), granted), (1, vec![3]));
    // Tắt (0), hay sứ quân đã sang tuần khác: không cộng.
    assert!(book.war_merit(week, 0, &by_clan(&war), now).1.is_empty());
    let next = now + 7 * DAY_MS;
    assert!(book.war_merit(week, 1, &by_clan(&war), next).1.is_empty());
}

#[test]
fn reward_mail_has_the_prize_and_a_stable_key() {
    let mut cat = Catalog::builtin();
    cat.clan_war.pk_prizes = vec![RankPrize {
        from: 2,
        to: 2,
        xu: 5,
        xu_khoa: 7,
        items: vec![crate::items::RewardItem::locked(6, 1)],
    }];
    let m = WarMail {
        week: 3,
        board: Board::Pk,
        rank: 2,
        clan: 9,
        clan_name: "SuQuan9".into(),
        character: 44,
        name: "X".into(),
    };
    let text = |msg: &dyn Msg| msg.key().to_string();
    let mail = reward_mail(&cat, &m, &text).unwrap();
    assert_eq!(mail.key.as_deref(), Some("clan-war:3:1:44"));
    assert_eq!((mail.xu, mail.xu_khoa, mail.items.len()), (5, 7, 1));
    assert_eq!(mail.title, "clan_war.mail.title");
    // Hạng không còn quà (admin vừa sửa): không thư.
    let gone = WarMail { rank: 3, ..m };
    assert!(reward_mail(&cat, &gone, &text).is_none());
}
