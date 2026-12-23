use super::*;
use std::sync::Arc;

// 21/11/2026 21:00 giờ Việt Nam (14:00 UTC), giờ Bạch Hổ của BH2.
const NINE_PM: u64 = 1_795_269_600_000;
const MIN: u64 = 60_000;

fn def(hp: u32) -> WorldBossDef {
    WorldBossDef {
        spawn: 9,
        hp,
        daily: None,
        open_mins: 60,
        top: 5,
        tiers: vec![
            BossTier {
                min_level: 1,
                max_level: 50,
                threshold: 30,
                reward: Prize {
                    xu: 100,
                    xu_khoa: 0,
                    items: vec![(1, 1).into()],
                    random: Vec::new(),
                },
                attack: 250,
                defense: 100,
                vial_damage: 30,
            },
            BossTier {
                min_level: 51,
                max_level: u16::MAX,
                threshold: 50,
                reward: Prize {
                    xu: 300,
                    xu_khoa: 0,
                    items: Vec::new(),
                    random: Vec::new(),
                },
                attack: 550,
                defense: 90,
                vial_damage: 100,
            },
        ],
        top_reward: Prize {
            xu: 1_000,
            xu_khoa: 0,
            items: Vec::new(),
            random: Vec::new(),
        },
        rank_rewards: Vec::new(),
        killer_reward: Prize {
            xu: 0,
            xu_khoa: 0,
            items: vec![(2, 3).into()],
            random: Vec::new(),
        },
        vial_max: 3,
    }
}

fn open_pool(hp: u32) -> Pool {
    Pool::new(def(hp), 30, NINE_PM)
}

#[test]
fn hits_clamp_at_zero_and_the_boss_dies_once() {
    let mut p = open_pool(100);
    let s = p.join(1, "An", 10, NINE_PM).unwrap();
    assert_eq!(
        s,
        Joined {
            session: 1,
            hp: 100,
            max_hp: 100,
            attack: 250,
            defense: 100,
        }
    );
    // Bậc 51+: Tấn công, P.Thủ của bậc đó.
    let b = p.join(2, "Bình", 60, NINE_PM).unwrap();
    assert_eq!((b.attack, b.defense), (550, 90));
    let h = p.hit(1, 1, 70, NINE_PM);
    assert_eq!((h.credited, h.hp, h.killed, h.over), (70, 30, false, None));
    let h = p.hit(1, 2, 45, NINE_PM + 1);
    assert_eq!(
        (h.credited, h.hp, h.killed, h.over),
        (30, 0, true, Some(End::Killed))
    );
    let h = p.hit(1, 1, 50, NINE_PM + 2);
    assert_eq!(
        (h.credited, h.killed, h.over),
        (0, false, Some(End::Killed))
    );
    assert_eq!(p.hp_of(1, NINE_PM + 2), Err(End::Killed));
    assert_eq!(p.part(1).unwrap().damage, 70);
    assert_eq!(p.part(2).unwrap().damage, 30);
    let (events, _) = p.tick(NINE_PM + 3);
    let ended: Vec<_> = events
        .iter()
        .filter(|e| matches!(e, Event::Ended { .. }))
        .collect();
    assert_eq!(ended.len(), 1, "đúng một lần boss chết");
    assert!(matches!(
        ended[0],
        Event::Ended { end: End::Killed, killer: Some(k), .. } if k == "Bình"
    ));
    // Bậc cao trước, như s2c/45 gốc "@LoveLove (51-100) và @thuthuy (30-50)".
    let Event::Ended { leaders, .. } = ended[0] else {
        unreachable!()
    };
    assert_eq!(
        leaders,
        &vec![
            BossText::Leader {
                name: "Bình".into(),
                min: 51
            },
            BossText::LeaderRange {
                name: "An".into(),
                min: 1,
                max: 50
            },
        ]
    );
    assert!(p.tick(NINE_PM + 4).0.is_empty());
    assert_eq!(p.last_ended(), 1);
    assert_eq!(
        p.join(3, "Cường", 10, NINE_PM + 5),
        Err(JoinError::Closed {
            opens_at: NINE_PM + 1 + 30_000
        })
    );
}

#[test]
fn concurrent_damage_is_atomic() {
    let mut cat = Catalog::sample();
    cat.world_bosses = vec![WorldBossDef {
        spawn: 1,
        ..def(10_007)
    }];
    let bosses = Arc::new(Bosses::new(&cat, NINE_PM));
    for id in 1..=8 {
        bosses
            .get(1)
            .unwrap()
            .join(id, &format!("P{id}"), 10, NINE_PM)
            .unwrap();
    }
    let threads: Vec<_> = (1..=8i64)
        .map(|id| {
            let b = bosses.clone();
            std::thread::spawn(move || {
                let (mut credited, mut kills) = (0u64, 0);
                for k in 0..1000 {
                    let h = b.get(1).unwrap().hit(1, id, 3 + id as u64, NINE_PM + k);
                    credited += h.credited as u64;
                    kills += h.killed as u32;
                }
                (credited, kills)
            })
        })
        .collect();
    let (total, kills) = threads
        .into_iter()
        .map(|t| t.join().unwrap())
        .fold((0, 0), |a, b| (a.0 + b.0, a.1 + b.1));
    assert_eq!(total, 10_007);
    assert_eq!(kills, 1);
    let pool = bosses.get(1).unwrap();
    assert_eq!(pool.hp, 0);
    let sum: u64 = (1..=8).map(|id| pool.part(id).unwrap().damage).sum();
    assert_eq!(sum, 10_007);
}

