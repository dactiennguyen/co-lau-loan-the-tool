//! Bảng rơi kiểu rương (`DropBand::chests`, docs/rules/drops.md#rương-rơi).

use super::*;
use crate::data::MobDef;
use crate::rng::Rng;

const STONE_1: u32 = 411;
const STONE_2: u32 = 412;
const EGG: u32 = 10003;

fn group(name: &str, weight: f64, items: Vec<u32>) -> ChestGroup {
    ChestGroup {
        name: name.into(),
        weight,
        items,
        gear_level: None,
        item_group: None,
        min: 1,
        max: 1,
        quality: 1,
        qualities: None,
        unlocked: 0.0,
        entries: vec![],
    }
}

fn chest(name: &str, chance: f64, groups: Vec<ChestGroup>) -> DropChest {
    DropChest {
        name: name.into(),
        chance,
        groups,
    }
}

/// Rương đồ 60% (Đá 3 phần, Trứng Gà 1 phần) và Rương tiền 50% (Xu khóa 121–148), cho mọi cấp quái.
fn two_chests() -> (Catalog, MobDef) {
    let mut cat = Catalog::builtin();
    let mut xk = group("Xu khóa", 1.0, vec![41]);
    xk.min = 121;
    xk.max = 148;
    cat.drop_bands = vec![DropBand {
        min_level: 1,
        max_level: 1000,
        rolls: Vec::new(),
        chests: vec![
            chest(
                "Rương đồ",
                0.6,
                vec![
                    group("Đá", 30.0, vec![STONE_1, STONE_2]),
                    group("Trứng", 10.0, vec![EGG]),
                ],
            ),
            chest("Rương tiền", 0.5, vec![xk]),
        ],
    }];
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    let mut mob = cat
        .mobs
        .iter()
        .find(|m| !m.drop_one && !m.boss && !crate::luyen_nguc::floor_mob(&cat, m.id))
        .unwrap()
        .clone();
    mob.drops.clear();
    (cat, mob)
}

fn is_stone(id: u32) -> bool {
    id == STONE_1 || id == STONE_2
}

/// Mỗi rương ra tối đa một món: một trận tối đa 2 món; tần suất theo tỉ lệ rương × phần nhóm.
#[test]
fn each_chest_gives_at_most_one_item_with_its_odds() {
    let (cat, mob) = two_chests();
    let mut rng = Rng::new(7);
    let n = 40_000;
    let (mut stones, mut eggs, mut xk, mut none, mut most) = (0, 0, 0, 0, 0);
    for _ in 0..n {
        let d = roll(&cat, &mob, &mut rng);
        most = most.max(d.len());
        none += d.is_empty() as u32;
        let things = d.iter().filter(|x| x.item_id != 41).count();
        assert!(things <= 1, "{d:?}");
        assert!(d.iter().filter(|x| x.item_id == 41).count() <= 1, "{d:?}");
        for x in &d {
            match x.item_id {
                41 => {
                    assert!((121..=148).contains(&x.qty));
                    xk += 1;
                }
                id if is_stone(id) => stones += 1,
                EGG => eggs += 1,
                other => panic!("món lạ {other}"),
            }
        }
    }
    let f = |k: u32| k as f64 / n as f64;
    assert_eq!(most, 2);
    assert!((f(stones) - 0.45).abs() < 0.015, "đá {}", f(stones));
    assert!((f(eggs) - 0.15).abs() < 0.01, "trứng {}", f(eggs));
    assert!((f(xk) - 0.5).abs() < 0.015, "xu khóa {}", f(xk));
    assert!((f(none) - 0.4 * 0.5).abs() < 0.015, "không gì {}", f(none));
}

/// Kỳ vọng: mỗi nhóm một dòng (tỉ lệ rương × phần), các dòng cùng rương loại trừ nhau.
#[test]
fn expect_treats_groups_of_a_chest_as_exclusive() {
    let (cat, mob) = two_chests();
    let e = expect(&cat, &mob, Rates::of(&cat));
    let rows: Vec<(Option<u8>, f64)> = e.rows.iter().map(|r| (r.chest, r.chance)).collect();
    let near = |a: f64, b: f64| (a - b).abs() < 1e-12;
    assert_eq!(rows.len(), 3);
    assert!(rows[0].0 == Some(0) && near(rows[0].1, 0.45));
    assert!(rows[1].0 == Some(0) && near(rows[1].1, 0.15));
    assert!(rows[2].0 == Some(1) && near(rows[2].1, 0.5));
    assert!(near(e.any_item, 0.6), "{}", e.any_item);
    assert!(near(e.items, 0.6), "{}", e.items);
    assert!(near(e.nothing, 0.4 * 0.5), "{}", e.nothing);
    assert!(near(e.xu_khoa, 0.5 * 134.5), "{}", e.xu_khoa);
}

