use super::*;

fn net(character_id: i64, item_id: u32, source: &str, hour: i64, day: i64) -> MoneyNet {
    MoneyNet {
        character_id,
        item_id,
        source: source.into(),
        hour,
        day,
    }
}

#[test]
fn codes_round_trip() {
    for r in AlertRule::all() {
        assert_eq!(AlertRule::from_code(r.code()), Some(r));
    }
    for s in Severity::all() {
        assert_eq!(Severity::from_code(s.code()), Some(s));
        assert_eq!(Severity::from_level(s.level()), s);
    }
    for s in AlertStatus::all() {
        assert_eq!(AlertStatus::from_code(s.code()), Some(s));
    }
    assert_eq!(AlertRule::from_code("x"), None);
}

#[test]
fn default_rules_pass_their_checks() {
    let cat = Catalog::builtin();
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
    let mut bad = cat.clone();
    bad.alerts.scan_minutes = 0;
    bad.alerts.lucky_max_p = 1.5;
    bad.alerts.same_ip_ignore = vec![" ".into()];
    let mut out = Vec::new();
    problems(&bad, &mut out);
    assert_eq!(out.len(), 3, "{out:?}");
}

#[test]
fn money_fires_on_game_sources_and_transfers_separately() {
    let r = AlertRules::default();
    let rows = vec![
        // 1: Xu nhặt được 6 triệu trong giờ: vượt 5 triệu/giờ.
        net(1, MONEY_XU, "battle", 3_000_000, 3_000_000),
        net(1, MONEY_XU, "pickup", 3_000_000, 3_000_000),
        // 2: chỉ quản trị viên thêm: không tính.
        net(2, MONEY_XU, "admin", 900_000_000, 900_000_000),
        // 3: nhận 25 triệu qua Chợ trời trong ngày: chỉ Chuyển tiền.
        net(3, MONEY_XU, "market", 0, 25_000_000),
        // 4: bình thường.
        net(4, MONEY_XU, "battle", 100_000, 900_000),
        // 5: Lượng 20.000 trong ngày: gấp 4 lần ngưỡng ngày → Cao.
        net(5, MONEY_LUONG, "welfare", 0, 20_000),
    ];
    let found = money(&r, &rows);
    let got: Vec<(AlertRule, i64, Severity)> = found
        .iter()
        .map(|f| (f.rule, f.character_id, f.severity))
        .collect();
    assert_eq!(
        got,
        [
            (AlertRule::Money, 1, Severity::Medium),
            (AlertRule::Transfer, 3, Severity::Low),
            (AlertRule::Money, 5, Severity::High),
        ]
    );
    let e = &found[0].evidence;
    assert_eq!(e["windows"][0]["hours"], 1);
    assert_eq!(e["windows"][0]["net"], 6_000_000);
    assert_eq!(e["sources"].as_array().unwrap().len(), 2);
    // Ngưỡng 0 là tắt.
    let off = AlertRules {
        xu_hour: 0,
        xu_day: 0,
        ..r
    };
    assert!(money(&off, &rows[..1]).is_empty());
}

fn gain(character_id: i64, level: u16, exp: i64) -> ExpGain {
    ExpGain {
        character_id,
        level,
        exp,
    }
}

#[test]
fn exp_rate_compares_with_others_in_the_band() {
    let r = AlertRules::default();
    // Mười người cấp 30–34 ~10.000 EXP, một người 100.000.
    let mut rows: Vec<ExpGain> = (1..=10)
        .map(|i| gain(i, 31 + (i % 5) as u16, 9_000 + i * 200))
        .collect();
    rows.push(gain(99, 32, 100_000));
    let found = exp_rate(&r, &rows);
    assert_eq!(found.len(), 1);
    assert_eq!(found[0].character_id, 99);
    assert_eq!(found[0].evidence["sample"], 10);
    assert_eq!(found[0].evidence["levelFrom"], 31);
    assert_eq!(found[0].severity, Severity::High);
    // Thiếu người so: im.
    assert!(exp_rate(&r, &rows[5..]).is_empty());
    // Mọi người như nhau: im (dù nhóm đủ người).
    let small = AlertRules {
        exp_min_sample: 5,
        ..r.clone()
    };
    assert!(exp_rate(&small, &rows[..10]).is_empty());
    // Nhóm cấp khác không so với nhau.
    let mut other = rows[..10].to_vec();
    other.push(gain(98, 80, 100_000));
    assert!(exp_rate(&r, &other).is_empty());
}

