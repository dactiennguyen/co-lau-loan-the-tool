use super::*;
use crate::action::Notice;
use crate::model::Character;

fn drop_of(item_id: u32, qty: u32) -> Drop {
    Drop {
        item_id,
        qty,
        element: 0,
        quality: 0,
        roll: 0,
        unlocked: false,
    }
}

#[test]
fn items_of_one_battle_lie_32_apart_and_only_the_owner_picks_them_first() {
    let g = Ground::new(GroundRules::default());
    let p = g.place(
        (2, 0),
        7,
        (320, 576),
        2000,
        &[drop_of(40, 137), drop_of(4, 1)],
    );
    assert!(p.removed.is_empty());
    let xs: Vec<_> = p.added.iter().map(|it| (it.x, it.y)).collect();
    assert_eq!(
        xs,
        [(320, 576), (352, 576)],
        "như G1: (320, 576) và (352, 576)"
    );
    let (a, b) = (p.added[0], p.added[1]);
    assert_eq!(g.take((2, 0), a.id, 8), Err(GroundError::NotYours));
    assert_eq!(
        g.take((1, 0), a.id, 7),
        Err(GroundError::Gone),
        "bản đồ khác"
    );
    assert_eq!(
        g.take((2, 0), a.id, 7),
        Ok(a),
        "người làm rơi nhặt ngay được"
    );
    assert_eq!(
        g.take((2, 0), a.id, 7),
        Err(GroundError::Gone),
        "nhặt rồi thì hết"
    );
    // Đồng hồ là giờ thật + `advance`: chừa 1 s hai bên mốc 16 s để test không hỏng khi máy chậm qua một mili giây.
    g.advance(15_000);
    assert!(g.protect_left(&b, g.now()) > 0);
    assert_eq!(g.take((2, 0), b.id, 8), Err(GroundError::NotYours));
    g.advance(1_000);
    assert_eq!(g.protect_left(&b, g.now()), 0);
    assert_eq!(g.take((2, 0), b.id, 8), Ok(b));
}

#[test]
fn items_expire_after_600_s_and_the_sweep_reports_them() {
    let g = Ground::new(GroundRules::default());
    let a = g
        .place((2, 0), 7, (100, 100), 2000, &[drop_of(40, 5)])
        .added[0];
    g.advance(300_000);
    let b = g
        .place((2, 0), 7, (100, 100), 2000, &[drop_of(40, 6)])
        .added[0];
    assert!(g.sweep().is_empty());
    g.advance(300_000);
    assert_eq!(
        g.list((2, 0)),
        [b],
        "món đầu đã hết hạn, không còn trong danh sách"
    );
    assert_eq!(g.take((2, 0), a.id, 7), Err(GroundError::Gone));
    assert_eq!(g.sweep(), [((2, 0), a.id)]);
    assert!(g.sweep().is_empty(), "mỗi món chỉ báo một lần");
    let it = g.take((2, 0), b.id, 7).unwrap();
    g.advance(300_000);
    assert!(!g.put_back((2, 0), it), "hết hạn thì không trả về đất");
    assert!(g.list((2, 0)).is_empty());
}

#[test]
fn a_full_map_drops_its_oldest_items_and_items_stay_inside_the_map() {
    let rules = GroundRules {
        max_per_map: 3,
        ..Default::default()
    };
    let g = Ground::new(rules);
    let first = g.place((5, 0), 1, (90, 10), 120, &[drop_of(40, 1), drop_of(40, 2)]);
    let xs: Vec<_> = first.added.iter().map(|it| it.x).collect();
    assert_eq!(xs, [90, 120], "không quá mép bản đồ");
    let next = g.place((5, 0), 1, (10, 10), 120, &[drop_of(40, 3), drop_of(40, 4)]);
    assert_eq!(next.removed, [(first.added[0].id, EVICTED)]);
    assert_eq!(g.list((5, 0)).len(), 3);
}

