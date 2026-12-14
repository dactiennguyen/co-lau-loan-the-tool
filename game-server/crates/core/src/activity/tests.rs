use super::*;
use crate::action::Notice;
use crate::model::Character;

fn cat() -> Catalog {
    let mut c = Catalog::builtin();
    assert_eq!(c.activity.npc, 102, "world.toml có [activity] ở Hương Lão");
    c.activity = ActivityRules {
        npc: 102,
        ..Default::default()
    };
    c
}

fn d(year: i32, month: u32, day: u32) -> Date {
    Date { year, month, day }
}

fn player(level: u16, xu_khoa: u64) -> Player {
    Player {
        character: Character {
            id: 31,
            name: "Ttuananh".into(),
            level,
            xu_khoa,
            ..Default::default()
        },
        ..Default::default()
    }
}

#[test]
fn days_round_trip_and_weeks_start_on_monday() {
    for n in [-800_000_i64, -1, 0, 1, 20_000, 20_789, 2_000_000] {
        assert_eq!(Date::from_days(n).days(), n);
    }
    assert_eq!(d(1970, 1, 1).days(), 0);
    // 03/12/2026 là thứ Năm; tuần bắt đầu thứ Hai 30/11.
    assert_eq!(week_of(d(2026, 12, 3)), d(2026, 11, 30));
    assert_eq!(week_of(d(2026, 11, 30)), d(2026, 11, 30));
    assert_eq!(
        week_of(d(2026, 12, 6)),
        d(2026, 11, 30),
        "Chủ nhật còn tuần cũ"
    );
    assert_eq!(week_of(d(2026, 12, 7)), d(2026, 12, 7));
    assert_eq!(week_of(d(2027, 1, 2)), d(2026, 12, 28), "qua năm");
}

#[test]
fn limit_matches_the_three_measurements() {
    let r = ActivityRules::default();
    assert_eq!(limit(&r, 31), (3_000, 3_300));
    assert_eq!(limit(&r, 79), (7_000, 7_700));
    assert_eq!(limit(&r, 105), (10_000, 11_000));
    assert_eq!(limit(&r, 9), (0, 0));
}

#[test]
fn text_and_help_carry_the_numbers() {
    let c = cat();
    let mut p = player(79, 0);
    let today = d(2026, 12, 3);
    p.welfare.activity = Activity {
        week: Some(week_of(today)),
        points: 54,
        ..Default::default()
    };
    // Câu: crates/i18n texts_unchanged.
    let menu = |points, left| ActivityNotice::Menu {
        points,
        need: 100,
        level: 79,
        xu: "7.000".into(),
        cost: "7.700".into(),
        left,
        slots: 500,
    };
    assert_eq!(text(&c, &p, today, 0), menu(54, 500));
    // Tuần sau: điểm về 0, suất theo số đã dùng.
    let next = d(2026, 12, 7);
    assert_eq!(text(&c, &p, next, 12), menu(0, 488));
    assert_eq!(
        help(&c),
        ActivityNotice::Help {
            quest_points: 5,
            quest_max: 3,
            steps: "10 / 20 / 30".into(),
            win_points: 2,
            boss_level: 30,
            boss_points: 3,
            need: 100,
            slots: 500,
        }
    );
}

#[test]
fn points_from_quests_wins_and_boss() {
    let r = ActivityRules {
        npc: 102,
        ..Default::default()
    };
    let mut a = Activity::default();
    let mon = d(2026, 11, 30);
    for _ in 0..3 {
        assert_eq!(quest_rewarded(&r, &mut a, mon), 5);
    }
    assert_eq!(quest_rewarded(&r, &mut a, mon), 0, "tối đa 3 lần một ngày");
    assert_eq!(a.points, 15);

    let mut got = 0;
    for _ in 0..35 {
        got += battle_won(&r, &mut a, mon, true);
    }
    assert_eq!(got, 6, "mốc 10, 20, 30");
    assert_eq!(battle_won(&r, &mut a, mon, false), 0);
    assert_eq!(
        a.wins, 30,
        "quá mốc cuối thì thôi đếm; trận quái quá thấp không đếm"
    );

    assert!(!boss_due(&r, &a, mon, 29), "dưới cấp 30");
    assert_eq!(boss_joined(&r, &mut a, mon, 29), 0);
    assert_eq!(boss_joined(&r, &mut a, mon, 30), 3);
    assert_eq!(boss_joined(&r, &mut a, mon, 30), 0, "một lần một ngày");
    assert_eq!(a.points, 24);

    // Hôm sau: bộ đếm ngày về 0, điểm tuần giữ.
    let tue = d(2026, 12, 1);
    assert!(boss_due(&r, &a, tue, 30));
    assert_eq!(quest_rewarded(&r, &mut a, tue), 5);
    assert_eq!((a.points, a.quests, a.wins, a.boss), (29, 1, 0, false));
    // Tuần sau: điểm về 0.
    assert_eq!(battle_won(&r, &mut a, d(2026, 12, 7), true), 0);
    assert_eq!((a.points, a.wins), (0, 1));

    // Không quá `need`.
    a.points = 98;
    assert_eq!(quest_rewarded(&r, &mut a, d(2026, 12, 7)), 2);
    assert_eq!(a.points, 100);

    // Tắt: không cộng gì.
    let off = ActivityRules::default();
    let mut b = Activity::default();
    assert_eq!(quest_rewarded(&off, &mut b, mon), 0);
    assert_eq!(b, Activity::default());
}

