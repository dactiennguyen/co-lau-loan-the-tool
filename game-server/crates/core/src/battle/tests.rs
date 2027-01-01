use super::*;
use crate::data::Catalog;

fn player() -> Fighter {
    Fighter {
        hp: 100,
        max_hp: 100,
        mp: 0,
        max_mp: 100,
        rage: 0,
        level: 1,
        attack: 20,
        defense: 0,
        accuracy: 1_000_000,
        evasion: 0,
        crit: 0,
        heart: 3.0,
        yin: 2.0,
        peach: 5.0,
        ..Fighter::default()
    }
}

fn swords(n: u32, b: &Battle, double: bool) -> u32 {
    let h = hit3(&b.player, &b.mob, &BattleRules::default());
    round(n as f64 * h / 3.0 * if double { 2.0 } else { 1.0 }).max(1)
}

#[test]
fn hit3_matches_the_measured_hits() {
    let r = BattleRules::default();
    let f = |level, attack, defense| Fighter {
        level,
        attack,
        defense,
        ..player()
    };
    // Đo: Ttuananh Tấn công 160 cấp 34, Cá Sấu cấp 31 P.Thủ 24, 3 kiếm 150.
    assert_eq!(round(hit3(&f(34, 160, 0), &f(31, 0, 24), &r)), 150);
    // Đo: Cá Sấu đánh manina, 100.
    let h = hit3(&f(31, 109, 0), &f(29, 0, 24), &r);
    assert!((100.0..101.5).contains(&h), "{h}");
    // Đo: chênh 130 về phía người đánh, hụt 27%.
    let (mut a, mut d) = (player(), player());
    a.accuracy = 200;
    d.evasion = 200;
    assert_eq!(miss_chance(&a, &d, &r), 0.5);
    a.accuracy = 330;
    assert!((miss_chance(&a, &d, &r) - 0.2689).abs() < 0.001);
}

#[test]
fn world_boss_fights_without_the_level_gap() {
    let cat = Catalog::builtin();
    let boss = cat
        .mobs
        .iter()
        .find(|m| m.name == "Bạch Hổ Thống Lĩnh")
        .unwrap();
    // Luật đo trên game gốc (level_gap 0,0175, defense_k 200): [battle] của world.toml mang số chủ game chọn (admin
    // production 12/12), test giữ luật gốc để đo được cơ chế bỏ chênh cấp.
    let r = &BattleRules::default();
    let p = Fighter {
        level: 68,
        attack: 350,
        defense: 40,
        ..player()
    };
    let mut b = Battle::new(1, boss, p, Rng::new(1));
    let (far_hit, far_blow) = (hit3(&b.player, &b.mob, r), hit3(&b.mob, &b.player, r));
    let (attack, defense) = crate::boss::tier_stats(51);
    b.world_boss(&crate::boss::Joined {
        session: 1,
        hp: 5_000_000,
        max_hp: 5_400_000,
        attack,
        defense,
    });
    assert_eq!(
        (b.mob.hp, b.mob.max_hp, b.mob.heart),
        (5_000_000, 5_400_000, 0.0)
    );
    assert_eq!(b.mob.level, 68);
    assert_eq!((b.mob.attack, b.mob.defense), (550, 100));
    let (hit, blow) = (hit3(&b.player, &b.mob, r), hit3(&b.mob, &b.player, r));
    assert!(hit > far_hit, "{far_hit} → {hit}");
    // Game gốc (BH2, cấp 68): khoảng 130 mỗi nước, boss đánh 239. Bản làm lại: người đánh mạnh hơn, và từ 08/12 boss
    // bậc 51–100 đánh đau hơn gốc (chủ game: "như bao cát"): 550 × 200 / 240 ≈ 458.
    assert!((150.0..300.0).contains(&hit), "{hit}");
    assert!((400.0..500.0).contains(&blow), "{far_blow} → {blow}");
}

fn sword_board() -> Board {
    let rows = [
        "01230123", "12301230", "23012301", "30123012", "01230123", "12301230", "23012301",
        "00123012",
    ];
    let mut b = Board::empty();
    for (r, row) in rows.iter().enumerate() {
        for (c, ch) in row.chars().enumerate() {
            b.set(r, c, ch.to_digit(10).unwrap() as i16);
        }
    }
    b
}

#[test]
fn three_swords_hit_and_the_turn_passes() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap();
    let mut b = Battle::new(1, mob, player(), Rng::new(1));
    b.board = sword_board();
    let rules = BattleRules::default();
    assert_eq!(
        b.play(Side::Mob, Move::new(6, 2, 7, 2), &rules)
            .unwrap_err(),
        GameError::from(BattleError::NotYourTurn)
    );
    assert_eq!(
        b.play(Side::Player, Move::new(0, 0, 0, 1), &rules)
            .unwrap_err(),
        GameError::from(BattleError::BadMove)
    );
    let t = b.play(Side::Player, Move::new(6, 2, 7, 2), &rules).unwrap();
    assert!(t.cleared[0] >= 3);
    assert!(!t.missed && !t.crit);
    assert_eq!(t.damage, swords(t.cleared[0], &b, false));
    assert_eq!(b.mob.hp, mob.hp - t.damage);
    assert_eq!(t.crc, b.board.crc32());
    assert!(b.board.is_full());
    if t.extra_turns == 0 {
        assert_eq!(b.turn, Side::Mob);
        let Some(MobAction::Move(m)) = b.mob_turn(cat.mob_ai(mob), &[], &rules) else {
            panic!("không có kỹ năng thì quái đổi viên");
        };
        assert_eq!(m.side, Side::Mob);
        assert_eq!(b.player.hp, 100 - m.damage + m.heal);
    }
}

#[test]
fn full_rage_doubles_the_next_sword_hit() {
    let cat = Catalog::sample();
    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
    b.board = sword_board();
    b.player.rage = 100;
    let t = b
        .play(Side::Player, Move::new(6, 2, 7, 2), &BattleRules::default())
        .unwrap();
    assert!(t.doubled);
    assert_eq!(t.damage, swords(t.cleared[0], &b, true));
    assert_eq!(b.player.rage, 0);
}

/// Đòn lúc nộ đầy luôn đưa nộ về 0, trúng hay hụt, và đào ăn trong chính nước đó không cộng [Đo: 19.114 nước đổi viên của
/// game gốc, không ngoại lệ]. Nước không có kiếm thì giữ nộ; nộ chưa đầy thì hụt không mất gì, đào cộng như thường.
#[test]
fn a_strike_at_full_rage_always_spends_it() {
    let cat = Catalog::sample();
    let rules = BattleRules::default();
    let strike = |rage, hit: bool, side: Side, swords, peaches| {
        let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
        for f in [&mut b.player, &mut b.mob] {
            (f.max_hp, f.hp, f.attack) = (1_000_000, 1_000_000, 100);
            (f.accuracy, f.evasion) = (0, if hit { -1_000_000 } else { 1_000_000 });
            (f.rage, f.peach) = (rage, 5.0);
        }
        let mut o = match3::Outcome::default();
        o.cleared[piece::SWORD as usize] = swords;
        o.cleared[piece::PEACH as usize] = peaches;
        let g = b.gain(side, &o, Strike::Swords, false, 0, &rules);
        assert_eq!(g.missed, swords > 0 && !hit);
        assert_eq!(g.doubled, swords > 0 && hit && rage >= rules.rage_full);
        match side {
            Side::Player => b.player.rage,
            Side::Mob => b.mob.rage,
        }
    };
    for side in [Side::Player, Side::Mob] {
        for hit in [true, false] {
            for peaches in [0, 3] {
                assert_eq!(strike(100, hit, side, 3, peaches), 0, "{side:?} {hit}");
            }
            assert_eq!(strike(100, hit, side, 0, 0), 100, "không ra đòn");
            assert_eq!(strike(100, hit, side, 0, 3), 100, "không ra đòn");
            assert_eq!(strike(60, hit, side, 3, 0), 60, "nộ chưa đầy");
            assert_eq!(strike(60, hit, side, 3, 3), 75, "nộ chưa đầy, đào vẫn cộng");
        }
    }
}

/// Đòn bị cản không tốn nộ (project đặt: docs/rules/battle.md), đào của nước đó vẫn cộng tới trần.
#[test]
fn a_blocked_strike_keeps_full_rage() {
    let cat = Catalog::sample();
    let rules = BattleRules::default();
    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
    (b.mob.block, b.mob.evasion) = (100, -1_000_000);
    b.player.rage = rules.rage_full;
    let mut o = match3::Outcome::default();
    o.cleared[piece::SWORD as usize] = 3;
    let g = b.gain(Side::Player, &o, Strike::Swords, false, 0, &rules);
    assert!(g.blocked && !g.missed && !g.doubled);
    assert_eq!(b.player.rage, rules.rage_full);
}

#[test]
fn a_whole_battle_ends_with_a_winner() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap();
    let rules = BattleRules::default();
    let skills = mob_skills(&cat, mob);
    let mut casts = 0;
    for seed in 0..20 {
        let mut b = Battle::new(1, mob, player(), Rng::new(seed));
        let mut turns = 0;
        while b.result.is_none() {
            turns += 1;
            assert!(turns < 2000, "trận không kết thúc (seed {seed})");
            match b.turn {
                Side::Player => {
                    let mv = match3::legal_moves(&b.board)[0];
                    b.play(Side::Player, mv, &rules).unwrap();
                }
                Side::Mob => {
                    let a = b.mob_turn(cat.mob_ai(mob), &skills, &rules).unwrap();
                    casts += matches!(a, MobAction::Cast(..)) as u32;
                }
            }
            assert!(!match3::legal_moves(&b.board).is_empty() || b.result.is_some());
        }
        match b.result.unwrap() {
            BattleResult::Won => assert_eq!(b.mob.hp, 0),
            BattleResult::Lost => assert_eq!(b.player.hp, 0),
            BattleResult::Fled => unreachable!(),
        }
    }
    assert!(casts > 0, "quái có nội lực thì có lúc dùng kỹ năng");
}

