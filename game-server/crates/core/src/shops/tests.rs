use super::*;
use crate::action::Notice;
use crate::model::Character;

/// Thứ Ba 08/12/2026.
const DAY: crate::common::Date = crate::common::Date {
    year: 2026,
    month: 12,
    day: 8,
};

fn cat() -> Catalog {
    let mut cat = Catalog::measured();
    for n in cat
        .npcs
        .iter_mut()
        .filter(|n| [102, 103, 106].contains(&n.id))
    {
        (n.map, n.x, n.y) = (1, 600, 416);
    }
    cat
}

fn player() -> Player {
    Player {
        character: Character {
            element: 4,
            level: 60,
            map: 1,
            x: 600,
            y: 416,
            xu: 2_000,
            kim: 120,
            ..Default::default()
        },
        ..Default::default()
    }
}

fn req(npc: u32, shop: u16, slot: u32, qty: u16) -> BuyRequest {
    BuyRequest {
        npc,
        shop,
        slot,
        qty,
    }
}

#[test]
fn the_real_shops_follow_the_original_menus() {
    let cat = cat();
    let names = |npc| {
        of_npc(&cat, npc)
            .iter()
            .map(|s| (s.id, s.name.clone(), s.rows.len()))
            .collect::<Vec<_>>()
    };
    // Dòng hàng, giá, khoá chủ game chọn (admin production 12/12): Dược phẩm thêm Băng Tâm (ô 7, 3.000 Xu, không khoá),
    // Cửa hàng [Kim] thêm ô 572 (719), 573 (Luyện Ngục Tầng 1, chuyển từ Trang sức [Xu]), 574 (10), 575 (9). Phù tẩy cánh, cải trang ở ô 576, 577.
    // Sáu cửa hàng trả bằng tiền khoá của game gốc (mã 7, 9–13) và ba dòng khoá của Dược phẩm (ô 4, 5, 6) đã bỏ cùng
    // loại tiền đó.
    assert_eq!(
        names(106),
        [
            (0, Some("Vũ khí [Xu]".to_string()), 26),
            (6, Some("Dược phẩm".to_string()), 4),
            (8, Some("Cửa hàng [Kim]".to_string()), 27),
        ]
    );
    assert_eq!(
        names(103).iter().map(|s| s.0).collect::<Vec<_>>(),
        [1, 2, 3, 4, 5]
    );
    for gone in [7, 9, 10, 11, 12, 13] {
        assert!(cat.shops.iter().all(|s| s.id != gone), "cửa hàng {gone}");
    }
    let rows = |npc| {
        of_npc(&cat, npc)
            .iter()
            .map(|s| s.rows.len())
            .sum::<usize>()
    };
    let total = rows(103) + rows(106);
    assert_eq!(
        total, 148,
        "148 dòng: Vũ khí 26, Dược phẩm 4, Cửa hàng [Kim] 27, Nón 12 + 11, Giáp 22 + 22, Trang sức 24"
    );
    // Open beta (đo 03/12): Giày trong Giáp theo giới, Dây chuyền trong Trang sức (tên cũ "Nhẫn").
    let shop = |id| {
        of_npc(&cat, 103)
            .iter()
            .find(|s| s.id == id)
            .cloned()
            .unwrap()
    };
    assert_eq!(
        [3, 4, 5].map(|id| (shop(id).name, shop(id).rows.len())),
        [
            (Some("Giáp Nam [Xu]".to_string()), 22),
            (Some("Giáp Nữ [Xu]".to_string()), 22),
            (Some("Trang sức [Xu]".to_string()), 24),
        ]
    );
    let slot_of = |item| cat.item(item).unwrap().equip.as_ref().unwrap().slot;
    let (men, women) = (shop(3), shop(4));
    assert_eq!(
        (men.rows[1].item, men.rows[1].price, women.rows[1].item),
        (670, 240, 672),
        "Giày ngay sau Áo cùng bậc, cùng giá"
    );
    assert_eq!(slot_of(670), crate::data::EquipSlot::Shoes);
    let jewel = shop(5);
    assert_eq!((jewel.rows[1].item, jewel.rows[1].price), (700, 270));
    assert_eq!(slot_of(700), crate::data::EquipSlot::Necklace);
    // Luyện Ngục Tầng 1 (open beta: ô 564 cuối Trang sức [Xu], 5.000 Xu) chủ game chuyển sang Cửa hàng [Kim] ô 573.
    let last = jewel.rows.last().unwrap();
    assert_eq!((last.slot, last.item, last.price), (562, 711, 21_400));
    assert!(jewel.rows.iter().all(|r| r.item != 375));
    let drugs = &of_npc(&cat, 106)[1];
    // Giá chủ game chọn (admin production 12/12); game gốc [Đo] 109 Xu.
    assert_eq!(
        drugs.rows[..1],
        [Row {
            slot: 0,
            item: 0,
            pay: Pay::Wallet(Currency::Xu),
            price: 200,
            week: 0,
            lock: 0,
        }]
    );
    assert_eq!(
        drugs.rows.iter().map(|r| r.slot).collect::<Vec<_>>(),
        [0, 1, 2, 7]
    );
    assert_eq!(drugs.rows[3].pay, Pay::Wallet(Currency::Xu));
    assert!(has_shop(&cat, 103) && !has_shop(&cat, 161));
    let e = cat.item(179).unwrap().equip.clone().unwrap();
    assert_eq!((e.level, e.defense, e.gender), (51, 16, Some(0)));
}

