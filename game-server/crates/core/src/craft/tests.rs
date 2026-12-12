use super::*;
use crate::action::Notice;
use crate::common::Quality;
use crate::data::EquipSlot;
use crate::gear::Stat;
use crate::model::{BagItem, Character};
use std::collections::HashSet;

fn at_smith(cat: &Catalog, level: u16, xu: u64, bag: &[(u32, u16)]) -> Player {
    let npc = cat.npc(cat.smith.npc).unwrap();
    Player {
        character: Character {
            level,
            xu,
            map: npc.map,
            x: npc.x,
            y: npc.y,
            ..Default::default()
        },
        bag: bag
            .iter()
            .enumerate()
            .map(|(i, &(item_id, qty))| BagItem {
                slot: i as u8,
                item_id,
                qty,
                ..Default::default()
            })
            .collect(),
        ..Default::default()
    }
}

fn lock(p: &mut Player, item_id: u32) {
    for b in p.bag.iter_mut().filter(|b| b.item_id == item_id) {
        b.locked = true;
    }
}

#[test]
fn the_builtin_recipes_are_the_cr1_ones() {
    let cat = Catalog::builtin();
    // 6 loại × 3 bậc, 2 cánh, Băng Kiếm; Đổi Băng Tâm (16) không còn [Đo CR1]; Bậc IV của 6 loại (23–28, project đặt).
    assert_eq!(cat.crafts.len(), 27);
    assert!(def(&cat, 16).is_none());
    assert!(cat.crafts.iter().all(|c| c.group <= GROUP_ICE_SWORD));
    let fees = |first: u16| -> Vec<u64> {
        (first..first + 3)
            .map(|i| def(&cat, i).unwrap().xu)
            .collect()
    };
    assert_eq!(fees(1), [1_710, 18_900, 64_300], "Nón");
    assert_eq!(fees(4), [1_890, 20_800, 70_700], "Áo");
    assert_eq!(fees(7), [2_400, 26_500, 90_000], "Vũ khí");
    assert_eq!(fees(10), [2_140, 23_700, 80_400], "Nhẫn");
    assert_eq!(fees(17), [1_890, 20_800, 70_700], "Giày");
    assert_eq!(fees(20), [2_140, 23_700, 80_400], "Dây chuyền");
    for (first, name, slot, a, b) in [
        (17, "Giày", EquipSlot::Shoes, 592, 604),
        (20, "Dây chuyền", EquipSlot::Necklace, 598, 610),
    ] {
        for t in 0..3u16 {
            let c = def(&cat, first + t).unwrap();
            assert_eq!(
                c.name,
                format!("{name} Bậc {}", ["I", "II", "III"][t as usize])
            );
            assert_eq!(c.inputs, [(a + t as u32, 24), (b + t as u32, 24)]);
            assert_eq!(c.level, [21, 51, 101][t as usize]);
            assert_eq!((c.output.slot, c.output.level), (Some(slot), c.level));
        }
    }
    // Chỉ Bậc I trả "Xu khóa hoặc Xu".
    for c in cat.crafts.iter().filter(|c| c.group == GROUP_GEAR) {
        assert_eq!(c.xu_khoa, c.level == 21, "{}", c.name);
    }
    for id in [13, 14, 15] {
        assert_eq!(def(&cat, id).unwrap().lock_from, [9, 10]);
    }
    let wing = def(&cat, 13).unwrap();
    assert_eq!((wing.rate, wing.output.item), (50, 393));
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
}

#[test]
fn tier_one_pays_xu_khoa_first_and_then_the_gear_is_locked() {
    let cat = Catalog::builtin();
    let mut p = at_smith(&cat, 31, 15_103_600, &[(598, 86), (610, 43)]);
    p.character.xu_khoa = 5_000;
    let mut out = Outcome::default();
    let made = craft(&cat, &mut p, 10, 1, 7, &mut out).unwrap();
    assert_eq!((made.times, made.successes), (1, 1));
    assert_eq!(
        (p.character.xu_khoa, p.character.xu),
        (5_000 - 2_140, 15_103_600),
        "Nhẫn Bậc I 2.140 [Đo CR1], Xu khóa trước (project đặt)"
    );
    assert_eq!(items::count(&p.bag, 598), 62);
    assert_eq!(items::count(&p.bag, 610), 19);
    let ring = p.bag.iter().find(|b| b.item_id == made.items[0]).unwrap();
    let eq = cat.item(ring.item_id).unwrap().equip.clone().unwrap();
    assert_eq!((eq.slot, eq.level), (EquipSlot::Ring, 21));
    assert!(
        ring.locked,
        "dùng Xu khóa thì trang bị ra khoá giao dịch [Đo CR1]"
    );
    assert!(ring.quality == 2 && ring.roll != 0);
    assert!(crate::ground::ELEMENTS.contains(&ring.element));
    // Lịch sử đập, mở: công thức, món ra, phí đúng loại tiền, nguyên liệu đã tốn.
    let log = &made.log;
    assert_eq!(
        (log.kind, log.result, log.recipe, log.item, log.quality),
        (
            crate::history::ActionKind::Craft,
            crate::history::ActionResult::Success,
            Some(10),
            ring.item_id,
            2
        )
    );
    assert_eq!(log.element_after, ring.element);
    assert_eq!(
        (log.spent.xu_khoa, log.spent.xu, log.rate),
        (2_140, 0, Some(100))
    );
    assert_eq!(
        log.materials,
        [
            crate::history::ActionItem::plain(598, 24),
            crate::history::ActionItem::plain(610, 24)
        ]
    );
    assert_eq!(
        log.received
            .iter()
            .map(|r| (r.item, r.qty, r.plus, r.quality, r.roll))
            .collect::<Vec<_>>(),
        [(ring.item_id, 1, 0, 2, ring.roll)]
    );
    assert_eq!(
        out.notices,
        [Notice::from(CraftNotice::Received {
            item: cat.item_name(ring.item_id)
        })]
    );
}

