use super::*;
use Bracket::{From101, From151, From30, From51};

/// Thứ Hai 07/12/2026 20:00 giờ Việt Nam (phiên kế sau DT5).
const MON_20: u64 = 1_796_648_400_000;
/// Chủ nhật 06/12/2026 12:00 giờ Việt Nam.
const SUN_NOON: u64 = 1_796_533_200_000;
const MIN: u64 = 60_000;

/// Luật đo từ game gốc (`RankedRules::default()`): world.toml mang số chủ game chọn (admin production 12/12), test cơ chế
/// dùng số gốc để không đổi theo cấu hình.
fn rules() -> RankedRules {
    RankedRules::default()
}

/// `Catalog::builtin()` với Đấu Trường xếp hạng theo số gốc (`rules()`).
fn measured() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.arena.ranked = rules();
    cat
}

/// `RankedRules::default()` giữ số đo game gốc; world.toml giữ lịch, điểm, Elo như gốc, còn số trận và thưởng là số chủ game chọn
/// (chép từ admin production 12/12).
#[test]
fn builtin_ranked_rules_are_the_measured_defaults() {
    use crate::items::RewardItem;
    let d = RankedRules::default();
    assert_eq!(d.days, [1, 2, 3, 4, 5, 6]);
    assert_eq!((d.start.as_str(), d.minutes), ("20:00", 45));
    assert_eq!((d.start_points, d.k, d.miss_limit), (1000, 20, 3));
    assert_eq!((d.daily_matches, d.week_matches), (3, 15));
    let xu: Vec<u64> = d.daily_rewards.iter().map(|g| g.xu_khoa).collect();
    assert_eq!(xu, [800, 1300, 2000, 2800]);
    assert!(d
        .daily_rewards
        .iter()
        .all(|g| g.items == [RewardItem::locked(716, 3)]));
    let cat = Catalog::builtin();
    let r = &cat.arena.ranked;
    // Ngoài số trận và thưởng, world.toml như số gốc.
    assert_eq!(
        r,
        &RankedRules {
            daily_matches: r.daily_matches,
            week_matches: r.week_matches,
            daily_rewards: r.daily_rewards.clone(),
            weekly_rewards: r.weekly_rewards.clone(),
            ..RankedRules::default()
        }
    );
    // Chủ game chọn (admin production 12/12); game gốc [Luật] 3 trận một phiên, 15 trận một tuần.
    assert_eq!((r.daily_matches, r.week_matches), (5, 20));
    // Chủ game chọn (admin production 12/12); game gốc [Thưởng] 800/1.300/2.000/2.800 Xu khóa + 3 Lệnh bài.
    let xu: Vec<u64> = r.daily_rewards.iter().map(|g| g.xu_khoa).collect();
    assert_eq!(xu, [10_000, 13_000, 20_000, 30_000]);
    assert_eq!(
        r.daily_rewards[0].items,
        [(716, 10), (10003, 5), (414, 5), (1, 1)].map(|(i, n)| RewardItem::locked(i, n))
    );
    let mut out = Vec::new();
    config::problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
}

#[test]
fn bad_config_is_reported() {
    let mut cat = Catalog::builtin();
    let r = &mut cat.arena.ranked;
    r.days = vec![0, 1, 1];
    r.start = "8:00".into();
    r.minutes = 0;
    r.gap_max = 1;
    r.daily_rewards.pop();
    r.signup_label = " ".into();
    let mut out = Vec::new();
    config::problems(&cat, &mut out);
    assert_eq!(out.len(), 6, "{out:?}");
}

/// Giờ mở đúng dạng `HH:MM`: hai chữ số ASCII mỗi bên, giờ 0–23, phút 0–59.
#[test]
fn start_time_must_be_exactly_hh_mm() {
    let mut r = rules();
    for (start, want) in [
        ("20:00", Some(1200)),
        ("00:00", Some(0)),
        ("23:59", Some(1439)),
        ("+2:00", None),
        ("2:000", None),
        ("24:00", None),
        ("12:60", None),
        ("8:00", None),
        ("08:0", None),
        ("08-00", None),
        ("０8:00", None),
        (" 8:00", None),
    ] {
        r.start = start.into();
        assert_eq!(r.start_minute(), want, "{start:?}");
    }
}