#[test]
fn every_bag_cloth_level_is_sold_so_the_bag_can_grow_in_order() {
    // Cấp 3 (ô 567) là dòng thêm của project: game gốc không bán (docs/rules/items.md#túi-vải).
    let cat = cat();
    let kim = &of_npc(&cat, 106)[2];
    let cloth = |item| {
        kim.rows
            .iter()
            .position(|r| r.item == item)
            .map(|i| (i, kim.rows[i].slot, kim.rows[i].price))
    };
    let rows = [432, 433, 619, 620, 621].map(|item| cloth(item).unwrap());
    // Giá chủ game chọn (admin production 12/12); trước đó 10, 10, 10, 10, 20 Kim.
    assert_eq!(
        rows.map(|(_, slot, price)| (slot, price)),
        [(307, 1), (403, 2), (567, 3), (569, 4), (570, 5)]
    );
    assert!(
        rows.windows(2).all(|w| w[0].0 + 1 == w[1].0),
        "cấp 1–5 liền nhau, cấp 3 giữa cấp 2 và cấp 4"
    );
    let mut p = player();
    let mut out = Outcome::default();
    for (_, slot, _) in rows {
        buy(
            &cat,
            &mut p,
            req(106, 8, slot, 1),
            BuyRolls::gear(7),
            DAY,
            &mut out,
        )
        .unwrap();
    }
    assert_eq!(p.character.kim, 120 - 15);
    assert_eq!(
        out.notices[2],
        Notice::from(ShopsNotice::Bought {
            qty: 1,
            item: "Túi vải cấp 3".into(),
        })
    );
    for (slot, cap) in [(0, 48), (1, 54), (2, 60), (3, 66), (4, 72)] {
        crate::inventory::use_item(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
        assert_eq!(items::capacity(&p.character), cap, "ô túi {slot}");
    }
    assert!(p.bag.is_empty(), "mỗi túi dùng hết");
}

#[test]
fn only_rolled_gear_rows_need_a_roll() {
    let cat = cat();
    assert!(!sells_rolled_gear(&cat, req(106, 6, 0, 1)), "thuốc");
    assert!(!sells_rolled_gear(&cat, req(106, 6, 99, 1)), "không có ô");
    let gear = of_npc(&cat, 106)[0]
        .rows
        .iter()
        .find(|r| crate::gear::rollable(&cat, r.item))
        .map(|r| r.slot)
        .expect("Vũ khí [Xu] bán trang bị bốc chỉ số");
    assert!(sells_rolled_gear(&cat, req(106, 0, gear, 1)));
}

#[test]
fn shoes_necklaces_and_the_luyen_nguc_ring_are_bought_like_other_gear() {
    // Open beta (đo 03/12): Giày ở Giáp Nam [Xu] ô 496, Dây chuyền ở Trang sức [Xu] ô 532, Luyện Ngục Tầng 1 ô 564
    // của Trang sức [Xu] (5.000 Xu). Bảng chủ game (admin production 12/12) bán Luyện Ngục Tầng 1 ở Cửa hàng [Kim] ô 573,
    // 3 Kim, dòng khoá (lock_rate 10 000).
    let cat = cat();
    let mut p = player();
    p.character.xu = 10_000;
    let mut out = Outcome::default();
    buy(
        &cat,
        &mut p,
        req(103, 3, 496, 1),
        BuyRolls::gear(7),
        DAY,
        &mut out,
    )
    .unwrap();
    buy(
        &cat,
        &mut p,
        req(103, 5, 532, 1),
        BuyRolls::gear(7),
        DAY,
        &mut out,
    )
    .unwrap();
    buy(
        &cat,
        &mut p,
        req(106, 8, 573, 1),
        BuyRolls::gear(7),
        DAY,
        &mut out,
    )
    .unwrap();
    assert_eq!(
        out.notices,
        ["Giày Hào Kiệt", "Dây Chuyền Trơn", "Luyện Ngục Tầng 1"].map(|item| {
            Notice::from(ShopsNotice::Bought {
                qty: 1,
                item: item.into(),
            })
        })
    );
    assert_eq!(
        (p.character.xu, p.character.kim),
        (10_000 - 240 - 270, 120 - 3)
    );
    assert_eq!(
        p.bag
            .iter()
            .map(|b| (b.item_id, b.locked))
            .collect::<Vec<_>>(),
        [(670, false), (700, false), (375, true)]
    );
}

#[test]
fn a_locked_row_sells_locked_items_and_a_plain_row_unlocked() {
    let cat = cat();
    // world.toml không còn dòng Xu nào đặt khoá: cùng dòng Nhẫn Trơn với lock_rate 10 000.
    let mut locking = cat.clone();
    let jewels = locking.shops.iter_mut().find(|s| s.id == 5).unwrap();
    row_mut(jewels, 391).lock_rate = Some(LOCK_SCALE);
    let mut p = player();
    let mut out = Outcome::default();
    buy(
        &cat,
        &mut p,
        req(103, 5, 391, 1),
        BuyRolls::gear(7),
        DAY,
        &mut out,
    )
    .unwrap();
    buy(
        &locking,
        &mut p,
        req(103, 5, 391, 1),
        BuyRolls::gear(7),
        DAY,
        &mut out,
    )
    .unwrap();
    let ring = Notice::from(ShopsNotice::Bought {
        qty: 1,
        item: "Nhẫn Trơn".into(),
    });
    assert_eq!(out.notices, [ring.clone(), ring]);
    assert_eq!(p.character.xu, 2_000 - 270 - 270);
    assert_eq!(
        p.bag
            .iter()
            .map(|b| (b.slot, b.item_id, b.locked, b.element))
            .collect::<Vec<_>>(),
        [(0, 306, false, 4), (1, 306, true, 4)],
        "trang bị mang hệ người mua; dòng đặt lock_rate 10 000 thì khoá"
    );
    buy(
        &cat,
        &mut p,
        req(106, 8, 301, 3),
        BuyRolls::gear(7),
        DAY,
        &mut out,
    )
    .unwrap();
    // Bùa 5 Kim, dòng khoá (lock_rate 10 000), chủ game chọn (admin production 12/12); trước đó 10 Kim, dòng không đặt
    // lock_rate nên Kim không khoá (luật theo tiền: rows_of_a_token_shop_may_pay_in_a_wallet_currency).
    assert_eq!(p.character.kim, 105);
    let charm = p.bag.iter().find(|b| b.item_id == 35).unwrap();
    assert_eq!((charm.qty, charm.locked, charm.element), (3, true, 0));
    let fail = |p: &mut Player, shop, slot, qty| {
        buy(
            &cat,
            p,
            req(103, shop, slot, qty),
            BuyRolls::gear(7),
            DAY,
            &mut Outcome::default(),
        )
        .unwrap_err()
    };
    let not_enough = |currency| GameError::from(ShopsError::NotEnough { currency });
    assert_eq!(fail(&mut p, 5, 391, 2), GameError::from(ShopsError::BadQty));
    assert_eq!(fail(&mut p, 5, 396, 1), not_enough(Currency::Xu));
    assert_eq!(fail(&mut p, 5, 397, 1), GameError::from(ShopsError::NoRow));
    assert_eq!(fail(&mut p, 8, 301, 1), GameError::from(ShopsError::NoShop));
    assert_eq!(
        buy(
            &cat,
            &mut p,
            req(106, 8, 304, 2),
            BuyRolls::gear(7),
            DAY,
            &mut out
        )
        .unwrap_err(),
        not_enough(Currency::Kim)
    );
    while items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(306, 1)]) {}
    assert_eq!(
        fail(&mut p, 5, 391, 1),
        GameError::from(CommonError::FullBag)
    );
    p.character.x = 3000;
    assert_eq!(
        fail(&mut p, 5, 391, 1),
        crate::action::GameError::from(crate::inventory::InventoryError::ComeCloser {
            npc: "Bà Tư Hạnh".into()
        })
    );
}