#[test]
fn hp_broadcasts_are_throttled_and_the_last_value_arrives() {
    let mut p = open_pool(1_000);
    p.join(1, "An", 10, NINE_PM).unwrap();
    let t = NINE_PM;
    assert_eq!(p.hit(1, 1, 10, t).broadcast.map(|s| s.hp), Some(990));
    assert_eq!(p.hit(1, 1, 10, t + 100).broadcast, None);
    assert_eq!(p.hit(1, 1, 10, t + 200).broadcast, None);
    assert_eq!(p.tick(t + 250).1, None, "chưa tới lúc");
    let s = p.tick(t + HP_EVERY_MS).1.unwrap();
    assert_eq!((s.hp, s.fighting, s.players), (970, 1, 1));
    assert_eq!(p.tick(t + 2 * HP_EVERY_MS).1, None, "không có gì mới");
    p.hit(1, 1, 10, t + 2 * HP_EVERY_MS + 1);
    p.hit(1, 1, 10, t + 2 * HP_EVERY_MS + 2);
    let h = p.hit(1, 1, 5_000, t + 2 * HP_EVERY_MS + 3);
    assert_eq!(h.broadcast.map(|s| s.hp), Some(0));
    assert_eq!(p.tick(t + 10 * HP_EVERY_MS).1, None);
}

#[test]
fn rewards_follow_damage_tiers_top_and_killer() {
    let mut d = def(1_000);
    d.top = 1;
    let mut p = Pool::new(d, 30, NINE_PM);
    let t = NINE_PM;
    for (id, name, level) in [
        (1, "An", 10),
        (2, "Bình", 20),
        (3, "Cường", 60),
        (4, "Dũng", 70),
    ] {
        p.join(id, name, level, t).unwrap();
    }
    p.hit(1, 1, 40, t); // bậc 1, đủ ngưỡng 30
    p.hit(1, 2, 400, t); // bậc 1
    p.hit(1, 3, 20, t); // bậc 2, dưới ngưỡng 50
    p.hit(1, 4, 60, t); // bậc 2, hạng 1
    let h = p.hit(1, 1, 10_000, t + 1); // An kết liễu: còn 480
    assert!(h.killed);
    let due = p.due_payouts(t + 1);
    let get = |id| due.iter().find(|d| d.1 == id).map(|d| d.2.clone());
    let an = get(1).unwrap();
    let join = BossText::TitleJoinRange {
        tier: 1,
        min: 1,
        max: 50,
    };
    assert_eq!(
        an.titles,
        [
            join.clone(),
            BossText::TitleTop { rank: 1, tier: 1 },
            BossText::TitleKiller
        ]
    );
    assert_eq!(
        an.prize,
        Prize {
            xu: 1_100,
            xu_khoa: 0,
            items: vec![(1, 1).into(), (2, 3).into()],
            random: Vec::new(),
        }
    );
    assert_eq!(
        an.gifts.iter().map(|g| g.kind).collect::<Vec<_>>(),
        [GiftKind::Join, GiftKind::Top(1), GiftKind::Killer],
        "mỗi phần quà một thư"
    );
    assert_eq!(an.started, NINE_PM);
    let binh = get(2).unwrap();
    assert_eq!(
        binh.titles,
        [join],
        "hạng 2 bậc 1 khi top = 1: không có quà top"
    );
    assert_eq!(binh.prize.xu, 100);
    assert_eq!(get(3), None, "dưới ngưỡng");
    assert_eq!(get(4).unwrap().prize.xu, 1_300);
    assert_eq!(due.len(), 3);
    assert!(
        p.due_payouts(t + 10 * PAYOUT_RETRY_MS).is_empty(),
        "mỗi phần quà lấy ra một lần"
    );
    p.retry_at(1, 4, get(4).unwrap(), t + 1 + PAYOUT_RETRY_MS);
    assert!(p.due_payouts(t + 2).is_empty());
    assert_eq!(p.due_payouts(t + 1 + PAYOUT_RETRY_MS).len(), 1);
    let cat = Catalog::sample();
    let boss = "Bạch Hổ Thống Lĩnh".to_string();
    assert_eq!(
        an.gifts[0].mail_texts(&boss, NINE_PM),
        (
            BossText::MailJoinTitle { boss: boss.clone() },
            BossText::MailJoinBody {
                boss: boss.clone(),
                day: 21,
                month: 11,
                year: 2026,
                range: "1-50".into()
            }
        )
    );
    let m = an.gifts[0].mail(
        &cat,
        9,
        NINE_PM,
        "Hệ Thống".into(),
        "tiêu đề".into(),
        "nội dung".into(),
    );
    assert_eq!((m.title.as_str(), m.body.as_str()), ("tiêu đề", "nội dung"));
    assert_eq!(m.key, Some(format!("boss:9:{NINE_PM}:join")));
    assert_eq!((m.xu, m.sender.as_str()), (100, "Hệ Thống"));
    assert_eq!((m.items[0].item_id, m.items[0].locked), (1, true));
    assert_eq!(
        an.gifts[1].mail_texts(&boss, NINE_PM).0,
        BossText::MailTopTitle {
            rank: 1,
            boss: boss.clone()
        }
    );
    assert_eq!(
        an.gifts[2].mail_texts(&boss, NINE_PM).0,
        BossText::MailKillerTitle { boss: boss.clone() }
    );
    let k = an.gifts[2].mail(
        &cat,
        9,
        NINE_PM,
        String::new(),
        String::new(),
        String::new(),
    );
    assert_eq!(k.key, Some(format!("boss:9:{NINE_PM}:kill")));
    assert_eq!((k.items[0].item_id, k.items[0].qty), (2, 3));

    let b = p.board(9, 3);
    assert_eq!((b.state, b.session, b.hp, b.max_hp), (1, 1, 0, 1_000));
    let k = b.killer.clone().unwrap();
    assert_eq!((k.name.as_str(), k.tier, k.damage), ("An", 1, 520));
    assert_eq!(b.tiers[0].rows[0].name, "An");
    assert_eq!(b.tiers[1].max_level, 0, "bậc cuối không giới hạn");
    assert_eq!(
        b.tiers[1]
            .rows
            .iter()
            .map(|r| (r.rank, r.name.as_str(), r.damage))
            .collect::<Vec<_>>(),
        [(1, "Dũng", 60), (2, "Cường", 20)]
    );
    assert_eq!(
        b.me,
        Some(Mine {
            tier: 2,
            rank: 2,
            damage: 20,
            reached: false
        })
    );
}

