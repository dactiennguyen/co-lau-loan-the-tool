use super::*;
use crate::action::{Notice, Outcome};
use crate::battle::rewards::apply_result_at;
use crate::battle::{Battle, BattleResult, Fighter};
use crate::model::{Character, Equipped};
use crate::rng::Rng;
use crate::travel;

const RING: u8 = 3;

fn need_ring(floor: u8) -> GameError {
    LuyenNgucError::NeedRing { floor }.into()
}

fn hero(map: u16, ring: Option<(u32, u32)>) -> Player {
    Player {
        character: Character {
            id: 1,
            name: "Thử".into(),
            level: 120,
            map,
            x: 100,
            y: 100,
            ..Default::default()
        },
        equipment: ring
            .map(|(item_id, durability)| Equipped {
                slot: RING,
                item_id,
                durability,
                ..Default::default()
            })
            .into_iter()
            .collect(),
        ..Default::default()
    }
}

#[test]
fn floors_and_rings_follow_the_original() {
    let cat = Catalog::measured();
    // Tầng 5, 6 (M22, M23, nhẫn 748, 749) là của bản làm lại (12/12); game gốc có 4 tầng.
    let floors: Vec<_> = [18, 19, 20, 21, 22, 23, 15, 24, 1]
        .iter()
        .map(|&m| floor(&cat, m))
        .collect();
    assert_eq!(
        floors,
        [
            Some(1),
            Some(2),
            Some(3),
            Some(4),
            Some(5),
            Some(6),
            None,
            None,
            None
        ]
    );
    let tiers: Vec<_> = [375, 402, 405, 408, 748, 749, 372]
        .iter()
        .map(|&i| ring_tier(&cat, i))
        .collect();
    assert_eq!(
        tiers,
        [Some(1), Some(2), Some(3), Some(4), Some(5), Some(6), None]
    );
}

#[test]
fn fighting_needs_a_ring_of_that_floor_or_higher_with_durability() {
    let cat = Catalog::measured();
    // Không nhẫn, nhẫn thường, nhẫn hết độ bền: bị chặn.
    for ring in [None, Some((372, 50)), Some((408, 0))] {
        assert_eq!(
            check(&cat, &hero(18, ring), 18),
            Err(need_ring(1)),
            "{ring:?}"
        );
    }
    // Tầng 1 chỉ đánh được tầng 1; tầng 4 đánh được cả bốn tầng.
    let t1 = hero(18, Some((375, 1)));
    assert_eq!(check(&cat, &t1, 18), Ok(()));
    assert_eq!(check(&cat, &t1, 19), Err(need_ring(2)));
    let t4 = hero(21, Some((408, 1)));
    for map in 18..=21 {
        assert_eq!(check(&cat, &t4, map), Ok(()), "M{map}");
    }
    assert_eq!(check(&cat, &t4, 22), Err(need_ring(5)));
    let t6 = hero(23, Some((749, 1)));
    for map in 18..=23 {
        assert_eq!(check(&cat, &t6, map), Ok(()), "M{map}");
    }
    // Ngoài Luyện Ngục (cả Cổng Luyện Ngục và Hang Bạch Hổ) không cần nhẫn.
    for map in [1, 15, 24] {
        assert_eq!(check(&cat, &hero(map, None), map), Ok(()), "M{map}");
    }
}

#[test]
fn entering_a_floor_without_the_ring_warns_like_the_original() {
    let cat = Catalog::measured();
    // Cổng 1000 (Luyện Ngục 1) của M15 là cổng server 100015.
    let portal = cat.portal(100_015).expect("cổng Luyện Ngục 1");
    assert_eq!(portal.to_map, 18);
    for (ring, warned) in [(None, true), (Some((375, 5)), false)] {
        let mut p = hero(15, ring);
        (p.character.x, p.character.y) = portal.feet();
        let mut out = Outcome::default();
        assert_eq!(
            travel::use_portal(&cat, &mut p, 100_015, &mut out),
            Ok(travel::Passage::Moved)
        );
        assert_eq!(p.character.map, 18);
        assert_eq!(
            out.notices
                .contains(&Notice::from(LuyenNgucNotice::NeedRing { floor: 1 })),
            warned,
            "{ring:?}"
        );
    }
}

