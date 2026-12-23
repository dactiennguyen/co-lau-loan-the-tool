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
    bad.alerts.auto_fast_ms = 6_000;
    let mut out = Vec::new();
    problems(&bad, &mut out);
    assert_eq!(out.len(), 4, "{out:?}");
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
        // 5: Kim 20.000 trong ngày: gấp 4 lần ngưỡng ngày → Cao.
        net(5, MONEY_KIM, "welfare", 0, 20_000),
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
        kim: 30,
        items: 0,
        ips: vec!["1.2.3.4".into()],
        last_at: 7,
    };
    let found = same_ip(&r, std::slice::from_ref(&t));
    assert_eq!(found.len(), 2);
    assert_eq!(found[0].evidence["partners"][0]["characterId"], 2);
    assert_eq!(found[1].evidence["partners"][0]["name"], "A");
    assert_eq!(
        (
            found[0].evidence["marketXu"].clone(),
            found[0].evidence["marketKim"].clone()
        ),
        (serde_json::json!(1_000), serde_json::json!(30)),
        "Kim không cộng vào Xu"
    );
    assert_eq!(found[0].severity, Severity::Medium);
    let many = IpTrade {
        via: TradeVia::Mail,
        count: 5,
        items: 9,
        ..t.clone()
    };
    assert_eq!(same_ip(&r, &[t.clone(), many])[0].severity, Severity::High);
    // Một lần bán đồ rác giá Kim cao giữa hai nick cùng IP: Cao theo transfer_kim_day, dưới ngưỡng thì vẫn Trung bình.
    let kim = |kim| IpTrade { kim, ..t.clone() };
    assert_eq!(
        same_ip(&r, &[kim(r.transfer_kim_day)])[0].severity,
        Severity::High
    );
    assert_eq!(
        same_ip(&r, &[kim(r.transfer_kim_day - 1)])[0].severity,
        Severity::Medium
    );
    let off = AlertRules {
        transfer_kim_day: 0,
        ..r.clone()
    };
    assert_eq!(
        same_ip(&off, &[kim(1_000_000)])[0].severity,
        Severity::Medium,
        "0 = tắt ngưỡng Kim"
    );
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

#[test]
fn pace_has_min_median_and_spread() {
    assert_eq!(Pace::of(&[]), None);
    let p = Pace::of(&[300, 100, 200]).unwrap();
    assert_eq!(
        (p.actions, p.min_ms, p.median_ms, p.sd_ms),
        (3, 100, 200, 82)
    );
    // Số chẵn lần: trung bình hai số giữa; đều tuyệt đối thì lệch 0.
    assert_eq!(Pace::of(&[1000, 1000, 1200, 1200]).unwrap().median_ms, 1100);
    assert_eq!(Pace::of(&[40; 6]).unwrap().sd_ms, 0);
}

fn pace(character_id: i64, battles: u64, fast: u64, regular: u64) -> PaceGroup {
    PaceGroup {
        character_id,
        battles,
        fast,
        regular,
        auto: 0,
        best_median_ms: 20,
        avg_median_ms: 40,
        min_ms: 5,
        last_at: 1,
        ..PaceGroup::default()
    }
}

#[test]
fn fast_actions_needs_enough_fast_or_regular_battles() {
    let r = AlertRules::default();
    let rows = [
        pace(1, 30, 10, 0),
        pace(2, 30, 9, 9),
        pace(3, 40, 0, 30),
        pace(4, 50, 35, 0),
    ];
    let found = fast_actions(&r, &rows);
    let ids: Vec<(i64, Severity)> = found.iter().map(|f| (f.character_id, f.severity)).collect();
    assert_eq!(
        ids,
        vec![
            (1, Severity::Medium),
            (3, Severity::High),
            (4, Severity::High)
        ]
    );
    assert_eq!(found[0].evidence["fast"], 10);
    // Ngưỡng ms 0 tắt kiểm đó.
    let off = AlertRules {
        fast_react_ms: 0,
        ..AlertRules::default()
    };
    let ids: Vec<i64> = fast_actions(&off, &rows)
        .iter()
        .map(|f| f.character_id)
        .collect();
    assert_eq!(ids, vec![3]);
}

#[test]
fn auto_fast_needs_enough_fast_auto_battles() {
    let r = AlertRules::default();
    let g = |id, auto_fast| PaceGroup {
        character_id: id,
        auto_battles: 40,
        auto_fast,
        auto_best_median_ms: 320,
        auto_avg_median_ms: 800,
        ..PaceGroup::default()
    };
    let rows = [g(1, 9), g(2, 10), g(3, 0)];
    let found = auto_fast(&r, &rows);
    let ids: Vec<(i64, Severity)> = found.iter().map(|f| (f.character_id, f.severity)).collect();
    assert_eq!(ids, vec![(2, Severity::High)]);
    assert_eq!(found[0].rule, AlertRule::AutoFast);
    assert_eq!(found[0].evidence["fastMs"], 900);
    assert_eq!(found[0].evidence["avgMedianMs"], 800);
    // Trận tay nhanh không vào luật tự động, và ngược lại.
    assert!(fast_actions(&r, &rows).is_empty());
    assert!(auto_fast(&r, &[pace(4, 30, 30, 0)]).is_empty());
    // 0 là tắt.
    let off = AlertRules {
        auto_fast_ms: 0,
        ..AlertRules::default()
    };
    assert!(auto_fast(&off, &rows).is_empty());
}

