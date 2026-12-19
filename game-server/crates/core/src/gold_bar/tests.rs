use super::*;
use crate::action::Notice;
use crate::data::{Catalog, XU_MAX};

fn d(year: i32, month: u32, day: u32) -> Date {
    Date { year, month, day }
}

fn hero(id: i64, gold_bar: u64) -> Character {
    Character {
        id,
        username: "an".into(),
        name: format!("An{id}"),
        level: 30,
        gold_bar,
        ..Default::default()
    }
}

/// Luật mặc định, thưởng cộng thẳng vào ví.
fn wallet_rules() -> GoldBarRules {
    GoldBarRules {
        via_mail: false,
        ..Default::default()
    }
}

fn exchanged(amount: &str, currency: Currency) -> Notice {
    GoldBarNotice::Exchanged {
        amount: amount.into(),
        currency,
    }
    .into()
}

#[test]
fn defaults_are_the_owners_numbers() {
    let r = GoldBarRules::default();
    assert_eq!(
        (r.points_per_gold, r.cap, r.period),
        (2, 10_000, Period::Week)
    );
    assert_eq!((r.first.currency(), r.first.amount), (Currency::Luong, 10));
    assert_eq!((r.next.currency(), r.next.amount), (Currency::Xu, 10_000));
    assert!(r.via_mail, "thưởng gửi qua thư (chủ game 19/12)");
    assert_eq!(Catalog::builtin().gold_bar, r, "world.toml giữ mặc định");
    assert_eq!(points(&r, 37), 74);
}

#[test]
fn periods_start_on_monday_or_on_day_one() {
    // 03/12/2026 là thứ Năm.
    assert_eq!(period_start(Period::Week, d(2026, 12, 3)), d(2026, 11, 30));
    assert_eq!(period_start(Period::Week, d(2026, 12, 7)), d(2026, 12, 7));
    assert_eq!(period_start(Period::Month, d(2026, 12, 3)), d(2026, 12, 1));
    assert_eq!(period_start(Period::Month, d(2026, 12, 1)), d(2026, 12, 1));
    assert_eq!(period_start(Period::Month, d(2027, 1, 31)), d(2027, 1, 1));
}

#[test]
fn below_the_cap_nothing_is_exchanged() {
    let r = wallet_rules();
    let mut c = hero(1, 9_999);
    let (mut first, mut out) = (None, Outcome::default());
    assert!(!due(&r, &c));
    assert!(settle(&r, &mut c, &mut first, d(2026, 12, 3), &mut out).is_empty());
    assert_eq!((c.gold_bar, c.luong, c.xu, first), (9_999, 0, 0, None));
    assert_eq!(out, Outcome::default());
}

#[test]
fn the_first_exchange_of_the_period_pays_first_and_later_ones_pay_next() {
    let r = wallet_rules();
    let today = d(2026, 12, 3);
    let mut c = hero(1, 10_020);
    let (mut first, mut out) = (None, Outcome::default());
    let done = settle(&r, &mut c, &mut first, today, &mut out);
    assert_eq!(
        done,
        [Exchange {
            period: d(2026, 11, 30),
            tier: Tier::First,
            currency: Currency::Luong,
            amount: 10,
            cap: 10_000,
            before: 10_020,
            after: 20,
        }]
    );
    assert_eq!((c.gold_bar, c.luong, c.xu), (20, 10, 0), "phần dư ở lại");
    assert_eq!(first, Some(today));
    assert!(out.character_changed);
    assert_eq!(out.notices, [exchanged("10", Currency::Luong)]);

    // Đầy lần nữa trong cùng tuần: thưởng các lần sau.
    gain(&mut c, 9_980);
    let mut out = Outcome::default();
    let done = settle(&r, &mut c, &mut first, d(2026, 12, 6), &mut out);
    assert_eq!(
        (done.len(), done[0].tier, done[0].currency, done[0].amount),
        (1, Tier::Next, Currency::Xu, 10_000)
    );
    assert_eq!((done[0].before, done[0].after), (10_000, 0));
    assert_eq!((c.gold_bar, c.luong, c.xu), (0, 10, 10_000));
    assert_eq!(first, Some(today), "ngày nhận lần đầu không đổi");
    assert_eq!(out.notices, [exchanged("10.000", Currency::Xu)]);
}

