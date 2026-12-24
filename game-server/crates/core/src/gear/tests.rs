use super::*;
use crate::data::EquipSlot;
use crate::model::{BagItem, Equipped, Player};

/// Món vũ khí bậc 51 đầu tiên của bảng (không cố định).
fn weapon51(cat: &Catalog) -> u32 {
    cat.items
        .iter()
        .find(|i| {
            i.equip
                .as_ref()
                .is_some_and(|e| e.slot == EquipSlot::Weapon && e.level == 51 && !e.fixed)
        })
        .expect("có vũ khí bậc 51")
        .id
}

fn r(stat: Stat, min: u32, max: u32) -> StatRange {
    StatRange {
        stat,
        min,
        max,
        weight: 1,
        always: false,
    }
}

/// Hệ số phẩm chất của game gốc (Thường, Hiếm, Quý, Sử Thi) [Đo: 638/638 bản ghi]. world.toml giờ là số chủ game chọn
/// (admin production 12/12: [100, 110, 120, 130]); test cơ chế và số đo trên đồ Hiếm đặt lại bảng này cho dễ đọc.
const GOC_QUALITY: [u32; 4] = [100, 100, 115, 130];

/// Bộ cùng hệ và thưởng đúng hệ như world.toml trước 12/12 (bậc 4 món +8%, bậc 6 món +4%; đúng hệ Quý, Sử Thi +5%), để
/// test cơ chế không theo số chủ game chọn (admin production 12/12: bậc 2/4/6 món +2/4/6%, Sử Thi đúng hệ +10%).
fn old_sets(mut cat: Catalog) -> Catalog {
    cat.gear.sets = vec![
        SetTier {
            need: 4,
            attack_percent: 8,
            hp_percent: 8,
            min_quality: 2,
        },
        SetTier {
            need: 6,
            attack_percent: 4,
            hp_percent: 4,
            min_quality: 2,
        },
    ];
    cat.gear.element_match_percent = [0, 0, 5, 5];
    cat
}

fn with_kind(mut cat: Catalog) -> Catalog {
    cat.gear.quality_percent = GOC_QUALITY;
    cat.gear
        .kinds
        .retain(|k| !(k.slot == EquipSlot::Weapon && k.tier == 51));
    cat.gear.kinds.push(GearKind {
        slot: EquipSlot::Weapon,
        tier: 51,
        main: r(Stat::Attack, 20, 34),
        subs: 2,
        pool: vec![
            r(Stat::Power, 3, 6),
            r(Stat::Inner, 3, 6),
            r(Stat::Crit, 1, 2),
        ],
    });
    cat
}

#[test]
fn roll_zero_keeps_the_fixed_stats_of_the_item_table() {
    let cat = with_kind(Catalog::measured());
    let id = weapon51(&cat);
    let eq = cat.item(id).unwrap().equip.clone().unwrap();
    let base = base_lines(&cat, id, 0, 3);
    assert!(base.contains(&(Stat::Attack, eq.attack)), "{base:?}");
    assert!(base.iter().all(|&(s, v)| value(&eq, s) == v));
}

#[test]
fn rolled_main_stays_in_range_and_subs_are_distinct_pool_stats() {
    let cat = with_kind(Catalog::measured());
    let id = weapon51(&cat);
    let mut seen = std::collections::HashSet::new();
    for roll in 1..2_000u64 {
        let l = base_lines(&cat, id, roll, 1);
        assert_eq!(l.len(), 3, "chính + 2 phụ");
        assert_eq!(l[0].0, Stat::Attack);
        assert!((20..=34).contains(&l[0].1), "{l:?}");
        seen.insert(l[0].1);
        assert_ne!(l[1].0, l[2].0);
        for &(s, v) in &l[1..] {
            let r = cat
                .gear
                .kinds
                .iter()
                .find(|k| k.tier == 51 && k.slot == EquipSlot::Weapon)
                .unwrap();
            let r = r.pool.iter().find(|r| r.stat == s).expect("phụ trong bộ");
            assert!((r.min..=r.max).contains(&v));
        }
        assert_eq!(
            base_lines(&cat, id, roll, 1),
            l,
            "cùng mã bốc thì cùng chỉ số"
        );
    }
    assert_eq!(seen.len(), 15, "bốc đủ 20..=34");
}

#[test]
fn always_lines_come_first_and_weights_bias_the_rest() {
    let mut cat = with_kind(Catalog::measured());
    let k = cat.gear.kinds.last_mut().unwrap();
    k.pool = vec![
        StatRange {
            always: true,
            ..r(Stat::Crit, 2, 4)
        },
        StatRange {
            weight: 9,
            ..r(Stat::Hp, 100, 200)
        },
        r(Stat::Power, 3, 6),
    ];
    let id = weapon51(&cat);
    let mut hp = 0;
    for roll in 1..=1_000u64 {
        let l = base_lines(&cat, id, roll, 1);
        assert_eq!(l.len(), 3);
        assert_eq!(l[1].0, Stat::Crit, "dòng always luôn có, đứng trước");
        hp += (l[2].0 == Stat::Hp) as u32;
    }
    assert!((850..=950).contains(&hp), "sinh lực 9/10: {hp}");
}

#[test]
fn quality_scales_every_line() {
    let cat = with_kind(Catalog::measured());
    let id = weapon51(&cat);
    for roll in [1, 77, 4_000_000_000] {
        let rare = base_lines(&cat, id, roll, 1);
        let epic = base_lines(&cat, id, roll, 3);
        for (a, b) in rare.iter().zip(&epic) {
            assert_eq!(a.0, b.0);
            assert_eq!(b.1, (a.1 * 130 + 50) / 100);
        }
    }
}

#[test]
fn plus_uses_the_table_then_continues_the_last_step_and_falls_back_to_20_percent() {
    let mut cat = Catalog::measured();
    cat.gear.quality_percent = GOC_QUALITY;
    cat.gear.plus = vec![PlusRow {
        tier: 51,
        stat: Stat::Defense,
        add: vec![3, 7, 12],
    }];
    assert_eq!(plus_add(&cat, 51, Stat::Defense, 15, 0, 1), 0);
    assert_eq!(plus_add(&cat, 51, Stat::Defense, 15, 2, 1), 7);
    assert_eq!(plus_add(&cat, 51, Stat::Defense, 15, 5, 1), 12 + 5 * 2);
    assert_eq!(
        plus_add(&cat, 51, Stat::Attack, 16, 2, 1),
        22 - 16,
        "không có bảng: 20%/cấp"
    );
    assert_eq!(
        plus_add(&cat, 51, Stat::Defense, 0, 5, 1),
        0,
        "dòng 0 không cộng"
    );
}

