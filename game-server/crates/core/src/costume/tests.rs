use super::*;
use crate::action::Notice;
use crate::inventory::{equip_at, unequip, InventoryError};
use crate::items::Grant;
use crate::model::{Character, DAY_MS};

const PIRATE: u32 = 799;
const NINJA: u32 = 800;
const NOW: u64 = 1_800_000_000_000;

fn player(cat: &Catalog, gifts: &[(u32, Term)]) -> Player {
    let mut p = Player {
        character: Character {
            element: 1,
            level: 1,
            hp: 10,
            ..Default::default()
        },
        bag: Vec::new(),
        quests: Vec::new(),
        equipment: Vec::new(),
        skills: Vec::new(),
        daily: Default::default(),
        welfare: Default::default(),
        titles: Vec::new(),
        stash: Vec::new(),
        outbox: Vec::new(),
    };
    for &(id, term) in gifts {
        assert!(items::give(
            cat,
            &mut p,
            &[Grant {
                term,
                ..Grant::new(id, 1)
            }]
        ));
    }
    p
}

fn wear(cat: &Catalog, p: &mut Player, now: u64) {
    equip_at(cat, p, 0, now, &mut Outcome::default()).unwrap();
}

#[test]
fn a_costume_rolls_three_lines_and_adds_them() {
    let cat = Catalog::builtin();
    let mut p = player(&cat, &[(PIRATE, Term::Forever)]);
    let b = p.bag[0];
    assert_ne!(b.roll, 0, "vào túi là có mã bốc");
    let lines = crate::gear::lines(&cat, PIRATE, b.roll, 0, 0);
    assert_eq!(lines.len(), 3);
    assert!(lines.iter().all(|l| !l.stat.percent() && l.total() > 0));
    // Đặt một bảng chắc chắn ra sinh lực để thấy chỉ số đổi khi mặc, khi hết hạn.
    let mut one = cat.clone();
    one.gear.costume.lines = 1;
    one.gear
        .costume
        .pool
        .retain(|l| l.stat == crate::gear::Stat::Hp);
    one.gear.costume.pool[0].min = 150;
    one.gear.costume.pool[0].max = 150;
    let bare = stats::of(&one, &p);
    wear(&one, &mut p, NOW);
    let worn = stats::of(&one, &p);
    assert_eq!(worn.max_hp, bare.max_hp + 150);
    p.equipment[0].plus = 8;
    assert_eq!(
        stats::of(&one, &p).max_hp,
        bare.max_hp + 270,
        "+10% mỗi cấp"
    );
    p.equipment[0].plus = 0;
    p.character.hide_costume = true;
    assert_eq!(stats::of(&one, &p), worn, "ẩn hình vẫn cộng chỉ số");
    p.equipment[0].term = Term::Ended;
    assert_eq!(stats::of(&one, &p), bare, "hết hạn thì không cộng");
}

