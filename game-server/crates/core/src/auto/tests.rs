use super::*;
use crate::model::Character;
use crate::welfare::DAY_MS;

/// 02/12/2026 10:00 giờ Việt Nam.
const T: u64 = 1_796_180_400_000;
const MIN: u64 = 60_000;

fn rules(free_minutes: u32) -> AutoRules {
    AutoRules {
        level: 10,
        free_minutes,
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
    assert_eq!(next_check(&r, &a, T, T + MIN), T + 60 * MIN);
    // 23:50: 0:00 tới trước khi hết giờ.
    let late = crate::welfare::next_reset(T) - 10 * MIN;
    assert_eq!(next_check(&r, &a, late, late), late + 10 * MIN);
}

#[test]
fn start_is_checked_in_the_client_order_mobs_level_map_time() {
    let c = cat(60);
    let p = player(10);
    assert_eq!(check_start(&c, &p, 2, &[1], T), Ok(()));
    assert_eq!(
        check_start(&c, &p, 2, &[], T),
        Err((NO_MOBS, PICK_MOBS.into()))
    );
    assert_eq!(
        check_start(&c, &player(9), 2, &[1], T),
        Err((LOW_LEVEL, "Đạt cấp 10 để dùng tự động.".into()))
    );
    assert_eq!(
        check_start(&c, &p, 2, &[999], T),
        Err((BAD_MOB, NOT_HERE.into()))
    );
    assert_eq!(
        check_start(&c, &p, 3, &[1], T),
        Err((BAD_MOB, NOT_HERE.into()))
    );
    let none = cat(0);
    assert_eq!(
        check_start(&none, &p, 2, &[1], T),
        Err((NO_TIME, OUT_OF_TIME.into()))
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
    };
    let p = c.problems();
    assert!(p.iter().any(|s| s.contains("auto: level")), "{p:?}");
    assert!(p.iter().any(|s| s.contains("auto: free_minutes")), "{p:?}");
}