#[test]
fn builtin_plus_table_matches_the_measured_tier_51_items() {
    // Đo MN1 (30/11): 6 món bậc 51 phẩm chất 1, +6 (s2c/9) và +7 (s2c/1258). Gốc = tổng +6 trừ bảng ở +6. Đồ Hiếm game
    // gốc ×100%; world.toml giờ ×110% (chủ game chọn, admin production 12/12) nên đặt lại hệ số game gốc.
    let mut cat = Catalog::measured();
    cat.gear.quality_percent = GOC_QUALITY;
    let worn: [(Stat, u32, u32); 9] = [
        (Stat::Defense, 43, 50), // Vòng Anh Hùng
        (Stat::Agility, 47, 54), // Vòng Anh Hùng, dòng phụ
        (Stat::Attack, 62, 71),  // Kiếm Anh Hùng
        (Stat::Inner, 41, 48),   // Kiếm Anh Hùng, dòng phụ
        (Stat::Attack, 52, 61),  // Nhẫn Quỷ
        (Stat::Crit, 6, 7),      // Nhẫn Quỷ, dòng phụ
        (Stat::Defense, 45, 52), // Giày Anh Hùng
        (Stat::Hp, 483, 548),    // Giày Anh Hùng, dòng phụ
        (Stat::Crit, 7, 8),      // Dây Chuyền Chữ Thập, dòng phụ
    ];
    for (stat, at6, at7) in worn {
        let base = at6 - plus_add(&cat, 51, stat, 1, 6, 1);
        assert_eq!(base + plus_add(&cat, 51, stat, base, 7, 1), at7, "{stat:?}");
    }
    let shoes = cat
        .gear
        .kinds
        .iter()
        .find(|k| k.slot == EquipSlot::Shoes && k.tier == 51)
        .unwrap();
    let hp = shoes.pool.iter().find(|r| r.stat == Stat::Hp).unwrap();
    // Chủ game chọn (admin production, chép về 13/12) sinh lực Giày bậc 51 64–128 (12/12: 81–162); game gốc [Đo] 157–228,
    // chứa gốc 483 − 255 = 228 của Giày Anh Hùng.
    assert_eq!((hp.min, hp.max), (64, 128));
}

/// `v` × 1,3 làm tròn nửa lên (luật bậc 151, project đặt).
fn x13(v: u32) -> u32 {
    (v * 13 + 5) / 10
}

#[test]
fn tier_151_weapons_roll_the_owners_ranges() {
    // Vũ khí cấp 151 bốc như vũ khí 101, cùng số dòng phụ và bộ chỉ số phụ; +N = bậc 101 × 1,3 (project đặt). Khoảng chính
    // và phụ là số chủ game chọn (admin production, chép về 13/12): tấn công 37–51, phụ 24–48, chí mạng 4–7 (project đặt
    // trước đó: × 1,3 của bậc 101 game gốc, tấn công 29–49). Số bốc so với khoảng của bảng nên dùng hệ số Hiếm game gốc
    // ×100% (world.toml: ×110%, chủ game chọn).
    let mut cat = Catalog::measured();
    cat.gear.quality_percent = GOC_QUALITY;
    let find = |tier| {
        cat.gear
            .kinds
            .iter()
            .find(|k| k.slot == EquipSlot::Weapon && k.tier == tier)
            .unwrap()
    };
    let (k101, k151) = (find(101), find(151));
    assert_eq!((k151.main.stat, k151.subs), (k101.main.stat, k101.subs));
    assert_eq!((k151.main.min, k151.main.max), (37, 51));
    assert_eq!(k151.pool.len(), k101.pool.len());
    for (a, b) in k101.pool.iter().zip(&k151.pool) {
        assert_eq!((b.stat, b.weight, b.always), (a.stat, a.weight, a.always));
        let want = if b.stat == Stat::Crit {
            (4, 7)
        } else {
            (24, 48)
        };
        assert_eq!((b.min, b.max), want, "{:?}", a.stat);
    }
    for p101 in cat.gear.plus.iter().filter(|p| p.tier == 101) {
        let p151 = cat
            .gear
            .plus
            .iter()
            .find(|p| p.tier == 151 && p.stat == p101.stat)
            .unwrap_or_else(|| panic!("thiếu +N bậc 151 {:?}", p101.stat));
        let want: Vec<u32> = p101.add.iter().map(|&v| x13(v)).collect();
        assert_eq!(p151.add, want, "{:?}", p101.stat);
        assert_eq!(p151.add.len(), 16);
    }

    for id in 738..=743u32 {
        let eq = cat.item(id).unwrap().equip.clone().unwrap();
        assert_eq!((eq.slot, eq.level), (EquipSlot::Weapon, 151), "món {id}");
        assert_eq!(tier(&cat, &eq), 151);
        assert!(rollable(&cat, id));
        assert_eq!(
            crate::smith::item_plus_cap(&cat, cat.item(id).unwrap(), 151),
            20
        );
        // Mã 0 (quà): chỉ số cố định trong khoảng.
        let fixed = base_lines(&cat, id, 0, 1);
        assert_eq!(fixed.len(), 4, "món {id}: chính + 3 phụ");
        for &(s, v) in &fixed {
            let r = std::iter::once(&k151.main)
                .chain(&k151.pool)
                .find(|r| r.stat == s)
                .unwrap();
            assert!((r.min..=r.max).contains(&v), "món {id} {s:?} {v}");
        }
        for roll in 1..=200u64 {
            let base = base_lines(&cat, id, roll, 1);
            assert_eq!(base.len(), 4);
            assert_eq!(base[0].0, Stat::Attack);
            assert!((37..=51).contains(&base[0].1), "{base:?}");
            for &(s, v) in &base[1..] {
                let r = k151.pool.iter().find(|r| r.stat == s).unwrap();
                assert!((r.min..=r.max).contains(&v), "{s:?} {v}");
            }
            // Sử Thi × 1,30 trên phần gốc và phần +16.
            let epic = lines(&cat, id, roll, 3, 16);
            assert_eq!(epic[0].plus, (345 * 130 + 50) / 100);
        }
    }
}