#[test]
fn the_sample_npc_list_is_one_xu_shop() {
    let cat = Catalog::sample();
    let shops = of_npc(&cat, 2);
    assert_eq!(shops.len(), 1);
    assert_eq!(shops[0].id, NPC_LIST_SHOP);
    assert_eq!(
        shops[0]
            .rows
            .iter()
            .map(|r| (r.slot, r.price))
            .collect::<Vec<_>>(),
        [(3, 100), (4, 100), (5, 150), (6, 500)]
    );
    let mut p = Player {
        character: Character {
            level: 1,
            map: 1,
            x: 880,
            y: 400,
            xu: 600,
            ..Default::default()
        },
        ..Default::default()
    };
    let mut out = Outcome::default();
    buy(
        &cat,
        &mut p,
        req(2, NPC_LIST_SHOP, 6, 1),
        BuyRolls::gear(7),
        DAY,
        &mut out,
    )
    .unwrap();
    assert_eq!(p.character.xu, 100);
    assert_eq!(
        buy(
            &cat,
            &mut p,
            req(2, NPC_LIST_SHOP, 1, 1),
            BuyRolls::gear(7),
            DAY,
            &mut out
        )
        .unwrap_err(),
        GameError::from(ShopsError::NoRow)
    );
}

#[test]
fn bad_shop_data_is_reported() {
    let text = format!(
            "{}\n[kim_exchange]\nnpc = 999\nkim = 50\n\n[[shop]]\nid = 1\nnpc = 2\nname = \"A\"\n\
             currency = 3\nrows = [{{ slot = 1, item = 1, price = 0 }}, {{ slot = 1, item = 77, price = 5 }}]\n",
            crate::data::SAMPLE
        );
    let e = Catalog::parse(&text).unwrap_err();
    for want in [
        "cửa hàng 1, ô 1: currency phải là 0 (Xu) hay 2 (Kim)",
        "cửa hàng 1, ô 1: giá phải trong 1..=",
        "cửa hàng 1, ô 1: ô trùng",
        "cửa hàng 1, ô 1: vật phẩm 77 không có",
        "kim_exchange: NPC 999 không có",
        "kim_exchange: cần kim và xu",
    ] {
        assert!(e.contains(want), "thiếu \"{want}\" trong:\n{e}");
    }
    // Mã tiền 1 (loại tiền đã bỏ) không còn nghĩa: cửa hàng hay dòng ghi 1 là lỗi.
    for bad in [
        "[[shop]]\nid = 1\nnpc = 2\nname = \"A\"\ncurrency = 1\nrows = [{ slot = 1, item = 1, price = 5 }]\n",
        "[[shop]]\nid = 1\nnpc = 2\nname = \"A\"\nrows = [{ slot = 1, item = 1, currency = 1, price = 5 }]\n",
    ] {
        let e = Catalog::parse(&format!("{}\n{bad}", crate::data::SAMPLE)).unwrap_err();
        let want = "cửa hàng 1, ô 1: currency phải là 0 (Xu) hay 2 (Kim)";
        assert!(e.contains(want), "thiếu \"{want}\" trong:\n{e}");
    }
}

