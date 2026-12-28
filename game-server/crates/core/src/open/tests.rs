use super::*;
use crate::action::Notice;
use crate::data::EquipSlot;
use crate::history::{ActionItem, ActionKind, ActionResult, Spent};
use crate::model::{BagItem, Character, Term};
use crate::rng::Rng;

const EGG: u32 = 10003;

/// Dữ liệu dựng sẵn với bảng `[[open]]` trong code (`open::defaults`: Trứng Gà, Linh Điểu đo; trứng khác, rương suy luận
/// 04/12). `[[open]]` của world.toml giờ là bảng chủ game chọn (admin production 12/12, Trứng Gà ra Xu thay Búa…), nên
/// test cơ chế và số đo dùng bảng trong code.
fn code_tables() -> Catalog {
    let mut cat = Catalog::measured();
    cat.opens = crate::open::defaults();
    cat
}

fn with_egg(_cat: &Catalog, xu: u64) -> Player {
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
    p.character.xu = xu;
    p
}

#[test]
fn the_builtin_eggs_cost_what_the_game_charges() {
    let cat = Catalog::measured();
    let fees: Vec<(u32, u64, Currency)> = cat
        .opens
        .iter()
        .map(|o| (o.item, o.fee, o.currency()))
        .collect();
    assert_eq!(
        fees,
        [
            (10003, 500, Currency::Xu),
            (10004, 2000, Currency::Xu),
            (5, 5000, Currency::Xu),
            (6, 15000, Currency::Xu),
            (12, 35000, Currency::Xu),
            (17, 0, Currency::Xu),
            (642, 0, Currency::Xu),
            (730, 0, Currency::Xu),
            (720, 0, Currency::Xu),
            (721, 0, Currency::Xu),
            (722, 0, Currency::Xu),
            (744, 0, Currency::Xu),
            (745, 0, Currency::Xu),
            (746, 0, Currency::Xu),
            (747, 0, Currency::Xu),
            (802, 0, Currency::Xu),
            (803, 0, Currency::Xu),
            (825, 0, Currency::Xu),
            (826, 0, Currency::Xu),
            (827, 0, Currency::Xu),
            (828, 0, Currency::Xu),
            (837, 0, Currency::Xu),
            (838, 0, Currency::Xu),
            (839, 0, Currency::Xu),
            (840, 0, Currency::Xu),
            (915, 0, Currency::Xu),
            (916, 0, Currency::Xu),
            (917, 0, Currency::Xu),
            (918, 0, Currency::Xu),
        ]
    );
}

#[test]
fn an_egg_costs_its_fee_and_gives_exactly_one_gift() {
    let cat = code_tables();
    let mut p = with_egg(&cat, 1000);
    let mut out = Outcome::default();
    // dice.0 = 0: phần quà đầu (Xu 250–400), dice.1 = 77: 250 + 77.
    let got = open(&cat, &mut p, 0, (0, 77, 0), &mut out).unwrap();
    assert_eq!(
        got,
        Opened {
            item: EGG,
            gift: 40,
            qty: 327,
            fee: 500,
            currency: Currency::Xu,
            plus: 0,
            element: 0,
            quality: 0,
            slot: 0,
            unlocked: 0,
            term: Term::Forever,
        }
    );
    let log = got.action();
    assert_eq!(
        (log.kind, log.result, log.item, log.slot),
        (ActionKind::Open, ActionResult::Success, EGG, Some(0))
    );
    assert_eq!(log.spent, Spent::of(Currency::Xu, 500));
    assert_eq!(log.materials, [ActionItem::plain(EGG, 1)]);
    assert_eq!(log.received, [ActionItem::plain(40, 327)]);
    assert_eq!((log.rate, log.roll), (None, None));
    assert_eq!(p.character.xu, 1000 - 500 + 327);
    assert_eq!(items::count(&p.bag, EGG), 1);
    assert_eq!(
        out.notices,
        [
            Notice::from(OpenNotice::ReceivedMoney {
                amount: "327".into(),
                currency: Currency::Xu
            }),
            Notice::from(OpenNotice::Smashed {
                item: "Trứng Gà".into(),
                fee: "500".into(),
                currency: Currency::Xu
            })
        ]
    );
    // dice.0 = 634: phần thứ hai, Búa Sửa Chữa, vào túi đã khoá.
    let mut out = Outcome::default();
    let got = open(&cat, &mut p, 0, (634, 0, 0), &mut out).unwrap();
    assert_eq!((got.gift, got.qty), (10002, 1));
    assert!(p.bag.iter().any(|b| b.item_id == 10002 && b.locked));
    assert_eq!(
        items::count(&p.bag, EGG),
        0,
        "hết trứng, Búa vào ô vừa trống"
    );
    assert_eq!(
        out.notices[0],
        Notice::from(OpenNotice::Received {
            qty: 1,
            item: "Búa Sửa Chữa".into()
        })
    );
}

#[test]
fn refusals_change_nothing() {
    let cat = Catalog::measured();
    let mut p = with_egg(&cat, 499);
    let before = p.clone();
    let mut out = Outcome::default();
    assert_eq!(
        open(&cat, &mut p, 0, (0, 0, 0), &mut out).unwrap_err(),
        GameError::from(OpenError::LackFee {
            currency: Currency::Xu
        })
    );
    assert_eq!(p, before);
    assert_eq!(
        open(&cat, &mut p, 5, (0, 0, 0), &mut out).unwrap_err(),
        GameError::from(CommonError::SlotEmpty)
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
        open(&cat, &mut full, 0, (0, 0, 0), &mut out).unwrap_err(),
        GameError::from(OpenError::NeedRoom { slots: 3 })
    );
    // Món không có trong [[open]].
    let mut stone = with_egg(&cat, 10_000);
    stone.bag[0].item_id = 411;
    assert_eq!(
        open(&cat, &mut stone, 0, (0, 0, 0), &mut out).unwrap_err(),
        GameError::from(OpenError::NotOpenable {
            item: "Đá cấp 1".into()
        })
    );
}

#[test]
fn a_thousand_eggs_give_the_measured_mix() {
    let cat = code_tables();
    let o = def(&cat, EGG).unwrap();
    let mut rng = Rng::new(7);
    let n = 20_000;
    let (mut xu, mut hammer, mut xu_total) = (0, 0, 0u64);
    for _ in 0..n {
        let (g, qty) = pick(o, (rng.next_u64(), rng.next_u64()));
        assert!((g.min..=g.max).contains(&qty));
        match g.item.unwrap() {
            40 => {
                xu += 1;
                xu_total += qty as u64;
            }
            10002 => hammer += 1,
            _ => {}
        }
    }
    // Đo 1.876 lần: Xu 63,4% (250–400, trung bình 326,6), Búa 16,6%.
    let xu_share = xu as f64 / n as f64;
    let hammer_share = hammer as f64 / n as f64;
    assert!((0.61..=0.66).contains(&xu_share), "{xu_share}");
    assert!((0.15..=0.18).contains(&hammer_share), "{hammer_share}");
    let mean = xu_total as f64 / xu as f64;
    assert!((315.0..=335.0).contains(&mean), "{mean}");
}

