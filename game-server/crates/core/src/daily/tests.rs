use super::*;
use crate::data::XU_MAX;
use crate::model::{Character, Daily};

const DAY: Date = Date {
    year: 2026,
    month: 11,
    day: 29,
};
const NEXT: Date = Date {
    year: 2026,
    month: 11,
    day: 30,
};

fn cat() -> Catalog {
    Catalog::sample()
}

fn player(cat: &Catalog, level: u16) -> Player {
    let n = cat.npc(cat.daily.npc).unwrap();
    Player {
        character: Character {
            id: 7,
            element: 1,
            level,
            hp: 60,
            map: n.map,
            x: n.x + 40,
            y: n.y,
            ..Default::default()
        },
        ..Default::default()
    }
}

fn accept(cat: &Catalog, p: &mut Player, today: Date) -> Result<Outcome, GameError> {
    let mut out = Outcome::default();
    act(cat, p, cat.daily.npc, ACCEPT, today, &mut out).map(|()| out)
}

fn hold(cat: &Catalog, p: &mut Player, kind: DailyKind) {
    let def = cat.daily.quests.iter().find(|q| q.kind == kind).unwrap();
    p.daily.quest = Some(DailyQuest {
        quest_id: def.id,
        level: p.character.level,
        progress: 0,
        target: def.target(p.character.level),
    });
}

#[test]
fn rewards_follow_the_measured_tiers() {
    // world.toml: bảng mốc chủ game chọn (admin production 12/12), 3 mốc cấp 10 / 20 / 30, quá mốc cuối nội suy tiếp theo
    // hai mốc cuối. Game gốc [Đo] (nhật ký app): cấp 31–36 → 727 EXP, 590 Xu khóa; 45–47 → 993, 700; 81–85 → 1.740,
    // 1.010; 60 → 1.367, 855.
    let d = &Catalog::builtin().daily;
    let pair = |lv: u16| {
        let r = d.reward(lv);
        assert_eq!(r.xu, 0, "bảng chủ game không có Xu thường");
        (r.exp, r.xu_khoa)
    };
    for lv in [31, 32, 33, 36, 39] {
        assert_eq!(pair(lv), (2000, 10000), "cấp {lv}");
    }
    assert_eq!(pair(20), (1000, 4000));
    assert_eq!(pair(45), (3000, 16000));
    assert_eq!(pair(47), (3000, 16000));
    assert_eq!(pair(85), (7000, 40000));
    assert_eq!(pair(60), (5000, 28000));
    assert_eq!(pair(1), pair(10));
    assert_eq!(pair(10), (500, 2000));
    let (e100, x100) = pair(100);
    assert!(e100 > 7000 && x100 > 40000);
}

#[test]
fn plain_xu_follows_the_same_tiers_and_is_paid_as_xu() {
    // Chủ game thêm 12/12: mỗi mốc có thêm Xu thường (`plain_xu`), nội suy như Xu khóa; thiếu trong bảng thì 0.
    let mut cat = cat();
    cat.daily.rewards = vec![
        DailyReward {
            level: 10,
            exp: 100,
            xu: 1000,
            plain_xu: 1000,
        },
        DailyReward {
            level: 30,
            exp: 300,
            xu: 3000,
            plain_xu: 5000,
        },
    ];
    let d = &cat.daily;
    assert_eq!(
        d.reward(10),
        DailyPay {
            exp: 100,
            xu_khoa: 1000,
            xu: 1000
        }
    );
    assert_eq!(
        d.reward(20),
        DailyPay {
            exp: 200,
            xu_khoa: 2000,
            xu: 3000
        }
    );
    assert_eq!(d.reward(30).xu, 5000);

    let mut p = player(&cat, 25);
    hold(&cat, &mut p, DailyKind::UseItem);
    let mut out = Outcome::default();
    for _ in 0..3 {
        used_item(&cat, &mut p, &mut out);
    }
    let mut out = Outcome::default();
    act(&cat, &mut p, 102, COMPLETE, DAY, &mut out).unwrap();
    // Cấp 25 → bậc 20: 200 EXP, 2.000 Xu khóa, 3.000 Xu; dòng Xu sau dòng Xu khóa.
    match &out.daily[..] {
        [News::Done { rewards, .. }] => assert_eq!(
            rewards[1..],
            [
                Notice::from(DailyNotice::RewardXuKhoa { xu: 2000 }),
                Notice::from(DailyNotice::RewardXu { xu: 3000 })
            ]
        ),
        other => panic!("{other:?}"),
    }
    assert_eq!((p.character.xu, p.character.xu_khoa), (3000, 2000));
    let old: DailyReward = toml::from_str("level = 10\nexp = 1\nxu = 2").unwrap();
    assert_eq!(old.plain_xu, 0, "bảng cũ không có plain_xu vẫn đọc được");
    cat.daily.rewards[0].plain_xu = XU_MAX + 1;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.iter().any(|m| m.contains("quá lớn")), "{out:?}");
}