#[test]
fn tier_one_falls_back_to_xu_and_then_the_gear_is_tradable() {
    let cat = Catalog::builtin();
    let mut p = at_smith(&cat, 31, 10_000, &[(598, 24), (610, 24)]);
    p.character.xu_khoa = 2_139;
    let made = craft(&cat, &mut p, 10, 1, 7, &mut Outcome::default()).unwrap();
    assert_eq!(
        (p.character.xu_khoa, p.character.xu),
        (2_139, 10_000 - 2_140)
    );
    let ring = p.bag.iter().find(|b| b.item_id == made.items[0]).unwrap();
    assert!(!ring.locked);
}

#[test]
fn tier_two_and_three_pay_only_xu() {
    let cat = Catalog::builtin();
    let mut p = at_smith(&cat, 60, 0, &[(593, 24), (605, 24)]);
    p.character.xu_khoa = 1_000_000;
    let e = craft(&cat, &mut p, 18, 1, 1, &mut Outcome::default()).unwrap_err();
    assert_eq!(
        e,
        GameError::from(CraftError::LackGear),
        "Giày Bậc II cần 20.800 Xu, Xu khóa không tính"
    );
    p.character.xu = 20_800;
    let made = craft(&cat, &mut p, 18, 1, 1, &mut Outcome::default()).unwrap();
    assert_eq!((p.character.xu, p.character.xu_khoa), (0, 1_000_000));
    let shoes = p.bag.iter().find(|b| b.item_id == made.items[0]).unwrap();
    let eq = cat.item(shoes.item_id).unwrap().equip.clone().unwrap();
    assert_eq!(
        (eq.slot, eq.level, shoes.locked),
        (EquipSlot::Shoes, 51, false)
    );
}

#[test]
fn necklaces_come_out_of_the_necklace_recipes() {
    let cat = Catalog::builtin();
    let mut p = at_smith(&cat, 120, 100_000, &[(600, 24), (612, 24)]);
    let made = craft(&cat, &mut p, 22, 1, 3, &mut Outcome::default()).unwrap();
    let eq = cat.item(made.items[0]).unwrap().equip.clone().unwrap();
    assert_eq!((eq.slot, eq.level), (EquipSlot::Necklace, 101));
    assert_eq!(p.character.xu, 100_000 - 80_400);
}

#[test]
fn refusals_change_nothing() {
    let cat = Catalog::builtin();
    let mats = [(593, 24), (611, 24)];
    let refuse = |p: &mut Player, id, times| {
        let before = p.clone();
        let e = craft(&cat, p, id, times, 1, &mut Outcome::default()).unwrap_err();
        assert_eq!(*p, before);
        e
    };
    let mut p = at_smith(&cat, 50, 100_000, &mats);
    assert_eq!(
        refuse(&mut p, 2, 1),
        GameError::from(CraftError::LevelToCraft {
            level: 51,
            recipe: "Nón Bậc II".into()
        })
    );
    let mut p = at_smith(&cat, 60, 18_899, &mats);
    assert_eq!(refuse(&mut p, 2, 1), GameError::from(CraftError::LackGear));
    let mut p = at_smith(&cat, 60, 100_000, &[(593, 23), (611, 24)]);
    assert_eq!(refuse(&mut p, 2, 1), GameError::from(CraftError::LackGear));
    assert_eq!(refuse(&mut p, 99, 1), GameError::from(CraftError::NoRecipe));
    assert_eq!(
        refuse(&mut p, 16, 1),
        GameError::from(CraftError::NoRecipe),
        "Đổi Băng Tâm đã bỏ"
    );
    assert_eq!(
        refuse(&mut p, 2, 2),
        GameError::from(CraftError::NoRecipe),
        "mỗi gói một lần"
    );
    assert_eq!(refuse(&mut p, 2, 0), GameError::from(CraftError::NoRecipe));
    // Bậc I: thiếu cả Xu khóa lẫn Xu (mỗi loại không đủ một mình) thì không trộn hai loại.
    let mut p = at_smith(&cat, 30, 1_000, &[(592, 24), (610, 24)]);
    p.character.xu_khoa = 1_000;
    assert_eq!(refuse(&mut p, 1, 1), GameError::from(CraftError::LackGear));
    // Băng Kiếm [Đo CR1]: "Cần 20 Băng Tâm (đang có 2)"; từ 12/12 công thức cần 50 (project đặt).
    let mut p = at_smith(&cat, 60, 0, &[(21, 2), (9, 50), (10, 50)]);
    assert_eq!(
        refuse(&mut p, 15, 1),
        GameError::from(CraftError::NeedMore {
            need: 50,
            item: "Băng Tâm".into(),
            have: 2
        })
    );
    let mut p = at_smith(&cat, 60, 0, &[(21, 50), (9, 49), (10, 50)]);
    assert_eq!(
        refuse(&mut p, 15, 1),
        GameError::from(CraftError::Lacking {
            items: "50 Băng Tâm, 50 Kim Thạch, 50 Huyết Thạch".into(),
            recipe: "Băng Kiếm".into()
        })
    );
    let mut p = at_smith(&cat, 60, 100_000, &mats);
    p.character.x = p.character.x.saturating_add(3_000);
    let far = GameError::from(crate::smith::near_smith(&cat, &p).unwrap_err());
    assert_eq!(refuse(&mut p, 2, 1), far);
    let mut full = at_smith(&cat, 60, 100_000, &mats);
    full.bag.extend((2..42u8).map(|s| BagItem {
        slot: s,
        item_id: 411,
        qty: 1,
        ..Default::default()
    }));
    // Lấy hết nguyên liệu thì có ô trống: túi 42/42 vẫn chế được.
    assert!(craft(&cat, &mut full, 2, 1, 1, &mut Outcome::default()).is_ok());
}

