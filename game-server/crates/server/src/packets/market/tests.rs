use super::*;
use game_core::mail::MailItem;
use game_core::market::Listing;

#[test]
fn packets_read_back() {
    let cat = Catalog::sample();
    let info = client::market_info(&info_body(&[1, 0, 0, 2, 0, 0, 0, 0, 5])).unwrap();
    assert_eq!(info.categories.len(), 9);
    assert_eq!(info.categories[8], (8, "Vật Dụng".into(), 5));
    assert_eq!((info.fee, info.hours, info.percent), (1_000, 24, 5));
    assert_eq!(info.max_price, 100_000_000);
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
    assert_eq!(
        client::market_listed(&listed_body(3, 2, 1)),
        Some((3, 2, 1))
    );
    assert_eq!(client::market_id(&id_body(3)), Some(3));
}