#[test]
fn coin_target_grows_with_the_level() {
    // Đo: Nhặt xu cần 500 + 50 × cấp Xu khóa.
    let d = DailyDef {
        id: 113,
        name: "Nhặt xu".into(),
        text: "Thu thập %d xu khóa từ đánh quái".into(),
        kind: DailyKind::Xu,
        count: 500,
        per_level: 50,
        enabled: true,
    };
    for (lv, t) in [(31, 2050), (32, 2100), (44, 2700), (45, 2750), (70, 4000)] {
        assert_eq!(d.target(lv), t);
    }
    assert_eq!(
        d.describe(218, 2100),
        "Thu thập 218/2100 xu khóa từ đánh quái"
    );
}

#[test]
fn three_per_day_cancel_still_counts_and_midnight_resets() {
    let cat = cat();
    let mut p = player(&cat, 12);
    let m = menu(&cat, &p, 102, DAY).unwrap();
    assert_eq!(
        (m.text(), m.actions.clone()),
        (
            DailyNotice::Menu {
                taken: 0,
                per_day: 3
            },
            vec![(ACCEPT, DailyNotice::AcceptLabel)]
        )
    );
    for n in 1..=3u8 {
        let out = accept(&cat, &mut p, DAY).unwrap();
        assert_eq!(out.notices, [Notice::from(DailyNotice::Accepted)]);
        assert!(matches!(out.daily[..], [News::Quest(_)]));
        assert_eq!(
            menu(&cat, &p, 102, DAY).unwrap().actions,
            [(CANCEL, DailyNotice::CancelLabel)]
        );
        assert_eq!(
            accept(&cat, &mut p, DAY).unwrap_err(),
            GameError::from(DailyError::HasQuest)
        );
        let mut out = Outcome::default();
        act(&cat, &mut p, 102, CANCEL, DAY, &mut out).unwrap();
        assert_eq!(out.daily, [News::None]);
        assert_eq!(out.notices, [Notice::from(DailyNotice::Cancelled)]);
        assert_eq!(taken_today(&p, DAY), n);
    }
    assert_eq!(
        accept(&cat, &mut p, DAY).unwrap_err(),
        GameError::from(DailyError::TakenAll {
            taken: 3,
            per_day: 3
        })
    );
    assert_eq!(menu(&cat, &p, 102, NEXT).unwrap().taken, 0);
    accept(&cat, &mut p, NEXT).unwrap();
    assert_eq!((p.daily.day, p.daily.taken), (Some(NEXT), 1));
}

#[test]
fn the_npc_must_be_the_daily_one_and_near() {
    let cat = cat();
    let mut p = player(&cat, 5);
    assert_eq!(
        menu(&cat, &p, 1, DAY).unwrap_err(),
        GameError::from(DailyError::NotDailyNpc)
    );
    p.character.x += 400;
    assert!(matches!(
        menu(&cat, &p, 102, DAY).unwrap_err(),
        GameError::Daily(DailyError::ComeCloser { .. })
    ));
    assert!(accept(&cat, &mut p, DAY).is_err());
    assert_eq!(p.daily, Daily::default(), "từ chối thì không tốn lượt");
}