#[test]
fn wings_succeed_half_the_time_and_a_failure_costs_half_the_stones() {
    let cat = Catalog::builtin();
    let (mut wins, mut fails) = (0, 0);
    for seed in 0..400u64 {
        let mut p = at_smith(&cat, 100, 0, &[(13, 1), (9, 100), (10, 100)]);
        let mut out = Outcome::default();
        let made = craft(&cat, &mut p, 13, 1, seed, &mut out).unwrap();
        if made.successes == 1 {
            wins += 1;
            assert_eq!(items::count(&p.bag, 393), 1);
            assert_eq!(items::count(&p.bag, 9), 0);
            assert!(
                !p.bag.iter().any(|b| b.locked),
                "không dùng Kim, Huyết khoá: cánh chưa khoá"
            );
        } else {
            fails += 1;
            let log = &made.log;
            assert_eq!(log.result, crate::history::ActionResult::Failed);
            assert!(
                log.rate == Some(50) && log.roll.is_some_and(|r| r >= 50),
                "{log:?}"
            );
            assert_eq!(
                log.materials,
                [
                    crate::history::ActionItem::plain(13, 1),
                    crate::history::ActionItem::plain(9, 50),
                    crate::history::ActionItem::plain(10, 50)
                ],
                "chỉ nguyên liệu mất thật"
            );
            assert!(log.received.is_empty());
            assert_eq!(
                (
                    items::count(&p.bag, 13),
                    items::count(&p.bag, 9),
                    items::count(&p.bag, 10)
                ),
                (0, 50, 50)
            );
            assert_eq!(
                out.notices,
                [Notice::from(CraftNotice::Failed {
                    recipe: "Cánh Tiên".into(),
                    lost: "1 Lông Vũ, 50 Kim Thạch, 50 Huyết Thạch".into()
                })]
            );
        }
    }
    assert!((160..=240).contains(&wins), "50%: {wins}/{}", wins + fails);
}

#[test]
fn locked_kim_and_huyet_go_first_and_lock_the_wing_and_the_ice_sword() {
    let cat = Catalog::builtin();
    // Cánh: 100 Kim khoá + 100 Kim chưa khoá; lần thành công lấy hết Kim khoá và cánh ra khoá.
    let seed = (0..100u64)
        .find(|&s| {
            let mut p = at_smith(&cat, 100, 0, &[(13, 1), (9, 100), (10, 100)]);
            craft(&cat, &mut p, 13, 1, s, &mut Outcome::default())
                .unwrap()
                .successes
                == 1
        })
        .unwrap();
    let mut p = at_smith(&cat, 100, 0, &[(13, 1), (9, 100), (10, 100), (9, 100)]);
    p.bag[1].locked = true;
    craft(&cat, &mut p, 13, 1, seed, &mut Outcome::default()).unwrap();
    let wing = p.bag.iter().find(|b| b.item_id == 393).unwrap();
    assert!(wing.locked);
    let kim: Vec<_> = p
        .bag
        .iter()
        .filter(|b| b.item_id == 9)
        .map(|b| (b.qty, b.locked))
        .collect();
    assert_eq!(kim, [(100, false)], "Kim khoá dùng trước");

    // Băng Kiếm: chỉ Huyết khoá cũng làm Băng Kiếm khoá; Băng Tâm khoá không tính (CR1 chỉ ghi Kim, Huyết).
    let mut p = at_smith(&cat, 60, 0, ICE);
    lock(&mut p, 10);
    let made = craft(&cat, &mut p, 15, 1, 0, &mut Outcome::default()).unwrap();
    assert!(
        p.bag
            .iter()
            .find(|b| b.item_id == made.items[0])
            .unwrap()
            .locked
    );
    let mut p = at_smith(&cat, 60, 0, ICE);
    lock(&mut p, 21);
    let made = craft(&cat, &mut p, 15, 1, 0, &mut Outcome::default()).unwrap();
    assert!(
        !p.bag
            .iter()
            .find(|b| b.item_id == made.items[0])
            .unwrap()
            .locked
    );
}

