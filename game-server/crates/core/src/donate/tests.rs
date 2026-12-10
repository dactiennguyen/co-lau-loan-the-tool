use super::memo::{fill, fold, words, Template};
use super::*;
use crate::action::test_translate;

fn rules() -> DonateRules {
    DonateRules {
        enabled: true,
        bank: BankInfo {
            name: "MB Bank".into(),
            bin: "970422".into(),
            account_number: "0123456789".into(),
            account_name: "NGUYEN VAN A".into(),
        },
        luong_per_thousand: 2,
        bonus: vec![
            BonusTier {
                min_amount: 100_000,
                percent: 10,
            },
            BonusTier {
                min_amount: 500_000,
                percent: 20,
            },
        ],
        ..DonateRules::default()
    }
}

fn tx(amount: i64) -> BankTx {
    BankTx {
        tx_id: "FT123".into(),
        description: "AHLT tieuho".into(),
        amount,
        incoming: true,
    }
}

#[test]
fn words_drop_marks_case_and_punctuation() {
    assert_eq!(
        words("Ủng hộ  @Tiểu_Hổ.Đẹp-trai 50K"),
        ["ung", "ho", "tieu_ho", "dep", "trai", "50k"]
    );
    assert_eq!(fold("tieu_ho_1"), "tieuho1");
}

#[test]
fn the_template_needs_one_slot_and_a_prefix() {
    assert!(Template::parse("AHLT {username}").is_some());
    assert!(Template::parse("Ung ho @{username} nhe").is_some());
    // Không có tên, hai chỗ tên, phần trước quá ngắn (ngân hàng bỏ `@`).
    assert!(Template::parse("AHLT").is_none());
    assert!(Template::parse("{username} {username}").is_none());
    assert!(Template::parse("@{username}").is_none());
    assert!(Template::parse("A {username}").is_none());
    assert!(Template::parse("{username} AHLT").is_none());
    // Chữ dính ngay sau chỗ tên: tên đọc ra sẽ dính theo, không khớp ai.
    assert!(Template::parse("AHLT {username}UH").is_none());
    assert!(Template::parse("AHLT {username}_x").is_none());
    assert!(Template::parse("AHLT {username}.").is_some());
    assert!(Template::parse("_ _ {username}").is_none());
}

#[test]
fn the_username_is_found_in_what_banks_send() {
    let t = Template::parse("AHLT {username}").unwrap();
    let cases = [
        // Như người chơi gõ.
        ("AHLT tieuho_99", Some("tieuho99")),
        // Ngân hàng viết hoa, bỏ `_`.
        ("AHLT TIEUHO99", Some("tieuho99")),
        // MB, VCB chèn mã phía trước và phía sau.
        (
            "MBVCB.5512345678.123456.AHLT tieuho_99.CT tu 0123456789 NGUYEN VAN A toi 0987654321",
            Some("tieuho99"),
        ),
        // ACB thêm "Ma GD ACSP" phía sau.
        (
            "AHLT tieuho99 GD 123456-120726 10:11:12 Ma GD ACSP/ ab123",
            Some("tieuho99"),
        ),
        // Viết liền tiền tố với tên, có dấu.
        ("Ủng hộ ahlttieuho99", Some("tieuho99")),
        // Không có tiền tố, hay tiền tố đứng cuối.
        ("chuyen tien tieuho99", None),
        ("tieuho99 AHLT", None),
        ("", None),
    ];
    for (memo, want) in cases {
        assert_eq!(t.capture(memo).as_deref(), want, "{memo}");
    }
    let t = Template::parse("Ung ho {username} nhe").unwrap();
    assert_eq!(
        t.capture("IBFT Ung ho tieuho_99 nhe").as_deref(),
        Some("tieuho99")
    );
    assert_eq!(t.capture("Ung tieuho_99").as_deref(), None);
    // Mẫu có `_`: ngân hàng bỏ `_` (dính hay tách) vẫn khớp.
    let t = Template::parse("AHLT_{username}").unwrap();
    for memo in [
        "AHLTTIEUHO99",
        "AHLT_tieuho_99",
        "MBVCB.1.AHLT TIEUHO99.CT tu",
    ] {
        assert_eq!(t.capture(memo).as_deref(), Some("tieuho99"), "{memo}");
    }
}

#[test]
fn the_memo_fills_the_username() {
    assert_eq!(fill("AHLT {username}", "tieuho_99"), "AHLT tieuho_99");
    let t = Template::parse("AHLT {username}").unwrap();
    assert_eq!(
        t.capture(&fill("AHLT {username}", "tieuho_99")).as_deref(),
        Some("tieuho99")
    );
}

#[test]
fn luong_follows_the_rate_and_the_highest_bonus_tier() {
    let r = rules();
    assert_eq!(
        quote(&r, 50_000),
        Quote {
            luong: 100,
            bonus_percent: 0
        }
    );
    assert_eq!(
        quote(&r, 100_000),
        Quote {
            luong: 220,
            bonus_percent: 10
        }
    );
    assert_eq!(
        quote(&r, 600_000),
        Quote {
            luong: 1_440,
            bonus_percent: 20
        }
    );
    // Lẻ nghìn làm tròn xuống.
    assert_eq!(quote(&r, 10_999).luong, 21);
    // Thư tối đa LUONG_MAIL_MAX.
    let big = DonateRules {
        luong_per_thousand: LUONG_PER_THOUSAND_MAX,
        ..rules()
    };
    assert_eq!(quote(&big, AMOUNT_MAX).luong, LUONG_MAIL_MAX);
}

