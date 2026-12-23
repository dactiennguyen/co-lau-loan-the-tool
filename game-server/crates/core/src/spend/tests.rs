//! Mốc tiêu Kim (docs/rules/spend.md).

use super::*;
use crate::action::{test_translate, Notice};
use crate::items::BAG_CAPACITY;
use crate::model::{BagItem, Character};
use crate::welfare::DAY_MS;

/// 16/12/2026 10:00 giờ Việt Nam.
const T: u64 = 1_797_390_000_000;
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

/// Đợt [START, END): mốc 40 Kim (Xu khóa), mốc 120 Kim (Xu + đá khoá + đá không khoá).
fn rules() -> SpendRules {
    SpendRules {
        event_start: START,
        event_end: END,
        milestones: vec![
            milestone(
                2,
                120,
                vec![item(40, 500, true), item(417, 3, true), item(418, 1, false)],
            ),
            milestone(1, 40, vec![item(41, 5_000_000, true)]),
        ],
        ..SpendRules::default()
    }
}

fn cat_with(r: SpendRules) -> Catalog {
    let mut cat = Catalog::builtin();
    cat.spend_event = r;
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

fn player() -> Player {
    Player {
        character: Character {
            id: 7,
            name: "spender".into(),
            level: 30,
            ..Default::default()
        },
        ..Default::default()
    }
}

fn spend(cat: &Catalog, p: &mut Player, now: u64, source: &str, n: u64) {
    count(cat, p, now, source, n, test_translate());
}

fn take(cat: &Catalog, p: &mut Player, id: u32, now: u64) -> (Result<(), GameError>, Outcome) {
    let mut out = Outcome::default();
    let r = claim(cat, p, id, now, &mut out);
    (r, out)
}

fn said(n: WelfareNotice) -> Notice {
    n.into()
}

fn statuses(cat: &Catalog, p: &Player, now: u64) -> Vec<(u32, u8)> {
    view(&cat.spend_event, &p.welfare.spend, now)
        .unwrap()
        .rows
        .iter()
        .map(|r| (r.milestone.id, r.status))
        .collect()
}

#[test]
fn only_counted_sources_inside_the_event_add_up() {
    let mut r = rules();
    (r.exchange, r.snow) = (false, false);
    let cat = cat_with(r);
    let mut p = player();
    spend(&cat, &mut p, START - 1, "shop", 10);
    spend(&cat, &mut p, END, "shop", 10);
    for source in ["market", "clan", "mail_send", "exchange", "snow", "other"] {
        spend(&cat, &mut p, T, source, 10);
    }
    spend(&cat, &mut p, T, "shop", 0);
    assert_eq!(p.welfare.spend, Spend::default());
    for source in ["shop", "smith", "open", "craft"] {
        spend(&cat, &mut p, T, source, 10);
    }
    assert_eq!(progress(&cat.spend_event, &p.welfare.spend), (40, &[][..]));
    assert_eq!(statuses(&cat, &p, T), [(1, READY), (2, NOT_YET)]);
    let open = cat_with(rules());
    spend(&open, &mut p, T, "exchange", 50);
    assert_eq!(p.welfare.spend.total, 90);
    spend(&open, &mut p, T, "snow", 7);
    assert_eq!(p.welfare.spend.total, 97);
}

#[test]
fn a_milestone_is_claimed_once_into_wallet_and_bag() {
    let cat = cat_with(rules());
    let mut p = player();
    spend(&cat, &mut p, T, "shop", 100);
    assert_eq!(
        take(&cat, &mut p, 2, T).1.notices,
        [said(WelfareNotice::NotYet)]
    );
    let (r, out) = take(&cat, &mut p, 1, T);
    assert_eq!(r, Ok(()));
    assert_eq!(out.notices, [said(WelfareNotice::Claimed { n: 1 })]);
    assert!(out.character_changed && !out.bag_changed);
    assert_eq!(p.character.xu_khoa, 5_000_000);
    assert_eq!(
        take(&cat, &mut p, 1, T).1.notices,
        [said(WelfareNotice::Already)]
    );
    assert_eq!(
        take(&cat, &mut p, ALL, T).1.notices,
        [said(WelfareNotice::Nothing)]
    );
    assert_eq!(p.character.xu_khoa, 5_000_000);

    spend(&cat, &mut p, T, "smith", 20);
    let (_, out) = take(&cat, &mut p, ALL, T);
    assert!(out.bag_changed);
    assert_eq!(p.character.xu, 500);
    let bag: Vec<_> = p.bag.iter().map(|b| (b.item_id, b.qty, b.locked)).collect();
    assert_eq!(bag, [(417, 3, true), (418, 1, false)]);
    assert_eq!(statuses(&cat, &p, T), [(1, CLAIMED), (2, CLAIMED)]);
    assert!(p.outbox.is_empty());
    assert_eq!(
        take(&cat, &mut p, 9, T).0,
        Err(SpendError::NoMilestone { id: 9 }.into())
    );
}

#[test]
fn a_full_bag_keeps_the_milestone_for_later() {
    let cat = cat_with(rules());
    let mut p = player();
    p.bag = (0..BAG_CAPACITY)
        .map(|slot| BagItem {
            slot,
            item_id: 37,
            qty: 999,
            ..Default::default()
        })
        .collect();
    spend(&cat, &mut p, T, "shop", 200);
    let (_, out) = take(&cat, &mut p, ALL, T);
    assert_eq!(
        out.notices,
        [said(WelfareNotice::ClaimedSome {
            n: 1,
            skipped: 1,
            reason: Box::new(CommonError::FullBag.into()),
        })]
    );
    // Tiền của mốc bị từ chối cũng không vào ví.
    assert_eq!((p.character.xu, p.character.xu_khoa), (0, 5_000_000));
    assert_eq!(statuses(&cat, &p, T), [(1, CLAIMED), (2, READY)]);
    p.bag.clear();
    assert_eq!(take(&cat, &mut p, ALL, T).0, Ok(()));
    assert_eq!(p.character.xu, 500);
}

#[test]
fn money_over_the_cap_is_refused() {
    let cat = cat_with(rules());
    let mut p = player();
    p.character.xu_khoa = crate::data::XU_MAX;
    spend(&cat, &mut p, T, "shop", 40);
    let (r, out) = take(&cat, &mut p, 1, T);
    assert_eq!(r, Ok(()));
    assert_eq!(
        out.notices,
        [said(WelfareNotice::Refused {
            reason: Box::new(wallet::over_cap(Currency::XuKhoa).into()),
        })]
    );
    assert_eq!(statuses(&cat, &p, T)[0], (1, READY));
}

#[test]
fn unclaimed_gifts_are_mailed_once_after_the_event() {
    let cat = cat_with(rules());
    let mut p = player();
    spend(&cat, &mut p, T, "shop", 130);
    assert_eq!(take(&cat, &mut p, 1, T).0, Ok(()));
    assert_eq!(settle(&cat, &mut p, END - 1, test_translate()), 0);
    assert_eq!(settle(&cat, &mut p, END, test_translate()), 1);
    let q = &p.outbox[0];
    assert_eq!(q.at, END);
    assert_eq!(q.mail.key.as_deref(), Some(mail_key(START, 2).as_str()));
    assert_eq!(q.mail.xu, 500);
    assert_eq!(q.mail.items.len(), 2);
    assert_eq!(settle(&cat, &mut p, END + 1, test_translate()), 0);
    assert_eq!(
        take(&cat, &mut p, ALL, END).0,
        Err(SpendError::Closed.into())
    );
    assert!(view(&cat.spend_event, &p.welfare.spend, END).is_none());
}

/// Quản trị bỏ đợt đang diễn ra rồi đặt đợt mới trước khi server kịp quét: lần tiêu đầu của đợt mới trả quà đợt cũ trước.
#[test]
fn a_new_event_pays_the_old_one_before_counting_from_zero() {
    let cur = rules();
    let cat = cat_with(cur.clone());
    let mut p = player();
    spend(&cat, &mut p, T, "shop", 45);

    let mut off = SpendRules {
        event_start: 0,
        event_end: 0,
        ..cur.clone()
    };
    carry(&cur, &mut off, T + 10);
    assert_eq!(off.closed.len(), 1);
    assert_eq!(off.over(T + 10), [(START, cur.milestones.as_slice())]);
    assert!(save_warnings(&cur, &off, T + 10)[0].contains("kết thúc sớm"));

    let mut next = SpendRules {
        event_start: T + 20,
        event_end: END,
        milestones: vec![milestone(3, 10, vec![item(41, 1, true)])],
        ..off.clone()
    };
    carry(&off, &mut next, T + 15);
    assert_eq!(next.event_key(), T + 20);
    assert_eq!(next.milestone_seq, 3);
    let cat = cat_with(next);
    spend(&cat, &mut p, T + 30, "shop", 10);
    assert_eq!(p.outbox.len(), 1);
    assert_eq!(p.outbox[0].mail.xu_khoa, 5_000_000);
    assert_eq!(
        p.welfare.spend,
        Spend {
            event: T + 20,
            total: 10,
            claimed: Vec::new()
        }
    );
}

#[test]
fn editing_a_running_event_keeps_progress() {
    let cur = rules();
    let mut next = SpendRules {
        event_start: START - 5,
        event_end: END + DAY_MS,
        milestones: vec![cur.milestones[0].clone()],
        closed: vec![ClosedEvent {
            event_id: 1,
            milestones: Vec::new(),
        }],
        ..cur.clone()
    };
    carry(&cur, &mut next, T);
    assert_eq!(next.event_key(), cur.event_key());
    // Trường của server: bản gửi lên ghi gì cũng bỏ.
    assert!(next.closed.is_empty());
    let w = save_warnings(&cur, &next, T);
    assert_eq!(w.len(), 1);
    assert!(w[0].contains("Bỏ mốc 40 Kim"));
}

#[test]
fn an_ended_event_is_closed_when_a_new_one_is_saved() {
    let cur = rules();
    let mut next = SpendRules {
        event_start: END + 5,
        event_end: END + DAY_MS,
        ..cur.clone()
    };
    carry(&cur, &mut next, END + 1);
    assert_ne!(next.event_key(), cur.event_key());
    assert_eq!(next.over(END + 1), [(START, cur.milestones.as_slice())]);
    for i in 0..8 {
        let cur = next.clone();
        next.event_start = cur.event_end + 1 + i;
        next.event_end = next.event_start + DAY_MS;
        carry(&cur, &mut next, cur.event_end + 1);
    }
    // Không đợt nào bị bỏ ở đây: lúc lưu mới xét đợt cũ đã trả hết quà chưa.
    assert_eq!(next.closed.len(), 9);
    let spare: Vec<u64> = next.spare_closed().iter().map(|c| c.event_id).collect();
    assert_eq!(spare.len(), 4);
    assert_eq!(spare[0], START);
}

/// Quản trị thay mốc cho đợt sau khi đợt cũ đã hết, chưa đổi giờ: người đợt cũ không nhận thêm, cũng không mất quà.
#[test]
fn editing_an_ended_event_keeps_its_own_gifts() {
    let cur = rules();
    let cat = cat_with(cur.clone());
    let mut paid = player();
    spend(&cat, &mut paid, T, "shop", 130);
    let mut owed = paid.clone();
    assert_eq!(settle(&cat, &mut paid, END, test_translate()), 2);

    let mut next = SpendRules {
        milestones: vec![milestone(3, 10, vec![item(41, 1, true)])],
        ..cur.clone()
    };
    carry(&cur, &mut next, END + 1);
    assert_eq!(next.event_key(), cur.event_key());
    let w = save_warnings(&cur, &next, END + 1);
    assert_eq!(w.len(), 1, "{w:?}");
    assert!(w[0].contains("Đợt này đã hết"));
    assert_eq!(next.over(END + 1), [(START, cur.milestones.as_slice())]);
    assert_eq!(next.latest(), Some((START, cur.milestones.as_slice())));
    // Sửa lần nữa, cả khi xoá hết mốc, vẫn giữ bảng mốc lúc đợt hết.
    let mut empty = SpendRules {
        milestones: Vec::new(),
        ..next.clone()
    };
    carry(&next, &mut empty, END + 2);
    for r in [next.clone(), empty] {
        let cat = cat_with(r);
        let (mut a, mut b) = (paid.clone(), owed.clone());
        assert_eq!(settle(&cat, &mut a, END + 3, test_translate()), 0);
        assert_eq!(settle(&cat, &mut b, END + 3, test_translate()), 2);
    }

    // Đổi giờ sau đó là đợt mới, đợt cũ chỉ nằm trong `closed` một lần.
    let mut new = SpendRules {
        event_start: END + 10,
        event_end: END + DAY_MS,
        ..next.clone()
    };
    carry(&next, &mut new, END + 4);
    assert_ne!(new.event_key(), START);
    assert_eq!(new.over(END + 5), [(START, cur.milestones.as_slice())]);

    // Kéo dài đợt đã hết: bỏ bản chốt, đợt chạy tiếp với các mốc đang lưu.
    let mut longer = SpendRules {
        event_end: END + DAY_MS,
        ..next.clone()
    };
    carry(&next, &mut longer, END + 4);
    assert!(longer.closed.is_empty() && longer.over(END + 5).is_empty());
    assert_eq!(longer.event_key(), START);
    spend(&cat_with(longer), &mut owed, END + 6, "shop", 1);
    assert_eq!(owed.welfare.spend.total, 131);
}

#[test]
fn warnings_and_problems() {
    let cur = SpendRules::default();
    let mut r = rules();
    r.milestones[0].items = vec![item(42, 5, true)];
    (r.shop, r.smith, r.open) = (false, false, false);
    (r.craft, r.exchange, r.snow) = (false, false, false);
    let w = save_warnings(&cur, &r, T);
    assert_eq!(w.len(), 2, "{w:?}");
    r.snow = true;
    assert_eq!(save_warnings(&cur, &r, T).len(), 1);

    let mut cat = Catalog::builtin();
    cat.spend_event = SpendRules {
        event_start: END,
        event_end: START,
        milestones: vec![
            milestone(1, 0, vec![item(41, MONEY_MAX + 1, true)]),
            milestone(1, 5, Vec::new()),
        ],
        ..SpendRules::default()
    };
    let bad: Vec<String> = cat
        .problems()
        .into_iter()
        .filter(|p| p.starts_with("spend_event"))
        .collect();
    assert_eq!(bad.len(), 5, "{bad:?}");

    // Id 0 là "mọi mốc" của SpendClaim; id quá INTEGER thì database kẹp lại, mốc sẽ nhận được mãi.
    let gift = || vec![item(41, 5, true)];
    cat.spend_event = SpendRules {
        milestones: vec![
            milestone(0, 10, gift()),
            milestone(i32::MAX as u32, 20, gift()),
            milestone(i32::MAX as u32 + 1, 30, gift()),
        ],
        milestone_seq: u32::MAX,
        ..rules()
    };
    let bad = cat.problems();
    assert_eq!(bad.len(), 3, "{bad:?}");

    // Quà không chồng mà nhiều hơn số ô của túi thì không ai nhận được.
    let single = cat
        .items
        .iter()
        .map(|i| i.id)
        .find(|&i| cat.stack(i) == 1 && Currency::of_item(i).is_none());
    let gift = |qty| vec![item(single.unwrap(), qty, true)];
    cat.spend_event = SpendRules {
        milestones: vec![
            milestone(1, 10, gift(BAG_CAPACITY as u32)),
            milestone(2, 20, gift(BAG_CAPACITY as u32 + 1)),
        ],
        ..rules()
    };
    let bad = cat.problems();
    assert_eq!(bad.len(), 1, "{bad:?}");
    assert!(bad[0].contains("mốc 2"));
}

#[test]
fn view_shows_upcoming_and_running_only() {
    let r = rules();
    let s = Spend::default();
    assert_eq!(view(&r, &s, START - 1).unwrap().state, EventState::Upcoming);
    assert_eq!(view(&r, &s, START).unwrap().state, EventState::Running);
    assert!(view(&r, &s, END).is_none());
    assert!(view(&SpendRules::default(), &s, T).is_none());
    assert_eq!(next_change(&r, START - 1), Some(START));
    assert_eq!(next_change(&r, START), Some(END));
    assert_eq!(next_change(&r, END), None);
}