#[test]
fn crafted_gear_matches_the_character_gender() {
    let cat = Catalog::builtin();
    for (gender, seed) in [(0u8, 1u64), (1, 2), (1, 3), (0, 4)] {
        for id in [4, 17] {
            let mut p = at_smith(&cat, 30, 10_000, &[(592, 24), (604, 24)]);
            p.character.appearance[0] = gender;
            let made = craft(&cat, &mut p, id, 1, seed, &mut Outcome::default()).unwrap();
            let eq = cat.item(made.items[0]).unwrap().equip.clone().unwrap();
            assert_eq!(
                eq.slot,
                if id == 4 {
                    EquipSlot::Armor
                } else {
                    EquipSlot::Shoes
                }
            );
            assert!(eq.gender.is_none_or(|g| g == gender));
        }
    }
}

#[test]
fn config_checks_xu_khoa_and_lock_from() {
    let mut cat = Catalog::builtin();
    let c = cat.crafts.iter_mut().find(|c| c.id == 15).unwrap();
    c.xu_khoa = true;
    c.lock_from = vec![9, 592];
    c.group = 3;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.iter().any(|e| e.contains("xu_khoa")), "{out:?}");
    assert!(out.iter().any(|e| e.contains("lock_from 592")), "{out:?}");
    assert!(out.iter().any(|e| e.contains("nhóm 0..=2")), "{out:?}");
}

/// Nhẫn Bậc II ×400 lần: `epic_rate = 10` ra Sử Thi khoảng 10%, còn lại đúng `quality`.
fn epic_count(cat: &Catalog) -> usize {
    (0..400u64)
        .filter(|&seed| {
            let mut p = at_smith(cat, 60, 30_000, &[(599, 24), (611, 24)]);
            let made = craft(cat, &mut p, 11, 1, seed, &mut Outcome::default()).unwrap();
            let q = p
                .bag
                .iter()
                .find(|b| b.item_id == made.items[0])
                .unwrap()
                .quality;
            assert!(q == 2 || q == Quality::Epic.id(), "{q}");
            q == Quality::Epic.id()
        })
        .count()
}

#[test]
fn gear_recipes_come_out_epic_one_time_in_ten() {
    let mut cat = Catalog::builtin();
    let gear = cat.crafts.iter().filter(|c| c.output.slot.is_some());
    assert!(gear.clone().count() == 24 && gear.clone().all(|c| c.quality_odds() == [0, 0, 90, 10]));
    let n = epic_count(&cat);
    assert!((20..=60).contains(&n), "10%: {n}/400");
    cat.crafts
        .iter_mut()
        .for_each(|c| c.quality_weights = [0, 0, 100, 0]);
    assert_eq!(epic_count(&cat), 0, "Quý 100%: luôn Quý");
}

/// Bản cũ (quality + epic_rate, chưa có quality_weights) bốc y như bảng % tương ứng: cùng seed, cùng phẩm chất.
#[test]
fn old_quality_and_epic_rate_roll_the_same_as_the_matching_rates() {
    let mut cat = Catalog::builtin();
    let qualities = |cat: &Catalog| -> Vec<u8> {
        (0..200u64)
            .map(|seed| {
                let mut p = at_smith(cat, 60, 30_000, &[(599, 24), (611, 24)]);
                let made = craft(cat, &mut p, 11, 1, seed, &mut Outcome::default()).unwrap();
                p.bag
                    .iter()
                    .find(|b| b.item_id == made.items[0])
                    .unwrap()
                    .quality
            })
            .collect()
    };
    let new = qualities(&cat);
    for c in &mut cat.crafts {
        c.quality_weights = [0; QUALITIES];
        c.quality = 2;
        c.epic_rate = 10;
    }
    assert_eq!(cat.crafts[10].quality_odds(), [0, 0, 90, 10]);
    assert_eq!(qualities(&cat), new);
}

/// Bốn phẩm chất theo trọng số phần vạn: Thường 40%, Hiếm 30%, Quý 20%, Sử Thi 10% trên 2.000 lần, lệch không quá 4 điểm %.
#[test]
fn quality_weights_split_crafted_gear_into_four_qualities() {
    let mut cat = Catalog::builtin();
    cat.crafts
        .iter_mut()
        .for_each(|c| c.quality_weights = [4000, 3000, 2000, 1000]);
    let mut seen = [0usize; QUALITIES];
    for seed in 0..2000u64 {
        let mut p = at_smith(&cat, 60, 30_000, &[(599, 24), (611, 24)]);
        let made = craft(&cat, &mut p, 11, 1, seed, &mut Outcome::default()).unwrap();
        seen[p
            .bag
            .iter()
            .find(|b| b.item_id == made.items[0])
            .unwrap()
            .quality as usize] += 1;
    }
    for (q, want) in [40, 30, 20, 10].into_iter().enumerate() {
        let got = seen[q] * 100 / 2000;
        assert!(
            got.abs_diff(want) <= 4,
            "phẩm {q}: {got}% (muốn {want}%), {seen:?}"
        );
    }
}