fn plain(mp: u32, damage: u32, heal: u32) -> SkillUse {
    SkillUse {
        id: 1,
        mp,
        damage,
        heal,
        heal_percent: 0,
        board: None,
        keep_turn: 0,
        buff: None,
        weaken: None,
        drain: None,
        sap: 0,
    }
}

// Đo F3 (45 135 lượt quái): đủ nội lực thì dùng kỹ năng ở 50% số lượt.
#[test]
fn mobs_cast_half_the_time_when_they_have_the_mana() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap();
    let rules = BattleRules::default();
    let skills = mob_skills(&cat, mob);
    assert_eq!(
        skills.iter().map(|k| (k.id, k.mp)).collect::<Vec<_>>(),
        [
            (1000, 25),
            (1001, 50),
            (1002, 75),
            (1003, 50),
            (1004, 75),
            (1005, 100),
            (1006, 50),
            (1007, 75),
            (1008, 100)
        ]
    );
    let (mut casts, mut big, n) = (0, 0, 4000);
    for seed in 0..n {
        let mut b = Battle::new(1, mob, player(), Rng::new(seed));
        b.player.hp = 10_000;
        b.player.max_hp = 10_000;
        b.turn = Side::Mob;
        b.mob.mp = if seed % 2 == 0 { 30 } else { 60 };
        let mp = b.mob.mp;
        let h = hit3(&b.mob, &b.player, &rules);
        match b.mob_turn(cat.mob_ai(mob), &skills, &rules).unwrap() {
            MobAction::Cast(k, c) => {
                casts += 1;
                assert!(k.mp <= mp, "chỉ dùng kỹ năng đủ nội lực");
                big += (k.mp == 50) as u32;
                if k.damage > 0 {
                    let want = round(h * (3 + c.cleared[0]) as f64 / 3.0) + k.damage;
                    assert_eq!(c.damage, want, "{k:?} {c:?}");
                }
                assert_eq!(b.player.hp, 10_000 - c.damage);
                assert_eq!(b.mob.mp, mp - k.mp + c.mana);
            }
            MobAction::Move(t) => assert_eq!(t.side, Side::Mob),
        }
    }
    let rate = casts as f64 / n as f64;
    assert!((0.46..0.54).contains(&rate), "{rate}");
    let share = big as f64 / casts as f64;
    assert!((0.32..0.43).contains(&share), "{share}");
    let mut b = Battle::new(1, mob, player(), Rng::new(1));
    b.turn = Side::Mob;
    b.mob.mp = 24;
    assert!(matches!(
        b.mob_turn(cat.mob_ai(mob), &skills, &rules),
        Some(MobAction::Move(_))
    ));
}

#[test]
fn a_skill_hits_like_three_swords_plus_its_damage() {
    let cat = Catalog::sample();
    let r = BattleRules::default();
    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
    b.mob.hp = 1000;
    b.mob.max_hp = 1000;
    assert_eq!(
        b.cast(Side::Player, &plain(25, 11, 0), &r).unwrap_err(),
        GameError::from(BattleError::NoMana { need: 25, have: 0 })
    );
    b.player.mp = 60;
    b.player.hp = 90;
    let h3 = swords(3, &b, false);
    let c = b.cast(Side::Player, &plain(25, 11, 20), &r).unwrap();
    assert_eq!((c.damage, c.heal, c.doubled), (h3 + 11, 10, false));
    assert!(c.cells.is_empty() && c.spawns.is_empty());
    assert_eq!(
        (b.mob.hp, b.player.mp, b.player.hp, b.turn),
        (1000 - h3 - 11, 35, 100, Side::Mob)
    );
    assert_eq!(
        b.cast(Side::Player, &plain(25, 11, 0), &r).unwrap_err(),
        GameError::from(BattleError::NotYourTurn)
    );
    b.turn = Side::Player;
    b.player.rage = 100;
    let c = b.cast(Side::Player, &plain(25, 11, 0), &r).unwrap();
    assert_eq!(
        (c.damage, c.doubled, b.player.rage),
        (swords(3, &b, true) + 11, true, 0)
    );
    b.turn = Side::Player;
    b.player.mp = 50;
    b.player.hp = 50;
    let heal = SkillUse::of(cat.skill(4001).unwrap(), 1);
    let c = b.cast(Side::Player, &heal, &r).unwrap();
    assert_eq!((c.damage, c.heal, b.player.hp), (0, 11, 61));
    b.turn = Side::Player;
    b.player.mp = 25;
    b.mob.hp = 5;
    assert_eq!(
        b.cast(Side::Player, &plain(25, 11, 0), &r).unwrap().damage,
        5
    );
    assert_eq!(b.result, Some(BattleResult::Won));
}

/// Nhát kết liễu: máu chỉ về 0 và chỉ phần trừ được tính vào `dealt`, nhưng `hit` (số nổi) là cả đòn như game gốc
/// (docs/rules/battle.md#số-sát-thương-hiện).
#[test]
fn a_finishing_blow_shows_the_whole_hit_but_takes_only_the_hp_left() {
    let cat = Catalog::sample();
    let r = BattleRules::default();
    // Kỹ năng: quái còn 50 máu, đòn 3 kiếm + 300.
    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
    b.player.mp = 25;
    b.mob.hp = 50;
    let full = swords(3, &b, false) + 300;
    let c = b.cast(Side::Player, &plain(25, 300, 0), &r).unwrap();
    assert_eq!((c.hit, c.damage, b.mob.hp), (full, 50, 0));
    assert_eq!((b.dealt, b.result), (50, Some(BattleResult::Won)));
    // Đòn kiếm: quái còn 1 máu.
    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
    b.board = sword_board();
    b.mob.hp = 1;
    let t = b.play(Side::Player, Move::new(6, 2, 7, 2), &r).unwrap();
    let full = swords(t.cleared[0], &b, false);
    assert!(full > 1 && !t.missed && !t.crit);
    assert_eq!((t.hit, t.damage, b.mob.hp, b.dealt), (full, 1, 0, 1));
    // Còn máu thì hai số bằng nhau.
    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
    b.board = sword_board();
    let t = b.play(Side::Player, Move::new(6, 2, 7, 2), &r).unwrap();
    assert_eq!(t.hit, t.damage);
    // Đòn theo giờ của quái: người chơi còn 1 máu.
    let mob = cat.mob(1).unwrap();
    let mut b = Battle::new(1, mob, player(), Rng::new(2));
    b.timed = true;
    b.mob.accuracy = 1_000_000;
    b.player.hp = 1;
    let blow = b.timed_blow(&r).unwrap();
    assert!(!blow.missed && !blow.blocked && blow.hit > 1, "{blow:?}");
    assert_eq!((blow.damage, b.player.hp), (1, 0));
    assert_eq!(b.result, Some(BattleResult::Lost));
    // Đòn theo % máu tối đa của boss lang thang: 30–50% của 1000 khi còn 100 máu.
    let mut b = Battle::new(1, mob, player(), Rng::new(3));
    b.timed = true;
    b.player.max_hp = 1_000;
    b.player.hp = 100;
    b.pct_blow = Some(PctBlow {
        lo: 30,
        hi: 50,
        kill: 0,
    });
    let blow = b.timed_blow(&r).unwrap();
    assert!((300..=500).contains(&blow.hit), "{}", blow.hit);
    assert_eq!((blow.damage, b.player.hp), (100, 0));
}

fn replays(before: &Board, c: &Cast, after: &Board) {
    let mut t = before.clone();
    let mut refill = match3::ListRefill {
        list: &c.spawns,
        used: 0,
    };
    let cells: Vec<usize> = c.cells.iter().map(|&i| i as usize).collect();
    if c.fire {
        for &i in &cells {
            t.cells[i] = piece::FIRE_SWORD;
        }
        match3::settle(&mut t, Some(&mut refill));
    } else {
        match3::destroy(&mut t, &cells, Some(&mut refill));
    }
    assert_eq!(refill.used, c.spawns.len(), "dùng hết viên mới");
    if let Some(nb) = &c.reshuffled {
        t = nb.clone();
    }
    assert_eq!(&t, after);
    assert!(after.is_full() && !match3::has_run(after));
}