#[test]
fn brackets_follow_the_current_level() {
    // Mã trên dây và trong database giữ 1–4.
    assert_eq!(Bracket::ALL.map(Bracket::id), [1, 2, 3, 4]);
    assert!(Bracket::ALL
        .iter()
        .all(|b| Bracket::from_id(b.id()) == Some(*b)));
    assert_eq!((Bracket::from_id(0), Bracket::from_id(5)), (None, None));
    assert!(
        (1..=7).all(Weekday::is_valid_id) && !Weekday::is_valid_id(0) && !Weekday::is_valid_id(8)
    );
    assert_eq!(bracket(29), None);
    assert_eq!(bracket(30), Some(From30));
    assert_eq!(bracket(50), Some(From30));
    assert_eq!(bracket(51), Some(From51));
    assert_eq!(bracket(100), Some(From51));
    assert_eq!(bracket(101), Some(From101));
    assert_eq!(bracket(124), Some(From101));
    assert_eq!(bracket(150), Some(From101));
    assert_eq!(bracket(151), Some(From151));
    assert_eq!(bracket(200), Some(From151));
    let ranges: Vec<String> = Bracket::ALL.into_iter().map(range_text).collect();
    assert_eq!(ranges, ["30-50", "51-100", "101-150", "151+"]);
    assert_eq!((board_tab(From30), board_tab(From151)), (7, 10));
    assert_eq!(
        (
            tab_bracket(6),
            tab_bracket(7),
            tab_bracket(10),
            tab_bracket(11)
        ),
        (None, Some(From30), Some(From151), None)
    );
}

#[test]
fn weeks_start_on_monday_vietnam_time() {
    assert_eq!(weekday(vn_day(MON_20)), Weekday::Monday);
    assert_eq!(weekday(vn_day(SUN_NOON)), Weekday::Sunday);
    // Chủ nhật 23:59 và thứ Hai 00:00 giờ Việt Nam là hai tuần.
    let monday_0 = MON_20 - 20 * 60 * MIN;
    assert_eq!(week_of(monday_0), week_of(MON_20));
    assert_eq!(week_of(monday_0 - 1), week_of(SUN_NOON));
    assert_eq!(week_of(monday_0 - 1) + 1, week_of(monday_0));
}

#[test]
fn sessions_follow_weekdays_start_and_minutes() {
    let r = rules();
    // Chủ nhật không có phiên: phiên kế là thứ Hai 20:00 [Đo DT5].
    assert_eq!(window_at(&r, SUN_NOON), None);
    let next = next_window(&r, SUN_NOON).unwrap();
    assert_eq!((next.open, next.close), (MON_20, MON_20 + 45 * MIN));
    assert_eq!(clock_date(next.open), ("20:00".into(), "07/12".into()));
    assert_eq!(status_window(&r, SUN_NOON), Some(next));
    // Đang mở: 20:00 tới trước 20:45.
    assert_eq!(window_at(&r, MON_20), Some(next));
    assert_eq!(window_at(&r, MON_20 + 45 * MIN - 1), Some(next));
    assert_eq!(window_at(&r, MON_20 + 45 * MIN), None);
    assert_eq!(window_at(&r, MON_20 - 1), None);
    // Hết phiên thứ Hai: trạng thái mang phiên thứ Ba.
    let tue = status_window(&r, MON_20 + 45 * MIN).unwrap();
    assert_eq!(tue.open, MON_20 + 24 * 60 * MIN);
    assert_eq!(next.day(), vn_day(MON_20));
    // Phiên vắt qua nửa đêm.
    let late = RankedRules {
        start: "23:30".into(),
        minutes: 60,
        days: vec![1],
        ..rules()
    };
    let w = window_at(&late, MON_20 + 4 * 60 * MIN).unwrap();
    assert_eq!(w.open, MON_20 + 210 * MIN);
    assert_eq!(w.day(), vn_day(MON_20));
    // Không có lịch.
    let none = RankedRules {
        days: vec![],
        ..rules()
    };
    assert_eq!(status_window(&none, MON_20), None);
}