fn entry(item: u32, weight: f64, min: u32, max: u32, unlocked: f64) -> ChestEntry {
    ChestEntry {
        item,
        weight,
        min,
        max,
        unlocked,
    }
}

/// Nhóm `entries`: Đá cấp 1 (3 phần, 1–3 cái, nửa không khóa), Đá cấp 2 (1 phần, đúng 5 cái, luôn khóa).
fn entries_chest() -> (Catalog, MobDef) {
    let (mut cat, mob) = two_chests();
    let mut g = group("Đá", 1.0, vec![]);
    g.entries = vec![
        entry(STONE_1, 3.0, 1, 3, 0.5),
        entry(STONE_2, 1.0, 5, 5, 0.0),
    ];
    cat.drop_bands[0].chests = vec![chest("Rương đồ", 1.0, vec![g])];
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    (cat, mob)
}

/// Món của nhóm `entries` ra theo phần của nó, số lượng và phần không khóa riêng từng món.
#[test]
fn entries_have_own_share_quantity_and_unlocked() {
    let (cat, mob) = entries_chest();
    let mut rng = Rng::new(11);
    let n = 40_000;
    let (mut one, mut two, mut free) = (0, 0, 0);
    for _ in 0..n {
        let d = roll(&cat, &mob, &mut rng);
        assert_eq!(d.len(), 1, "{d:?}");
        let x = &d[0];
        match x.item_id {
            STONE_1 => {
                assert!((1..=3).contains(&x.qty));
                one += 1;
                free += x.unlocked as u32;
            }
            STONE_2 => {
                assert_eq!(x.qty, 5);
                assert!(!x.unlocked);
                two += 1;
            }
            other => panic!("món lạ {other}"),
        }
    }
    let f = |k: u32| k as f64 / n as f64;
    assert!((f(one) - 0.75).abs() < 0.015, "đá 1 {}", f(one));
    assert!((f(two) - 0.25).abs() < 0.015, "đá 2 {}", f(two));
    assert!(
        (free as f64 / one as f64 - 0.5).abs() < 0.02,
        "không khóa {free}/{one}"
    );
    let e = expect(&cat, &mob, Rates::of(&cat));
    let near = |a: f64, b: f64| (a - b).abs() < 1e-12;
    assert_eq!(e.rows.len(), 2);
    assert!(near(e.rows[0].chance, 0.75) && e.rows[0].min == 1 && e.rows[0].max == 3);
    assert!(near(e.rows[1].chance, 0.25) && e.rows[1].min == 5);
    assert!(near(e.items, 0.75 * 2.0 + 0.25 * 5.0), "{}", e.items);
    assert!(
        near(e.unlocked_items, 0.75 * 2.0 * 0.5),
        "{}",
        e.unlocked_items
    );
}

/// `entries` không dùng cùng `items`; phần âm, tổng 0, số lượng sai, món không có, `unlocked` ở nhóm hay ở tiền bị báo.
#[test]
fn bad_entries_are_reported() {
    let check = |f: &dyn Fn(&mut ChestGroup), want: &str| {
        let (mut cat, _) = entries_chest();
        f(&mut cat.drop_bands[0].chests[0].groups[0]);
        let p = cat.problems();
        assert!(p.iter().any(|s| s.contains(want)), "{want}: {p:?}");
    };
    check(&|g| g.items = vec![STONE_1], "entries không dùng cùng");
    check(&|g| g.entries[0].weight = -1.0, "weight của món phải ≥ 0");
    check(
        &|g| g.entries.iter_mut().for_each(|e| e.weight = 0.0),
        "tổng weight các món",
    );
    check(&|g| g.entries[1].min = 9, "cần 1 ≤ min ≤ max");
    check(&|g| g.entries[0].item = 9_999_999, "không có");
    check(&|g| g.unlocked = 0.5, "đặt unlocked ở từng món");
    check(&|g| g.entries[1].item = STONE_1, "một món chỉ ghi một lần");
    check(
        &|g| g.entries.push(entry(41, 1.0, 10, 20, 0.5)),
        "tiền không có khóa",
    );
}

