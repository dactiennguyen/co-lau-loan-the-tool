use super::*;
use crate::data::SAMPLE;

/// Mẫu thêm một boss bản đồ: quái 4 (máu 900) ở spawn 7 của bản đồ 2.
pub(crate) const EXTRA: &str = r#"
[[mob]]
id = 4
name = "Thủ Lĩnh Mẫu"
level = 5
element = 1
hp = 900
attack = 0
defense = 0
boss = true
skills = []

[[spawn]]
id = 7
mob = 4
map = 2
x = 2300
y = 400
respawn_secs = 40
"#;

fn cat_with(map_boss: &str) -> Catalog {
    Catalog::parse(&format!("{SAMPLE}\n{EXTRA}\n{map_boss}")).unwrap()
}

#[test]
fn defaults_one_boss_in_each_of_zones_0_to_9() {
    let cat = cat_with("[[map_boss]]\nspawn = 7\n");
    let def = cat.map_boss(7).unwrap();
    assert_eq!(def.zones, (0..10).collect::<Vec<u8>>());
    assert_eq!(
        (def.count(), def.max_hp(&cat), def.respawn_ms(&cat)),
        (10, 900, 40_000)
    );
    let mut b = MapBosses::new(1);
    let ch = b.sync(&cat, 0);
    assert_eq!(ch.len(), 10);
    assert_eq!(b.zones_of(7), (0..10).collect::<Vec<u8>>());
    assert!(b.alive(7, 10).is_none());
    assert!(b.sync(&cat, 1).is_empty(), "đủ con thì không đổi gì");
}

#[test]
fn shared_hp_kill_and_respawn_in_a_free_zone() {
    let cat = cat_with(
        "[[map_boss]]\nspawn = 7\nzones = [3, 4]\ncount = 1\nhp = 100\nrespawn_secs = 5\n",
    );
    let mut b = MapBosses::new(7);
    let ch = b.sync(&cat, 0);
    let Change::Spawned { zone, .. } = ch[0] else {
        panic!("{ch:?}")
    };
    assert!([3, 4].contains(&zone));
    let other = if zone == 3 { 4 } else { 3 };
    assert_eq!(b.join(7, other, 1), None);
    let a = b.join(7, zone, 1).unwrap();
    let c = b.join(7, zone, 2).unwrap();
    assert_eq!((a.gen, a.hp, a.max_hp), (c.gen, 100, 100));
    // Hai người cùng trừ một thanh máu.
    assert_eq!(b.hit(&cat, 7, zone, a.gen, 1, 30, 10).unwrap().hp, 70);
    assert_eq!(b.hp_of(7, zone, c.gen), Some(70));
    let h = b.hit(&cat, 7, zone, c.gen, 1, 500, 20).unwrap();
    assert_eq!((h.credited, h.hp, h.killed), (70, 0, true));
    assert_eq!(b.hp_of(7, zone, a.gen), None, "người kia thấy boss đã chết");
    assert!(b.hit(&cat, 7, zone, a.gen, 1, 1, 21).is_none());
    assert_eq!(b.next_spawn(7), Some(5_020));
    assert!(b.sync(&cat, 5_019).is_empty());
    let ch = b.sync(&cat, 5_020);
    assert_eq!(ch.len(), 1);
    let Change::Spawned { zone: z2, .. } = ch[0] else {
        panic!("{ch:?}")
    };
    let n = b.alive(7, z2).unwrap();
    assert_ne!(n.gen, a.gen, "con mới khác con cũ");
    assert_eq!(n.hp, 100);
}

