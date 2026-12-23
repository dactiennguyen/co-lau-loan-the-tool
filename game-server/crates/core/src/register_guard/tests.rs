use std::net::IpAddr;

use super::image::{width, HEIGHT};
use super::*;

fn ip(s: &str) -> IpAddr {
    s.parse().unwrap()
}

#[test]
fn defaults_are_off_and_valid() {
    let r = GuardRules::default();
    assert!(!r.captcha_game && !r.captcha_web);
    assert_eq!(r.check(), Ok(()));
    assert!(!r.captcha_needed(Channel::Game, SignupCounts::default()));
    assert_eq!((r.per_ip_hour, r.per_subnet_hour, r.total_hour), (0, 0, 0));
    assert_eq!(
        r.limited(SignupCounts {
            ip: 99,
            subnet: 99,
            total: 99
        }),
        None
    );
    // Bảng cũ trong database thiếu ô mới vẫn đọc được (mặc định của ô đó).
    let old: GuardRules = serde_json::from_str(r#"{"captchaGame":true}"#).unwrap();
    assert!(old.captcha_game && old.per_ip_hour == 0);
}

#[test]
fn check_reports_first_bad_field() {
    let r = GuardRules {
        captcha_length: 3,
        ..GuardRules::default()
    };
    assert_eq!(
        r.check(),
        Err(GuardError::OutOfRange {
            field: "captchaLength".into(),
            min: 4,
            max: 8
        })
    );
}

#[test]
fn captcha_needed_by_channel_and_mode() {
    let r = GuardRules {
        captcha_game: true,
        ..GuardRules::default()
    };
    let none = SignupCounts::default();
    assert!(r.captcha_needed(Channel::Game, none));
    assert!(!r.captcha_needed(Channel::Web, none));
    let r = GuardRules {
        captcha_when: CaptchaWhen::Suspicious,
        suspicious_after: 2,
        ..r
    };
    let one = SignupCounts { subnet: 1, ..none };
    let two = SignupCounts { subnet: 2, ..none };
    assert!(!r.captcha_needed(Channel::Game, one));
    assert!(r.captcha_needed(Channel::Game, two));
}

#[test]
fn limits_count_before_this_signup() {
    let r = GuardRules {
        per_ip_hour: 3,
        per_subnet_hour: 6,
        total_hour: 10,
        ..GuardRules::default()
    };
    let c = |ip, subnet, total| SignupCounts { ip, subnet, total };
    assert_eq!(r.limited(c(2, 5, 9)), None);
    assert_eq!(r.limited(c(3, 3, 3)), Some(GuardError::IpLimited));
    assert_eq!(r.limited(c(0, 6, 6)), Some(GuardError::IpLimited));
    assert_eq!(r.limited(c(0, 0, 10)), Some(GuardError::TotalLimited));
    let open = GuardRules {
        per_ip_hour: 0,
        per_subnet_hour: 0,
        total_hour: 0,
        ..r
    };
    assert_eq!(open.limited(c(999, 999, 999)), None);
}

#[test]
fn subnet_keys() {
    assert_eq!(subnet_key(ip("14.251.3.77")), "14.251.3");
    assert_eq!(subnet_key(ip("::ffff:14.251.3.77")), "14.251.3");
    assert_eq!(subnet_key(ip("2001:db8:12:3::1")), "2001:db8:12");
}

#[test]
fn answers_use_alphabet_and_normalize() {
    let mut rng = Rng::new(7);
    for _ in 0..50 {
        let a = new_answer(&mut rng, 6);
        assert_eq!(a.len(), 6);
        assert!(a.bytes().all(|b| ALPHABET.contains(&b)));
    }
    assert_eq!(normalize_answer(" ab c7 "), "ABC7");
    for bad in [b'0', b'O', b'1', b'I', b'L'] {
        assert!(!ALPHABET.contains(&bad));
    }
}

#[test]
fn render_draws_every_glyph_and_encodes_png() {
    let mut rng = Rng::new(42);
    for c in ALPHABET {
        let text = (*c as char).to_string();
        let canvas = render(&text, &mut rng);
        assert_eq!((canvas.width, canvas.height), (width(1), HEIGHT));
        // Có điểm đậm (chữ) trên nền sáng.
        let dark = canvas
            .rgb
            .chunks(3)
            .filter(|p| p.iter().map(|&v| u32::from(v)).sum::<u32>() < 300)
            .count();
        assert!(dark > 60, "{text}: {dark}");
    }
    let canvas = render("AB3K9", &mut rng);
    assert_eq!(canvas.rgb.len(), canvas.width * canvas.height * 3);
    let png = encode_png(&canvas);
    assert_eq!(&png[..8], b"\x89PNG\r\n\x1a\n");
    assert!(png.len() < 40_000, "{}", png.len());
    // Ghi ảnh mẫu để xem bằng mắt: CAPTCHA_SAMPLE_DIR=thư_mục cargo test -p game-core register_guard
    if let Ok(dir) = std::env::var("CAPTCHA_SAMPLE_DIR") {
        for (i, seed) in [1u64, 2, 3, 4, 5, 6].iter().enumerate() {
            let mut rng = Rng::new(*seed);
            let answer = new_answer(&mut rng, 5);
            let png = encode_png(&render(&answer, &mut rng));
            std::fs::write(format!("{dir}/captcha-{i}-{answer}.png"), png).unwrap();
        }
    }
}

#[test]
fn ipv6_is_counted_per_64_and_ipv4_per_address() {
    let a: IpAddr = "2001:db8:1:2:aaaa::1".parse().unwrap();
    let b: IpAddr = "2001:db8:1:2:bbbb::9".parse().unwrap();
    assert_eq!(ip_key(a), ip_key(b));
    assert_eq!(ip_key(a).to_string(), "2001:db8:1:2::");
    let v4: IpAddr = "14.251.3.7".parse().unwrap();
    assert_eq!(ip_key(v4), v4);
    let mapped: IpAddr = "::ffff:14.251.3.7".parse().unwrap();
    assert_eq!(ip_key(mapped), v4);
}

#[test]
fn counts_are_needed_only_when_a_limit_or_suspicious_captcha_is_on() {
    let off = GuardRules::default();
    assert!(!off.counts_needed(Channel::Game));
    let always = GuardRules {
        captcha_game: true,
        ..GuardRules::default()
    };
    assert!(!always.counts_needed(Channel::Game));
    let suspicious = GuardRules {
        captcha_when: CaptchaWhen::Suspicious,
        ..always.clone()
    };
    assert!(suspicious.counts_needed(Channel::Game));
    assert!(!suspicious.counts_needed(Channel::Web));
    let limited = GuardRules {
        total_hour: 50,
        ..GuardRules::default()
    };
    assert!(limited.counts_needed(Channel::Web));
}

#[test]
fn saved_rules_with_unknown_fields_still_load() {
    let r: GuardRules = serde_json::from_str(r#"{"captchaGame":true,"later":1}"#).unwrap();
    assert!(r.captcha_game);
}

#[test]
fn login_captcha_is_off_by_default_and_old_rows_load_without_it() {
    let off = GuardRules::default();
    assert!(!off.login_captcha_on(Channel::Game) && !off.login_captcha_on(Channel::Web));
    assert!(!off.login_captcha_needed(Channel::Game, true));
    // Dòng lưu từ trước 23/12 (chưa có ô đăng nhập): vẫn đọc được, đăng nhập không hỏi mã.
    let old: GuardRules = serde_json::from_str(
        r#"{"captchaGame":true,"captchaWeb":true,"captchaWhen":"always","suspiciousAfter":1,
            "captchaLength":5,"captchaSecs":120,"perIpHour":0,"perSubnetHour":0,"totalHour":0}"#,
    )
    .unwrap();
    assert!(old.captcha_game && !old.captcha_login_game && !old.captcha_login_web);
    assert_eq!(
        (old.login_when, old.login_fails_after),
        (LoginWhen::AfterFails, 3)
    );
}

#[test]
fn login_captcha_asks_always_or_only_after_enough_fails() {
    let after_fails = GuardRules {
        captcha_login_game: true,
        ..GuardRules::default()
    };
    assert!(after_fails.login_captcha_on(Channel::Game));
    assert!(!after_fails.login_captcha_on(Channel::Web));
    assert!(!after_fails.login_captcha_needed(Channel::Game, false));
    assert!(after_fails.login_captcha_needed(Channel::Game, true));
    assert!(!after_fails.login_captcha_needed(Channel::Web, true));
    let always = GuardRules {
        captcha_login_web: true,
        login_when: LoginWhen::Always,
        ..after_fails
    };
    assert!(always.login_captcha_needed(Channel::Game, false));
    assert!(always.login_captcha_needed(Channel::Web, false));
    // Bật mã đăng nhập không bật mã đăng ký.
    assert!(
        !always.captcha_on(Channel::Game)
            && !always.captcha_needed(Channel::Web, SignupCounts::default())
    );
}

#[test]
fn login_fails_after_is_checked() {
    for (n, ok) in [(0, false), (1, true), (50, true), (51, false)] {
        let r = GuardRules {
            login_fails_after: n,
            ..GuardRules::default()
        };
        assert_eq!(r.check().is_ok(), ok, "{n}");
    }
}

#[test]
fn the_login_lock_is_on_by_default_and_old_rows_get_the_default_numbers() {
    let d = GuardRules::default();
    assert_eq!(
        (
            d.login_ip_fails,
            d.login_account_fails,
            d.login_lock_minutes
        ),
        (30, 10, 15)
    );
    assert_eq!(d.login_lock_ms(), 15 * MINUTE_MS);
    // Dòng lưu từ trước khi có chặn dò mật khẩu: đọc ra số mặc định, nên giới hạn chạy ngay.
    let old: GuardRules = serde_json::from_str(
        r#"{"captchaLoginGame":true,"loginWhen":"always","loginFailsAfter":5}"#,
    )
    .unwrap();
    assert_eq!(
        (
            old.login_ip_fails,
            old.login_account_fails,
            old.login_lock_minutes
        ),
        (30, 10, 15)
    );
    // Vé đăng nhập: cấp khi captcha đăng nhập trong game bật hay có giới hạn theo tài khoản, theo IP (vé qua được cả hai).
    assert!(d.login_tickets_on());
    let no_limit = GuardRules {
        login_account_fails: 0,
        login_ip_fails: 0,
        ..GuardRules::default()
    };
    assert!(!no_limit.login_tickets_on());
    for on in [
        GuardRules {
            captcha_login_game: true,
            ..no_limit.clone()
        },
        GuardRules {
            login_account_fails: 1,
            ..no_limit.clone()
        },
        GuardRules {
            login_ip_fails: 1,
            ..no_limit.clone()
        },
    ] {
        assert!(on.login_tickets_on(), "{on:?}");
    }
    assert!(!GuardRules {
        captcha_login_web: true,
        ..no_limit
    }
    .login_tickets_on());
}

#[test]
fn login_lock_numbers_are_checked() {
    let field = |r: GuardRules| match r.check() {
        Err(GuardError::OutOfRange { field, .. }) => field,
        other => panic!("{other:?}"),
    };
    let d = GuardRules::default;
    for n in [0, 1, 1000] {
        let r = GuardRules {
            login_ip_fails: n,
            login_account_fails: n,
            ..d()
        };
        assert_eq!(r.check(), Ok(()), "{n}");
    }
    assert_eq!(
        field(GuardRules {
            login_ip_fails: 1001,
            ..d()
        }),
        "loginIpFails"
    );
    assert_eq!(
        field(GuardRules {
            login_account_fails: 1001,
            ..d()
        }),
        "loginAccountFails"
    );
    for (n, ok) in [(0, false), (1, true), (1440, true), (1441, false)] {
        let r = GuardRules {
            login_lock_minutes: n,
            ..d()
        };
        assert_eq!(r.check().is_ok(), ok, "{n}");
    }
}

#[test]
fn a_fail_window_blocks_at_the_limit_until_the_oldest_fail_leaves() {
    const WINDOW: u64 = 15 * MINUTE_MS;
    let mut w = FailWindow::default();
    assert_eq!(w.wait_ms(&"a", 3, WINDOW, 0), 0);
    w.add("a", WINDOW, 0);
    w.add("a", WINDOW, 60_000);
    assert_eq!(w.wait_ms(&"a", 3, WINDOW, 60_000), 0);
    w.add("a", WINDOW, 120_000);
    // Đủ 3 lần: chờ tới khi lần đầu (phút 0) ra khỏi khoảng.
    assert_eq!(w.wait_ms(&"a", 3, WINDOW, 120_000), WINDOW - 120_000);
    assert_eq!(w.wait_ms(&"a", 3, WINDOW, WINDOW - 1), 1);
    assert_eq!(w.wait_ms(&"a", 3, WINDOW, WINDOW), 0);
    // Khoá khác không bị ảnh hưởng; 0 là không giới hạn.
    assert_eq!(w.wait_ms(&"b", 3, WINDOW, 120_000), 0);
    assert_eq!(w.wait_ms(&"a", 0, WINDOW, 120_000), 0);
    // Quản trị viên hạ mức xuống 1: chờ tới khi lần sai gần nhất ra khỏi khoảng. Rút khoảng: lần sai cũ không tính nữa.
    assert_eq!(w.wait_ms(&"a", 1, WINDOW, 120_000), WINDOW);
    assert_eq!(w.wait_ms(&"a", 3, 60_000, 120_000), 0);
    assert_eq!(w.wait_ms(&"a", 2, 60_001, 120_000), 1);
}

#[test]
fn a_fail_window_keeps_a_bounded_number_of_fails_and_keys() {
    const WINDOW: u64 = MINUTE_MS;
    let mut w = FailWindow::default();
    for at in 0..(fails::FAILS_PER_KEY_MAX as u64 + 50) {
        w.add(0usize, WINDOW, at);
    }
    // Vẫn chặn ở mức cao nhất đặt được, dù chỉ giữ chừng đó lần sai gần nhất.
    assert!(w.wait_ms(&0, fails::FAILS_PER_KEY_MAX as u32, WINDOW, 2_000) > 0);
    assert_eq!(w.len(), 1);

    let mut w = FailWindow::default();
    for key in 0..fails::FAIL_KEYS_MAX {
        w.add(key, WINDOW, 0);
    }
    assert_eq!(w.len(), fails::FAIL_KEYS_MAX);
    // Đầy, các khoá còn trong khoảng: khoá mới không được ghi (không chặn được ai), khoá cũ vẫn đếm.
    w.add(usize::MAX, WINDOW, 1);
    assert_eq!(w.len(), fails::FAIL_KEYS_MAX);
    assert_eq!(w.wait_ms(&usize::MAX, 1, WINDOW, 1), 0);
    w.add(7, WINDOW, 1);
    assert!(w.wait_ms(&7, 2, WINDOW, 1) > 0);
    // Hết khoảng: dọn hết khoá cũ, khoá mới vào được.
    w.add(usize::MAX, WINDOW, WINDOW + 1);
    assert_eq!(w.len(), 1);
    assert!(!w.is_empty());
}