#[test]
fn tail_is_exact_for_small_and_close_for_large() {
    // 3 lần 50%: P(X ≥ 2) = 4/8.
    assert!((tail_at_least(&[(3, 0.5)], 2) - 0.5).abs() < 1e-12);
    assert_eq!(tail_at_least(&[(3, 0.5)], 0), 1.0);
    assert_eq!(tail_at_least(&[(3, 0.5)], 4), 0.0);
    // 20 lần 10% mà thành công cả 20: 1e-20.
    assert!((tail_at_least(&[(20, 0.1)], 20) / 1e-20 - 1.0).abs() < 1e-9);
    // Xấp xỉ chuẩn: 10.000 lần 50%, X ≥ 5.000 ≈ 0,5.
    let p = tail_at_least(&[(10_000, 0.5)], 5_000);
    assert!((p - 0.5).abs() < 0.01, "{p}");
}

fn rated(character_id: i64, rate: u32, rows: u64, successes: u64) -> RatedGroup {
    RatedGroup {
        character_id,
        kind: ActionKind::Upgrade,
        rate,
        rows,
        successes,
    }
}

#[test]
fn lucky_fires_only_on_improbable_streaks() {
    let r = AlertRules::default();
    let rows = vec![
        // 1: 30 lần 20% mà 25 lần được.
        rated(1, 20, 30, 25),
        // 2: đúng kỳ vọng.
        rated(2, 20, 100, 21),
        // 3: may mà ít lần quá.
        rated(3, 10, 5, 5),
        // 4: tỉ lệ 100% không tính.
        rated(4, 100, 50, 50),
    ];
    let found = lucky(&r, &rows);
    assert_eq!(found.len(), 1);
    assert_eq!(found[0].character_id, 1);
    assert_eq!(found[0].severity, Severity::High);
    assert_eq!(found[0].evidence["successes"], 25);
    assert!(found[0].evidence["p"].as_f64().unwrap() < 1e-7);
}

#[test]
fn same_ip_reports_both_sides() {
    let r = AlertRules::default();
    let t = IpTrade {
        from: 1,
        from_name: "A".into(),
        to: 2,
        to_name: "B".into(),
        via: TradeVia::Market,
        count: 1,
        xu: 1_000,
        items: 0,
        ips: vec!["1.2.3.4".into()],
        last_at: 7,
    };
    let found = same_ip(&r, std::slice::from_ref(&t));
    assert_eq!(found.len(), 2);
    assert_eq!(found[0].evidence["partners"][0]["characterId"], 2);
    assert_eq!(found[1].evidence["partners"][0]["name"], "A");
    assert_eq!(found[0].severity, Severity::Medium);
    let many = IpTrade {
        via: TradeVia::Mail,
        count: 5,
        items: 9,
        ..t.clone()
    };
    assert_eq!(same_ip(&r, &[t.clone(), many])[0].severity, Severity::High);
    let strict = AlertRules {
        same_ip_min_trades: 2,
        ..r
    };
    assert!(same_ip(&strict, &[t]).is_empty());
}

#[test]
fn ignored_alerts_absorb_the_same_evidence_only() {
    assert!(continues(AlertStatus::New, 0, u64::MAX, 1));
    assert!(continues(AlertStatus::Seen, 0, u64::MAX, 1));
    assert!(continues(AlertStatus::Ignored, 100, 150, 60));
    assert!(!continues(AlertStatus::Ignored, 100, 200, 60));
    assert_eq!(
        status_after(AlertStatus::Seen, Severity::Medium, Severity::High),
        AlertStatus::New
    );
    assert_eq!(
        status_after(AlertStatus::Ignored, Severity::Medium, Severity::High),
        AlertStatus::Ignored
    );
    assert_eq!(
        status_after(AlertStatus::Seen, Severity::High, Severity::Medium),
        AlertStatus::Seen
    );
}