#[test]
fn a_daily_boss_opens_escapes_and_comes_back() {
    let mut d = def(1_000);
    d.daily = Some("21:00".into());
    let mut p = Pool::new(d.clone(), 30, NINE_PM - 60 * MIN);
    assert_eq!(p.phase, Phase::Waiting);
    assert_eq!(
        p.join(1, "An", 10, NINE_PM - MIN),
        Err(JoinError::Closed { opens_at: NINE_PM })
    );
    let (events, _) = p.tick(NINE_PM);
    assert_eq!(events, [Event::Opened { session: 1 }]);
    p.join(1, "An", 10, NINE_PM + MIN).unwrap();
    p.hit(1, 1, 999, NINE_PM + MIN);
    assert_eq!(p.hp_of(1, NINE_PM + 60 * MIN), Err(End::Escaped));
    let (events, _) = p.tick(NINE_PM + 60 * MIN);
    assert!(matches!(
        events[..],
        [Event::Ended {
            end: End::Escaped,
            killer: None,
            ..
        }]
    ));
    assert!(p.due_payouts(NINE_PM + 120 * MIN).is_empty());
    assert_eq!(p.next_open, NINE_PM + 24 * 60 * MIN, "21:00 hôm sau");
    let (events, _) = p.tick(NINE_PM + 24 * 60 * MIN);
    assert_eq!(events, [Event::Opened { session: 2 }]);
    assert_eq!(p.hp, 1_000);
    assert!(p.part(1).is_none(), "phiên mới, bảng mới");
    let mut q = Pool::new(d, 30, NINE_PM + 30 * MIN);
    assert_eq!(q.phase, Phase::Open);
    assert!(
        q.tick(NINE_PM + 30 * MIN).0.is_empty(),
        "mở lúc chạy không báo"
    );
    assert_eq!(q.hp_of(1, NINE_PM + 60 * MIN - 1), Ok(1_000));
    assert_eq!(q.hp_of(1, NINE_PM + 60 * MIN), Err(End::Escaped));
}

#[test]
fn without_a_schedule_the_boss_respawns() {
    let mut p = open_pool(10);
    p.join(1, "An", 10, NINE_PM).unwrap();
    assert!(p.hit(1, 1, 10, NINE_PM).killed);
    assert_eq!(p.board(9, 1).next_open, NINE_PM + 30_000);
    assert_eq!(p.hp_of(1, NINE_PM + 29_999), Err(End::Killed));
    let (events, _) = p.tick(NINE_PM + 30_000);
    assert_eq!(events[1..], [Event::Opened { session: 2 }]);
    assert_eq!(p.hp_of(1, NINE_PM + 30_001), Err(End::Killed));
    assert_eq!(p.hp_of(2, NINE_PM + 30_001), Ok(10));
    assert_eq!(p.hit(1, 1, 5, NINE_PM + 30_002).credited, 0);
    assert_eq!(
        p.join(2, "Bình", 0, NINE_PM + 30_003),
        Err(JoinError::TooLow { min_level: 1 })
    );
}

#[test]
fn the_bach_ho_defaults_are_the_measured_tiers() {
    let d: WorldBossDef = toml::from_str("spawn = 1\nhp = 4000000\ndaily = \"21:00\"").unwrap();
    assert_eq!(d.daily_minute(), Some(Ok(21 * 60)));
    assert_eq!((d.open_mins, d.top), (60, 5));
    let tiers: Vec<_> = d
        .tiers
        .iter()
        .map(|t| (t.min_level, t.max_level, t.threshold))
        .collect();
    assert_eq!(
        tiers,
        [
            (30, 50, 3_000),
            (51, 100, 12_000),
            (101, 150, 30_000),
            (151, u16::MAX, 30_000)
        ]
    );
    assert_eq!(d.tier_of(29), None);
    assert_eq!(d.tier_of(68), Some(2));
    assert_eq!(
        join_title(4, &d.tiers[3]),
        BossText::TitleJoin { tier: 4, min: 151 }
    );
    assert_eq!(
        leader("An".into(), &d.tiers[0]),
        BossText::LeaderRange {
            name: "An".into(),
            min: 30,
            max: 50
        }
    );
    assert_eq!(
        (d.tier_range(2), d.tier_range(4)),
        ("51-100".into(), "151+".into())
    );
    // Đo BH2 (bậc 2): 5.000 Xu khóa + 1 Đá cấp 5.
    assert_eq!(
        d.tiers[1].reward,
        Prize {
            xu: 0,
            xu_khoa: 5_000,
            items: vec![(STONE_5, 1).into()],
            random: Vec::new(),
        }
    );
    let bad = WorldBossDef {
        daily: Some("9h".into()),
        ..d
    };
    assert!(bad.daily_minute().unwrap().is_err());
}

/// Hạng có dòng riêng nhận quà của dòng đó thay quà top chung, tính riêng từng bậc; ngoài `top` không có quà top.
#[test]
fn each_top_rank_can_have_its_own_prize() {
    let xu = |xu| Prize {
        xu,
        ..Prize::default()
    };
    let mut d = def(100_000);
    d.top = 3;
    d.rank_rewards = vec![xu(5_000), xu(3_000)];
    let prizes: Vec<_> = (0..=4).map(|r| d.top_prize(r).map(|p| p.xu)).collect();
    assert_eq!(prizes, [None, Some(5_000), Some(3_000), Some(1_000), None]);

    let mut p = Pool::new(d, 30, NINE_PM);
    for (id, level, damage) in [
        (1, 10, 400),
        (2, 10, 300),
        (3, 10, 200),
        (4, 10, 100),
        (5, 60, 90),
    ] {
        p.join(id, "An", level, NINE_PM).unwrap();
        p.hit(1, id, damage, NINE_PM);
    }
    p.join(6, "Kết", 10, NINE_PM).unwrap();
    assert!(p.hit(1, 6, 100_000, NINE_PM + 1).killed);
    let due = p.due_payouts(NINE_PM + 1);
    let got = |id| due.iter().find(|d| d.1 == id).map(|d| d.2.prize.xu);
    // Quà tham gia bậc 1 là 100 Xu, bậc 2 là 300 Xu; người kết liễu (6) gây nhiều nhất bậc 1.
    assert_eq!(got(6), Some(5_100));
    assert_eq!(got(1), Some(3_100));
    assert_eq!(got(2), Some(1_100), "hạng 3 không có dòng riêng: quà chung");
    assert_eq!(got(3), Some(100), "hạng 4 ngoài top 3");
    assert_eq!(got(5), Some(5_300), "hạng 1 của bậc 2");
}