#[test]
fn tier_151_set_gear_rolls_the_owners_ranges() {
    // Nón, Áo, Giày, Nhẫn, Dây chuyền cấp 151 (48 món 750–797 của 6 bộ 151) bốc theo bảng bậc 151 của ô đó: cùng chỉ số
    // chính, số dòng phụ và bộ chỉ số phụ như bậc 101. Số là của chủ game (admin production, chép về 13/12): chính và phụ
    // dưới đây (stat, min, max), không dòng always (project đặt trước đó: × 1,3 của bậc 101 game gốc). Số bốc so với
    // khoảng của bảng: hệ số Hiếm game gốc ×100%.
    let mut cat = Catalog::measured();
    cat.gear.quality_percent = GOC_QUALITY;
    let owner151 = |slot| -> Vec<(Stat, u32, u32)> {
        use Stat::*;
        match slot {
            EquipSlot::Hat => vec![
                (Hp, 140, 281),
                (Power, 16, 31),
                (Inner, 16, 31),
                (Agility, 16, 31),
                (Vitality, 16, 31),
            ],
            EquipSlot::Armor => vec![
                (Hp, 281, 562),
                (Power, 16, 21),
                (Inner, 16, 21),
                (Agility, 16, 21),
                (Vitality, 16, 21),
            ],
            EquipSlot::Shoes => vec![
                (Agility, 16, 31),
                (Hp, 140, 281),
                (Vitality, 16, 31),
                (Inner, 16, 31),
                (Power, 16, 31),
                (Crit, 4, 7),
            ],
            EquipSlot::Ring => vec![
                (Crit, 3, 5),
                (Hp, 281, 421),
                (Power, 31, 47),
                (Inner, 31, 47),
                (Agility, 31, 47),
                (Vitality, 31, 47),
            ],
            _ => vec![
                (Crit, 4, 7),
                (Hp, 281, 421),
                (Power, 31, 47),
                (Inner, 31, 47),
                (Agility, 31, 47),
                (Vitality, 31, 47),
            ],
        }
    };
    let find = |slot, tier| {
        cat.gear
            .kinds
            .iter()
            .find(|k| k.slot == slot && k.tier == tier)
            .unwrap_or_else(|| panic!("thiếu {slot:?} bậc {tier}"))
    };
    let slots = [
        (EquipSlot::Hat, (25, 38)),
        (EquipSlot::Armor, (33, 48)),
        (EquipSlot::Shoes, (25, 38)),
        (EquipSlot::Ring, (27, 40)),
        (EquipSlot::Necklace, (27, 40)),
    ];
    for (slot, main) in slots {
        let (k101, k151) = (find(slot, 101), find(slot, 151));
        assert_eq!((k151.main.stat, k151.subs), (k101.main.stat, k101.subs));
        assert_eq!((k151.main.min, k151.main.max), main, "{slot:?}");
        let want = owner151(slot);
        assert_eq!(k151.pool.len(), want.len(), "{slot:?}");
        for (&(stat, min, max), (a, b)) in want.iter().zip(k101.pool.iter().zip(&k151.pool)) {
            assert_eq!((b.stat, b.always), (stat, false), "{slot:?}");
            assert_eq!(a.stat, stat, "{slot:?}: bộ phụ như bậc 101");
            assert_eq!((b.min, b.max), (min, max), "{slot:?} {stat:?}");
        }
    }
    // Mọi ô trang bị có bậc 151, trừ cánh và thú cưng (bảng riêng).
    let tier151: Vec<EquipSlot> = cat
        .gear
        .kinds
        .iter()
        .filter(|k| k.tier == 151)
        .map(|k| k.slot)
        .collect();
    assert_eq!(tier151.len(), 6, "{tier151:?}");

    // Nhẫn Luyện Ngục 748, 749 (cấp 151) vẫn cố định: không bốc theo bậc 151.
    for id in [748, 749] {
        assert!(!rollable(&cat, id), "món {id}");
        let item = cat.item(id).unwrap();
        assert_eq!(base_lines(&cat, id, 12345, 1), base_lines(&cat, id, 0, 1));
        assert!(item.equip.as_ref().unwrap().fixed);
    }

    let mut ids = 0;
    for id in 750..=797u32 {
        let item = cat.item(id).unwrap_or_else(|| panic!("thiếu món {id}"));
        let eq = item.equip.clone().unwrap();
        let (slot, _) = slots[[0, 0, 1, 1, 2, 2, 3, 4][(id - 750) as usize % 8]];
        assert_eq!((eq.slot, eq.level), (slot, 151), "món {id}");
        let gender = [
            Some(0),
            Some(1),
            Some(0),
            Some(1),
            Some(0),
            Some(1),
            None,
            None,
        ][(id - 750) as usize % 8];
        assert_eq!(eq.gender, gender, "món {id}");
        assert_eq!((eq.durability, eq.hammers), (300, 5), "món {id}");
        assert_eq!(tier(&cat, &eq), 151);
        assert!(rollable(&cat, id));
        assert_eq!(crate::smith::item_plus_cap(&cat, item, 151), 20);
        let k = find(slot, 151);
        let range = |s: Stat| {
            std::iter::once(&k.main)
                .chain(&k.pool)
                .find(|r| r.stat == s)
                .unwrap_or_else(|| panic!("món {id}: {s:?} không có trong bảng"))
        };
        // Mã 0 (quà): chính + 2 phụ, chỉ số ghi sẵn của món (giữa khoảng × 1,3 cũ, chưa theo khoảng chủ game chọn 13/12),
        // nên chỉ kiểm chỉ số có trong bảng.
        let fixed = base_lines(&cat, id, 0, 1);
        assert_eq!(fixed.len(), 3, "món {id}: {fixed:?}");
        assert!(
            fixed.iter().any(|&(s, _)| s == k.main.stat),
            "món {id}: {fixed:?}"
        );
        for &(s, _) in &fixed {
            range(s);
        }
        for roll in 1..=100u64 {
            let base = base_lines(&cat, id, roll, 1);
            assert_eq!(base.len(), 3, "món {id}");
            assert_eq!(base[0].0, k.main.stat);
            for &(s, v) in &base {
                let r = range(s);
                assert!((r.min..=r.max).contains(&v), "món {id} {s:?} {v}");
            }
            // Dòng always luôn có.
            for a in k.pool.iter().filter(|r| r.always) {
                assert!(base.iter().any(|&(s, _)| s == a.stat), "món {id}: {base:?}");
            }
        }
        ids += 1;
    }
    assert_eq!(ids, 48);
}

#[test]
fn builtin_plus_table_matches_the_measured_tier_1_ring() {
    // Đo J3: Nhẫn Trơn (bậc 1, Hiếm) +0 tấn công 5, chí mạng 1; +1 6, 2; +2 8, 2 (s2c/9, s2c/1258).
    let cat = Catalog::measured();
    for (stat, at0, at1, at2) in [(Stat::Attack, 5, 6, 8), (Stat::Crit, 1, 2, 2)] {
        assert_eq!(at0 + plus_add(&cat, 1, stat, at0, 1, 1), at1, "{stat:?} +1");
        assert_eq!(at0 + plus_add(&cat, 1, stat, at0, 2, 1), at2, "{stat:?} +2");
    }
}

#[test]
fn stat_codes_are_the_it0_codes_of_the_game() {
    // docs/app/events/13-drops-items.md#mã-chỉ-số-it0
    let want = [
        (Stat::Power, 1),
        (Stat::Inner, 2),
        (Stat::Agility, 3),
        (Stat::Vitality, 4),
        (Stat::Attack, 5),
        (Stat::Defense, 6),
        (Stat::Evasion, 7),
        (Stat::Crit, 8),
        (Stat::Hp, 9),
        (Stat::Accuracy, 16),
        // Các chỉ số % của thú cưng (bảng 29).
        (Stat::Absorb, 10),
        (Stat::Pierce, 11),
        (Stat::Block, 12),
        (Stat::AttackPct, 14),
        (Stat::HpPct, 15),
        (Stat::ExpPct, 17),
        (Stat::DefensePct, 18),
        (Stat::NormalVsMob, 21),
        (Stat::SkillVsMob, 22),
        // Dòng hồi sinh của cánh: "#% hồi sinh" (mã 13 của it0).
        (Stat::Revive, 13),
    ];
    assert_eq!(want.len(), Stat::ALL.len());
    for (s, code) in want {
        assert_eq!(s.code(), code, "{s:?}");
        assert_eq!(Stat::from_code(code), Some(s));
    }
    assert_eq!(Stat::from_code(0), None);
}