fn holding(item: u32, level: u16, gender: u8, element: u8) -> Player {
    let mut p = Player {
        character: Character {
            level,
            element,
            ..Default::default()
        },
        ..Default::default()
    };
    p.character.appearance[0] = gender;
    p.bag.push(BagItem {
        slot: 0,
        item_id: item,
        qty: 1,
        ..Default::default()
    });
    p
}

/// Phần trăm theo weight của từng phần quà (mã món, min, max, %).
fn shares(cat: &Catalog, item: u32) -> Vec<(u32, u32, u32, u64)> {
    let o = def(cat, item).unwrap();
    let total = o.total_weight();
    o.gifts
        .iter()
        .map(|g| (g.item.unwrap(), g.min, g.max, g.weight as u64 * 100 / total))
        .collect()
}

#[test]
fn the_project_tables_load_as_documented() {
    let cat = Catalog::measured();
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    // Bảng suy luận 04/12 (docs/rules/open.md#bảng-suy-luận): trứng khớp các lần đo (Thần Ưng 1–2, Phượng Hoàng 2 Đá cấp 6).
    // Trứng Thần Ưng (5): chủ game chọn (admin production 12/12) Đá cấp 6 30%; bảng suy luận 62%.
    let first = |item| shares(&cat, item)[0];
    assert_eq!(first(5), (416, 1, 2, 30));
    assert_eq!(first(6), (416, 2, 5, 55));
    assert_eq!(first(12), (417, 2, 3, 55));
    for item in [5, 6, 12] {
        let total: u64 = shares(&cat, item).iter().map(|s| s.3).sum();
        assert!((97..=100).contains(&total), "trứng {item}: {total}%");
    }
    // Bình Huyết Linh (17): chủ game chọn (admin production 12/12) 1–2 bình; bảng suy luận 15–30.
    assert_eq!(
        shares(&cat, 17),
        [
            (9, 1, 2, 40),
            (10, 1, 2, 40),
            (13, 1, 1, 10),
            (14, 1, 1, 10)
        ]
    );
    assert_eq!(shares(&cat, 642), [(13, 1, 1, 50), (14, 1, 1, 50)]);
    assert_eq!(
        shares(&cat, 730),
        [(416, 1, 1, 70), (417, 1, 1, 25), (418, 1, 1, 5)]
    );
    for (item, plus, level, pools) in [
        (720, 12, 51, vec![51, 101]),
        (721, 14, 101, vec![101]),
        (722, 16, 101, vec![101]),
        (825, 17, 151, vec![151]),
        (826, 18, 151, vec![151]),
        (827, 19, 151, vec![151]),
        (828, 20, 151, vec![151]),
        (837, 14, 101, vec![101]),
        (838, 16, 101, vec![101]),
        (839, 18, 151, vec![151]),
        (840, 20, 151, vec![151]),
    ] {
        let o = def(&cat, item).unwrap();
        assert_eq!((o.fee, o.level, o.gifts.len()), (0, level, 1));
        let g = o.gifts[0].gear.as_ref().unwrap();
        assert_eq!(g.plus, plus);
        assert_eq!(g.quality, 1, "như đồ rơi");
        let mins: Vec<u16> = g.pools.iter().map(|p| p.min_level).collect();
        assert_eq!(mins, pools);
        for p in &g.pools {
            for &id in &p.items {
                let eq = cat.item(id).unwrap().equip.as_ref().unwrap();
                assert_eq!(eq.level, p.min_level, "món {id}");
            }
        }
    }
    // Rương thú cưng: chủ game chọn (admin production 12/12) mỗi rương ba thú chia đều; project đặt 11/12 cả hai ra Thú
    // cưng Slime 100%.
    assert_eq!(
        shares(&cat, 744),
        [(423, 1, 1, 33), (424, 1, 1, 33), (425, 1, 1, 33)]
    );
    assert_eq!(
        shares(&cat, 745),
        [(733, 1, 1, 33), (627, 1, 1, 33), (630, 1, 1, 33)]
    );
    // Rương cánh (project đặt 11/12): Phi Vũ chia đều Cánh Tiên / Cánh Quỷ, Thiên Dực chia đều ba cánh vẽ mới.
    assert_eq!(shares(&cat, 746), [(393, 1, 1, 50), (396, 1, 1, 50)]);
    assert_eq!(
        shares(&cat, 747).iter().map(|s| s.0).collect::<Vec<_>>(),
        [734, 735, 736]
    );
    // Hộp chọn món (project đặt 27/12): đủ thú thường, thú vẽ mới, cánh thường, cánh quý.
    let picks = |b: u32| -> Vec<u32> {
        let o = cat.opens.iter().find(|o| o.item == b).unwrap();
        assert!(o.pick, "hộp {b}");
        super::picks(o).iter().filter_map(|g| g.item).collect()
    };
    assert_eq!(picks(915), [423, 424, 425]);
    assert_eq!(picks(916), [627, 630, 733, 798, 833, 834, 835, 836]);
    assert_eq!(picks(917), [393, 396]);
    assert_eq!(picks(918), [734, 735, 736, 841, 842]);
    // Chỉ hai rương thú cưng và hai hộp chọn thú ra thú cưng.
    for o in cat
        .opens
        .iter()
        .filter(|o| ![744, 745, 915, 916].contains(&o.item))
    {
        for g in &o.gifts {
            let pet = g
                .item
                .and_then(|i| cat.item(i))
                .and_then(|i| i.equip.as_ref());
            assert!(
                !pet.is_some_and(|e| e.slot == crate::data::EquipSlot::Pet),
                "hộp {}",
                o.item
            );
        }
    }
}

#[test]
fn a_pet_chest_gives_one_locked_pet() {
    let cat = Catalog::measured();
    // Bảng chủ game chọn (admin production 12/12): 744 Slime / Chồn nhỏ / Dơi nhỏ, 745 Kim Thiềm / Linh Điểu / Thần Long,
    // phần 3334 / 3333 / 3333.
    for (chest, dice, pet, name) in [
        (744, 0, 423, "Thú cưng Slime"),
        (744, 3_334, 424, "Thú cưng Chồn nhỏ"),
        (745, 7, 733, "Thú cưng Kim Thiềm"),
        (745, 9_999, 630, "Thú cưng Thần Long"),
    ] {
        let mut p = holding(chest, 1, 0, 1);
        let mut out = Outcome::default();
        let got = open(&cat, &mut p, 0, (dice, 0, 0), &mut out).unwrap();
        assert_eq!((got.gift, got.qty, got.fee), (pet, 1, 0));
        let b = p.bag.iter().find(|b| b.item_id == pet).unwrap();
        assert_eq!((b.qty, b.locked), (1, true));
        assert_eq!(items::count(&p.bag, chest), 0);
        assert_eq!(
            out.notices[0],
            Notice::from(OpenNotice::Received {
                qty: 1,
                item: name.into()
            })
        );
    }
}