#[test]
fn disabling_removes_every_boss_and_enabling_brings_them_back() {
    let on = cat_with("[[map_boss]]\nspawn = 7\nzones = [0, 1, 2]\n");
    let off = cat_with("[[map_boss]]\nspawn = 7\nzones = [0, 1, 2]\nenabled = false\n");
    assert!(MapBosses::is_map_boss(&on, 7));
    // Tắt vẫn là boss bản đồ (không thành quái thường), chỉ là không con nào xuất hiện.
    assert!(MapBosses::is_map_boss(&off, 7));
    let mut b = MapBosses::new(3);
    assert_eq!(b.sync(&on, 0).len(), 3);
    let ch = b.sync(&off, 1);
    assert_eq!(ch.len(), 3);
    assert!(ch
        .iter()
        .all(|c| matches!(c, Change::Removed { spawn: 7, .. })));
    assert!(b.zones_of(7).is_empty());
    assert_eq!(b.join(7, 0, 1), None);
    assert!(b.sync(&off, 2).is_empty(), "tắt thì không ra con nào");
    assert_eq!(b.sync(&on, 3).len(), 3);
}

#[test]
fn config_changes_apply_on_the_next_sync() {
    let three = cat_with("[[map_boss]]\nspawn = 7\nzones = [0, 1, 2]\n");
    let one = cat_with("[[map_boss]]\nspawn = 7\nzones = [0, 1, 2]\ncount = 1\n");
    let moved = cat_with("[[map_boss]]\nspawn = 7\nzones = [5]\n");
    let mut b = MapBosses::new(9);
    b.sync(&three, 0);
    // Đang có người đánh khu 2: bớt con thì bỏ con không ai đánh trước.
    b.join(7, 2, 1).unwrap();
    let ch = b.sync(&one, 1);
    assert_eq!(ch.len(), 2);
    assert_eq!(b.zones_of(7), vec![2]);
    // Đổi danh sách khu: con ở khu cũ biến mất, con mới ra ở khu 5.
    let ch = b.sync(&moved, 2);
    assert_eq!(
        ch,
        vec![
            Change::Removed { spawn: 7, zone: 2 },
            Change::Spawned { spawn: 7, zone: 5 }
        ]
    );
    // Bỏ khỏi cấu hình.
    let none = cat_with("");
    assert_eq!(
        b.sync(&none, 3),
        vec![Change::Removed { spawn: 7, zone: 5 }]
    );
}

#[test]
fn bad_configs_are_reported() {
    let bad = [
        ("[[map_boss]]\nspawn = 99\n", "spawn 99 không có"),
        ("[[map_boss]]\nspawn = 1\n", "không phải boss"),
        ("[[map_boss]]\nspawn = 6\n", "đã là world_boss"),
        (
            "[[map_boss]]\nspawn = 7\nzones = []\n",
            "zones không được trống",
        ),
        (
            "[[map_boss]]\nspawn = 7\nzones = [100]\n",
            "khu phải nhỏ hơn",
        ),
        ("[[map_boss]]\nspawn = 7\nzones = [1, 1]\n", "khu trùng"),
        (
            "[[map_boss]]\nspawn = 7\nzones = [1]\ncount = 2\n",
            "count lớn hơn",
        ),
        ("[[map_boss]]\nspawn = 7\nhp = 0\n", "hp phải lớn hơn 0"),
        (
            "[[map_boss]]\nspawn = 7\nrespawn_secs = 0\n",
            "respawn_secs",
        ),
        (
            "[[map_boss]]\nspawn = 7\n[[map_boss]]\nspawn = 7\n",
            "hai lần",
        ),
        (
            "[[map_boss]]\nspawn = 7\nspots = [[2300, 400], [60000, 400]]\n",
            "nằm ngoài bản đồ",
        ),
    ];
    for (toml, want) in bad {
        let err = Catalog::parse(&format!("{SAMPLE}\n{EXTRA}\n{toml}"))
            .err()
            .unwrap_or_default();
        assert!(err.contains(want), "{toml}: {err}");
    }
}