#[test]
fn the_term_starts_at_the_first_wear_and_keeps_running_in_the_bag() {
    let cat = Catalog::builtin();
    let mut p = player(&cat, &[(PIRATE, Term::Days(7))]);
    assert!(!p.bag[0].locked && next_expiry(&p).is_none());
    wear(&cat, &mut p, NOW);
    let until = NOW + 7 * DAY_MS;
    assert_eq!(p.equipment[0].term, Term::Until(until));
    assert!(p.equipment[0].locked, "đã mặc thì khoá giao dịch");
    let slot = p.equipment[0].slot;
    unequip(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
    assert_eq!(p.bag[0].term, Term::Until(until));
    wear(&cat, &mut p, NOW + DAY_MS);
    assert_eq!(
        p.equipment[0].term,
        Term::Until(until),
        "mặc lại không đếm lại"
    );
    assert_eq!(next_expiry(&p), Some(until));
    // Món vĩnh viễn không có hạn.
    let mut p = player(&cat, &[(PIRATE, Term::Forever)]);
    wear(&cat, &mut p, NOW);
    assert_eq!(p.equipment[0].term, Term::Forever);
}

#[test]
fn an_ended_costume_goes_to_the_bag_for_good() {
    let cat = Catalog::builtin();
    let mut p = player(&cat, &[(PIRATE, Term::Days(7)), (NINJA, Term::Days(1))]);
    wear(&cat, &mut p, NOW);
    p.equipment[0].plus = 5;
    let end = NOW + 7 * DAY_MS;
    let mut out = Outcome::default();
    assert!(!expire_now(&cat, &mut p, end - 1, &mut out));
    assert_eq!(items::look_of(&cat, &p, end - 1).clothing, 140700);
    assert_eq!(items::look_of(&cat, &p, end).clothing, 0);
    assert!(expire_now(&cat, &mut p, end, &mut out));
    assert!(out.bag_changed && out.equipment_changed && out.character_changed);
    assert!(p.equipment.is_empty());
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!((b.item_id, b.plus, b.term), (PIRATE, 5, Term::Ended));
    assert_eq!(
        out.notices,
        [Notice::from(InventoryNotice::CostumeStored {
            item: cat.item_name(PIRATE)
        })]
    );
    assert!(!expire_now(&cat, &mut p, end, &mut Outcome::default()));
    let ended = equip_at(&cat, &mut p, 0, end, &mut Outcome::default()).unwrap_err();
    assert_eq!(
        ended,
        GameError::from(InventoryError::CostumeEnded {
            item: cat.item_name(PIRATE)
        })
    );
}

#[test]
fn a_full_bag_keeps_the_ended_costume_on_without_effect() {
    let cat = Catalog::builtin();
    let mut p = player(&cat, &[(PIRATE, Term::Days(1))]);
    wear(&cat, &mut p, NOW);
    while items::give(&cat, &mut p, &[Grant::new(NINJA, 1)]) {}
    let mut out = Outcome::default();
    assert!(expire_now(&cat, &mut p, NOW + DAY_MS, &mut out));
    assert_eq!(p.equipment[0].term, Term::Ended);
    assert_eq!(items::look_of(&cat, &p, NOW + DAY_MS).clothing, 0);
    assert!(!out.bag_changed);
}

#[test]
fn hiding_the_costume_shows_the_armor() {
    let cat = Catalog::builtin();
    let mut p = player(&cat, &[(PIRATE, Term::Forever)]);
    wear(&cat, &mut p, NOW);
    assert_eq!(items::look_of(&cat, &p, NOW).clothing, 140700);
    let mut out = Outcome::default();
    hide(&mut p, true, &mut out).unwrap();
    assert!(out.character_changed && out.equipment_changed);
    assert_eq!(items::look_of(&cat, &p, NOW).clothing, 0);
    hide(&mut p, false, &mut out).unwrap();
    assert_eq!(items::look_of(&cat, &p, NOW).clothing, 140700);
}

#[test]
fn the_chest_gives_costumes_with_and_without_a_term() {
    let cat = Catalog::builtin();
    let chest = crate::open::def(&cat, 802).unwrap();
    assert_eq!(chest.total_weight(), 30);
    let mut p = player(&cat, &[]);
    assert!(items::give(&cat, &mut p, &[Grant::new(802, 3)]));
    let mut terms = Vec::new();
    for at in [0, 18, 29] {
        let slot = p.bag.iter().find(|b| b.item_id == 802).unwrap().slot;
        let got =
            crate::open::open(&cat, &mut p, slot, (at, 0, 0), &mut Outcome::default()).unwrap();
        assert_eq!(got.action().received[0].term, got.term);
        terms.push((got.gift, got.term));
    }
    assert_eq!(
        terms,
        [
            (PIRATE, Term::Days(7)),
            (PIRATE, Term::Days(30)),
            (801, Term::Forever)
        ]
    );
    assert_eq!(p.bag.iter().filter(|b| b.roll != 0).count(), 3);
    // Rương Thiên Diện: 50% 30 ngày, 30% 90 ngày, 20% vĩnh viễn, ba bộ ngang nhau.
    let rare = crate::open::def(&cat, 803).unwrap();
    let share = |days: u16| {
        let of = rare.gifts.iter().filter(|g| g.days == days);
        of.map(|g| u64::from(g.weight)).sum::<u64>() * 100 / rare.total_weight()
    };
    assert_eq!([30, 90, 0].map(share), [50, 30, 20]);
    for id in [799, 800, 801] {
        assert_eq!(rare.gifts.iter().filter(|g| g.item == Some(id)).count(), 3);
    }
    // `days` chỉ cho cải trang.
    let mut bad = cat.clone();
    let o = bad.opens.iter_mut().find(|o| o.item == 746).unwrap();
    o.gifts[0].days = 7;
    let mut out = Vec::new();
    crate::open::problems(&bad, &mut out);
    assert!(
        out.iter().any(|p| p.contains("không phải cải trang")),
        "{out:?}"
    );
}
