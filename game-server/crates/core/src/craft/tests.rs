use super::*;
use crate::data::EquipSlot;
use crate::model::{BagItem, Character};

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

#[test]
fn the_builtin_recipes_are_the_measured_ones() {
    let cat = Catalog::builtin();
    assert_eq!(cat.crafts.len(), 16);
    let ring2 = def(&cat, 11).unwrap();
    assert_eq!(ring2.name, "Nhẫn Bậc II");
    assert_eq!(
        ring2.inputs,
        [(599, 24), (611, 24)],
        "Quặng, Linh Thạch Bậc 2"
    );
    assert_eq!((ring2.xu, ring2.level, ring2.rate), (26_500, 51, 100));
    let fees: Vec<u64> = (1..=3).map(|i| def(&cat, i).unwrap().xu).collect();
    assert_eq!(fees, [2_400, 26_500, 90_000]);
    let wing = def(&cat, 13).unwrap();
    assert_eq!((wing.rate, wing.output.item), (50, 393));
    assert_eq!(def(&cat, 16).unwrap().inputs, [(21, 8)]);
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
}

#[test]
fn a_ring_takes_24_of_each_material_and_2400_xu_and_gives_a_random_unlocked_tier_21_ring() {
    let cat = Catalog::builtin();
    let mut p = at_smith(&cat, 31, 15_103_600, &[(598, 86), (610, 43)]);
    let mut out = Outcome::default();
    let made = craft(&cat, &mut p, 10, 1, 7, &mut out).unwrap();
    assert_eq!((made.times, made.successes), (1, 1));
    assert_eq!(p.character.xu, 15_101_200, "O1: 15.103.600 → 15.101.200");
    assert_eq!(items::count(&p.bag, 598), 62);
    assert_eq!(items::count(&p.bag, 610), 19);
    let ring = p.bag.iter().find(|b| b.item_id == made.items[0]).unwrap();
    let eq = cat.item(ring.item_id).unwrap().equip.clone().unwrap();
    assert_eq!((eq.slot, eq.level), (EquipSlot::Ring, 21));
    assert!(!ring.locked && ring.quality == 2 && ring.roll != 0);
    assert!(crate::ground::ELEMENTS.contains(&ring.element));
    assert_eq!(
        out.notices,
        [format!("Bạn vừa nhận được {}", cat.item_name(ring.item_id))]
    );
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
        "Cần đạt cấp 51 mới chế tạo được Nón Bậc II"
    );
    let mut p = at_smith(&cat, 60, 26_499, &mats);
    assert_eq!(refuse(&mut p, 2, 1), LACK_GEAR);
    let mut p = at_smith(&cat, 60, 100_000, &[(593, 23), (611, 24)]);
    assert_eq!(refuse(&mut p, 2, 1), LACK_GEAR);
    assert_eq!(refuse(&mut p, 99, 1), NO_RECIPE);
    assert_eq!(
        refuse(&mut p, 2, 2),
        NO_RECIPE,
        "chỉ công thức đổi mới làm nhiều lần"
    );
    let mut p = at_smith(&cat, 60, 100_000, &[]);
    assert_eq!(
        refuse(&mut p, 16, 1),
        "Cần 8 Băng Tâm để đổi 1 Bình Huyết Linh (Rỗng)"
    );
    let mut p = at_smith(&cat, 60, 100_000, &mats);
    p.character.x = p.character.x.saturating_add(3_000);
    assert!(refuse(&mut p, 2, 1).starts_with("Hãy lại gần"));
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
fn exchanging_ice_hearts_does_one_five_or_all() {
    let cat = Catalog::builtin();
    let mut p = at_smith(&cat, 30, 0, &[(21, 43)]);
    let mut out = Outcome::default();
    let made = craft(&cat, &mut p, 16, 1, 1, &mut out).unwrap();
    assert_eq!(made.successes, 1);
    assert_eq!(
        out.notices,
        ["Đã đổi 8 Băng Tâm lấy 1 Bình Huyết Linh (Rỗng)"]
    );
    let flask = p.bag.iter().find(|b| b.item_id == 16).unwrap();
    assert!(flask.locked, "O1: bình đã khoá");
    let mut out = Outcome::default();
    let all = craft(&cat, &mut p, 16, 0, 1, &mut out).unwrap();
    assert_eq!(
        (all.times, all.successes, all.items),
        (4, 4, vec![16]),
        "mỗi mã một lần"
    );
    assert_eq!(
        out.notices,
        ["Đã đổi 32 Băng Tâm lấy 4 Bình Huyết Linh (Rỗng)"]
    );
    assert_eq!(items::count(&p.bag, 21), 3);
    assert_eq!(items::count(&p.bag, 16), 5);
    assert!(craft(&cat, &mut p, 16, 5, 1, &mut Outcome::default()).is_err());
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
        } else {
            fails += 1;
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
                ["Chế tạo Cánh Tiên thất bại, mất 1 Lông Vũ, 50 Kim Thạch, 50 Huyết Thạch"]
            );
        }
    }
    assert!((160..=240).contains(&wins), "50%: {wins}/{}", wins + fails);
}

#[test]
fn crafted_gear_matches_the_character_gender() {
    let cat = Catalog::builtin();
    for (gender, seed) in [(0u8, 1u64), (1, 2), (1, 3), (0, 4)] {
        let mut p = at_smith(&cat, 30, 10_000, &[(592, 24), (604, 24)]);
        p.character.appearance[0] = gender;
        let made = craft(&cat, &mut p, 4, 1, seed, &mut Outcome::default()).unwrap();
        let eq = cat.item(made.items[0]).unwrap().equip.clone().unwrap();
        assert_eq!(eq.slot, EquipSlot::Armor);
        assert!(eq.gender.is_none_or(|g| g == gender));
    }
}