#[test]
fn respawn_now_brings_back_dead_bosses_on_the_next_sync() {
    let cat = cat_with("[[map_boss]]\nspawn = 7\nzones = [1, 2]\nhp = 10\nrespawn_secs = 3600\n");
    let mut b = MapBosses::new(3);
    b.sync(&cat, 0);
    assert_eq!(b.respawn_now(7), 0, "đủ con thì không có con nào chờ");
    let g = b.join(7, 1, 1).unwrap().gen;
    assert!(b.hit(&cat, 7, 1, g, 1, 10, 1_000).unwrap().killed);
    assert_eq!((b.pending(7), b.next_spawn(7)), (1, Some(3_601_000)));
    assert!(b.sync(&cat, 2_000).is_empty(), "chưa tới giờ");
    assert_eq!(b.respawn_now(7), 1);
    assert_eq!(
        b.sync(&cat, 2_000),
        vec![Change::Spawned { spawn: 7, zone: 1 }]
    );
    assert_eq!((b.pending(7), b.next_spawn(7)), (0, None));
    assert_eq!(b.respawn_now(99), 0);
}

#[test]
fn each_appearance_stands_on_one_of_the_spots() {
    // Không khai spots: đứng ở x, y của spawn.
    let cat = cat_with("[[map_boss]]\nspawn = 7\nzones = [0]\n");
    let mut b = MapBosses::new(3);
    b.sync(&cat, 0);
    assert_eq!(b.position(7, 0), Some((2300, 400)));
    assert_eq!(b.position(7, 1), None);

    let spots = [(100, 200), (300, 200), (500, 300)];
    let cat = cat_with(
        "[[map_boss]]\nspawn = 7\nzones = [0]\nhp = 10\nrespawn_secs = 1\nspots = [[100, 200], [300, 200], [500, 300]]\n",
    );
    let mut b = MapBosses::new(3);
    let mut seen = HashSet::new();
    let mut now = 0;
    for _ in 0..40 {
        b.sync(&cat, now);
        let at = b.position(7, 0).unwrap();
        assert!(spots.contains(&at), "{at:?}");
        seen.insert(at);
        let gen = b.alive(7, 0).unwrap().gen;
        assert!(b.hit(&cat, 7, 0, gen, 1, 10, now).unwrap().killed);
        assert_eq!(b.position(7, 0), None, "chết thì không còn chỗ đứng");
        now += 1_000;
    }
    assert_eq!(seen.len(), spots.len(), "ra lại ở chỗ khác nhau");
}

/// Hai chỗ của một boss lang thang: spawn 7 (bản đồ 2) và spawn 8 (bản đồ 1), cùng quái 4.
fn roaming() -> Catalog {
    cat_with(
        r#"
[[spawn]]
id = 8
mob = 4
map = 1
x = 300
y = 400
respawn_secs = 40

[[map_boss]]
spawn = 7
roam = "Hổ"
zones = [3, 4]
hp = 100
respawn_secs = 1800

[[map_boss]]
spawn = 8
roam = "Hổ"
zones = [5]
hp = 100
respawn_secs = 1800
"#,
    )
}

#[test]
fn a_roaming_boss_lives_once_and_comes_back_on_another_map_after_respawn() {
    let cat = roaming();
    let mut problems = Vec::new();
    map_problems(&cat, &mut problems);
    assert!(problems.is_empty(), "{problems:?}");
    let mut b = MapBosses::new(11);
    let ch = b.sync(&cat, 0);
    assert_eq!(ch.len(), 1, "cả nhóm một con: {ch:?}");
    let Change::Spawned { spawn, zone } = ch[0] else {
        panic!("{ch:?}")
    };
    assert!(b.roams(7) && b.roams(8));
    assert!(b.sync(&cat, 1).is_empty(), "đang sống thì không thêm con");
    assert_eq!((b.pending(spawn), b.next_spawn(spawn)), (0, None));
    let a = b.join(spawn, zone, 1).unwrap();
    assert!(
        b.hit(&cat, spawn, zone, a.gen, 1, 1000, 100)
            .unwrap()
            .killed
    );
    assert_eq!(b.next_spawn(7), Some(100 + 1_800_000));
    assert_eq!(b.pending(8), 1);
    assert!(b.sync(&cat, 1_800_099).is_empty(), "chưa tới 30 phút");
    let ch = b.sync(&cat, 1_800_100);
    let [Change::Spawned {
        spawn: again,
        zone: z2,
    }] = ch[..]
    else {
        panic!("{ch:?}")
    };
    assert_ne!(again, spawn, "ra lại ở bản đồ khác");
    assert!(cat.map_boss(again).unwrap().zones.contains(&z2));
    assert_eq!(b.zones_of(spawn), Vec::<u8>::new());
}

