use super::*;

#[test]
fn the_starter_bag_follows_the_data() {
    let cat = Catalog::sample();
    let bag = starter_bag(&cat);
    assert_eq!(
        bag.iter()
            .map(|b| (b.slot, b.item_id, b.qty, b.durability))
            .collect::<Vec<_>>(),
        [(0, 1, 10, 0), (1, 2, 10, 0), (2, 3, 1, 60), (3, 4, 1, 60)],
        "trang bị mới đầy độ bền (mặc định 60), bình không có độ bền"
    );
    assert_eq!(cat.item_name(1), "Bình máu nhỏ");
    assert_eq!(cat.item_name(999), "Vật phẩm #999");
}

#[test]
fn add_stacks_first_then_uses_free_slots() {
    let cat = Catalog::sample();
    let mut bag = starter_bag(&cat);
    assert!(add(&cat, &mut bag, &[(1, 95), (3, 2)]));
    assert_eq!(count(&bag, 1), 105);
    let slots: Vec<_> = bag.iter().map(|b| (b.slot, b.item_id, b.qty)).collect();
    assert_eq!(
        slots,
        [
            (0, 1, 99),
            (1, 2, 10),
            (2, 3, 1),
            (3, 4, 1),
            (4, 1, 6),
            (5, 3, 1),
            (6, 3, 1)
        ]
    );
}

#[test]
fn a_full_bag_takes_nothing() {
    let cat = Catalog::sample();
    let mut bag: Vec<BagItem> = (0..BAG_CAPACITY)
        .map(|slot| BagItem {
            slot,
            item_id: 3,
            qty: 1,
            durability: 60,
            ..Default::default()
        })
        .collect();
    let before = bag.clone();
    assert_eq!(free_slots(&bag), 0);
    assert!(!add(&cat, &mut bag, &[(4, 1)]));
    assert_eq!(bag, before);
    bag[0] = BagItem {
        slot: 0,
        item_id: 1,
        qty: 98,
        durability: 0,
        ..Default::default()
    };
    assert!(add(&cat, &mut bag, &[(1, 1)]));
    assert!(!add(&cat, &mut bag, &[(1, 1)]));
}

#[test]
fn remove_and_take_at() {
    let cat = Catalog::sample();
    let mut bag = starter_bag(&cat);
    assert!(!remove(&mut bag, 1, 11));
    assert!(remove(&mut bag, 1, 10));
    assert!(bag.iter().all(|b| b.item_id != 1));
    assert_eq!(take_at(&mut bag, 1, 11), None);
    assert_eq!(take_at(&mut bag, 1, 4), Some(2));
    assert_eq!(at(&bag, 1).unwrap().qty, 6);
    assert_eq!(take_at(&mut bag, 2, 1), Some(3));
    assert_eq!(at(&bag, 2), None);
    assert_eq!(take_at(&mut bag, 9, 1), None);
}

#[test]
fn sort_closes_the_gaps_and_keeps_the_order() {
    let cat = Catalog::sample();
    let mut bag = starter_bag(&cat);
    bag.remove(1);
    bag[2].slot = 9;
    sort(&mut bag);
    assert_eq!(
        bag.iter().map(|b| (b.slot, b.item_id)).collect::<Vec<_>>(),
        [(0, 1), (1, 3), (2, 4)]
    );
}

fn wearing(durability: u32) -> Player {
    use crate::model::{Character, Equipped};
    Player {
        character: Character::default(),
        bag: Vec::new(),
        quests: Vec::new(),
        equipment: vec![
            Equipped {
                slot: 0,
                item_id: 3,
                durability,
                ..Default::default()
            },
            Equipped {
                slot: 1,
                item_id: 4,
                durability: 60,
                ..Default::default()
            },
        ],
        skills: Vec::new(),
        ..Default::default()
    }
}

#[test]
fn wear_warns_at_ten_percent_and_breaks_at_zero() {
    let cat = Catalog::sample();
    let mut p = wearing(8);
    assert!(wear(&cat, &mut p, &[0; 6]).is_empty(), "8 → 7: chưa báo");
    assert_eq!(wear(&cat, &mut p, &[0; 6]), ["Kiếm gỗ sắp hỏng, hãy sửa"]);
    assert_eq!(p.equipment[0].durability, 6);
    assert!(wear(&cat, &mut p, &[0; 6]).is_empty(), "đã báo rồi");
    assert_eq!(wear(&cat, &mut p, &[9, 0, 0, 0, 0, 0]), ["Kiếm gỗ đã hỏng"]);
    assert_eq!(
        (p.equipment[0].durability, p.equipment[1].durability),
        (0, 56)
    );
    assert!(broken(&cat, 3, 0) && !broken(&cat, 1, 0));
    assert!(wear(&cat, &mut p, &[0; 6]).is_empty(), "hỏng rồi thì thôi");
    assert_eq!(p.equipment[0].durability, 0);
    let mut p = wearing(10);
    assert_eq!(
        wear(&cat, &mut p, &[5, 0, 0, 0, 0, 0]),
        ["Kiếm gỗ sắp hỏng, hãy sửa"]
    );
}

#[test]
fn normalize_follows_the_data() {
    let cat = Catalog::sample();
    let mut p = wearing(i32::MAX as u32);
    p.bag = vec![BagItem {
        slot: 0,
        item_id: 1,
        qty: 3,
        durability: i32::MAX as u32,
        ..Default::default()
    }];
    normalize(&cat, &mut p);
    assert_eq!((p.equipment[0].durability, p.bag[0].durability), (60, 0));
}

#[test]
fn locked_and_unlocked_items_never_share_a_slot() {
    let cat = Catalog::sample();
    let mut bag = Vec::new();
    assert!(add_grants(
        &cat,
        &mut bag,
        &[Grant::new(1, 5), Grant::locked(1, 3), Grant::new(1, 2)]
    ));
    assert_eq!(
        bag.iter()
            .map(|b| (b.slot, b.qty, b.locked))
            .collect::<Vec<_>>(),
        [(0, 7, false), (1, 3, true)]
    );
    let before = bag.clone();
    assert!(add_grants(&cat, &mut bag, &[Grant::locked(1, 1)]));
    take_at(&mut bag, 0, 7);
    assert_eq!(
        changed_slots(&before, &bag),
        [
            (0, None),
            (
                1,
                Some(BagItem {
                    slot: 1,
                    item_id: 1,
                    qty: 4,
                    locked: true,
                    ..Default::default()
                })
            )
        ]
    );
}

#[test]
fn a_quest_takes_the_cheapest_copies_first() {
    let item = |slot, plus, locked| BagItem {
        slot,
        item_id: 3,
        qty: 1,
        plus,
        locked,
        ..Default::default()
    };
    let mut bag = vec![item(0, 0, true), item(1, 3, false), item(2, 0, false)];
    assert!(remove(&mut bag, 3, 2));
    assert_eq!(
        bag.iter().map(|b| (b.slot, b.plus)).collect::<Vec<_>>(),
        [(1, 3)],
        "món +3 còn lại"
    );
}