/// Rương có nhóm Xu khóa và nhóm Xu: % sự kiện chỉ nhân phần ra Xu, phần ra Xu khóa mỗi trận giữ nguyên.
#[test]
fn the_event_skips_the_xu_khoa_group_of_a_mixed_chest() {
    let cat = Catalog::builtin();
    let c = chest(
        "Rương tiền",
        0.5,
        vec![
            group("Xu khóa", 80.0, vec![41]),
            group("Xu", 20.0, vec![40]),
        ],
    );
    let near = |a: f64, b: f64| (a - b).abs() < 1e-12;
    let event = |p: u32| Rates {
        drop_percent: p,
        ..Rates::of(&cat)
    };
    let o = chest_odds(&cat, &c, event(200), 100, 0);
    assert!(near(o.chance, 0.6), "{}", o.chance);
    assert!(near(o.chance * o.shares[0], 0.4), "{o:?}");
    assert!(near(o.chance * o.shares[1], 0.2), "{o:?}");
    // Chạm 100%: Xu khóa giữ 40%, Xu nhường còn 60%.
    let o = chest_odds(&cat, &c, event(1000), 100, 0);
    assert!(
        near(o.chance, 1.0) && near(o.shares[0], 0.4) && near(o.shares[1], 0.6),
        "{o:?}"
    );
    // Không sự kiện: y như cũ.
    let o = chest_odds(&cat, &c, event(100), 100, 0);
    assert_eq!((o.chance, o.shares), (0.5, vec![0.8, 0.2]));
}

/// Quyền lợi đá nâng phần đá trước % sự kiện và % Luyện Ngục, như dòng: x2 sự kiện thì đá ra gấp đôi mức sàn.
#[test]
fn the_stone_perk_comes_before_the_event_and_floor_percents() {
    let cat = Catalog::builtin();
    let c = chest(
        "Rương đồ",
        0.2,
        vec![
            group("Đá", 50.0, vec![STONE_1]),
            group("Trứng", 50.0, vec![EGG]),
        ],
    );
    let near = |a: f64, b: f64| (a - b).abs() < 1e-12;
    let rates = |p: u32| Rates {
        drop_percent: p,
        ..Rates::of(&cat)
    };
    // Không sự kiện: đá 10% < 25% → đá 25%, trứng giữ 10%, rương 35%.
    let o = chest_odds(&cat, &c, rates(100), 100, 25);
    assert!(
        near(o.chance, 0.35) && near(o.chance * o.shares[0], 0.25),
        "{o:?}"
    );
    // x2: rương 70%, đá 50% (= max(10%, 25%) × 2 như dòng), trứng 20%.
    let o = chest_odds(&cat, &c, rates(200), 100, 25);
    assert!(
        near(o.chance, 0.7) && near(o.chance * o.shares[0], 0.5),
        "{o:?}"
    );
    assert!(near(o.chance * o.shares[1], 0.2), "{o:?}");
    // Tầng Luyện Ngục 50%: đá 12,5%, không phải đủ 25%.
    let o = chest_odds(&cat, &c, rates(100), 50, 25);
    assert!(near(o.chance * o.shares[0], 0.125), "{o:?}");
}

/// % sự kiện nhân tỉ lệ rương (rương chỉ có Xu khóa thì không), % Luyện Ngục cũng vậy; phần nhóm giữ nguyên.
#[test]
fn event_and_floor_percents_scale_the_chest_chance() {
    let (cat, _) = two_chests();
    let b = &cat.drop_bands[0];
    let event = Rates {
        drop_percent: 150,
        ..Rates::of(&cat)
    };
    let items = chest_odds(&cat, &b.chests[0], event, 100, 0);
    assert!((items.chance - 0.9).abs() < 1e-12);
    assert_eq!(items.shares, vec![0.75, 0.25]);
    let money = chest_odds(&cat, &b.chests[1], event, 100, 0);
    assert_eq!(money.chance, 0.5);
    let floor = chest_odds(&cat, &b.chests[1], Rates::of(&cat), 50, 0);
    assert_eq!(floor.chance, 0.25);
    let capped = chest_odds(&cat, &b.chests[0], Rates::of(&cat), 300, 0);
    assert_eq!(capped.chance, 1.0);
}