#[test]
fn a_wing_chest_gives_one_locked_wing_with_rolled_lines() {
    let cat = Catalog::measured();
    assert!(cat.gear.wing.lines > 0);
    for (chest, dice, wing) in [
        (746, 0, 393),
        (746, 1, 396),
        (747, 0, 734),
        (747, 1, 735),
        (747, 2, 736),
    ] {
        let mut p = holding(chest, 51, 0, 1);
        let mut out = Outcome::default();
        let got = open(&cat, &mut p, 0, (dice, 0, 0), &mut out).unwrap();
        assert_eq!((got.gift, got.qty, got.fee), (wing, 1, 0), "hộp {chest}");
        let b = p.bag.iter().find(|b| b.item_id == wing).unwrap();
        assert_eq!((b.qty, b.locked), (1, true));
        assert_eq!(
            crate::gear::wing_lines(&cat.gear.wing, b.item_id, b.roll, 0).len(),
            cat.gear.wing.lines as usize,
            "cánh từ hộp {chest} phải có đủ dòng"
        );
        assert_eq!(items::count(&p.bag, chest), 0);
    }
}

#[test]
fn free_chests_say_opened_and_cost_nothing() {
    let cat = Catalog::measured();
    let mut p = holding(730, 1, 0, 1);
    p.character.xu = 7;
    let mut out = Outcome::default();
    // dice.0 = 99: phần cuối (Đá cấp 8, weight 70 + 25 + 5).
    let got = open(&cat, &mut p, 0, (99, 0, 0), &mut out).unwrap();
    assert_eq!((got.gift, got.qty, got.fee), (418, 1, 0));
    assert_eq!(p.character.xu, 7);
    assert_eq!(
        out.notices,
        [
            Notice::from(OpenNotice::Received {
                qty: 1,
                item: "Đá cấp 8".into()
            }),
            Notice::from(OpenNotice::Opened {
                item: "Rương Đá Nâng Cấp".into()
            })
        ]
    );
    assert!(p.bag.iter().any(|b| b.item_id == 418 && b.locked));
    assert_eq!(items::count(&p.bag, 730), 0);
}

#[test]
fn a_chest_gives_gear_by_level_gender_and_element() {
    let cat = Catalog::measured();
    let g = def(&cat, 720).unwrap().gifts[0].gear.as_ref().unwrap();
    let female = |id: u32| cat.item(id).unwrap().equip.as_ref().unwrap().gender == Some(1);
    let male = |id: u32| cat.item(id).unwrap().equip.as_ref().unwrap().gender == Some(0);
    for d in 0..200u64 {
        let a = pick_gear(&cat, g, 60, 0, |_| true, d).unwrap();
        let eq = cat.item(a).unwrap().equip.as_ref().unwrap();
        assert_eq!(eq.level, 51);
        assert!(!female(a), "nam không nhận đồ nữ: {a}");
        let b = pick_gear(&cat, g, 100, 1, |_| true, d).unwrap();
        assert!(!male(b), "nữ không nhận đồ nam: {b}");
        let c = pick_gear(&cat, g, 101, 1, |_| true, d).unwrap();
        assert_eq!(cat.item(c).unwrap().equip.as_ref().unwrap().level, 101);
    }
    assert_eq!(
        pick_gear(&cat, g, 50, 0, |_| true, 0),
        None,
        "thấp hơn mọi bảng"
    );
    // Đủ mọi món đúng giới tính của bảng (bốc đều theo dice).
    let pool = g.pool(51).unwrap();
    let want: Vec<u32> = pool
        .items
        .iter()
        .copied()
        .filter(|&i| fits_gender(&cat, i, 1))
        .collect();
    let got: std::collections::BTreeSet<u32> = (0..want.len() as u64)
        .map(|d| pick_gear(&cat, g, 51, 1, |_| true, d).unwrap())
        .collect();
    assert_eq!(got.len(), want.len());

    // Mở thật: Thủy (4), nữ, cấp 120: một món cấp 101 +12, hệ Thủy, Hiếm, đã khoá.
    let mut p = holding(720, 120, 1, 4);
    let mut out = Outcome::default();
    let got = open(&cat, &mut p, 0, (0, 3, 12345), &mut out).unwrap();
    assert_eq!(
        (got.item, got.qty, got.fee, got.plus, got.element),
        (720, 1, 0, 12, 4)
    );
    let b = *p.bag.iter().find(|b| b.item_id == got.gift).unwrap();
    assert_eq!(
        cat.item(b.item_id).unwrap().equip.as_ref().unwrap().level,
        101
    );
    assert_eq!(
        (b.plus, b.element, b.quality, b.locked, b.qty),
        (12, 4, 1, true, 1)
    );
    assert_eq!(b.durability, cat.max_durability(b.item_id));
    assert_eq!(b.roll, 12345, "đồ bốc chỉ số như đồ rơi");
    assert_eq!(
        out.notices,
        [
            Notice::from(OpenNotice::ReceivedGearPlus {
                item: cat.item_name(b.item_id),
                plus: 12
            }),
            Notice::from(OpenNotice::Opened {
                item: "Lam Thiết Bảo Rương".into()
            }),
        ]
    );
    // Xích Long: +16, đồ cấp 101.
    let mut p = holding(722, 101, 0, 2);
    let got = open(&cat, &mut p, 0, (0, 7, 1), &mut Outcome::default()).unwrap();
    assert_eq!((got.plus, got.element), (16, 2));
    assert_eq!(
        cat.item(got.gift).unwrap().equip.as_ref().unwrap().level,
        101
    );
}

