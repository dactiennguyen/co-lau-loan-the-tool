use super::*;
use crate::model::{BagItem, Character};
use crate::rng::Rng;

const EGG: u32 = 10003;

fn with_egg(_cat: &Catalog, xu_khoa: u64) -> Player {
    let mut p = Player {
        character: Character {
            level: 30,
            ..Default::default()
        },
        ..Default::default()
    };
    p.bag.push(BagItem {
        slot: 0,
        item_id: EGG,
        qty: 2,
        locked: true,
        ..Default::default()
    });
    p.character.xu_khoa = xu_khoa;
    p
}

#[test]
fn the_builtin_eggs_cost_what_the_game_charges() {
    let cat = Catalog::builtin();
    let fees: Vec<(u32, u64, Currency)> = cat
        .opens
        .iter()
        .map(|o| (o.item, o.fee, o.currency()))
        .collect();
    assert_eq!(
        fees,
        [
            (10003, 500, Currency::XuKhoa),
            (10004, 2000, Currency::XuKhoa),
            (5, 5000, Currency::Xu),
        ]
    );
}

#[test]
fn an_egg_costs_its_fee_and_gives_exactly_one_gift() {
    let cat = Catalog::builtin();
    let mut p = with_egg(&cat, 1000);
    let mut out = Outcome::default();
    // dice.0 = 0: phần quà đầu (Xu khóa 250–400), dice.1 = 77: 250 + 77.
    let got = open(&cat, &mut p, 0, (0, 77), &mut out).unwrap();
    assert_eq!(
        got,
        Opened {
            item: EGG,
            gift: 41,
            qty: 327,
            fee: 500,
            currency: Currency::XuKhoa
        }
    );
    assert_eq!(p.character.xu_khoa, 1000 - 500 + 327);
    assert_eq!(items::count(&p.bag, EGG), 1);
    assert_eq!(
        out.notices,
        [
            "Bạn vừa nhận được 327 Xu khóa",
            "Đập Trứng Gà thành công, trừ 500 Xu khóa"
        ]
    );
    // dice.0 = 634: phần thứ hai, Búa Sửa Chữa, vào túi đã khoá.
    let mut out = Outcome::default();
    let got = open(&cat, &mut p, 0, (634, 0), &mut out).unwrap();
    assert_eq!((got.gift, got.qty), (10002, 1));
    assert!(p.bag.iter().any(|b| b.item_id == 10002 && b.locked));
    assert_eq!(
        items::count(&p.bag, EGG),
        0,
        "hết trứng, Búa vào ô vừa trống"
    );
    assert_eq!(out.notices[0], "Bạn vừa nhận được 1 Búa Sửa Chữa");
}

#[test]
fn refusals_change_nothing() {
    let cat = Catalog::builtin();
    let mut p = with_egg(&cat, 499);
    let before = p.clone();
    let mut out = Outcome::default();
    assert_eq!(
        open(&cat, &mut p, 0, (0, 0), &mut out).unwrap_err(),
        "Bạn không đủ Xu khóa để đập trứng"
    );
    assert_eq!(p, before);
    assert_eq!(
        open(&cat, &mut p, 5, (0, 0), &mut out).unwrap_err(),
        NO_ITEM
    );
    // Túi 42 ô, còn 2 ô trống: thiếu chỗ.
    let mut full = with_egg(&cat, 10_000);
    for s in 1..40 {
        full.bag.push(BagItem {
            slot: s,
            item_id: 411,
            qty: 1,
            ..Default::default()
        });
    }
    assert_eq!(
        open(&cat, &mut full, 0, (0, 0), &mut out).unwrap_err(),
        NEED_ROOM
    );
    // Món không có trong [[open]].
    let mut stone = with_egg(&cat, 10_000);
    stone.bag[0].item_id = 411;
    assert_eq!(
        open(&cat, &mut stone, 0, (0, 0), &mut out).unwrap_err(),
        "Đá cấp 1 không mở được"
    );
}

#[test]
fn a_thousand_eggs_give_the_measured_mix() {
    let cat = Catalog::builtin();
    let o = def(&cat, EGG).unwrap();
    let mut rng = Rng::new(7);
    let n = 20_000;
    let (mut xu, mut hammer, mut xu_total) = (0, 0, 0u64);
    for _ in 0..n {
        let (g, qty) = pick(o, (rng.next_u64(), rng.next_u64()));
        assert!((g.min..=g.max).contains(&qty));
        match g.item {
            41 => {
                xu += 1;
                xu_total += qty as u64;
            }
            10002 => hammer += 1,
            _ => {}
        }
    }
    // Đo 1.876 lần: Xu khóa 63,4% (250–400, trung bình 326,6), Búa 16,6%.
    let xu_share = xu as f64 / n as f64;
    let hammer_share = hammer as f64 / n as f64;
    assert!((0.61..=0.66).contains(&xu_share), "{xu_share}");
    assert!((0.15..=0.18).contains(&hammer_share), "{hammer_share}");
    let mean = xu_total as f64 / xu as f64;
    assert!((315.0..=335.0).contains(&mean), "{mean}");
}
