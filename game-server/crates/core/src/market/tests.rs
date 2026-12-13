use super::*;
use crate::action::test_translate;

/// Thời gian bán mặc định (`[market] list_hours = 24`).
const LIST_MS: u64 = 24 * 3_600_000;

fn no_xu() -> GameError {
    CommonError::NoMoney {
        currency: Currency::Xu,
    }
    .into()
}

fn seller() -> (Character, Vec<BagItem>) {
    let c = Character {
        id: 1,
        name: "Người Bán".into(),
        xu: 1_500,
        ..Default::default()
    };
    let bag = vec![
        BagItem {
            slot: 0,
            item_id: 1,
            qty: 10,
            ..Default::default()
        },
        BagItem {
            slot: 2,
            item_id: 3,
            qty: 1,
            durability: 33,
            plus: 2,
            ..Default::default()
        },
        BagItem {
            slot: 3,
            item_id: 4,
            qty: 1,
            durability: 60,
            locked: true,
            ..Default::default()
        },
    ];
    (c, bag)
}

#[test]
fn categories_follow_the_item_data() {
    let cat = Catalog::sample();
    assert_eq!(category_of(&cat, 3), 0, "Kiếm gỗ: vũ khí");
    assert_eq!(category_of(&cat, 4), 3, "Áo vải: giáp");
    assert_eq!(category_of(&cat, 5), 1, "Nón lá");
    assert_eq!(category_of(&cat, 1), 8, "bình máu: vật dụng");
    assert_eq!(category_of(&cat, 999), 6, "không có trong dữ liệu");
    let real = Catalog::builtin();
    assert_eq!(category_of(&real, 415), 7, "Đá cấp 5: đá quý");
    assert_eq!(category_of(&real, 10002), 8, "Búa Sửa Chữa: vật dụng");
    let r = MarketRules::default();
    assert_eq!(r.fee(Currency::Xu, 20_000), 1_000);
    assert_eq!(r.fee(Currency::Xu, 1_999), 99);
    assert_eq!(r.fee(Currency::Luong, 200), 10);
    assert_eq!(r.fee(Currency::Luong, 39), 1);
    assert_eq!(r.list_ms(), 24 * 3_600_000);
}

#[test]
fn listing_checks_everything_before_taking_anything() {
    let cat = Catalog::sample();
    let (mut c, mut bag) = seller();
    let (c0, bag0) = (c.clone(), bag.clone());
    let mut try_list = |slot, qty, price, open| {
        let r = list_item(&cat, &mut c, &mut bag, slot, qty, price, Currency::Xu, open);
        r.map(|i| (i.item_id, i.qty))
    };
    assert_eq!(
        try_list(0, 1, 999, 0),
        Err(MarketError::BadPrice {
            min: "1.000".into(),
            max: "100.000.000".into(),
            currency: Currency::Xu,
        }
        .into())
    );
    let max = cat.market.price_max;
    assert!(try_list(0, 1, max + 1, 0).is_err());
    assert_eq!(try_list(1, 1, 5_000, 0), Err(MarketError::NoBagItem.into()));
    assert_eq!(
        try_list(0, 11, 5_000, 0),
        Err(MarketError::NotEnoughQty.into())
    );
    assert_eq!(
        try_list(3, 1, 5_000, 0),
        Err(MarketError::NotListable.into())
    );
    assert_eq!(
        try_list(0, 1, 5_000, 20),
        Err(MarketError::TooManyListings { max: 20 }.into())
    );
    assert_eq!(
        (c.clone(), bag.clone()),
        (c0, bag0),
        "từ chối thì không đổi gì"
    );
    let item = list_item(&cat, &mut c, &mut bag, 0, 4, 5_000, Currency::Xu, 0).unwrap();
    assert_eq!((item.item_id, item.qty, c.xu), (1, 4, 500));
    assert_eq!(bag[0].qty, 6);
    let sword = list_item(&cat, &mut c, &mut bag, 2, 1, 9_000, Currency::Xu, 1);
    assert_eq!(sword, Err(no_xu()));
    c.xu = 1_000;
    let sword = list_item(&cat, &mut c, &mut bag, 2, 1, 9_000, Currency::Xu, 1).unwrap();
    assert_eq!((sword.durability, sword.plus, c.xu), (33, 2, 0));
    assert!(bag.iter().all(|b| b.slot != 2));
}

