use super::*;
use game_core::mail::{MailItem, SYSTEM, TITLE_MAX};

#[test]
fn long_texts_are_cut_and_keys_dedupe() {
    let mut book = MemoryMail::default();
    let m = NewMail {
        items: vec![MailItem::default(); 3],
        ..NewMail::system("ầ".repeat(150), "b")
    }
    .with_key("k");
    let sent = book.insert(7, m.clone(), 5).unwrap();
    assert_eq!(sent.title.chars().count(), TITLE_MAX);
    assert!(sent.items.is_empty(), "món số lượng 0 bị bỏ");
    assert_eq!(
        (sent.id, sent.sent_at, sent.sender.as_str()),
        (1, 5, SYSTEM)
    );
    assert_eq!(
        book.insert(7, m.clone(), 6),
        None,
        "cùng khoá: không gửi lại"
    );
    assert!(book.insert(8, m, 6).is_some(), "khoá tính theo người nhận");
}