#[test]
fn exchange_rules() {
    let c = cat();
    let today = d(2026, 12, 3);
    let week = Some(week_of(today));
    let mut out = Outcome::default();

    let mut p = player(31, 10_000);
    p.welfare.activity = Activity {
        week,
        points: 12,
        ..Default::default()
    };
    assert_eq!(
        exchange(&c, &mut p, today, 0, &mut out).unwrap_err(),
        GameError::from(ActivityError::NotEnough {
            need: 100,
            have: 12
        })
    );

    p.welfare.activity.points = 100;
    assert_eq!(
        exchange(&c, &mut p, today, 500, &mut out).unwrap_err(),
        GameError::from(ActivityError::SoldOut)
    );
    p.character.xu_khoa = 3_299;
    assert_eq!(
        exchange(&c, &mut p, today, 0, &mut out).unwrap_err(),
        GameError::from(crate::action::CommonError::NoMoney {
            currency: crate::wallet::Currency::XuKhoa
        })
    );
    p.character.xu_khoa = 10_000;
    exchange(&c, &mut p, today, 499, &mut out).unwrap();
    assert_eq!((p.character.xu, p.character.xu_khoa), (3_000, 6_700));
    assert!(p.welfare.activity.exchanged);
    assert_eq!(p.welfare.activity.points, 100, "điểm không bị trừ");
    assert_eq!(
        out.notices,
        [Notice::from(ActivityNotice::Exchanged {
            xu: "3.000".into()
        })]
    );
    assert!(out.character_changed);
    assert_eq!(
        exchange(&c, &mut p, today, 0, &mut out).unwrap_err(),
        GameError::from(ActivityError::Already)
    );

    // Tuần sau: phải có lại 100 điểm.
    let next = d(2026, 12, 8);
    assert_eq!(
        exchange(&c, &mut p, next, 0, &mut out).unwrap_err(),
        GameError::from(ActivityError::NotEnough { need: 100, have: 0 })
    );

    let mut low = player(9, 10_000);
    low.welfare.activity = Activity {
        week,
        points: 100,
        ..Default::default()
    };
    assert_eq!(
        exchange(&c, &mut low, today, 0, &mut out).unwrap_err(),
        GameError::from(ActivityError::LevelTooLow)
    );
}

#[test]
fn config_problems() {
    let mut c = cat();
    let mut out = Vec::new();
    problems(&c, &mut out);
    assert!(out.is_empty(), "{out:?}");
    c.activity = ActivityRules {
        npc: 999_999,
        label: " ".into(),
        need: 0,
        slots: 0,
        win_steps: vec![10, 10],
        xu_per_10_levels: 0,
        cost_percent: 0,
        quest_points: 5_000,
        ..Default::default()
    };
    problems(&c, &mut out);
    assert_eq!(
        out,
        [
            "activity: NPC 999999 không có",
            "activity: label phải có, tối đa 100 ký tự",
            "activity: need cần 1–10000",
            "activity: slots cần 1–1000000",
            "activity: điểm mỗi lần tối đa 1000",
            "activity: win_steps phải tăng dần, mỗi mốc 1–1000",
            "activity: xu_per_10_levels cần 1–1000000000",
            "activity: cost_percent cần 1–1000",
        ]
    );
    assert!(Catalog::parse(&format!(
        "{}\n[activity]\nnpc = 102\nfoo = 1\n",
        crate::data::SAMPLE
    ))
    .is_err());
}

/// Dòng mặc định của world.toml: 5 Đá cấp 5 khoá, 50 điểm, 1 lần mỗi người, 500 suất mỗi tuần.
fn stone() -> ActivityItem {
    ActivityItem {
        item: 415,
        qty: 5,
        locked: true,
        points: 50,
        xu: 0,
        weekly: 1,
        slots: 500,
    }
}