#[test]
fn buying_pays_unlocks_and_mails_the_seller() {
    let cat = Catalog::sample();
    let l = Listing {
        id: 7,
        seller_id: 1,
        seller: "Người Bán".into(),
        category: 0,
        item: MailItem {
            item_id: 3,
            qty: 1,
            durability: 33,
            plus: 2,
            ..Default::default()
        },
        price: 20_000,
        currency: Currency::Xu,
        listed_at: 0,
        expires_at: LIST_MS,
    };
    let rules = MarketRules::default();
    let mut c = Character {
        id: 2,
        xu: 25_000,
        ..Default::default()
    };
    let text = test_translate();
    let mut bag = Vec::new();
    assert_eq!(
        buy(&cat, 1, &mut c, &mut bag, &l, 0, text),
        Err(MarketError::OwnListing.into())
    );
    assert_eq!(
        buy(&cat, 2, &mut c, &mut bag, &l, LIST_MS, text),
        Err(MarketError::Gone.into())
    );
    let note = buy(&cat, 2, &mut c, &mut bag, &l, 1, text).unwrap();
    assert_eq!(c.xu, 5_000);
    assert_eq!(
        (
            bag[0].item_id,
            bag[0].durability,
            bag[0].plus,
            bag[0].locked
        ),
        (3, 33, 2, false)
    );
    assert_eq!(note.title, text(&MarketMail::SoldTitle));
    assert_eq!(
        note.body,
        text(&MarketMail::SoldBody {
            item: "Kiếm gỗ".into(),
            qty: 1,
            price: "20.000".into(),
            percent: 5,
            fee: "1.000".into(),
            net: "19.000".into(),
            currency: Currency::Xu,
        })
    );
    assert_eq!(
        (note.xu, note.sender),
        (19_000, text(&mail::MailText::Sender))
    );
    let before = bag.clone();
    assert_eq!(buy(&cat, 2, &mut c, &mut bag, &l, 1, text), Err(no_xu()));
    assert_eq!(bag, before);
    let mut l2 = l.clone();
    assert!(extend(&rules, &mut c, &mut l2, 1).is_ok());
    assert_eq!((l2.expires_at, c.xu), (2 * LIST_MS, 4_000));
}

#[test]
fn pages_clamp_to_what_exists() {
    assert_eq!(Page::bounds(0, 5), (1, 1, 0));
    assert_eq!(Page::bounds(41, 3), (3, 3, 40));
    assert_eq!(Page::bounds(41, 9), (3, 3, 40));
    assert_eq!(Page::bounds(20, 0), (1, 1, 0));
}

#[test]
fn search_folds_case_and_marks() {
    assert_eq!(fold("Kiếm Gỗ ĐẸP"), "kiem go dep");
    assert_eq!(fold("Đá Quý"), "da quy");
    let cat = Catalog::sample();
    assert_eq!(matching_items(&cat, "  KIEM go ").unwrap(), Some(vec![3]));
    assert_eq!(matching_items(&cat, "kiếm").unwrap(), Some(vec![3, 6]));
    assert_eq!(matching_items(&cat, "duoc").unwrap(), Some(vec![0, 10001]));
    assert_eq!(matching_items(&cat, "   ").unwrap(), None);
    assert_eq!(matching_items(&cat, "zzzz").unwrap(), Some(vec![]));
    assert!(matching_items(&cat, &"a".repeat(QUERY_MAX)).is_ok());
    assert_eq!(
        matching_items(&cat, &"ê".repeat(QUERY_MAX + 1)),
        Err(MarketError::QueryTooLong { max: QUERY_MAX }.into())
    );
}