#[test]
fn stats_add_the_rolled_lines_of_worn_gear() {
    let mut cat = with_kind(Catalog::measured());
    cat.gear.kinds.last_mut().unwrap().subs = 0;
    let id = weapon51(&cat);
    let worn = |roll| Player {
        equipment: vec![Equipped {
            slot: 0,
            item_id: id,
            durability: 100,
            quality: 1,
            roll,
            ..Default::default()
        }],
        ..Default::default()
    };
    let (a, b) = (12_345, 777);
    let main = |roll| base_lines(&cat, id, roll, 1)[0].1 as i64;
    let attack = |roll| crate::stats::of(&cat, &worn(roll)).attack as i64;
    assert_ne!(main(a), main(b));
    assert_eq!(attack(a) - attack(b), main(a) - main(b));
}

#[test]
fn detail_reads_worn_and_bag_items() {
    let cat = with_kind(Catalog::measured());
    let id = weapon51(&cat);
    let p = Player {
        bag: vec![BagItem {
            slot: 4,
            item_id: id,
            qty: 1,
            plus: 3,
            quality: 2,
            roll: 9,
            ..Default::default()
        }],
        ..Default::default()
    };
    let d = detail(&cat, &p, BAG, 4).unwrap();
    assert_eq!((d.item_id, d.plus, d.quality, d.tier), (id, 3, 2, 51));
    assert_eq!(d.lines, lines(&cat, id, 9, 2, 3));
    assert!(d.lines.iter().all(|l| l.plus > 0));
    assert_eq!(
        detail(&cat, &p, WORN, 0).unwrap_err(),
        crate::action::GameError::from(crate::action::CommonError::SlotEmpty)
    );
}

#[test]
fn upgrade_preview_shows_the_next_level_until_the_tier_cap() {
    let cat = with_kind(Catalog::measured());
    let id = weapon51(&cat);
    let smith = cat.npc(cat.smith.npc).unwrap();
    let mut p = Player {
        bag: vec![BagItem {
            slot: 2,
            item_id: id,
            qty: 1,
            plus: 5,
            quality: 1,
            roll: 42,
            ..Default::default()
        }],
        ..Default::default()
    };
    assert!(upgrade_preview(&cat, &p, 2).is_none(), "xa Pháp sư");
    (p.character.map, p.character.x, p.character.y) = (smith.map, smith.x, smith.y);
    let d = upgrade_preview(&cat, &p, 2).unwrap();
    assert_eq!((d.slot, d.plus), (2, 6));
    assert_eq!(d.lines, lines(&cat, id, 42, 1, 6));
    let now = lines(&cat, id, 42, 1, 5);
    for (a, b) in now.iter().zip(&d.lines) {
        assert_eq!(a.base, b.base);
        assert!(b.plus > a.plus);
    }
    p.bag[0].plus = 12;
    assert!(upgrade_preview(&cat, &p, 2).is_none(), "bậc 51 tới +12");
    assert!(upgrade_preview(&cat, &p, 9).is_none());
}

#[test]
fn drop_quality_follows_the_band_of_the_mob_level() {
    let mut cat = Catalog::measured();
    cat.gear.drop_quality = vec![
        QualityBand {
            level: 1,
            weights: [0, 1, 0, 0],
        },
        QualityBand {
            level: 50,
            weights: [0, 0, 0, 1],
        },
    ];
    let mut rng = Rng::new(3);
    assert_eq!(drop_quality(&cat, 10, 0, None, &mut rng), 1);
    assert_eq!(drop_quality(&cat, 60, 0, None, &mut rng), 3);
    cat.gear.drop_quality.clear();
    assert_eq!(
        drop_quality(&cat, 60, 2, None, &mut rng),
        2,
        "không có bảng: phẩm chất của dòng rơi"
    );
}

#[test]
fn group_qualities_beat_the_level_table() {
    let mut cat = Catalog::measured();
    cat.gear.drop_quality = vec![QualityBand {
        level: 1,
        weights: [0, 1, 0, 0],
    }];
    let mut rng = Rng::new(5);
    let epic = [0, 0, 0, 7];
    assert_eq!(drop_quality(&cat, 10, 0, Some(&epic), &mut rng), 3);
    cat.gear.drop_quality.clear();
    assert_eq!(
        drop_quality(&cat, 10, 1, Some(&[0, 0, 5, 0]), &mut rng),
        2,
        "không có bảng theo cấp: vẫn theo phần riêng của nhóm"
    );
}

#[test]
fn bad_tables_are_reported() {
    let mut cat = with_kind(Catalog::measured());
    cat.gear.kinds.push(cat.gear.kinds.last().unwrap().clone());
    cat.gear.plus.push(PlusRow {
        tier: 1,
        stat: Stat::Hp,
        add: vec![5, 3],
    });
    cat.gear.quality_percent[0] = 0;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.iter().any(|p| p.contains("khai hai lần")), "{out:?}");
    assert!(out.iter().any(|p| p.contains("không giảm")), "{out:?}");
    assert!(out.iter().any(|p| p.contains("quality_percent")), "{out:?}");
}

#[test]
fn huge_plus_values_are_refused_and_never_wrap() {
    let mut cat = with_kind(Catalog::measured());
    cat.gear.plus.push(PlusRow {
        tier: 999,
        stat: Stat::Hp,
        add: vec![4_000_000_000],
    });
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.iter().any(|p| p.contains("add mỗi số")), "{out:?}");
    // Chốt cuối khi số lớn lọt qua: không quay vòng về số nhỏ.
    cat.gear.quality_percent = [1000; 4];
    assert_eq!(plus_add(&cat, 999, Stat::Hp, 10, 16, 3), u32::MAX);
}

#[test]
fn bonus_tells_the_detail_window_about_the_element_and_the_set() {
    let cat = old_sets(Catalog::measured());
    let id = weapon51(&cat);
    let mut p = Player::default();
    p.character.element = 2;
    for slot in 0..4u8 {
        p.equipment.push(Equipped {
            slot,
            item_id: id,
            durability: 30,
            element: 2,
            quality: 3,
            ..Default::default()
        });
    }
    let d = detail(&cat, &p, WORN, 0).unwrap();
    let b = bonus(&cat, &p, &d);
    assert_eq!(
        (
            b.match_percent,
            b.match_active,
            b.set_need,
            b.set_count,
            b.set_active
        ),
        (5, true, 4, 4, true)
    );
    assert_eq!((b.set_attack_percent, b.set_hp_percent), (8, 8));
    // Bậc 6 món của bảng cũ: món tính vào cả hai bậc, bậc đang chạy là 4.
    let needs: Vec<(u8, u8)> = b.tiers.iter().map(|t| (t.need, t.count)).collect();
    assert_eq!(needs, vec![(4, 4), (6, 4)]);
    assert_eq!(b.active_need, 4);
    // Món Hiếm cùng hệ khi bộ 4 món Sử Thi vẫn chạy: không thuộc bộ, không báo "đang chạy".
    p.equipment.push(Equipped {
        slot: 4,
        item_id: id,
        durability: 30,
        element: 2,
        quality: 1,
        ..Default::default()
    });
    let b = bonus(&cat, &p, &detail(&cat, &p, WORN, 4).unwrap());
    assert_eq!(
        (b.match_percent, b.set_need, b.set_count, b.set_active),
        (0, 0, 0, false),
        "Hiếm: không thưởng"
    );
    assert!(b.tiers.is_empty() && b.active_need == 0);
    p.equipment[0].quality = 1;
    let b = bonus(&cat, &p, &detail(&cat, &p, WORN, 1).unwrap());
    assert_eq!((b.set_count, b.set_active), (3, false), "còn 3 món Sử Thi");
    assert_eq!(b.active_need, 0);
}