#[test]
fn a_ring_loses_exactly_one_durability_per_battle() {
    let cat = Catalog::measured();
    let mut p = hero(18, Some((375, 10)));
    p.equipment.push(Equipped {
        slot: 1,
        item_id: 4,
        durability: 50,
        ..Default::default()
    });
    // Quái đánh 5 đòn đều trúng hao thêm: áo mất 1 + 5, nhẫn Luyện Ngục vẫn chỉ 1.
    crate::items::wear(&cat, &mut p, &[0, 5, 5, 5, 5, 5]);
    let left: Vec<_> = p.equipment.iter().map(|e| e.durability).collect();
    assert_eq!(left, [9, 44]);
}

#[test]
fn luyen_nguc_mobs_give_double_exp() {
    let cat = Catalog::measured();
    let sp = cat
        .spawns
        .iter()
        .find(|s| s.map == 18)
        .expect("quái Luyện Ngục 1");
    let mob = cat.mob(sp.mob).unwrap().clone();
    let exp_of = |spawn_id: u32| {
        let f = Fighter {
            hp: 100,
            max_hp: 100,
            level: mob.level,
            ..Fighter::default()
        };
        let mut b = Battle::new(spawn_id, &mob, f, Rng::new(1));
        b.result = Some(BattleResult::Won);
        let mut p = hero(18, Some((375, 10)));
        p.character.level = mob.level;
        let mut out = Outcome::default();
        apply_result_at(&cat, &mut p, &b, &mob, 0, &mut out).exp
    };
    // Mã spawn 0 là trận không đứng trên bản đồ (quái của NPC): không x2.
    let (here, elsewhere) = (exp_of(sp.id), exp_of(0));
    assert!(elsewhere > 0);
    assert_eq!(here, elsewhere * 2);
}

/// docs/rules/luyen-nguc.md#xu: `xu_percent` nhân Xu và điểm thanh vàng thắng trận với quái đứng ở tầng; quái ngoài
/// không đổi.
#[test]
fn xu_percent_scales_the_win_xu_and_gold_points_on_a_floor_only() {
    let mut cat = Catalog::measured();
    let sp = cat.spawns.iter().find(|s| s.map == 18).unwrap().clone();
    let mut mob = cat.mob(sp.mob).unwrap().clone();
    mob.xu = 100;
    cat.luyen_nguc.xu_percent = 250;
    let gold_of = |cat: &Catalog, spawn_id: u32, gold: u64| {
        let f = Fighter {
            hp: 100,
            max_hp: 100,
            level: mob.level,
            ..Fighter::default()
        };
        let mut b = Battle::new(spawn_id, &mob, f, Rng::new(1));
        b.result = Some(BattleResult::Won);
        // Mặc định 11 thỏi vàng × 2 điểm = 22 điểm thanh vàng trước % Luyện Ngục.
        b.gold = gold;
        let mut p = hero(18, Some((375, 10)));
        p.character.level = mob.level;
        let r = apply_result_at(cat, &mut p, &b, &mob, 0, &mut Outcome::default());
        assert_eq!(p.character.gold_bar, r.gold_bar);
        (r.xu, r.gold_bar)
    };
    let xu_of = |cat: &Catalog, spawn_id: u32| gold_of(cat, spawn_id, 11);
    assert_eq!((xu_of(&cat, sp.id), xu_of(&cat, 0)), ((250, 55), (100, 22)));
    cat.luyen_nguc.xu_percent = 0;
    assert_eq!(xu_of(&cat, sp.id), (0, 0));
    // Điểm thanh vàng làm tròn gần nhất: 1 thỏi (2 điểm) ở 40% là 0,8 → 1 (tròn xuống thì mất trắng), ở 20% là 0,4 → 0.
    cat.luyen_nguc.xu_percent = 40;
    assert_eq!(gold_of(&cat, sp.id, 1).1, 1);
    cat.luyen_nguc.xu_percent = 20;
    assert_eq!(gold_of(&cat, sp.id, 1).1, 0);
}