#[test]
fn recent_closed_sessions_cover_seven_days_oldest_first() {
    let r = rules();
    const DAY: u64 = 24 * 60 * MIN;
    // Thứ Hai 20:44: phiên thứ Hai chưa đóng; phiên đóng trong 7 ngày: thứ Hai 30/11 … thứ Bảy 05/12 (Chủ nhật không có).
    let got = recent_closed(&r, MON_20 + 44 * MIN);
    let opens: Vec<u64> = got.iter().map(|w| w.open).collect();
    let want: Vec<u64> = (1..=6).rev().map(|d| MON_20 - (d + 1) * DAY).collect();
    assert_eq!(opens, want);
    // Đúng lúc đóng: phiên thứ Hai vào, phiên thứ Hai tuần trước (đóng đúng 7 ngày trước) ra.
    let got = recent_closed(&r, MON_20 + 45 * MIN);
    assert_eq!(got.first().map(|w| w.open), Some(MON_20 - 6 * DAY));
    assert_eq!(got.last().map(|w| w.open), Some(MON_20));
    assert_eq!(got.len(), 6);
    assert!(recent_closed(
        &RankedRules {
            days: vec![],
            ..rules()
        },
        MON_20
    )
    .is_empty());
}

#[test]
fn a_session_stays_owed_for_seven_days_after_it_closes() {
    let r = rules();
    const DAY: u64 = 24 * 60 * MIN;
    let w = window_at(&r, MON_20).unwrap();
    assert!(still_owed(w, w.close));
    assert!(still_owed(w, w.close + 7 * DAY - 1));
    assert!(!still_owed(w, w.close + 7 * DAY), "đúng 7 ngày: hết");
}

#[test]
fn elo_with_k_20_rounds() {
    assert_eq!(elo(1000, 1000, true, 20), 10);
    assert_eq!(elo(1000, 1000, false, 20), -10);
    // 1010 thắng 990: kỳ vọng 0,529 → +9; 990 thua: −9.
    assert_eq!(elo(1010, 990, true, 20), 9);
    assert_eq!(elo(990, 1010, false, 20), -9);
    // Người yếu hơn nhiều thắng được nhiều, thua mất ít.
    assert_eq!(elo(1000, 1400, true, 20), 18);
    assert_eq!(elo(1000, 1400, false, 20), -2);
    assert_eq!(
        deltas(20, 1000, 1000, Ending::Normal { a_won: true }),
        (10, -10)
    );
    assert_eq!(
        deltas(20, 1010, 990, Ending::Normal { a_won: false }),
        (-11, 11)
    );
    // Kết thúc sớm: bên ở lại không được điểm, bên bỏ vẫn bị trừ.
    assert_eq!(
        deltas(20, 1010, 990, Ending::Quit { a_quit: true }),
        (-11, 0)
    );
    assert_eq!(
        deltas(20, 1010, 990, Ending::Quit { a_quit: false }),
        (0, -9)
    );
}

#[test]
fn standing_resets_on_new_week_or_bracket_and_keeps_best() {
    let r = rules();
    let mut s = Standing::current(None, &r, 100, From101);
    assert_eq!((s.points, s.best, s.best_at), (1000, 1000, 0));
    assert!(!s.ranked());
    let day = 700;
    s.record(-5, 7, day, 1_000);
    assert_eq!((s.points, s.best, s.best_at), (995, 1000, 1_000));
    s.record(10, 8, day, 2_000);
    assert_eq!((s.points, s.best, s.best_at), (1005, 1005, 2_000));
    s.record(-13, 7, day, 3_000);
    assert_eq!((s.points, s.best), (992, 1005));
    assert_eq!((s.today(day), s.today(day + 1), s.matches_week), (3, 0, 3));
    assert_eq!(s.opponents, [7, 8]);
    s.record(1, 9, day + 1, 4_000);
    assert_eq!((s.matches_day, s.matches_week), (1, 4));
    // Cùng tuần, cùng bậc: giữ; khác tuần: bắt đầu lại; lên bậc: điểm, tuần, đối thủ bắt đầu lại, trận trong ngày đi theo.
    assert_eq!(Standing::current(Some(s.clone()), &r, 100, From101), s);
    assert_eq!(
        Standing::current(Some(s.clone()), &r, 101, From101),
        Standing::fresh(&r, 101, From101)
    );
    assert_eq!(
        Standing::current(Some(s), &r, 100, From151),
        Standing {
            day: day + 1,
            matches_day: 1,
            ..Standing::fresh(&r, 100, From151)
        }
    );
    // Điểm không xuống dưới 0.
    let mut low = Standing::fresh(&r, 1, From30);
    low.points = 3;
    low.record(-10, 1, 1, 1);
    assert_eq!(low.points, 0);
}

