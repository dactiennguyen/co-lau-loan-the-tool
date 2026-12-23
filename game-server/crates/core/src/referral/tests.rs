use super::*;
use crate::data::Catalog;

const DAY: u64 = DAY_MS;

fn on() -> ReferralRules {
    ReferralRules {
        enabled: true,
        percent: 10,
        ..ReferralRules::default()
    }
}

#[test]
fn a_code_is_six_capital_letters() {
    let mut n = 0;
    let codes: Vec<String> = (0..50)
        .map(|_| {
            new_code(|| {
                n += 1;
                n * 7
            })
        })
        .collect();
    for c in &codes {
        assert_eq!(parse_code(c).as_ref(), Ok(c));
        assert!(!c.contains(['A', 'D', 'E', 'I', 'O', 'U', 'W', 'Y']), "{c}");
    }
    assert_eq!(parse_code(" ktr mqb "), Ok("KTRMQB".into()));
    for bad in [
        "",
        "   ",
        "KTRMQ",
        "KTRMQBC",
        "100000051",
        "KTRMQ1",
        "KTRMQÁ",
        "KTR-MQB",
    ] {
        assert_eq!(parse_code(bad), Err(ReferralError::BadCode), "{bad}");
    }
}

#[test]
fn only_new_accounts_enter_once() {
    let r = on();
    let born = 10 * DAY;
    assert_eq!(can_enter(&r, false, born, born + 7 * DAY), Ok(()));
    assert_eq!(
        can_enter(&r, false, born, born + 7 * DAY + 1),
        Err(ReferralError::TooLate { days: 7 })
    );
    assert_eq!(can_enter(&r, true, born, born), Err(ReferralError::Already));
    let any = ReferralRules { entry_days: 0, ..r };
    assert_eq!(can_enter(&any, false, 0, u64::MAX), Ok(()));
    let off = ReferralRules {
        enabled: false,
        ..r
    };
    assert_eq!(can_enter(&off, false, born, born), Err(ReferralError::Off));
}

#[test]
fn donations_count_after_entering_and_inside_the_window() {
    let r = on();
    assert!(!counts(&r, 100, 99));
    assert!(counts(&r, 100, 100));
    assert!(counts(&r, 100, u64::MAX));
    let month = ReferralRules { days: 30, ..r };
    assert!(counts(&month, 100, 100 + 30 * DAY - 1));
    assert!(!counts(&month, 100, 100 + 30 * DAY));
    let off = ReferralRules {
        enabled: false,
        ..r
    };
    assert!(!counts(&off, 100, 100));
}

#[test]
fn days_left_round_up_and_end() {
    let month = ReferralRules { days: 30, ..on() };
    assert_eq!(days_left(&month, 100, 100), 30);
    assert_eq!(days_left(&month, 100, 100 + 29 * DAY), 1);
    assert_eq!(days_left(&month, 100, 99 + 30 * DAY), 1);
    assert_eq!(days_left(&month, 100, 100 + 30 * DAY), 0);
    assert_eq!(days_left(&on(), 100, 100), 0, "mãi mãi");
}

fn paid(kim: u64) -> Paid {
    Paid {
        kim,
        ..Paid::default()
    }
}

#[test]
fn rewards_keep_the_rest_for_the_next_time() {
    let r = ReferralRules { percent: 5, ..on() };
    let first = reward(&r, 10, paid(0));
    assert_eq!((first.inviter, first.invitee), (0, 0));
    assert_eq!((first.inviter_rest, first.invitee_rest), (50, 50));
    // Mười lần 10 Kim gốc được đúng 5 % của 100.
    let (mut sum, mut before) = (0, paid(0));
    for _ in 0..10 {
        let x = reward(&r, 10, before);
        sum += x.inviter;
        before = Paid {
            kim: sum,
            inviter_rest: x.inviter_rest,
            invitee_rest: x.invitee_rest,
        };
    }
    assert_eq!((sum, before.inviter_rest), (5, 0));
}

#[test]
fn rewards_stop_at_the_cap() {
    let r = on();
    let both = |x: Reward| (x.inviter, x.invitee);
    assert_eq!(both(reward(&r, 105, paid(0))), (10, 5));
    let capped = ReferralRules { cap: 25, ..r };
    assert_eq!(reward(&capped, 100, paid(0)).inviter, 10);
    assert_eq!(reward(&capped, 100, paid(20)).inviter, 5);
    // Tới mức tối đa thì người nhập mã vẫn nhận phần của mình.
    assert_eq!(both(reward(&capped, 100, paid(25))), (0, 5));
    assert_eq!(reward(&capped, 100, paid(99)).inviter, 0);
    let all = ReferralRules { percent: 100, ..r };
    assert_eq!(reward(&all, u64::MAX, paid(0)).inviter, KIM_MAX);
}

#[test]
fn bad_rules_are_reported() {
    let problems_of = |r: ReferralRules| {
        let mut cat = Catalog::sample();
        cat.referral = r;
        let mut out = Vec::new();
        problems(&cat, &mut out);
        out
    };
    assert!(problems_of(ReferralRules::default()).is_empty());
    assert!(problems_of(on()).is_empty());
    let bad = problems_of(ReferralRules {
        percent: 101,
        invitee_percent: 101,
        days: DAYS_MAX + 1,
        entry_days: DAYS_MAX + 1,
        cap: CAP_MAX + 1,
        ..on()
    });
    assert_eq!(bad.len(), 5, "{bad:?}");
    let none = ReferralRules {
        percent: 0,
        invitee_percent: 0,
        ..on()
    };
    assert_eq!(problems_of(none).len(), 1);
}
