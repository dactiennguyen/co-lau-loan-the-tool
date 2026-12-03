use super::*;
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
fn text_and_help_are_the_original_strings() {
    let c = cat();
    let mut p = player(79, 0);
    let today = d(2026, 12, 3);
    p.welfare.activity = Activity {
        week: Some(week_of(today)),
        points: 54,
        ..Default::default()
    };
    assert_eq!(
        text(&c, &p, today, 0),
        "Điểm năng động tuần này: 54/100\nHạn mức đổi (cấp 79): 7.000 Xu, cần 7.700 Xu khóa\nTuần này còn 500/500 suất. Hết tuần lúc 00:00 thứ Hai."
    );
    // Tuần sau: điểm về 0, suất theo số đã dùng.
    let next = d(2026, 12, 7);
    assert!(text(&c, &p, next, 12).starts_with("Điểm năng động tuần này: 0/100\n"));
    assert!(text(&c, &p, next, 12).contains("Tuần này còn 488/500 suất."));
    assert_eq!(
        help(&c.activity),
        "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ Hai): Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 nhiệm vụ / ngày); Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm mỗi mốc (quái không quá thấp so với con); Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 điểm (tối đa 4 / ngày). Đủ 100 điểm: đổi Xu khóa lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần chỉ 500 người đổi đầu tiên có suất."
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
        "Chưa đủ 100 điểm năng động (đang có 12)."
    );

    p.welfare.activity.points = 100;
    assert_eq!(
        exchange(&c, &mut p, today, 500, &mut out).unwrap_err(),
        SOLD_OUT
    );
    p.character.xu_khoa = 3_299;
    assert_eq!(
        exchange(&c, &mut p, today, 0, &mut out).unwrap_err(),
        "Không đủ Xu khóa để thực hiện"
    );
    p.character.xu_khoa = 10_000;
    exchange(&c, &mut p, today, 499, &mut out).unwrap();
    assert_eq!((p.character.xu, p.character.xu_khoa), (3_000, 6_700));
    assert!(p.welfare.activity.exchanged);
    assert_eq!(p.welfare.activity.points, 100, "điểm không bị trừ");
    assert_eq!(out.notices, ["Bạn vừa nhận được 3.000 Xu"]);
    assert!(out.character_changed);
    assert_eq!(
        exchange(&c, &mut p, today, 0, &mut out).unwrap_err(),
        ALREADY
    );

    // Tuần sau: phải có lại 100 điểm.
    let next = d(2026, 12, 8);
    assert!(exchange(&c, &mut p, next, 0, &mut out)
        .unwrap_err()
        .starts_with("Chưa đủ 100 điểm năng động (đang có 0)"));

    let mut low = player(9, 10_000);
    low.welfare.activity = Activity {
        week,
        points: 100,
        ..Default::default()
    };
    assert_eq!(
        exchange(&c, &mut low, today, 0, &mut out).unwrap_err(),
        "Cần đạt cấp 10 để đổi."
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