const REMIND_MS: u64 = ROAM_REMIND_SECS as u64 * 1_000;

#[test]
fn a_living_roaming_boss_is_reminded_every_ten_minutes_and_admin_can_bring_it_back() {
    let cat = roaming();
    let mut b = MapBosses::new(4);
    let Change::Spawned { spawn, zone } = b.sync(&cat, 0)[0] else {
        panic!()
    };
    assert!(b.reminders(REMIND_MS - 1).is_empty());
    assert_eq!(b.reminders(REMIND_MS), vec![(spawn, zone)]);
    assert!(b.reminders(REMIND_MS + 1).is_empty(), "vừa báo");
    let a = b.join(spawn, zone, 9).unwrap();
    b.hit(&cat, spawn, zone, a.gen, 1, 100, 5);
    assert!(
        b.reminders(10 * REMIND_MS).is_empty(),
        "chết rồi thì không báo"
    );
    assert_eq!(b.respawn_now(spawn), 1);
    assert_eq!(b.sync(&cat, 6).len(), 1, "Ra ngay");
}

#[test]
fn an_empty_roam_name_is_a_problem() {
    let err = Catalog::parse(&format!(
        "{SAMPLE}\n{EXTRA}\n[[map_boss]]\nspawn = 7\nroam = \" \"\n"
    ))
    .unwrap_err();
    assert!(
        err.to_string()
            .contains("map_boss 7: roam không được trống"),
        "{err}"
    );
}
#[test]
fn the_reminder_pace_is_set_per_boss_and_zero_turns_it_off() {
    let cat = roam_cat("remind_secs = 60");
    let mut b = MapBosses::new(4);
    b.sync(&cat, 0);
    assert!(b.reminders(59_999).is_empty());
    assert_eq!(b.reminders(60_000), vec![(7, 0)]);
    let cat = roam_cat("remind_secs = 0");
    let mut b = MapBosses::new(4);
    b.sync(&cat, 0);
    assert!(b.reminders(100 * REMIND_MS).is_empty(), "0 là không nhắc");
    // Khởi động server: con ra lúc chưa ai vào vẫn được báo một lần.
    b.remind_soon();
    assert_eq!(b.reminders(1), vec![(7, 0)]);
    assert!(b.reminders(100 * REMIND_MS).is_empty());
}

#[test]
fn a_roaming_boss_fights_by_turns_unless_admin_sets_the_clock() {
    let rules = |row: &str| roam_cat(row).map_boss(7).unwrap().roam_rules().unwrap();
    let blow = |lo, hi, kill| PctBlow { lo, hi, kill };
    // `roam_cat` đặt sẵn blow_pct = [20, 40]: chỉ của trận tính giờ, không lẫn sang trận theo lượt.
    let r = rules("");
    assert_eq!((r.fight, r.blow), (RoamFight::Turns, blow(10, 15, 3)));
    let r = rules("turn_blow_pct = [5, 8]\nturn_kill_pct = 0");
    assert_eq!((r.fight, r.blow), (RoamFight::Turns, blow(5, 8, 0)));
    let r = rules("fight = \"timed\"\nturn_blow_pct = [5, 8]");
    assert_eq!(
        (r.fight, r.blow),
        (RoamFight::Timed, blow(20, 40, ROAM_KILL_PCT))
    );
}