#[test]
fn a_151_chest_gives_every_piece_its_plus() {
    let cat = Catalog::measured();
    let weapon = |id: u32| cat.item(id).unwrap().equip.as_ref().unwrap().slot == EquipSlot::Weapon;
    for (item, plus) in [(825, 17), (826, 18), (827, 19), (828, 20)] {
        let g = def(&cat, item).unwrap().gifts[0].gear.as_ref().unwrap();
        // Đủ 6 vũ khí và 48 món 6 bộ, không nhẫn Luyện Ngục.
        assert_eq!(g.pools[0].items.len(), 54);
        assert!(!g.pools[0].items.iter().any(|i| [748, 749].contains(i)));
        for gender in [0, 1] {
            let ids: Vec<u32> = (0..54u64)
                .map(|d| pick_gear(&cat, g, 151, gender, |_| true, d).unwrap())
                .collect();
            let w = ids.iter().position(|&i| weapon(i)).unwrap() as u64;
            let a = ids.iter().position(|&i| !weapon(i)).unwrap() as u64;
            for (d, want) in [(w, plus), (a, plus)] {
                // Hỏa (1), cấp 151.
                let mut p = holding(item, 151, gender, 1);
                let mut out = Outcome::default();
                let got = open(&cat, &mut p, 0, (0, d, 7), &mut out).unwrap();
                assert_eq!(
                    (got.plus, got.element),
                    (want, 1),
                    "hộp {item} món {}",
                    got.gift
                );
                let b = p.bag.iter().find(|b| b.item_id == got.gift).unwrap();
                assert_eq!((b.plus, b.element, b.locked), (want, 1, true));
                assert_eq!(
                    out.notices[0],
                    Notice::from(OpenNotice::ReceivedGearPlus {
                        item: cat.item_name(got.gift),
                        plus: want
                    })
                );
            }
        }
    }
}

#[test]
fn gear_plus_up_to_16_is_kept_whatever_the_item_level() {
    let cat = Catalog::measured();
    let g = |plus| GearGift {
        plus,
        quality: 1,
        pools: vec![],
    };
    // Nón cấp 51 (60): trần Pháp sư +12, nhưng quà +16 vẫn ra +16 như trước; quà +20 thì món dưới cấp 151 ra +16.
    assert_eq!(g(16).plus_of(&cat, 60), 16);
    assert_eq!(g(20).plus_of(&cat, 60), 16);
    assert_eq!(g(20).plus_of(&cat, 742), 20);
    assert_eq!(g(18).plus_of(&cat, 742), 18);
    assert_eq!(g(20).plus_of(&cat, 752), 20);
}

#[test]
fn chests_refuse_below_their_level() {
    let cat = Catalog::measured();
    for (item, level, need, name) in [
        (720, 50, 51, "Lam Thiết Bảo Rương"),
        (721, 100, 101, "Tử Kim Bảo Rương"),
        (722, 100, 101, "Xích Long Bảo Rương"),
        (825, 150, 151, "Ngân Phượng Bảo Rương"),
        (828, 150, 151, "Thiên Long Bảo Rương"),
    ] {
        let mut p = holding(item, level, 0, 1);
        let before = p.clone();
        let err = open(&cat, &mut p, 0, (0, 0, 0), &mut Outcome::default()).unwrap_err();
        assert_eq!(
            err,
            GameError::from(OpenError::LevelToOpen {
                level: need,
                item: name.into()
            })
        );
        assert_eq!(p, before, "không mất gì");
        let mut p = holding(item, level + 1, 0, 1);
        assert!(open(&cat, &mut p, 0, (0, 0, 0), &mut Outcome::default()).is_ok());
    }
}

#[test]
fn use_on_an_openable_item_opens_it() {
    let cat = Catalog::measured();
    assert!(on_use(&cat, &holding(17, 1, 0, 1), 0));
    assert!(on_use(&cat, &holding(EGG, 1, 0, 1), 0));
    assert!(
        !on_use(&cat, &holding(411, 1, 0, 1), 0),
        "không có trong [[open]]"
    );
    assert!(!on_use(&cat, &holding(17, 1, 0, 1), 3), "ô trống");
}

fn gear_open(gift: &str) -> Vec<String> {
    let text =
        format!("[[open]]\nitem = 720\nfee = 0\ncurrency = 0\nlevel = 51\ngifts = [{gift}]\n");
    #[derive(serde::Deserialize)]
    struct W {
        open: Vec<OpenDef>,
    }
    let w: W = toml::from_str(&text).unwrap();
    let mut cat = Catalog::measured();
    cat.opens = w.open;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    out
}

#[test]
fn startup_checks_the_gear_gift() {
    let ok =
        "{ weight = 1, gear = { plus = 12, pools = [{ min_level = 51, items = [60, 111] }] } }";
    assert_eq!(gear_open(ok), Vec::<String>::new());
    // Quá +16 được khi bảng có trang bị cấp 151 (món khác ra +16).
    let high = "{ weight = 1, gear = { plus = 20, pools = [{ min_level = 51, items = [60, 111] }, { min_level = 151, items = [742, 750, 751] }] } }";
    assert_eq!(gear_open(high), Vec::<String>::new());
    for (bad, says) in [
        ("{ weight = 1, gear = { plus = 17, pools = [{ min_level = 51, items = [60, 111] }] } }", "plus 17: không món nào"),
        ("{ weight = 1, gear = { plus = 21, pools = [{ min_level = 51, items = [60, 111] }] } }", "ngoài 0..=20"),
        ("{ weight = 1, gear = { plus = 1, quality = 4, pools = [{ min_level = 51, items = [60, 111] }] } }", "quality 4"),
        ("{ weight = 1, gear = { plus = 1, pools = [] } }", "1–20 bảng"),
        ("{ weight = 1, gear = { plus = 1, pools = [{ min_level = 51, items = [] }] } }", "1–200 món"),
        ("{ weight = 1, gear = { plus = 1, pools = [{ min_level = 51, items = [60, 111, 9] }] } }", "món 9 không có hay không phải trang bị"),
        ("{ weight = 1, gear = { plus = 1, pools = [{ min_level = 51, items = [60, 111, 393] }] } }", "thú cưng, cánh hay cải trang"),
        ("{ weight = 1, gear = { plus = 1, pools = [{ min_level = 51, items = [60, 111, 84] }] } }", "cấp mặc 101"),
        ("{ weight = 1, gear = { plus = 1, pools = [{ min_level = 51, items = [60] }] } }", "giới tính 1"),
        ("{ weight = 1, gear = { plus = 1, pools = [{ min_level = 101, items = [84, 138] }, { min_level = 51, items = [60, 111] }] } }", "tăng dần"),
        ("{ weight = 1, gear = { plus = 1, pools = [{ min_level = 101, items = [84, 138] }] } }", "bảng gear đầu"),
        ("{ weight = 1, item = 9, gear = { plus = 1, pools = [{ min_level = 51, items = [60, 111] }] } }", "đúng một trong item, gear"),
        ("{ weight = 1 }", "đúng một trong item, gear"),
        ("{ weight = 1, max = 2, gear = { plus = 1, pools = [{ min_level = 51, items = [60, 111] }] } }", "luôn 1 món"),
    ] {
        let got = gear_open(bad);
        assert!(got.iter().any(|p| p.contains(says)), "{bad}: {got:?}");
    }
}

