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
    assert_eq!(b.join(7, other, 1), Err(NOT_HERE));
    let a = b.join(7, zone, 1).unwrap();
    let c = b.join(7, zone, 2).unwrap();
    assert_eq!((a.gen, a.hp, a.max_hp), (c.gen, 100, 100));
    // Hai người cùng trừ một thanh máu.
    assert_eq!(b.hit(&cat, 7, zone, a.gen, 30, 10).unwrap().hp, 70);
    assert_eq!(b.hp_of(7, zone, c.gen), Some(70));
    let h = b.hit(&cat, 7, zone, c.gen, 500, 20).unwrap();
    assert_eq!((h.credited, h.hp, h.killed), (70, 0, true));
    assert_eq!(b.hp_of(7, zone, a.gen), None, "người kia thấy boss đã chết");
    assert!(b.hit(&cat, 7, zone, a.gen, 1, 21).is_none());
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
    assert_eq!(b.join(7, 0, 1), Err(NOT_HERE));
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
    assert!(b.hit(&cat, 7, 1, g, 10, 1_000).unwrap().killed);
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
        assert!(b.hit(&cat, 7, 0, gen, 10, now).unwrap().killed);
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
    assert!(b.hit(&cat, spawn, zone, a.gen, 1000, 100).unwrap().killed);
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

#[test]
fn a_living_roaming_boss_is_reminded_every_ten_minutes_and_admin_can_bring_it_back() {
    let cat = roaming();
    let mut b = MapBosses::new(4);
    let Change::Spawned { spawn, zone } = b.sync(&cat, 0)[0] else {
        panic!()
    };
    assert!(b.reminders(ROAM_REMIND_MS - 1).is_empty());
    assert_eq!(b.reminders(ROAM_REMIND_MS), vec![(spawn, zone)]);
    assert!(b.reminders(ROAM_REMIND_MS + 1).is_empty(), "vừa báo");
    let a = b.join(spawn, zone, 9).unwrap();
    b.hit(&cat, spawn, zone, a.gen, 100, 5);
    assert!(
        b.reminders(10 * ROAM_REMIND_MS).is_empty(),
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