/// Tỉ lệ khoá phần vạn: 30% khoá trên 2.000 lần (lệch không quá 4 điểm %); trống thì theo `locked`; 0% vẫn khoá khi trả Xu khóa.
#[test]
fn lock_rate_locks_that_share_of_crafted_gear() {
    let mut cat = Catalog::builtin();
    assert!(cat
        .crafts
        .iter()
        .all(|c| c.lock_rate.is_none() && c.lock_odds() == 0));
    cat.crafts.iter_mut().for_each(|c| c.lock_rate = Some(3000));
    let locked = (0..2000u64)
        .filter(|&seed| {
            let mut p = at_smith(&cat, 60, 30_000, &[(599, 24), (611, 24)]);
            let made = craft(&cat, &mut p, 11, 1, seed, &mut Outcome::default()).unwrap();
            p.bag
                .iter()
                .find(|b| b.item_id == made.items[0])
                .unwrap()
                .locked
        })
        .count();
    assert!((520..=680).contains(&locked), "30%: {locked}/2000");

    cat.crafts.iter_mut().for_each(|c| {
        c.lock_rate = None;
        c.locked = true;
    });
    assert_eq!(cat.crafts[10].lock_odds(), LOCK_SCALE);
    cat.crafts.iter_mut().for_each(|c| {
        c.locked = false;
        c.lock_rate = Some(0);
    });
    let mut p = at_smith(&cat, 31, 0, &[(598, 24), (610, 24)]);
    p.character.xu_khoa = 5_000;
    let made = craft(&cat, &mut p, 10, 1, 7, &mut Outcome::default()).unwrap();
    assert!(
        p.bag
            .iter()
            .find(|b| b.item_id == made.items[0])
            .unwrap()
            .locked,
        "trả Xu khóa: luôn khoá"
    );
}

/// Danh sách món ra: chỉ bốc trong danh sách theo trọng số và đúng giới tính; trống thì bốc đều như cũ (cùng seed, cùng món).
#[test]
fn output_items_pick_only_the_listed_gear_by_weight() {
    let mut cat = Catalog::builtin();
    let made = |cat: &Catalog, seed: u64| {
        let mut p = at_smith(cat, 60, 30_000, &[(599, 24), (611, 24)]);
        craft(cat, &mut p, 11, 1, seed, &mut Outcome::default())
            .unwrap()
            .items[0]
    };
    let before: Vec<u32> = (0..50).map(|s| made(&cat, s)).collect();
    let i = cat.crafts.iter().position(|c| c.id == 11).unwrap();
    let (slot, level) = (
        cat.crafts[i].output.slot.unwrap(),
        cat.crafts[i].output.level,
    );
    let of_level = |cat: &Catalog, lv: u16| -> Vec<u32> {
        cat.items
            .iter()
            .filter(|i| {
                i.equip
                    .as_ref()
                    .is_some_and(|e| e.slot == slot && e.level == lv && !e.fixed)
            })
            .map(|i| i.id)
            .collect()
    };
    let pool = of_level(&cat, level);
    assert!(pool.len() > 3, "{slot:?} cấp {level}: {pool:?}");
    let (a, b) = (pool[0], pool[1]);
    cat.crafts[i].output.items = vec![(a, 7500), (b, 2500), (pool[2], 0)];
    let check = |cat: &Catalog| {
        let mut out = Vec::new();
        problems(cat, &mut out);
        out.into_iter()
            .filter(|e| e.contains("output.items"))
            .collect::<Vec<_>>()
    };
    assert!(check(&cat).is_empty(), "{:?}", check(&cat));
    let got: Vec<u32> = (0..2000).map(|s| made(&cat, s)).collect();
    assert!(
        got.iter().all(|&x| x == a || x == b),
        "chỉ món có trọng số > 0"
    );
    let share_a = got.iter().filter(|&&x| x == a).count() * 100 / got.len();
    assert!(share_a.abs_diff(75) <= 4, "75%: {share_a}%");
    cat.crafts[i].output.items.clear();
    assert_eq!(
        (0..50).map(|s| made(&cat, s)).collect::<Vec<_>>(),
        before,
        "trống: như cũ"
    );
    // Không phải trang bị (599 là nguyên liệu), hay đúng ô nhưng khác cấp món ra: báo lỗi.
    let other = of_level(&cat, 21)[0];
    cat.crafts[i].output.items = vec![(599, 100), (other, 100)];
    let bad = check(&cat);
    assert!(
        bad.iter().any(|e| e.contains("output.items 599"))
            && bad
                .iter()
                .any(|e| e.contains(&format!("output.items {other} "))),
        "{bad:?}"
    );
}