#[test]
fn breaking_skills_follow_the_measured_rules() {
    let cat = Catalog::sample();
    let r = BattleRules::default();
    let mob = cat.mob(1).unwrap();
    let skill = |id, level| SkillUse::of(cat.skill(id).unwrap(), level);
    let mut seen = std::collections::HashMap::<(u32, usize), u32>::new();
    for (k, check) in [
        (
            skill(1000, 1),
            &(|n: usize, _: &[u8]| [4, 6, 7, 8].contains(&n)) as &dyn Fn(usize, &[u8]) -> bool,
        ),
        (skill(2000, 10), &|n: usize, _: &[u8]| (6..=8).contains(&n)),
        (skill(2006, 4), &|n: usize, c: &[u8]| {
            n == 16
                && c.chunks(8)
                    .all(|row| row.iter().all(|&i| i / 8 == row[0] / 8))
        }),
        (skill(1008, 1), &|n: usize, c: &[u8]| {
            let cols: std::collections::BTreeSet<u8> = c.iter().map(|&i| i % 8).collect();
            n == 16 && cols.len() == 2
        }),
        (skill(2007, 1), &|n: usize, _: &[u8]| (12..=24).contains(&n)),
        (skill(1006, 1), &|n: usize, c: &[u8]| {
            let (r0, c0) = (c[0] / 8, c[0] % 8);
            n == 9 && r0 <= 5 && c0 <= 5 && c.iter().all(|&i| i / 8 - r0 < 3 && i % 8 - c0 < 3)
        }),
    ] {
        for seed in 0..300 {
            let mut b = Battle::new(1, mob, player(), Rng::new(seed));
            b.mob.hp = 100_000;
            b.mob.max_hp = 100_000;
            b.player.mp = 100;
            let before = b.board.clone();
            let h = hit3(&b.player, &b.mob, &r);
            let c = b.cast(Side::Player, &k, &r).unwrap();
            assert!(check(c.cells.len(), &c.cells), "{} {:?}", k.id, c.cells);
            *seen.entry((k.id, c.cells.len())).or_default() += 1;
            replays(&before, &c, &b.board);
            assert_eq!(
                c.damage,
                round(h * (3 + c.cleared[0]) as f64 / 3.0) + k.damage
            );
            assert_eq!(c.mana, round(c.cleared[2] as f64 * b.player.yin).min(k.mp));
            assert!(c.cleared.iter().sum::<u32>() as usize >= c.cells.len());
        }
    }
    for n in 6..=8 {
        let got = seen[&(2000, n)];
        assert!((70..130).contains(&got), "{n}: {got}");
    }
}

// Đo: cấp 10 đi tiếp 56% trên 405 lần.
#[test]
fn fire_swords_and_keeping_the_turn() {
    let cat = Catalog::sample();
    let r = BattleRules::default();
    let mob = cat.mob(1).unwrap();
    let k = SkillUse::of(cat.skill(1001).unwrap(), 1);
    let (mut kept, mut quiet) = (0, 0);
    for seed in 0..1000 {
        let mut b = Battle::new(1, mob, player(), Rng::new(seed));
        b.mob.hp = 100_000;
        b.player.mp = 50;
        let before = b.board.clone();
        let c = b.cast(Side::Player, &k, &r).unwrap();
        assert!(c.fire && (5..=7).contains(&c.cells.len()));
        assert!(c
            .cells
            .iter()
            .all(|&i| !piece::is_special(before.cells[i as usize])));
        replays(&before, &c, &b.board);
        if c.spawns.is_empty() {
            assert_eq!(c.damage, 0, "không thành hàng thì không đánh");
            assert!(c
                .cells
                .iter()
                .all(|&i| b.board.cells[i as usize] == piece::FIRE_SWORD));
        }
        if !c.cleared.iter().any(|&n| n > 0) {
            quiet += 1;
            kept += c.extra_turns as u32;
        }
        assert_eq!(b.turn == Side::Player, c.extra_turns > 0);
    }
    let rate = kept as f64 / quiet as f64;
    assert!((0.43..0.59).contains(&rate), "{rate} trên {quiet}");
}

fn strong(seed: u64) -> (Catalog, Battle) {
    let cat = Catalog::sample();
    let p = Fighter {
        attack: 200,
        ..player()
    };
    let mut b = Battle::new(1, cat.mob(1).unwrap(), p, Rng::new(seed));
    b.mob.hp = 100_000;
    b.mob.max_hp = 100_000;
    b.player.hp = 100_000;
    b.player.max_hp = 100_000;
    (cat, b)
}

/// Tăng theo % (`Buff::percent`, Kim Cang Hộ Thể của world.toml từ 30/12): cộng % P.Thủ gốc lúc dùng, làm tròn xuống;
/// dùng lại thì vẫn tính trên P.Thủ gốc, không cộng dồn lên phần đã tăng.
#[test]
fn a_percent_buff_adds_a_share_of_the_base_stat() {
    let (cat, mut b) = strong(1);
    let r = BattleRules::default();
    let mut def = cat.skill(2001).unwrap().clone();
    let buff = def.buff.as_mut().unwrap();
    buff.amount = crate::data::PerLevel::One(25);
    buff.percent = true;
    let k = SkillUse::of(&def, 1);
    assert_eq!(k.buff.map(|b| (b.amount, b.percent)), Some((25, true)));
    assert_eq!(
        def.describe(1),
        "Tăng 25% lực phòng thủ cho nhân vật trong 6 lượt."
    );
    b.mob.defense = 403;
    for _ in 0..2 {
        b.turn = Side::Mob;
        b.mob.mp = 50;
        b.cast(Side::Mob, &k, &r).unwrap();
        assert_eq!(b.effects.len(), 1);
        assert_eq!(b.effects[0].amount, 100, "403 × 25% = 100,75 → 100");
        assert_eq!(b.stats(Side::Mob).defense, 503);
    }
}

#[test]
fn a_mob_casting_kim_cang_adds_the_flat_amount() {
    let cat = crate::data::Catalog::load(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../data/world.toml"
    ))
    .unwrap();
    let def = cat.skill(2001).unwrap();
    let player = SkillUse::of(def, 1).buff.unwrap();
    assert_eq!(
        (player.amount, player.percent),
        (5, true),
        "người chơi: 5% P.Thủ gốc"
    );
    let mob = SkillUse::of_mob(def, 1).buff.unwrap();
    assert_eq!(
        (mob.amount, mob.percent),
        (10, false),
        "quái: +10 như game gốc"
    );
    assert_eq!(SkillUse::of_mob(def, 20).buff.unwrap().amount, 167);
    let plain = cat.skill(2002).unwrap();
    assert_eq!(
        SkillUse::of_mob(plain, 1),
        SkillUse::of(plain, 1),
        "kỹ năng không có mob_amount không đổi"
    );
}

#[test]
fn a_buff_lasts_its_turns_counting_both_sides() {
    let (cat, mut b) = strong(1);
    let r = BattleRules::default();
    let k = SkillUse::of(cat.skill(2001).unwrap(), 1);
    assert_eq!(
        k.buff,
        Some(StatChange {
            stat: BuffStat::Defense,
            amount: 10,
            turns: 6,
            chance: 100,
            percent: false,
        })
    );
    b.turn = Side::Mob;
    b.mob.mp = 50;
    let c = b.cast(Side::Mob, &k, &r).unwrap();
    assert_eq!((c.damage, c.heal, b.mob.mp), (0, 0, 0));
    assert!(c.cells.is_empty() && c.extra_turns == 0);
    assert_eq!(
        b.effects,
        [Effect {
            side: Side::Mob,
            skill: 2001,
            stat: BuffStat::Defense,
            amount: 10,
            left: 6
        }]
    );
    assert_eq!(b.stats(Side::Mob).defense, b.mob.defense + 10);
    assert_eq!(b.stats(Side::Player), b.player, "bên kia không đổi");
    b.board = sword_board();
    let buffed = hit3(&b.player, &b.stats(Side::Mob), &r);
    assert!(buffed < hit3(&b.player, &b.mob, &r));
    let t = b.play(Side::Player, Move::new(6, 2, 7, 2), &r).unwrap();
    assert!(!t.missed);
    assert_eq!(t.damage, round(t.cleared[0] as f64 * buffed / 3.0).max(1));
    let moves = 1 + t.extra_turns;
    for _ in 0..t.extra_turns {
        b.skip();
    }
    for n in moves + 1..=6 {
        assert_eq!(b.effects.len(), 1, "nước {n}");
        assert_eq!(b.effects[0].left, 7 - n);
        b.skip();
    }
    assert!(b.effects.is_empty(), "nước thứ 7 không còn");
    assert_eq!(b.stats(Side::Mob).defense, b.mob.defense);
}

// Đo: Tấn công 564 đánh 3 kiếm 461, sau Đại Lực Công cấp 1 là 467 = 461 × 571 / 564.
#[test]
fn an_attack_buff_keeps_the_turn_and_hits_harder() {
    let (cat, mut b) = strong(2);
    let r = BattleRules::default();
    let k = SkillUse::of(cat.skill(1002).unwrap(), 1);
    b.player.mp = 100;
    let c = b.cast(Side::Player, &k, &r).unwrap();
    assert!(c.extra_turns > 0 && b.turn == Side::Player);
    assert_eq!(b.stats(Side::Player).attack, 207);
    b.board = sword_board();
    let t = b.play(Side::Player, Move::new(6, 2, 7, 2), &r).unwrap();
    let h = hit3(
        &Fighter {
            attack: 207,
            ..b.player
        },
        &b.mob,
        &r,
    );
    assert_eq!(t.damage, round(t.cleared[0] as f64 * h / 3.0).max(1));
    b.turn = Side::Player;
    b.player.mp = 75;
    b.cast(Side::Player, &k, &r).unwrap();
    assert_eq!(b.effects.len(), 1);
    assert_eq!((b.effects[0].left, b.stats(Side::Player).attack), (5, 207));
    b.player.mp = 75;
    b.cast(
        Side::Player,
        &SkillUse::of(cat.skill(1002).unwrap(), 20),
        &r,
    )
    .unwrap();
    assert_eq!(b.stats(Side::Player).attack, 345);
}

