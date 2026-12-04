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
    let m = redeem(&cat, g, 7, 1, day(29), crate::action::test_translate()).unwrap();
    assert_eq!(
        (m.title.as_str(), m.sender.as_str()),
        ("Quà Tân Thủ", "mail.sender []")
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
        redeem(&cat, old, 7, 1, day(28), crate::action::test_translate()).is_ok(),
        "ngày cuối vẫn dùng được"
    );
    assert_eq!(
        redeem(&cat, old, 7, 1, day(29), crate::action::test_translate()).map(|_| ()),
        Err(GiftCodeError::Expired.into())
    );
    let lv = find(&cat, "CAP10").unwrap();
    assert_eq!(
        redeem(&cat, lv, 7, 9, day(29), crate::action::test_translate()).map(|_| ()),
        Err(GiftCodeError::LowLevel.into())
    );
    assert!(redeem(&cat, lv, 7, 10, day(29), crate::action::test_translate()).is_ok());
}

#[test]
fn start_date_and_named_characters_are_checked() {
    let cat = Catalog::sample();
    let mut g = find(&cat, "TANTHU").unwrap().clone();
    g.from = Some("2026-11-29".into());
    assert_eq!(
        redeem(&cat, &g, 7, 1, day(28), crate::action::test_translate()).map(|_| ()),
        Err(GiftCodeError::NotYet.into())
    );
    assert!(
        redeem(&cat, &g, 7, 1, day(29), crate::action::test_translate()).is_ok(),
        "ngày đầu dùng được"
    );
    g.characters = vec![3, 9];
    assert_eq!(
        redeem(&cat, &g, 7, 1, day(29), crate::action::test_translate()).map(|_| ()),
        Err(GiftCodeError::NotYours.into())
    );
    assert!(redeem(&cat, &g, 9, 1, day(29), crate::action::test_translate()).is_ok());
}

#[test]
fn template_problems_cover_dates_and_characters() {
    let cat = Catalog::sample();
    let mut g = find(&cat, "TANTHU").unwrap().clone();
    let mut out = Vec::new();
    gift_problems(&cat, "x", &g, &mut out);
    assert!(out.is_empty(), "{out:?}");
    g.from = Some("2026-12-31".into());
    g.until = Some("2026-12-01".into());
    g.characters = vec![0];
    gift_problems(&cat, "x", &g, &mut out);
    assert_eq!(
        out,
        [
            "x: from phải trước hay bằng until",
            "x: mã nhân vật phải lớn hơn 0"
        ]
    );
}

#[test]
fn batch_codes_use_the_prefix_and_an_unambiguous_alphabet() {
    let mut rng = crate::rng::Rng::new(1);
    let a = random_code("TET-", 10, &mut rng);
    let b = random_code("TET-", 10, &mut rng);
    assert_eq!(a.len(), 14);
    assert!(a.starts_with("TET-") && a[4..].bytes().all(|c| ALPHABET.contains(&c)));
    assert_ne!(a, b);
    assert!(!a[4..].contains(['0', 'O', '1', 'I', 'L']));
    assert_eq!(batch_shape_problem("TET-", 10), None);
    assert!(batch_shape_problem("tet", 10).is_some());
    assert!(batch_shape_problem("", 5).is_some());
    assert_eq!(
        batch_shape_problem("ABCDEFGHIJKL", 20),
        None,
        "vừa 32 ký tự"
    );
    assert!(batch_shape_problem("ABCDEFGHIJKLM", 6).is_some());
    assert_eq!(batch_key(4, true, "TET-X"), "gift-batch:4");
    assert_eq!(batch_key(4, false, "TET-X"), "gift-batch:4:TET-X");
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
    assert_eq!(g.check(t), Err(GiftCodeError::TooFast.into()));
    assert_eq!(
        g.check(locked_at + Duration::from_secs(190)),
        Err(GiftCodeError::TooFast.into())
    );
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
    assert_eq!(g.check(t + GAP / 2), Err(GiftCodeError::TooFast.into()));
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

#[test]
fn items_can_be_free_and_old_two_number_items_stay_locked() {
    let text = format!(
        "{}\n[[gift_code]]\ncode = \"MOKHOA\"\ntitle = \"Quà\"\nitems = [[1, 2], [4, 3, false], [4, 1, true]]\n",
        crate::data::SAMPLE
    );
    let cat = Catalog::parse(&text).unwrap();
    let g = find(&cat, "MOKHOA").unwrap();
    assert_eq!(
        g.items,
        vec![
            GiftItem::locked(1, 2),
            GiftItem::free(4, 3),
            GiftItem::locked(4, 1)
        ]
    );
    let m = redeem(&cat, g, 7, 1, day(29), crate::action::test_translate()).unwrap();
    let got: Vec<_> = m
        .items
        .iter()
        .map(|i| (i.item_id, i.qty, i.locked))
        .collect();
    assert_eq!(got, vec![(1, 2, true), (4, 3, false), (4, 1, true)]);
    // Ghi lại: món khoá vẫn là hai số, món không khoá thêm `false` (bản sửa cũ trong database giữ nguyên dạng).
    assert_eq!(
        serde_json::to_string(&g.items).unwrap(),
        "[[1,2],[4,3,false],[4,1]]"
    );
    let back: Vec<GiftItem> = serde_json::from_str("[[1,2],[4,3,false]]").unwrap();
    assert_eq!(back, vec![GiftItem::locked(1, 2), GiftItem::free(4, 3)]);
    assert!(serde_json::from_str::<Vec<GiftItem>>("[[1]]").is_err());
}
