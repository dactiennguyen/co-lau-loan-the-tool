use super::*;
use crate::history::{diff, Holdings};
use crate::model::{Character, Term};

/// Ngọc Nga giữ kho ở Làng Thanh Khê.
const KEEPER: u32 = 104;
const SWORD: u32 = 301;
const PIRATE: u32 = 799;

fn player(cat: &Catalog, bag: Vec<BagItem>) -> Player {
    let npc = cat.npc(KEEPER).unwrap();
    Player {
        character: Character {
            map: npc.map,
            x: npc.x,
            y: npc.y,
            level: 1,
            ..Default::default()
        },
        bag,
        ..Default::default()
    }
}

fn item(slot: u8, item_id: u32, qty: u16) -> BagItem {
    BagItem {
        slot,
        item_id,
        qty,
        ..Default::default()
    }
}

/// Món xếp chồng được đầu tiên của dữ liệu.
fn potion(cat: &Catalog) -> u32 {
    cat.items.iter().find(|i| cat.stack(i.id) > 1).unwrap().id
}

fn put(cat: &Catalog, p: &mut Player, slot: u8, id: u32, qty: u16) -> Result<Outcome, GameError> {
    let mut out = Outcome::default();
    deposit(cat, p, slot, id, qty, &mut out).map(|()| out)
}

fn take(cat: &Catalog, p: &mut Player, slot: u8, id: u32, qty: u16) -> Result<Outcome, GameError> {
    let mut out = Outcome::default();
    withdraw(cat, p, slot, id, qty, &mut out).map(|()| out)
}

#[test]
fn gear_keeps_every_trait_both_ways() {
    let cat = Catalog::builtin();
    let sword = BagItem {
        durability: 3,
        locked: true,
        plus: 9,
        element: 2,
        quality: 3,
        roll: 77,
        ..item(5, SWORD, 1)
    };
    let costume = BagItem {
        roll: 5,
        term: Term::Until(1_900_000_000_000),
        ..item(6, PIRATE, 1)
    };
    let mut p = player(&cat, vec![sword, costume]);
    let start = Holdings::of_player(&p);
    let out = put(&cat, &mut p, 5, SWORD, 1).unwrap();
    assert!(out.bag_changed && out.stash_changed && out.notices.is_empty());
    put(&cat, &mut p, 6, PIRATE, 1).unwrap();
    assert!(p.bag.is_empty());
    assert_eq!(
        p.stash,
        [BagItem { slot: 0, ..sword }, BagItem { slot: 1, ..costume }]
    );
    assert!(
        diff(&start, &Holdings::of_player(&p)).is_empty(),
        "cất vào kho không phải mất món: không hoàn đồ được"
    );
    take(&cat, &mut p, 1, PIRATE, 1).unwrap();
    take(&cat, &mut p, 0, SWORD, 1).unwrap();
    assert!(p.stash.is_empty());
    assert_eq!(
        p.bag,
        [BagItem { slot: 0, ..costume }, BagItem { slot: 1, ..sword }]
    );
}

#[test]
fn stacks_split_merge_and_never_change_the_total() {
    let cat = Catalog::builtin();
    let id = potion(&cat);
    let stack = cat.stack(id);
    let mut p = player(&cat, vec![item(0, id, 10)]);
    put(&cat, &mut p, 0, id, 4).unwrap();
    assert_eq!((p.bag[0].qty, p.stash[0].qty), (6, 4));
    put(&cat, &mut p, 0, id, 6).unwrap();
    assert!(p.bag.is_empty());
    assert_eq!(p.stash, [item(0, id, 10)]);
    // Tràn một chồng thì sang ô mới.
    p.bag = vec![item(0, id, stack)];
    put(&cat, &mut p, 0, id, stack).unwrap();
    assert_eq!(p.stash, [item(0, id, stack), item(1, id, 10)]);
    // Món khoá và không khoá không chung chồng.
    let locked = BagItem {
        locked: true,
        ..item(3, id, 2)
    };
    p.bag = vec![locked];
    put(&cat, &mut p, 3, id, 2).unwrap();
    assert_eq!(p.stash[2], BagItem { slot: 2, ..locked });
}

