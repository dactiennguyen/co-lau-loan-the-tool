use super::*;
use game_core::items::Grant;
use game_core::mail::MailItem;

const SYSTEM: &str = "Hệ Thống";

#[test]
fn packets_read_back() {
    let cat = Catalog::sample();
    let m = Mail {
        id: 6273,
        title: "Quà Alpha Test Ngày 1".into(),
        body: "Chào mừng Sứ Quân".into(),
        sender: SYSTEM.into(),
        sent_at: 1_000,
        expires_at: Some(2_000),
        xu_khoa: 1_000_000,
        items: vec![MailItem::grant(&cat, Grant::locked(7, 1))],
        ..Default::default()
    };
    let h = client::mail_new(&new_body(&m, 2_000)).unwrap();
    assert_eq!(
        (h.id, h.has_gift, h.claimed, h.read, h.expired, h.expires_at),
        (6273, true, false, false, true, 2_000)
    );
    assert_eq!(
        client::mail_list(&list_body(std::slice::from_ref(&m), 0)).unwrap()[0].id,
        6273
    );
    let c = client::mail_content(&content_body(&cat, &m, 0)).unwrap();
    assert_eq!(
        (c.xu_khoa, c.body.as_str()),
        (1_000_000, "Chào mừng Sứ Quân")
    );
    assert_eq!(
        (c.items[0].name.as_str(), c.items[0].qty, c.items[0].locked),
        ("Tăng Kinh Nghiệm", 1, true)
    );
    assert_eq!(client::mail_result(&result_body(9, true)), Some((9, true)));
    assert_eq!(client::mail_unread(&unread_body(true)), Some(true));
}