#[test]
fn kim_exchange_at_huong_lao() {
    let cat = cat();
    let mut p = player();
    let menu = exchange_menu(&cat, &p, 102).unwrap();
    assert_eq!(
        menu.iter().map(|e| e.label.clone()).collect::<Vec<_>>(),
        // Tỉ giá chủ game chọn (admin production 12/12): một lựa chọn, nhận Xu.
        [ShopsNotice::ExchangeLabel {
            kim: 50,
            amount: "100.000".into(),
            currency: Currency::Xu,
        }]
    );
    let mut out = Outcome::default();
    assert_eq!(
        exchange(&cat, &mut p, 102, 1, &mut out).unwrap_err(),
        GameError::from(ShopsError::NoOption),
        "lựa chọn 1 (nhận loại tiền đã bỏ) không còn"
    );
    exchange(&cat, &mut p, 102, 0, &mut out).unwrap();
    exchange(&cat, &mut p, 102, 0, &mut out).unwrap();
    let got = Notice::from(ShopsNotice::Exchanged {
        amount: "100.000".into(),
        currency: Currency::Xu,
    });
    assert_eq!(out.notices, [got.clone(), got]);
    assert_eq!((p.character.kim, p.character.xu), (20, 202_000));
    assert_eq!(
        exchange(&cat, &mut p, 102, 0, &mut out).unwrap_err(),
        GameError::from(CommonError::NoMoney {
            currency: Currency::Kim
        })
    );
    assert_eq!(
        exchange_menu(&cat, &p, 103).unwrap_err(),
        GameError::from(ShopsError::NoExchange {
            npc: "Bà Tư Hạnh".into()
        })
    );
    assert_eq!(
        exchange(&cat, &mut p, 102, 2, &mut out).unwrap_err(),
        GameError::from(ShopsError::NoOption)
    );
}