#[test]
fn move_reject_and_nonstop_use_their_thresholds() {
    let r = AlertRules::default();
    let sum = |id, count| RejectSum {
        character_id: id,
        count,
        speed: count,
        maps: vec![3],
        ..RejectSum::default()
    };
    let found = move_reject(&r, &[sum(1, 59), sum(2, 60), sum(3, 200)]);
    let ids: Vec<(i64, Severity)> = found.iter().map(|f| (f.character_id, f.severity)).collect();
    assert_eq!(ids, vec![(2, Severity::Medium), (3, Severity::High)]);
    assert_eq!(found[0].evidence["maps"], json!([3]));
    // Bước do mạng lag không tính; đồng hồ chạy nhanh thì báo dù không bước nào bị chặn.
    let lagging = RejectSum {
        lag: 161,
        ..sum(4, 220)
    };
    let fast_clock = |id, clock| RejectSum {
        clock,
        clock_percent: 200,
        ..sum(id, 0)
    };
    let found = move_reject(&r, &[lagging, fast_clock(5, 1), fast_clock(6, 2)]);
    assert_eq!(found.len(), 1);
    assert_eq!(
        (found[0].character_id, found[0].severity),
        (6, Severity::Medium)
    );
    assert_eq!(found[0].evidence["clockPercent"], 200);

    let run = |id, hours: u64| PlayRun {
        character_id: id,
        from: 1_000,
        to: 1_000 + hours * HOUR_MS,
        battles: 100,
    };
    let found = nonstop(&r, &[run(1, 7), run(2, 8), run(3, 24)]);
    let ids: Vec<(i64, Severity)> = found.iter().map(|f| (f.character_id, f.severity)).collect();
    assert_eq!(ids, vec![(2, Severity::Low), (3, Severity::Medium)]);
    assert_eq!(found[0].evidence["hours"], 8.0);
    let off = AlertRules {
        nonstop_hours: 0,
        move_min_rejects: 0,
        move_min_clock: 0,
        ..AlertRules::default()
    };
    assert!(nonstop(&off, &[run(3, 24)]).is_empty());
    assert!(move_reject(&off, &[sum(3, 200), fast_clock(6, 9)]).is_empty());
}

#[test]
fn play_runs_split_on_long_breaks_and_keep_the_longest() {
    let m = 60_000;
    let battles = [
        // Nhân vật 1: 0–30 phút liền, nghỉ 20 phút, rồi 50–60.
        (1, 0, 10 * m),
        (1, 12 * m, 20 * m),
        (1, 25 * m, 30 * m),
        (1, 50 * m, 60 * m),
        // Nhân vật 2: trận dài bao trận ngắn: đoạn vẫn tính tới lúc kết thúc muộn nhất.
        (2, 0, 40 * m),
        (2, 5 * m, 6 * m),
        (2, 45 * m, 46 * m),
    ];
    let runs = play_runs(&battles, 10 * m);
    assert_eq!(
        runs,
        vec![
            PlayRun {
                character_id: 1,
                from: 0,
                to: 30 * m,
                battles: 3
            },
            PlayRun {
                character_id: 2,
                from: 0,
                to: 46 * m,
                battles: 3
            },
        ]
    );
}

#[test]
fn pace_counts_moves_earlier_than_the_animation() {
    // Hoạt cảnh tối thiểu 2400 ms, lề 300: 2099 là sớm (thiếu 301), 2100 thì không.
    let ms = [2_099, 2_100, 900, 5_000];
    let floors = [2_400, 2_400, 2_400, 320];
    let p = Pace::of(&ms).unwrap().with_early(&ms, &floors, 300);
    assert_eq!((p.early, p.early_gap_ms), (2, 1_500));
    // Thiếu sàn (trận đo trước khi có sàn) thì không tính.
    let p = Pace::of(&ms).unwrap().with_early(&ms, &[], 300);
    assert_eq!((p.early, p.early_gap_ms), (0, 0));
}

#[test]
fn shown_floor_of_one_mob_turn_is_2_4_seconds() {
    let ticks = shown::PLAYER_MOVE + shown::MOB_MOVE + shown::TURN_BACK;
    assert_eq!(ticks * shown::TICK_MS, 2_400);
}