fn entry(id: i64, best: u32, best_at: u64, points: u32, bracket: u8, matches: u16) -> Entry {
    Entry {
        id,
        name: format!("n{id}"),
        standing: Standing {
            week: 5,
            bracket: Bracket::from_id(bracket).unwrap(),
            points,
            best,
            best_at,
            day: 0,
            matches_day: 0,
            matches_week: matches,
            opponents: Vec::new(),
        },
    }
}

#[test]
fn board_ranks_by_best_of_week_then_reached_at() {
    let mut old = entry(6, 2000, 1, 2000, 3, 3);
    old.standing.week = 4;
    let entries = vec![
        entry(1, 1005, 50, 983, 3, 13),
        entry(2, 1274, 90, 1270, 3, 20),
        entry(3, 1005, 40, 1005, 3, 2),
        entry(4, 1500, 10, 1500, 2, 5),
        entry(5, 1000, 0, 1000, 3, 0),
        old,
    ];
    let rows = board(&entries, 5, From101, 100);
    let ids: Vec<(u32, i64, u32)> = rows.iter().map(|r| (r.rank, r.id, r.value)).collect();
    assert_eq!(ids, [(1, 2, 1274), (2, 3, 1005), (3, 1, 1005)]);
    assert_eq!(board(&entries, 5, From101, 2).len(), 2);
    assert_eq!(rank_of(&entries, 5, From101, 1), 3);
    assert_eq!(rank_of(&entries, 5, From101, 5), 0);
    assert_eq!(rank_of(&entries, 5, From101, 6), 0);
    // Dòng của mình: hạng theo điểm cao nhất, giá trị là điểm hiện tại (DT5).
    assert_eq!(
        mine(&entries, 5, From101, 1),
        Mine {
            rank: 3,
            value: 983,
            at: 50
        }
    );
    assert_eq!(mine(&entries, 5, From101, 5), Mine::default());
}

fn waiting(id: i64, bracket: u8, points: u32, since: u64) -> Waiting {
    Waiting {
        id,
        bracket: Bracket::from_id(bracket).unwrap(),
        points,
        since,
    }
}

#[test]
fn queue_pairs_the_closest_points_in_a_bracket_and_widens_with_waiting() {
    let r = rules();
    let t = 1_000_000;
    let mut q = Queue::default();
    q.join(waiting(1, 3, 1000, t));
    q.join(waiting(2, 3, 1300, t));
    q.join(waiting(3, 3, 1040, t + 1000));
    q.join(waiting(4, 2, 1000, t));
    // Vào lại khi đang chờ: giữ lúc vào.
    q.join(waiting(1, 3, 1000, t + 5000));
    assert_eq!(q.waiting().len(), 4);
    let p = q.pairs(&r, t + 1000, |_| true);
    assert_eq!(p.len(), 1);
    assert_eq!((p[0].0.id, p[0].1.id), (1, 3));
    assert!(q.contains(2) && q.contains(4) && !q.contains(1));
    // 2 (1300) và 5 (1000) chênh 300: cần chờ (300 − 50) / 10 = 25 giây.
    q.join(waiting(5, 3, 1000, t + 1000));
    assert!(q.pairs(&r, t + 24_000, |_| true).is_empty());
    let p = q.pairs(&r, t + 25_000, |_| true);
    assert_eq!((p[0].0.id, p[0].1.id), (2, 5));
    assert_eq!(allowed_gap(&r, &waiting(9, 1, 0, 0), 10_000_000), r.gap_max);
    // Người không rảnh không được ghép, vẫn đứng trong hàng.
    q.join(waiting(6, 2, 1000, t));
    assert!(q.pairs(&r, t, |w| w.id != 6).is_empty());
    let p = q.pairs(&r, t, |_| true);
    assert_eq!((p[0].0.id, p[0].1.id), (4, 6));
    assert!(!q.leave(5));
    assert!(!q.leave(42));
    q.join(waiting(7, 1, 1000, t));
    assert_eq!(q.clear(), [7]);
}

