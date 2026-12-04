use game_core::lucky::{Card, Flipped, BATCH, SINGLE};

use super::client::*;
use super::*;

fn c(item: u32, qty: u32) -> Card {
    Card {
        item,
        qty,
        locked: true,
    }
}

#[test]
fn result_reads_back() {
    let cat = Catalog::builtin();
    let board: Vec<Card> = (0..9).map(|i| c(415 + i % 3, 1 + i)).collect();
    let f = Flipped {
        mode: BATCH,
        cell: 4,
        board: board.clone(),
        rewards: vec![c(41, 1500), c(415, 2)],
        text: "Bạn nhận được: Xu khóa x1.500, Đá cấp 5 x2".into(),
    };
    let r = lucky_result(&result_body(&cat, &f)).unwrap();
    assert!(r.ok);
    assert_eq!((r.mode, r.cell), (BATCH, 4));
    assert_eq!(r.board.len(), 9);
    assert_eq!(r.board[0], (415, "Đá cấp 5".to_string(), 1, true));
    assert_eq!(
        r.rewards,
        [
            (41, "Xu khóa".to_string(), 1500, true),
            (415, "Đá cấp 5".to_string(), 2, true)
        ]
    );
    assert_eq!(r.text, crate::text::tr(&f.text));
}

#[test]
fn refusal_reads_back() {
    let r = lucky_result(&refused_body(SINGLE, 3, "Bạn không có Vé may mắn")).unwrap();
    assert!(!r.ok);
    assert_eq!((r.mode, r.cell), (SINGLE, 3));
    assert!(r.board.is_empty() && r.rewards.is_empty());
    assert_eq!(r.text, "Bạn không có Vé may mắn");
    assert_eq!(lucky_flip(1, 8), [1, 8]);
}