/// `data/world.toml` mà bỏ hết các bảng `[[open]]` (và bảng con `[open.…]`, `[[open.…]]`).
fn without_open(text: &str) -> String {
    let mut skip = false;
    let mut out = String::new();
    for line in text.lines() {
        if line.starts_with('[') {
            skip = line.starts_with("[[open") || line.starts_with("[open");
        }
        if !skip {
            out.push_str(line);
            out.push('\n');
        }
    }
    out
}

/// Bảng trong code (`open::defaults`) và `[[open]]` của `data/world.toml` cùng các hộp, cùng thứ tự; khác ở các hộp chủ game
/// chỉnh (admin production 12/12): Trứng Gà, Trứng Linh Điểu, Trứng Thần Ưng, Bình Huyết Linh, hai rương thú cưng. Bộ cùng
/// hệ của world.toml cũng là số chủ game chọn (2/4/6 món +2/4/6%, chỉ Sử Thi); trong code 4 món +8%, 6 món +4%.
#[test]
fn the_builtin_world_uses_the_code_tables() {
    let cat = Catalog::measured();
    let code = crate::open::defaults();
    let ids = |v: &[OpenDef]| v.iter().map(|o| o.item).collect::<Vec<_>>();
    assert_eq!(ids(&cat.opens), ids(&code));
    let changed: Vec<u32> = cat
        .opens
        .iter()
        .zip(&code)
        .filter(|(a, b)| a != b)
        .map(|(a, _)| a.item)
        .collect();
    assert_eq!(changed, [10003, 10004, 5, 17, 744, 745]);
    let sets: Vec<(u8, u32, u32, u8)> = cat
        .gear
        .sets
        .iter()
        .map(|t| (t.need, t.attack_percent, t.hp_percent, t.min_quality))
        .collect();
    assert_eq!(sets, [(2, 2, 2, 3), (4, 4, 4, 3), (6, 6, 6, 3)]);
    assert_ne!(cat.gear.sets, crate::gear::GearRules::default().sets);
}

/// Không khai `[[open]]`: server dùng bảng trong code; khai `open = []`: không món nào đập được.
#[test]
fn a_world_without_open_tables_falls_back_to_the_code_tables() {
    let bare = without_open(crate::data::BUILTIN);
    assert!(!bare.lines().any(|l| l.starts_with("[[open")));
    let cat = Catalog::parse(&bare).unwrap();
    assert_eq!(cat.opens, crate::open::defaults());
    let none = Catalog::parse(&format!("open = []\n{bare}")).unwrap();
    assert!(none.opens.is_empty());
    // Dữ liệu thiếu món: bỏ bảng không dùng được, không báo lỗi.
    let sample = Catalog::sample();
    assert!(sample.problems().is_empty());
    assert!(sample.opens.iter().all(|o| sample.item(o.item).is_some()));
}

/// Túi có `eggs` Trứng Gà ở ô 0 (thêm `more` ở ô 41) và `fill` ô Đá cấp 1 từ ô 1.
fn eggs_bag(eggs: u16, more: u16, fill: u8, xu: u64) -> Player {
    let cat = Catalog::measured();
    let mut p = with_egg(&cat, xu);
    p.bag[0].qty = eggs;
    for s in 1..=fill {
        p.bag.push(BagItem {
            slot: s,
            item_id: 411,
            qty: 1,
            ..Default::default()
        });
    }
    if more > 0 {
        p.bag.push(BagItem {
            slot: 41,
            item_id: EGG,
            qty: more,
            ..Default::default()
        });
    }
    p
}

#[test]
fn opening_many_rolls_each_egg_and_sums_the_gifts() {
    let cat = code_tables();
    // 2 quả ở ô 0, 2 quả ở ô 41: hết ô 0 thì lấy tiếp ô 41.
    let mut p = eggs_bag(2, 2, 0, 2_000);
    let mut out = Outcome::default();
    // Xu 250 + 77, Búa, Xu 250 + 3, Búa.
    let dice = [(0, 77, 0), (634, 0, 0), (0, 3, 0), (700, 0, 0)];
    let b = open_many(&cat, &mut p, 0, &dice, &mut out).unwrap();
    assert_eq!((b.item, b.asked, b.opened.len()), (EGG, 4, 4));
    assert_eq!(b.spent(), 2_000);
    assert_eq!(items::count(&p.bag, EGG), 0);
    // Trả hết 2.000 Xu, nhận lại 327 + 253.
    assert_eq!(p.character.xu, 327 + 253);
    assert_eq!(items::count(&p.bag, 10002), 2);
    assert_eq!(
        b.gifts(),
        [
            GiftSum {
                gift: 40,
                qty: 580,
                plus: 0,
                quality: 0,
                term: Term::Forever,
            },
            GiftSum {
                gift: 10002,
                qty: 2,
                plus: 0,
                quality: 0,
                term: Term::Forever,
            },
        ]
    );
    assert_eq!(
        out.notices,
        [
            Notice::from(OpenNotice::ReceivedMany {
                list: vec![
                    OpenRow::Money {
                        amount: "580".into(),
                        currency: Currency::Xu
                    },
                    OpenRow::Item {
                        qty: "2".into(),
                        item: "Búa Sửa Chữa".into()
                    },
                ]
                .into()
            }),
            Notice::from(OpenNotice::SmashedMany {
                count: 4,
                item: "Trứng Gà".into(),
                fee: "2.000".into(),
                currency: Currency::Xu
            }),
        ]
    );
    assert!(out.bag_changed && out.character_changed);
    let log = b.action();
    assert_eq!(
        (log.kind, log.item, log.slot),
        (ActionKind::Open, EGG, Some(0))
    );
    assert_eq!(log.spent, Spent::of(Currency::Xu, 2_000));
    assert_eq!(log.materials, [ActionItem::plain(EGG, 4)]);
    assert_eq!(
        log.received,
        [ActionItem::plain(40, 580), ActionItem::plain(10002, 2)]
    );
}

#[test]
fn opening_many_needs_the_whole_fee_first() {
    let cat = Catalog::measured();
    let mut p = eggs_bag(3, 0, 0, 1_499);
    let before = p.clone();
    let mut out = Outcome::default();
    assert_eq!(
        open_many(&cat, &mut p, 0, &[(0, 0, 0); 3], &mut out).unwrap_err(),
        GameError::from(OpenError::LackFee {
            currency: Currency::Xu
        })
    );
    assert_eq!(p, before);
    assert!(out.notices.is_empty());
}

