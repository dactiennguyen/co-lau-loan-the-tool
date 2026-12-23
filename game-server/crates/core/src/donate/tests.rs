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
        kim_per_thousand: 2,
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

/// MoMo từ 18/12/2026 bỏ dấu cách quanh lời gõ; trước đó có dấu cách.
#[test]
fn the_username_is_found_in_what_momo_glues_together() {
    let t = Template::parse("DONATE {username}").unwrap();
    let momo = |memo: &str| {
        format!("NHAN TU 2280000000001 TRACE 000001 ND 162700000001{memo}MOMO162700000001MOM O")
    };
    let cases = [
        ("DONATE tieuho_99CHUYEN TIENOQCH000RKab1", Some("tieuho99")),
        (
            " DONATE tieuho99 CHUYEN TIEN OQCH000RKab1 ",
            Some("tieuho99"),
        ),
        (
            "-DONATE tieuho99-CHUYEN TIEN-OQCH000RKab1-",
            Some("tieuho99"),
        ),
        // Mã OQCH có sẵn chữ MOMO.
        ("DONATE tieuho99CHUYEN TIENOQCH0MOMOab1", Some("tieuho99")),
        // Tên toàn số, số rồi chữ, kết thúc bằng "chuyen", tên dính tiền tố.
        (
            "DONATE 0900000001CHUYEN TIENOQCH000RKab1",
            Some("0900000001"),
        ),
        (
            "DONATE 0900000001abCHUYEN TIENOQCH000RKab1",
            Some("0900000001ab"),
        ),
        (
            " DONATE 0900000001abCHUYEN TIENOQCH000RKab1",
            Some("0900000001ab"),
        ),
        (
            "DONATE tieuchuyenCHUYEN TIENOQCH000RKab1",
            Some("tieuchuyen"),
        ),
        ("DONATEtieuho99CHUYEN TIENOQCH000RKab1", Some("tieuho99")),
        // Không gõ mẫu, hay không gõ tên.
        ("tieuho99CHUYEN TIENOQCH000RKab1", None),
        ("DONATECHUYEN TIENOQCH000RKab1", None),
    ];
    for (memo, want) in cases {
        let memo = momo(memo);
        assert_eq!(t.capture(&memo).as_deref(), want, "{memo}");
    }
    // Không phải MoMo thì không cắt gì: "CHUYEN TIEN" là lời người gửi, số dính trước tiền tố vẫn không nhận.
    assert_eq!(
        t.capture("DONATE tieuho99 CHUYEN TIEN").as_deref(),
        Some("tieuho99")
    );
    assert_eq!(t.capture("162700000001DONATE tieuho99").as_deref(), None);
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
fn kim_follows_the_rate_and_the_highest_bonus_tier() {
    let r = rules();
    assert_eq!(
        quote(&r, 50_000, 0, |_| false),
        Quote {
            kim: 100,
            bonus_percent: 0,
            promo: None
        }
    );
    assert_eq!(
        quote(&r, 100_000, 0, |_| false),
        Quote {
            kim: 220,
            bonus_percent: 10,
            promo: None
        }
    );
    assert_eq!(
        quote(&r, 600_000, 0, |_| false),
        Quote {
            kim: 1_440,
            bonus_percent: 20,
            promo: None
        }
    );
    // Lẻ nghìn làm tròn xuống.
    assert_eq!(quote(&r, 10_999, 0, |_| false).kim, 21);
    // Thư tối đa KIM_MAIL_MAX.
    let big = DonateRules {
        kim_per_thousand: KIM_PER_THOUSAND_MAX,
        ..rules()
    };
    assert_eq!(quote(&big, AMOUNT_MAX, 0, |_| false).kim, KIM_MAIL_MAX);
}

#[test]
fn a_matched_character_gets_a_gift_when_enabled_and_enough() {
    let r = rules();
    let me = Recipient::Character {
        username: "tieuho".into(),
        id: 7,
    };
    let d = decide(&r, &tx(50_000), &me, 0, |_| false);
    assert_eq!(d.status, DonationStatus::Processing);
    assert_eq!(
        (d.username.as_deref(), d.character_id, d.quote.kim),
        (Some("tieuho"), Some(7), 100)
    );
    assert_eq!(
        decide(&r, &tx(9_000), &me, 0, |_| false).status,
        DonationStatus::BelowMin
    );
    let off = DonateRules {
        enabled: false,
        ..rules()
    };
    assert_eq!(
        decide(&off, &tx(50_000), &me, 0, |_| false).status,
        DonationStatus::Disabled
    );
}

#[test]
fn unmatched_outgoing_and_odd_transactions_are_only_recorded() {
    let r = rules();
    assert_eq!(
        decide(&r, &tx(50_000), &Recipient::None, 0, |_| false).status,
        DonationStatus::NoMatch
    );
    let d = decide(
        &r,
        &tx(50_000),
        &Recipient::NoCharacter {
            username: "tieuho".into(),
        },
        0,
        |_| false,
    );
    assert_eq!(
        (d.status, d.username.as_deref()),
        (DonationStatus::NoCharacter, Some("tieuho"))
    );
    let out = BankTx {
        incoming: false,
        ..tx(50_000)
    };
    let d = decide(&r, &out, &Recipient::None, 0, |_| false);
    assert_eq!((d.status, d.quote.kim), (DonationStatus::Outgoing, 0));
    let me = Recipient::Character {
        username: "tieuho".into(),
        id: 7,
    };
    for amount in [0, -5, AMOUNT_MAX as i64 + 1] {
        let d = decide(&r, &tx(amount), &me, 0, |_| false);
        assert_eq!(d.status, DonationStatus::Failed, "{amount}");
        assert_eq!(d.quote.kim, 0);
        // Không giữ người nhận: dòng này không được gửi lại thành thư 0 Kim.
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
fn the_thank_you_mail_carries_kim_and_a_key_per_transaction() {
    let m = thank_mail("FT123", 50_000, 100, None, test_translate());
    assert_eq!(m.kim, 100);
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

/// Nút Donate trong game: mặc định tắt hết, chỉ hiện ở nền tảng bật và khi donate đang mở (có ngân hàng).
#[test]
fn the_game_button_follows_the_platform_switches_while_donate_is_open() {
    assert_eq!(rules().button_mask(), 0, "mặc định tắt");
    let on = DonateRules {
        game_button: GameButton {
            android: true,
            ios: false,
            pc: true,
        },
        ..rules()
    };
    assert_eq!(on.button_mask(), GameButton::ANDROID | GameButton::PC);
    let ios = GameButton {
        ios: true,
        ..GameButton::default()
    };
    assert_eq!(ios.mask(), GameButton::IOS);
    let closed = DonateRules {
        enabled: false,
        ..on.clone()
    };
    assert_eq!(closed.button_mask(), 0);
    let no_bank = DonateRules {
        bank: BankInfo::default(),
        ..on
    };
    assert_eq!(no_bank.button_mask(), 0);
    // Cấu hình lưu trước 14/12 không có `game_button`: tắt.
    let mut old = serde_json::to_value(rules()).unwrap();
    old.as_object_mut().unwrap().remove("game_button");
    let old: DonateRules = serde_json::from_value(old).unwrap();
    assert_eq!(old, rules());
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

/// 12/12/2026 10:00 giờ Việt Nam (thứ Bảy), ms Unix.
const SAT: u64 = 1_797_044_400_000;
const HOUR: u64 = 3_600_000;

fn promo(name: &str, start: u64, end: u64, percent: u32, first_only: bool) -> Promo {
    Promo {
        name: name.into(),
        start,
        end,
        percent,
        first_only,
    }
}

#[test]
fn the_higher_of_tier_and_promo_wins_without_stacking() {
    let r = DonateRules {
        promos: vec![
            promo("Cuối tuần", SAT - HOUR, SAT + HOUR, 15, false),
            promo("Giờ vàng", SAT, SAT + 1, 50, false),
            promo("Đã qua", SAT - 2 * HOUR, SAT - HOUR, 90, false),
        ],
        ..rules()
    };
    // 50.000: không bậc, đợt 15 % (Giờ vàng chưa tới, Đã qua hết giờ: `end` không tính).
    let q = quote(&r, 50_000, SAT - 1, |_| false);
    assert_eq!(
        (q.kim, q.bonus_percent, q.promo.as_deref()),
        (115, 15, Some("Cuối tuần"))
    );
    // 600.000: bậc 20 % cao hơn đợt 15 %: tính bậc, không cộng dồn.
    let q = quote(&r, 600_000, SAT + HOUR - 1, |_| false);
    assert_eq!((q.kim, q.bonus_percent, q.promo), (1_440, 20, None));
    // Hai đợt cùng chạy: lấy đợt cao nhất (50 %) chứ không cộng (65 %).
    let q = quote(&r, 600_000, SAT, |_| false);
    assert_eq!(
        (q.kim, q.bonus_percent, q.promo.as_deref()),
        (1_800, 50, Some("Giờ vàng"))
    );
    // Hết đợt: về bậc.
    assert_eq!(quote(&r, 100_000, SAT + HOUR, |_| false).bonus_percent, 10);
    // Bằng nhau thì tính là bậc thưởng.
    let tie = DonateRules {
        promos: vec![promo("Bằng", SAT, SAT + HOUR, 10, false)],
        ..rules()
    };
    let q = quote(&tie, 100_000, SAT, |_| false);
    assert_eq!((q.bonus_percent, q.promo), (10, None));
}

#[test]
fn a_first_only_promo_skips_accounts_that_already_donated_in_it() {
    let r = DonateRules {
        promos: vec![
            promo("Lần đầu x2", SAT - HOUR, SAT + HOUR, 100, true),
            promo("Cả đợt", SAT - HOUR, SAT + HOUR, 30, false),
        ],
        ..rules()
    };
    assert_eq!(first_only_promos(&r, SAT), vec![0]);
    assert!(first_only_promos(&r, SAT + HOUR).is_empty());
    let q = quote(&r, 50_000, SAT, |_| false);
    assert_eq!((q.kim, q.promo.as_deref()), (200, Some("Lần đầu x2")));
    let q = quote(&r, 50_000, SAT, |i| i == 0);
    assert_eq!((q.kim, q.promo.as_deref()), (130, Some("Cả đợt")));
    // `decide` dùng cùng cách tính.
    let me = Recipient::Character {
        username: "tieuho".into(),
        id: 7,
    };
    let d = decide(&r, &tx(50_000), &me, SAT, |i| i == 0);
    assert_eq!(d.quote, q);
}

#[test]
fn milestone_windows_follow_vietnam_weeks_and_months() {
    let all = milestone_window(MilestonePeriod::All, SAT);
    assert_eq!((all.key.as_str(), all.from, all.to), ("all", 0, u64::MAX));
    // Thứ Bảy 12/12: tuần từ thứ Hai 07/12 00:00 giờ Việt Nam.
    let w = milestone_window(MilestonePeriod::Week, SAT);
    assert_eq!(w.key, "w2026-12-07");
    assert_eq!(w.from, SAT - 5 * 24 * HOUR - 10 * HOUR);
    assert_eq!(w.to, w.from + 7 * 24 * HOUR);
    assert!(w.from <= SAT && SAT < w.to);
    let m = milestone_window(MilestonePeriod::Month, SAT);
    assert_eq!(m.key, "m2026-12");
    assert_eq!(m.from, SAT - 11 * 24 * HOUR - 10 * HOUR);
    assert_eq!(m.to, m.from + 31 * 24 * HOUR);
    // 00:00 giờ Việt Nam ngày 1 (17:00 UTC hôm trước) đã sang tháng mới; một ms trước vẫn là tháng cũ.
    assert_eq!(
        milestone_window(MilestonePeriod::Month, m.to).key,
        "m2027-01"
    );
    assert_eq!(
        milestone_window(MilestonePeriod::Month, m.to - 1).key,
        "m2026-12"
    );
    assert_eq!(
        milestone_window(MilestonePeriod::Week, w.to).key,
        "w2026-12-14"
    );
}

fn tiers(amounts: &[u64]) -> DonateRules {
    DonateRules {
        milestones: Milestones {
            period: MilestonePeriod::All,
            tiers: amounts
                .iter()
                .map(|&amount| MilestoneTier {
                    amount,
                    kim: amount / 1000,
                    items: vec![crate::items::RewardItem::locked(3, 1)],
                })
                .collect(),
        },
        ..rules()
    }
}

#[test]
fn crossing_takes_every_milestone_passed_once() {
    let r = tiers(&[500_000, 200_000, 1_000_000]);
    let amounts = |v: Vec<&MilestoneTier>| v.iter().map(|t| t.amount).collect::<Vec<_>>();
    assert_eq!(amounts(crossed(&r, 0, 100_000)), Vec::<u64>::new());
    // Đúng bằng mốc là đạt; mốc nhỏ trước.
    assert_eq!(amounts(crossed(&r, 0, 500_000)), vec![200_000, 500_000]);
    // Đã đạt trước đó thì không tính lại.
    assert_eq!(amounts(crossed(&r, 500_000, 600_000)), Vec::<u64>::new());
    assert_eq!(
        amounts(crossed(&r, 199_999, 2_000_000)),
        vec![200_000, 500_000, 1_000_000]
    );
}

#[test]
fn a_milestone_mail_has_its_gift_and_a_key_per_period_and_milestone() {
    let cat = crate::data::Catalog::builtin();
    let r = tiers(&[200_000]);
    let m = milestone_mail(
        &cat,
        &r.milestones.tiers[0],
        "w2026-12-07",
        test_translate(),
    );
    assert_eq!(m.kim, 200);
    assert_eq!(m.key.as_deref(), Some("donate_ms:w2026-12-07:200000"));
    assert_eq!(
        m.items
            .iter()
            .map(|i| (i.item_id, i.qty, i.locked))
            .collect::<Vec<_>>(),
        vec![(3, 1, true)]
    );
    assert!(m.body.contains("milestone_body"), "{}", m.body);
}

#[test]
fn the_thank_you_mail_names_the_promo() {
    let m = thank_mail("FT1", 50_000, 115, Some("Cuối tuần"), test_translate());
    assert!(
        m.body.contains("body_promo") && m.body.contains("Cuối tuần"),
        "{}",
        m.body
    );
    let m = thank_mail("FT1", 50_000, 100, None, test_translate());
    assert!(!m.body.contains("body_promo"), "{}", m.body);
}

#[test]
fn bad_promos_and_milestones_are_reported() {
    let mut cat = crate::data::Catalog::builtin();
    cat.donate = DonateRules {
        promos: vec![
            promo(" ", SAT, SAT, 0, false),
            promo(
                &"x".repeat(PROMO_NAME_MAX + 1),
                SAT,
                SAT + 1,
                BONUS_PERCENT_MAX + 1,
                false,
            ),
        ],
        milestones: Milestones {
            period: MilestonePeriod::Week,
            tiers: vec![
                MilestoneTier {
                    amount: 100_000,
                    kim: 0,
                    items: Vec::new(),
                },
                MilestoneTier {
                    amount: 100_000,
                    kim: KIM_MAIL_MAX + 1,
                    items: vec![crate::items::RewardItem::locked(999_999, 0)],
                },
                MilestoneTier {
                    amount: 0,
                    kim: 1,
                    items: vec![crate::items::RewardItem::locked(3, 1); MILESTONE_ITEMS_MAX + 1],
                },
            ],
        },
        ..DonateRules::default()
    };
    let mut out = Vec::new();
    problems(&cat, &mut out);
    for want in [
        "tên cần",
        "giờ kết thúc",
        "percent cần",
        "quà rỗng",
        "mốc bị trùng",
        "kim tối đa",
        "vật phẩm 999999 không có",
        "số lượng vật phẩm 999999",
        "amount cần",
        "món",
    ] {
        assert!(out.iter().any(|l| l.contains(want)), "{want}: {out:?}");
    }
    // Bảng hợp lệ thì không báo gì.
    cat.donate = DonateRules {
        promos: vec![promo("Lễ", SAT, SAT + HOUR, 50, true)],
        ..tiers(&[200_000, 500_000])
    };
    cat.donate.enabled = false;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
}

#[test]
fn old_saved_rules_without_promos_or_milestones_still_load() {
    let v = serde_json::json!({ "enabled": false, "kim_per_thousand": 3, "bonus": [] });
    let r: DonateRules = serde_json::from_value(v).unwrap();
    assert!(r.promos.is_empty() && r.milestones.tiers.is_empty());
    assert_eq!(r.milestones.period, MilestonePeriod::All);
    let toml = r#"
        promos = [{ name = "Lễ", start = 1, end = 2, percent = 20 }]
        [milestones]
        period = "month"
        tiers = [{ amount = 500000, kim = 100, items = [[3, 1], [4, 2, false]] }]
    "#;
    let r: DonateRules = toml::from_str(toml).unwrap();
    assert!(!r.promos[0].first_only);
    assert_eq!(r.milestones.period, MilestonePeriod::Month);
    assert!(!r.milestones.tiers[0].items[1].locked);
}