fn with_items(items: Vec<ActivityItem>) -> Catalog {
    let mut c = cat();
    c.activity.items = items;
    c
}

#[test]
fn world_toml_has_the_project_set_item_row() {
    let c = Catalog::builtin();
    assert_eq!(c.activity.items, [stone()]);
    let mut out = Vec::new();
    problems(&c, &mut out);
    assert!(out.is_empty(), "{out:?}");
}

#[test]
fn rows_map_exchange_items_help_close() {
    // Không có dòng vật phẩm: như game gốc 0 Đổi Xu, 1 Cách tính điểm, 2 Đóng.
    assert_eq!(row(0, 0), Some(Row::Exchange));
    assert_eq!(row(0, 1), Some(Row::Help));
    assert_eq!(row(0, 2), Some(Row::Close));
    assert_eq!(row(0, 3), None);
    // Hai dòng: 0 Đổi Xu, 1–2 vật phẩm, 3 Cách tính điểm, 4 Đóng.
    assert_eq!(row(2, 1), Some(Row::Item(0)));
    assert_eq!(row(2, 2), Some(Row::Item(1)));
    assert_eq!(row(2, 3), Some(Row::Help));
    assert_eq!(row(2, 4), Some(Row::Close));
    assert_eq!(row(2, 5), None);
    for n in 0..5 {
        for i in 0..=(n as u8 + 2) {
            assert_eq!(index(n, row(n, i).unwrap()), i);
        }
    }
    let c = with_items(vec![stone()]);
    assert_eq!(
        rows(&c),
        [
            ActivityNotice::RowExchange,
            ActivityNotice::RowItem {
                qty: 5,
                item: "Đá cấp 5".into(),
                price: ActivityPrice::Points { points: 50 },
            },
            ActivityNotice::RowHelp,
            ActivityNotice::RowClose,
        ]
    );
}

#[test]
fn menu_and_help_show_items_when_configured() {
    let c = with_items(vec![stone()]);
    let today = d(2026, 12, 3);
    let mut p = player(79, 0);
    p.welfare.activity = Activity {
        week: Some(week_of(today)),
        points: 74,
        spent: 50,
        ..Default::default()
    };
    assert_eq!(
        text(&c, &p, today, 0),
        ActivityNotice::MenuItems {
            points: 74,
            need: 100,
            level: 79,
            xu: "7.000".into(),
            cost: "7.700".into(),
            left: 500,
            slots: 500,
            spend: 24,
        }
    );
    let ActivityNotice::HelpItems { items, need, .. } = help(&c) else {
        panic!("{:?}", help(&c));
    };
    assert_eq!(need, 100);
    assert_eq!(
        items.items(),
        [&ActivityLine {
            qty: 5,
            item: "Đá cấp 5".into(),
            price: ActivityPrice::Points { points: 50 },
            weekly: 1,
            slots: "500".into(),
        }]
    );
}

#[test]
fn item_exchange_spends_points_and_keeps_the_xu_exchange() {
    let row = ActivityItem {
        weekly: 2,
        ..stone()
    };
    let c = with_items(vec![row]);
    let today = d(2026, 12, 3);
    let week = Some(week_of(today));
    let mut p = player(31, 10_000);
    p.welfare.activity = Activity {
        week,
        points: 100,
        ..Default::default()
    };
    let mut out = Outcome::default();
    exchange_item(&c, &mut p, today, &row, 0, &mut out).unwrap();
    let a = &p.welfare.activity;
    assert_eq!((a.points, a.spent, balance(a)), (100, 50, 50));
    assert_eq!(a.items, [(415, 1)]);
    assert_eq!(items::count(&p.bag, 415), 5);
    assert!(p.bag.iter().all(|b| b.locked), "món khoá theo dòng");
    assert!(out.bag_changed);
    assert!(!out.character_changed, "không tốn Xu thì ví không đổi");
    assert_eq!(
        out.notices,
        [Notice::from(ActivityNotice::ItemExchanged {
            qty: 5,
            item: "Đá cấp 5".into(),
            price: ActivityPrice::Points { points: 50 },
            left: 50,
        })]
    );

    // Điểm đã kiếm chạm trần: điểm đã tiêu không kiếm lại được trong tuần.
    assert_eq!(
        quest_rewarded(&c.activity, &mut p.welfare.activity, today),
        0
    );
    assert_eq!(balance(&p.welfare.activity), 50);

    // Đổi Xu vẫn xét điểm đã kiếm (100), không xét điểm còn.
    let mut out = Outcome::default();
    exchange(&c, &mut p, today, 0, &mut out).unwrap();
    assert!(p.welfare.activity.exchanged);

    exchange_item(&c, &mut p, today, &row, 1, &mut out).unwrap();
    assert_eq!(balance(&p.welfare.activity), 0);
    assert_eq!(p.welfare.activity.items, [(415, 2)]);
    // Hết điểm còn (và cũng hết 2 lượt tuần): thiếu điểm xét trước.
    let before = p.clone();
    assert_eq!(
        exchange_item(&c, &mut p, today, &row, 2, &mut out).unwrap_err(),
        GameError::from(ActivityError::NoPoints { cost: 50, left: 0 })
    );
    assert_eq!(p, before, "từ chối thì không đổi gì");
}