#[test]
fn config_checks_epic_rate() {
    let mut cat = Catalog::builtin();
    cat.crafts[0].epic_rate = 101;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.iter().any(|e| e.contains("epic_rate 0–100")), "{out:?}");
}

/// Nguyên liệu một lần chế Băng Kiếm (từ 12/12): 50 Băng Tâm, 50 Kim Thạch, 50 Huyết Thạch.
const ICE: &[(u32, u16)] = &[(21, 50), (9, 50), (10, 50)];

#[test]
fn an_ice_sword_takes_the_character_element_and_fixed_epic_lines() {
    // Project đặt 12/12 (người dùng): luôn Sử Thi, hệ nhân vật, tấn công 30, hai dòng theo hệ mỗi dòng 22.
    let cat = Catalog::builtin();
    let want = |element: u8| -> Vec<(Stat, u32)> {
        let second = match element {
            1 => Stat::Power,
            2 => Stat::Agility,
            _ => Stat::Inner,
        };
        vec![(Stat::Attack, 30), (second, 22), (Stat::Vitality, 22)]
    };
    for (element, seed) in [(1u8, 1u64), (2, 2), (4, 3), (2, 40)] {
        let mut p = at_smith(&cat, 60, 0, ICE);
        p.character.element = element;
        let made = craft(&cat, &mut p, 15, 1, seed, &mut Outcome::default()).unwrap();
        assert_eq!(made.items, [292]);
        let b = p.bag.iter().find(|b| b.item_id == 292).unwrap();
        assert_eq!(b.element, element, "hệ của nhân vật");
        assert_eq!(b.quality, Quality::Epic.id());
        assert_eq!(b.roll, crate::gear::fixed_roll(element));
        assert_eq!(
            crate::gear::base_lines(&cat, 292, b.roll, b.quality),
            want(element)
        );
        // Số đã tính phẩm chất: Quý cũng không nhân thêm; cường hoá cộng như mọi vũ khí.
        assert_eq!(
            crate::gear::base_lines(&cat, 292, b.roll, Quality::Precious.id()),
            want(element)
        );
        let up = crate::gear::lines(&cat, 292, b.roll, b.quality, 3);
        assert!(up.iter().all(|l| l.plus > 0), "{up:?}");
        assert!(p.bag.iter().all(|b| ![21, 9, 10].contains(&b.item_id)));
    }
    // Thanh cũ (mã bốc ngẫu nhiên) giữ chỉ số bốc như trước.
    let old = crate::gear::base_lines(&cat, 292, 12_345, Quality::Precious.id());
    assert_eq!(old.len(), 3);
    assert_ne!(old, want(2));
}

#[test]
fn a_character_without_an_element_gets_a_rolled_element_and_its_lines() {
    let cat = Catalog::builtin();
    for seed in 1..=20u64 {
        let mut p = at_smith(&cat, 60, 0, ICE);
        p.character.element = 0;
        craft(&cat, &mut p, 15, 1, seed, &mut Outcome::default()).unwrap();
        let b = p.bag.iter().find(|b| b.item_id == 292).unwrap();
        assert!(
            crate::ground::ELEMENTS.contains(&b.element),
            "hệ {}",
            b.element
        );
        assert_eq!(b.roll, crate::gear::fixed_roll(b.element));
        assert_eq!(crate::gear::base_lines(&cat, 292, b.roll, 3).len(), 3);
    }
}

#[test]
fn ice_swords_given_outside_crafting_get_the_fixed_lines_of_their_element() {
    let cat = Catalog::builtin();
    let mut rng = Rng::new(7);
    assert_eq!(
        crate::gear::roll_for(&cat, 292, 2, &mut rng),
        crate::gear::fixed_roll(2)
    );
    // Không hệ (thư admin chưa chọn hệ) hay món khác: bốc mới như cũ.
    for (item, element) in [(292, 0u8), (738, 2)] {
        let r = crate::gear::roll_for(&cat, item, element, &mut rng);
        assert_ne!(r & crate::gear::FIXED_ROLL, crate::gear::FIXED_ROLL);
        assert_ne!(r, 0);
    }
}

#[test]
fn fixed_lines_follow_the_config_and_are_checked() {
    let mut cat = Catalog::builtin();
    let c = cat.crafts.iter_mut().find(|c| c.id == 15).unwrap();
    c.output.lines = vec![FixedLine {
        stat: Stat::Attack,
        value: 41,
    }];
    c.output.element_lines.retain(|e| e.element != 4);
    assert_eq!(
        crate::gear::base_lines(&cat, 292, crate::gear::fixed_roll(4), 3),
        [(Stat::Attack, 41)],
        "hệ không khai thì chỉ có dòng chung"
    );
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");

    let c = cat.crafts.iter_mut().find(|c| c.id == 15).unwrap();
    c.output.element_lines[0].lines.push(FixedLine {
        stat: Stat::Attack,
        value: 5,
    });
    c.output.element_lines.push(ElementLines {
        element: 3,
        lines: Vec::new(),
    });
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(
        out.iter().any(|e| e.contains("hệ 1: Attack trùng")),
        "{out:?}"
    );
    assert!(out.iter().any(|e| e.contains("hệ 3 không có")), "{out:?}");

    let c = cat.crafts.iter_mut().find(|c| c.id == 15).unwrap();
    c.output.roll = false;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(
        out.iter().any(|e| e.contains("chỉ dùng với roll = true")),
        "{out:?}"
    );
}