/// Boss lang thang ở spawn 7 (máu 1000, ai gây từ 50 sát thương được chia) với `prizes` cho trước.
fn roam_cat(prizes: &str) -> Catalog {
    cat_with(&format!(
        "[[map_boss]]\nspawn = 7\nroam = \"Hổ\"\nzones = [0]\nhp = 1000\nloot_min = 50\nblow_pct = [20, 40]\n{prizes}\n"
    ))
}

/// Giết con boss của `cat` bằng các nhát (người, sát thương) theo thứ tự, trả phần chia.
fn kill(cat: &Catalog, seed: u64, hits: &[(i64, u64)]) -> RoamLoot {
    let mut b = MapBosses::new(seed);
    b.sync(cat, 0);
    let j = b.join(7, 0, 1).unwrap();
    assert!(b.take_loot().is_empty());
    for &(id, amount) in hits {
        b.hit(cat, 7, 0, j.gen, id, amount, 3);
    }
    let mut loot = b.take_loot();
    assert_eq!(loot.len(), 1, "{loot:?}");
    assert!(b.take_loot().is_empty(), "lấy một lần");
    let l = loot.remove(0);
    assert_eq!((l.spawn, l.zone, l.gen, l.at), (7, 0, j.gen, 3));
    l
}

#[test]
fn a_dead_roaming_boss_gives_one_prize_to_each_player_over_the_minimum() {
    let cat = roam_cat(
        "prizes = [{ picks = [{ item = 1, qty = 2 }] }, \
         { picks = [{ item = 1, qty = 5, weight = 0 }, { item = 1, qty = 3, weight = 2, locked = false }] }]",
    );
    let def = cat.map_boss(7).unwrap();
    let mut b = MapBosses::new(1);
    b.sync(&cat, 0);
    assert_eq!(
        b.join(7, 0, 1).unwrap().roam,
        def.roam_rules(),
        "đòn theo % máu"
    );
    for seed in 0..50 {
        let l = kill(&cat, seed, &[(1, 30), (2, 300), (2, 0), (3, 5_000)]);
        let ids: Vec<(i64, u64)> = l.shares.iter().map(|s| (s.id, s.damage)).collect();
        assert_eq!(
            ids,
            vec![(3, 670), (2, 300)],
            "người 1 chưa đủ 50 sát thương"
        );
        let mut got: Vec<(u64, bool)> = l
            .shares
            .iter()
            .map(|s| s.prize.map(|p| (p.qty, p.locked)).unwrap())
            .collect();
        got.sort_unstable();
        assert_eq!(
            got,
            vec![(2, true), (3, false)],
            "hai phần, mỗi người một; món tỉ lệ 0 không ra"
        );
    }
}

#[test]
fn when_prizes_run_short_the_winners_are_drawn_by_damage() {
    let cat = roam_cat("prizes = [{ count = 1, picks = [{ item = 1 }] }]");
    let mut big = 0;
    for seed in 0..400 {
        let l = kill(&cat, seed, &[(1, 100), (2, 900)]);
        let won: Vec<i64> = l
            .shares
            .iter()
            .filter(|s| s.prize.is_some())
            .map(|s| s.id)
            .collect();
        assert_eq!(won.len(), 1, "một phần quà, một người");
        big += (won[0] == 2) as u32;
    }
    assert!(
        (320..=395).contains(&big),
        "gây 90% sát thương thì trúng khoảng 90%: {big}"
    );
}

#[test]
fn a_prize_kind_with_more_parts_comes_up_more_often() {
    let cat = roam_cat(
        "prizes = [{ count = 3, picks = [{ item = 1, qty = 1 }] }, { count = 1, picks = [{ item = 1, qty = 9 }] }]",
    );
    let mut many = 0;
    for seed in 0..400 {
        let l = kill(&cat, seed, &[(1, 1_000)]);
        many += (l.shares[0].prize.unwrap().qty == 1) as u32;
    }
    assert!((260..=340).contains(&many), "3 trên 4 phần: {many}");
}