fn arena_player() -> Player {
    let mut p = player();
    (p.character.map, p.character.x, p.character.y) = (29, 1568, 512);
    p
}

fn tokens(p: &mut Player, cat: &Catalog, locked: u16, free: u16) {
    let g = |qty, locked| Grant {
        locked,
        ..Grant::new(716, qty)
    };
    assert!(items::give(cat, p, &[g(locked, true), g(free, false)]));
}

/// Cửa hàng Lôi Đài như đo DT1, DS1 (726 Dũng Sĩ Lôi Đài: giá, lượt project đặt), dòng không đặt lock_rate. world.toml mang
/// bảng chủ game chọn (admin production 12/12); test cơ chế giữ bảng này để các số đo vẫn dùng được.
fn dt1_arena_rows(cat: &mut Catalog) {
    let row = |slot, item, price, week| ShopRowDef {
        slot,
        item,
        price,
        currency: None,
        lock_rate: None,
        week,
    };
    cat.shops.iter_mut().find(|s| s.id == 14).unwrap().rows = vec![
        row(1_000_000_003, 415, 3, 3),
        row(1_000_000_012, 416, 10, 3),
        row(1_000_000_004, 21, 10, 10),
        row(1_000_000_005, 16, 20, 3),
        row(1_000_000_008, 7, 36, 1),
        row(1_000_000_011, 726, 30, 1),
    ];
}

