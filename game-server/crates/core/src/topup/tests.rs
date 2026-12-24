//! Mốc nạp (docs/rules/topup.md).

use super::*;
use crate::action::{test_translate, Notice};
use crate::lucky::{Milestone, MilestoneItem};
use crate::model::Character;
use crate::welfare::{WelfareNotice, CLAIMED, DAY_MS, NOT_YET};

/// 24/12/2026 10:00 giờ Việt Nam.
const T: u64 = 1_798_081_200_000;
const START: u64 = T - 3_600_000;
const END: u64 = START + 7 * DAY_MS;

fn item(item: u32, qty: u32, locked: bool) -> MilestoneItem {
    MilestoneItem { item, qty, locked }
}

fn milestone(id: u32, need: u32, items: Vec<MilestoneItem>) -> Milestone {
    Milestone {
        id,
        need,
        item: 0,
        items,
    }
}

/// Đợt [START, END): mốc 100.000 đ (Xu), mốc 500.000 đ (Xu + đá khoá).
fn rules() -> TopupRules {
    TopupRules {
        event_start: START,
        event_end: END,
        milestones: vec![
            milestone(2, 500_000, vec![item(40, 500, true), item(417, 3, true)]),
            milestone(1, 100_000, vec![item(40, 10_000, true)]),
        ],
        ..TopupRules::default()
    }
}