#[test]
fn a_full_bag_stops_opening_many_and_keeps_the_rest() {
    let cat = code_tables();
    // 42 ô: trứng + 38 ô đá, còn 3 ô trống. Quả đầu ra Búa vào ô mới, còn 2 ô: quả thứ hai thiếu chỗ.
    let mut p = eggs_bag(5, 0, 38, 10_000);
    let mut out = Outcome::default();
    let b = open_many(&cat, &mut p, 0, &[(634, 0, 0); 5], &mut out).unwrap();
    assert_eq!((b.asked, b.opened.len()), (5, 1));
    assert_eq!(items::count(&p.bag, EGG), 4, "trứng chưa mở còn nguyên");
    assert_eq!(p.character.xu, 10_000 - 500, "chỉ trừ phí quả đã mở");
    assert_eq!(
        out.notices,
        [
            Notice::from(OpenNotice::ReceivedMany {
                list: vec![OpenRow::Item {
                    qty: "1".into(),
                    item: "Búa Sửa Chữa".into()
                }]
                .into()
            }),
            Notice::from(OpenNotice::SmashedMany {
                count: 1,
                item: "Trứng Gà".into(),
                fee: "500".into(),
                currency: Currency::Xu
            }),
            Notice::from(OpenNotice::Stopped {
                reason: Box::new(OpenError::NeedRoom { slots: 3 }.into()),
                after: 1,
                asked: 5
            }),
        ]
    );
    // Quả đầu đã không mở được: từ chối như mở một quả, không đổi gì.
    let before = p.clone();
    let mut out = Outcome::default();
    assert_eq!(
        open_many(&cat, &mut p, 0, &[(634, 0, 0); 3], &mut out).unwrap_err(),
        GameError::from(OpenError::NeedRoom { slots: 3 })
    );
    assert_eq!(p, before);
}

#[test]
fn opening_many_stops_at_the_eggs_in_the_bag_and_the_cap() {
    let cat = Catalog::measured();
    // Xin 10, chỉ có 3 quả: mở 3, không báo dừng.
    let mut p = eggs_bag(3, 0, 0, 10_000);
    let mut out = Outcome::default();
    let b = open_many(&cat, &mut p, 0, &[(0, 0, 0); 10], &mut out).unwrap();
    assert_eq!((b.asked, b.opened.len()), (10, 3));
    assert_eq!(out.notices.len(), 2);
    // Xin quá MAX_BATCH: mở MAX_BATCH.
    let mut p = eggs_bag(500, 0, 0, 1_000_000);
    let mut out = Outcome::default();
    let b = open_many(&cat, &mut p, 0, &[(0, 0, 0); 150], &mut out).unwrap();
    assert_eq!((b.asked, b.opened.len()), (MAX_BATCH, MAX_BATCH as usize));
    assert_eq!(items::count(&p.bag, EGG), 500 - MAX_BATCH as u32);
}

#[test]
fn free_chests_open_many_with_the_open_line() {
    let cat = Catalog::measured();
    let mut p = holding(730, 30, 0, 1);
    p.bag[0].qty = 3;
    let mut out = Outcome::default();
    // Rương Đá Nâng Cấp: mỗi rương một phần quà, không phí.
    let b = open_many(&cat, &mut p, 0, &[(0, 0, 0); 3], &mut out).unwrap();
    assert_eq!((b.opened.len(), b.spent()), (3, 0));
    assert_eq!(
        out.notices[1],
        Notice::from(OpenNotice::OpenedMany {
            count: 3,
            item: cat.item_name(730)
        })
    );
}

/// Trứng Gà (bảng trong code) với quà thứ hai (Búa Sửa Chữa) đổi thành `count` cái và tỉ lệ khoá `lock_rate`.
fn egg_with_lock(lock_rate: Option<u16>, count: u32) -> Catalog {
    let mut cat = code_tables();
    let o = cat.opens.iter_mut().find(|o| o.item == EGG).unwrap();
    o.gifts[1].min = count;
    o.gifts[1].max = count;
    o.gifts[1].lock_rate = lock_rate;
    cat
}

/// Búa Sửa Chữa (khoá, không khoá) trong túi.
fn hammers(p: &Player) -> (u32, u32) {
    let n = |locked: bool| {
        p.bag
            .iter()
            .filter(|b| b.item_id == 10002 && b.locked == locked)
            .map(|b| b.qty as u32)
            .sum()
    };
    (n(true), n(false))
}

#[test]
fn a_gift_lock_rate_decides_whether_it_comes_locked() {
    // dice.0 = 634: quà thứ hai (Búa). Không đặt: luôn khoá như trước; 0: không khoá; 10 000: khoá.
    for (rate, want) in [(None, (5, 0)), (Some(0), (0, 5)), (Some(10_000), (5, 0))] {
        let cat = egg_with_lock(rate, 5);
        let mut p = with_egg(&cat, 1000);
        let got = open(&cat, &mut p, 0, (634, 0, 9), &mut Outcome::default()).unwrap();
        assert_eq!(hammers(&p), want, "{rate:?}");
        assert_eq!(got.unlocked, want.1);
        let log: Vec<(u32, bool)> = got
            .action()
            .received
            .iter()
            .map(|r| (r.qty, r.locked))
            .collect();
        let expect: Vec<(u32, bool)> = [(want.0, true), (want.1, false)]
            .into_iter()
            .filter(|x| x.0 > 0)
            .collect();
        assert_eq!(log, expect, "lịch sử ghi đúng khoá");
    }
}

#[test]
fn a_middle_lock_rate_rolls_each_gift_and_splits_the_stack() {
    // 30% khoá, 500 Búa một lần: mỗi cái bốc riêng nên ra hai chồng, khoảng 150 cái khoá; cùng hạt thì cùng kết quả.
    let cat = egg_with_lock(Some(3_000), 500);
    let run = |seed: u64| {
        let mut p = with_egg(&cat, 1000);
        let got = open(&cat, &mut p, 0, (634, 0, seed), &mut Outcome::default()).unwrap();
        (hammers(&p), got.unlocked)
    };
    let ((locked, free), unlocked) = run(42);
    assert_eq!(locked + free, 500);
    assert_eq!(unlocked, free);
    assert!((110..=190).contains(&locked), "{locked}");
    assert_eq!(run(42), ((locked, free), unlocked));
}

#[test]
fn a_gear_gift_may_come_unlocked() {
    let mut cat = Catalog::measured();
    cat.opens.iter_mut().find(|o| o.item == 720).unwrap().gifts[0].lock_rate = Some(0);
    let mut p = holding(720, 60, 0, 1);
    let got = open(&cat, &mut p, 0, (0, 0, 5), &mut Outcome::default()).unwrap();
    let b = p.bag.iter().find(|b| b.item_id == got.gift).unwrap();
    assert!(!b.locked);
    assert_eq!(got.unlocked, 1);
}

#[test]
fn startup_checks_the_gift_lock_rate() {
    let gear = "gear = { plus = 12, pools = [{ min_level = 51, items = [60, 111] }] }";
    assert_eq!(
        gear_open(&format!("{{ weight = 1, lock_rate = 2500, {gear} }}")),
        Vec::<String>::new()
    );
    let over = gear_open(&format!("{{ weight = 1, lock_rate = 10001, {gear} }}"));
    assert!(
        over.iter().any(|p| p.contains("lock_rate 0–10000")),
        "{over:?}"
    );
    let money = gear_open("{ weight = 1, item = 40, min = 1, max = 2, lock_rate = 0 }");
    assert!(money.iter().any(|p| p.contains("là tiền")), "{money:?}");
}