/// docs/rules/luyen-nguc.md#đồ-rơi: `band_drop_percent` chỉ nhân bảng rơi theo cấp của quái Luyện Ngục, 0 là không bốc
/// bảng cấp; đồ riêng của quái và quái ngoài không đổi.
#[test]
fn band_drop_percent_changes_only_the_level_band_of_floor_mobs() {
    use crate::ground::{expect, Rates};
    let mut cat = Catalog::measured();
    let ln = cat.spawns.iter().find(|s| s.map == 18).unwrap().mob;
    let outside = cat
        .spawns
        .iter()
        .find(|s| floor(&cat, s.map).is_none() && cat.mob(s.mob).is_some_and(|m| !m.boss))
        .unwrap()
        .mob;
    assert!(floor_mob(&cat, ln) && !floor_mob(&cat, outside));
    let band = |cat: &Catalog, id: u32| {
        let m = cat.mob(id).unwrap();
        expect(cat, m, Rates::of(cat))
            .rows
            .iter()
            .filter(|r| r.source == "band")
            .map(|r| r.chance)
            .collect::<Vec<_>>()
    };
    let (ln_before, out_before) = (band(&cat, ln), band(&cat, outside));
    assert!(!ln_before.is_empty());
    // Nửa: mọi dòng của bảng cấp (cả nhóm trong rương: tỉ lệ rương nhân %, phần nhóm giữ nguyên) còn một nửa.
    cat.luyen_nguc.band_drop_percent = 50;
    let halved = band(&cat, ln);
    assert_eq!(halved.len(), ln_before.len());
    for (h, b) in halved.iter().zip(&ln_before) {
        assert!((h - b / 2.0).abs() < 1e-12, "{h} {b}");
    }
    assert_eq!(band(&cat, outside), out_before);
    cat.luyen_nguc.band_drop_percent = 0;
    assert!(band(&cat, ln).is_empty());
    // Bốc thật: không còn món nào của bảng cấp (quái Luyện Ngục không có đồ riêng trong world.toml).
    let m = cat.mob(ln).unwrap().clone();
    assert!(m.drops.is_empty());
    let mut rng = Rng::new(3);
    assert!((0..200).all(|_| crate::ground::roll(&cat, &m, &mut rng).is_empty()));
}