#[test]
fn item_exchange_limits() {
    let row = stone();
    let c = with_items(vec![row]);
    let today = d(2026, 12, 3);
    let week = Some(week_of(today));
    let mut out = Outcome::default();
    let mut p = player(31, 0);
    p.welfare.activity = Activity {
        week,
        points: 49,
        ..Default::default()
    };
    assert_eq!(
        exchange_item(&c, &mut p, today, &row, 0, &mut out).unwrap_err(),
        GameError::from(ActivityError::NoPoints { cost: 50, left: 49 })
    );
    p.welfare.activity.points = 100;
    // Cả server hết suất.
    assert_eq!(
        exchange_item(&c, &mut p, today, &row, 500, &mut out).unwrap_err(),
        GameError::from(ActivityError::ItemSoldOut {
            item: "Đá cấp 5".into()
        })
    );
    // Túi đầy: không trừ điểm, không ghi lượt.
    let full = p.clone();
    p.bag = (0..42)
        .map(|slot| crate::model::BagItem {
            slot,
            item_id: 415,
            qty: 999,
            ..Default::default()
        })
        .collect();
    let bag = p.bag.clone();
    assert_eq!(
        exchange_item(&c, &mut p, today, &row, 0, &mut out).unwrap_err(),
        GameError::from(crate::action::CommonError::FullBag)
    );
    assert_eq!(
        (&p.bag, &p.welfare.activity),
        (&bag, &full.welfare.activity)
    );
    p.bag.clear();
    // Dòng đã sửa sau khi menu mở (giá khác, hay không còn): không đổi theo dòng cũ.
    let old = ActivityItem { points: 40, ..row };
    assert_eq!(
        exchange_item(&c, &mut p, today, &old, 0, &mut out).unwrap_err(),
        GameError::from(ActivityError::Stale)
    );
    exchange_item(&c, &mut p, today, &row, 499, &mut out).unwrap();
    // Một lần mỗi người mỗi tuần.
    assert_eq!(
        exchange_item(&c, &mut p, today, &row, 0, &mut out).unwrap_err(),
        GameError::from(ActivityError::ItemWeekly { max: 1 })
    );
    // Tuần mới: điểm đã kiếm, đã tiêu, lượt đều về 0.
    let next = d(2026, 12, 7);
    let a = current(&p.welfare.activity, next);
    assert_eq!((a.points, a.spent, a.items.len()), (0, 0, 0));
    p.welfare.activity.points = 100;
    p.welfare.activity.week = Some(week_of(next));
    p.welfare.activity.spent = 0;
    p.welfare.activity.items.clear();
    exchange_item(&c, &mut p, next, &row, 0, &mut out).unwrap();
    // Tắt: không đổi được.
    let mut off = c.clone();
    off.activity.npc = 0;
    assert_eq!(
        exchange_item(&off, &mut p, next, &row, 0, &mut out).unwrap_err(),
        GameError::from(ActivityError::Closed)
    );
}