#[test]
fn weaken_lands_at_its_chance() {
    let cat = Catalog::sample();
    let r = BattleRules::default();
    let k = SkillUse::of(cat.skill(2004).unwrap(), 1);
    let (mut hits, n) = (0, 3000);
    for seed in 0..n {
        let (_, mut b) = strong(seed);
        b.mob.defense = 20;
        b.player.mp = 75;
        let h = hit3(&b.player, &b.mob, &r);
        let c = b.cast(Side::Player, &k, &r).unwrap();
        assert_eq!(
            c.damage,
            round(h * (3 + c.cleared[0]) as f64 / 3.0) + k.damage,
            "sát thương của chính nó chưa bị giảm P.Thủ"
        );
        if c.weakened {
            hits += 1;
            assert_eq!(b.effects.len(), 1);
            let e = b.effects[0];
            assert_eq!(
                (e.side, e.stat, e.amount, e.left),
                (Side::Mob, BuffStat::Defense, -35, 6)
            );
            assert_eq!(b.stats(Side::Mob).defense, 0, "P.Thủ không dưới 0");
        } else {
            assert!(b.effects.is_empty());
        }
    }
    let rate = hits as f64 / n as f64;
    assert!((0.32..0.38).contains(&rate), "{rate}");
}

#[test]
fn drain_heals_part_of_the_damage_at_its_chance() {
    let cat = Catalog::sample();
    let r = BattleRules::default();
    let k = SkillUse::of(cat.skill(1005).unwrap(), 1);
    assert_eq!(k.drain, Some((10, 70)));
    let (mut hits, n) = (0, 4000);
    for seed in 0..n {
        let (_, mut b) = strong(seed);
        b.player.mp = 100;
        b.player.hp = b.player.max_hp - 50;
        let c = b.cast(Side::Player, &k, &r).unwrap();
        assert_eq!(c.heal, 0);
        if c.drained > 0 {
            hits += 1;
            assert_eq!(c.drained, 50, "chỉ hồi phần HP đã mất");
        }
        assert_eq!(b.player.hp, b.player.max_hp - 50 + c.drained);
    }
    let rate = hits as f64 / n as f64;
    assert!((0.085..0.115).contains(&rate), "{rate}");
    for seed in 0..200 {
        let (_, mut b) = strong(seed);
        b.player.mp = 100;
        b.player.hp = 1;
        b.mob.hp = 30;
        let c = b.cast(Side::Player, &k, &r).unwrap();
        assert_eq!(c.damage, 30);
        assert!(c.drained == 0 || c.drained == 30, "{}", c.drained);
    }
}

// Đo: nội lực 68 → 45, 18 → 0.
#[test]
fn sap_drains_mana_not_rage() {
    let cat = Catalog::sample();
    let r = BattleRules::default();
    let k = SkillUse::of(cat.skill(4002).unwrap(), 1);
    for (mp, left) in [(68, 45), (18, 0), (0, 0)] {
        let (_, mut b) = strong(1);
        b.turn = Side::Mob;
        b.mob.mp = 75;
        b.player.mp = mp;
        b.player.rage = 64;
        let c = b.cast(Side::Mob, &k, &r).unwrap();
        assert_eq!(
            (c.sapped, b.player.mp, b.player.rage),
            (mp - left, left, 64)
        );
        assert_eq!((c.damage, b.mob.mp), (0, 0));
        assert!(b.effects.is_empty());
    }
}

#[test]
fn mobs_use_the_effect_only_skills() {
    let cat = Catalog::sample();
    let r = BattleRules::default();
    for (element, want) in [(1, vec![1002]), (2, vec![2001, 2002]), (4, vec![4002])] {
        let mob = MobDef {
            element,
            ..cat.mob(1).unwrap().clone()
        };
        let skills = mob_skills(&cat, &mob);
        let mut seen = std::collections::BTreeSet::new();
        for seed in 0..600 {
            let mut b = Battle::new(1, &mob, player(), Rng::new(seed));
            b.player.hp = 100_000;
            b.player.max_hp = 100_000;
            b.turn = Side::Mob;
            b.mob.mp = 75;
            b.player.mp = 50;
            if let Some(MobAction::Cast(k, c)) = b.mob_turn(cat.mob_ai(&mob), &skills, &r) {
                seen.insert(k.id);
                if let Some(s) = k.buff {
                    assert!(b
                        .effects
                        .iter()
                        .any(|e| e.side == Side::Mob && e.stat == s.stat && e.left == s.turns));
                }
                if k.sap > 0 {
                    assert_eq!((c.sapped, b.player.mp), (23, 27));
                }
            }
        }
        for id in want {
            assert!(seen.contains(&id), "hệ {element}: quái chưa dùng {id}");
        }
    }
}

#[test]
fn skip_and_flee() {
    let cat = Catalog::sample();
    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
    assert_eq!(b.skip(), Side::Player);
    assert_eq!(b.turn, Side::Mob);
    b.flee();
    assert_eq!(b.result, Some(BattleResult::Fled));
    assert!(b
        .play(Side::Mob, Move::new(0, 0, 0, 1), &BattleRules::default())
        .is_err());
}

#[test]
fn a_move_that_leaves_no_legal_move_reshuffles_the_board_in_the_same_turn() {
    let cat = Catalog::sample();
    let r = BattleRules::default();
    let mob = cat.mob(1).unwrap();
    let mut shuffled = 0;
    for seed in 1..40 {
        let mut b = Battle::new(1, mob, player(), Rng::new(seed));
        for f in [&mut b.player, &mut b.mob] {
            f.hp = 1_000_000;
            f.max_hp = 1_000_000;
        }
        for _ in 0..80 {
            let before = b.board.clone();
            let mv = match3::legal_moves(&before)[0];
            let side = b.turn;
            let t = b.play(side, mv, &r).unwrap();
            let mut settled = before.clone();
            settled.swap(&mv);
            let mut refill = match3::ListRefill {
                list: &t.spawns,
                used: 0,
            };
            match3::settle(&mut settled, Some(&mut refill));
            assert_eq!(
                t.reshuffled.is_some(),
                match3::legal_moves(&settled).is_empty(),
                "xếp lại đúng khi và chỉ khi bàn sau nước hết nước đi"
            );
            match &t.reshuffled {
                Some(nb) => {
                    shuffled += 1;
                    assert_eq!(nb, &b.board);
                    assert!(!match3::has_run(nb) && !match3::legal_moves(nb).is_empty());
                    assert_eq!(t.crc, nb.crc32(), "CRC của bàn mới");
                }
                None => assert_eq!(settled, b.board),
            }
        }
    }
    assert!(
        shuffled > 0,
        "có ít nhất một lần hết nước trong các trận thử"
    );
}

/// docs/rules/battle.md#thêm-lượt: `flags[1] = 2` cho bên đó đi thêm hai nước; hết giờ thì mất phần còn lại.
#[test]
fn extra_turns_add_up_and_a_skip_drops_the_rest() {
    let cat = Catalog::sample();
    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(4));
    b.end_turn(Side::Player, 2);
    assert_eq!((b.turn, b.bonus), (Side::Player, 1));
    b.end_turn(Side::Player, 1);
    assert_eq!((b.turn, b.bonus), (Side::Player, 1));
    b.end_turn(Side::Player, 0);
    assert_eq!((b.turn, b.bonus), (Side::Player, 0));
    b.end_turn(Side::Player, 0);
    assert_eq!((b.turn, b.bonus), (Side::Mob, 0));
    b.end_turn(Side::Mob, 3);
    assert_eq!((b.turn, b.bonus), (Side::Mob, 2));
    assert_eq!(b.skip(), Side::Mob);
    assert_eq!((b.turn, b.bonus), (Side::Player, 0));
}

/// docs/rules/battle.md#thêm-lượt (người dùng chốt 04/12): dùng bình tốn một lượt; còn lượt thêm thì đi tiếp, hết thì chuyển lượt.
#[test]
fn a_potion_spends_one_turn_and_keeps_the_extra_ones() {
    let cat = Catalog::sample();
    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(4));
    b.end_turn(Side::Player, 2);
    assert_eq!((b.turn, b.bonus), (Side::Player, 1));
    assert_eq!(b.spend_turn(), Side::Player);
    assert_eq!(
        (b.turn, b.bonus),
        (Side::Player, 0),
        "bình tốn một lượt thêm, vẫn lượt mình"
    );
    assert_eq!(b.spend_turn(), Side::Player);
    assert_eq!(
        (b.turn, b.bonus),
        (Side::Mob, 0),
        "hết lượt thêm thì bình chuyển lượt"
    );
}

#[test]
fn pierce_ignores_part_of_the_defense() {
    let r = BattleRules::default();
    let (mut a, mut d) = (player(), player());
    d.defense = 100;
    let full = hit3(&a, &d, &r);
    a.pierce = 50;
    d.defense = 50;
    let half = hit3(&player(), &d, &r);
    assert_eq!(hit3(&a, &Fighter { defense: 100, ..d }, &r), half);
    assert!(half > full);
}

#[test]
fn normal_hits_on_mobs_grow_by_the_pet_percent() {
    let cat = Catalog::sample();
    let mut b = Battle::new(
        1,
        cat.mob(1).unwrap(),
        Fighter {
            normal_vs_mob: 10,
            ..player()
        },
        Rng::new(1),
    );
    b.board = sword_board();
    let t = b
        .play(Side::Player, Move::new(6, 2, 7, 2), &BattleRules::default())
        .unwrap();
    let h = hit3(&b.player, &b.mob, &BattleRules::default());
    assert_eq!(t.damage, round(t.cleared[0] as f64 * h / 3.0 * 1.1).max(1));
}

