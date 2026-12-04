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
        &[drop_of(41, 137), drop_of(4, 1)],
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
    g.advance(15_999);
    assert!(g.protect_left(&b, g.now()) > 0);
    assert_eq!(g.take((2, 0), b.id, 8), Err(GroundError::NotYours));
    g.advance(1);
    assert_eq!(g.protect_left(&b, g.now()), 0);
    assert_eq!(g.take((2, 0), b.id, 8), Ok(b));
}

#[test]
fn items_expire_after_600_s_and_the_sweep_reports_them() {
    let g = Ground::new(GroundRules::default());
    let a = g
        .place((2, 0), 7, (100, 100), 2000, &[drop_of(41, 5)])
        .added[0];
    g.advance(300_000);
    let b = g
        .place((2, 0), 7, (100, 100), 2000, &[drop_of(41, 6)])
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
    let first = g.place((5, 0), 1, (90, 10), 120, &[drop_of(41, 1), drop_of(41, 2)]);
    let xs: Vec<_> = first.added.iter().map(|it| it.x).collect();
    assert_eq!(xs, [90, 120], "không quá mép bản đồ");
    let next = g.place((5, 0), 1, (10, 10), 120, &[drop_of(41, 3), drop_of(41, 4)]);
    assert_eq!(next.removed, [(first.added[0].id, EVICTED)]);
    assert_eq!(g.list((5, 0)).len(), 3);
}

#[test]
fn a_taken_item_goes_back_in_its_place() {
    let g = Ground::new(GroundRules::default());
    let a = g.place((2, 0), 7, (0, 0), 2000, &[drop_of(41, 1)]).added[0];
    g.advance(10);
    let b = g.place((2, 0), 7, (0, 0), 2000, &[drop_of(41, 2)]).added[0];
    let it = g.take((2, 0), a.id, 7).unwrap();
    assert!(g.put_back((2, 0), it));
    assert_eq!(g.list((2, 0)), [a, b]);
}