#[test]
fn a_matched_character_gets_a_gift_when_enabled_and_enough() {
    let r = rules();
    let me = Recipient::Character {
        username: "tieuho".into(),
        id: 7,
    };
    let d = decide(&r, &tx(50_000), &me);
    assert_eq!(d.status, DonationStatus::Processing);
    assert_eq!(
        (d.username.as_deref(), d.character_id, d.quote.luong),
        (Some("tieuho"), Some(7), 100)
    );
    assert_eq!(decide(&r, &tx(9_000), &me).status, DonationStatus::BelowMin);
    let off = DonateRules {
        enabled: false,
        ..rules()
    };
    assert_eq!(
        decide(&off, &tx(50_000), &me).status,
        DonationStatus::Disabled
    );
}

#[test]
fn unmatched_outgoing_and_odd_transactions_are_only_recorded() {
    let r = rules();
    assert_eq!(
        decide(&r, &tx(50_000), &Recipient::None).status,
        DonationStatus::NoMatch
    );
    let d = decide(
        &r,
        &tx(50_000),
        &Recipient::NoCharacter {
            username: "tieuho".into(),
        },
    );
    assert_eq!(
        (d.status, d.username.as_deref()),
        (DonationStatus::NoCharacter, Some("tieuho"))
    );
    let out = BankTx {
        incoming: false,
        ..tx(50_000)
    };
    let d = decide(&r, &out, &Recipient::None);
    assert_eq!((d.status, d.quote.luong), (DonationStatus::Outgoing, 0));
    let me = Recipient::Character {
        username: "tieuho".into(),
        id: 7,
    };
    for amount in [0, -5, AMOUNT_MAX as i64 + 1] {
        let d = decide(&r, &tx(amount), &me);
        assert_eq!(d.status, DonationStatus::Failed, "{amount}");
        assert_eq!(d.quote.luong, 0);
        // Không giữ người nhận: dòng này không được gửi lại thành thư 0 Ken.
        assert_eq!((d.username, d.character_id), (None, None), "{amount}");
    }
}

#[test]
fn statuses_round_trip_and_group() {
    use strum::IntoEnumIterator;
    for s in DonationStatus::iter() {
        assert_eq!(DonationStatus::from_code(s.code()), Some(s));
        assert!(!(s.assignable() && s.retryable()), "{s:?}");
    }
    assert!(!DonationStatus::Credited.pending());
    assert!(!DonationStatus::Ignored.pending());
    assert!(!DonationStatus::Outgoing.pending());
    assert!(DonationStatus::NoMatch.pending());
    assert!(DonationStatus::Processing.pending());
}

#[test]
fn the_thank_you_mail_carries_luong_and_a_key_per_transaction() {
    let m = thank_mail("FT123", 50_000, 100, test_translate());
    assert_eq!(m.luong, 100);
    assert_eq!(m.key.as_deref(), Some("donate:FT123"));
    assert!(m.items.is_empty());
    assert_eq!((m.xu, m.xu_khoa), (0, 0));
}

#[test]
fn the_builtin_rules_are_off_and_valid() {
    let cat = crate::data::Catalog::builtin();
    assert!(!cat.donate.enabled);
    assert_eq!(cat.donate, DonateRules::default());
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
}

#[test]
fn bad_rules_are_reported() {
    let mut cat = crate::data::Catalog::builtin();
    cat.donate = DonateRules {
        enabled: true,
        memo_template: "{username}".into(),
        min_amount: 0,
        presets: vec![AMOUNT_MAX + 1],
        bonus: vec![
            BonusTier {
                min_amount: 1000,
                percent: 5,
            },
            BonusTier {
                min_amount: 1000,
                percent: 2_000,
            },
        ],
        bank: BankInfo {
            bin: "97042".into(),
            account_number: "12a".into(),
            ..BankInfo::default()
        },
        ..DonateRules::default()
    };
    let mut out = Vec::new();
    problems(&cat, &mut out);
    for want in [
        "bank.bin",
        "bank.account_number",
        "memo_template",
        "min_amount cần",
        "presets",
        "percent tối đa",
        "cùng min_amount",
    ] {
        assert!(out.iter().any(|l| l.contains(want)), "{want}: {out:?}");
    }
    cat.donate.bank = BankInfo::default();
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.iter().any(|l| l.contains("bật ủng hộ cần")), "{out:?}");
}

#[test]
fn a_webhook_key_is_visible_ascii_of_a_safe_length() {
    assert_eq!(check_webhook_key(&"a".repeat(WEBHOOK_KEY_MIN)), Ok(()));
    assert_eq!(check_webhook_key(&"a".repeat(WEBHOOK_KEY_MAX)), Ok(()));
    let length = Err(DonateError::WebhookKeyLength {
        min: WEBHOOK_KEY_MIN,
        max: WEBHOOK_KEY_MAX,
    });
    assert_eq!(check_webhook_key(&"a".repeat(WEBHOOK_KEY_MIN - 1)), length);
    assert_eq!(check_webhook_key(&"a".repeat(WEBHOOK_KEY_MAX + 1)), length);
    let chars = Err(DonateError::WebhookKeyChars);
    assert_eq!(check_webhook_key("khoa co dau cach 1234"), chars);
    assert_eq!(check_webhook_key("khoá-có-dấu-tiếng-việt"), chars);
    assert_eq!(check_webhook_key("abc!@#$%^&*()_+-=[]{}"), Ok(()));
    assert_eq!(webhook_key_hint("0123456789abcdef"), "cdef");
}