#[test]
fn no_prizes_means_nobody_gets_anything_and_a_plain_map_boss_leaves_no_loot() {
    let l = kill(&roam_cat(""), 1, &[(1, 1_000)]);
    assert_eq!(l.shares.len(), 1);
    assert_eq!(l.shares[0].prize, None);
    let cat = cat_with("[[map_boss]]\nspawn = 7\nzones = [0]\nhp = 10\n");
    assert_eq!(cat.map_boss(7).unwrap().roam_rules(), None);
    let mut b = MapBosses::new(1);
    b.sync(&cat, 0);
    let j = b.join(7, 0, 1).unwrap();
    assert_eq!(j.roam, None);
    assert!(b.hit(&cat, 7, 0, j.gen, 1, 10, 1).unwrap().killed);
    assert!(b.take_loot().is_empty());
}

#[test]
fn roaming_fight_numbers_and_prizes_are_checked() {
    for (row, want) in [
        ("blow_pct = [0, 10]", "blow_pct"),
        ("blow_pct = [50, 20]", "blow_pct"),
        ("blow_pct = [20, 101]", "blow_pct"),
        ("kill_pct = 101", "kill_pct"),
        ("turn_blow_pct = [0, 10]", "turn_blow_pct"),
        ("turn_kill_pct = 101", "turn_kill_pct"),
        ("remind_secs = 59", "remind_secs"),
        ("remind_secs = 86401", "remind_secs"),
        (
            "prizes = [{ count = 0, picks = [{ item = 1 }] }]",
            "mỗi loại từ 1 phần",
        ),
        (
            "prizes = [{ count = 501, picks = [{ item = 1 }] }]",
            "không quá 500 phần",
        ),
        ("prizes = [{ picks = [] }]", "phần quà 1: cần từ 1"),
        (
            "prizes = [{ picks = [{ item = 999 }] }]",
            "vật phẩm 999 không có",
        ),
        ("prizes = [{ picks = [{ item = 1, weight = 0 }] }]", "tỉ lệ"),
        ("prizes = [{ picks = [{ item = 1, qty = 0 }] }]", "số lượng"),
        ("last_hit = [{ item = 999 }]", "quà kết liễu: vật phẩm 999 không có"),
        ("last_hit = [{ item = 1, weight = 0 }]", "quà kết liễu: tỉ lệ"),
        ("last_hit = [{ item = 1, qty = 70000 }]", "quà kết liễu: vật phẩm 1 số lượng"),
        (
            "prizes = [{ picks = [{ item = 1, qty = 70000 }] }]",
            "số lượng",
        ),
        // Cộng u32 thì 4294967295 + 2 tràn về 1 và lọt kiểm.
        (
            "prizes = [{ count = 4294967295, picks = [{ item = 1 }] }, { count = 2, picks = [{ item = 1 }] }]",
            "không quá 500 phần",
        ),
    ] {
        let err = Catalog::parse(&format!(
            "{SAMPLE}\n{EXTRA}\n[[map_boss]]\nspawn = 7\nroam = \"Hổ\"\n{row}\n"
        ))
        .unwrap_err();
        assert!(err.to_string().contains(want), "{row}: {err}");
    }
    let xu = crate::wallet::MONEY_XU;
    Catalog::parse(&format!(
        "{SAMPLE}\n{EXTRA}\n[[map_boss]]\nspawn = 7\nroam = \"Hổ\"\nprizes = [{{ picks = [{{ item = {xu}, qty = 500000 }}] }}]\n"
    ))
    .expect("Xu được quá 65535");
    Catalog::parse(&format!(
        "{SAMPLE}\n{EXTRA}\n[[map_boss]]\nspawn = 7\nroam = \"Hổ\"\nprizes = [{{ picks = [{{ item = {xu}, qty = 5000000000 }}] }}]\n"
    ))
    .expect("Xu được quá u32");
    for row in [
        "kill_pct = 5",
        "fight = \"timed\"",
        "turn_blow_pct = [5, 8]",
        "turn_kill_pct = 5",
        "remind_secs = 60",
        "loot_min = 1",
        "prizes = [{ picks = [{ item = 1 }] }]",
        "last_hit = [{ item = 1 }]",
    ] {
        let err = Catalog::parse(&format!(
            "{SAMPLE}\n{EXTRA}\n[[map_boss]]\nspawn = 7\n{row}\n"
        ))
        .unwrap_err();
        assert!(
            err.to_string().contains("chỉ dùng cho boss lang thang"),
            "{row}: {err}"
        );
    }
}