#[test]
fn closest_pair_goes_first_and_ties_go_to_the_longest_waiter() {
    let r = rules();
    let mut q = Queue::default();
    q.join(waiting(1, 1, 1000, 5_000));
    q.join(waiting(2, 1, 1000, 1_000));
    q.join(waiting(3, 1, 1000, 3_000));
    let p = q.pairs(&r, 6_000, |_| true);
    assert_eq!(p.len(), 1);
    assert_eq!((p[0].0.id, p[0].1.id), (2, 3));
}

#[test]
fn third_missed_turn_forfeits_after_a_warning_at_two() {
    let r = rules();
    assert_eq!(miss(&r, 1), Miss::Nothing);
    assert_eq!(miss(&r, 2), Miss::Warn);
    assert_eq!(miss(&r, 3), Miss::Forfeit);
    let one = RankedRules {
        miss_limit: 1,
        ..rules()
    };
    assert_eq!(miss(&one, 1), Miss::Forfeit);
}

#[test]
fn daily_reward_needs_three_matches_of_that_session_and_is_one_mail() {
    let cat = measured();
    let r = &cat.arena.ranked;
    let mut s = Standing::fresh(r, 1, From101);
    for _ in 0..2 {
        s.record(1, 2, 10, 1);
    }
    assert!(!daily_due(r, &s, 10));
    s.record(1, 2, 10, 1);
    assert!(daily_due(r, &s, 10));
    assert!(!daily_due(r, &s, 11));
    let m = daily_mail(
        &cat,
        From101,
        vn_day(MON_20),
        crate::action::test_translate(),
    )
    .unwrap();
    assert_eq!(m.key.as_deref(), Some(daily_key(vn_day(MON_20)).as_str()));
    assert_eq!(m.xu_khoa, 2000);
    assert_eq!(
        m.items
            .iter()
            .map(|i| (i.item_id, i.qty, i.locked))
            .collect::<Vec<_>>(),
        [(716, 3, true)]
    );
    assert!(m.title.starts_with("arena.ranked_mail_title"));
}

#[test]
fn my_points_text_has_two_forms() {
    let r = rules();
    let s = Status {
        bracket: Some(From101),
        points: 1000,
        ..Status::default()
    };
    assert_eq!(
        points_text(&r, &s),
        RankedNotice::PointsUnranked {
            range: "101-150".into(),
            points: 1000,
            today: 0,
            daily: 3,
            week: 0,
            weekly: 15
        }
    );
    let s = Status {
        rank: 16,
        today: 6,
        week: 13,
        points: 983,
        ..s
    };
    assert!(matches!(
        points_text(&r, &s),
        RankedNotice::Points { rank: 16, .. }
    ));
}