/// Game gốc chỉ đếm món cùng hệ nhân vật vào bộ (`sqc.a(sqr, w, h)`): bốn món Quý khác hệ không chạy bộ, và popup của
/// một món khác hệ đếm món cùng hệ nhân vật, luôn tắt.
#[test]
fn only_items_of_the_character_element_make_a_set() {
    let cat = old_sets(Catalog::measured());
    let id = weapon51(&cat);
    let mut p = Player::default();
    p.character.element = 2;
    for (slot, element) in [(0u8, 3u8), (1, 3), (2, 3), (3, 3), (4, 2), (5, 2)] {
        p.equipment.push(Equipped {
            slot,
            item_id: id,
            durability: 30,
            element,
            quality: 3,
            ..Default::default()
        });
    }
    assert!(
        crate::gear::active_set(&cat, &p).is_none(),
        "4 món Sử Thi khác hệ"
    );
    let b = bonus(&cat, &p, &detail(&cat, &p, WORN, 0).unwrap());
    assert_eq!(
        (b.match_active, b.set_count, b.set_active, b.active_need),
        (false, 2, false, 0)
    );
    // Thêm hai món cùng hệ, một Quý: Quý không kích bộ nên mới 3 món, bộ chưa chạy.
    p.equipment[0].element = 2;
    p.equipment[1].element = 2;
    p.equipment[1].quality = 2;
    assert!(crate::gear::active_set(&cat, &p).is_none(), "Quý không đếm");
    // Món Quý thành Sử Thi: đủ 4 món, bộ chạy; món khác hệ vẫn tắt.
    p.equipment[1].quality = 3;
    assert_eq!(
        crate::gear::active_set(&cat, &p).map(|(_, t)| t.need),
        Some(4)
    );
    let b = bonus(&cat, &p, &detail(&cat, &p, WORN, 1).unwrap());
    assert_eq!(
        (b.match_active, b.set_count, b.set_active, b.active_need),
        (true, 4, true, 4)
    );
    let b = bonus(&cat, &p, &detail(&cat, &p, WORN, 2).unwrap());
    assert_eq!(
        (b.match_active, b.set_count, b.set_active, b.active_need),
        (false, 4, false, 0)
    );
}

/// Chủ game chọn 05/12: chỉ Sử Thi kích bộ cùng hệ; món Quý không được đếm vào bộ. 06/12: món không kích bộ không có dòng
/// bộ cùng hệ nào (popup không hiện, thay cho dòng xám). 07/12: dòng đúng hệ không xét mức này, Quý cũng +5% như game gốc.
#[test]
fn only_epic_items_have_the_set_lines_but_fine_items_match_too() {
    let cat = Catalog::measured();
    assert_eq!(cat.gear.active_quality, 3);
    let id = weapon51(&cat);
    let mut p = Player::default();
    p.character.element = 2;
    for slot in 0..6u8 {
        p.equipment.push(Equipped {
            slot,
            item_id: id,
            durability: 30,
            element: 2,
            quality: 2,
            ..Default::default()
        });
    }
    assert!(
        crate::gear::active_set(&cat, &p).is_none(),
        "6 món Quý: không thành bộ"
    );
    let b = bonus(&cat, &p, &detail(&cat, &p, WORN, 0).unwrap());
    assert_eq!(
        (
            b.match_percent,
            b.match_active,
            b.set_need,
            b.set_count,
            b.set_active,
            b.active_need
        ),
        (5, true, 0, 0, false, 0),
        "Quý: chỉ dòng đúng hệ +5%, không dòng bộ"
    );
    assert!(b.tiers.is_empty());
    // Bốn món thành Sử Thi: bộ 4 món chạy; món Sử Thi sáng, món Quý còn lại chỉ có dòng đúng hệ.
    for e in p.equipment.iter_mut().take(4) {
        e.quality = 3;
    }
    let epic = bonus(&cat, &p, &detail(&cat, &p, WORN, 0).unwrap());
    assert_eq!(
        (
            epic.match_active,
            epic.set_count,
            epic.set_active,
            epic.active_need
        ),
        (true, 4, true, 4)
    );
    let fine = bonus(&cat, &p, &detail(&cat, &p, WORN, 5).unwrap());
    assert_eq!(
        (
            fine.match_percent,
            fine.match_active,
            fine.set_count,
            fine.set_active,
            fine.active_need
        ),
        (5, true, 0, false, 0)
    );
    assert!(fine.tiers.is_empty());
}

fn wing_rules() -> WingRules {
    Catalog::measured().gear.wing.clone()
}

/// Cánh: 3 dòng khác nhau trong bảng, gốc trong khoảng; mỗi cấp +1–3 vào một dòng, không quá trần; +n là phần đầu của
/// +n+1 nên rớt cấp thì các dòng về đúng số của cấp đó (docs/rules/items.md#cánh).
#[test]
fn wings_roll_three_lines_and_each_level_adds_to_one() {
    let w = wing_rules();
    assert_eq!((w.lines, w.step, w.pool.len()), (3, (1, 3), 6));
    assert!(wing_lines(&w, 393, 0, 5).is_empty());
    let mut rng = Rng::new(11);
    let mut seen = std::collections::HashSet::new();
    for _ in 0..2_000 {
        let roll = new_roll(&mut rng) as u64;
        let mut last = wing_lines(&w, 393, roll, 0);
        assert_eq!(last.len(), 3);
        for l in &last {
            let r = w.pool.iter().find(|r| r.stat == l.stat).unwrap();
            assert!((r.min..=r.max).contains(&l.base) && l.plus == 0);
            seen.insert(l.stat);
        }
        let stats: std::collections::HashSet<_> = last.iter().map(|l| l.stat).collect();
        assert_eq!(stats.len(), 3, "không trùng dòng");
        for plus in 1..=16u8 {
            let now = wing_lines(&w, 393, roll, plus);
            let grew: Vec<u32> = now
                .iter()
                .zip(&last)
                .map(|(a, b)| {
                    assert_eq!((a.stat, a.base), (b.stat, b.base));
                    a.plus - b.plus
                })
                .collect();
            let capped = now
                .iter()
                .all(|l| l.total() == w.pool.iter().find(|r| r.stat == l.stat).unwrap().cap);
            assert!(
                grew.iter().filter(|&&g| g > 0).count() == 1 && grew.iter().sum::<u32>() <= 3
                    || capped,
                "+{plus}: {grew:?}"
            );
            for l in &now {
                let r = w.pool.iter().find(|r| r.stat == l.stat).unwrap();
                assert!(l.total() <= r.cap, "{:?} vượt trần", l.stat);
            }
            last = now;
        }
    }
    assert_eq!(seen.len(), 6, "đủ 6 loại dòng");
}

