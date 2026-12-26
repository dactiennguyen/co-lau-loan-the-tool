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
    assert!(add(&cat, &mut bag, BAG_CAPACITY, &[(1, 95), (3, 2)]));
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
    assert_eq!(free_slots(&bag, BAG_CAPACITY), 0);
    assert!(!add(&cat, &mut bag, BAG_CAPACITY, &[(4, 1)]));
    assert_eq!(bag, before);
    bag[0] = BagItem {
        slot: 0,
        item_id: 1,
        qty: 98,
        durability: 0,
        ..Default::default()
    };
    assert!(add(&cat, &mut bag, BAG_CAPACITY, &[(1, 1)]));
    assert!(!add(&cat, &mut bag, BAG_CAPACITY, &[(1, 1)]));
}

#[test]
fn bag_cloth_opens_six_slots_a_level_in_order_up_to_90() {
    let mut c = Character::default();
    assert_eq!(capacity(&c), 42);
    assert_eq!(
        expand(&mut c, 2).unwrap_err(),
        InventoryError::BagNeedLevel { level: 1 }
    );
    assert_eq!(
        expand(&mut c, 5).unwrap_err(),
        InventoryError::BagNeedLevel { level: 1 }
    );
    assert_eq!(expand(&mut c, 1), Ok(48));
    assert_eq!(
        expand(&mut c, 1).unwrap_err(),
        InventoryError::BagLevelUsed { level: 1 }
    );
    for (level, cap) in [(2, 54), (3, 60), (4, 66)] {
        assert_eq!(expand(&mut c, level), Ok(cap));
    }
    assert_eq!(
        expand(&mut c, 3).unwrap_err(),
        InventoryError::BagLevelUsed { level: 3 }
    );
    // Cấp 5 dùng lại được tới 90 ô (mô tả món 621).
    for cap in [72, 78, 84, 90] {
        assert_eq!(expand(&mut c, 5), Ok(cap));
    }
    assert_eq!(
        expand(&mut c, 5).unwrap_err(),
        InventoryError::BagMax { max: 90 }
    );
    assert_eq!(
        expand(&mut c, 1).unwrap_err(),
        InventoryError::BagMax { max: 90 }
    );
    assert_eq!((c.bag_extra, capacity(&c)), (48, 90));
}

#[test]
fn a_bigger_bag_fills_the_slots_after_41() {
    let cat = Catalog::sample();
    let full: Vec<BagItem> = (0..BAG_CAPACITY)
        .map(|slot| BagItem {
            slot,
            item_id: 3,
            qty: 1,
            durability: 60,
            ..Default::default()
        })
        .collect();
    let mut bag = full.clone();
    assert!(!add(&cat, &mut bag, BAG_CAPACITY, &[(4, 1)]));
    assert_eq!(free_slots(&bag, 48), 6);
    assert_eq!(free_slot(&bag, 48), Some(42));
    assert!(add(&cat, &mut bag, 48, &[(4, 6)]));
    assert_eq!(
        bag[42..]
            .iter()
            .map(|b| (b.slot, b.item_id))
            .collect::<Vec<_>>(),
        (42..48).map(|s| (s, 4)).collect::<Vec<_>>()
    );
    assert!(!add(&cat, &mut bag, 48, &[(4, 1)]));
    let changed = changed_slots(&full, &bag);
    assert_eq!(changed.first().map(|c| c.0), Some(42));
    assert_eq!(changed.last().map(|c| c.0), Some(47));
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
fn remove_takes_plain_then_holed_then_gemmed_gear() {
    use crate::model::Gems;
    let gear = |slot: u8, gems: Gems| BagItem {
        slot,
        item_id: 3,
        qty: 1,
        gems,
        ..Default::default()
    };
    let holed = Gems {
        holes: 1,
        ..Gems::NONE
    };
    let mut gemmed = holed;
    gemmed.sockets[0] = Gems::socket(5, 6);
    let mut bag = vec![gear(1, holed), gear(5, gemmed), gear(7, Gems::NONE)];
    let taken = remove_taken(&mut bag, 3, 2).expect("đủ 2 món");
    assert_eq!(
        taken.iter().map(|b| (b.slot, b.gems)).collect::<Vec<_>>(),
        [(7, Gems::NONE), (1, holed)],
        "món trơn trước, rồi món chỉ có lỗ trống; món đã khảm giữ lại"
    );
    assert_eq!(bag.iter().map(|b| b.slot).collect::<Vec<_>>(), [5]);
    assert!(remove_taken(&mut bag, 3, 2).is_none());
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
    let nearly_broken = |item: &str| InventoryNotice::NearlyBroken { item: item.into() };
    let cat = Catalog::sample();
    let mut p = wearing(8);
    assert!(wear(&cat, &mut p, &[0; 6]).is_empty(), "8 → 7: chưa báo");
    assert_eq!(wear(&cat, &mut p, &[0; 6]), [nearly_broken("Kiếm gỗ")]);
    assert_eq!(p.equipment[0].durability, 6);
    assert!(wear(&cat, &mut p, &[0; 6]).is_empty(), "đã báo rồi");
    assert_eq!(
        wear(&cat, &mut p, &[9, 0, 0, 0, 0, 0]),
        [InventoryNotice::Broken {
            item: "Kiếm gỗ".into()
        }]
    );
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
        [nearly_broken("Kiếm gỗ")]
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
        BAG_CAPACITY,
        &[Grant::new(1, 5), Grant::locked(1, 3), Grant::new(1, 2)]
    ));
    assert_eq!(
        bag.iter()
            .map(|b| (b.slot, b.qty, b.locked))
            .collect::<Vec<_>>(),
        [(0, 7, false), (1, 3, true)]
    );
    let before = bag.clone();
    assert!(add_grants(
        &cat,
        &mut bag,
        BAG_CAPACITY,
        &[Grant::locked(1, 1)]
    ));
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