#[test]
fn a_quit_costs_points_but_does_not_count_for_the_quitter() {
    let r = rules();
    let day = vn_day(MON_20);
    let week = week_of(MON_20);
    let (mut a, mut b) = (
        Standing::fresh(&r, week, From30),
        Standing::fresh(&r, week, From30),
    );
    let (da, db) = apply(
        r.k,
        &mut a,
        &mut b,
        [1, 2],
        Ending::Quit { a_quit: true },
        day,
        MON_20,
    );
    assert_eq!((da, db), (-10, 0));
    assert_eq!((a.points, a.matches_day, a.matches_week), (990, 0, 0));
    assert!(a.opponents.is_empty() && !a.ranked());
    assert_eq!(
        (b.points, b.matches_day, b.matches_week, b.opponents.clone()),
        (1000, 1, 1, vec![1])
    );
    // Ba lần bỏ trận không đủ thưởng ngày; bên ở lại thì đủ.
    for _ in 0..2 {
        apply(
            r.k,
            &mut a,
            &mut b,
            [1, 2],
            Ending::Quit { a_quit: true },
            day,
            MON_20,
        );
    }
    assert!(!daily_due(&r, &a, day));
    assert!(daily_due(&r, &b, day));
    // Trận thường: cả hai tính.
    apply(
        r.k,
        &mut a,
        &mut b,
        [1, 2],
        Ending::Normal { a_won: true },
        day,
        MON_20,
    );
    assert_eq!((a.matches_day, b.matches_day), (1, 4));
}

#[test]
fn a_session_over_midnight_keeps_the_week_and_day_of_its_opening() {
    let mut r = rules();
    // Phiên Chủ nhật 23:30, 45 phút: hết lúc 00:15 thứ Hai (tuần mới).
    r.days = vec![7];
    r.start = "23:30".into();
    r.minutes = 45;
    let sun_2330 = SUN_NOON + 11 * 60 * MIN + 30 * MIN;
    let mon_0010 = sun_2330 + 40 * MIN;
    assert_ne!(week_of(sun_2330), week_of(mon_0010));
    let w = window_at(&r, mon_0010).unwrap();
    assert_eq!(w.open, sun_2330);
    assert_eq!(key_time(&r, mon_0010), sun_2330);
    assert_eq!(week_at(&r, mon_0010), week_of(sun_2330));
    assert_eq!(w.day(), vn_day(sun_2330));
    // Ngoài phiên, sau phiên vừa đóng hôm nay: tuần và ngày vẫn của phiên Chủ nhật (một mốc cho cả hai, không hiện số đã đặt
    // lại); hôm sau là tuần mới.
    let mon_0100 = sun_2330 + 90 * MIN;
    assert_eq!(key_time(&r, mon_0100), sun_2330);
    assert_eq!(week_at(&r, mon_0100), week_of(sun_2330));
    assert_eq!(week_at(&r, mon_0100 + 23 * 60 * MIN), week_of(mon_0100));
    // "Hôm nay": trong phiên và sau khi đóng cùng ngày đóng là ngày của phiên Chủ nhật (khớp thư); hôm sau là ngày mới.
    let sun = vn_day(sun_2330);
    assert_eq!(day_at(&r, mon_0010), sun);
    assert_eq!(day_at(&r, mon_0100), sun);
    assert_eq!(day_at(&r, mon_0100 + 23 * 60 * MIN), sun + 2);
    // Phiên thường (20:00–20:45): sau khi đóng vẫn là hôm đó, sáng hôm sau là ngày mới.
    let d = rules();
    assert_eq!(day_at(&d, MON_20 + 50 * MIN), vn_day(MON_20));
    assert_eq!(day_at(&d, MON_20 + 14 * 60 * MIN), vn_day(MON_20) + 1);
}

/// Lên cấp sang bậc mới giữa phiên: 2 trận ở bậc cũ + 1 trận ở bậc mới vẫn đủ 3 trận thưởng ngày [Suy luận, project đặt];
/// điểm và số trận tuần ở bậc mới bắt đầu lại (Luật) [Đo DT1].
#[test]
fn levelling_up_mid_session_keeps_the_daily_count() {
    let r = rules();
    let (week, day) = (week_of(MON_20), vn_day(MON_20));
    let mut old = Standing::fresh(&r, week, From30);
    old.record(10, 7, day, MON_20 + MIN);
    old.record(10, 8, day, MON_20 + 2 * MIN);
    assert!(!daily_due(&r, &old, day));
    let mut new = Standing::current(Some(old), &r, week, From51);
    assert_eq!(
        (new.bracket, new.points, new.matches_week, new.today(day)),
        (From51, 1000, 0, 2)
    );
    assert!(new.opponents.is_empty());
    new.record(-10, 9, day, MON_20 + 3 * MIN);
    assert_eq!((new.points, new.matches_week, new.today(day)), (990, 1, 3));
    assert!(daily_due(&r, &new, day));
}