/// docs/rules/luyen-nguc.md#bảng-rơi-riêng: quái Luyện Ngục chỉ bốc bảng riêng (món, tỉ lệ, phần không khóa của bảng đó,
/// `band_drop_percent` vẫn nhân), không bao giờ bốc `[[drop_band]]`, kể cả khi bảng riêng rỗng hay cấp ngoài mọi bậc;
/// quái ngoài không đổi.
#[test]
fn own_drop_bands_replace_the_level_band_for_floor_mobs_only() {
    use crate::ground::{expect, roll, DropBand, DropRoll, Rates};
    let mut cat = Catalog::measured();
    let ln = cat.spawns.iter().find(|s| s.map == 18).unwrap().mob;
    let outside = cat
        .spawns
        .iter()
        .find(|s| floor(&cat, s.map).is_none() && cat.mob(s.mob).is_some_and(|m| !m.boss))
        .unwrap()
        .mob;
    let rows = |cat: &Catalog, id: u32| {
        let m = cat.mob(id).unwrap();
        expect(cat, m, Rates::of(cat))
            .rows
            .iter()
            .filter(|r| r.source == "band")
            .map(|r| (r.items.clone(), r.chance, r.unlocked))
            .collect::<Vec<_>>()
    };
    // world.toml: quái Luyện Ngục rơi theo bảng riêng, quái ngoài theo bảng chung. Bảng riêng chủ game chọn (admin
    // production 12/12) không còn Linh Châu (trước đó có, bảng chung không có): so với chính quái đó khi M18 không còn
    // là tầng Luyện Ngục (rơi theo bảng chung cùng cấp).
    let out_shared = rows(&cat, outside);
    let ln_toml = rows(&cat, ln);
    assert!(!cat.luyen_nguc.drop_bands.is_empty() && !out_shared.is_empty());
    let mut plain = cat.clone();
    plain.luyen_nguc.floors.clear();
    let ln_shared = rows(&plain, ln);
    assert!(
        !ln_toml.is_empty() && !ln_shared.is_empty() && ln_toml != ln_shared,
        "{ln_toml:?}"
    );
    assert!(cat
        .drop_bands
        .iter()
        .flat_map(|b| &b.chests)
        .flat_map(|c| &c.groups)
        .all(|g| g.item_group.as_deref() != Some("linh_chau")));
    assert!(warnings(&cat).is_empty(), "{:?}", warnings(&cat));

    let level = cat.mob(ln).unwrap().level;
    let stone = cat.items.iter().find(|i| i.stone > 0).unwrap().id;
    let own = |min_level, max_level| DropBand {
        min_level,
        max_level,
        chests: Vec::new(),
        rolls: vec![DropRoll {
            chance: 0.4,
            items: vec![stone],
            gear_level: None,
            min: 1,
            max: 1,
            quality: 0,
            unlocked: 1.0,
        }],
    };
    cat.luyen_nguc.drop_bands = vec![own(level, level)];
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    assert_eq!(rows(&cat, ln), vec![(vec![stone], 0.4, 1.0)]);
    assert_eq!(rows(&cat, outside), out_shared);

    // Bảng riêng chỉ phủ cấp của một quái: các quái Luyện Ngục khác được cảnh báo, quái ngoài thì không.
    let warned = warnings(&cat);
    let others = cat
        .mobs
        .iter()
        .filter(|m| floor_mob(&cat, m.id) && m.level != level)
        .count();
    assert!(others > 0 && warned.len() == others, "{warned:?}");
    assert!(warned
        .iter()
        .all(|w| !w.contains(&format!("(cấp {level})"))));

    cat.luyen_nguc.band_drop_percent = 200;
    assert_eq!(rows(&cat, ln), vec![(vec![stone], 0.8, 1.0)]);
    cat.luyen_nguc.band_drop_percent = 100;

    // Bốc thật: chỉ ra món của bảng riêng, luôn không khóa.
    let m = cat.mob(ln).unwrap().clone();
    assert!(m.drops.is_empty());
    let mut rng = Rng::new(7);
    let got: Vec<_> = (0..400).flat_map(|_| roll(&cat, &m, &mut rng)).collect();
    assert!(!got.is_empty());
    assert!(got.iter().all(|d| d.item_id == stone && d.unlocked));

    // Cấp của quái không nằm trong bậc nào của bảng riêng: không bốc bảng cấp, không rơi lại về `[[drop_band]]`.
    cat.luyen_nguc.drop_bands = vec![own(level + 1, level + 1)];
    assert!(rows(&cat, ln).is_empty());
    let mut rng = Rng::new(7);
    assert!((0..200).all(|_| roll(&cat, &m, &mut rng).is_empty()));

    // Kiểm dữ liệu như `[[drop_band]]`, câu báo mang tên bảng.
    cat.luyen_nguc.drop_bands = vec![own(level, level), own(level, level + 3)];
    cat.luyen_nguc.drop_bands[1].rolls[0].unlocked = 2.0;
    let e = cat.problems();
    assert!(
        e.iter()
            .any(|x| x.starts_with("luyen_nguc.drop_bands") && x.contains("chồng lên")),
        "{e:?}"
    );
    assert!(
        e.iter()
            .any(|x| x.starts_with("luyen_nguc.drop_bands") && x.contains("unlocked 2 ngoài 0..1")),
        "{e:?}"
    );

    // Bảng riêng rỗng: không bốc gì theo cấp, không rơi về bảng chung; mọi quái Luyện Ngục được cảnh báo.
    cat.luyen_nguc.drop_bands.clear();
    assert!(rows(&cat, ln).is_empty());
    let floor_mobs = cat.mobs.iter().filter(|m| floor_mob(&cat, m.id)).count();
    assert_eq!(warnings(&cat).len(), floor_mobs);
    assert_eq!(rows(&cat, outside), out_shared);
}