#[test]
fn opening_many_logs_locked_and_unlocked_gifts_apart() {
    // Hai trứng, Búa 30% khoá, 500 cái mỗi lần: dòng lịch sử gộp tách phần khoá và phần không khoá đúng như túi.
    let cat = egg_with_lock(Some(3_000), 500);
    let mut p = with_egg(&cat, 1000);
    let b = open_many(
        &cat,
        &mut p,
        0,
        &[(634, 0, 1), (634, 0, 2)],
        &mut Outcome::default(),
    )
    .unwrap();
    assert_eq!(b.opened.len(), 2);
    let (locked, free) = hammers(&p);
    let log: Vec<(u32, u32, bool)> = b
        .action()
        .received
        .iter()
        .map(|r| (r.item, r.qty, r.locked))
        .collect();
    assert_eq!(log, [(10002, locked, true), (10002, free, false)]);
}

const CHOOSERS: [(u32, u8, u16); 4] = [
    (837, 14, 101),
    (838, 16, 101),
    (839, 18, 151),
    (840, 20, 151),
];

/// Các loại trong hộp, theo `EquipSlot::ALL`.
const KINDS: [EquipSlot; 6] = [
    EquipSlot::Weapon,
    EquipSlot::Armor,
    EquipSlot::Hat,
    EquipSlot::Shoes,
    EquipSlot::Ring,
    EquipSlot::Necklace,
];

#[test]
fn a_chooser_gives_a_random_piece_of_the_chosen_kind() {
    let cat = Catalog::measured();
    for (item, plus, level) in CHOOSERS {
        let boxed = cat.opens.iter().find(|o| o.item == item).unwrap();
        assert_eq!(kinds(&cat, boxed), KINDS);
        // Form gọn của trang quản trị đổi cấp đồ, bật loại bằng mọi trang bị thường của cấp (`setSimple`): như bảng mặc định.
        let mut listed = boxed.gifts[0].gear.as_ref().unwrap().pools[0].items.clone();
        listed.sort_unstable();
        assert_eq!(listed, crate::ground::gear_of_level(&cat, level));
        for (gender, kind) in [0, 1].into_iter().flat_map(|g| KINDS.map(|k| (g, k))) {
            let mut seen = std::collections::BTreeSet::new();
            for d in 0..60 {
                let mut p = holding(item, level, gender, 4);
                let mut out = Outcome::default();
                let dice = (0, d, 7919 * (d + 1));
                let got = choose(&cat, &mut p, 0, item, kind, dice, &mut out).unwrap();
                assert_eq!((got.item, got.plus, got.unlocked), (item, plus, 0));
                assert_eq!(items::count(&p.bag, item), 0, "mất đúng hộp");
                let b = p.bag.iter().find(|b| b.item_id == got.gift).unwrap();
                assert_eq!(
                    (b.plus, b.element, b.quality, b.locked, b.qty),
                    (plus, 4, 1, true, 1)
                );
                let eq = cat.item(got.gift).unwrap().equip.as_ref().unwrap();
                assert_eq!(eq.slot, kind);
                assert!(fits_gender(&cat, got.gift, gender));
                assert_eq!(
                    out.notices,
                    [
                        Notice::from(OpenNotice::ReceivedGearPlus {
                            item: cat.item_name(got.gift),
                            plus
                        }),
                        Notice::from(OpenNotice::Opened {
                            item: cat.item_name(item)
                        }),
                    ]
                );
                seen.insert(got.gift);
            }
            let want = if level == 151 || kind == EquipSlot::Weapon {
                6
            } else {
                4
            };
            assert_eq!(seen.len(), want, "hộp {item} giới tính {gender} {kind:?}");
        }
    }
}

/// Mã lặp trong bảng là nhiều phần hơn, tính trong loại đã chọn.
#[test]
fn a_piece_listed_twice_comes_twice_as_often_within_its_kind() {
    let mut cat = Catalog::measured();
    let boxed = cat.opens.iter_mut().find(|o| o.item == 837).unwrap();
    let pool = &mut boxed.gifts[0].gear.as_mut().unwrap().pools[0].items;
    *pool = vec![183, 84, 87, 84, 138];
    let got: Vec<u32> = (0..3)
        .map(|d| {
            let mut p = holding(837, 101, 0, 2);
            let out = &mut Outcome::default();
            choose(&cat, &mut p, 0, 837, EquipSlot::Hat, (0, d, 1), out)
                .unwrap()
                .gift
        })
        .collect();
    assert_eq!(got, [84, 87, 84]);
    let boxed = cat.opens.iter().find(|o| o.item == 837).unwrap();
    assert_eq!(kinds(&cat, boxed), [EquipSlot::Armor, EquipSlot::Hat]);
    let chest = cat.opens.iter().find(|o| o.item == 721).unwrap();
    assert!(kinds(&cat, chest).is_empty(), "rương thường không có menu");
}

#[test]
fn a_chooser_refuses_without_losing_anything() {
    let cat = Catalog::measured();
    let refused = |p: &Player, slot, boxed, kind| {
        let mut after = p.clone();
        let e = choose(
            &cat,
            &mut after,
            slot,
            boxed,
            kind,
            (1, 2, 3),
            &mut Outcome::default(),
        )
        .unwrap_err();
        assert_eq!(&after, p, "không mất gì");
        e
    };
    let man = holding(837, 101, 0, 1);
    let not_offered = GameError::from(OpenError::NotOffered);
    assert_eq!(refused(&man, 0, 837, EquipSlot::Wing), not_offered);
    assert_eq!(refused(&man, 0, 837, EquipSlot::Pet), not_offered);
    assert_eq!(
        refused(&man, 0, 840, EquipSlot::Armor),
        GameError::from(CommonError::SlotEmpty),
        "ô đã thành hộp khác"
    );
    assert_eq!(
        refused(&man, 9, 837, EquipSlot::Armor),
        GameError::from(CommonError::SlotEmpty)
    );
    let low = OpenError::LevelToOpen {
        level: 101,
        item: "Hộp Như Ý +14".into(),
    };
    let young = holding(837, 100, 0, 1);
    assert_eq!(
        refused(&young, 0, 837, EquipSlot::Armor),
        GameError::from(low)
    );
    // Rương thường không phải hộp chọn loại đồ.
    let chest = holding(721, 101, 0, 1);
    let closed: GameError = OpenError::NotOpenable {
        item: "Tử Kim Bảo Rương".into(),
    }
    .into();
    assert_eq!(refused(&chest, 0, 721, EquipSlot::Armor), closed);
    // Túi còn dưới 3 ô trống.
    let mut full = holding(837, 101, 0, 1);
    let cap = items::capacity(&full.character);
    let taken: Vec<u8> = full.bag.iter().map(|b| b.slot).collect();
    full.bag.extend(
        (0..cap as u8 - 2)
            .filter(|s| !taken.contains(s))
            .map(|slot| BagItem {
                slot,
                item_id: 411,
                qty: 1,
                ..Default::default()
            }),
    );
    assert_eq!(
        refused(&full, 0, 837, EquipSlot::Armor),
        GameError::from(OpenError::NeedRoom { slots: 3 })
    );
}