/// Thứ Bảy 12/12/2026 20:00 giờ Việt Nam.
const SAT_20: u64 = MON_20 + 5 * DAY_MS;

#[test]
fn the_week_closes_after_its_last_session_from_the_schedule() {
    let mut r = rules();
    let at = |t| window_at(&r, t).unwrap();
    assert!(!last_of_week(&r, at(MON_20)));
    assert!(last_of_week(&r, at(SAT_20)), "lịch mặc định: thứ Bảy");
    r.days = vec![1, 3, 5];
    assert!(
        last_of_week(&r, window_at(&r, MON_20 + 4 * DAY_MS).unwrap()),
        "thứ Sáu"
    );
    r.days = vec![7];
    let sun = window_at(&r, SAT_20 + DAY_MS).unwrap();
    assert!(last_of_week(&r, sun), "chỉ Chủ nhật");
    // Phiên Chủ nhật 23:30 vắt qua nửa đêm vẫn là phiên cuối của tuần lúc mở.
    r.start = "23:30".into();
    let late = window_at(&r, SAT_20 + DAY_MS + 210 * MIN).unwrap();
    assert!(last_of_week(&r, late));
    // Tuần hết 00:00 thứ Hai giờ Việt Nam (17:00 Chủ nhật UTC); trả bù được 7 ngày sau đó.
    let week = week_of(MON_20);
    let end = week_end(week);
    assert_eq!(end, MON_20 - 20 * 60 * MIN + 7 * DAY_MS);
    assert_eq!((week_of(end - 1), week_of(end)), (week, week + 1));
    assert!(week_still_owed(week, end + 7 * DAY_MS - 1));
    assert!(!week_still_owed(week, end + 7 * DAY_MS));
}

fn eligible(id: i64, best: u32, best_at: u64, bracket: u8, foes: i64) -> Entry {
    let mut e = entry(id, best, best_at, best, bracket, 15);
    e.standing.opponents = (100..100 + foes).collect();
    e
}

#[test]
fn weekly_winners_need_15_matches_and_5_opponents_and_rank_like_the_board() {
    let r = rules();
    let mut entries = vec![
        eligible(1, 1200, 5, 3, 5),
        eligible(2, 1300, 9, 3, 5),
        eligible(3, 1300, 7, 3, 6), // bằng điểm, đạt trước: đứng trên 2
        eligible(4, 1500, 1, 3, 4), // 4 đối thủ: không được xếp hạng
        entry(5, 1600, 1, 1600, 3, 14),
        eligible(6, 1400, 1, 2, 5), // bậc khác
    ];
    let mut old = eligible(7, 1450, 1, 3, 5);
    old.standing.week = 4;
    entries.push(old);
    let w = weekly_winners(&r, &entries, 5, From101);
    assert_eq!(
        w.iter()
            .map(|w| (w.id, w.rank, w.ranked))
            .collect::<Vec<_>>(),
        [(3, 1, 3), (2, 2, 3), (1, 3, 3)]
    );
    // 3 người được xếp hạng: hạng 1 đủ (3 ≥ 2), hạng 2, 3 nhận Xu khóa.
    assert_eq!(
        w.iter().map(|w| w.xu_locked).collect::<Vec<_>>(),
        [false, true, true]
    );
    // 25 người: top 10, hạng 10 cần 20 người → Xu.
    let many: Vec<Entry> = (1..=25)
        .map(|i| eligible(i, 2000 - i as u32, 1, 4, 5))
        .collect();
    let w = weekly_winners(&r, &many, 5, From151);
    assert_eq!(w.len(), 10);
    assert!(w.iter().all(|w| !w.xu_locked));
    let few: Vec<Entry> = many.into_iter().take(15).collect();
    let w = weekly_winners(&r, &few, 5, From151);
    assert_eq!(
        w.iter()
            .filter(|w| w.xu_locked)
            .map(|w| w.rank)
            .collect::<Vec<_>>(),
        [8, 9, 10],
        "15 người: hạng 8 cần 16"
    );
}