#[test]
fn reelement_moves_a_fixed_ice_sword_to_the_lines_of_its_new_element() {
    let cat = Catalog::builtin();
    let roll = crate::gear::fixed_roll(1);
    assert_eq!(
        crate::gear::reelement_roll(&cat, 292, roll, 4),
        crate::gear::fixed_roll(4)
    );
    assert_eq!(
        crate::gear::reelement_roll(&cat, 292, 12_345, 4),
        12_345,
        "mã bốc thường giữ nguyên"
    );
    assert_eq!(
        crate::gear::reelement_roll(&cat, 738, roll, 4),
        roll,
        "món khác không đổi mã"
    );
}

#[test]
fn a_roll_output_must_be_rollable_gear_with_an_element() {
    let mut cat = Catalog::builtin();
    let c = cat.crafts.iter_mut().find(|c| c.id == 13).unwrap();
    c.output.roll = true; // cánh: không có phần hệ
    let mut out = Vec::new();
    crate::craft::config::problems(&cat, &mut out);
    assert!(
        out.iter().any(|e| e.starts_with("craft 13: roll")),
        "{out:?}"
    );
}

#[test]
fn tier_two_weapons_never_give_the_ice_sword() {
    // Project đặt 05/12 (người dùng): Băng Kiếm có công thức riêng, không ra từ Vũ khí Bậc II.
    let cat = Catalog::builtin();
    let mut made = HashSet::new();
    for seed in 1..=300u64 {
        let mut p = at_smith(&cat, 60, 26_500, &[(599, 24), (605, 24)]);
        made.insert(
            craft(&cat, &mut p, 8, 1, seed, &mut Outcome::default())
                .unwrap()
                .items[0],
        );
    }
    assert!(!made.contains(&292), "{made:?}");
    assert!(made.len() >= 10, "vẫn đủ các vũ khí cấp 51 khác: {made:?}");
}

#[test]
fn tier_four_weapons_give_a_level_151_weapon() {
    // Project đặt: Vũ khí Bậc IV cấp 151, 48 Quặng Bậc 4 + 48 Gỗ Bậc 4, 300.000 Xu, ra 1 trong 6 vũ khí 151.
    let cat = Catalog::builtin();
    let c = def(&cat, 23).unwrap();
    assert_eq!(
        (c.name.as_str(), c.group, c.level, c.xu, c.xu_khoa),
        ("Vũ khí Bậc IV", GROUP_GEAR, 151, 300_000, false)
    );
    assert_eq!(c.inputs, [(601, 48), (607, 48)]);
    assert_eq!(
        (c.output.slot, c.output.level),
        (Some(EquipSlot::Weapon), 151)
    );
    assert_eq!(c.quality_weights, [0, 0, 90, 10]);
    let tier4: Vec<&str> = cat
        .crafts
        .iter()
        .filter(|c| c.output.level == 151)
        .map(|c| c.name.as_str())
        .collect();
    assert_eq!(
        tier4,
        [
            "Nón Bậc IV",
            "Áo Bậc IV",
            "Vũ khí Bậc IV",
            "Nhẫn Bậc IV",
            "Giày Bậc IV",
            "Dây chuyền Bậc IV"
        ],
        "mỗi loại một Bậc IV, theo thứ tự world.toml"
    );
    assert_eq!(crate::smith::tier_name(c.output.level), "IV");

    let mats = [(601, 60), (607, 50)];
    let refuse = |p: &mut Player| {
        let before = p.clone();
        let e = craft(&cat, p, 23, 1, 1, &mut Outcome::default()).unwrap_err();
        assert_eq!(*p, before);
        e
    };
    let mut p = at_smith(&cat, 150, 1_000_000, &mats);
    assert_eq!(
        refuse(&mut p),
        GameError::from(CraftError::LevelToCraft {
            level: 151,
            recipe: "Vũ khí Bậc IV".into()
        })
    );
    let mut p = at_smith(&cat, 151, 1_000_000, &[(601, 60), (607, 47)]);
    assert_eq!(refuse(&mut p), GameError::from(CraftError::LackGear));
    let mut p = at_smith(&cat, 151, 299_999, &mats);
    p.character.xu_khoa = 1_000_000;
    assert_eq!(
        refuse(&mut p),
        GameError::from(CraftError::LackGear),
        "chỉ Xu như Bậc II, III"
    );

    let weapons: HashSet<u32> = (738..=743).collect();
    let mut made = HashSet::new();
    for seed in 1..=200u64 {
        let mut p = at_smith(&cat, 151, 1_000_000, &mats);
        p.character.xu_khoa = 1_000_000;
        let got = craft(&cat, &mut p, 23, 1, seed, &mut Outcome::default()).unwrap();
        assert_eq!((got.times, got.successes), (1, 1));
        let id = got.items[0];
        assert!(weapons.contains(&id), "món {id}");
        let eq = cat.item(id).unwrap().equip.clone().unwrap();
        assert_eq!((eq.slot, eq.level), (EquipSlot::Weapon, 151));
        assert_eq!((p.character.xu, p.character.xu_khoa), (700_000, 1_000_000));
        assert_eq!(
            (items::count(&p.bag, 601), items::count(&p.bag, 607)),
            (12, 2)
        );
        let b = p.bag.iter().find(|b| b.item_id == id).unwrap();
        assert!(!b.locked && b.roll != 0 && b.quality >= Quality::Precious.id());
        assert!(crate::ground::ELEMENTS.contains(&b.element));
        made.insert(id);
    }
    assert_eq!(made, weapons, "đủ cả 6 vũ khí, món chung hai giới");
}