fn band_catalog() -> Catalog {
    let mut cat = Catalog::sample();
    cat.drop_bands = vec![DropBand {
        min_level: 1,
        max_level: 10,
        rolls: vec![
            DropRoll {
                chance: 1.0,
                items: vec![41],
                min: 121,
                max: 148,
                quality: 1,
            },
            DropRoll {
                chance: 1.0,
                items: vec![4],
                min: 1,
                max: 1,
                quality: 1,
            },
            DropRoll {
                chance: 0.0,
                items: vec![1],
                min: 1,
                max: 1,
                quality: 1,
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
        assert_eq!((d[0].item_id, d[0].element, d[0].quality), (41, 0, 0));
        assert!((121..=148).contains(&d[0].qty));
        assert_eq!((d[1].item_id, d[1].qty, d[1].quality), (4, 1, 1));
        elements.insert(d[1].element);
    }
    assert_eq!(elements, [1, 2, 4].into(), "đủ ba hệ");
    mob.level = 11;
    assert!(roll(&cat, &mob, &mut rng).is_empty(), "ngoài mọi bậc");
}

#[test]
fn the_xu_khoa_event_multiplies_every_pile() {
    let mut cat = band_catalog();
    cat.ground.xu_khoa_percent = 200;
    let mut mob = cat.mob(1).unwrap().clone();
    mob.drops.clear();
    let mut rng = Rng::new(5);
    for _ in 0..100 {
        let d = roll(&cat, &mob, &mut rng);
        assert!((242..=296).contains(&d[0].qty), "{:?}", d[0]);
        assert_eq!(d[1].qty, 1, "món khác không đổi");
    }
}

// Đo G1: 59/93 trận thắng có đồ, 71 món.
#[test]
fn the_builtin_table_drops_like_the_measured_battles() {
    let cat = Catalog::builtin();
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
        for x in d.iter().filter(|d| d.item_id == 41) {
            assert!((121..=148).contains(&x.qty), "{x:?}");
            xu += x.qty as u64;
        }
    }
    let any = any as f64 / n as f64;
    let mean = items as f64 / n as f64;
    assert!((0.55..=0.68).contains(&any), "có đồ {any}");
    assert!((0.72..=0.80).contains(&mean), "trung bình {mean}");
    // Đo G1: trung bình 63 Xu khóa mỗi trận thắng ở M1.
    let per_win = xu as f64 / n as f64;
    assert!(
        (55.0..=65.0).contains(&per_win),
        "Xu khóa mỗi trận {per_win}"
    );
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
    }
}

#[test]
fn picking_up_money_fills_the_wallet_and_items_go_in_locked() {
    let cat = Catalog::sample();
    let mut p = player();
    let mut out = Outcome::default();
    grant(&cat, &mut p, &lying(41, 1639), &mut out).unwrap();
    assert_eq!(p.character.xu_khoa, 1639);
    assert_eq!(
        out.notices,
        [Notice::from(GroundNotice::ReceivedMoney {
            amount: "1.639".into(),
            currency: "Xu khóa".into(),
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
    grant(&cat, &mut p, &lying(41, 5), &mut out).unwrap();
    assert_eq!(p.character.xu_khoa, 5);
}

#[test]
fn bad_tables_are_reported() {
    let mut cat = band_catalog();
    cat.drop_bands.push(DropBand {
        min_level: 10,
        max_level: 12,
        rolls: vec![DropRoll {
            chance: 1.5,
            items: vec![77, 41],
            min: 0,
            max: 1,
            quality: 1,
        }],
    });
    let mut out = Vec::new();
    problems(&cat, &mut out);
    let all = out.join("\n");
    for want in [
        "chồng lên",
        "chance 1.5",
        "vật phẩm 77 không có",
        "vật phẩm 41 cần 1 ≤ min",
    ] {
        assert!(all.contains(want), "thiếu {want:?} trong:\n{all}");
    }
}

#[test]
fn each_zone_has_its_own_ground() {
    let g = Ground::new(GroundRules::default());
    let a = g.place((2, 0), 7, (0, 0), 2000, &[drop_of(41, 1)]).added[0];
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
        rolls: vec![
            DropRoll {
                chance: 0.5,
                items: vec![crate::wallet::MONEY_XU_KHOA],
                min: 10,
                max: 20,
                quality: 1,
            },
            DropRoll {
                chance: 0.25,
                items: plain.clone(),
                min: 1,
                max: 1,
                quality: 1,
            },
        ],
    }];
    let mut mob = cat.mobs[0].clone();
    mob.drops = vec![MobDrop {
        item: plain[0],
        qty: 2,
        chance: 0.1,
    }];
    let rates = Rates {
        xu_khoa_percent: 200,
        drop_percent: 100,
    };
    let e = expect(&cat, &mob, rates);
    let close = |a: f64, b: f64| assert!((a - b).abs() < 1e-9, "{a} ≠ {b}");
    close(e.xu_khoa, 0.5 * 30.0); // (10..=20) × 2, trung bình 30
    close(e.items, 0.1 * 2.0 + 0.25);
    close(e.any_item, 1.0 - 0.9 * 0.75);
    assert_eq!(e.rows.len(), 3);
    assert_eq!(e.band, Some((1, 500)));

    // Tỉ lệ rơi gấp đôi: dòng món gấp đôi, dòng chỉ có Xu khóa giữ nguyên.
    let e2 = expect(
        &cat,
        &mob,
        Rates {
            drop_percent: 200,
            ..rates
        },
    );
    close(e2.xu_khoa, e.xu_khoa);
    close(e2.items, 0.2 * 2.0 + 0.5);
}

#[test]
fn drop_percent_caps_at_one_and_skips_xu_khoa_rows() {
    let r = Rates {
        xu_khoa_percent: 100,
        drop_percent: 1000,
    };
    assert_eq!(r.chance(0.5, false), 1.0);
    assert_eq!(r.chance(0.05, false), 0.5);
    assert_eq!(r.chance(0.5, true), 0.5);
    let same = Rates {
        xu_khoa_percent: 100,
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
        },
        crate::data::Drop {
            item: 4,
            qty: 1,
            chance: 1.0,
        },
        crate::data::Drop {
            item: 41,
            qty: 9,
            chance: 0.0,
        },
    ];
    let mut rng = Rng::new(5);
    let mut seen = std::collections::BTreeMap::new();
    for _ in 0..4000 {
        let d = roll(&cat, &mob, &mut rng);
        assert_eq!(d.len(), 1, "đúng một món, không bốc theo bậc");
        *seen.entry(d[0].item_id).or_insert(0u32) += 1;
    }
    assert!(!seen.contains_key(&41), "trọng số 0 không bao giờ rơi");
    let share = seen[&2] as f64 / 4000.0;
    assert!((0.72..0.78).contains(&share), "3/4 là món 2: {share}");
    // Màn admin tính cùng luật: trọng số chia tổng, không dòng bảng nhóm cấp, không nhân tỉ lệ sự kiện.
    let rates = Rates {
        xu_khoa_percent: 200,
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