/// Quyền lợi "Đá rơi ít nhất 25%": rương đá thấp hơn thì phần đá tăng tới đúng mức đó, nhóm khác giữ xác suất mỗi trận.
#[test]
fn the_stone_perk_raises_only_the_stone_share() {
    let (mut cat, _) = two_chests();
    cat.drop_bands[0].chests[0].chance = 0.3;
    let c = &cat.drop_bands[0].chests[0];
    let base = chest_odds(&cat, c, Rates::of(&cat), 100, 0);
    // Đá 0,3 × 0,75 = 22,5% < 25%.
    let up = chest_odds(&cat, c, Rates::of(&cat), 100, 25);
    let stone = up.chance * up.shares[0];
    let egg = up.chance * up.shares[1];
    assert!((stone - 0.25).abs() < 1e-12, "{stone}");
    assert!((egg - base.chance * base.shares[1]).abs() < 1e-12, "{egg}");
    // Đã đủ thì không đổi.
    assert_eq!(chest_odds(&cat, c, Rates::of(&cat), 100, 20), base);
}

/// Nhóm trỏ tới `[[item_group]]` bốc trong món của nhóm vật phẩm; nhóm vật phẩm phải có.
#[test]
fn item_groups_feed_chest_groups() {
    let (mut cat, mob) = two_chests();
    let key = "nguyen_lieu_1";
    let want = cat
        .item_groups
        .iter()
        .find(|g| g.key == key)
        .unwrap()
        .items
        .clone();
    let g = &mut cat.drop_bands[0].chests[0].groups[1];
    g.items.clear();
    g.item_group = Some(key.into());
    g.min = 2;
    g.max = 6;
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    let mut rng = Rng::new(1);
    let mut seen = 0;
    for _ in 0..2_000 {
        for d in roll(&cat, &mob, &mut rng) {
            if !is_stone(d.item_id) && d.item_id != 41 {
                assert!(want.contains(&d.item_id), "{d:?}");
                assert!((2..=6).contains(&d.qty));
                seen += 1;
            }
        }
    }
    assert!(seen > 0);
    let e = expect(&cat, &mob, Rates::of(&cat));
    assert_eq!(e.rows[1].items, want);

    cat.drop_bands[0].chests[0].groups[1].item_group = Some("khong_co".into());
    let p = cat.problems();
    assert!(
        p.iter()
            .any(|x| x.contains("không có nhóm vật phẩm khong_co")),
        "{p:?}"
    );
}

#[test]
fn bad_chests_are_reported() {
    let (base, _) = two_chests();
    let check = |f: &dyn Fn(&mut DropBand)| {
        let mut cat = base.clone();
        f(&mut cat.drop_bands[0]);
        cat.problems()
    };
    let has = |p: Vec<String>, s: &str| assert!(p.iter().any(|x| x.contains(s)), "{s}: {p:?}");
    has(
        check(&|b| b.chests[0].chance = 1.5),
        "rương 1: chance 1.5 ngoài 0..1",
    );
    has(
        check(&|b| b.chests[0].groups.clear()),
        "rương 1: cần 1–20 nhóm",
    );
    has(
        check(&|b| b.chests[0].groups.iter_mut().for_each(|g| g.weight = 0.0)),
        "tổng weight các nhóm phải > 0",
    );
    has(
        check(&|b| b.chests[0].groups[0].weight = -1.0),
        "weight của nhóm phải ≥ 0",
    );
    has(
        check(&|b| b.chests[1].groups[0].unlocked = 0.5),
        "unlocked phải là 0",
    );
    has(
        check(&|b| b.chests[0].groups[0].items = vec![999_999]),
        "vật phẩm 999999 không có",
    );
    has(
        check(&|b| {
            b.rolls.push(DropRoll {
                chance: 0.1,
                items: vec![EGG],
                gear_level: None,
                min: 1,
                max: 1,
                quality: 1,
                unlocked: 0.0,
            })
        }),
        "rolls và chests không dùng cùng lúc",
    );
    has(
        check(&|b| {
            let c = b.chests[0].clone();
            b.chests.extend(std::iter::repeat_n(c, 5));
        }),
        "quá 5 rương",
    );
}