#[test]
fn price_sort_uses_the_price_of_one_and_newest_on_ties() {
    let row = |id, price, qty| Listing {
        id,
        price,
        item: MailItem {
            item_id: 3,
            qty,
            ..Default::default()
        },
        ..Default::default()
    };
    // Giá mỗi cái: 1 → 5.000; 2 → 3.333 (10.000 / 3); 3 → 4.000; 4 → 5.000; 5 → 3.000 (qty 0 coi như 1).
    let all = [
        row(1, 5_000, 1),
        row(2, 10_000, 3),
        row(3, 8_000, 2),
        row(4, 5_000, 1),
        row(5, 3_000, 0),
    ];
    let ids = |sort| {
        let mut v: Vec<&Listing> = all.iter().collect();
        sort_listings(&mut v, sort);
        v.iter().map(|l| l.id).collect::<Vec<_>>()
    };
    assert_eq!(ids(Sort::Newest), vec![5, 4, 3, 2, 1]);
    assert_eq!(ids(Sort::PriceUp), vec![5, 2, 3, 4, 1]);
    assert_eq!(ids(Sort::PriceDown), vec![4, 1, 3, 2, 5]);
    assert_eq!(unit_price(10_000, 3), 3_333);
    assert_eq!(Sort::from_u8(3), None);
    assert_eq!(Sort::from_u8(2).map(Sort::as_u8), Some(2));
}

/// `[market]` khác mặc định (khoá cấu hình `market`): giá, số món, phí đăng, phí chợ 10%, gia hạn 1 giờ đều theo bản
/// đang chạy.
#[test]
fn non_default_rules_are_used_everywhere() {
    let mut cat = Catalog::sample();
    cat.market = MarketRules {
        list_fee: 300,
        list_hours: 1,
        fee_percent: 10,
        price_min: 50,
        price_max: 10_000,
        listings_max: 2,
        ..MarketRules::default()
    };
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    let text = test_translate();
    assert_eq!(
        text(&rules(&cat.market)),
        text(&MarketLabel::Rules {
            fee: "300".into(),
            hours: 1,
            percent: 10
        })
    );
    let (mut c, mut bag) = seller();
    assert_eq!(
        list_item(&cat, &mut c, &mut bag, 0, 1, 10_001, Currency::Xu, 0),
        Err(MarketError::BadPrice {
            min: "50".into(),
            max: "10.000".into(),
            currency: Currency::Xu,
        }
        .into())
    );
    assert_eq!(
        list_item(&cat, &mut c, &mut bag, 0, 1, 50, Currency::Xu, 2),
        Err(MarketError::TooManyListings { max: 2 }.into())
    );
    let item = list_item(&cat, &mut c, &mut bag, 0, 1, 50, Currency::Xu, 1).unwrap();
    assert_eq!((item.qty, c.xu), (1, 1_200), "phí đăng 300");

    // Phí chợ 10% làm tròn xuống: 9.999 → 999, người bán nhận 9.000.
    let l = Listing {
        id: 1,
        seller_id: 1,
        item: MailItem {
            item_id: 3,
            qty: 1,
            ..Default::default()
        },
        price: 9_999,
        expires_at: cat.market.list_ms(),
        ..Default::default()
    };
    let mut buyer = Character {
        id: 2,
        xu: 9_999,
        ..Default::default()
    };
    let note = buy(&cat, 2, &mut buyer, &mut Vec::new(), &l, 0, text).unwrap();
    assert_eq!((note.xu, buyer.xu), (9_000, 0));
    assert_eq!(
        note.body,
        text(&MarketMail::SoldBody {
            item: "Kiếm gỗ".into(),
            qty: 1,
            price: "9.999".into(),
            percent: 10,
            fee: "999".into(),
            net: "9.000".into(),
            currency: Currency::Xu,
        })
    );

    // Gia hạn: trừ 300, cộng đúng 1 giờ.
    let mut l2 = l.clone();
    assert!(extend(&cat.market, &mut c, &mut l2, 0).is_ok());
    assert_eq!((l2.expires_at, c.xu), (2 * 3_600_000, 900));
}