#[test]
fn rank_prizes_are_checked_and_stay_out_of_old_configs() {
    let mut cat = Catalog::sample();
    let problems = |cat: &Catalog| {
        let mut out = Vec::new();
        config::problems(cat, &mut out);
        out
    };
    let b = WorldBossDef {
        spawn: 1,
        killer_reward: Prize::default(),
        ..def(100)
    };
    cat.world_bosses = vec![b.clone()];
    assert_eq!(problems(&cat), Vec::<String>::new());
    let old = serde_json::to_value(&b).unwrap();
    assert_eq!(old.get("rank_rewards"), None, "không dùng thì không ghi ra");
    assert_eq!(serde_json::from_value::<WorldBossDef>(old).unwrap(), b);

    cat.world_bosses[0].rank_rewards = vec![Prize {
        xu: 0,
        xu_khoa: 0,
        items: vec![(65_000, 0).into()],
        random: Vec::new(),
    }];
    let e = problems(&cat);
    assert_eq!(e.len(), 2, "món không có và số lượng 0: {e:?}");
    cat.world_bosses[0].rank_rewards = vec![Prize::default(); 6];
    let e = problems(&cat);
    assert!(
        e.len() == 1 && e[0].contains("6 hạng nhưng chỉ 5 người"),
        "{e:?}"
    );
}

/// Lệnh quản trị đổi cấu hình: đang mở thì từ chối (trừ lúc khởi động), không mở thì máu và giờ mở theo bản mới.
#[test]
fn set_def_waits_for_the_open_session_and_moves_the_schedule() {
    let mut d = def(1_000);
    d.daily = Some("21:00".into());
    let mut p = Pool::new(d.clone(), 30, NINE_PM + MIN);
    assert_eq!(p.phase, Phase::Open);
    let mut harder = d.clone();
    harder.hp = 5_000;
    assert_eq!(p.set_def(&d, NINE_PM + MIN, false), Ok(false));
    assert!(p
        .set_def(&harder, NINE_PM + MIN, false)
        .unwrap_err()
        .ends_with(BOSS_OPEN));
    assert_eq!(p.def.hp, 1_000);
    // Lúc khởi động: chưa ai đánh, máu theo bản mới.
    assert_eq!(p.set_def(&harder, NINE_PM + MIN, true), Ok(true));
    assert_eq!((p.phase, p.def.hp, p.hp), (Phase::Open, 5_000, 5_000));

    let mut q = Pool::new(d.clone(), 30, NINE_PM - 120 * MIN);
    assert_eq!((q.phase, q.next_open), (Phase::Waiting, NINE_PM));
    let mut later = harder.clone();
    later.daily = Some("22:00".into());
    assert_eq!(q.set_def(&later, NINE_PM - 120 * MIN, false), Ok(true));
    assert_eq!((q.next_open, q.hp), (NINE_PM + 60 * MIN, 5_000));
    // Bỏ lịch hằng ngày lúc đang chờ: mở ngay.
    let mut always = later.clone();
    always.daily = None;
    assert_eq!(q.set_def(&always, NINE_PM - 120 * MIN, false), Ok(true));
    assert_eq!(q.next_open, NINE_PM - 120 * MIN);
}

#[test]
fn set_def_opens_inside_the_new_window_and_keeps_a_finished_session() {
    let mut d = def(1_000);
    d.daily = Some("21:00".into());
    // world.toml 21:00, bản đã lưu 20:00, server chạy lại lúc 20:10: mở luôn phiên hôm nay.
    let mut p = Pool::new(d.clone(), 30, NINE_PM - 50 * MIN);
    assert_eq!(p.phase, Phase::Waiting);
    let mut early = d.clone();
    early.daily = Some("20:00".into());
    assert_eq!(p.set_def(&early, NINE_PM - 50 * MIN, true), Ok(true));
    assert_eq!(p.next_open, NINE_PM - 50 * MIN);
    p.advance(NINE_PM - 50 * MIN);
    assert_eq!((p.phase, p.ends_at()), (Phase::Open, Some(NINE_PM)));

    // Boss vừa chết: đổi máu không làm boss sống lại, cũng không dời lần mở tới.
    let s = p.join(1, "An", 10, NINE_PM - 40 * MIN).unwrap().session;
    p.hit(s, 1, 1_000, NINE_PM - 40 * MIN);
    assert_eq!((p.phase, p.hp), (Phase::Over(End::Killed), 0));
    let next = p.next_open;
    let mut harder = early.clone();
    harder.hp = 9_000;
    assert_eq!(p.set_def(&harder, NINE_PM - 39 * MIN, false), Ok(true));
    assert_eq!((p.hp, p.next_open), (0, next));
    // Bỏ lịch sau khi xong phiên: hồi sinh sau respawn_secs.
    harder.daily = None;
    assert_eq!(p.set_def(&harder, NINE_PM - 39 * MIN, false), Ok(true));
    assert_eq!(p.next_open, NINE_PM - 39 * MIN + 30_000);
}

fn ended_record(events: &[Event]) -> Record {
    events
        .iter()
        .find_map(|e| match e {
            Event::Ended { record, .. } => Some((**record).clone()),
            _ => None,
        })
        .expect("có Event::Ended")
}