/// Bảng riêng của một cánh: cánh đó theo số dòng và bảng của nó, cánh khác giữ nguyên từng số; thêm dòng ở cuối số dòng
/// thì các dòng cũ giữ loại và gốc; nâng cấp vẫn mỗi cấp một dòng, không quá trần (docs/rules/items.md#cánh).
#[test]
fn a_wing_can_have_its_own_lines() {
    let mut cat = Catalog::measured();
    let shared = cat.gear.wing.clone();
    cat.gear.wing.items = vec![
        WingItem {
            item: 736,
            lines: 4,
            pool: shared.pool.clone(),
        },
        WingItem {
            item: 735,
            lines: 2,
            pool: vec![
                WingLine {
                    stat: Stat::Crit,
                    min: 7,
                    max: 7,
                    cap: 20,
                    weight: 1,
                },
                WingLine {
                    stat: Stat::HpPct,
                    min: 12,
                    max: 12,
                    cap: 15,
                    weight: 1,
                },
            ],
        },
    ];
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
    let mut rng = Rng::new(5);
    for _ in 0..500 {
        let roll = new_roll(&mut rng) as u64;
        for plus in [0, 1, 8, 16] {
            assert_eq!(
                lines(&cat, 393, roll, 0, plus),
                wing_lines(&shared, 393, roll, plus)
            );
            let own = lines(&cat, 736, roll, 0, plus);
            assert_eq!(own.len(), 4);
            for (a, b) in own.iter().zip(&lines(&cat, 393, roll, 0, plus)) {
                assert_eq!((a.stat, a.base), (b.stat, b.base));
            }
        }
        let mut last = lines(&cat, 736, roll, 0, 0);
        for plus in 1..=16 {
            let now = lines(&cat, 736, roll, 0, plus);
            assert!(
                now.iter()
                    .zip(&last)
                    .filter(|(a, b)| a.plus != b.plus)
                    .count()
                    <= 1
            );
            assert!(now.iter().zip(&last).all(|(a, b)| a.plus >= b.plus));
            last = now;
        }
        // Số dòng bằng cả bảng, gốc nhỏ nhất = lớn nhất: cánh có dòng cố định, +16 không quá trần.
        let mut fixed = lines(&cat, 735, roll, 0, 0);
        fixed.sort_by_key(|l| l.base);
        let got: Vec<_> = fixed.iter().map(|l| (l.stat, l.base)).collect();
        assert_eq!(got, [(Stat::Crit, 7), (Stat::HpPct, 12)]);
        for l in lines(&cat, 735, roll, 0, 16) {
            assert_eq!(l.total(), if l.stat == Stat::Crit { 20 } else { 15 });
        }
    }
    // Thêm một món cánh mới vào bảng vật phẩm: tự theo bảng chung, đặt riêng được như cánh cũ.
    let mut new_wing = cat.item(736).unwrap().clone();
    new_wing.id = 9_999;
    cat.items.push(new_wing);
    let roll = new_roll(&mut rng) as u64;
    assert!(rollable(&cat, 9_999) && ensure_roll(&cat, 9_999, 0) != 0);
    assert_eq!(
        lines(&cat, 9_999, roll, 0, 8),
        wing_lines(&shared, 393, roll, 8)
    );
    cat.gear.wing.items.push(WingItem {
        item: 9_999,
        lines: 5,
        pool: shared.pool.clone(),
    });
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
    assert_eq!(lines(&cat, 9_999, roll, 0, 8).len(), 5);
    // Bảng chung tắt thì cánh có bảng riêng vẫn bốc.
    cat.gear.wing.lines = 0;
    cat.gear.wing.pool.clear();
    assert!(rollable(&cat, 736) && !rollable(&cat, 393));
    assert_ne!(ensure_roll(&cat, 736, 0), 0);
}

fn with_defense(cat: &Catalog, item: u32) -> GearRules {
    let mut next = cat.gear.clone();
    let mut pool = next.wing.pool.clone();
    pool.push(WingLine {
        stat: Stat::DefensePct,
        min: 5,
        max: 10,
        cap: 25,
        weight: 1,
    });
    next.wing.items = vec![WingItem {
        item,
        lines: 4,
        pool,
    }];
    next
}

