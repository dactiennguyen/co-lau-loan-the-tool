use game_core::lucky::{
    event_view, Card, EventState, Flipped, LuckyNotice, LuckyRules, Milestone, MilestoneItem,
    BATCH, SINGLE,
};
use game_core::model::Welfare;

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
        milestones: Vec::new(),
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

#[test]
fn milestone_lines_follow_the_result_text() {
    let cat = Catalog::builtin();
    let f = Flipped {
        mode: BATCH,
        cell: 0,
        board: vec![c(415, 1); 9],
        rewards: vec![c(415, 1)],
        text: "Bạn nhận được: Đá cấp 5 x1".into(),
        milestones: vec![
            LuckyNotice::Milestone { need: 20 }.into(),
            LuckyNotice::Milestone { need: 50 }.into(),
        ],
    };
    let r = lucky_result(&result_body(&cat, &f)).unwrap();
    assert_eq!(
        r.text,
        "Bạn nhận được: Đá cấp 5 x1\nĐạt mốc 20 lượt: quà đã gửi vào Hòm thư\nĐạt mốc 50 lượt: quà đã gửi vào Hòm thư"
    );
}

#[test]
fn milestones_read_back() {
    let cat = Catalog::builtin();
    let item = |item, qty, locked| MilestoneItem { item, qty, locked };
    let r = LuckyRules {
        event_start: 1_000,
        event_end: 9_000,
        event_id: 0,
        milestone_seq: 0,
        milestones: vec![
            Milestone {
                id: 7,
                need: 30,
                item: 0,
                items: vec![item(415, 2, false)],
            },
            Milestone {
                id: 3,
                need: 10,
                item: 0,
                items: vec![item(41, 5000, true), item(415, 1, true)],
            },
        ],
        ..Default::default()
    };
    let w = Welfare {
        lucky_event: 1_000,
        lucky_event_flips: 12,
        lucky_sent: vec![3],
        ..Default::default()
    };
    let m = lucky_milestones(&milestones_body(&cat, &event_view(&r, &w, 2_000))).unwrap();
    assert_eq!(
        (m.state, m.start, m.end, m.flips),
        (EventState::Running.id(), 1_000, 9_000, 12)
    );
    assert_eq!(
        m.rows,
        [
            MilestoneRow {
                id: 3,
                need: 10,
                sent: true,
                // Tiền luôn ghi khoá 0.
                items: vec![
                    (41, "Xu khóa".to_string(), 5000, false),
                    (415, "Đá cấp 5".to_string(), 1, true)
                ],
            },
            MilestoneRow {
                id: 7,
                need: 30,
                sent: false,
                items: vec![(415, "Đá cấp 5".to_string(), 2, false)],
            },
        ]
    );
    // Tắt: chỉ phần đầu, không có mốc.
    let closed = LuckyRules::default();
    let none = event_view(&closed, &w, 2_000);
    let off = lucky_milestones(&milestones_body(&cat, &none)).unwrap();
    assert_eq!(
        (off.state, off.start, off.end, off.flips, off.rows.len()),
        (0, 0, 0, 0, 0)
    );
}