fn cat_with(r: TopupRules) -> Catalog {
    let mut cat = Catalog::builtin();
    cat.topup_event = r;
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

fn player() -> Player {
    Player {
        character: Character {
            id: 7,
            username: "napkim".into(),
            name: "Napkim".into(),
            level: 30,
            ..Default::default()
        },
        ..Default::default()
    }
}

fn take(
    cat: &Catalog,
    p: &mut Player,
    id: u32,
    total: u64,
    now: u64,
) -> (Result<(), GameError>, Outcome) {
    let mut out = Outcome::default();
    let r = claim(cat, p, id, total, now, &mut out);
    (r, out)
}

fn said(n: WelfareNotice) -> Notice {
    n.into()
}

fn statuses(cat: &Catalog, p: &Player, total: u64, now: u64) -> Vec<(u32, u8)> {
    view(&cat.topup_event, &p.welfare.topup, total, now)
        .unwrap()
        .rows
        .iter()
        .map(|r| (r.milestone.id, r.status))
        .collect()
}

#[test]
fn the_board_follows_the_total_and_shows_nothing_outside_the_event() {
    let cat = cat_with(rules());
    let p = player();
    // Sắp mở: chưa ai đạt, tổng 0 dù có số.
    let v = view(&cat.topup_event, &p.welfare.topup, 900_000, START - 1).unwrap();
    assert_eq!((v.state, v.total), (EventState::Upcoming, 0));
    assert!(v.rows.iter().all(|r| r.status == NOT_YET));
    assert_eq!(statuses(&cat, &p, 99_999, T), [(1, NOT_YET), (2, NOT_YET)]);
    assert_eq!(statuses(&cat, &p, 100_000, T), [(1, READY), (2, NOT_YET)]);
    assert!(view(&cat.topup_event, &p.welfare.topup, 0, END).is_none());
    assert!(view(&TopupRules::default(), &p.welfare.topup, 0, T).is_none());
    assert_eq!(next_change(&cat.topup_event, START - 1), Some(START));
    assert_eq!(next_change(&cat.topup_event, T), Some(END));
    assert_eq!(next_change(&cat.topup_event, END), None);
}

#[test]
fn a_milestone_is_claimed_once_and_only_inside_the_event() {
    let cat = cat_with(rules());
    let mut p = player();
    assert_eq!(
        take(&cat, &mut p, 1, 50_000, T).1.notices,
        [said(WelfareNotice::NotYet)]
    );
    let (r, out) = take(&cat, &mut p, 1, 120_000, T);
    assert_eq!(r, Ok(()));
    assert_eq!(out.notices, [said(WelfareNotice::Claimed { n: 1 })]);
    assert_eq!(p.character.xu, 10_000);
    assert_eq!(p.welfare.topup.claimed, [(START, 1)]);
    assert_eq!(
        take(&cat, &mut p, 1, 120_000, T).1.notices,
        [said(WelfareNotice::Already)]
    );
    assert_eq!(statuses(&cat, &p, 600_000, T), [(1, CLAIMED), (2, READY)]);
    // Nhận tất cả: chỉ mốc còn nhận được.
    let (r, out) = take(&cat, &mut p, ALL, 600_000, T);
    assert_eq!(r, Ok(()));
    assert_eq!(out.notices, [said(WelfareNotice::Claimed { n: 1 })]);
    assert_eq!(p.welfare.topup.claimed, [(START, 1), (START, 2)]);
    assert_eq!(
        take(&cat, &mut p, 9, 600_000, T).0,
        Err(TopupError::NoMilestone { id: 9 }.into())
    );
    assert_eq!(
        take(&cat, &mut p, 1, 600_000, END).0,
        Err(TopupError::Closed.into())
    );
}

#[test]
fn claims_of_events_gone_from_the_config_are_dropped() {
    let cat = cat_with(rules());
    let mut p = player();
    p.welfare.topup.claimed = vec![(START - 5, 1), (START - 5, 2)];
    // Mốc của đợt khác không tính cho đợt này.
    assert_eq!(statuses(&cat, &p, 100_000, T), [(1, READY), (2, NOT_YET)]);
    take(&cat, &mut p, 1, 100_000, T).0.unwrap();
    assert_eq!(p.welfare.topup.claimed, [(START, 1)]);
}

/// Đợt đã đóng: [START, END) với hai mốc.
fn ended() -> TopupRules {
    TopupRules {
        closed: vec![ClosedEvent {
            event_id: START,
            start: START,
            end: END,
            milestones: rules().milestones,
        }],
        ..TopupRules::default()
    }
}

#[test]
fn an_ended_event_mails_what_was_reached_but_not_claimed() {
    let cat = cat_with(ended());
    let over = cat.topup_event.over(END + 1);
    assert_eq!(over.len(), 1);
    let o = over[0];
    assert_eq!((o.event, o.start, o.end), (START, START, END));
    let mut p = player();
    p.welfare.topup.claimed = vec![(START, 1)];
    assert_eq!(
        settle(&cat, &mut p, &o, 600_000, END + 1, test_translate()),
        1
    );
    assert_eq!(p.outbox.len(), 1);
    let q = &p.outbox[0];
    assert_eq!(q.at, END + 1);
    assert_eq!(q.mail.key.as_deref(), Some(mail_key(START, 2).as_str()));
    assert_eq!((q.mail.xu, q.mail.items.len()), (500, 1));
    assert_eq!(p.welfare.topup.claimed, [(START, 1), (START, 2)]);
    // Quét lại không gửi thêm.
    assert_eq!(
        settle(&cat, &mut p, &o, 600_000, END + 2, test_translate()),
        0
    );
}

#[test]
fn a_late_credit_of_an_ended_event_is_paid_at_the_next_settle() {
    let cat = cat_with(ended());
    let o = cat.topup_event.over(END + 1)[0];
    let mut p = player();
    assert_eq!(
        settle(&cat, &mut p, &o, 150_000, END + 1, test_translate()),
        1
    );
    assert_eq!(p.welfare.topup.claimed, [(START, 1)]);
    // Giao dịch trong đợt được gán tay sau khi đợt hết: tổng lên 500.000, chỉ gửi mốc còn thiếu.
    assert_eq!(
        settle(&cat, &mut p, &o, 500_000, END + 9, test_translate()),
        1
    );
    assert_eq!(p.welfare.topup.claimed, [(START, 1), (START, 2)]);
    assert_eq!(p.outbox.len(), 2);
}

#[test]
fn closing_early_keeps_the_counted_hours_and_the_next_event_does_not_count_them_again() {
    let cur = rules();
    // Bỏ giờ khi đợt đang chạy: đóng ngay, đợt đóng đếm tới lúc bỏ.
    let mut next = TopupRules {
        event_start: 0,
        event_end: 0,
        ..rules()
    };
    carry(&cur, &mut next, T);
    assert_eq!(next.closed.len(), 1);
    let c = &next.closed[0];
    assert_eq!((c.event_id, c.start, c.end), (START, START, T));
    assert!(save_warnings(&cur, &next, T)[0].contains("Bỏ đợt đang diễn ra"));
    // Đợt mới đặt giờ bắt đầu lùi về trước: chỉ đếm từ lúc đợt cũ đóng, mã đợt mới lớn hơn.
    let mut again = TopupRules {
        event_start: START - DAY_MS,
        event_end: END,
        ..rules()
    };
    carry(&next, &mut again, T + 1);
    assert!(again.event_key() > START);
    assert_eq!(again.window(), (T, END));
    assert!(save_warnings(&next, &again, T + 1)
        .iter()
        .any(|w| w.contains("trước khi đợt trước kết thúc")));
    // Sửa đợt đang chạy: cùng mã, không đóng gì thêm.
    let mut edit = again.clone();
    edit.milestones.pop();
    carry(&again, &mut edit, T + 2);
    assert_eq!(edit.event_key(), again.event_key());
    assert_eq!(edit.closed, again.closed);
}

#[test]
fn an_ended_event_still_holding_its_hours_is_frozen_on_save() {
    let cur = rules();
    let mut next = rules();
    next.milestones.pop();
    carry(&cur, &mut next, END + 1);
    // Bảng chốt là các mốc lúc đợt hết, giờ đếm trọn đợt; bảng mốc vừa sửa không dùng cho đợt này.
    assert_eq!(next.closed.len(), 1);
    assert_eq!(next.closed[0].milestones, cur.milestones);
    assert_eq!((next.closed[0].start, next.closed[0].end), (START, END));
    let over = next.over(END + 1);
    assert_eq!(over.len(), 1);
    assert_eq!(over[0].milestones, &cur.milestones[..]);
    // Kéo dài đợt đó: bỏ bản chốt.
    let mut longer = rules();
    longer.event_end = END + DAY_MS;
    carry(&next, &mut longer, END + 2);
    assert!(longer.closed.is_empty());
    assert_eq!(longer.event_state(END + 2), EventState::Running);
}

#[test]
fn milestones_count_money_up_to_a_billion() {
    let mut r = rules();
    r.milestones[0].need = NEED_MAX;
    cat_with(r.clone());
    r.milestones[0].need = NEED_MAX + 1;
    let mut cat = Catalog::builtin();
    cat.topup_event = r;
    let p = cat.problems();
    assert!(
        p.iter()
            .any(|l| l.contains("topup_event") && l.contains("need")),
        "{p:?}"
    );
}