// docs/rules/items.md#gộp-chồng
#[test]
fn compact_merges_partial_stacks_into_the_lowest_slots() {
    let cat = Catalog::sample();
    assert_eq!(cat.stack(1), 99);
    let item = |slot, item_id, qty, locked| BagItem {
        slot,
        item_id,
        qty,
        locked,
        ..Default::default()
    };
    // Ba chồng bình (99) đã dùng dở, một chồng khoá, hai món không xếp chồng cùng mã.
    let mut bag = vec![
        item(7, 1, 70, false),
        item(0, 1, 80, false),
        item(2, 3, 1, false),
        item(4, 1, 60, false),
        item(5, 1, 10, true),
        item(6, 3, 1, false),
        item(9, 1, 5, true),
    ];
    let before = bag.clone();
    compact(&cat, &mut bag);
    assert_eq!(
        bag.iter()
            .map(|b| (b.slot, b.item_id, b.qty, b.locked))
            .collect::<Vec<_>>(),
        [
            (0, 1, 99, false),
            (2, 3, 1, false),
            (4, 1, 99, false),
            (5, 1, 15, true),
            (6, 3, 1, false),
            (7, 1, 12, false),
        ],
        "80 + 60 + 70 = 99 + 99 + 12 về ô nhỏ; khoá gộp riêng; trang bị giữ nguyên"
    );
    assert_eq!(count(&bag, 1), count(&before, 1));
    let again = bag.clone();
    compact(&cat, &mut bag);
    assert_eq!(bag, again, "gộp lần nữa không đổi gì");
}

#[test]
fn every_stackable_item_of_the_game_stacks_to_999() {
    let cat = Catalog::builtin();
    let stacks: std::collections::BTreeSet<u16> = cat.items.iter().map(|i| i.stack).collect();
    assert_eq!(
        stacks.into_iter().collect::<Vec<_>>(),
        [1, STACK_MAX],
        "docs/rules/items.md#gộp-chồng"
    );
}

#[test]
fn a_slot_holds_at_most_999_and_the_rest_goes_to_the_next_free_slot() {
    let cat = Catalog::builtin();
    let stone = 411; // Đá cấp 1
    assert_eq!(cat.stack(stone), STACK_MAX);
    let mut bag = vec![BagItem {
        slot: 0,
        item_id: stone,
        qty: 800,
        ..Default::default()
    }];
    assert!(add_grants(&cat, &mut bag, 30, &[Grant::new(stone, 500)]));
    assert!(add_grants(&cat, &mut bag, 30, &[Grant::new(stone, 999)]));
    assert_eq!(
        bag.iter().map(|b| (b.slot, b.qty)).collect::<Vec<_>>(),
        [(0, 999), (1, 999), (2, 301)],
        "800 + 500: ô 0 đủ 999, dư 301 sang ô 1; thêm 999: ô 1 đầy, dư 301 sang ô 2"
    );
}

#[test]
fn reward_items_read_old_rows_as_locked_and_write_the_short_form() {
    #[derive(serde::Deserialize, serde::Serialize)]
    struct Row {
        items: Vec<RewardItem>,
    }
    let row: Row = toml::from_str("items = [[6, 1], [10003, 2, false], [7, 3, true]]").unwrap();
    assert_eq!(
        row.items,
        [
            RewardItem::locked(6, 1),
            RewardItem {
                item: 10003,
                qty: 2,
                locked: false
            },
            RewardItem::locked(7, 3),
        ],
        "[mã, số lượng] là món khoá như bảng cũ; cờ thứ ba chọn khoá"
    );
    assert_eq!(
        serde_json::to_string(&row).unwrap(),
        r#"{"items":[[6,1],[10003,2,false],[7,3]]}"#,
        "món khoá viết dạng ngắn: bảng cũ giữ nguyên dạng"
    );
    let back: Row = serde_json::from_str(r#"{"items":[[6,1],[10003,2,false]]}"#).unwrap();
    assert_eq!(back.items, row.items[..2]);
    assert!(serde_json::from_str::<Row>(r#"{"items":[[6]]}"#).is_err());
    assert!(serde_json::from_str::<Row>(r#"{"items":[[6,1,0]]}"#).is_err());
    let grants = reward_grants(&row.items);
    assert_eq!(
        grants
            .iter()
            .map(|g| (g.item_id, g.qty, g.locked))
            .collect::<Vec<_>>(),
        [(6, 1, true), (10003, 2, false), (7, 3, true)]
    );
}