#[test]
fn an_overflowing_bar_is_exchanged_several_times_at_once() {
    let r = wallet_rules();
    let mut c = hero(1, 35_000);
    let (mut first, mut out) = (None, Outcome::default());
    let done = settle(&r, &mut c, &mut first, d(2026, 12, 3), &mut out);
    let rows: Vec<_> = done.iter().map(|e| (e.tier, e.before, e.after)).collect();
    assert_eq!(
        rows,
        [
            (Tier::First, 35_000, 25_000),
            (Tier::Next, 25_000, 15_000),
            (Tier::Next, 15_000, 5_000),
        ]
    );
    assert_eq!((c.gold_bar, c.luong, c.xu), (5_000, 10, 20_000));
    assert_eq!(
        out.notices,
        [
            exchanged("10", Currency::Luong),
            GoldBarNotice::ExchangedMany {
                times: 2,
                amount: "20.000".into(),
                currency: Currency::Xu,
            }
            .into(),
        ]
    );
}

#[test]
fn a_new_week_resets_only_the_first_reward() {
    let r = wallet_rules();
    // Chủ nhật 06/12 đã nhận lần đầu; thanh còn dư 7.000 qua tuần mới.
    let mut first = Some(d(2026, 12, 6));
    let mut c = hero(1, 7_000);
    assert!(first_taken(Period::Week, first, d(2026, 12, 6)));
    assert!(!first_taken(Period::Week, first, d(2026, 12, 7)));
    gain(&mut c, 3_500);
    let done = settle(
        &r,
        &mut c,
        &mut first,
        d(2026, 12, 7),
        &mut Outcome::default(),
    );
    assert_eq!(
        (done[0].tier, done[0].period, done[0].before),
        (Tier::First, d(2026, 12, 7), 10_500),
        "điểm tuần trước vẫn tính"
    );
    assert_eq!(
        (c.gold_bar, c.luong, first),
        (500, 10, Some(d(2026, 12, 7)))
    );
}

#[test]
fn a_new_month_resets_only_the_first_reward() {
    let r = GoldBarRules {
        period: Period::Month,
        ..wallet_rules()
    };
    let mut first = None;
    let mut c = hero(1, 10_000);
    let day = |c: &mut Character, first: &mut Option<Date>, today| {
        settle(&r, c, first, today, &mut Outcome::default())
            .iter()
            .map(|e| (e.tier, e.period))
            .collect::<Vec<_>>()
    };
    assert_eq!(
        day(&mut c, &mut first, d(2026, 11, 30)),
        [(Tier::First, d(2026, 11, 1))]
    );
    // Thứ Hai 07/12 là tuần mới nhưng 01/12 đã sang tháng mới trước đó: tháng 12 có lần đầu của mình.
    gain(&mut c, 10_000);
    assert_eq!(
        day(&mut c, &mut first, d(2026, 12, 1)),
        [(Tier::First, d(2026, 12, 1))]
    );
    gain(&mut c, 10_000);
    assert_eq!(
        day(&mut c, &mut first, d(2026, 12, 31)),
        [(Tier::Next, d(2026, 12, 1))],
        "cả tháng chỉ một lần đầu, qua nhiều tuần"
    );
    gain(&mut c, 10_000);
    assert_eq!(
        day(&mut c, &mut first, d(2027, 1, 1)),
        [(Tier::First, d(2027, 1, 1))]
    );
    assert_eq!((c.luong, c.xu, c.gold_bar), (30, 10_000, 0));
}

#[test]
fn switching_week_and_month_mid_period_keeps_the_taken_first_reward() {
    // Nhận lần đầu thứ Năm 03/12 theo tuần; đổi sang tháng: tháng 12 đã nhận. Đổi lại tuần ở tuần sau: chưa nhận.
    let first = Some(d(2026, 12, 3));
    assert!(first_taken(Period::Month, first, d(2026, 12, 20)));
    assert!(!first_taken(Period::Week, first, d(2026, 12, 20)));
    assert!(!first_taken(Period::Month, first, d(2027, 1, 1)));
}