#[test]
fn arena_shop_is_paid_in_tokens_with_weekly_limits() {
    let mut cat = Catalog::measured();
    let shop = of_npc(&cat, 169).into_iter().find(|s| s.id == 14).unwrap();
    assert_eq!(shop.name.as_deref(), Some("Cửa hàng Lôi Đài"));
    assert_eq!(shop.pay_item, 716);
    // Bảng chủ game chọn (admin production 12/12); bảng đo DT1, DS1 ở `dt1_arena_rows`.
    assert_eq!(
        shop.rows
            .iter()
            .map(|r| (r.slot, r.item, r.price, r.week))
            .collect::<Vec<_>>(),
        [
            (1_000_000_003, 415, 10, 100),
            (1_000_000_008, 7, 36, 1),
            (1_000_000_011, 726, 30, 1),
            (1_000_000_013, 35, 200, 1),
            (1_000_000_014, 36, 350, 1),
            (1_000_000_015, 37, 500, 1),
            (1_000_000_016, 10003, 5, 0),
            (1_000_000_017, 10004, 10, 0),
            (1_000_000_018, 5, 30, 0),
        ]
    );
    assert!(shop.rows.iter().all(|r| r.pay == Pay::Item(716)));
    assert!(shop.rows.iter().all(|r| r.lock == LOCK_SCALE));
    assert_eq!(Pay::Item(716).wire_id(), PAY_ITEM_WIRE);

    dt1_arena_rows(&mut cat);
    let shop = of_npc(&cat, 169).into_iter().find(|s| s.id == 14).unwrap();

    let mut p = arena_player();
    tokens(&mut p, &cat, 2, 14);
    let xu = p.character.xu;
    let mut out = Outcome::default();
    buy(
        &cat,
        &mut p,
        req(169, 14, 1_000_000_003, 1),
        BuyRolls::gear(7),
        DAY,
        &mut out,
    )
    .unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(ShopsNotice::BoughtOne {
            item: "Đá cấp 5".into()
        })],
        "DS1"
    );
    assert_eq!(p.character.xu, xu, "không đụng ví");
    let held = |p: &Player, locked| {
        p.bag
            .iter()
            .filter(|b| b.item_id == 716 && b.locked == locked)
            .map(|b| b.qty)
            .sum::<u16>()
    };
    assert_eq!(
        (held(&p, true), held(&p, false)),
        (0, 13),
        "khoá dùng trước"
    );
    let stone = p.bag.iter().find(|b| b.item_id == 415).unwrap();
    assert!(stone.locked, "món mua bằng Lệnh bài khoá (DS1)");
    assert_eq!(week_left(&shop, &p.welfare.shop_week, DAY)[0], (2, 3));

    let mut out = Outcome::default();
    buy(
        &cat,
        &mut p,
        req(169, 14, 1_000_000_003, 2),
        BuyRolls::gear(7),
        DAY,
        &mut out,
    )
    .unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(ShopsNotice::BoughtMany {
            qty: 2,
            item: "Đá cấp 5".into()
        })]
    );
    assert_eq!(held(&p, false), 7);
    let fail = |p: &mut Player, slot, qty, day| {
        buy(
            &cat,
            p,
            req(169, 14, slot, qty),
            BuyRolls::gear(7),
            day,
            &mut Outcome::default(),
        )
        .unwrap_err()
    };
    assert_eq!(
        fail(&mut p, 1_000_000_003, 1, DAY),
        GameError::from(ShopsError::WeekUsed)
    );
    assert_eq!(
        fail(&mut p, 1_000_000_004, 1, DAY),
        GameError::from(ShopsError::NotEnoughItem {
            item: "Lệnh bài Lôi Đài".into()
        })
    );
    tokens(&mut p, &cat, 0, 200);
    assert_eq!(
        fail(&mut p, 1_000_000_005, 4, DAY),
        GameError::from(ShopsError::WeekLeft {
            left: 3,
            item: "Bình Huyết Linh (Rỗng)".into()
        })
    );
    // Chủ nhật vẫn tuần cũ; thứ Hai 00:00 làm mới.
    let sunday = crate::common::Date { day: 13, ..DAY };
    let monday = crate::common::Date { day: 14, ..DAY };
    assert_eq!(
        fail(&mut p, 1_000_000_003, 1, sunday),
        GameError::from(ShopsError::WeekUsed)
    );
    assert_eq!(week_left(&shop, &p.welfare.shop_week, monday)[0], (3, 3));
    buy(
        &cat,
        &mut p,
        req(169, 14, 1_000_000_003, 3),
        BuyRolls::gear(7),
        monday,
        &mut Outcome::default(),
    )
    .unwrap();
    assert_eq!(
        p.welfare.shop_week.bought,
        [(14, 1_000_000_003, 3)],
        "tuần cũ bỏ"
    );

    // Túi đầy: không trừ Lệnh bài, không tính lượt.
    let mut full = arena_player();
    tokens(&mut full, &cat, 0, 3);
    while items::add(&cat, &mut full.bag, items::BAG_CAPACITY, &[(306, 1)]) {}
    let before = full.clone();
    let r = buy(
        &cat,
        &mut full,
        req(169, 14, 1_000_000_003, 1),
        BuyRolls::gear(7),
        DAY,
        &mut Outcome::default(),
    );
    // Ba Lệnh bài hết chồng thì ô đó trống cho Đá: mua được.
    assert!(r.is_ok(), "{r:?}");
    let mut full = before;
    tokens(&mut full, &cat, 0, 10);
    assert_eq!(
        buy(
            &cat,
            &mut full,
            req(169, 14, 1_000_000_003, 1),
            BuyRolls::gear(7),
            DAY,
            &mut Outcome::default()
        )
        .unwrap_err(),
        GameError::from(CommonError::FullBag)
    );
}