#[test]
fn a_taken_item_goes_back_in_its_place() {
    let g = Ground::new(GroundRules::default());
    let a = g.place((2, 0), 7, (0, 0), 2000, &[drop_of(40, 1)]).added[0];
    g.advance(10);
    let b = g.place((2, 0), 7, (0, 0), 2000, &[drop_of(40, 2)]).added[0];
    let it = g.take((2, 0), a.id, 7).unwrap();
    assert!(g.put_back((2, 0), it));
    assert_eq!(g.list((2, 0)), [a, b]);
}

fn band_catalog() -> Catalog {
    let mut cat = Catalog::sample();
    cat.drop_bands = vec![DropBand {
        min_level: 1,
        max_level: 10,
        chests: Vec::new(),
        rolls: vec![
            DropRoll {
                chance: 1.0,
                items: vec![40],
                gear_level: None,
                min: 121,
                max: 148,
                quality: 1,
                unlocked: 0.0,
            },
            DropRoll {
                chance: 1.0,
                items: vec![4],
                gear_level: None,
                min: 1,
                max: 1,
                quality: 1,
                unlocked: 0.0,
            },
            DropRoll {
                chance: 0.0,
                items: vec![1],
                gear_level: None,
                min: 1,
                max: 1,
                quality: 1,
                unlocked: 0.0,
            },
        ],
    }];
    cat
}

#[test]
fn rolls_follow_the_band_and_gear_gets_an_element_and_rare_quality() {
    let cat = band_catalog();
    let mut mob = cat.mob(1).unwrap().clone();
    mob.drops.clear();
    let mut rng = Rng::new(3);
    let mut elements = std::collections::HashSet::new();
    for _ in 0..200 {
        let d = roll(&cat, &mob, &mut rng);
        assert_eq!(d.len(), 2, "chance 1 luôn rơi, chance 0 không bao giờ");
        assert_eq!((d[0].item_id, d[0].element, d[0].quality), (40, 0, 0));
        assert!((121..=148).contains(&d[0].qty));
        assert_eq!((d[1].item_id, d[1].qty, d[1].quality), (4, 1, 1));
        elements.insert(d[1].element);
    }
    assert_eq!(elements, [1, 2, 4].into(), "đủ ba hệ");
    mob.level = 11;
    assert!(roll(&cat, &mob, &mut rng).is_empty(), "ngoài mọi bậc");
}

#[test]
fn the_xu_event_multiplies_every_pile() {
    let mut cat = band_catalog();
    cat.ground.xu_percent = 200;
    let mut mob = cat.mob(1).unwrap().clone();
    mob.drops.clear();
    let mut rng = Rng::new(5);
    for _ in 0..100 {
        let d = roll(&cat, &mob, &mut rng);
        assert!((242..=296).contains(&d[0].qty), "{:?}", d[0]);
        assert_eq!(d[1].qty, 1, "món khác không đổi");
    }
}

// Bảng rơi trong world.toml là số chủ game chọn (admin production 12/12): nhóm cấp 1–20 luôn có một món Rương đồ, Rương
// tiền 50% (đống Xu 200–400 hay 100–200, ngang phần). Game gốc [Đo G1]: 59/93 trận thắng có đồ, 71 món.
#[test]
fn the_builtin_table_drops_like_the_measured_battles() {
    let cat = Catalog::measured();
    let mut mob = cat
        .mobs
        .iter()
        .find(|m| m.name == "Sơn Tặc")
        .unwrap()
        .clone();
    mob.drops.clear();
    let mut rng = Rng::new(11);
    let n = 20_000;
    let (mut any, mut items, mut xu) = (0, 0, 0u64);
    for _ in 0..n {
        let d = roll(&cat, &mob, &mut rng);
        any += !d.is_empty() as u32;
        items += d.len();
        for x in d.iter().filter(|d| d.item_id == 40) {
            assert!((100..=400).contains(&x.qty), "{x:?}");
            xu += x.qty as u64;
        }
    }
    let any = any as f64 / n as f64;
    let mean = items as f64 / n as f64;
    // Chủ game chọn: trận thắng nào cũng có đồ, trung bình 1,5 món; game gốc [Đo G1] 55–68% trận có đồ, 0,72–0,80 món.
    assert_eq!(any, 1.0, "có đồ {any}");
    assert!((1.45..=1.55).contains(&mean), "trung bình {mean}");
    // Chủ game chọn: ½ trận có Xu, nửa đống 200–400, nửa đống 100–200: trung bình 225 = 112,5 mỗi trận thắng.
    let per_win = xu as f64 / n as f64;
    assert!((107.0..=118.0).contains(&per_win), "Xu mỗi trận {per_win}");
    for m in &cat.mobs {
        assert!(
            band(&cat, m.level).is_some(),
            "quái {} cấp {}",
            m.name,
            m.level
        );
    }
}