#[test]
fn item_exchange_with_xu_spends_points_and_xu() {
    let row = ActivityItem {
        xu: 10_000,
        ..stone()
    };
    let c = with_items(vec![row]);
    let today = d(2026, 12, 3);
    let mut p = player(31, 50_000);
    p.character.xu = 9_999;
    p.welfare.activity = Activity {
        week: Some(week_of(today)),
        points: 100,
        ..Default::default()
    };
    // Thiếu Xu (Xu khóa không thay được): không đổi gì.
    let before = p.clone();
    let mut out = Outcome::default();
    assert_eq!(
        exchange_item(&c, &mut p, today, &row, 0, &mut out).unwrap_err(),
        GameError::from(crate::action::CommonError::NoMoney {
            currency: Currency::Xu
        })
    );
    assert_eq!(p, before);
    // Túi đầy khi đủ Xu: không trừ Xu.
    p.character.xu = 25_000;
    p.bag = (0..42)
        .map(|slot| crate::model::BagItem {
            slot,
            item_id: 415,
            qty: 999,
            ..Default::default()
        })
        .collect();
    let full = p.clone();
    assert_eq!(
        exchange_item(&c, &mut p, today, &row, 0, &mut out).unwrap_err(),
        GameError::from(crate::action::CommonError::FullBag)
    );
    assert_eq!(p, full);
    p.bag.clear();
    exchange_item(&c, &mut p, today, &row, 0, &mut out).unwrap();
    assert_eq!((p.character.xu, p.character.xu_khoa), (15_000, 50_000));
    assert_eq!(balance(&p.welfare.activity), 50);
    assert_eq!(items::count(&p.bag, 415), 5);
    assert!(out.bag_changed && out.character_changed);
    assert_eq!(
        out.notices,
        [Notice::from(ActivityNotice::ItemExchanged {
            qty: 5,
            item: "Đá cấp 5".into(),
            price: ActivityPrice::PointsXu {
                points: 50,
                xu: "10.000".into(),
            },
            left: 50,
        })]
    );
    assert_eq!(
        rows(&c)[1],
        ActivityNotice::RowItem {
            qty: 5,
            item: "Đá cấp 5".into(),
            price: ActivityPrice::PointsXu {
                points: 50,
                xu: "10.000".into(),
            },
        }
    );
}

#[test]
fn a_new_week_resets_spent_points_and_item_counts() {
    let c = with_items(vec![stone()]);
    let mon = d(2026, 11, 30);
    let mut a = Activity {
        week: Some(mon),
        points: 100,
        spent: 50,
        items: vec![(415, 1)],
        exchanged: true,
        ..Default::default()
    };
    assert_eq!(quest_rewarded(&c.activity, &mut a, d(2026, 12, 7)), 5);
    assert_eq!(
        (a.points, a.spent, a.items.len(), a.exchanged),
        (5, 0, 0, false)
    );
}

#[test]
fn item_problems() {
    let row = stone();
    let check = |items: Vec<ActivityItem>| {
        let c = with_items(items);
        let mut out = Vec::new();
        problems(&c, &mut out);
        out
    };
    assert!(check(vec![row]).is_empty());
    assert_eq!(
        check(vec![
            ActivityItem {
                item: 999_999,
                ..row
            },
            ActivityItem {
                qty: 0,
                points: 0,
                weekly: 0,
                slots: 0,
                ..row
            },
            ActivityItem {
                qty: 1000,
                points: 101,
                xu: crate::data::XU_MAX + 1,
                weekly: WEEKLY_MAX + 1,
                slots: 1_000_001,
                ..row
            },
        ]),
        [
            "activity: items[0] (món 999999): món không có",
            "activity: items[1] (món 415): qty cần 1–999",
            "activity: items[1] (món 415): points cần 1–100 (need)",
            "activity: items[1] (món 415): weekly cần 1–1000",
            "activity: items[1] (món 415): slots cần 1–1000000",
            "activity: items[2] (món 415): trùng món với dòng trước",
            "activity: items[2] (món 415): qty cần 1–999",
            "activity: items[2] (món 415): points cần 1–100 (need)",
            "activity: items[2] (món 415): xu cần 0–1000000000000",
            "activity: items[2] (món 415): weekly cần 1–1000",
            "activity: items[2] (món 415): slots cần 1–1000000",
        ]
    );
    let many: Vec<ActivityItem> = Catalog::builtin()
        .items
        .iter()
        .filter(|d| d.stack >= 1)
        .take(ITEMS_MAX + 1)
        .map(|d| ActivityItem {
            item: d.id,
            qty: 1,
            ..row
        })
        .collect();
    assert_eq!(check(many), ["activity: items tối đa 20 dòng"]);
    // Trường lạ trong một dòng bị từ chối.
    assert!(Catalog::parse(&format!(
        "{}\n[activity]\nnpc = 102\n[[activity.items]]\nitem = 415\nqty = 1\npoints = 1\nweekly = 1\nslots = 1\nfoo = 1\n",
        crate::data::SAMPLE
    ))
    .is_err());
    // Dòng không có `xu`: 0, và ghi lại cũng không có (bản sửa cũ so vẫn bằng).
    let old: ActivityItem = serde_json::from_value(serde_json::json!(
        {"item": 415, "qty": 5, "locked": true, "points": 50, "weekly": 1, "slots": 500}
    ))
    .unwrap();
    assert_eq!(old, stone());
    let v = serde_json::to_value(old).unwrap();
    assert!(v.get("xu").is_none(), "{v}");
    let paid = serde_json::to_value(ActivityItem { xu: 7, ..old }).unwrap();
    assert_eq!(paid["xu"], 7);
}
