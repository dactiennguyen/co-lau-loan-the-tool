use super::*;
use game_core::mail::MailItem;
use game_core::market::Listing;

#[test]
fn packets_read_back() {
    let mut cat = Catalog::sample();
    let info = client::market_info(&info_body(&cat, &[1, 0, 0, 2, 0, 0, 0, 0, 5])).unwrap();
    assert_eq!(info.categories.len(), 9);
    assert_eq!(info.categories[8], (8, "Vật Dụng".into(), 5));
    assert_eq!((info.fee, info.hours, info.percent), (1_000, 24, 5));
    assert_eq!(info.max_price, 100_000_000);
    assert_eq!(
        (
            info.luong_enabled,
            info.luong_min,
            info.luong_max,
            info.luong_percent
        ),
        (true, 1, 100_000, 5),
        "bán bằng Ken mặc định bật, 1–100.000 Ken, phí chợ 5%"
    );
    // `[market]` đã sửa (khoá cấu hình `market`): gói và câu luật theo số đang chạy.
    cat.market = game_core::market::MarketRules {
        list_fee: 2_500,
        list_hours: 48,
        fee_percent: 10,
        price_min: 500,
        price_max: 9_000_000,
        listings_max: 7,
        luong_enabled: false,
        luong_price_min: 10,
        luong_price_max: 5_000,
        luong_fee_percent: 8,
    };
    let info = client::market_info(&info_body(&cat, &[0; 9])).unwrap();
    assert_eq!(
        (
            info.fee,
            info.hours,
            info.percent,
            info.min_price,
            info.max_price
        ),
        (2_500, 48, 10, 500, 9_000_000)
    );
    assert_eq!(info.per_seller, 7);
    assert_eq!(
        (
            info.luong_enabled,
            info.luong_min,
            info.luong_max,
            info.luong_percent
        ),
        (false, 10, 5_000, 8)
    );
    assert!(
        info.rules.contains("2.500 Xu")
            && info.rules.contains("48 giờ")
            && info.rules.contains("10%"),
        "{}",
        info.rules
    );
    let p = Page {
        category: MINE,
        pages: 1,
        page: 1,
        rows: vec![Listing {
            id: 3,
            seller: "An".into(),
            item: MailItem {
                item_id: 3,
                qty: 1,
                durability: 50,
                ..Default::default()
            },
            price: 9_000,
            currency: game_core::wallet::Currency::Luong,
            expires_at: 77,
            ..Default::default()
        }],
    };
    let got = client::market_page(&page_body(&cat, &p)).unwrap();
    assert_eq!((got.category, got.name.as_str()), (MINE, "Đang bán"));
    let r = &got.rows[0];
    assert_eq!(
        (
            r.id,
            r.name.as_str(),
            r.durability,
            r.max_durability,
            r.price
        ),
        (3, "Kiếm gỗ", 50, 60, 9_000)
    );
    assert_eq!(r.currency, 2, "tin Ken");
    assert_eq!(
        client::market_listed(&listed_body(3, 2, 1)),
        Some((3, 2, 1))
    );
    assert_eq!(client::market_id(&id_body(3)), Some(3));
}