#[test]
fn drops_need_a_map_mob_not_too_low() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap();
    assert!(drops_allowed(&cat, 1, mob, mob.level + 20));
    assert!(
        !drops_allowed(&cat, 1, mob, mob.level + 21),
        "thấp hơn quá 20 cấp"
    );
    assert!(!drops_allowed(&cat, 0, mob, mob.level), "tỷ thí");
    let boss = cat.world_bosses[0].spawn;
    assert!(!drops_allowed(&cat, boss, mob, mob.level), "boss thế giới");
}

fn player() -> Player {
    Player {
        character: Character {
            id: 7,
            level: 5,
            ..Default::default()
        },
        ..Default::default()
    }
}

fn lying(item_id: u32, qty: u32) -> GroundItem {
    GroundItem {
        id: 9,
        item_id,
        qty,
        x: 0,
        y: 0,
        element: 2,
        quality: 1,
        roll: 0,
        owner: 7,
        dropped_at: 0,
        unlocked: false,
    }
}

#[test]
fn picking_up_money_fills_the_wallet_and_items_go_in_locked() {
    let cat = Catalog::sample();
    let mut p = player();
    let mut out = Outcome::default();
    grant(&cat, &mut p, &lying(40, 1639), &mut out).unwrap();
    assert_eq!(p.character.xu, 1639);
    assert_eq!(
        out.notices,
        [Notice::from(GroundNotice::ReceivedMoney {
            amount: "1.639".into(),
            currency: Currency::Xu,
        })]
    );
    assert!(out.character_changed && !out.bag_changed);

    let mut out = Outcome::default();
    grant(&cat, &mut p, &lying(4, 1), &mut out).unwrap();
    let b = p.bag[0];
    assert_eq!(
        (b.item_id, b.qty, b.locked, b.element, b.quality),
        (4, 1, true, 2, 1)
    );
    assert_eq!(
        out.notices,
        [Notice::from(GroundNotice::Received {
            item: "Áo vải".into()
        })]
    );
    let mut out = Outcome::default();
    grant(&cat, &mut p, &lying(1, 2), &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(GroundNotice::ReceivedMany {
            qty: 2,
            item: "Bình máu nhỏ".into(),
        })]
    );
}

#[test]
fn a_full_bag_refuses_items_but_not_money() {
    let cat = Catalog::sample();
    let mut p = player();
    assert!(items::add(
        &cat,
        &mut p.bag,
        items::BAG_CAPACITY,
        &[(3, items::BAG_CAPACITY as u16)]
    ));
    let mut out = Outcome::default();
    assert_eq!(
        grant(&cat, &mut p, &lying(4, 1), &mut out),
        Err(GroundError::BagFull.into())
    );
    grant(&cat, &mut p, &lying(40, 5), &mut out).unwrap();
    assert_eq!(p.character.xu, 5);
}

