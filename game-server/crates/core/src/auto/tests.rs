use super::*;
use crate::luyen_nguc::LuyenNgucError;
use crate::model::Character;
use crate::welfare::DAY_MS;

/// 02/12/2026 10:00 giờ Việt Nam.
const T: u64 = 1_796_180_400_000;
const MIN: u64 = 60_000;

fn rules(free_minutes: u32) -> AutoRules {
    AutoRules {
        level: 10,
        free_minutes,
        unlimited: false,
    }
}

fn cat(free_minutes: u32) -> Catalog {
    let mut cat = Catalog::sample();
    cat.auto = rules(free_minutes);
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

fn player(level: u16) -> Player {
    Player {
        character: Character {
            id: 7,
            name: "auto".into(),
            level,
            map: 2,
            ..Character::default()
        },
        ..Player::default()
    }
}

#[test]
fn time_left_is_free_left_today_plus_charm_time() {
    let r = rules(60);
    let mut a = AutoTime::default();
    assert_eq!(left(&r, &a, T), 60 * MIN);
    add_minutes(&mut a, 60);
    assert_eq!(left(&r, &a, T), 120 * MIN);
    a.day = Some(day_of(T));
    a.free_used_ms = 45 * MIN;
    assert_eq!(left(&r, &a, T), 75 * MIN);
    // Hôm sau: miễn phí về 0, giờ của Bùa còn nguyên.
    assert_eq!(free_used(&a, T + DAY_MS), 0);
    assert_eq!(left(&r, &a, T + DAY_MS), 120 * MIN);
}

#[test]
fn charge_spends_free_time_first_then_charm_time() {
    let r = rules(30);
    let mut a = AutoTime {
        bought_ms: 60 * MIN,
        ..AutoTime::default()
    };
    charge(&r, &mut a, T, T + 20 * MIN);
    assert_eq!((a.free_used_ms, a.bought_ms), (20 * MIN, 60 * MIN));
    charge(&r, &mut a, T + 20 * MIN, T + 50 * MIN);
    assert_eq!((a.free_used_ms, a.bought_ms), (30 * MIN, 40 * MIN));
    // Hết cả hai thì về 0, không âm.
    charge(&r, &mut a, T + 50 * MIN, T + 200 * MIN);
    assert_eq!((a.free_used_ms, a.bought_ms), (30 * MIN, 0));
    assert_eq!(left(&r, &a, T + 200 * MIN), 0);
}

#[test]
fn a_run_across_midnight_is_charged_to_each_day() {
    let r = rules(60);
    let midnight = crate::welfare::next_reset(T);
    let old = AutoTime {
        bought_ms: 120 * MIN,
        day: Some(day_of(T)),
        free_used_ms: 60 * MIN,
    };
    // 23:00 → 0:00 (router chốt lúc 0:00): cả giờ thuộc ngày cũ, ngày cũ hết miễn phí nên trừ Bùa.
    let mut a = old;
    charge(&r, &mut a, midnight - 60 * MIN, midnight);
    assert_eq!(a.bought_ms, 60 * MIN);
    assert_eq!(free_used(&a, midnight), 0);
    assert_eq!(left(&r, &a, midnight), 120 * MIN);
    // 23:00 → 0:30 chốt một lần: 60 phút Bùa của ngày cũ, 30 phút miễn phí của ngày mới.
    let mut a = old;
    charge(&r, &mut a, midnight - 60 * MIN, midnight + 30 * MIN);
    assert_eq!(
        (a.day, a.free_used_ms, a.bought_ms),
        (Some(day_of(midnight)), 30 * MIN, 60 * MIN)
    );
    // Đoạn dài hơn một ngày (không xảy ra) vẫn trừ đúng từng ngày.
    let mut a = old;
    charge(
        &r,
        &mut a,
        midnight - 60 * MIN,
        midnight + DAY_MS + 10 * MIN,
    );
    assert_eq!(
        (a.day, a.free_used_ms, a.bought_ms),
        (Some(day_of(midnight + DAY_MS)), 10 * MIN, 0)
    );
}

#[test]
fn status_counts_the_unsettled_run_without_changing_the_account() {
    let r = rules(60);
    let a = AutoTime::default();
    let st = status(&r, &a, Some(T), T + 10 * MIN);
    assert_eq!(
        st,
        Status {
            running: true,
            left_ms: 50 * MIN,
            free_used_ms: 10 * MIN,
            free_max_ms: 60 * MIN,
            level: 10,
        }
    );
    assert_eq!(a, AutoTime::default());
    assert!(!status(&r, &a, None, T).running);
}

#[test]
fn next_check_is_when_time_runs_out_or_midnight() {
    let r = rules(60);
    let a = AutoTime::default();
    assert_eq!(next_check(&r, &a, T, T + MIN), Some(T + 60 * MIN));
    // 23:50: 0:00 tới trước khi hết giờ.
    let late = crate::welfare::next_reset(T) - 10 * MIN;
    assert_eq!(next_check(&r, &a, late, late), Some(late + 10 * MIN));
    // Thức dậy đúng 0:00 (hay trễ hơn): đã tới hạn chốt.
    assert_eq!(
        next_check(&r, &a, late, late + 10 * MIN),
        Some(late + 10 * MIN)
    );
    assert!(next_check(&r, &a, late, late + 12 * MIN).unwrap() <= late + 12 * MIN);
}

#[test]
fn unlimited_never_runs_out_and_keeps_charm_time() {
    let r = AutoRules {
        unlimited: true,
        ..rules(0)
    };
    let mut a = AutoTime::default();
    add_minutes(&mut a, 60);
    assert_eq!(left(&r, &a, T), UNLIMITED_LEFT_MS);
    assert_eq!(next_check(&r, &a, T, T + MIN), None, "không cần thức dậy");
    charge(&r, &mut a, T, T + 3 * DAY_MS);
    assert_eq!(a.bought_ms, 60 * MIN, "giờ của Bùa để dành");
    assert_eq!(a.free_used_ms, 0);
    let st = status(&r, &a, Some(T), T + DAY_MS);
    assert!(st.running);
    assert_eq!(st.left_ms, UNLIMITED_LEFT_MS);
    // Cấp vẫn xét; không bao giờ hết giờ.
    let mut c = cat(0);
    c.auto.unlimited = true;
    assert!(check_start(&c, &player(10), 2, &[1], T).is_ok());
    assert_eq!(
        check_start(&c, &player(9), 2, &[1], T).unwrap_err().0,
        LOW_LEVEL
    );
    // Tắt lại thì giờ của Bùa còn nguyên.
    assert_eq!(left(&rules(0), &a, T), 60 * MIN);
}

#[test]
fn start_is_checked_in_the_client_order_mobs_level_map_time() {
    let c = cat(60);
    let p = player(10);
    assert_eq!(check_start(&c, &p, 2, &[1], T), Ok(()));
    assert_eq!(
        check_start(&c, &p, 2, &[], T),
        Err((NO_MOBS, GameError::from(AutoError::PickMobs)))
    );
    assert_eq!(
        check_start(&c, &player(9), 2, &[1], T),
        Err((
            LOW_LEVEL,
            GameError::from(AutoError::LowLevel { level: 10 })
        ))
    );
    assert_eq!(
        check_start(&c, &p, 2, &[999], T),
        Err((BAD_MOB, GameError::from(AutoError::NotHere)))
    );
    assert_eq!(
        check_start(&c, &p, 3, &[1], T),
        Err((BAD_MOB, GameError::from(AutoError::NotHere)))
    );
    // Bản đồ 2 làm tầng Luyện Ngục 1: thiếu nhẫn thì không chạy (mọi lần thách đấu đều bị chặn).
    let mut ln = c.clone();
    ln.luyen_nguc.floors = vec![(2, 1)];
    assert_eq!(
        check_start(&ln, &p, 2, &[1], T),
        Err((
            NO_RING,
            GameError::from(LuyenNgucError::NeedRing { floor: 1 })
        ))
    );
    let none = cat(0);
    assert_eq!(
        check_start(&none, &p, 2, &[1], T),
        Err((NO_TIME, GameError::from(AutoError::OutOfTime)))
    );
    let mut rich = player(10);
    add_minutes(&mut rich.welfare.auto, 60);
    assert_eq!(check_start(&none, &rich, 2, &[1], T), Ok(()));
}

#[test]
fn clock_text_is_unpadded_hours_and_floored_seconds() {
    assert_eq!(clock_text(3_723_000), "1:02:03");
    assert_eq!(clock_text(999), "0:00:00");
    assert_eq!(clock_text(36_000_000), "10:00:00");
    assert_eq!(clock_text(360_000_000), "100:00:00");
}

#[test]
fn rules_out_of_range_are_problems() {
    let mut c = Catalog::sample();
    c.auto = AutoRules {
        level: 0,
        free_minutes: 24 * 60 + 1,
        unlimited: false,
    };
    let p = c.problems();
    assert!(p.iter().any(|s| s.contains("auto: level")), "{p:?}");
    assert!(p.iter().any(|s| s.contains("auto: free_minutes")), "{p:?}");
}