/// Nhóm cấp kiểu dòng không ghi `chests` (JSON, TOML như trước); kiểu rương đọc lại đúng.
#[test]
fn chests_serialize_only_when_used() {
    let (cat, _) = two_chests();
    let old = DropBand {
        min_level: 1,
        max_level: 2,
        rolls: Vec::new(),
        chests: Vec::new(),
    };
    let v = serde_json::to_value(&old).unwrap();
    assert!(v.get("chests").is_none(), "{v}");
    assert_eq!(v["rolls"], serde_json::json!([]));
    let b = &cat.drop_bands[0];
    let v = serde_json::to_value(b).unwrap();
    assert_eq!(serde_json::from_value::<DropBand>(v).unwrap(), *b);
    let t = toml::to_string(&cat.drop_bands[0]).unwrap();
    assert_eq!(toml::from_str::<DropBand>(&t).unwrap(), *b);
    // Nhóm cấp chỉ có `chests` (không ghi `rolls`) đọc được.
    let short: DropBand = serde_json::from_value(serde_json::json!({
        "min_level": 1, "max_level": 5,
        "chests": [{"chance": 0.5, "groups": [{"weight": 1, "items": [41]}]}]
    }))
    .unwrap();
    assert!(short.rolls.is_empty() && short.chests.len() == 1);
}

/// world.toml: mỗi nhóm cấp đúng hai rương (Rương đồ, Rương tiền), nên một trận thắng rơi tối đa 2 món theo bảng cấp.
#[test]
fn the_builtin_table_drops_at_most_two_items() {
    let cat = Catalog::builtin();
    for b in &cat.drop_bands {
        assert!(b.rolls.is_empty(), "{}–{}", b.min_level, b.max_level);
        let names: Vec<&str> = b.chests.iter().map(|c| c.name.as_str()).collect();
        assert_eq!(
            names,
            ["Rương đồ", "Rương tiền"],
            "{}–{}",
            b.min_level,
            b.max_level
        );
    }
    let mob = cat
        .mobs
        .iter()
        .find(|m| m.level >= 31 && !m.drop_one && !m.boss && m.drops.is_empty())
        .unwrap();
    let mut rng = Rng::new(5);
    assert!((0..5_000).all(|_| roll(&cat, mob, &mut rng).len() <= 2));
}

/// Nhóm có `qualities`: trang bị của nhóm ra theo phần riêng đó, thay bảng phẩm chất theo cấp và `quality`; xem trước
/// tính cùng phần; phần cộng bằng 0 bị từ chối; không đặt thì không ghi ra.
#[test]
fn group_qualities_decide_the_gear_quality() {
    let (mut cat, mob) = two_chests();
    let mut gear = group("Trang bị", 1.0, Vec::new());
    gear.gear_level = Some(21);
    gear.qualities = Some([0, 1, 0, 3]);
    cat.drop_bands[0].chests = vec![chest("Rương đồ", 1.0, vec![gear])];
    cat.gear.drop_quality = vec![crate::gear::QualityBand {
        level: 1,
        weights: [1, 0, 0, 0],
    }];
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    let mut rng = Rng::new(11);
    let mut seen = [0u32; 4];
    for _ in 0..4000 {
        for d in roll(&cat, &mob, &mut rng) {
            seen[d.quality as usize] += 1;
        }
    }
    assert_eq!(seen[0] + seen[2], 0, "{seen:?}");
    let epic = seen[3] as f64 / 4000.0;
    assert!((epic - 0.75).abs() < 0.03, "{seen:?}");
    let e = expect(&cat, &mob, Rates::of(&cat));
    let near = |a: f64, b: f64| (a - b).abs() < 1e-9;
    assert!(
        near(e.gear_by_quality[1], 0.25) && near(e.gear_by_quality[3], 0.75),
        "{:?}",
        e.gear_by_quality
    );

    cat.drop_bands[0].chests[0].groups[0].qualities = Some([0; 4]);
    assert!(
        cat.problems()
            .iter()
            .any(|p| p.contains("qualities cần tổng phần > 0")),
        "{:?}",
        cat.problems()
    );
    cat.drop_bands[0].chests[0].groups[0].qualities = None;
    let v = serde_json::to_value(&cat.drop_bands[0].chests[0].groups[0]).unwrap();
    assert!(v.get("qualities").is_none(), "{v}");
}