#[test]
fn bad_tables_are_reported() {
    let mut cat = band_catalog();
    cat.drop_bands.push(DropBand {
        min_level: 10,
        max_level: 12,
        chests: Vec::new(),
        rolls: vec![DropRoll {
            chance: 1.5,
            items: vec![77, 40],
            gear_level: None,
            min: 0,
            max: 1,
            quality: 1,
            unlocked: 0.0,
        }],
    });
    let mut out = Vec::new();
    problems(&cat, &mut out);
    let all = out.join("\n");
    for want in [
        "chồng lên",
        "chance 1.5",
        "vật phẩm 77 không có",
        "vật phẩm 40 cần 1 ≤ min",
    ] {
        assert!(all.contains(want), "thiếu {want:?} trong:\n{all}");
    }
}

#[test]
fn each_zone_has_its_own_ground() {
    let g = Ground::new(GroundRules::default());
    let a = g.place((2, 0), 7, (0, 0), 2000, &[drop_of(40, 1)]).added[0];
    assert!(g.list((2, 1)).is_empty());
    assert_eq!(
        g.take((2, 1), a.id, 7),
        Err(GroundError::Gone),
        "khu khác không nhặt được"
    );
    assert_eq!(g.take((2, 0), a.id, 7), Ok(a));
}

#[test]
fn expect_matches_a_small_table_worked_out_by_hand() {
    use crate::data::Drop as MobDrop;
    let mut cat = Catalog::sample();
    let plain: Vec<u32> = cat
        .items
        .iter()
        .filter(|i| i.equip.is_none() && crate::wallet::Currency::of_item(i.id).is_none())
        .map(|i| i.id)
        .take(2)
        .collect();
    cat.drop_bands = vec![DropBand {
        min_level: 1,
        max_level: 500,
        chests: Vec::new(),
        rolls: vec![
            DropRoll {
                chance: 0.5,
                items: vec![crate::wallet::MONEY_XU],
                gear_level: None,
                min: 10,
                max: 20,
                quality: 1,
                unlocked: 0.0,
            },
            DropRoll {
                chance: 0.25,
                items: plain.clone(),
                gear_level: None,
                min: 1,
                max: 1,
                quality: 1,
                unlocked: 0.0,
            },
        ],
    }];
    let mut mob = cat.mobs[0].clone();
    mob.drops = vec![MobDrop {
        item: plain[0],
        qty: 2,
        chance: 0.1,
        unlocked: 0.0,
    }];
    let rates = Rates {
        xu_percent: 200,
        drop_percent: 100,
    };
    let e = expect(&cat, &mob, rates);
    let close = |a: f64, b: f64| assert!((a - b).abs() < 1e-9, "{a} ≠ {b}");
    close(e.xu, 0.5 * 30.0); // (10..=20) × 2, trung bình 30
    close(e.items, 0.1 * 2.0 + 0.25);
    close(e.any_item, 1.0 - 0.9 * 0.75);
    assert_eq!(e.rows.len(), 3);
    assert_eq!(e.band, Some((1, 500)));

    // Tỉ lệ rơi gấp đôi: dòng món gấp đôi, dòng chỉ có Xu giữ nguyên.
    let e2 = expect(
        &cat,
        &mob,
        Rates {
            drop_percent: 200,
            ..rates
        },
    );
    close(e2.xu, e.xu);
    close(e2.items, 0.2 * 2.0 + 0.5);
}

#[test]
fn drop_percent_caps_at_one_and_skips_xu_rows() {
    let r = Rates {
        xu_percent: 100,
        drop_percent: 1000,
    };
    assert_eq!(r.chance(0.5, false), 1.0);
    assert_eq!(r.chance(0.05, false), 0.5);
    assert_eq!(r.chance(0.5, true), 0.5);
    let same = Rates {
        xu_percent: 100,
        drop_percent: 100,
    };
    assert_eq!(same.chance(0.123, false), 0.123);
}