/// Quái đi nước kiếm vào người chơi có `pet`.
fn mob_swords(pet: Fighter) -> (Battle, Turn) {
    let cat = Catalog::sample();
    let mut b = Battle::new(1, cat.mob(1).unwrap(), pet, Rng::new(1));
    b.board = sword_board();
    b.mob.accuracy = 1_000_000;
    b.mob.attack = 50;
    b.turn = Side::Mob;
    let t = b
        .play(Side::Mob, Move::new(6, 2, 7, 2), &BattleRules::default())
        .unwrap();
    (b, t)
}

#[test]
fn block_stops_a_whole_normal_hit_and_absorb_cuts_the_damage() {
    let (_, t) = mob_swords(Fighter {
        block: 100,
        ..player()
    });
    assert!(t.blocked && !t.missed);
    assert_eq!(t.damage, 0);
    let (b, plain) = mob_swords(player());
    assert!(!plain.blocked && plain.damage > 0);
    let (_, t) = mob_swords(Fighter {
        absorb: 50,
        ..player()
    });
    let h = hit3(&b.mob, &b.player, &BattleRules::default());
    let d = round(t.cleared[0] as f64 * h / 3.0).max(1);
    assert_eq!(t.damage, round(d as f64 * 0.5).max(1));
}

#[test]
fn a_timed_battle_keeps_the_turn_and_the_mob_hits_on_the_clock() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap();
    let rules = BattleRules::default();
    let mut b = Battle::new(1, mob, player(), Rng::new(1));
    b.timed = true;
    b.player.evasion = 0;
    b.mob.accuracy = 1_000_000;
    // Người chơi đi liên tục: hết nước vẫn là lượt mình, quái không đi viên.
    for _ in 0..3 {
        let mv = match3::legal_moves(&b.board)[0];
        b.play(Side::Player, mv, &rules).unwrap();
        if b.result.is_some() {
            break;
        }
        assert_eq!(b.turn, Side::Player);
        assert!(b.mob_turn(cat.mob_ai(mob), &[], &rules).is_none());
    }
    // Bình (skip) cũng không trao lượt.
    b.skip();
    assert_eq!(b.turn, Side::Player);
    // Đòn theo giờ: như 3 kiếm của quái.
    let mut b = Battle::new(1, mob, player(), Rng::new(2));
    b.timed = true;
    b.mob.accuracy = 1_000_000;
    let three = round(hit3(&b.mob, &b.player, &rules)).max(1);
    let hit = b.timed_blow(&rules).unwrap();
    assert!(!hit.missed && !hit.blocked);
    let expected = if hit.crit {
        round(hit3(&b.mob, &b.player, &rules) * rules.crit_multiplier).max(1)
    } else {
        three
    };
    assert_eq!(hit.damage, expected.min(100));
    assert_eq!(b.player.hp, 100 - hit.damage);
    assert_eq!(b.mob_actions, 1);
    // Tới khi hết HP thì thua; trận xong không đánh nữa.
    while b.result.is_none() {
        b.timed_blow(&rules).unwrap();
    }
    assert_eq!(b.result, Some(BattleResult::Lost));
    assert!(b.timed_blow(&rules).is_none());
    // Giờ tới đòn kế bốc trong 25–31 s.
    for _ in 0..50 {
        assert!((25..=31).contains(&b.next_blow_secs(&rules)));
    }
    // Trận theo lượt không có đòn theo giờ.
    let mut t = Battle::new(1, mob, player(), Rng::new(3));
    assert!(t.timed_blow(&rules).is_none());
}

#[test]
fn a_roaming_boss_blow_takes_a_share_of_max_hp_or_all_of_it() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap();
    let rules = BattleRules::default();
    let mut kills = 0;
    for seed in 0..200 {
        let mut b = Battle::new(1, mob, player(), Rng::new(seed));
        b.timed = true;
        b.player.max_hp = 1_000;
        b.player.hp = 1_000;
        // Né, P.Thủ, hấp thụ không đỡ được.
        b.player.evasion = 1_000_000;
        b.player.defense = 1_000_000;
        b.player.absorb = 100;
        b.pct_blow = Some(PctBlow {
            lo: 30,
            hi: 50,
            kill: 10,
        });
        let hit = b.timed_blow(&rules).unwrap();
        assert!(!hit.missed && !hit.blocked);
        if hit.crit {
            kills += 1;
            assert_eq!((hit.damage, b.result), (1_000, Some(BattleResult::Lost)));
        } else {
            assert!((300..=500).contains(&hit.damage), "{}", hit.damage);
            assert_eq!(b.player.hp, 1_000 - hit.damage);
        }
    }
    assert!(
        (5..=40).contains(&kills),
        "khoảng 10% đòn đấm chết: {kills}"
    );
}

#[test]
fn a_roaming_boss_by_turns_hits_for_a_share_of_max_hp_with_swords_and_skills() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap();
    let rules = BattleRules::default();
    let start = |seed| {
        let mut b = Battle::new(1, mob, player(), Rng::new(seed));
        b.turn = Side::Mob;
        b.board = sword_board();
        (b.player.max_hp, b.player.hp) = (1_000, 1_000);
        (b.player.evasion, b.player.defense) = (1_000_000, 1_000_000);
        (b.player.absorb, b.player.block) = (100, 100);
        b.mob.rage = rules.rage_full;
        b.pct_blow = Some(PctBlow {
            lo: 10,
            hi: 15,
            kill: 3,
        });
        b
    };
    let mut kills = 0;
    for seed in 0..300 {
        let mut b = start(seed);
        let (damage, crit, quiet) = if seed % 2 == 0 {
            let t = b.play(Side::Mob, Move::new(6, 2, 7, 2), &rules).unwrap();
            assert!(t.cleared[piece::SWORD as usize] > 0);
            (t.damage, t.crit, !t.missed && !t.blocked && !t.doubled)
        } else {
            let c = b.cast(Side::Mob, &plain(0, 500, 0), &rules).unwrap();
            (c.damage, c.crit, !c.missed && !c.doubled)
        };
        assert!(quiet, "không hụt, không cản, không gấp đôi theo nộ");
        if crit {
            kills += 1;
            assert_eq!((damage, b.result), (1_000, Some(BattleResult::Lost)));
        } else {
            assert!((100..=150).contains(&damage), "{damage}");
            assert_eq!(b.player.hp, 1_000 - damage);
        }
    }
    assert!((1..=25).contains(&kills), "khoảng 3%: {kills}");
    // Kỹ năng không gây sát thương và không ăn kiếm: không trừ máu.
    let mut b = start(1);
    let c = b.cast(Side::Mob, &plain(0, 0, 0), &rules).unwrap();
    assert_eq!((c.damage, b.player.hp), (0, 1_000));
    // Đòn của người chơi lên boss vẫn theo công thức thường.
    let mut b = start(2);
    b.turn = Side::Player;
    let mut usual = b.clone();
    usual.pct_blow = None;
    let mv = Move::new(6, 2, 7, 2);
    assert_eq!(
        b.play(Side::Player, mv, &rules).unwrap(),
        usual.play(Side::Player, mv, &rules).unwrap()
    );
}

#[test]
fn pvp_hit_fits_the_measured_duels_not_the_mob_formula() {
    // [Chưa đo đủ] docs/rules/arena.md#sát-thương: CS1 đo 234 và 376; PK1 đo 397 (P.Thủ 144) và 396 (P.Thủ 120).
    let f = |level, attack, defense| Fighter {
        level,
        attack,
        defense,
        ..player()
    };
    let (a, b) = (f(105, 693, 163), f(121, 655, 444));
    assert_eq!(round(pvp::pvp_hit3(&a, &b)), 234);
    assert_eq!(round(pvp::pvp_hit3(&b, &a)), 381);
    assert_eq!(round(pvp::pvp_hit3(&b, &f(105, 590, 144))), 401);
    assert_eq!(round(pvp::pvp_hit3(&b, &f(105, 693, 120))), 428);
    // Đánh quái vẫn theo [battle]: 155 và 462 với cùng chỉ số.
    let r = BattleRules::default();
    assert_eq!(
        (round(hit3(&a, &b, &r)), round(hit3(&b, &a, &r))),
        (155, 462)
    );
}

#[test]
fn pvp_preview_matches_the_sword_hits_of_a_real_battle() {
    let r = BattleRules::default();
    let a = Fighter {
        level: 105,
        attack: 693,
        defense: 163,
        accuracy: 300,
        crit: 20,
        max_hp: 5_000,
        ..player()
    };
    let d = Fighter {
        level: 121,
        attack: 655,
        defense: 444,
        evasion: 360,
        block: 10,
        absorb: 5,
        max_hp: 6_000,
        ..player()
    };
    let p = pvp::preview(&a, &d, &r);
    // Đòn 3 kiếm đo CS1 = 234, trừ 5% hấp thu; chí mạng × 1,5 rồi mới trừ.
    assert_eq!((p.hit3, p.crit3), (222, 334));
    assert!((p.miss - miss_chance(&a, &d, &r)).abs() < 1e-12);
    assert_eq!((p.blocked, p.crit), (0.1, 0.2));
    // Trung bình của chính `sword_hit` (rồi hấp thu như `Battle::turn`) trên nhiều đòn khớp số tính sẵn.
    let mut rng = Rng::new(7);
    let n = 200_000;
    let mut sum = 0u64;
    for _ in 0..n {
        let mut rage = 0;
        let h = sword_hit(&mut rng, &mut rage, &a, &d, 3, 0, true, &r);
        let mut dmg = h.damage;
        if dmg > 0 {
            dmg = round(dmg as f64 * 95.0 / 100.0).max(1);
        }
        sum += dmg as u64;
    }
    let avg = sum as f64 / n as f64;
    assert!(
        (avg - p.expected3).abs() / p.expected3 < 0.01,
        "{avg} vs {}",
        p.expected3
    );
    assert_eq!(p.strikes, Some((6_000.0 / p.expected3).ceil() as u32));
    // Không đánh được thì không có số đòn.
    let none = pvp::preview(&Fighter { attack: 0, ..a }, &d, &r);
    assert_eq!((none.hit3, none.strikes), (0, None));
}