#[test]
fn weekly_mail_pays_the_tier_of_the_rank() {
    let cat = measured();
    let tr = crate::action::test_translate;
    let win = |rank, xu_locked| Winner {
        id: 1,
        rank,
        ranked: 20,
        xu_locked,
    };
    let items = |m: &NewMail| {
        m.items
            .iter()
            .map(|i| (i.item_id, i.qty, i.locked))
            .collect::<Vec<_>>()
    };
    let m = weekly_mail(&cat, From101, 9, &win(1, false), tr()).unwrap();
    assert_eq!(m.key.as_deref(), Some("arena:weekly:9"));
    assert_eq!((m.xu, m.xu_khoa), (80_000, 0));
    assert_eq!(
        items(&m),
        [
            (716, 40, true),
            (9, 3, true),
            (10, 3, true),
            (5, 1, true),
            (723, 1, true)
        ]
    );
    assert!(m.title.starts_with("arena.ranked_weekly_title"));
    let m = weekly_mail(&cat, From30, 9, &win(2, false), tr()).unwrap();
    assert_eq!(m.xu, 25_000);
    assert_eq!(
        items(&m),
        [(716, 30, true), (9, 2, true), (724, 1, true)],
        "30-50 không có Huyết Thạch"
    );
    let m = weekly_mail(&cat, From151, 9, &win(4, true), tr()).unwrap();
    assert_eq!((m.xu, m.xu_khoa), (0, 60_000), "luật 2k: Xu khóa");
    assert!(m.body.starts_with("arena.ranked_weekly_body_locked"));
    assert_eq!(items(&m), [(716, 15, true), (737, 1, true)]);
    let m = weekly_mail(&cat, From51, 9, &win(10, false), tr()).unwrap();
    assert_eq!(
        (m.xu, items(&m)),
        (20_000, vec![(716, 10, true), (737, 1, true)])
    );
    assert!(weekly_mail(&cat, From51, 9, &win(11, false), tr()).is_none());
}

#[test]
fn fame_of_daily_and_weekly_rewards_and_its_mail_line() {
    let mut cat = Catalog::builtin();
    let r = &cat.arena.ranked;
    assert_eq!(daily_fame(r), 10, "+10 danh vọng mỗi ngày [Thưởng]");
    let weekly: Vec<u32> = (1..=11).map(|k| weekly_fame(r, k)).collect();
    assert_eq!(weekly, [100, 60, 40, 30, 30, 20, 20, 20, 20, 20, 0]);
    let tr = crate::action::test_translate;
    let m = daily_mail(&cat, From30, 9, tr()).unwrap();
    let last = m.body.lines().last().unwrap();
    assert!(
        m.body.lines().count() == 2
            && last.starts_with("arena.ranked_fame_added")
            && last.contains("\"10\""),
        "{}",
        m.body
    );
    let w = Winner {
        id: 1,
        rank: 2,
        ranked: 20,
        xu_locked: false,
    };
    let m = weekly_mail(&cat, From51, 9, &w, tr()).unwrap();
    let last = m.body.lines().last().unwrap();
    assert!(
        last.starts_with("arena.ranked_fame_added") && last.contains("\"60\""),
        "{}",
        m.body
    );
    cat.arena.ranked.daily_fame = 0;
    let m = daily_mail(&cat, From30, 9, tr()).unwrap();
    assert!(!m.body.contains("fame_added"), "0 thì không có dòng");
}

#[test]
fn bad_weekly_config_is_reported() {
    let mut cat = Catalog::builtin();
    let r = &mut cat.arena.ranked;
    r.weekly_rewards[1].to = 1;
    r.weekly_rewards[2].xu.pop();
    r.weekly_rewards[3].items[0].push((99_999, 1).into());
    let mut out = Vec::new();
    config::problems(&cat, &mut out);
    assert_eq!(out.len(), 3, "{out:?}");
}