#[test]
fn drop_one_gives_exactly_one_item_weighted_by_chance_and_skips_the_bands() {
    let cat = band_catalog();
    let mut mob = cat.mob(1).unwrap().clone();
    mob.drop_one = true;
    mob.drops = vec![
        crate::data::Drop {
            item: 2,
            qty: 3,
            chance: 3.0,
            unlocked: 0.0,
        },
        crate::data::Drop {
            item: 4,
            qty: 1,
            chance: 1.0,
            unlocked: 0.0,
        },
        crate::data::Drop {
            item: 40,
            qty: 9,
            chance: 0.0,
            unlocked: 0.0,
        },
    ];
    let mut rng = Rng::new(5);
    let mut seen = std::collections::BTreeMap::new();
    for _ in 0..4000 {
        let d = roll(&cat, &mob, &mut rng);
        assert_eq!(d.len(), 1, "đúng một món, không bốc theo bậc");
        *seen.entry(d[0].item_id).or_insert(0u32) += 1;
    }
    assert!(!seen.contains_key(&40), "trọng số 0 không bao giờ rơi");
    let share = seen[&2] as f64 / 4000.0;
    assert!((0.72..0.78).contains(&share), "3/4 là món 2: {share}");
    // Màn admin tính cùng luật: trọng số chia tổng, không dòng bảng nhóm cấp, không nhân tỉ lệ sự kiện.
    let rates = Rates {
        xu_percent: 200,
        drop_percent: 300,
    };
    let e = expect(&cat, &mob, rates);
    assert!(e.rows.iter().all(|r| r.source == "mob"));
    let chances: Vec<f64> = e.rows.iter().map(|r| r.chance).collect();
    assert_eq!(chances, vec![0.75, 0.25, 0.0]);
    assert!((e.any_item - 1.0).abs() < 1e-9);
    mob.drops.clear();
    assert!(
        roll(&cat, &mob, &mut rng).is_empty(),
        "không có món nào để bốc"
    );
}

fn mob_drop(item: u32, chance: f64, unlocked: f64) -> crate::data::Drop {
    crate::data::Drop {
        item,
        qty: 1,
        chance,
        unlocked,
    }
}

/// Món ra rồi nhặt lên hết: `(mã món, khoá)` trong túi, Xu vào ví.
fn pick_all(cat: &Catalog, drops: &[Drop]) -> (Vec<(u32, bool)>, u64) {
    let g = Ground::new(GroundRules::default());
    let mut p = player();
    for it in g.place((2, 0), 7, (0, 0), 2000, drops).added {
        grant(cat, &mut p, &it, &mut Outcome::default()).unwrap();
    }
    let bag = p.bag.iter().map(|b| (b.item_id, b.locked)).collect();
    (bag, p.character.xu)
}

#[test]
fn unlocked_share_zero_always_locks_one_always_unlocks_and_money_ignores_it() {
    let mut cat = band_catalog();
    // Dòng Xu có `unlocked` 1 (bảng sai, server từ chối khi kiểm): tiền vẫn là tiền, không bốc thêm.
    cat.drop_bands[0].rolls[0].unlocked = 1.0;
    let mut mob = cat.mob(1).unwrap().clone();
    mob.drops = vec![mob_drop(1, 1.0, 1.0)];
    let mut rng = Rng::new(11);
    for _ in 0..200 {
        let d = roll(&cat, &mob, &mut rng);
        let got: Vec<_> = d.iter().map(|x| (x.item_id, x.unlocked)).collect();
        assert_eq!(got, [(1, true), (40, false), (4, false)]);
    }
    let d = roll(&cat, &mob, &mut rng);
    let (bag, xu) = pick_all(&cat, &d);
    assert_eq!(
        bag,
        [(1, false), (4, true)],
        "1 không khóa, 0 khóa như trước"
    );
    assert_eq!(xu, d[1].qty as u64);

    cat.drop_bands[0].rolls[1].unlocked = 1.0;
    mob.drops[0].unlocked = 0.0;
    for _ in 0..200 {
        let d = roll(&cat, &mob, &mut rng);
        let got: Vec<_> = d.iter().map(|x| (x.item_id, x.unlocked)).collect();
        assert_eq!(got, [(1, false), (40, false), (4, true)]);
    }

    // Phần giữa: khoảng đúng tỉ lệ.
    cat.drop_bands[0].rolls[1].unlocked = 0.3;
    let free = (0..4000)
        .filter(|_| roll(&cat, &mob, &mut rng)[2].unlocked)
        .count() as f64
        / 4000.0;
    assert!((0.27..0.33).contains(&free), "{free}");
}