#[test]
fn rows_to_fill_counts_rows_of_three_like_the_battle_rounds_them() {
    // Mỗi viên 1,86/3 × √100 = 6,2 → một hàng 3 viên thêm 19 → 6 hàng tới 100.
    assert_eq!(pvp::rows_to_fill(6.2, 100), Some(6));
    assert_eq!(pvp::rows_to_fill(25.0, 100), Some(2));
    assert_eq!(pvp::rows_to_fill(0.1, 100), None);
}

#[test]
fn pvp_battle_has_no_mob_bonus_no_exp_and_mirrors() {
    let a = Fighter {
        normal_vs_mob: 50,
        skill_vs_mob: 50,
        ..player()
    };
    let mut b = Battle::pvp(a, player(), Side::Mob, Rng::new(7));
    assert!(b.pvp);
    assert_eq!(b.turn, Side::Mob);
    assert_eq!((b.spawn_id, b.mob_id), (0, 0));
    // Vài nước của cả hai bên: không cộng EXP, Xu, sát thương gây ra (chỉ trận quái mới có).
    let rules = BattleRules::default();
    for _ in 0..6 {
        let side = b.turn;
        let mv = match3::legal_moves(&b.board)[0];
        b.play(side, mv, &rules).unwrap();
        if b.result.is_some() {
            break;
        }
    }
    assert_eq!((b.exp, b.gold, b.dealt), (0, 0, 0));
    b.apply(Side::Player, 1, BuffStat::Attack, 5, 2);
    b.result = Some(BattleResult::Won);
    let m = b.mirrored();
    assert_eq!(m.player, b.mob);
    assert_eq!(m.mob, b.player);
    assert_eq!(m.turn, b.turn.other());
    assert_eq!(m.effects[0].side, Side::Mob);
    assert_eq!(m.result, Some(BattleResult::Lost));
    assert_eq!(m.board, b.board);
}

#[test]
fn pvp_sword_damage_ignores_the_vs_mob_bonus() {
    let rules = BattleRules::default();
    let strong = Fighter {
        normal_vs_mob: 100,
        ..player()
    };
    let mut duel = Battle::pvp(strong, player(), Side::Player, Rng::new(3));
    let mut plain = Battle::pvp(player(), player(), Side::Player, Rng::new(3));
    let mv = match3::legal_moves(&duel.board)[0];
    let t1 = duel.play(Side::Player, mv, &rules).unwrap();
    let t2 = plain.play(Side::Player, mv, &rules).unwrap();
    assert_eq!(t1.damage, t2.damage);
}

/// Hồi sinh (dòng cánh): HP về 0 thì sống lại với `revive_hp_percent`% HP tối đa, một lần mỗi trận; lần sau thì thua
/// (docs/rules/battle.md#hồi-sinh). Cả trận tính giờ lẫn trận hai người chơi.
#[test]
fn revive_brings_the_fighter_back_once_per_battle() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap();
    let rules = BattleRules::default();
    let mut b = Battle::new(1, mob, player(), Rng::new(2));
    b.timed = true;
    b.mob.accuracy = 1_000_000;
    b.player.revive = 100;
    let mut deaths = 0;
    while b.result.is_none() {
        let before = b.player.hp;
        let hit = b.timed_blow(&rules).unwrap();
        if hit.damage >= before {
            deaths += 1;
            assert_eq!(
                hit.revived,
                deaths == 1,
                "gói báo hồi sinh đúng lần sống lại"
            );
            if deaths == 1 {
                assert!(b.result.is_none() && b.player.revived);
                assert_eq!(b.player.hp, 30, "30% của 100 HP");
            }
        } else {
            assert!(!hit.revived);
        }
    }
    assert_eq!((deaths, b.result), (2, Some(BattleResult::Lost)));

    // 0%: không bao giờ hồi sinh; trận hai người chơi: bên bị hạ hồi sinh, bên kia đánh tiếp.
    let mut b = Battle::new(1, mob, player(), Rng::new(2));
    b.timed = true;
    b.mob.accuracy = 1_000_000;
    while b.result.is_none() {
        b.timed_blow(&rules).unwrap();
    }
    assert!(!b.player.revived);
    let mut b = Battle::pvp(
        player(),
        Fighter {
            hp: 1,
            revive: 100,
            ..player()
        },
        Side::Player,
        Rng::new(3),
    );
    let mut last = None;
    while b.result.is_none() && !b.mob.revived {
        let side = b.turn;
        let mv = match3::legal_moves(&b.board)[0];
        last = Some(b.play(side, mv, &rules).unwrap());
    }
    assert!(b.mob.revived && b.result.is_none());
    let t = last.unwrap();
    assert!(
        t.side == Side::Player && t.revived,
        "nước làm đối thủ sống lại mang cờ"
    );
    assert_eq!(b.mob.hp, 30);
}

/// Bàn không có hàng nào, hàng trên cùng có hai thỏi vàng và một thỏi ở ngay dưới ô thứ ba: đổi hai ô đó là ăn ba thỏi.
fn gold_board() -> (Board, Move) {
    let mut board = Board::empty();
    for r in 0..match3::SIZE {
        for c in 0..match3::SIZE {
            board.set(r, c, ((c + 2 * r) % 5) as i16);
        }
    }
    board.set(0, 0, piece::GOLD);
    board.set(0, 1, piece::GOLD);
    board.set(1, 2, piece::GOLD);
    assert!(!match3::has_run(&board));
    (board, Move::new(1, 2, 0, 2))
}

/// docs/rules/gold-bar.md#cộng-điểm: chỉ thỏi vàng người chơi ăn trong trận với quái được đếm.
#[test]
fn only_the_players_gold_pieces_in_a_mob_battle_are_counted() {
    let cat = Catalog::sample();
    let rules = BattleRules::default();
    let (board, mv) = gold_board();
    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(3));
    b.mob.hp = 1_000_000;
    b.board = board.clone();
    b.play(Side::Player, mv, &rules).unwrap();
    assert!(b.gold >= 3, "{}", b.gold);

    let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(3));
    b.player.hp = 1_000_000;
    b.board = board.clone();
    b.turn = Side::Mob;
    b.play(Side::Mob, mv, &rules).unwrap();
    assert_eq!(b.gold, 0, "thỏi vàng quái ăn không tính");

    let mut b = Battle::pvp(player(), player(), Side::Player, Rng::new(3));
    b.board = board;
    b.play(Side::Player, mv, &rules).unwrap();
    assert_eq!(b.gold, 0, "Khiêu chiến không tích thỏi vàng");
}

/// Trận người chơi Chí mạng `crit` đánh quái 1 (HP rất nhiều), đủ nội lực cho một kỹ năng mỗi lần.
fn crit_battle(crit: u32, seed: u64) -> Battle {
    let cat = Catalog::sample();
    let mut b = Battle::new(
        1,
        cat.mob(1).unwrap(),
        Fighter { crit, ..player() },
        Rng::new(seed),
    );
    b.mob.hp = 100_000_000;
    b.mob.max_hp = 100_000_000;
    b
}

/// Tung `plain(25, 11, 0)` `n` lần (trả lại lượt, nội lực mỗi lần), đếm số lần chí mạng.
fn cast_crits(b: &mut Battle, side: Side, r: &BattleRules, n: u32) -> u32 {
    let mut crits = 0;
    for _ in 0..n {
        b.turn = side;
        b.player.mp = 100;
        b.mob.mp = 100;
        let c = b.cast(side, &plain(25, 11, 0), r).unwrap();
        crits += c.crit as u32;
    }
    crits
}

/// Mặc định (`skill_crit_rate = 0`) như game gốc [Đo]: kỹ năng có K không chí mạng dù Chí mạng 100, và không bốc số nào
/// (dãy số của trận không đổi so với trước khi có luật này).
#[test]
fn skills_never_crit_by_default_like_the_original() {
    let r = BattleRules::default();
    assert_eq!(
        (
            r.skill_crit_rate,
            r.crit_cap,
            r.skill_crit_multiplier,
            r.skill_crit_on_k
        ),
        (0, 100, 1.5, true)
    );
    let mut b = crit_battle(100, 5);
    let h3 = swords(3, &b, false);
    for _ in 0..200 {
        b.turn = Side::Player;
        b.player.mp = 100;
        let c = b.cast(Side::Player, &plain(25, 11, 0), &r).unwrap();
        assert_eq!((c.damage, c.crit), (h3 + 11, false));
    }
    // Có thể chí mạng mới bốc số: Chí mạng 100 với tỉ lệ 0 và Chí mạng 0 với tỉ lệ 100 đều giữ dãy số như cũ.
    let rate = BattleRules {
        skill_crit_rate: 100,
        ..BattleRules::default()
    };
    let next = |crit: u32, r: &BattleRules| {
        let mut b = crit_battle(crit, 9);
        cast_crits(&mut b, Side::Player, r, 3);
        b.rng.next_u64()
    };
    let untouched = next(0, &r);
    assert_eq!(next(100, &r), untouched);
    assert_eq!(next(0, &rate), untouched);
    assert_ne!(
        next(100, &rate),
        untouched,
        "có chí mạng thì mỗi lần bốc một số"
    );
}