/// Sửa bảng dòng: cánh, cải trang đã có giữ nguyên từng dòng ở mọi cấp +; món bốc sau đó theo bảng mới. Quay lại bảng cũ thì
/// lấy lại số cũ của nó; về mặc định vẫn giữ các bảng đã dùng (docs/rules/items.md#sửa-bảng-dòng).
#[test]
fn editing_a_wing_table_keeps_the_lines_of_wings_already_rolled() {
    let mut cat = Catalog::measured();
    let def = cat.gear.clone();
    assert!(resets_clean(&cat.gear, &def));
    let mut rng = Rng::new(3);
    let seeds: Vec<u32> = (0..300).map(|_| new_roll(&mut rng)).collect();
    let all = |cat: &Catalog, item: u32, rolls: &[u64]| -> Vec<Vec<Line>> {
        rolls
            .iter()
            .flat_map(|&r| [0, 9, 16].map(|plus| lines(cat, item, r, 0, plus)))
            .collect()
    };
    let old: Vec<u64> = seeds.iter().map(|&s| stamp(&cat, 736, s)).collect();
    assert_eq!(old, seeds.iter().map(|&s| s as u64).collect::<Vec<_>>());
    let (wing, shared, costume) = (
        all(&cat, 736, &old),
        all(&cat, 393, &old),
        all(&cat, 799, &old),
    );

    // Lưu bản có thêm Phòng thủ %, cả bước mỗi cấp và cải trang cùng đổi.
    let mut next = with_defense(&cat, 736);
    next.wing.step = (2, 2);
    next.costume.plus_percent = Some(20);
    carry(&cat.gear, &mut next);
    cat.gear = next;
    assert_eq!((cat.gear.wing.version, cat.gear.wing.former.len()), (1, 1));
    assert_eq!(all(&cat, 736, &old), wing);
    assert_eq!(all(&cat, 393, &old), shared);
    assert_eq!(all(&cat, 799, &old), costume);
    let new: Vec<u64> = seeds.iter().map(|&s| stamp(&cat, 736, s)).collect();
    assert!(new.iter().all(|&r| table_version(r) == 1));
    assert!(new.iter().zip(&seeds).all(|(&r, &s)| roll_seed(r) == s));
    let got = all(&cat, 736, &new);
    assert!(got.iter().all(|l| l.len() == 4));
    assert!(got.iter().flatten().any(|l| l.stat == Stat::DefensePct));

    // Bảng mới để mỗi cấp + cộng 0%: chỉ món của bảng đó không nâng cấp được nữa.
    let mut zero = cat.clone();
    zero.gear.costume.plus_percent = Some(0);
    let mut kept = zero.gear.clone();
    carry(&cat.gear, &mut kept);
    zero.gear = kept;
    assert!(plus_adds(&zero, 799, old[0]));
    assert!(!plus_adds(&zero, 799, stamp(&zero, 799, 5)));

    // Mã 0 là chưa bốc, không phải món của bảng 0: theo bảng đang chạy.
    assert!(!plus_adds(&zero, 799, 0));

    // Lưu lại mà không đổi bảng dòng: không thêm bảng nào.
    let mut same = cat.gear.clone();
    same.shop_quality = 1;
    (same.wing.version, same.wing.former) = (9, Vec::new());
    carry(&cat.gear, &mut same);
    assert_eq!(same.wing, cat.gear.wing);
    cat.gear = same;

    // Về mặc định: bảng đầu tiên lấy lại số 0, món của cả hai bảng giữ dòng.
    assert!(!resets_clean(&cat.gear, &def));
    let mut back = def.clone();
    carry(&cat.gear, &mut back);
    cat.gear = back;
    assert_eq!((cat.gear.wing.version, cat.gear.wing.former.len()), (0, 1));
    assert_eq!(all(&cat, 736, &old), wing);
    assert_eq!(all(&cat, 736, &new), got);
    assert_eq!(stamp(&cat, 736, 5), 5);
    assert!(!resets_clean(&cat.gear, &def));

    // Bảng thứ ba không dùng lại số của bảng nào đã có.
    let mut third = with_defense(&cat, 735);
    carry(&cat.gear, &mut third);
    cat.gear = third;
    assert_eq!((cat.gear.wing.version, cat.gear.wing.former.len()), (2, 2));
    assert_eq!(all(&cat, 736, &old), wing);
    assert_eq!(all(&cat, 736, &new), got);
    // Vào túi, vào game không bốc lại; món khác cánh không có số bảng.
    assert_eq!(ensure_roll(&cat, 736, new[0]), new[0]);
    assert_eq!(table_version(ensure_roll(&cat, 736, 0)), 2);
    assert_eq!(stamp(&cat, weapon51(&cat), 77), 77);
    // Bản lưu đọc lại đủ các bảng cũ.
    let json = serde_json::to_string(&cat.gear.wing).unwrap();
    assert_eq!(
        serde_json::from_str::<WingRules>(&json).unwrap(),
        cat.gear.wing
    );
}

/// Tắt hẳn dòng của cánh cũng không làm cánh đã có mất dòng.
#[test]
fn turning_the_wing_table_off_keeps_old_wings() {
    let mut cat = Catalog::measured();
    let before = lines(&cat, 393, 7, 0, 10);
    let mut next = cat.gear.clone();
    next.wing.lines = 0;
    next.wing.pool.clear();
    carry(&cat.gear, &mut next);
    cat.gear = next;
    assert!(!rollable(&cat, 393));
    assert_eq!(lines(&cat, 393, 7, 0, 10), before);
    // Bảng tắt dòng mà món vẫn bốc theo `gear.kinds`: món mới có số bảng đang chạy, không lấy dòng của bảng cũ.
    assert_eq!(table_version(stamp(&cat, 393, 9)), 1);
    assert_eq!(
        lines(&cat, 393, stamp(&cat, 393, 9), 0, 0),
        lines(&cat, 393, 0, 0, 0)
    );
    assert!(kept_by_server("wing.version") && kept_by_server("costume.former[0].lines"));
    assert!(!kept_by_server("wing.lines") && !kept_by_server("version"));
}

/// Cải trang: 3 dòng chỉ số thẳng khác nhau, gốc trong khoảng; mỗi cấp + mọi dòng cùng tăng 10% gốc, không theo phẩm chất,
/// rớt cấp về đúng số cũ (docs/rules/items.md#cải-trang).
#[test]
fn costumes_roll_flat_lines_that_all_grow_by_a_percent() {
    let cat = Catalog::measured();
    let c = &cat.gear.costume;
    assert_eq!((c.lines, c.plus_percent, c.pool.len()), (3, Some(10), 7));
    let mut rng = Rng::new(3);
    let mut seen = std::collections::HashSet::new();
    for _ in 0..2_000 {
        let roll = new_roll(&mut rng) as u64;
        let base = lines(&cat, 799, roll, 0, 0);
        assert_eq!(base.len(), 3);
        let kinds: std::collections::HashSet<_> = base.iter().map(|l| l.stat).collect();
        assert_eq!(kinds.len(), 3, "không trùng dòng");
        for l in &base {
            let r = c.pool.iter().find(|r| r.stat == l.stat).unwrap();
            assert!((r.min..=r.max).contains(&l.base) && l.plus == 0);
            assert!(!l.stat.percent());
            seen.insert((l.stat, l.base));
        }
        for plus in 0..=8u8 {
            let now = lines(&cat, 799, roll, 3, plus);
            assert_eq!(now, lines(&cat, 799, roll, 0, plus));
            for (a, b) in now.iter().zip(&base) {
                assert_eq!((a.stat, a.base), (b.stat, b.base));
                assert_eq!(a.plus, (a.base * 10 * plus as u32 + 50) / 100);
            }
        }
    }
    // Ra đủ 7 loại, đủ cả hai đầu khoảng.
    for r in &c.pool {
        let of = |v| seen.contains(&(r.stat, v));
        assert!(of(r.min) && of(r.max) || r.stat == Stat::Hp, "{:?}", r.stat);
    }
    assert_eq!(lines(&cat, 799, 0, 0, 8), []);
}