#[test]
fn a_zero_unlocked_share_or_none_weight_takes_no_extra_random_number() {
    let mut cat = band_catalog();
    cat.drop_bands.clear();
    let mut mob = cat.mob(1).unwrap().clone();
    // Món thường (không bốc hệ, phẩm chất): một số để so tỉ lệ, thêm một số khi `unlocked` > 0.
    mob.drops = vec![mob_drop(1, 1.0, 0.0)];
    let after = |mob: &MobDef, draws: usize| {
        let mut a = Rng::new(9);
        roll(&cat, mob, &mut a);
        let mut b = Rng::new(9);
        for _ in 0..draws {
            b.next_f64();
        }
        assert_eq!(a.next_u64(), b.next_u64(), "{draws} số");
    };
    after(&mob, 1);
    mob.drops[0].unlocked = 0.5;
    after(&mob, 2);
    // `drop_one`: một số để bốc món, `drop_none` 0 không đổi gì.
    mob.drops[0].unlocked = 0.0;
    mob.drop_one = true;
    after(&mob, 1);
    mob.drop_none = 1e-9;
    after(&mob, 1);
}

#[test]
fn drop_one_with_a_none_weight_sometimes_drops_nothing() {
    let cat = band_catalog();
    let mut mob = cat.mob(1).unwrap().clone();
    mob.drop_one = true;
    mob.drops = vec![mob_drop(2, 0.3, 0.0), mob_drop(40, 0.2, 0.0)];
    mob.drop_none = 0.5;
    let mut rng = Rng::new(21);
    let mut seen = std::collections::BTreeMap::new();
    for _ in 0..4000 {
        let d = roll(&cat, &mob, &mut rng);
        assert!(d.len() <= 1, "nhiều nhất một món, không bốc theo bậc");
        *seen
            .entry(d.first().map_or(0, |x| x.item_id))
            .or_insert(0u32) += 1;
    }
    let share = |k: u32| seen.get(&k).copied().unwrap_or(0) as f64 / 4000.0;
    assert!((0.47..0.53).contains(&share(0)), "không rơi gì: {seen:?}");
    assert!((0.27..0.33).contains(&share(2)), "{seen:?}");

    let e = expect(&cat, &mob, Rates::of(&cat));
    let close = |a: f64, b: f64| assert!((a - b).abs() < 1e-9, "{a} ≠ {b}");
    let chances: Vec<f64> = e.rows.iter().map(|r| r.chance).collect();
    assert_eq!(chances, [0.3, 0.2]);
    close(e.none, 0.5);
    close(e.nothing, 0.5);
    close(e.any_item, 0.3);
    close(e.xu, 0.2);

    // Chỉ có "không rơi gì": không bao giờ ra món.
    mob.drops.clear();
    assert!((0..50).all(|_| roll(&cat, &mob, &mut rng).is_empty()));
    let e = expect(&cat, &mob, Rates::of(&cat));
    close(e.nothing, 1.0);
    close(e.none, 1.0);
}

#[test]
fn expect_counts_unlocked_items_and_fights_with_nothing_at_all() {
    let mut cat = band_catalog();
    // Dòng Xu luôn ra: trận nào cũng có gì đó.
    let mut mob = cat.mob(1).unwrap().clone();
    mob.drops = vec![mob_drop(1, 0.4, 0.25)];
    cat.drop_bands[0].rolls[1].unlocked = 0.5;
    let e = expect(&cat, &mob, Rates::of(&cat));
    let close = |a: f64, b: f64| assert!((a - b).abs() < 1e-9, "{a} ≠ {b}");
    close(e.nothing, 0.0);
    close(e.unlocked_items, 0.4 * 0.25 + 1.0 * 0.5);
    close(e.none, 0.0);
    // Không có dòng nào chắc ra: không rơi gì = tích phần không ra của mọi dòng, kể cả tiền.
    cat.drop_bands[0].rolls[0].chance = 0.5;
    cat.drop_bands[0].rolls[1].chance = 0.2;
    let e = expect(&cat, &mob, Rates::of(&cat));
    close(e.nothing, 0.6 * 0.5 * 0.8);
    close(e.any_item, 1.0 - 0.6 * 0.8);
}