#[test]
fn a_prize_goes_out_as_one_mail_money_as_money_items_as_items() {
    let cat = Catalog::sample();
    let share = |id, item, locked| Share {
        id,
        damage: 900,
        prize: Some(RoamPick {
            item,
            qty: 70_000,
            weight: 1,
            locked,
        }),
    };
    let loot = RoamLoot {
        spawn: 9,
        zone: 0,
        gen: 4,
        at: 1_000,
        shares: Vec::new(),
        last_hit: Some((
            5,
            RoamPick {
                item: 1,
                qty: 3,
                weight: 1,
                locked: true,
            },
        )),
    };
    let (id, m) = loot.last_hit_mail(&cat, "s", "t", "b").unwrap();
    assert_eq!(id, 5);
    assert_eq!(
        m.key.as_deref(),
        Some("roam:9:4:1000:5:last"),
        "khác khoá thư phần quà chia"
    );
    assert_eq!(
        (m.items[0].item_id, m.items[0].qty, m.items[0].locked),
        (1, 3, true)
    );
    let m = loot
        .mail(
            &cat,
            &share(5, crate::wallet::MONEY_XU, true),
            "Hệ Thống",
            "t",
            "b",
        )
        .unwrap();
    assert_eq!((m.xu, m.items.len()), (70_000, 0));
    assert_eq!(m.key.as_deref(), Some("roam:9:4:1000:5"));
    let m = loot.mail(&cat, &share(6, 1, false), "s", "t", "b").unwrap();
    assert_eq!((m.xu, m.items.len()), (0, 1));
    let it = m.items[0];
    assert_eq!((it.item_id, it.qty, it.locked), (1, u16::MAX, false));
    let none = Share {
        id: 7,
        damage: 900,
        prize: None,
    };
    assert!(loot.mail(&cat, &none, "s", "t", "b").is_none());
}

#[test]
fn the_killer_over_the_minimum_gets_the_last_hit_prize_on_top_of_a_share() {
    let cat = roam_cat(
        "prizes = [{ count = 5, picks = [{ item = 1, qty = 1 }] }]\n\
         last_hit = [{ item = 1, qty = 7, weight = 0 }, { item = 1, qty = 9, weight = 3, locked = false }]",
    );
    for seed in 0..30 {
        // Người 2 chém nhát cuối.
        let l = kill(&cat, seed, &[(1, 600), (2, 500)]);
        let (id, p) = l.last_hit.expect("có quà kết liễu");
        assert_eq!(id, 2);
        assert_eq!((p.qty, p.locked), (9, false), "món tỉ lệ 0 không ra");
        assert!(
            l.shares.iter().all(|s| s.prize.is_some()),
            "vẫn có phần quà chia"
        );
    }
    // Nhát cuối của người chưa đủ 50 sát thương: không có quà kết liễu.
    let l = kill(&cat, 1, &[(1, 990), (2, 10)]);
    assert_eq!(l.last_hit, None);
    // Không đặt quà kết liễu: không có.
    let l = kill(
        &roam_cat("prizes = [{ picks = [{ item = 1 }] }]"),
        1,
        &[(1, 1_000)],
    );
    assert_eq!(l.last_hit, None);
}
