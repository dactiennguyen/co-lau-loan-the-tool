use super::*;

fn item(slot: u8, item_id: u32, qty: u16) -> BagItem {
    BagItem {
        slot,
        item_id,
        qty,
        ..Default::default()
    }
}

#[test]
fn unchanged_is_empty() {
    let p = Player {
        bag: vec![item(0, 100, 3)],
        ..Default::default()
    };
    let h = Holdings::of_player(&p);
    assert!(diff(&h, &h).is_empty());
}

#[test]
fn money_and_stacks() {
    let mut p = Player {
        bag: vec![item(0, 100, 3), item(1, 100, 2)],
        ..Default::default()
    };
    p.character.xu = 500;
    let before = Holdings::of_player(&p);
    p.character.xu = 200;
    p.bag[1].qty = 1;
    p.bag.push(item(2, 7, 1));
    let d = diff(&before, &Holdings::of_player(&p));
    let pick = |id: u32| d.iter().find(|x| x.item_id == id).cloned().unwrap();
    assert_eq!(d.len(), 3);
    assert_eq!(
        (pick(MONEY_XU).qty, pick(MONEY_XU).balance_after),
        (-300, 200)
    );
    assert_eq!((pick(100).qty, pick(100).balance_after), (-1, 4));
    assert_eq!((pick(7).qty, pick(7).balance_after), (1, 1));
}

#[test]
fn equip_is_not_a_change() {
    let mut p = Player {
        bag: vec![BagItem {
            plus: 3,
            ..item(0, 301, 1)
        }],
        ..Default::default()
    };
    let before = Holdings::of_player(&p);
    p.bag.clear();
    p.equipment.push(Equipped {
        item_id: 301,
        plus: 3,
        ..Default::default()
    });
    assert!(diff(&before, &Holdings::of_player(&p)).is_empty());
}

#[test]
fn upgrade_is_one_lost_one_gained() {
    let mut p = Player {
        bag: vec![BagItem {
            plus: 4,
            ..item(0, 301, 1)
        }],
        ..Default::default()
    };
    let before = Holdings::of_player(&p);
    p.bag[0].plus = 5;
    let d = diff(&before, &Holdings::of_player(&p));
    assert_eq!(
        d.iter()
            .map(|x| (x.plus, x.qty, x.balance_after))
            .collect::<Vec<_>>(),
        [(4, -1, 1), (5, 1, 1)]
    );
}