#[test]
fn an_ended_session_keeps_the_whole_board_for_history() {
    let mut p = open_pool(1_000_000);
    // 70 người bậc 1 (nhiều hơn BOARD_ROWS), một người bậc 2, một người vào mà chưa đánh.
    for id in 1..=70 {
        p.join(id, &format!("P{id}"), 10, NINE_PM).unwrap();
        p.hit(1, id, id as u64, NINE_PM);
    }
    p.join(100, "Cao", 60, NINE_PM).unwrap();
    p.hit(1, 100, 10, NINE_PM);
    p.join(200, "Ngoi", 10, NINE_PM).unwrap();
    assert_eq!(p.board(9, 0).tiers[0].rows.len(), BOARD_ROWS);
    let left = p.hp as u64;
    p.hit(1, 100, left, NINE_PM + MIN);
    let (events, _) = p.tick(NINE_PM + MIN);
    let rec = ended_record(&events);
    assert_eq!((rec.id, rec.spawn, rec.session), (0, 9, 1));
    assert_eq!((rec.started, rec.ended), (NINE_PM, NINE_PM + MIN));
    assert_eq!((rec.end, rec.hp, rec.max_hp), (End::Killed, 0, 1_000_000));
    assert_eq!(rec.participants, 72, "kể cả người chưa gây sát thương");
    let k = rec.killer.clone().unwrap();
    assert_eq!((k.id, k.tier, k.damage), (100, 2, 10 + left));
    let t1 = &rec.tiers[0];
    assert_eq!(
        (t1.count, t1.rows.len()),
        (70, 70),
        "cả bảng, không cắt ở 64"
    );
    assert_eq!((t1.rows[0].id, t1.rows[0].rank), (70, 1));
    assert_eq!((t1.rows[69].id, t1.rows[69].rank), (1, 70));
    assert!(t1.reached(&t1.rows[0]) && !t1.reached(&t1.rows[69]));

    let s = rec.summary();
    let leaders: Vec<(u8, i64)> = s.leaders.iter().map(|l| (l.tier, l.row.id)).collect();
    assert_eq!(leaders, [(1, 70), (2, 100)]);
    assert_eq!(s.killer, rec.killer);

    let b = rec.board(5);
    assert_eq!((b.state, b.next_open, b.started), (1, 0, NINE_PM));
    assert_eq!(b.tiers[0].rows.len(), 70);
    assert_eq!(
        b.me,
        Some(Mine {
            tier: 1,
            rank: 66,
            damage: 5,
            reached: false
        })
    );
    assert_eq!(rec.board(200).me, None, "vào mà chưa đánh: không có dòng");
}

#[test]
fn an_escaped_session_is_recorded_without_a_killer() {
    let mut d = def(1_000);
    d.daily = Some("21:00".into());
    let mut p = Pool::new(d, 30, NINE_PM);
    p.join(1, "An", 10, NINE_PM).unwrap();
    p.hit(1, 1, 40, NINE_PM);
    let (events, _) = p.tick(NINE_PM + 60 * MIN);
    let rec = ended_record(&events);
    assert_eq!(
        (rec.end, rec.hp, rec.killer.clone()),
        (End::Escaped, 960, None)
    );
    assert_eq!(rec.ended, NINE_PM + 60 * MIN);
    assert_eq!(rec.board(1).state, 2);
    assert_eq!(
        rec.board(1).me.map(|m| (m.rank, m.reached)),
        Some((1, true))
    );
    assert_eq!(End::from_id(End::Escaped.id()), Some(End::Escaped));
    assert_eq!(End::from_id(0), None);
}

#[test]
fn a_session_board_fits_one_frame() {
    let row = |rank: u32| Row {
        rank,
        id: rank as i64,
        name: "abcdefghijklmno".into(),
        level: 99,
        damage: 1_000 - rank as u64,
    };
    let tier = |tier: u8, n: u32| TierBoard {
        tier,
        min_level: 1,
        max_level: 0,
        threshold: 1,
        count: n,
        rows: (1..=n).map(row).collect(),
    };
    let rec = |tiers: Vec<TierBoard>| Record {
        id: 1,
        spawn: 9,
        session: 1,
        started: 0,
        ended: 0,
        end: End::Killed,
        hp: 0,
        max_hp: 1,
        participants: 0,
        killer: None,
        tiers,
    };
    let one = rec(vec![tier(1, 300)]).board(300);
    assert_eq!(one.tiers[0].rows.len(), HISTORY_ROWS);
    assert_eq!(one.tiers[0].count, 300);
    assert_eq!(
        one.me.map(|m| m.rank),
        Some(300),
        "dòng của mình tính trên cả bảng"
    );
    let many = rec((1..=8).map(|t| tier(t, 255)).collect()).board(0);
    let rows: usize = many.tiers.iter().map(|t| t.rows.len()).sum();
    assert!(rows * 39 <= HISTORY_ROW_BYTES, "{rows} dòng");
    assert!(many
        .tiers
        .iter()
        .all(|t| t.rows.len() == many.tiers[0].rows.len()));
}