#[test]
fn tier_four_gear_gives_the_level_151_set_items_of_the_right_gender() {
    // Project đặt: Bậc IV của Nón, Áo, Nhẫn, Giày, Dây chuyền = Bậc III của loại đó với nguyên liệu Bậc 4 cùng họ × 48,
    // 300.000 Xu (chỉ Xu), cấp 151; ra một món cấp 151 của 6 bộ 151 (món 750 + 8 × bộ + ô): Nón, Áo, Giày đúng giới
    // nhân vật, Nhẫn, Dây chuyền chung hai giới. Nhẫn Luyện Ngục 748, 749 (cấp 151, fixed) không bao giờ ra.
    let cat = Catalog::builtin();
    let set = |offset: u32| -> HashSet<u32> { (0..6).map(|k| 750 + 8 * k + offset).collect() };
    for (id, name, slot, inputs, male, female) in [
        (24, "Nón Bậc IV", EquipSlot::Hat, [595, 613], 0, 1),
        (25, "Áo Bậc IV", EquipSlot::Armor, [595, 607], 2, 3),
        (26, "Nhẫn Bậc IV", EquipSlot::Ring, [601, 613], 6, 6),
        (27, "Giày Bậc IV", EquipSlot::Shoes, [595, 607], 4, 5),
        (
            28,
            "Dây chuyền Bậc IV",
            EquipSlot::Necklace,
            [601, 613],
            7,
            7,
        ),
    ] {
        let c = def(&cat, id).unwrap();
        assert_eq!(
            (c.name.as_str(), c.group, c.level, c.xu, c.xu_khoa),
            (name, GROUP_GEAR, 151, 300_000, false)
        );
        assert_eq!(c.inputs, [(inputs[0], 48), (inputs[1], 48)], "{name}");
        assert_eq!((c.output.slot, c.output.level), (Some(slot), 151));
        assert_eq!(c.quality_weights, [0, 0, 90, 10]);
        // Bậc III cùng loại: nguyên liệu Bậc 3 cùng họ (mã Bậc 4 − 1).
        let three = cat
            .crafts
            .iter()
            .find(|t| t.output.slot == Some(slot) && t.output.level == 101)
            .unwrap();
        assert_eq!(
            three.inputs,
            [(inputs[0] - 1, 24), (inputs[1] - 1, 24)],
            "{name}"
        );

        let mats = [(inputs[0], 60), (inputs[1], 50)];
        let mut p = at_smith(&cat, 150, 1_000_000, &mats);
        assert_eq!(
            craft(&cat, &mut p, id, 1, 1, &mut Outcome::default()).unwrap_err(),
            GameError::from(CraftError::LevelToCraft {
                level: 151,
                recipe: name.into()
            })
        );
        let mut p = at_smith(&cat, 151, 299_999, &mats);
        p.character.xu_khoa = 1_000_000;
        assert_eq!(
            craft(&cat, &mut p, id, 1, 1, &mut Outcome::default()).unwrap_err(),
            GameError::from(CraftError::LackGear),
            "chỉ Xu"
        );

        for (gender, offset) in [(0u8, male), (1, female)] {
            let want = set(offset);
            let mut made = HashSet::new();
            for seed in 1..=300u64 {
                let mut p = at_smith(&cat, 151, 1_000_000, &mats);
                p.character.appearance[0] = gender;
                let got = craft(&cat, &mut p, id, 1, seed, &mut Outcome::default()).unwrap();
                assert_eq!((got.times, got.successes), (1, 1));
                let item = got.items[0];
                assert!(want.contains(&item), "{name} giới {gender}: món {item}");
                let eq = cat.item(item).unwrap().equip.clone().unwrap();
                assert_eq!((eq.slot, eq.level), (slot, 151));
                assert!(eq.gender.is_none_or(|g| g == gender), "{name}: món {item}");
                assert_eq!(p.character.xu, 700_000);
                assert_eq!(
                    (
                        items::count(&p.bag, inputs[0]),
                        items::count(&p.bag, inputs[1])
                    ),
                    (12, 2)
                );
                let b = p.bag.iter().find(|b| b.item_id == item).unwrap();
                assert!(!b.locked && b.roll != 0 && b.quality >= Quality::Precious.id());
                made.insert(item);
            }
            assert_eq!(made, want, "{name} giới {gender}: đủ 6 bộ");
        }
    }
}