#[test]
fn unlimited_shops_send_no_weekly_tail() {
    let cat = Catalog::measured();
    for s in of_npc(&cat, 106) {
        assert!(!s.limited());
        assert!(week_left(&s, &Default::default(), DAY).is_empty());
        assert!(s.rows.iter().all(|r| matches!(r.pay, Pay::Wallet(_))));
    }
}

#[test]
fn bad_pay_item_is_reported() {
    let text = format!(
        "{}\n[[shop]]\nid = 1\nnpc = 2\nname = \"A\"\npay_item = 77\nrows = [{{ slot = 1, item = 1, price = 1000, week = 2 }}]\n",
        crate::data::SAMPLE
    );
    let e = Catalog::parse(&text).unwrap_err();
    for want in [
        "cửa hàng 1: pay_item 77 không có",
        "cửa hàng 1, ô 1: giá bằng vật phẩm tối đa 999",
    ] {
        assert!(e.contains(want), "thiếu \"{want}\" trong:\n{e}");
    }
}

/// Dược phẩm (cửa hàng 6 của Lái Buôn): ô 0, 1, 2 và ô 7 (Băng Tâm) trả Xu, không khoá.
fn shop6(cat: &mut Catalog) -> &mut ShopDef {
    cat.shops.iter_mut().find(|s| s.id == 6).unwrap()
}

fn row_mut(s: &mut ShopDef, slot: u32) -> &mut ShopRowDef {
    s.rows.iter_mut().find(|r| r.slot == slot).unwrap()
}

/// (mã, số lượng, khoá) của túi, theo ô.
fn bag(p: &Player) -> Vec<(u32, u16, bool)> {
    p.bag.iter().map(|b| (b.item_id, b.qty, b.locked)).collect()
}