/// docs/rules/boss.md#luật (Sức đánh): bậc không khai Tấn công, P.Thủ (world.toml, bản sửa của quản trị viên lưu trước 08/12)
/// lấy số mặc định theo `min_level`; khai thì giữ số đã khai.
#[test]
fn a_tier_without_boss_stats_takes_the_level_default() {
    let t: BossTier = serde_json::from_str(r#"{"min_level":101,"threshold":5}"#).unwrap();
    assert_eq!((t.attack, t.defense, t.max_level), (1_200, 100, u16::MAX));
    let t: BossTier =
        serde_json::from_str(r#"{"min_level":1,"threshold":5,"attack":7,"defense":8}"#).unwrap();
    assert_eq!((t.attack, t.defense), (7, 8));
    assert!(serde_json::from_str::<BossTier>(r#"{"min_level":1,"threshold":5,"atk":7}"#).is_err());
    assert_eq!(
        bach_ho_tiers().iter().map(|t| t.attack).collect::<Vec<_>>(),
        [250, 550, 1_200, 2_000]
    );
}

fn vial_hero(sword: bool, bag: &[(u32, u16, bool)]) -> crate::model::Player {
    use crate::model::{BagItem, Character, Equipped, Player};
    Player {
        character: Character {
            id: 1,
            level: 60,
            ..Default::default()
        },
        bag: bag
            .iter()
            .enumerate()
            .map(|(i, &(item_id, qty, locked))| BagItem {
                slot: i as u8,
                item_id,
                qty,
                locked,
                ..Default::default()
            })
            .collect(),
        equipment: if sword {
            vec![Equipped {
                slot: 2,
                item_id: vial::SWORD,
                durability: 1,
                ..Default::default()
            }]
        } else {
            Vec::new()
        },
        ..Default::default()
    }
}

fn boss_notices(out: &crate::action::Outcome) -> Vec<BossNotice> {
    out.notices
        .iter()
        .filter_map(|n| match n {
            crate::action::Notice::Boss(b) => Some(b.clone()),
            _ => None,
        })
        .collect()
}

fn vial_count(p: &crate::model::Player, item: u32, locked: bool) -> u32 {
    p.bag
        .iter()
        .filter(|b| b.item_id == item && b.locked == locked)
        .map(|b| b.qty as u32)
        .sum()
}

/// Tiến độ bình theo người và phiên: sát thương mỗi bình của bậc, tối đa của boss; phiên sau bắt đầu lại.
#[test]
fn vial_progress_is_kept_per_player_and_session() {
    let mut pool = open_pool(1_000);
    let s = pool.join(7, "A", 60, NINE_PM).unwrap().session;
    let v = pool.vial(s, 7).unwrap();
    assert_eq!(
        v,
        vial::Progress {
            damage: 0,
            filled: 0,
            per: 100,
            max: 3
        }
    );
    pool.set_vial(
        s,
        7,
        &vial::Progress {
            damage: 40,
            filled: 2,
            ..v
        },
    );
    assert_eq!(pool.vial(s, 7).map(|v| (v.damage, v.filled)), Some((40, 2)));
    assert_eq!(pool.vial(s + 1, 7), None);
    assert_eq!(pool.vial(s, 8), None);
}

/// Không mang bình rỗng: không tính, không báo. Mang bình mà không mặc Băng Kiếm: báo như game gốc, không dồn sát thương.
#[test]
fn vials_need_an_empty_vial_and_the_ice_sword() {
    let cat = Catalog::builtin();
    let start = vial::Progress {
        damage: 0,
        filled: 0,
        per: 100,
        max: 3,
    };
    let mut p = vial_hero(true, &[]);
    let (mut v, mut out) = (start, crate::action::Outcome::default());
    vial::fill(&cat, &mut p, &mut v, 500, &mut out);
    assert_eq!((v, out.notices.len()), (start, 0));

    let mut p = vial_hero(false, &[(vial::EMPTY, 2, false)]);
    vial::fill(&cat, &mut p, &mut v, 500, &mut out);
    assert_eq!(v, start);
    assert_eq!(
        boss_notices(&out),
        [BossNotice::VialNeedSword {
            sword: "Băng Kiếm".into(),
            vial: "Bình Huyết Linh (Rỗng)".into()
        }]
    );
    assert_eq!(vial_count(&p, vial::EMPTY, false), 2);
}

/// Mỗi `per` sát thương một bình, dồn qua các trận; bình khoá dùng trước và bình đầy giữ khoá; đủ `max` thì thôi.
#[test]
fn damage_fills_vials_up_to_the_cap() {
    let cat = Catalog::builtin();
    let mut p = vial_hero(true, &[(vial::EMPTY, 3, false), (vial::EMPTY, 1, true)]);
    let mut v = vial::Progress {
        damage: 0,
        filled: 0,
        per: 100,
        max: 3,
    };
    let mut out = crate::action::Outcome::default();
    vial::fill(&cat, &mut p, &mut v, 60, &mut out);
    assert_eq!((v.damage, v.filled), (60, 0));
    assert_eq!(
        boss_notices(&out),
        [BossNotice::VialProgress {
            vial: "Bình Huyết Linh (Rỗng)".into(),
            percent: 60
        }]
    );

    let mut out = crate::action::Outcome::default();
    vial::fill(&cat, &mut p, &mut v, 170, &mut out);
    assert_eq!((v.damage, v.filled), (30, 2));
    assert!(out.bag_changed);
    assert_eq!(vial_count(&p, vial::FULL, true), 1);
    assert_eq!(vial_count(&p, vial::FULL, false), 1);
    assert_eq!(vial_count(&p, vial::EMPTY, true), 0);
    assert_eq!(vial_count(&p, vial::EMPTY, false), 2);
    assert_eq!(
        boss_notices(&out),
        [BossNotice::VialFilled {
            vial: "Bình Huyết Linh (Rỗng)".into(),
            count: 2,
            filled: 2,
            max: 3
        }]
    );

    // Đủ cho 4 bình nữa mà chỉ còn 1 bình trong lần này; đủ tối đa thì không dồn nữa.
    let mut out = crate::action::Outcome::default();
    vial::fill(&cat, &mut p, &mut v, 400, &mut out);
    assert_eq!((v.damage, v.filled), (0, 3));
    assert_eq!(vial_count(&p, vial::FULL, false), 2);
    assert_eq!(vial_count(&p, vial::EMPTY, false), 1);
    let mut out = crate::action::Outcome::default();
    vial::fill(&cat, &mut p, &mut v, 400, &mut out);
    assert_eq!((v.damage, v.filled), (0, 3));
    assert_eq!(
        boss_notices(&out),
        [BossNotice::VialsDone {
            vial: "Bình Huyết Linh (Rỗng)".into(),
            max: 3
        }]
    );
}

/// Túi đầy: bình không đổi, sát thương vẫn giữ cho trận sau.
#[test]
fn a_full_bag_keeps_the_damage_for_later() {
    let cat = Catalog::builtin();
    let cap = crate::items::capacity(&crate::model::Character::default());
    let mut bag = vec![(vial::EMPTY, 2, false)];
    bag.extend((1..cap).map(|_| (vial::SWORD, 1, false)));
    let mut p = vial_hero(true, &bag);
    let mut v = vial::Progress {
        damage: 0,
        filled: 0,
        per: 100,
        max: 3,
    };
    let mut out = crate::action::Outcome::default();
    vial::fill(&cat, &mut p, &mut v, 150, &mut out);
    assert_eq!((v.damage, v.filled), (150, 0));
    assert_eq!(vial_count(&p, vial::EMPTY, false), 2);
    assert_eq!(
        boss_notices(&out),
        [BossNotice::VialBagFull {
            vial: "Bình Huyết Linh (Rỗng)".into()
        }]
    );
    // Còn một bình rỗng: đổi tại chỗ, không cần ô mới.
    p.bag[0].qty = 1;
    let mut out = crate::action::Outcome::default();
    vial::fill(&cat, &mut p, &mut v, 0, &mut out);
    assert_eq!((v.damage, v.filled), (50, 1));
    assert_eq!(vial_count(&p, vial::FULL, false), 1);
}

/// Bậc không khai `vial_damage` thì bằng ngưỡng tham gia; Bạch Hổ mặc định tối đa 3 bình.
#[test]
fn vial_damage_defaults_to_the_threshold() {
    let t: BossTier = toml::from_str("min_level = 51\nthreshold = 12000").unwrap();
    assert_eq!(t.vial_damage, 12_000);
    let t: BossTier = toml::from_str("min_level = 51\nthreshold = 12000\nvial_damage = 0").unwrap();
    assert_eq!(t.vial_damage, 0);
    let cat = Catalog::builtin();
    let b = &cat.world_bosses[0];
    assert_eq!(b.vial_max, 3);
    assert!(b.tiers.iter().all(|t| t.vial_damage == t.threshold));
}

fn pick(item: u32, min: u64, max: u64, weight: u32) -> PrizePick {
    PrizePick {
        item,
        min,
        max,
        weight,
        locked: true,
        lock_rate: None,
    }
}

fn draw(picks: &[PrizePick]) -> PrizeDraw {
    PrizeDraw {
        picks: picks.to_vec(),
    }
}

/// Mỗi ô ngẫu nhiên cho đúng một món theo tỉ lệ, số lượng trong khoảng; phần cố định luôn có; khoá lưng chừng thì lúc
/// khoá lúc không.
#[test]
fn a_random_slot_gives_one_pick_with_its_range_and_lock() {
    let half = PrizePick {
        lock_rate: Some(5_000),
        ..pick(2, 2, 3, 30)
    };
    let free = PrizePick {
        locked: false,
        ..pick(1, 1, 1, 0)
    };
    let p = Prize {
        xu: 100,
        xu_khoa: 7,
        items: vec![(1, 1).into()],
        random: vec![draw(&[
            pick(crate::wallet::MONEY_XU, 1_000, 2_000, 60),
            pick(crate::wallet::MONEY_XU_KHOA, 50, 50, 10),
            half,
            free,
        ])],
    };
    let mut rng = Rng::new(7);
    let (mut xu, mut xu_khoa, mut locked, mut unlocked) = (0, 0, 0, 0);
    for _ in 0..2_000 {
        let got = p.rolled(&mut rng);
        assert!(got.random.is_empty(), "quà đã bốc không còn ô ngẫu nhiên");
        assert_eq!(got.items[0], (1, 1).into(), "phần cố định giữ nguyên");
        match (got.xu, got.xu_khoa, got.items.len()) {
            (1_100..=2_100, 7, 1) => xu += 1,
            (100, 57, 1) => xu_khoa += 1,
            (100, 7, 2) => {
                let it = got.items[1];
                assert!(it.item == 2 && (2..=3).contains(&it.qty), "{it:?}");
                if it.locked {
                    locked += 1
                } else {
                    unlocked += 1
                }
            }
            other => panic!("không phải đúng một món của ô: {other:?} {got:?}"),
        }
    }
    // Tỉ lệ 60 / 10 / 30, món tỉ lệ 0 không bao giờ ra; nửa số món khoá.
    assert!((1_100..=1_300).contains(&xu), "Xu {xu}");
    assert!((140..=260).contains(&xu_khoa), "Xu khóa {xu_khoa}");
    assert!(
        (520..=680).contains(&(locked + unlocked)),
        "món {locked}+{unlocked}"
    );
    assert!(
        locked > 200 && unlocked > 200,
        "khoá {locked}, không khoá {unlocked}"
    );

    // Số lượng trải đều cả khoảng, kể cả hai đầu.
    let range = Prize {
        random: vec![draw(&[pick(crate::wallet::MONEY_XU, 5, 8, 1)])],
        ..Prize::default()
    };
    let seen: std::collections::BTreeSet<u64> =
        (0..200).map(|_| range.rolled(&mut rng).xu).collect();
    assert_eq!(seen.into_iter().collect::<Vec<_>>(), [5, 6, 7, 8]);
}

/// Boss chết: mỗi người bốc riêng, thư mang đúng món đã bốc (lấy lại lần nữa vẫn món đó); quà chỉ có ô ngẫu nhiên vẫn gửi.
#[test]
fn winners_roll_their_own_random_prize_once() {
    let mut d = def(100_000);
    d.top = 5;
    d.top_reward = Prize {
        random: vec![draw(&[pick(crate::wallet::MONEY_XU, 1, 1_000_000, 1)])],
        ..Prize::default()
    };
    d.killer_reward = Prize::default();
    let mut p = Pool::new(d, 30, NINE_PM);
    for id in 1..=5 {
        p.join(id, "An", 10, NINE_PM).unwrap();
        p.hit(1, id, 100 + id as u64, NINE_PM);
    }
    p.join(6, "Kết", 10, NINE_PM).unwrap();
    assert!(p.hit(1, 6, 100_000, NINE_PM + 1).killed);
    let due = p.due_payouts(NINE_PM + 1);
    assert_eq!(due.len(), 6);
    let mut tops = Vec::new();
    for (_, id, a) in &due {
        let top: Vec<_> = a
            .gifts
            .iter()
            .filter(|g| matches!(g.kind, GiftKind::Top(_)))
            .collect();
        // Người hạng 6 (id 1, ít sát thương nhất) ngoài top 5.
        assert_eq!(top.len(), usize::from(*id != 1), "id {id}");
        for g in top {
            assert!(g.prize.random.is_empty() && g.prize.items.is_empty());
            assert!((1..=1_000_000).contains(&g.prize.xu), "{:?}", g.prize);
            // Quà tham gia bậc 1 là 100 Xu: tổng hiện ở BossReward là đúng tổng các thư.
            assert_eq!(a.prize.xu, g.prize.xu + 100);
            let m = g.mail(
                &Catalog::sample(),
                9,
                a.started,
                "".into(),
                "".into(),
                "".into(),
            );
            assert_eq!(m.xu, g.prize.xu);
            tops.push(g.prize.xu);
        }
    }
    tops.sort_unstable();
    tops.dedup();
    assert!(tops.len() >= 4, "mỗi người bốc riêng: {tops:?}");
}

#[test]
fn random_slots_are_checked_and_stay_out_of_old_configs() {
    let mut cat = Catalog::sample();
    let problems = |cat: &Catalog| {
        let mut out = Vec::new();
        config::problems(cat, &mut out);
        out
    };
    let b = WorldBossDef {
        spawn: 1,
        ..def(100)
    };
    cat.world_bosses = vec![b.clone()];
    assert_eq!(problems(&cat), Vec::<String>::new());
    let old = serde_json::to_value(&b).unwrap();
    assert_eq!(
        old["top_reward"].get("random"),
        None,
        "không dùng thì không ghi ra"
    );

    // Dạng khai: thiếu min, max, weight, locked thì 1, 1, 1, khoá.
    let json = r#"{"xu": 5, "random": [{"picks": [{"item": 40, "min": 10, "max": 20, "weight": 3}, {"item": 2, "lock_rate": 2500}]}]}"#;
    let parsed: Prize = serde_json::from_str(json).unwrap();
    let short = PrizePick {
        lock_rate: Some(2_500),
        ..pick(2, 1, 1, 1)
    };
    assert_eq!(parsed.random, [draw(&[pick(40, 10, 20, 3), short])]);
    assert!(!Prize {
        xu: 0,
        ..parsed.clone()
    }
    .is_empty());
    cat.world_bosses[0].top_reward = parsed.clone();
    assert_eq!(problems(&cat), Vec::<String>::new());
    let back = serde_json::to_value(&cat.world_bosses[0]).unwrap();
    assert_eq!(
        serde_json::from_value::<WorldBossDef>(back).unwrap(),
        cat.world_bosses[0]
    );

    let bad = |random: Vec<PrizeDraw>| {
        let mut c = Catalog::sample();
        c.world_bosses = vec![b.clone()];
        c.world_bosses[0].killer_reward = Prize {
            random,
            ..Prize::default()
        };
        problems(&c)
    };
    let one = |k: PrizePick| bad(vec![draw(&[k])]);
    let has = |e: Vec<String>, what: &str| {
        assert!(
            e.len() == 1 && e[0].contains(what),
            "cần một lỗi có \"{what}\": {e:?}"
        );
    };
    has(bad(vec![draw(&[])]), "ô ngẫu nhiên 1: cần từ 1 tới");
    has(
        bad(vec![draw(&[pick(1, 1, 1, 1)]), draw(&[pick(1, 1, 1, 0)])]),
        "ô ngẫu nhiên 2: tỉ lệ các món đều bằng 0",
    );
    has(one(pick(65_000, 1, 1, 1)), "vật phẩm 65000 không có");
    has(
        one(pick(crate::wallet::MONEY_KIM, 1, 1, 1)),
        "không nhận Kim",
    );
    has(one(pick(1, 0, 1, 1)), "1 ≤ ít nhất ≤ nhiều nhất");
    has(one(pick(1, 5, 4, 1)), "1 ≤ ít nhất ≤ nhiều nhất");
    has(one(pick(1, 1, 65_536, 1)), "≤ 65535");
    // Món Xu quá trần: sai cả khoảng số lượng lẫn tổng quà.
    let e = one(pick(40, 1, crate::data::XU_MAX + 1, 1));
    assert!(
        e.len() == 2 && e.iter().any(|x| x.contains("nhiều nhất")),
        "{e:?}"
    );
    has(
        one(PrizePick {
            lock_rate: Some(10_001),
            ..pick(1, 1, 1, 1)
        }),
        "lock_rate 0–10000",
    );
    has(
        one(PrizePick {
            lock_rate: Some(0),
            ..pick(41, 1, 1, 1)
        }),
        "tiền không đặt lock_rate",
    );
    has(
        bad(vec![draw(&[pick(1, 1, 1, 1)]); 21]),
        "kể cả ô ngẫu nhiên",
    );
    // Xu cố định cộng món Xu lớn nhất của các ô không được quá trần.
    let mut c = Catalog::sample();
    c.world_bosses = vec![b.clone()];
    c.world_bosses[0].killer_reward = Prize {
        xu: crate::data::XU_MAX - 10,
        random: vec![draw(&[pick(40, 1, 11, 1), pick(41, 1, 500, 1)])],
        ..Prize::default()
    };
    let e = problems(&c);
    assert!(e.len() == 1 && e[0].contains("quà quá"), "{e:?}");
}