#[test]
fn bad_unlocked_shares_and_none_weights_are_reported() {
    let mut cat = band_catalog();
    cat.drop_bands[0].rolls[0].unlocked = 0.5; // chỉ Xu
    cat.drop_bands[0].rolls[1].unlocked = 1.5;
    cat.drop_bands[0].rolls[2].items = vec![40, 1];
    cat.drop_bands[0].rolls[2].unlocked = 1.0; // có món thường: được
    let mob = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    mob.drops = vec![mob_drop(42, 0.5, 0.1)];
    mob.drop_none = 0.2;
    let all = cat.problems().join("\n");
    for want in [
        "drop_band 1–10: tiền không có khóa hay không khóa",
        "drop_band 1–10: unlocked 1.5 ngoài 0..1",
        "quái 1: đồ rơi vật phẩm 42: tiền không có khóa hay không khóa",
        "quái 1: drop_none chỉ dùng với drop_one = true",
    ] {
        assert!(all.contains(want), "thiếu {want:?} trong:\n{all}");
    }
    assert_eq!(
        all.matches("drop_band 1–10:").count(),
        2,
        "dòng có cả món thường được không khóa: {all}"
    );
    let mob = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    mob.drop_one = true;
    mob.drop_none = -1.0;
    assert!(cat
        .problems()
        .join("\n")
        .contains("drop_none -1 ngoài 0..1"));
}

#[test]
fn ration_bonus_adds_xu_but_the_daily_quest_counts_only_the_pile() {
    let cat = Catalog::sample();
    let mut p = player();
    let def = cat
        .daily
        .quests
        .iter()
        .find(|q| q.kind == crate::daily::DailyKind::Xu)
        .unwrap();
    p.daily.quest = Some(crate::model::DailyQuest {
        quest_id: def.id,
        level: p.character.level,
        progress: 0,
        target: def.target(p.character.level),
    });
    let mut out = Outcome::default();
    // Lương thảo 10%: đống 20 Xu thành 22.
    let extra = crate::clan::camp::ration_extra(20, 10);
    grant_with(&cat, &mut p, &lying(40, 20), extra, &mut out).unwrap();
    assert_eq!(p.character.xu, 22);
    assert_eq!(
        p.daily.quest.unwrap().progress,
        20,
        "nhiệm vụ ngày tính số gốc"
    );
    assert_eq!(
        out.notices.iter().last(),
        Some(&Notice::from(GroundNotice::ReceivedMoney {
            amount: "22".into(),
            currency: Currency::Xu,
        }))
    );
}

/// Mã 41 (loại tiền thứ ba của game gốc, đã bỏ) không còn là tiền: bảng rơi dùng nó bị từ chối như một món không có, và
/// không khai được vật phẩm mang mã đó.
#[test]
fn the_retired_money_item_is_neither_money_nor_an_item() {
    let mut cat = band_catalog();
    cat.drop_bands[0].rolls[0].items = vec![crate::wallet::MONEY_RETIRED];
    let p = cat.problems();
    assert!(
        p.iter().any(|e| e.contains("vật phẩm 41 không có")),
        "{p:?}"
    );
    let text = format!(
        "{}\n[[item]]\nid = 41\nname = \"Tiền cũ\"\n",
        crate::data::SAMPLE
    );
    let e = Catalog::parse(&text).unwrap_err();
    assert!(e.contains("mã 41 từng là một loại tiền đã bỏ"), "{e}");
}