#[test]
fn two_characters_of_one_account_share_the_first_reward() {
    let r = wallet_rules();
    let today = d(2026, 12, 3);
    // Trạng thái của tài khoản: một biến chung cho cả hai nhân vật.
    let mut account_first = None;
    let (mut a, mut b) = (hero(1, 10_000), hero(2, 10_000));
    let ta = settle(
        &r,
        &mut a,
        &mut account_first,
        today,
        &mut Outcome::default(),
    );
    let tb = settle(
        &r,
        &mut b,
        &mut account_first,
        today,
        &mut Outcome::default(),
    );
    assert_eq!((ta[0].tier, tb[0].tier), (Tier::First, Tier::Next));
    assert_eq!((a.luong, a.xu), (10, 0));
    assert_eq!(
        (b.luong, b.xu),
        (0, 10_000),
        "nhân vật thứ hai: thưởng các lần sau"
    );
    assert_eq!(
        (a.gold_bar, b.gold_bar),
        (0, 0),
        "thanh riêng từng nhân vật"
    );
    // Tài khoản khác không dính.
    let mut other = None;
    let mut c = hero(3, 10_000);
    let tc = settle(&r, &mut c, &mut other, today, &mut Outcome::default());
    assert_eq!(tc[0].tier, Tier::First);
}

#[test]
fn a_full_wallet_keeps_the_points_in_the_bar() {
    let r = wallet_rules();
    let today = d(2026, 12, 3);
    let mut c = hero(1, 25_000);
    c.xu = XU_MAX - 5_000;
    let (mut first, mut out) = (None, Outcome::default());
    let done = settle(&r, &mut c, &mut first, today, &mut out);
    // Lần đầu (Ken) vẫn đổi; lần sau (10.000 Xu) không còn chỗ nên dừng.
    assert_eq!(done.len(), 1);
    assert_eq!((c.gold_bar, c.luong, c.xu), (15_000, 10, XU_MAX - 5_000));
    assert_eq!(
        out.notices,
        [
            exchanged("10", Currency::Luong),
            GoldBarNotice::WalletFull {
                currency: Currency::Xu
            }
            .into(),
        ]
    );
    // Tiêu bớt Xu rồi thắng trận sau: đổi tiếp phần đang giữ.
    c.xu = 0;
    let done = settle(&r, &mut c, &mut first, today, &mut Outcome::default());
    assert_eq!((done.len(), c.gold_bar, c.xu), (1, 5_000, 10_000));
}

#[test]
fn one_settle_exchanges_at_most_the_limit() {
    let r = GoldBarRules {
        cap: CAP_MIN,
        ..wallet_rules()
    };
    let mut c = hero(1, CAP_MIN * (EXCHANGES_MAX as u64 + 7));
    let mut first = None;
    let done = settle(
        &r,
        &mut c,
        &mut first,
        d(2026, 12, 3),
        &mut Outcome::default(),
    );
    assert_eq!(done.len() as u32, EXCHANGES_MAX);
    assert_eq!(c.gold_bar, CAP_MIN * 7, "phần còn lại đổi ở trận thắng sau");
    assert!(due(&r, &c));
}

#[test]
fn the_reward_currency_is_the_admins_choice() {
    let r = GoldBarRules {
        cap: 100_000,
        first: Reward {
            currency: Currency::XuKhoa as u8,
            amount: 500,
        },
        next: Reward {
            currency: Currency::Luong as u8,
            amount: 1,
        },
        ..wallet_rules()
    };
    let mut c = hero(1, 200_000);
    let done = settle(
        &r,
        &mut c,
        &mut None,
        d(2026, 12, 3),
        &mut Outcome::default(),
    );
    assert_eq!(
        done.iter().map(|e| (e.currency, e.cap)).collect::<Vec<_>>(),
        [(Currency::XuKhoa, 100_000), (Currency::Luong, 100_000)]
    );
    assert_eq!((c.xu_khoa, c.luong, c.xu, c.gold_bar), (500, 1, 0, 0));
}

