use std::net::IpAddr;

use super::*;

#[test]
fn defaults_are_off_and_valid() {
    let r = VerifyRules::default();
    assert!(!r.enabled);
    assert_eq!(r.check(), Ok(()));
    // Bản lưu thiếu ô (thêm ô mới sau này) vẫn đọc được.
    let old: VerifyRules = serde_json::from_str(r#"{"enabled":true}"#).unwrap();
    assert_eq!(old, VerifyRules { enabled: true, ..r });
}

#[test]
fn numbers_out_of_range_are_named() {
    let r = VerifyRules {
        wrong_max: 0,
        ..VerifyRules::default()
    };
    assert_eq!(
        r.check(),
        Err(VerifyError::OutOfRange {
            field: "wrongMax".into(),
            min: 3,
            max: 10
        })
    );
    let r = VerifyRules {
        accounts_per_gmail: 0,
        sends_per_ip_hour: 0,
        ..VerifyRules::default()
    };
    assert_eq!(r.check(), Ok(()), "0 là không giới hạn");
}

#[test]
fn only_plain_gmail_is_accepted() {
    assert_eq!(
        check_gmail(" NguyenVan.An@Gmail.com "),
        Ok("nguyenvan.an@gmail.com".into())
    );
    for bad in [
        "",
        "nguyenvanan@yahoo.com",
        "nguyenvanan+1@gmail.com",
        "nguyenvanan@gmail.com.vn",
        "nguyenvanan@googlemail.com",
    ] {
        assert!(check_gmail(bad).is_err(), "{bad}");
    }
}

#[test]
fn one_mailbox_has_one_key() {
    for same in [
        "nguyenvanan@gmail.com",
        "nguyen.van.an@gmail.com",
        "NguyenVanAn+1@gmail.com",
        "n.guyenvanan+game.2@gmail.com",
    ] {
        assert_eq!(gmail_key(same), "nguyenvanan@gmail.com", "{same}");
    }
    assert_ne!(
        gmail_key("nguyenvanan@gmail.com"),
        gmail_key("nguyenvanan1@gmail.com")
    );
}

#[test]
fn each_key_has_an_hourly_quota_and_asking_costs_nothing() {
    let a: IpAddr = "203.0.113.1".parse().unwrap();
    let b: IpAddr = "203.0.113.2".parse().unwrap();
    let mut s = HourlySends::default();
    s.add(a, 0);
    assert_eq!(s.wait(&a, 2, 1), 0);
    s.add(a, 60_000);
    for _ in 0..5 {
        assert_eq!(s.wait(&a, 2, 120_000), 58 * 60);
    }
    assert_eq!(s.wait(&a, 1, 120_000), 59 * 60, "admin hạ mức");
    assert_eq!(s.wait(&b, 2, 120_000), 0);
    assert_eq!(s.wait(&a, 2, HOUR_MS), 0);
    assert_eq!(s.wait(&a, 0, 120_000), 0, "0 là không giới hạn");
}

#[test]
fn a_full_table_keeps_live_keys_and_refuses_new_ones() {
    let mut s = HourlySends::default();
    for i in 0..KEYS_MAX {
        s.add(i, 0);
    }
    assert!(s.room(&0, 1) && !s.room(&KEYS_MAX, 1));
    assert!(s.room(&KEYS_MAX, HOUR_MS));
}

#[test]
fn changing_gmail_waits_a_day_after_the_last_verification() {
    let at = 1_000 * HOUR_MS;
    assert_eq!(change_wait_hours(None, at), 0);
    assert_eq!(change_wait_hours(Some(at), at), 24);
    assert_eq!(change_wait_hours(Some(at), at + 1), 24);
    assert_eq!(change_wait_hours(Some(at), at + 23 * HOUR_MS + 1), 1);
    assert_eq!(change_wait_hours(Some(at), at + CHANGE_EVERY_MS), 0);
    assert_eq!(change_wait_hours(Some(at), at + 30 * HOUR_MS), 0);
}