#[test]
fn lock_rate_sets_the_lock_per_row() {
    let mut cat = cat();
    let s = shop6(&mut cat);
    row_mut(s, 0).lock_rate = Some(LOCK_SCALE);
    row_mut(s, 1).lock_rate = Some(0);
    let rows = of_npc(&cat, 106)
        .into_iter()
        .find(|s| s.id == 6)
        .unwrap()
        .rows;
    assert_eq!(
        rows.iter().map(|r| (r.slot, r.lock)).collect::<Vec<_>>(),
        [(0, 10_000), (1, 0), (2, 0), (7, 0)],
        "không đặt (ô 2): Xu không khoá; ô 7 (Băng Tâm, chủ game thêm 12/12) đặt 0"
    );
    let mut p = player();
    let mut out = Outcome::default();
    buy(
        &cat,
        &mut p,
        req(106, 6, 0, 2),
        BuyRolls::default(),
        DAY,
        &mut out,
    )
    .unwrap();
    buy(
        &cat,
        &mut p,
        req(106, 6, 1, 1),
        BuyRolls::default(),
        DAY,
        &mut out,
    )
    .unwrap();
    assert_eq!(
        bag(&p),
        [(0, 2, true), (10001, 1, false)],
        "ô 0 đặt luôn khoá; ô 1 đặt không khoá"
    );
    for slot in [0, 1, 2, 7] {
        assert!(
            !sells_random_lock(&cat, req(106, 6, slot, 1)),
            "ô {slot}: 0 hay 10 000 không bốc"
        );
    }
}

#[test]
fn a_middle_lock_rate_rolls_each_item_and_splits_the_stack() {
    let mut cat = cat();
    row_mut(shop6(&mut cat), 2).lock_rate = Some(3_000);
    assert!(sells_random_lock(&cat, req(106, 6, 2, 1)));
    let run = |seed| {
        let mut p = player();
        p.character.xu = 1_000_000;
        let rolls = BuyRolls {
            gear: 0,
            lock: seed,
        };
        buy(
            &cat,
            &mut p,
            req(106, 6, 2, 500),
            rolls,
            DAY,
            &mut Outcome::default(),
        )
        .unwrap();
        bag(&p)
    };
    let a = run(42);
    assert_eq!(a, run(42), "cùng hạt, cùng kết quả");
    let [(10002, locked, true), (10002, free, false)] = a[..] else {
        panic!("phải ra hai chồng khoá và không khoá: {a:?}");
    };
    assert_eq!(locked + free, 500);
    assert!(
        (110..=190).contains(&locked),
        "30% của 500 ≈ 150, được {locked}"
    );
    assert_ne!(run(42), run(43), "hạt khác bốc khác");
}

#[test]
fn rows_of_a_token_shop_may_pay_in_a_wallet_currency() {
    let mut cat = Catalog::measured();
    let arena = cat.shops.iter_mut().find(|s| s.id == 14).unwrap();
    arena.rows[0].currency = Some(Currency::Kim as u8);
    arena.rows[0].price = 5_000;
    // Dòng chủ game đặt lock_rate 10 000 (admin production 12/12): bỏ để thử luật theo tiền.
    arena.rows[0].lock_rate = None;
    let shop = of_npc(&cat, 169).into_iter().find(|s| s.id == 14).unwrap();
    assert_eq!(shop.rows[0].pay, Pay::Wallet(Currency::Kim));
    assert_eq!(shop.rows[0].lock, 0, "Kim: không khoá");
    assert!(shop.rows[1..]
        .iter()
        .all(|r| r.pay == Pay::Item(716) && r.lock == LOCK_SCALE));
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(
        out.is_empty(),
        "giá Kim không bị giới hạn 999 của vật phẩm: {out:?}"
    );
}

#[test]
fn sort_price_sends_rows_by_currency_then_price() {
    let mut cat = cat();
    shop6(&mut cat).sort_price = true;
    let rows = of_npc(&cat, 106)
        .into_iter()
        .find(|s| s.id == 6)
        .unwrap()
        .rows;
    assert_eq!(
        rows.iter().map(|r| (r.slot, r.price)).collect::<Vec<_>>(),
        [
            (2, 100),
            (0, 200),
            (1, 200),
            (7, 3000)
        ],
        "mọi dòng trả Xu: giá tăng; cùng giá giữ thứ tự cũ (giá chủ game chọn, admin production 12/12)"
    );
}

#[test]
fn a_lock_rate_over_the_scale_is_reported() {
    let mut cat = cat();
    row_mut(shop6(&mut cat), 1).lock_rate = Some(10_001);
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert_eq!(out, ["cửa hàng 6, ô 1: lock_rate 0–10000"]);
}