/// Chí mạng kỹ năng theo cấu hình (project đặt 11/12): × `skill_crit_multiplier` lên cả phần kiếm và K (hay chỉ phần
/// kiếm), cộng với nộ đầy, trước hấp thụ; cờ `crit` của BattleCast bật.
#[test]
fn skill_crits_follow_the_config() {
    let always = BattleRules {
        skill_crit_rate: 100,
        ..BattleRules::default()
    };
    let mut b = crit_battle(100, 1);
    let kiem = hit3(&b.player, &b.mob, &always);
    b.player.mp = 100;
    let c = b.cast(Side::Player, &plain(25, 11, 0), &always).unwrap();
    assert!(c.crit && !c.doubled && !c.missed);
    assert_eq!(c.damage, round((kiem + 11.0) * 1.5));
    // Chỉ phần kiếm.
    let kiem_only = BattleRules {
        skill_crit_on_k: false,
        ..always.clone()
    };
    b.turn = Side::Player;
    b.player.mp = 100;
    let c = b.cast(Side::Player, &plain(25, 11, 0), &kiem_only).unwrap();
    assert_eq!((c.damage, c.crit), (round(kiem * 1.5) + 11, true));
    // Hệ số riêng của kỹ năng, không theo `crit_multiplier` của đòn kiếm.
    let x3 = BattleRules {
        skill_crit_multiplier: 3.0,
        crit_multiplier: 1.0,
        ..always.clone()
    };
    b.turn = Side::Player;
    b.player.mp = 100;
    let c = b.cast(Side::Player, &plain(25, 11, 0), &x3).unwrap();
    assert_eq!(c.damage, round((kiem + 11.0) * 3.0));
    // Nộ đầy: phần kiếm gấp đôi rồi mới chí mạng; nộ về 0.
    b.turn = Side::Player;
    b.player.mp = 100;
    b.player.rage = 100;
    let c = b.cast(Side::Player, &plain(25, 11, 0), &always).unwrap();
    assert!(c.crit && c.doubled);
    assert_eq!(c.damage, round((kiem * 2.0 + 11.0) * 1.5));
    assert_eq!(b.player.rage, 0);
    // Hấp thụ trừ sau chí mạng, như đòn kiếm.
    b.turn = Side::Player;
    b.player.mp = 100;
    b.mob.absorb = 20;
    let hp = b.mob.hp;
    let c = b.cast(Side::Player, &plain(25, 11, 0), &always).unwrap();
    let crit_dmg = round((kiem + 11.0) * 1.5);
    assert_eq!(c.damage, round(crit_dmg as f64 * 0.8).max(1));
    assert_eq!(b.mob.hp, hp - c.damage);
    // Kỹ năng chỉ hồi máu không có sát thương nên không chí mạng.
    b.turn = Side::Player;
    b.player.mp = 100;
    b.player.hp = 50;
    let heal = SkillUse::of(Catalog::sample().skill(4001).unwrap(), 1);
    let c = b.cast(Side::Player, &heal, &always).unwrap();
    assert_eq!((c.damage, c.crit), (0, false));
}

/// Tỉ lệ: `skill_crit_rate`% Chí mạng của bên đánh, không quá `crit_cap`; đếm trên nhiều lần tung.
#[test]
fn skill_crit_chance_scales_the_crit_stat_and_stops_at_the_cap() {
    let n = 20_000;
    let rate = |skill_crit_rate: u32, crit_cap: u32| BattleRules {
        skill_crit_rate,
        crit_cap,
        ..BattleRules::default()
    };
    let share = |crit: u32, r: &BattleRules| {
        let mut b = crit_battle(crit, 77);
        cast_crits(&mut b, Side::Player, r, n) as f64 / n as f64
    };
    for (crit, r, want) in [
        (40, rate(100, 100), 0.40),
        (40, rate(50, 100), 0.20),
        (40, rate(200, 100), 0.80),
        (40, rate(200, 30), 0.30),
        (100, rate(100, 25), 0.25),
        (300, rate(100, 100), 1.0),
        (40, rate(100, 0), 0.0),
    ] {
        let got = share(crit, &r);
        assert!(
            (got - want).abs() < 0.015,
            "Chí mạng {crit}, rate {}, cap {}: {got} ≠ {want}",
            r.skill_crit_rate,
            r.crit_cap
        );
    }
    assert_eq!(
        skill_crit_chance(
            &Fighter {
                crit: 40,
                ..player()
            },
            &player(),
            &rate(250, 100)
        ),
        100.0
    );
}

/// `crit_cap` cũng là trần của đòn kiếm (mặc định 100 = như cũ); xem trước PvP theo cùng trần.
#[test]
fn crit_cap_limits_sword_crits_and_the_pvp_preview() {
    let d = player();
    let a = Fighter {
        crit: 80,
        ..player()
    };
    let share = |r: &BattleRules| {
        let mut rng = Rng::new(3);
        let n = 20_000;
        let crits = (0..n)
            .filter(|_| {
                let mut rage = 0;
                sword_hit(&mut rng, &mut rage, &a, &d, 3, 0, false, r).crit
            })
            .count();
        crits as f64 / n as f64
    };
    let def = BattleRules::default();
    assert!((share(&def) - 0.8).abs() < 0.015);
    let cap = BattleRules {
        crit_cap: 50,
        ..BattleRules::default()
    };
    assert!((share(&cap) - 0.5).abs() < 0.015);
    let none = BattleRules {
        crit_cap: 0,
        ..BattleRules::default()
    };
    assert_eq!(share(&none), 0.0);
    // Đòn kiếm không theo `skill_crit_rate`.
    let skill_only = BattleRules {
        skill_crit_rate: 0,
        crit_cap: 100,
        ..BattleRules::default()
    };
    assert!((share(&skill_only) - 0.8).abs() < 0.015);
    assert_eq!(pvp::preview(&a, &d, &def).crit, 0.8);
    assert_eq!(pvp::preview(&a, &d, &cap).crit, 0.5);
}

/// Quái theo Chí mạng của nó (mặc định 0 nên không chí mạng); trận hai người chơi cùng luật.
#[test]
fn mobs_and_duels_use_the_same_skill_crit_rule() {
    let always = BattleRules {
        skill_crit_rate: 100,
        ..BattleRules::default()
    };
    let mut b = crit_battle(0, 4);
    b.player.hp = 100_000_000;
    b.player.max_hp = 100_000_000;
    assert_eq!(b.mob.crit, 0);
    assert_eq!(cast_crits(&mut b, Side::Mob, &always, 100), 0);
    b.mob.crit = 100;
    assert_eq!(cast_crits(&mut b, Side::Mob, &always, 100), 100);

    let a = Fighter {
        crit: 100,
        hp: 1_000_000,
        max_hp: 1_000_000,
        mp: 100,
        ..player()
    };
    let mut duel = Battle::pvp(a, a, Side::Player, Rng::new(8));
    let kiem = pvp::pvp_hit3(&duel.player, &duel.mob);
    let c = duel.cast(Side::Player, &plain(25, 11, 0), &always).unwrap();
    assert!(c.crit);
    assert_eq!(c.damage, round((kiem + 11.0) * 1.5));
    duel.turn = Side::Player;
    duel.player.mp = 100;
    let c = duel
        .cast(Side::Player, &plain(25, 11, 0), &BattleRules::default())
        .unwrap();
    assert!(!c.crit);
}

/// Kỹ năng hút máu, hút nội lực, làm yếu chắc chắn (để thấy kỹ năng bị né thì không gây gì lên đối thủ).
fn harsh(damage: u32) -> SkillUse {
    SkillUse {
        drain: Some((100, 50)),
        sap: 50,
        weaken: Some(StatChange {
            stat: BuffStat::Defense,
            amount: 10,
            turns: 3,
            chance: 100,
            percent: false,
        }),
        ..plain(25, damage, 0)
    }
}

/// Mặc định (`skill_miss_rate = 0`) như game gốc [Đo]: kỹ năng có K luôn trúng dù đòn kiếm gần như luôn hụt, và không
/// bốc số nào (dãy số của trận như trước khi có luật này).
#[test]
fn skills_never_miss_by_default_like_the_original() {
    let r = BattleRules::default();
    assert_eq!(r.skill_miss_rate, 0);
    let evasive = |seed| {
        let mut b = crit_battle(0, seed);
        b.mob.evasion = 1_000_000_000;
        b.player.accuracy = 0;
        b
    };
    let mut b = evasive(3);
    assert!(miss_chance(&b.player, &b.mob, &r) > 0.999);
    assert_eq!(skill_miss_chance(&b.player, &b.mob, &r), 0.0);
    let h3 = swords(3, &b, false);
    for _ in 0..200 {
        b.turn = Side::Player;
        b.player.mp = 100;
        let c = b.cast(Side::Player, &plain(25, 11, 0), &r).unwrap();
        assert_eq!((c.damage, c.missed), (h3 + 11, false));
    }
    let next = |r: &BattleRules| {
        let mut b = evasive(9);
        cast_crits(&mut b, Side::Player, r, 3);
        b.rng.next_u64()
    };
    let untouched = {
        let mut b = evasive(9);
        b.rng.next_u64()
    };
    assert_eq!(next(&r), untouched, "mặc định không bốc số");
    let rate = BattleRules {
        skill_miss_rate: 100,
        ..BattleRules::default()
    };
    assert_ne!(next(&rate), untouched, "có thể né thì mỗi lần bốc một số");
}