#[test]
fn progress_counts_only_the_held_kind_and_stops_at_the_target() {
    let cat = cat();
    let mob = cat.mob(1).unwrap().clone();
    let mut boss = mob.clone();
    boss.boss = true;

    let mut p = player(&cat, 10);
    hold(&cat, &mut p, DailyKind::UseItem);
    let mut out = Outcome::default();
    battle_won(&cat, &mut p, &boss, true, &mut out);
    picked_xu_khoa(&cat, &mut p, 40, &mut out);
    assert!(
        out.daily.is_empty(),
        "thắng trận, nhặt Xu khóa không tính cho Sử dụng vật phẩm"
    );
    for _ in 0..5 {
        used_item(&cat, &mut p, &mut out);
    }
    assert_eq!(
        out.daily,
        [1, 2, 3].map(|n| News::Progress {
            progress: n,
            target: 3
        })
    );

    let mut p = player(&cat, 10);
    hold(&cat, &mut p, DailyKind::Xu);
    let target = p.daily.quest.unwrap().target;
    let mut out = Outcome::default();
    battle_won(&cat, &mut p, &mob, true, &mut out);
    picked_xu_khoa(&cat, &mut p, 0, &mut out);
    assert!(
        out.daily.is_empty(),
        "chỉ thắng trận, chưa nhặt Xu khóa thì không tính"
    );
    picked_xu_khoa(&cat, &mut p, 30, &mut out);
    used_item(&cat, &mut p, &mut out);
    assert_eq!(
        out.daily,
        [News::Progress {
            progress: 30,
            target
        }]
    );
    picked_xu_khoa(&cat, &mut p, 1_000_000, &mut out);
    assert_eq!(p.daily.quest.unwrap().progress, target);

    let mut p = player(&cat, 10);
    hold(&cat, &mut p, DailyKind::Boss);
    let mut out = Outcome::default();
    battle_won(&cat, &mut p, &mob, true, &mut out);
    assert!(
        out.daily.is_empty(),
        "quái thường không tính cho Tiêu diệt Boss"
    );
    battle_won(&cat, &mut p, &boss, false, &mut out);
    assert_eq!(
        out.daily,
        [News::Progress {
            progress: 1,
            target: 1
        }]
    );
}

#[test]
fn completing_pays_by_the_level_when_taken() {
    let cat = cat();
    let mut p = player(&cat, 12);
    hold(&cat, &mut p, DailyKind::UseItem);
    let mut out = Outcome::default();
    assert_eq!(
        act(&cat, &mut p, 102, COMPLETE, DAY, &mut out).unwrap_err(),
        GameError::from(DailyError::NotDone {
            what: "Sử dụng 0/3 vật phẩm trong trận đấu".into()
        })
    );
    for _ in 0..3 {
        used_item(&cat, &mut p, &mut out);
    }
    assert_eq!(
        menu(&cat, &p, 102, DAY).unwrap().actions,
        [
            (COMPLETE, DailyNotice::CompleteLabel),
            (CANCEL, DailyNotice::CancelLabel)
        ]
    );
    p.character.level = 25;
    let DailyPay {
        exp, xu_khoa: xu, ..
    } = cat.daily.reward(12);
    let mut out = Outcome::default();
    act(&cat, &mut p, 102, COMPLETE, DAY, &mut out).unwrap();
    assert_eq!(
        out.daily,
        [News::Done {
            name: "Sử dụng vật phẩm".into(),
            rewards: vec![
                Notice::from(CommonNotice::RewardExp { exp }),
                Notice::from(DailyNotice::RewardXuKhoa { xu })
            ]
        }]
    );
    assert_eq!(
        (p.character.xu, p.character.xu_khoa),
        (0, xu),
        "thưởng Xu khóa"
    );
    assert_eq!(p.daily.quest, None);
    assert!(out.character_changed);
    assert_eq!(
        p.welfare.activity,
        Default::default(),
        "sample-world tắt Điểm năng động"
    );

    // Có [activity]: mỗi lần nhận thưởng cộng điểm năng động (docs/rules/activity.md).
    let mut on = cat.clone();
    on.activity.npc = 102;
    hold(&on, &mut p, DailyKind::UseItem);
    for _ in 0..3 {
        used_item(&on, &mut p, &mut out);
    }
    act(&on, &mut p, 102, COMPLETE, DAY, &mut Outcome::default()).unwrap();
    assert_eq!(
        (p.welfare.activity.points, p.welfare.activity.quests),
        (5, 1)
    );
}