/// Client cũ gửi OpenItem, Sử dụng hay mở nhiều: báo cập nhật, không bốc ngẫu nhiên, không mất hộp.
#[test]
fn an_old_client_cannot_open_a_chooser_at_random() {
    let cat = Catalog::measured();
    let need = GameError::from(OpenError::ChooseNeedsUpdate {
        item: "Hộp Như Ý +20".into(),
    });
    let p = holding(840, 151, 0, 1);
    let mut q = p.clone();
    let out = &mut Outcome::default();
    assert_eq!(open(&cat, &mut q, 0, (1, 2, 3), out).unwrap_err(), need);
    assert_eq!(
        open_many(&cat, &mut q, 0, &[(1, 2, 3); 5], out).unwrap_err(),
        need
    );
    assert_eq!(q, p);
}

#[test]
fn a_chooser_table_has_exactly_one_gear_gift() {
    let mut cat = Catalog::measured();
    let at = cat.opens.iter().position(|o| o.item == 837).unwrap();
    let good = cat.opens[at].clone();
    let problems = |cat: &Catalog| {
        let mut out = Vec::new();
        super::problems(cat, &mut out);
        out
    };
    assert!(problems(&cat).is_empty());
    let want = ["open 837: hộp chọn loại đồ cần đúng một phần quà gear"];
    cat.opens[at].gifts.push(good.gifts[0].clone());
    assert_eq!(problems(&cat), want);
    cat.opens[at].gifts = vec![OpenGift::item(1, 40, 5, 5)];
    assert_eq!(problems(&cat), want);
    // Bảng cũ không có `choose` vẫn đọc được, và bảng thường viết ra không có khoá mới.
    let json = serde_json::to_value(&cat.opens[0]).unwrap();
    assert!(json.get("choose").is_none());
    assert!(!serde_json::from_value::<OpenDef>(json).unwrap().choose);
}

/// Hộp chọn món: nhận đúng con đã chọn, khoá như mọi quà, mất hộp; món không có trong hộp hay ô là hộp khác thì không mất gì.
#[test]
fn a_picker_gives_exactly_the_chosen_item() {
    let cat = Catalog::measured();
    let p = holding(916, 1, 0, 1);
    let mut q = p.clone();
    let out = &mut Outcome::default();
    assert_eq!(
        pick_item(&cat, &mut q, 0, 916, 423, (1, 2, 3), out).unwrap_err(),
        GameError::from(OpenError::NotPickable)
    );
    assert_eq!(
        pick_item(&cat, &mut q, 0, 915, 423, (1, 2, 3), out).unwrap_err(),
        GameError::from(CommonError::SlotEmpty)
    );
    // Admin vừa tắt chọn món lúc cửa sổ đang mở: mở lại, không mất gì.
    let mut plain = cat.clone();
    let at = plain.opens.iter().position(|o| o.item == 916).unwrap();
    plain.opens[at].pick = false;
    assert_eq!(
        pick_item(&plain, &mut q, 0, 916, 834, (1, 2, 3), out).unwrap_err(),
        GameError::from(OpenError::NotPickable)
    );
    assert_eq!(q, p);
    let got = pick_item(&cat, &mut q, 0, 916, 834, (1, 2, 3), out).unwrap();
    assert_eq!((got.item, got.gift, got.qty, got.fee), (916, 834, 1, 0));
    assert!(q.bag.iter().all(|b| b.item_id != 916));
    assert!(q.bag.iter().any(|b| b.item_id == 834 && b.locked));
}

/// Client cũ gửi OpenItem hay mở nhiều trên hộp chọn món: báo cập nhật, không bốc ngẫu nhiên, không mất hộp.
#[test]
fn an_old_client_cannot_open_a_picker_at_random() {
    let cat = Catalog::measured();
    let need = GameError::from(OpenError::PickNeedsUpdate {
        item: "Hộp Như Ý Phi Vũ".into(),
    });
    let p = holding(917, 1, 0, 1);
    let mut q = p.clone();
    let out = &mut Outcome::default();
    assert_eq!(open(&cat, &mut q, 0, (1, 2, 3), out).unwrap_err(), need);
    assert_eq!(
        open_many(&cat, &mut q, 0, &[(1, 2, 3); 5], out).unwrap_err(),
        need
    );
    assert_eq!(q, p);
}

#[test]
fn a_picker_table_holds_distinct_items_only() {
    let mut cat = Catalog::measured();
    let at = cat.opens.iter().position(|o| o.item == 915).unwrap();
    let good = cat.opens[at].clone();
    assert_eq!(picks(&good).len(), 3);
    let problems = |cat: &Catalog| {
        let mut out = Vec::new();
        super::problems(cat, &mut out);
        out
    };
    assert!(problems(&cat).is_empty());
    cat.opens[at].gifts.push(OpenGift::item(1, 424, 1, 1));
    assert_eq!(problems(&cat), ["open 915: hộp chọn món lặp quà 424"]);
    cat.opens[at].gifts = vec![OpenGift::item(1, 40, 5, 5)];
    assert_eq!(
        problems(&cat),
        ["open 915: hộp chọn món không cho tiền (phần quà 1)"]
    );
    let gear = cat
        .opens
        .iter()
        .flat_map(|o| &o.gifts)
        .find(|g| g.gear.is_some())
        .unwrap()
        .clone();
    cat.opens[at].gifts = vec![gear];
    assert!(
        problems(&cat).contains(&"open 915: hộp chọn món chỉ có quà item (phần quà 1)".to_string())
    );
    cat.opens[at] = good.clone();
    cat.opens[at].choose = true;
    assert!(problems(&cat)
        .contains(&"open 915: chọn món và chọn loại đồ không bật cùng lúc".to_string()));
    cat.opens[at] = good;
    let many = (0..16).map(|i| OpenGift::item(1, 300 + i, 1, 1));
    cat.opens[at].gifts = many.collect();
    assert!(problems(&cat).contains(&format!("open 915: hộp chọn món tối đa {PICK_MAX} quà")));
    // Bảng thường viết ra không có khoá `pick`.
    let json = serde_json::to_value(&cat.opens[0]).unwrap();
    assert!(json.get("pick").is_none());
}