#[test]
fn by_mail_the_wallet_is_untouched_and_each_currency_has_its_own_mail() {
    let r = GoldBarRules::default();
    // Ví Xu đã đầy: gửi thư thì vẫn đổi, thưởng chờ trong thư.
    let mut c = hero(1, 35_000);
    c.xu = XU_MAX;
    let (mut first, mut out) = (None, Outcome::default());
    let done = settle(&r, &mut c, &mut first, d(2026, 12, 3), &mut out);
    assert_eq!(done.len(), 3);
    assert_eq!((c.gold_bar, c.luong, c.xu), (5_000, 0, XU_MAX));
    assert_eq!(first, Some(d(2026, 12, 3)));
    assert!(out.character_changed);
    assert_eq!(
        out.notices,
        [
            Notice::from(GoldBarNotice::Mailed {
                amount: "10".into(),
                currency: Currency::Luong,
            }),
            Notice::from(GoldBarNotice::MailedMany {
                times: 2,
                amount: "20.000".into(),
                currency: Currency::Xu,
            }),
        ]
    );

    let text = |m: &dyn crate::action::Msg| m.key().to_string();
    let mut n = 0;
    let mut key = || {
        n += 1;
        format!("k{n}")
    };
    let got = mails(&done, &mut key, &text);
    // Ví Xu đầy: thư Xu chờ, thư Ken vẫn nhận được ngay.
    let money: Vec<_> = got.iter().map(|m| (m.luong, m.xu, m.xu_khoa)).collect();
    assert_eq!(money, [(10, 0, 0), (0, 20_000, 0)]);
    let keys: Vec<_> = got.iter().map(|m| m.key.as_deref()).collect();
    assert_eq!(keys, [Some("k1"), Some("k2")], "mỗi thư một khoá");
    for m in &got {
        assert_eq!((m.items.len(), m.expires_at), (0, None));
        assert_eq!(
            (m.title.as_str(), m.body.as_str()),
            ("gold-bar.mail_title", "gold-bar.mail_body")
        );
    }
    assert!(mails(&[], &mut key, &text).is_empty());
    // Hai mức cùng loại tiền thì chung một thư.
    let same: Vec<Exchange> = done
        .iter()
        .map(|e| Exchange {
            currency: Currency::Xu,
            ..*e
        })
        .collect();
    let got = mails(&same, &mut key, &text);
    assert_eq!((got.len(), got[0].xu, got[0].luong), (1, 20_010, 0));
}

#[test]
fn tier_ids_round_trip() {
    for t in <Tier as strum::IntoEnumIterator>::iter() {
        assert_eq!(Tier::from_id(t.id()), Some(t));
    }
    assert_eq!((Tier::from_id(0), Tier::from_id(3)), (None, None));
    assert_eq!((Tier::First.code(), Tier::Next.code()), ("first", "next"));
}

#[test]
fn bad_numbers_are_reported() {
    let mut cat = Catalog::builtin();
    assert!(cat.problems().iter().all(|p| !p.starts_with("gold_bar")));
    cat.gold_bar = GoldBarRules {
        points_per_gold: POINTS_PER_GOLD_MAX + 1,
        cap: CAP_MIN - 1,
        period: Period::Month,
        first: Reward {
            currency: 3,
            amount: 0,
        },
        next: Reward {
            currency: 0,
            amount: AMOUNT_MAX + 1,
        },
        via_mail: false,
    };
    let got: Vec<String> = cat
        .problems()
        .into_iter()
        .filter(|p| p.starts_with("gold_bar"))
        .collect();
    assert_eq!(
        got,
        [
            "gold_bar: points_per_gold cần 0–1000",
            "gold_bar: cap cần 100–1000000000",
            "gold_bar: first.currency 3 không có (0 Xu, 1 Xu khóa, 2 Ken)",
            "gold_bar: first.amount cần 1–1000000000",
            "gold_bar: next.amount cần 1–1000000000",
        ]
    );
    cat.gold_bar.cap = CAP_MAX + 1;
    assert!(cat
        .problems()
        .iter()
        .any(|p| p == "gold_bar: cap cần 100–1000000000"));
}

#[test]
fn the_rules_read_from_toml_and_json() {
    let text = r#"
        points_per_gold = 5
        cap = 100000
        period = "month"
        first = { currency = 2, amount = 20 }
        next = { currency = 1, amount = 3000 }
    "#;
    let r: GoldBarRules = toml::from_str(text).unwrap();
    assert_eq!(
        (r.points_per_gold, r.cap, r.period),
        (5, 100_000, Period::Month)
    );
    assert_eq!(
        (r.next.currency(), r.next.amount),
        (Currency::XuKhoa, 3_000)
    );
    let json = serde_json::to_value(&r).unwrap();
    assert_eq!(json["period"], "month");
    assert_eq!(json["first"]["currency"], 2);
    assert_eq!(serde_json::from_value::<GoldBarRules>(json).unwrap(), r);
    // Thiếu ô thì lấy mặc định; ô lạ thì lỗi.
    let partial: GoldBarRules = toml::from_str("cap = 500").unwrap();
    assert_eq!((partial.cap, partial.points_per_gold), (500, 2));
    assert!(r.via_mail, "bản sửa đã lưu chưa có via_mail: gửi thư");
    let off: GoldBarRules = toml::from_str("via_mail = false").unwrap();
    assert_eq!(off, wallet_rules());
    assert!(toml::from_str::<GoldBarRules>("caps = 1").is_err());
    assert!(toml::from_str::<GoldBarRules>("period = \"day\"").is_err());
}