#[test]
fn too_early_needs_enough_early_moves() {
    let r = AlertRules::default();
    let g = |id, early| EarlySum {
        character_id: id,
        battles: 120,
        moves: 900,
        early,
        max_gap_ms: 1_350,
        last_at: 7,
    };
    let rows = [g(1, 299), g(2, 300), g(3, 0)];
    let found = too_early(&r, &rows);
    let ids: Vec<(i64, Severity)> = found.iter().map(|f| (f.character_id, f.severity)).collect();
    assert_eq!(ids, vec![(2, Severity::High)]);
    assert_eq!(found[0].rule, AlertRule::TooEarly);
    assert_eq!(found[0].evidence["early"], 300);
    assert_eq!(found[0].evidence["minMoves"], 300);
    assert_eq!(found[0].evidence["marginMs"], 300);
    assert_eq!(found[0].evidence["maxGapMs"], 1_350);
    let off = AlertRules {
        too_early_min_moves: 0,
        ..AlertRules::default()
    };
    assert!(too_early(&off, &rows).is_empty());
    assert_eq!(AlertRule::from_code("too_early"), Some(AlertRule::TooEarly));
}

#[test]
fn percentile_disc_matches_postgres() {
    let v: Vec<u64> = (1..=10).collect();
    assert_eq!(percentile_disc(&v, 0.5), 5);
    assert_eq!(percentile_disc(&v, 0.9), 9);
    assert_eq!(percentile_disc(&[7], 0.9), 7);
    assert_eq!(percentile_disc(&[], 0.9), 0);
    assert_eq!(percentile_disc(&[1, 2, 3], 0.9), 3);
}

#[test]
fn gap_stats_counts_rests_between_manual_battles() {
    // Nhân vật 1: 4 trận, nghỉ 2 s, 3 s, rồi trận chồng lên (bỏ), rồi nghỉ 61 s (quá 60 s: bỏ).
    // Nhân vật 2: 1 trận, không có lần nghỉ.
    let b = [
        (1, 0, 10_000),
        (1, 12_000, 20_000),
        (1, 23_000, 30_000),
        (1, 29_000, 40_000),
        (1, 101_000, 110_000),
        (2, 0, 5_000),
    ];
    let s = gap_stats(&b, GAP_MAX_MS, 1);
    assert_eq!(
        s,
        vec![GapStat {
            character_id: 1,
            gaps: 2,
            p50_ms: 2_000,
            p90_ms: 3_000,
            last_at: 110_000,
        }]
    );
    assert!(gap_stats(&b, GAP_MAX_MS, 3).is_empty());
}

#[test]
fn gap_regular_needs_enough_short_even_rests() {
    let r = AlertRules::default();
    let g = |id, gaps, p90_ms| GapStat {
        character_id: id,
        gaps,
        p50_ms: 2_400,
        p90_ms,
        last_at: 9,
    };
    // Số đo production 12/12: bot 2,9 s và 9,3 s; người chơi nhiều nhất 12,8 s trở lên.
    let rows = [
        g(1, 4_588, 2_921),
        g(2, 3_343, 9_348),
        g(3, 576, 16_046),
        g(4, 499, 2_000),
        g(5, 500, 11_000),
    ];
    let found = gap_regular(&r, &rows);
    let ids: Vec<(i64, Severity)> = found.iter().map(|f| (f.character_id, f.severity)).collect();
    assert_eq!(ids, vec![(1, Severity::High), (2, Severity::Medium)]);
    assert_eq!(found[0].rule, AlertRule::GapRegular);
    assert_eq!(found[0].evidence["p90Ms"], 2_921);
    assert_eq!(found[0].evidence["maxP90Ms"], 11_000);
    assert_eq!(found[0].evidence["minGaps"], 500);
    let off = AlertRules {
        gap_min_battles: 0,
        ..AlertRules::default()
    };
    assert!(gap_regular(&off, &rows).is_empty());
    assert_eq!(
        AlertRule::from_code("gap_regular"),
        Some(AlertRule::GapRegular)
    );
}

#[test]
fn no_device_needs_many_manual_battles() {
    let r = AlertRules::default();
    let g = |id, battles| NoDeviceSum {
        character_id: id,
        battles,
        last_report_at: 0,
        last_at: 5,
    };
    let rows = [g(1, 999), g(2, 1_000), g(3, 3_000)];
    let found = no_device(&r, &rows);
    let ids: Vec<(i64, Severity)> = found.iter().map(|f| (f.character_id, f.severity)).collect();
    assert_eq!(ids, vec![(2, Severity::Medium), (3, Severity::High)]);
    assert_eq!(found[0].rule, AlertRule::NoDevice);
    assert_eq!(found[0].evidence["minBattles"], 1_000);
    assert_eq!(found[0].evidence["lastReportAt"], 0);
    let off = AlertRules {
        no_device_min_battles: 0,
        ..AlertRules::default()
    };
    assert!(no_device(&off, &rows).is_empty());
    assert_eq!(AlertRule::from_code("no_device"), Some(AlertRule::NoDevice));
}

#[test]
fn gap_p90_ms_is_validated() {
    for (v, ok) in [(999, false), (1_000, true), (60_000, true), (60_001, false)] {
        let mut cat = Catalog::builtin();
        cat.alerts.gap_p90_ms = v;
        let mut out = Vec::new();
        problems(&cat, &mut out);
        assert_eq!(out.iter().any(|p| p.contains("gap_p90_ms")), !ok, "{v}");
    }
}