#[test]
fn market_rules_are_checked() {
    let def = Catalog::sample();
    assert_eq!(def.market, MarketRules::default());
    let real = Catalog::builtin();
    assert_eq!(
        real.market,
        MarketRules::default(),
        "world.toml khai đúng số mặc định"
    );
    type Case = (fn(&mut MarketRules), &'static str);
    let cases: [Case; 11] = [
        (|r| r.list_hours = 0, "list_hours cần 1–720"),
        (|r| r.list_hours = 721, "list_hours cần 1–720"),
        (|r| r.fee_percent = 101, "fee_percent cần 0–100"),
        (|r| r.price_min = 0, "price_min"),
        (|r| r.price_min = r.price_max + 1, "price_min"),
        (|r| r.price_max = 1_000_000_000_001, "price_max"),
        (|r| r.listings_max = 0, "listings_max cần 1–255"),
        (|r| r.luong_fee_percent = 101, "luong_fee_percent cần 0–100"),
        (|r| r.luong_price_min = 0, "luong_price_min"),
        (
            |r| r.luong_price_min = r.luong_price_max + 1,
            "luong_price_min",
        ),
        (|r| r.luong_price_max = 1_000_000_000_001, "luong_price_max"),
    ];
    for (f, want) in cases {
        let mut cat = def.clone();
        f(&mut cat.market);
        let p = cat.problems();
        assert!(p.iter().any(|x| x.contains(want)), "{want}: {p:?}");
    }
    let mut r = MarketRules::default();
    assert!(warnings(&r, &r.clone()).is_empty());
    r.fee_percent = 60;
    r.list_hours = 2;
    r.listings_max = 5;
    r.list_fee = 100;
    r.luong_enabled = false;
    r.luong_fee_percent = 70;
    r.luong_price_max = 50_000;
    let w = warnings(&r, &MarketRules::default());
    for want in [
        "fee_percent 60%",
        "chỉ nhận 40%",
        "list_hours 2",
        "listings_max 5",
        "list_fee 100",
        "luong_enabled tắt",
        "luong_fee_percent 70%",
        "bằng Ken chỉ nhận 30%",
        "khoảng giá Ken",
    ] {
        assert!(w.iter().any(|x| x.contains(want)), "{want}: {w:?}");
    }
}

/// Bán bằng Ken (khác game gốc, chủ game chọn 13/12): khoảng giá Ken riêng, phí đăng vẫn là Xu, người mua trả Ken, thư
/// trả Ken với phí chợ Ken làm tròn xuống; tắt `luong_enabled` thì không đăng tin Ken mới, tin cũ vẫn mua được.
#[test]
fn ken_listings_use_their_own_range_fee_and_purse() {
    let mut cat = Catalog::sample();
    let (mut c, mut bag) = seller();
    let (c0, bag0) = (c.clone(), bag.clone());
    assert_eq!(
        list_item(&cat, &mut c, &mut bag, 0, 1, 5, Currency::XuKhoa, 0),
        Err(MarketError::NoCurrency.into())
    );
    assert_eq!(
        list_item(&cat, &mut c, &mut bag, 0, 1, 100_001, Currency::Luong, 0),
        Err(MarketError::BadPrice {
            min: "1".into(),
            max: "100.000".into(),
            currency: Currency::Luong,
        }
        .into())
    );
    assert_eq!(
        list_item(&cat, &mut c, &mut bag, 0, 1, 0, Currency::Luong, 0),
        Err(MarketError::BadPrice {
            min: "1".into(),
            max: "100.000".into(),
            currency: Currency::Luong,
        }
        .into())
    );
    cat.market.luong_enabled = false;
    assert_eq!(
        list_item(&cat, &mut c, &mut bag, 0, 1, 200, Currency::Luong, 0),
        Err(MarketError::LuongOff.into())
    );
    assert_eq!(
        (c.clone(), bag.clone()),
        (c0, bag0),
        "từ chối thì không đổi gì"
    );
    cat.market.luong_enabled = true;
    // Giá 200 Ken nằm ngoài khoảng Xu (1.000–100.000.000) nhưng trong khoảng Ken; phí đăng 1.000 Xu.
    c.luong = 7;
    let item = list_item(&cat, &mut c, &mut bag, 0, 2, 200, Currency::Luong, 0).unwrap();
    assert_eq!(
        (item.qty, c.xu, c.luong),
        (2, 500, 7),
        "phí đăng trừ Xu, không trừ Ken"
    );

    let l = Listing {
        id: 9,
        seller_id: 1,
        item: MailItem {
            item_id: 3,
            qty: 1,
            ..Default::default()
        },
        price: 200,
        currency: Currency::Luong,
        expires_at: LIST_MS,
        ..Default::default()
    };
    let text = test_translate();
    let mut buyer = Character {
        id: 2,
        xu: 1_000_000,
        luong: 199,
        ..Default::default()
    };
    let mut bag = Vec::new();
    assert_eq!(
        buy(&cat, 2, &mut buyer, &mut bag, &l, 0, text),
        Err(CommonError::NoMoney {
            currency: Currency::Luong
        }
        .into()),
        "thiếu Ken thì báo Ken, dù thừa Xu"
    );
    assert!(bag.is_empty());
    buyer.luong = 250;
    // Tắt bán Ken không chặn mua tin Ken đã đăng.
    cat.market.luong_enabled = false;
    let note = buy(&cat, 2, &mut buyer, &mut bag, &l, 0, text).unwrap();
    assert_eq!((buyer.luong, buyer.xu), (50, 1_000_000));
    assert_eq!((note.luong, note.xu), (190, 0), "phí chợ 5%: 10 Ken");
    assert_eq!(
        note.body,
        text(&MarketMail::SoldBody {
            item: "Kiếm gỗ".into(),
            qty: 1,
            price: "200".into(),
            percent: 5,
            fee: "10".into(),
            net: "190".into(),
            currency: Currency::Luong,
        })
    );
    // Phí chợ Ken riêng, làm tròn xuống: 8% của 199 = 15,92 → 15.
    cat.market.luong_fee_percent = 8;
    let l2 = Listing { price: 199, ..l };
    let note = sale_mail(&cat, &l2, text);
    assert_eq!(note.luong, 184);
}

#[test]
fn price_sort_puts_xu_before_ken() {
    let row = |id, price, currency| Listing {
        id,
        price,
        currency,
        item: MailItem {
            item_id: 3,
            qty: 1,
            ..Default::default()
        },
        ..Default::default()
    };
    let all = [
        row(1, 5_000, Currency::Xu),
        row(2, 10, Currency::Luong),
        row(3, 2_000, Currency::Xu),
        row(4, 300, Currency::Luong),
    ];
    let ids = |sort| {
        let mut v: Vec<&Listing> = all.iter().collect();
        sort_listings(&mut v, sort);
        v.iter().map(|l| l.id).collect::<Vec<_>>()
    };
    assert_eq!(ids(Sort::Newest), vec![4, 3, 2, 1]);
    assert_eq!(ids(Sort::PriceUp), vec![3, 1, 2, 4]);
    assert_eq!(ids(Sort::PriceDown), vec![1, 3, 4, 2]);
}

/// Cấu hình `market` cũ (world.toml, bản admin lưu trước khi có bán bằng Ken) không có các trường `luong_*`: đọc được, lấy
/// mặc định (bật, 1–100.000 Ken, phí chợ 5%).
#[test]
fn old_market_config_without_ken_fields_reads_with_defaults() {
    let r: MarketRules = toml::from_str(
        "list_fee = 2000\nlist_hours = 24\nfee_percent = 5\nprice_min = 1000\nprice_max = 100000000\nlistings_max = 20",
    )
    .unwrap();
    assert_eq!(r.list_fee, 2_000);
    assert_eq!(
        (
            r.luong_enabled,
            r.luong_price_min,
            r.luong_price_max,
            r.luong_fee_percent
        ),
        (true, 1, 100_000, 5)
    );
    let j: MarketRules =
        serde_json::from_str(r#"{"list_fee": 1000, "luong_enabled": false}"#).unwrap();
    assert!(!j.luong_enabled);
    assert!(
        serde_json::from_str::<MarketRules>(r#"{"luong_on": true}"#).is_err(),
        "khoá lạ vẫn bị từ chối"
    );
}
