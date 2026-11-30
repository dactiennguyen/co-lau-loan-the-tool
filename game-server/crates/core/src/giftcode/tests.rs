use super::*;

fn day(d: u32) -> Date {
    Date {
        year: 2026,
        month: 11,
        day: d,
    }
}

#[test]
fn codes_are_matched_without_case_or_outer_spaces() {
    let cat = Catalog::sample();
    assert_eq!(normalize("  tanThu "), "TANTHU");
    assert!(find(&cat, &normalize("tanthu")).is_some());
    assert!(find(&cat, "SAIMA2026").is_none());
}

#[test]
fn a_code_becomes_a_locked_gift_mail_with_a_key_per_code() {
    let cat = Catalog::sample();
    let g = find(&cat, "TANTHU").unwrap();
    let m = redeem(&cat, g, 1, day(29)).unwrap();
    assert_eq!(
        (m.title.as_str(), m.sender.as_str()),
        ("Quà Tân Thủ", crate::mail::SYSTEM)
    );
    assert_eq!((m.xu, m.xu_khoa, m.luong), (0, 5000, 0));
    assert_eq!(m.items.len(), 1);
    assert_eq!(
        (m.items[0].item_id, m.items[0].qty, m.items[0].locked),
        (1, 3, true)
    );
    assert_eq!(m.key.as_deref(), Some("gift:TANTHU"));
}

#[test]
fn expired_and_low_level_codes_are_refused() {
    let cat = Catalog::sample();
    let old = find(&cat, "HETHAN").unwrap();
    assert!(
        redeem(&cat, old, 1, day(28)).is_ok(),
        "ngày cuối vẫn dùng được"
    );
    assert_eq!(redeem(&cat, old, 1, day(29)).unwrap_err(), EXPIRED);
    let lv = find(&cat, "CAP10").unwrap();
    assert_eq!(redeem(&cat, lv, 9, day(29)).unwrap_err(), LOW_LEVEL);
    assert!(redeem(&cat, lv, 10, day(29)).is_ok());
}

#[test]
fn ten_wrong_codes_in_a_row_lock_for_five_minutes() {
    let mut g = Guard::default();
    let t0 = Instant::now();
    let mut t = t0;
    for _ in 0..WRONG_MAX {
        assert_eq!(g.check(t), Ok(()));
        g.record(Outcome::Unknown, t);
        t += GAP;
    }
    // Bị chặn với mọi mã, kể cả mã thật; thử lúc bị chặn không kéo dài thời gian chặn.
    let locked_at = t - GAP;
    assert_eq!(g.check(t), Err(TOO_FAST));
    assert_eq!(g.check(locked_at + Duration::from_secs(190)), Err(TOO_FAST));
    assert_eq!(g.check(locked_at + LOCK), Ok(()));
}

#[test]
fn a_known_code_resets_the_wrong_count_and_codes_need_a_gap() {
    let mut g = Guard::default();
    let mut t = Instant::now();
    for i in 0..WRONG_MAX * 2 {
        assert_eq!(g.check(t), Ok(()), "lần {i}");
        g.record(
            if i % 9 == 8 {
                Outcome::Known
            } else {
                Outcome::Unknown
            },
            t,
        );
        t += GAP;
    }
    assert_eq!(g.check(t), Ok(()));
    assert_eq!(g.check(t + GAP / 2), Err(TOO_FAST));
}

#[test]
fn bad_codes_in_world_data_are_reported() {
    let text = format!(
        "{}\n[[gift_code]]\ncode = \"tan thu\"\ntitle = \"\"\nitems = [[9999, 0]]\nuntil = \"2026-13-01\"\n\n[[gift_code]]\ncode = \"TANTHU\"\ntitle = \"x\"\nxu = 1\n",
        crate::data::SAMPLE
    );
    let err = Catalog::parse(&text).unwrap_err();
    for want in [
        "gift_code tan thu: mã phải là chữ hoa",
        "gift_code tan thu: thiếu tiêu đề thư",
        "gift_code tan thu: until phải là ngày",
        "gift_code tan thu: không có vật phẩm 9999",
        "gift_code tan thu: số lượng vật phẩm 9999 phải lớn hơn 0",
        "gift_code TANTHU: mã bị trùng",
    ] {
        assert!(err.contains(want), "thiếu \"{want}\" trong: {err}");
    }
}