/// Kiểm bảng cải trang: có `plus_percent` thì nhận chỉ số thẳng, số lớn, không cần `cap`; bỏ đi (bản sửa lưu từ trước) thì theo
/// luật của cánh. Cảnh báo khi đổi % hay để 0.
#[test]
fn the_costume_table_is_checked_by_its_own_rules() {
    let bad = |f: &dyn Fn(&mut WingRules)| {
        let mut cat = Catalog::measured();
        f(&mut cat.gear.costume);
        let mut out = Vec::new();
        problems(&cat, &mut out);
        out.join("\n")
    };
    assert_eq!(bad(&|_| ()), "");
    assert_eq!(bad(&|c| c.pool[6].max = 50_000), "");
    assert_eq!(bad(&|c| c.plus_percent = Some(0)), "");
    assert!(bad(&|c| c.plus_percent = Some(1_001)).contains("plus_percent cần"));
    assert!(bad(&|c| c.pool[6].max = 2_000_000).contains("Hp: cần min ≤ max"));
    assert!(bad(&|c| c.pool[0].min = 21).contains("Power: cần min ≤ max"));
    assert!(bad(&|c| c.pool[0].weight = 0).contains("weight > 0"));
    // Chỉ số % vẫn đặt được, trần 1000.
    assert_eq!(bad(&|c| c.pool[0].stat = Stat::Revive), "");
    assert!(bad(&|c| {
        c.pool[0].stat = Stat::Revive;
        c.pool[0].max = 1_001;
    })
    .contains("Revive: cần min ≤ max ≤ 1000"));
    // Không có plus_percent: luật của cánh.
    let old = bad(&|c| c.plus_percent = None);
    assert!(old.contains("cải trang chỉ nhận chỉ số %"), "{old}");
    assert!(old.contains("≤ cap ≤ 1000"), "{old}");
    assert_eq!(
        bad(&|c| *c = WingRules {
            pool: wing_rules().pool,
            lines: 3,
            ..WingRules::default()
        }),
        ""
    );
    // Cánh không tự nhận chỉ số thẳng.
    let mut cat = Catalog::measured();
    cat.gear.wing.pool[0].stat = Stat::Hp;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(
        out.iter().any(|x| x.contains("cánh chỉ nhận chỉ số %")),
        "{out:?}"
    );

    let def = Catalog::measured().gear;
    let mut next = def.clone();
    assert!(tuning_warnings(&next, &def).is_empty());
    next.costume.plus_percent = Some(0);
    let w = tuning_warnings(&next, &def).join("\n");
    assert!(
        w.contains("gear.costume khác mặc định") && w.contains("không nâng cấp được"),
        "{w}"
    );
}

/// Cánh bốc được mã; cánh mã 0 vào túi hay có từ trước (lúc vào game) được bốc mã mới, giữ cấp; món khác giữ nguyên.
/// Cánh không có hệ: không cộng "Đúng hệ".
#[test]
fn every_wing_gets_a_roll_and_its_lines_count_in_stats() {
    let cat = Catalog::measured();
    assert!(rollable(&cat, 393) && rollable(&cat, 398));
    assert!(!has_element_part(&cat, 393));
    let w = weapon51(&cat);
    assert_eq!(ensure_roll(&cat, w, 0), 0);
    assert_eq!(ensure_roll(&cat, 393, 9), 9);
    assert_ne!(ensure_roll(&cat, 393, 0), 0);
    let mut p = Player::default();
    p.character.level = 101;
    assert!(crate::items::give(
        &cat,
        &mut p,
        &[crate::items::Grant::new(393, 1)]
    ));
    assert_ne!(p.bag[0].roll, 0);
    p.bag.push(BagItem {
        slot: 1,
        item_id: 396,
        qty: 1,
        plus: 7,
        ..Default::default()
    });
    p.equipment.push(Equipped {
        slot: EquipSlot::Wing.index(),
        item_id: 394,
        durability: 300,
        plus: 12,
        element: 1,
        ..Default::default()
    });
    p.character.element = 1;
    crate::items::normalize(&cat, &mut p);
    assert!(p.bag[1].roll != 0 && p.bag[1].plus == 7);
    let e = p.equipment[0];
    assert!(e.roll != 0 && e.plus == 12);
    let lines = lines(&cat, 394, e.roll, 0, 12);
    assert_eq!(lines.len(), 3);
    let mut want = crate::data::EquipDef::default();
    add_into(&mut want, &lines);
    let st = crate::stats::of(&cat, &p);
    assert_eq!(
        (st.absorb, st.pierce, st.block, st.revive),
        (want.absorb, want.pierce, want.block, want.revive),
        "đúng số trên món, không thưởng đúng hệ"
    );
}

/// Số ngẫu nhiên trong dải mã bốc do công thức đặt bỏ byte cao, không dồn về một mã; số dưới dải giữ nguyên.
#[test]
fn plain_rolls_stay_out_of_the_set_range_without_collapsing() {
    assert_eq!(plain_roll(0), 1);
    assert_eq!(plain_roll(5), 5);
    assert_eq!(plain_roll(SET_ROLL - 1), SET_ROLL - 1);
    assert_eq!(plain_roll(SET_ROLL), 1);
    assert_eq!(plain_roll(0xFFFF_FF01), 0x00FF_FF01);
    let high: std::collections::HashSet<u32> = (0..1000u32)
        .map(|i| plain_roll(SET_ROLL + i * 4099))
        .collect();
    assert_eq!(high.len(), 1000);
    assert!(high.iter().all(|&r| r != 0 && r < SET_ROLL));
}

/// Bảng cũ đọc lại từ bản lưu không qua kiểm: khoảng min > max vẫn bốc được, không làm server dừng.
#[test]
fn an_old_table_with_min_above_max_still_rolls() {
    let mut cat = Catalog::measured();
    let mut next = with_defense(&cat, 736);
    carry(&cat.gear, &mut next);
    for line in &mut next.wing.former[0].pool {
        std::mem::swap(&mut line.min, &mut line.max);
    }
    cat.gear = next;
    for seed in 1..200u64 {
        let got = lines(&cat, 393, seed, 0, 16);
        assert_eq!(got.len(), cat.gear.wing.former[0].lines as usize);
    }
}

/// Phần cánh đã lưu không đọc được cả phần: số bảng và các bảng cũ đọc được vẫn giữ (docs/rules/items.md#sửa-bảng-dòng).
#[test]
fn salvage_history_keeps_the_readable_old_tables() {
    let cat = Catalog::measured();
    let mut next = with_defense(&cat, 736);
    carry(&cat.gear, &mut next);
    let old = serde_json::to_value(&next.wing.former[0]).unwrap();
    let mut same = old.clone();
    same["version"] = serde_json::json!(5);
    let v = serde_json::json!({
        "version": 5,
        "junk": 1,
        "former": [old, { "version": 3, "junk": true }, same],
    });
    let (version, former) = salvage_history(&v);
    assert_eq!(version, 5);
    assert_eq!(former, next.wing.former);
    assert_eq!(salvage_history(&serde_json::json!(7)), (0, Vec::new()));
}

/// Số bảng, bảng cũ của cánh không ra file `world.toml`, cũng không làm `gear` thành mục khác `world.toml`.
#[test]
fn wing_history_stays_out_of_the_toml_export() {
    let def = Catalog::measured();
    let mut cat = def.clone();
    let mut next = with_defense(&cat, 736);
    carry(&cat.gear, &mut next);
    let mut back = def.gear.clone();
    carry(&next, &mut back);
    cat.gear = back;
    assert_eq!(cat.gear.wing.table(), def.gear.wing.table());
    assert_ne!(cat.gear.wing.former, Vec::new());
    let text = crate::tuning::export(&cat, &def).unwrap();
    assert!(!text.contains("[gear"), "{text}");

    cat.gear.shop_quality = def.gear.shop_quality + 1;
    let text = crate::tuning::export(&cat, &def).unwrap();
    assert!(text.contains("[gear"), "{text}");
    let body = crate::tuning::toml_of(crate::tuning::GEAR, &cat, &def).unwrap();
    let t: toml::Table = toml::from_str(&body).unwrap();
    let wing = t["gear"]["wing"].as_table().unwrap();
    assert!(
        !wing.contains_key("former") && !wing.contains_key("version"),
        "{body}"
    );
}