#[test]
fn refusals_change_nothing() {
    let cat = Catalog::builtin();
    let id = potion(&cat);
    let mut p = player(&cat, vec![item(0, id, 10), item(1, SWORD, 1)]);
    let before = p.clone();
    let changed = Err(GameError::from(StashError::Changed));
    for (slot, item, qty) in [
        (0, id, 0),      // không món nào
        (0, id, 11),     // quá số đang có
        (0, SWORD, 1),   // món khác ở ô đó
        (7, SWORD, 1),   // ô trống
        (255, SWORD, 1), // ngoài túi
    ] {
        assert_eq!(put(&cat, &mut p, slot, item, qty), changed, "{slot}");
        assert_eq!(take(&cat, &mut p, slot, item, qty), changed, "{slot}");
    }
    assert_eq!(
        sort(&cat, &mut p, &mut Outcome::default()),
        Err(StashError::Empty.into())
    );
    assert_eq!(p, before);
}

#[test]
fn full_sides_refuse_the_whole_move() {
    let cat = Catalog::builtin();
    let id = potion(&cat);
    let stack = cat.stack(id);
    let mut p = player(&cat, vec![item(0, id, 5), item(1, SWORD, 1)]);
    p.stash = (0..CAPACITY).map(|s| item(s, SWORD, 1)).collect();
    p.stash[4] = item(4, id, stack - 3);
    let before = p.clone();
    assert_eq!(put(&cat, &mut p, 1, SWORD, 1), Err(StashError::Full.into()));
    // Chỉ còn chỗ cho 3 trong 5: không cất một phần.
    assert_eq!(put(&cat, &mut p, 0, id, 5), Err(StashError::Full.into()));
    assert_eq!(p, before);
    put(&cat, &mut p, 0, id, 3).unwrap();
    assert_eq!((p.bag[0].qty, p.stash[4].qty), (2, stack));

    // Túi đầy theo sức chứa của nhân vật.
    p.bag = (0..items::BAG_CAPACITY)
        .map(|s| item(s, SWORD, 1))
        .collect();
    let before = p.clone();
    assert_eq!(
        take(&cat, &mut p, 0, SWORD, 1),
        Err(CommonError::FullBag.into())
    );
    assert_eq!(p, before);
    p.character.bag_extra = 6;
    take(&cat, &mut p, 0, SWORD, 1).unwrap();
    assert_eq!(p.bag.last().unwrap().slot, items::BAG_CAPACITY);
}

#[test]
fn sort_merges_then_closes_the_gaps() {
    let cat = Catalog::builtin();
    let id = potion(&cat);
    let mut p = player(&cat, vec![]);
    p.stash = vec![item(3, id, 2), item(7, SWORD, 1), item(20, id, 5)];
    sort(&cat, &mut p, &mut Outcome::default()).unwrap();
    assert_eq!(p.stash, [item(0, id, 7), item(1, SWORD, 1)]);
}

#[test]
fn only_next_to_an_npc_with_the_row() {
    let cat = Catalog::builtin();
    let mut p = player(&cat, vec![item(0, SWORD, 1)]);
    let far = Err(GameError::from(StashError::TooFar));
    p.character.x -= TALK_RANGE as u16 + 1;
    assert_eq!(put(&cat, &mut p, 0, SWORD, 1), far);
    let npc = cat.npc(KEEPER).unwrap();
    (p.character.x, p.character.map) = (npc.x, 2);
    assert_eq!(put(&cat, &mut p, 0, SWORD, 1), far);
    p.stash = vec![item(0, SWORD, 1)];
    assert_eq!(take(&cat, &mut p, 0, SWORD, 1), far);
    assert_eq!(sort(&cat, &mut p, &mut Outcome::default()), far.map(|_| ()));
    // Bỏ dòng "Kho đồ" trong admin thì không NPC nào giữ kho.
    let mut off = cat.clone();
    for n in &mut off.npcs {
        n.menu.retain(|r| r.label != STASH_LABEL);
    }
    p.character.map = npc.map;
    assert_eq!(near_keeper(&off, &p), Err(StashError::TooFar));
    assert_eq!(near_keeper(&cat, &p), Ok(()));
}

#[test]
fn a_costume_expires_inside_the_stash() {
    let cat = Catalog::builtin();
    let mut p = player(&cat, vec![]);
    p.stash = vec![BagItem {
        term: Term::Until(1_000),
        ..item(4, PIRATE, 1)
    }];
    assert_eq!(crate::costume::next_expiry(&p), Some(1_000));
    let mut out = Outcome::default();
    assert!(crate::costume::expire_now(&cat, &mut p, 1_000, &mut out));
    assert_eq!(p.stash[0].term, Term::Ended);
    assert!(out.stash_changed && !out.bag_changed);
    assert_eq!(out.notices.len(), 1);
}
