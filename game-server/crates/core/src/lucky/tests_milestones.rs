//! Thưởng mốc lượt lật trong đợt sự kiện (docs/rules/lucky.md#thưởng-mốc).

use super::*;
use crate::action::test_translate;
use crate::items::BAG_CAPACITY;
use crate::model::{BagItem, Character};
use crate::welfare::DAY_MS;

/// 02/12/2026 10:00 giờ Việt Nam.
const T: u64 = 1_796_180_400_000;
/// Đợt 7 ngày bắt đầu một giờ trước `T`.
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

/// Bảng một quà Đá cấp 5 (chồng được), đợt [START, END), mốc 3 lượt (Xu khóa + đá khoá) và mốc 12 lượt (đá không khoá
/// + Ken).
fn cat_with(daily_max: u32) -> Catalog {
    let mut cat = Catalog::builtin();
    cat.lucky_flip = LuckyRules {
        ticket: TICKET,
        batch: 10,
        daily_max,
        prizes: vec![LuckyPrize {
            weight: 1,
            item: 415,
            min: 1,
            max: 1,
            locked: true,
            lock_rate: None,
        }],
        event_start: START,
        event_end: END,
        event_id: 0,
        milestone_seq: 0,
        milestones: vec![
            milestone(2, 12, vec![item(416, 2, false), item(42, 5, true)]),
            milestone(
                1,
                3,
                vec![
                    item(41, 1000, true),
                    item(415, 4, true),
                    item(40, 500, false),
                ],
            ),
        ],
    };
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

fn player(tickets: u16) -> Player {
    Player {
        character: Character {
            id: 7,
            name: "lucky".into(),
            level: 30,
            ..Default::default()
        },
        bag: vec![BagItem {
            slot: 0,
            item_id: TICKET,
            qty: tickets,
            locked: true,
            ..Default::default()
        }],
        ..Default::default()
    }
}

fn flip_at(cat: &Catalog, p: &mut Player, mode: u8, now: u64) -> Flipped {
    flip(
        cat,
        p,
        mode,
        0,
        now,
        &mut Rng::new(now),
        test_translate(),
        &mut Outcome::default(),
    )
    .unwrap()
}

fn reached(needs: &[u32]) -> Vec<Notice> {
    needs
        .iter()
        .map(|&need| LuckyNotice::Milestone { need }.into())
        .collect()
}

fn titles(p: &Player) -> Vec<String> {
    p.outbox.iter().map(|q| q.mail.title.clone()).collect()
}

#[test]
fn crossing_a_milestone_mails_its_gift_once() {
    let cat = cat_with(0);
    let mut p = player(20);
    for _ in 0..2 {
        let f = flip_at(&cat, &mut p, SINGLE, T);
        assert!(f.milestones.is_empty());
    }
    assert!(p.outbox.is_empty());
    let f = flip_at(&cat, &mut p, SINGLE, T);
    assert_eq!(f.milestones, reached(&[3]));
    assert_eq!(event_progress(&cat.lucky_flip, &p.welfare), (3, &[1][..]));
    assert_eq!(p.outbox.len(), 1);
    assert_eq!(p.outbox[0].at, T);
    // Lượt sau không gửi lại mốc đã gửi.
    p.outbox.clear();
    let f = flip_at(&cat, &mut p, SINGLE, T + 1);
    assert!(f.milestones.is_empty() && p.outbox.is_empty());
    assert_eq!(p.welfare.lucky_event_flips, 4);
}

#[test]
fn milestone_mail_carries_money_and_items_with_their_lock() {
    let cat = cat_with(0);
    let m = &cat.lucky_flip.milestones[1];
    let mail = milestone_mail(&cat, START, m, test_translate());
    assert_eq!(
        mail.key.as_deref(),
        Some(format!("lucky:{START}:1").as_str())
    );
    assert_eq!(mail.sender, "mail.sender []");
    assert_eq!(mail.title, r#"lucky.milestone_title [("need", "3")]"#);
    assert_eq!(mail.body, r#"lucky.milestone_body [("need", "3")]"#);
    // Tiền vào tiền của thư, khoá của tiền bị bỏ qua.
    assert_eq!((mail.xu, mail.xu_khoa, mail.luong), (500, 1000, 0));
    assert_eq!(mail.items.len(), 1);
    assert_eq!(
        (
            mail.items[0].item_id,
            mail.items[0].qty,
            mail.items[0].locked
        ),
        (415, 4, true)
    );

    let mail = milestone_mail(&cat, START, &cat.lucky_flip.milestones[0], test_translate());
    assert_eq!((mail.xu, mail.xu_khoa, mail.luong), (0, 0, 5));
    assert_eq!(
        (
            mail.items[0].item_id,
            mail.items[0].qty,
            mail.items[0].locked
        ),
        (416, 2, false)
    );
}

#[test]
fn batch_can_cross_two_milestones_at_once() {
    let cat = cat_with(0);
    let mut p = player(30);
    flip_at(&cat, &mut p, SINGLE, T);
    flip_at(&cat, &mut p, SINGLE, T);
    // 2 + 10 = 12: vượt mốc 3 và mốc 12 trong một lần bấm, mốc thấp trước.
    let f = flip_at(&cat, &mut p, BATCH, T);
    assert_eq!(f.milestones, reached(&[3, 12]));
    assert_eq!(
        titles(&p),
        [
            r#"lucky.milestone_title [("need", "3")]"#,
            r#"lucky.milestone_title [("need", "12")]"#
        ]
    );
    assert_eq!(
        event_progress(&cat.lucky_flip, &p.welfare),
        (12, &[1, 2][..])
    );
}

#[test]
fn stopped_batch_counts_only_real_flips() {
    // Trang bị không chồng: còn 3 ô trống → Lật x10 dừng sau 3 lượt; chỉ 3 lượt được đếm (đủ mốc 3, chưa tới 12).
    let mut cat = cat_with(0);
    cat.lucky_flip.prizes[0].item = 48;
    let mut p = player(10);
    p.bag.extend((1..BAG_CAPACITY - 3).map(|slot| BagItem {
        slot,
        item_id: 3,
        qty: 1,
        ..Default::default()
    }));
    let f = flip_at(&cat, &mut p, BATCH, T);
    assert_eq!(f.rewards.len(), 3);
    assert_eq!(f.milestones, reached(&[3]));
    assert_eq!(p.welfare.lucky_event_flips, 3);
}

#[test]
fn refused_flip_counts_nothing() {
    let cat = cat_with(0);
    let mut p = player(1);
    let mut out = Outcome::default();
    assert!(flip(
        &cat,
        &mut p,
        BATCH,
        0,
        T,
        &mut Rng::new(1),
        test_translate(),
        &mut out
    )
    .is_err());
    assert_eq!(event_progress(&cat.lucky_flip, &p.welfare), (0, &[][..]));
}

#[test]
fn flips_outside_the_event_do_not_count() {
    let cat = cat_with(0);
    let mut p = player(30);
    flip_at(&cat, &mut p, BATCH, START - 1);
    assert_eq!(p.welfare.lucky_event, 0);
    // `event_end` không thuộc đợt.
    flip_at(&cat, &mut p, BATCH, END);
    assert_eq!(event_progress(&cat.lucky_flip, &p.welfare), (0, &[][..]));
    assert!(p.outbox.is_empty());
    flip_at(&cat, &mut p, SINGLE, START);
    assert_eq!(event_progress(&cat.lucky_flip, &p.welfare), (1, &[][..]));
    flip_at(&cat, &mut p, SINGLE, END - 1);
    assert_eq!(p.welfare.lucky_event_flips, 2);
}

#[test]
fn a_new_event_starts_from_zero() {
    let mut cat = cat_with(0);
    let mut p = player(30);
    flip_at(&cat, &mut p, BATCH, T);
    assert_eq!(event_progress(&cat.lucky_flip, &p.welfare), (10, &[1][..]));
    // Đợt sau (event_start khác): người chơi đếm lại từ 0, mốc 3 gửi lại cho đợt mới với khoá mới.
    let next = END + DAY_MS;
    cat.lucky_flip.event_start = next;
    cat.lucky_flip.event_end = next + 7 * DAY_MS;
    assert_eq!(event_progress(&cat.lucky_flip, &p.welfare), (0, &[][..]));
    p.outbox.clear();
    for _ in 0..3 {
        flip_at(&cat, &mut p, SINGLE, next + 10);
    }
    assert_eq!(event_progress(&cat.lucky_flip, &p.welfare), (3, &[1][..]));
    assert_eq!(p.welfare.lucky_event, next);
    assert_eq!(p.outbox.len(), 1);
    assert_eq!(p.outbox[0].mail.key, Some(mail_key(next, 1)));
}

#[test]
fn editing_need_mid_event_does_not_resend() {
    let mut cat = cat_with(0);
    let mut p = player(30);
    for _ in 0..3 {
        flip_at(&cat, &mut p, SINGLE, T);
    }
    assert_eq!(p.outbox.len(), 1);
    p.outbox.clear();
    // Mốc 1 đổi need 3 → 5: đã gửi theo id, không gửi lại khi vượt 5.
    cat.lucky_flip.milestones[1].need = 5;
    for _ in 0..2 {
        flip_at(&cat, &mut p, SINGLE, T);
    }
    assert!(p.outbox.is_empty());
    // Mốc 2 hạ need 12 → 4 (dưới số đã lật): gửi ở lượt kế tiếp.
    cat.lucky_flip.milestones[0].need = 4;
    let f = flip_at(&cat, &mut p, SINGLE, T);
    assert_eq!(f.milestones, reached(&[4]));
    assert_eq!(
        event_progress(&cat.lucky_flip, &p.welfare),
        (6, &[1, 2][..])
    );
}

#[test]
fn view_shows_progress_and_sent_flags() {
    let cat = cat_with(0);
    let r = &cat.lucky_flip;
    let mut p = player(30);
    let v = event_view(r, &p.welfare, START - 1);
    assert_eq!(
        (v.state, v.start, v.end, v.flips),
        (EventState::Upcoming, START, END, 0)
    );
    assert_eq!(
        v.rows.iter().map(|m| m.milestone.need).collect::<Vec<_>>(),
        [3, 12]
    );
    for _ in 0..3 {
        flip_at(&cat, &mut p, SINGLE, T);
    }
    let v = event_view(r, &p.welfare, T);
    assert_eq!((v.state, v.flips), (EventState::Running, 3));
    assert_eq!(
        v.rows.iter().map(|m| m.sent).collect::<Vec<_>>(),
        [true, false]
    );
    assert_eq!(event_view(r, &p.welfare, END).state, EventState::Ended);

    let mut off = cat.clone();
    off.lucky_flip.milestones.clear();
    let v = event_view(&off.lucky_flip, &p.welfare, T);
    assert_eq!(
        (v.state, v.start, v.end, v.flips, v.rows.len()),
        (EventState::Off, 0, 0, 0, 0)
    );
    assert_eq!(EventState::Ended.id(), 3);
}

#[test]
fn milestone_config_problems() {
    let base = cat_with(0);
    let check = |edit: &dyn Fn(&mut LuckyRules), want: &str| {
        let mut cat = base.clone();
        edit(&mut cat.lucky_flip);
        let p = cat.problems();
        assert!(p.contains(&want.to_string()), "{want}: {p:?}");
    };
    check(
        &|r| r.event_end = r.event_start,
        "lucky_flip: event_end phải sau event_start (cả hai 0 là không đặt đợt)",
    );
    check(
        &|r| r.event_start = 0,
        "lucky_flip: event_end phải sau event_start (cả hai 0 là không đặt đợt)",
    );
    check(&|r| r.milestones[0].id = 1, "lucky_flip: mốc 1: id trùng");
    check(
        &|r| r.milestones[0].need = 3,
        "lucky_flip: mốc 1: need 3 trùng mốc khác",
    );
    check(
        &|r| r.milestones[0].need = 0,
        "lucky_flip: mốc 2: need cần 1–1000000",
    );
    check(
        &|r| r.milestones[0].items.clear(),
        "lucky_flip: mốc 2: cần 1–10 món",
    );
    check(
        &|r| r.milestones[0].items[0].item = 999_999,
        "lucky_flip: mốc 2: món 999999 không có",
    );
    check(
        &|r| r.milestones[0].items[0].qty = 1000,
        "lucky_flip: mốc 2: món 416 cần 1 ≤ qty ≤ 999",
    );
    check(
        &|r| r.milestones[0].items[1].qty = 1_000_001,
        "lucky_flip: mốc 2: món 42 cần 1 ≤ qty ≤ 1000000",
    );
    check(
        &|r| r.milestones[0].items.push(item(416, 1, false)),
        "lucky_flip: mốc 2: món 416 khai hai lần",
    );
    check(
        &|r| {
            r.milestones = (1..=21)
                .map(|i| milestone(i, i, vec![item(41, 1, true)]))
                .collect()
        },
        "lucky_flip: tối đa 20 mốc",
    );
    // Cả hai 0: không đặt đợt, mốc tắt, không lỗi; trò lật vẫn chạy.
    let mut off = base.clone();
    off.lucky_flip.event_start = 0;
    off.lucky_flip.event_end = 0;
    assert!(off.problems().is_empty());
    assert!(!off.lucky_flip.events_on());
    let mut p = player(5);
    flip_at(&off, &mut p, SINGLE, T);
    assert_eq!(p.welfare.lucky_event_flips, 0);
}

#[test]
fn warns_when_daily_max_makes_a_milestone_unreachable() {
    // Đợt 09:00 02/12 → 09:00 09/12 chạm 8 ngày lịch VN × 1 lượt mỗi ngày = 8 lượt: mốc 12 không đạt được.
    let cat = cat_with(1);
    assert_eq!(cat.lucky_flip.event_days(), 8);
    assert_eq!(
        warnings(&cat.lucky_flip),
        ["lucky_flip: mốc 2 (12 lượt) không đạt được: đợt 8 ngày × tối đa 1 lượt mỗi ngày = 8 lượt"]
    );
    assert!(warnings(&cat_with(2).lucky_flip).is_empty());
    assert!(warnings(&cat_with(0).lucky_flip).is_empty());
}

#[test]
fn settle_mails_milestones_lowered_or_added_mid_event() {
    let mut cat = cat_with(0);
    let mut p = player(30);
    for _ in 0..5 {
        flip_at(&cat, &mut p, SINGLE, T);
    }
    p.outbox.clear();
    // Không có mốc nào đến hạn: không đổi gì (server khỏi ghi).
    let before = p.clone();
    assert!(!settle_due(&cat.lucky_flip, &p.welfare, T));
    assert!(settle_event(&cat, &mut p, T, test_translate()).is_empty());
    assert_eq!(p, before);
    // Quản trị hạ mốc 2 từ 12 xuống 4 và thêm mốc 3 cần 5 lượt: gửi ngay, không cộng lượt.
    cat.lucky_flip.milestones[0].need = 4;
    cat.lucky_flip
        .milestones
        .push(milestone(3, 5, vec![item(41, 10, true)]));
    assert!(settle_due(&cat.lucky_flip, &p.welfare, T + 1));
    let n = settle_event(&cat, &mut p, T + 1, test_translate());
    assert_eq!(n, reached(&[4, 5]));
    assert_eq!(
        event_progress(&cat.lucky_flip, &p.welfare),
        (5, &[1, 2, 3][..])
    );
    assert_eq!(
        p.outbox
            .iter()
            .map(|q| q.mail.key.clone())
            .collect::<Vec<_>>(),
        [Some(mail_key(START, 2)), Some(mail_key(START, 3))]
    );
    assert!(p.outbox.iter().all(|q| q.at == T + 1));
    // Lần sau không gửi lại.
    p.outbox.clear();
    assert!(!settle_due(&cat.lucky_flip, &p.welfare, T + 2));
    assert!(settle_event(&cat, &mut p, T + 2, test_translate()).is_empty());
    assert!(p.outbox.is_empty());
}

#[test]
fn settle_only_while_the_event_runs_and_only_for_the_current_event() {
    let mut cat = cat_with(0);
    let mut p = player(30);
    for _ in 0..5 {
        flip_at(&cat, &mut p, SINGLE, T);
    }
    p.outbox.clear();
    cat.lucky_flip.milestones[0].need = 4;
    // Đợt đã kết thúc: không gửi.
    let before = p.clone();
    assert!(!settle_due(&cat.lucky_flip, &p.welfare, END));
    assert!(settle_event(&cat, &mut p, END, test_translate()).is_empty());
    assert_eq!(p, before);
    // Đợt mới: số lượt của đợt cũ không tính, không gửi gì và không đổi gì.
    let next = END + DAY_MS;
    cat.lucky_flip.event_start = next;
    cat.lucky_flip.event_end = next + 7 * DAY_MS;
    assert!(!settle_due(&cat.lucky_flip, &p.welfare, next + 1));
    assert!(settle_event(&cat, &mut p, next + 1, test_translate()).is_empty());
    assert_eq!(p, before);
}

/// docs/rules/lucky.md#mã-đợt-và-mã-mốc: sửa giờ của đợt đang chạy giữ mã đợt (bản cũ chưa có mã: mã là `event_start`
/// cũ), nên số lượt và mốc đã gửi không mất, không gửi lại thư.
#[test]
fn editing_the_running_event_times_keeps_progress_and_sent_milestones() {
    let mut cat = cat_with(0);
    let mut p = player(30);
    for _ in 0..5 {
        flip_at(&cat, &mut p, SINGLE, T);
    }
    assert_eq!(p.outbox.len(), 1, "mốc 3 lượt đã gửi");
    p.outbox.clear();
    let cur = cat.lucky_flip.clone();
    let mut next = cur.clone();
    next.event_start = START - 3_600_000;
    next.event_end = END + DAY_MS;
    carry(&cur, &mut next, T);
    assert_eq!(next.event_id, START, "giữ mã cũ (event_start cũ)");
    cat.lucky_flip = next;
    assert_eq!(event_progress(&cat.lucky_flip, &p.welfare), (5, &[1][..]));
    flip_at(&cat, &mut p, SINGLE, T + 1);
    assert!(p.outbox.is_empty(), "không gửi lại mốc 3 lượt");
    assert_eq!(event_progress(&cat.lucky_flip, &p.welfare), (6, &[1][..]));
    // Sửa lần nữa: vẫn mã đó.
    let cur = cat.lucky_flip.clone();
    let mut next = cur.clone();
    next.event_start = START;
    carry(&cur, &mut next, T + 2);
    assert_eq!(next.event_id, START);
    // Đủ mốc 12: khoá thư theo mã đợt.
    cat.lucky_flip = next;
    for _ in 0..6 {
        flip_at(&cat, &mut p, SINGLE, T + 3);
    }
    assert_eq!(
        p.outbox
            .iter()
            .map(|q| q.mail.key.clone())
            .collect::<Vec<_>>(),
        [Some(mail_key(START, 2))]
    );
}

/// Mã đợt: đợt đã hết mà đợt mới bắt đầu từ giờ kết thúc cũ trở đi là đợt mới (mã = giờ bắt đầu mới, luôn lớn hơn mã cũ);
/// kéo dài đợt đã hết là cùng đợt; bỏ đợt thì giữ mã cuối; trước đó không có đợt thì mã là giờ bắt đầu.
#[test]
fn carry_starts_a_new_event_only_after_the_old_one_ended() {
    let cur = cat_with(0).lucky_flip;
    let next_of = |start: u64, end: u64, now: u64| {
        let mut n = cur.clone();
        n.event_start = start;
        n.event_end = end;
        carry(&cur, &mut n, now);
        n.event_id
    };
    let later = END + DAY_MS;
    assert_eq!(
        next_of(later, later + DAY_MS, END),
        later,
        "đợt cũ đã hết: đợt mới"
    );
    assert_eq!(
        next_of(END, later, END + 1),
        END,
        "bắt đầu đúng lúc đợt cũ hết: đợt mới"
    );
    assert_eq!(
        next_of(START, later, END + 1),
        START,
        "kéo dài đợt đã hết: cùng đợt"
    );
    assert_eq!(
        next_of(later, later + DAY_MS, T),
        START,
        "đợt chưa hết: dời sang sau vẫn là đợt đó"
    );
    assert_eq!(next_of(0, 0, T), START, "bỏ đợt: giữ mã cuối");
    let mut off = cur.clone();
    off.event_start = 0;
    off.event_end = 0;
    let mut n = cur.clone();
    n.event_start = later;
    carry(&off, &mut n, T);
    assert_eq!(n.event_id, later, "trước đó không có đợt");
    // Đợt cũ đã có mã: giữ đúng mã đó.
    let mut coded = cur.clone();
    coded.event_id = 42;
    let mut n = coded.clone();
    n.event_start = START + 1;
    carry(&coded, &mut n, T);
    assert_eq!(n.event_id, 42);
    // Đợt cũ bị dời sớm hơn (mã START, giờ [START − 2 ngày, START − 1 ngày)), đã hết; đợt mới bắt đầu đúng START: mã lớn
    // hơn mã cũ, không trùng.
    let mut moved = cur.clone();
    moved.event_id = START;
    moved.event_start = START - 2 * DAY_MS;
    moved.event_end = START - DAY_MS;
    let mut n = moved.clone();
    n.event_start = START;
    n.event_end = END;
    carry(&moved, &mut n, START - DAY_MS);
    assert_eq!(n.event_id, START + 1);
    // Bỏ đợt (giữ mã START), rồi đặt đợt bắt đầu sớm hơn START: vẫn lấy mã lớn hơn START.
    let mut cleared = cur.clone();
    cleared.event_id = START;
    cleared.event_start = 0;
    cleared.event_end = 0;
    let mut n = cur.clone();
    n.event_start = START - DAY_MS;
    carry(&cleared, &mut n, T);
    assert_eq!(n.event_id, START + 1);
    assert_eq!(
        cleared.event_state(T),
        EventState::Off,
        "bỏ đợt mà còn mã: vẫn tắt"
    );
}

/// `milestone_seq` giữ id mốc lớn nhất từng có, không giảm khi xoá mốc; mốc mang lại id của mốc đã xoá (cùng đợt) thì
/// cảnh báo.
#[test]
fn milestone_seq_never_shrinks_and_reused_ids_warn() {
    let cur = cat_with(0).lucky_flip;
    assert_eq!(cur.top_milestone_id(), 2);
    // Xoá mốc id 2 (cao nhất): seq vẫn 2.
    let mut next = cur.clone();
    next.milestones.retain(|m| m.id != 2);
    carry(&cur, &mut next, T);
    assert_eq!(next.milestone_seq, 2);
    assert!(save_warnings(&cur, &next, T).is_empty());
    // Bản sau đó thêm lại id 2 (như admin cũ lấy lớn nhất + 1): cảnh báo.
    let cur = next;
    let mut next = cur.clone();
    next.milestones
        .push(milestone(2, 200, vec![item(41, 10, true)]));
    carry(&cur, &mut next, T);
    assert_eq!(next.milestone_seq, 2);
    let w = save_warnings(&cur, &next, T);
    assert_eq!(w.len(), 1, "{w:?}");
    assert!(w[0].contains("id 2"), "{w:?}");
    // Id mới thật (3): không cảnh báo, seq lên 3.
    let mut next = cur.clone();
    next.milestones
        .push(milestone(3, 200, vec![item(41, 10, true)]));
    carry(&cur, &mut next, T);
    assert_eq!(next.milestone_seq, 3);
    assert!(save_warnings(&cur, &next, T).is_empty());
    // Đợt mới: id cũ dùng lại không sao (mốc đã gửi được quên).
    let mut next = cur.clone();
    next.event_start = END + DAY_MS;
    next.event_end = END + 2 * DAY_MS;
    next.milestones
        .push(milestone(2, 200, vec![item(41, 10, true)]));
    carry(&cur, &mut next, END);
    assert!(save_warnings(&cur, &next, END).is_empty());
    // Bỏ đợt chưa kết thúc: cảnh báo; đợt đã hết thì không.
    let mut off = cur.clone();
    off.event_start = 0;
    off.event_end = 0;
    carry(&cur, &mut off, T);
    let w = save_warnings(&cur, &off, T);
    assert_eq!(w.len(), 1, "{w:?}");
    assert!(w[0].contains("đếm lại từ 0"), "{w:?}");
    assert!(save_warnings(&cur, &off, END).is_empty());
}