/// `skill_miss_rate`% tỉ lệ hụt của đòn kiếm (project đặt 11/12): né thì 0 sát thương, cờ `missed` bật, nộ giữ nguyên,
/// nội lực vẫn tốn, không hút máu, hút nội lực hay làm yếu đối thủ; hồi máu của chính mình vẫn có.
#[test]
fn skill_miss_follows_the_config() {
    let always = BattleRules {
        skill_miss_rate: 100,
        skill_crit_rate: 100,
        ..BattleRules::default()
    };
    let mut b = crit_battle(100, 1);
    b.mob.evasion = 1_000_000_000;
    b.player.accuracy = 0;
    b.player.hp = 10;
    b.player.rage = always.rage_full;
    b.player.mp = 100;
    b.mob.mp = 80;
    let mob_hp = b.mob.hp;
    let k = SkillUse {
        heal: 20,
        ..harsh(11)
    };
    let c = b.cast(Side::Player, &k, &always).unwrap();
    assert!(c.missed && !c.crit && !c.doubled);
    assert_eq!(
        (c.damage, c.drained, c.sapped, c.weakened),
        (0, 0, 0, false)
    );
    assert_eq!(b.mob.hp, mob_hp);
    assert_eq!(b.mob.mp, 80, "không hút nội lực");
    assert!(b.effects.is_empty(), "không làm yếu");
    assert_eq!(b.player.rage, always.rage_full, "nộ giữ cho đòn sau");
    assert_eq!(b.player.mp, 75, "nội lực vẫn tốn");
    assert_eq!(c.heal, 20, "hồi máu của chính mình vẫn có");

    // Né Chính xác = Né tránh: đòn kiếm hụt 50%, kỹ năng ở 50% số đó = 25%.
    let half = BattleRules {
        skill_miss_rate: 50,
        ..BattleRules::default()
    };
    let mut b = crit_battle(0, 7);
    b.player.accuracy = 300;
    b.mob.evasion = 300;
    assert!((miss_chance(&b.player, &b.mob, &half) - 0.5).abs() < 1e-9);
    assert!((skill_miss_chance(&b.player, &b.mob, &half) - 0.25).abs() < 1e-9);
    let (mut missed, n) = (0, 4000);
    for _ in 0..n {
        b.turn = Side::Player;
        b.player.mp = 100;
        missed += b
            .cast(Side::Player, &plain(25, 11, 0), &half)
            .unwrap()
            .missed as u32;
    }
    let p = missed as f64 / n as f64;
    assert!((0.22..0.28).contains(&p), "{p}");

    // Quái né kỹ năng của người chơi theo Né tránh của nó, người chơi né kỹ năng của quái cũng vậy.
    let mut b = crit_battle(0, 2);
    b.player.evasion = 1_000_000_000;
    b.mob.accuracy = 0;
    b.turn = Side::Mob;
    b.mob.mp = 100;
    let hp = b.player.hp;
    let c = b.cast(Side::Mob, &plain(25, 11, 0), &always).unwrap();
    assert!(c.missed && c.damage == 0 && b.player.hp == hp);
}

/// Mặc định (`miss_mode = logistic`, 0–100%) đúng công thức game gốc: Né tránh bằng Chính xác hụt 50%, không chặn.
#[test]
fn default_miss_is_the_original_logistic() {
    let r = BattleRules::default();
    assert_eq!(
        (r.miss_mode, r.miss_min, r.miss_max),
        (MissMode::Logistic, 0, 100)
    );
    assert_eq!(miss_rate(300, 300, &r), 0.5);
    for (acc, eva) in [(30, -250), (536, 1803), (5001, 60), (0, 1_000_000_000)] {
        let z = (eva as f64 - acc as f64) / r.miss_scale;
        assert_eq!(miss_rate(acc, eva, &r), 1.0 / (1.0 + (-z).exp()));
    }
    assert!(
        miss_rate(0, 1_000_000_000, &r) > 0.999,
        "game gốc không có trần"
    );
}

/// `ratio` (project đặt 11/12): `miss_max` × Né tránh / (Né tránh + `miss_k` × Chính xác), không dưới `miss_min`;
/// chênh bao nhiêu cũng không hụt quá `miss_max`. Số người chơi thật trên production 11/12 (docs/rules/battle.md).
#[test]
fn ratio_miss_stays_between_the_floor_and_the_ceiling() {
    let r = BattleRules {
        miss_mode: MissMode::Ratio,
        miss_k: 3.0,
        miss_min: 2,
        miss_max: 40,
        ..BattleRules::default()
    };
    let near = |a: f64, b: f64| assert!((a - b).abs() < 1e-9, "{a} ≠ {b}");
    near(miss_rate(1000, 1000, &r), 0.10);
    near(miss_rate(1000, 2000, &r), 0.40 * 2000.0 / 5000.0);
    near(
        miss_rate(536, 1803, &r),
        0.40 * 1803.0 / (1803.0 + 3.0 * 536.0),
    );
    near(miss_rate(0, 1365, &r), 0.40);
    near(miss_rate(-50, 1365, &r), 0.40);
    near(miss_rate(0, 1_000_000_000, &r), 0.40);
    near(miss_rate(5001, 60, &r), 0.02);
    near(miss_rate(30, -250, &r), 0.02);
    near(miss_rate(0, 0, &r), 0.02);
    // Tỉ lệ: nhân cả hai chỉ số lên thì tỉ lệ hụt giữ nguyên (cấp nào cũng như nhau).
    near(miss_rate(400, 600, &r), miss_rate(4000, 6000, &r));
    // Kỹ năng theo cùng số rồi nhân skill_miss_rate.
    let half = BattleRules {
        skill_miss_rate: 50,
        ..r.clone()
    };
    let (mut a, mut d) = (player(), player());
    (a.accuracy, d.evasion) = (1000, 1000);
    near(miss_chance(&a, &d, &half), 0.10);
    near(skill_miss_chance(&a, &d, &half), 0.05);
    near(pvp::preview(&a, &d, &half).miss, 0.10);
}

/// `miss_min`, `miss_max` chặn cả công thức game gốc; `miss_min` lớn hơn `miss_max` (bản sửa lỗi) không làm hỏng trận.
#[test]
fn miss_floor_and_ceiling_also_cap_the_logistic() {
    let r = BattleRules {
        miss_min: 5,
        miss_max: 60,
        ..BattleRules::default()
    };
    assert_eq!(miss_rate(0, 1_000_000_000, &r), 0.60);
    assert_eq!(miss_rate(1_000_000_000, 0, &r), 0.05);
    assert_eq!(miss_rate(300, 300, &r), 0.5);
    let odd = BattleRules {
        miss_min: 70,
        miss_max: 60,
        ..BattleRules::default()
    };
    assert_eq!(miss_rate(1_000_000_000, 0, &odd), 0.60);
}

/// `crit_mode = "flat"` (mặc định) bỏ qua Chí mạng bên bị đánh như game gốc; `ratio` nhân `crit_k` / (`crit_k` + Chí
/// mạng bên bị đánh), không về 0, vẫn chặn ở `crit_cap`; kỹ năng có K, đòn kiếm và xem trước PvP theo cùng số.
#[test]
fn ratio_crit_shrinks_with_the_defenders_crit_but_never_to_zero() {
    let flat = BattleRules::default();
    assert_eq!(crit_rate(100, 120, &flat), 100.0);
    assert_eq!(crit_rate(30, 1000, &flat), 30.0);
    let r = BattleRules {
        crit_mode: crate::data::CritMode::Ratio,
        crit_k: 100.0,
        crit_cap: 95,
        ..BattleRules::default()
    };
    let near = |got: f64, want: f64| assert!((got - want).abs() < 0.05, "{got} ≠ {want}");
    near(crit_rate(100, 120, &r), 45.45);
    near(crit_rate(100, 100, &r), 50.0);
    near(crit_rate(120, 100, &r), 60.0);
    near(crit_rate(100, 6, &r), 94.34);
    near(crit_rate(30, 30, &r), 23.08);
    near(crit_rate(50, 0, &r), 50.0);
    assert_eq!(crit_rate(300, 0, &r), 95.0);
    assert_eq!(crit_rate(0, 50, &r), 0.0);
    assert!(crit_rate(1, 1_000_000, &r) > 0.0);

    let a = Fighter {
        crit: 100,
        ..player()
    };
    let d = Fighter {
        crit: 100,
        ..player()
    };
    near(crit_chance(&a, &d, &r), 50.0);
    let skill = BattleRules {
        skill_crit_rate: 50,
        ..r.clone()
    };
    near(skill_crit_chance(&a, &d, &skill), 25.0);
    near(pvp::preview(&a, &d, &r).crit * 100.0, 50.0);

    // Đòn kiếm thật: đếm trên nhiều lần tung.
    let mut rng = Rng::new(9);
    let n = 20_000;
    let crits = (0..n)
        .filter(|_| {
            let mut rage = 0;
            sword_hit(&mut rng, &mut rage, &a, &d, 3, 0, false, &r).crit
        })
        .count();
    near((crits as f64 / n as f64 * 100.0 / 2.0).round() * 2.0, 50.0);
}
