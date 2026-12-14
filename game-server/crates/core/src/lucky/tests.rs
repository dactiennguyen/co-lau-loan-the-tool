use super::*;
use crate::action::test_translate;
use crate::items::BAG_CAPACITY;
use crate::model::{BagItem, Character};
use crate::welfare::DAY_MS;

/// 02/12/2026 10:00 giờ Việt Nam.
const T: u64 = 1_796_180_400_000;

/// Bảng nhỏ, cố định cho test (không theo số đặt tạm của world.toml).
fn cat_with(prizes: Vec<LuckyPrize>, daily_max: u32) -> Catalog {
    let mut cat = Catalog::builtin();
    cat.lucky_flip = LuckyRules {
        ticket: TICKET,
        batch: 10,
        daily_max,
        prizes,
        ..Default::default()
    };
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

fn prize(weight: u32, item: u32, min: u32, max: u32) -> LuckyPrize {
    LuckyPrize {
        weight,
        item,
        min,
        max,
        locked: true,
        lock_rate: None,
    }
}

fn stones() -> Catalog {
    cat_with(vec![prize(1, 415, 1, 1), prize(1, 416, 2, 2)], 0)
}

fn player(tickets: u16) -> Player {
    let mut p = Player {
        character: Character {
            id: 7,
            name: "lucky".into(),
            level: 30,
            ..Default::default()
        },
        ..Default::default()
    };
    if tickets > 0 {
        p.bag.push(BagItem {
            slot: 0,
            item_id: TICKET,
            qty: tickets,
            locked: true,
            ..Default::default()
        });
    }
    p
}

fn count(p: &Player, item: u32) -> u32 {
    items::count(&p.bag, item)
}

#[test]
fn builtin_table_is_valid_and_sells_tickets() {
    let cat = Catalog::builtin();
    let r = &cat.lucky_flip;
    assert!(r.enabled());
    assert_eq!(r.ticket, 39);
    assert_eq!(cat.item_name(39), "Vé may mắn");
    let luong = cat.shops.iter().find(|s| s.id == 8).unwrap();
    let row = luong.rows.iter().find(|row| row.item == 39).unwrap();
    // Giá chủ game chọn (admin production 12/12); trước đó 5 Ken.
    assert_eq!((row.slot, row.price), (306, 1));
}

#[test]
fn deal_is_nine_cards_from_the_table() {
    let cat = stones();
    let mut rng = Rng::new(1);
    let board = deal(&cat.lucky_flip, &mut rng);
    assert_eq!(board.len(), CELLS as usize);
    for c in &board {
        assert!(matches!((c.item, c.qty), (415, 1) | (416, 2)), "{c:?}");
        assert!(c.locked);
    }
}

#[test]
fn single_flip_costs_one_ticket_and_gives_the_chosen_card() {
    let cat = stones();
    let mut p = player(3);
    let mut out = Outcome::default();
    let mut rng = Rng::new(5);
    let mut again = rng.clone();
    let want = deal(&cat.lucky_flip, &mut again);
    let f = flip(
        &cat,
        &mut p,
        SINGLE,
        4,
        T,
        &mut rng,
        test_translate(),
        &mut out,
    )
    .unwrap();
    assert_eq!(f.board, want);
    assert_eq!(f.rewards, vec![want[4]]);
    assert_eq!(count(&p, TICKET), 2);
    assert_eq!(count(&p, want[4].item), want[4].qty);
    let got = p.bag.iter().find(|b| b.item_id == want[4].item).unwrap();
    assert!(got.locked);
    let name = cat.item_name(want[4].item);
    assert_eq!(
        f.text,
        Notice::from(LuckyNotice::Received {
            list: vec![LuckyRow {
                name: Name::Text(name),
                qty: want[4].qty.to_string(),
            }]
            .into()
        })
    );
    assert!(out.bag_changed && out.character_changed);
    assert_eq!(flips_today(&p.welfare, T), 1);
}

#[test]
fn batch_flips_ten_times_on_the_same_cell() {
    let cat = stones();
    let mut p = player(12);
    let mut out = Outcome::default();
    let mut rng = Rng::new(9);
    let mut again = rng.clone();
    let boards: Vec<Vec<Card>> = (0..10).map(|_| deal(&cat.lucky_flip, &mut again)).collect();
    let f = flip(
        &cat,
        &mut p,
        BATCH,
        8,
        T,
        &mut rng,
        test_translate(),
        &mut out,
    )
    .unwrap();
    assert_eq!(f.rewards.len(), 10);
    assert_eq!(f.board, boards[9]);
    for (r, b) in f.rewards.iter().zip(&boards) {
        assert_eq!(*r, b[8]);
    }
    assert_eq!(count(&p, TICKET), 2);
    let ones = f.rewards.iter().filter(|c| c.item == 415).count() as u32;
    let twos = f.rewards.iter().filter(|c| c.item == 416).count() as u32;
    assert_eq!(count(&p, 415), ones);
    assert_eq!(count(&p, 416), twos * 2);
    assert_eq!(flips_today(&p.welfare, T), 10);
    // Lịch sử đập, mở: Lật x10 là một dòng, tốn 10 vé, quà gộp theo món, không có tỉ lệ.
    let log = f.action(&cat);
    assert_eq!(
        (log.kind, log.item, log.rate, log.roll),
        (crate::history::ActionKind::Lucky, TICKET, None, None)
    );
    assert_eq!(
        log.materials,
        [crate::history::ActionItem::plain(TICKET, 10)]
    );
    let mut got: Vec<(u32, u32)> = log.received.iter().map(|r| (r.item, r.qty)).collect();
    got.sort();
    let mut want = vec![(415, ones), (416, twos * 2)];
    want.retain(|&(_, q)| q > 0);
    assert_eq!(got, want);
}

#[test]
fn not_enough_tickets_is_refused_without_change() {
    let cat = stones();
    let ticket = || "Vé may mắn".to_string();
    for (tickets, mode, want) in [
        (0, SINGLE, LuckyError::NoTicket { ticket: ticket() }),
        (
            9,
            BATCH,
            LuckyError::NeedTickets {
                need: 10,
                ticket: ticket(),
            },
        ),
    ] {
        let mut p = player(tickets);
        let before = p.clone();
        let e = flip(
            &cat,
            &mut p,
            mode,
            0,
            T,
            &mut Rng::new(1),
            test_translate(),
            &mut Outcome::default(),
        )
        .unwrap_err();
        assert_eq!(e, GameError::from(want));
        assert_eq!(p, before);
    }
}

#[test]
fn bad_cell_mode_and_closed_event() {
    let cat = stones();
    let mut p = player(5);
    let mut out = Outcome::default();
    assert_eq!(
        flip(
            &cat,
            &mut p,
            SINGLE,
            9,
            T,
            &mut Rng::new(1),
            test_translate(),
            &mut out
        )
        .unwrap_err(),
        GameError::from(LuckyError::Pick)
    );
    assert_eq!(
        flip(
            &cat,
            &mut p,
            2,
            0,
            T,
            &mut Rng::new(1),
            test_translate(),
            &mut out
        )
        .unwrap_err(),
        GameError::from(LuckyError::BadMode)
    );
    let closed = cat_with(Vec::new(), 0);
    assert_eq!(
        flip(
            &closed,
            &mut p,
            SINGLE,
            0,
            T,
            &mut Rng::new(1),
            test_translate(),
            &mut out
        )
        .unwrap_err(),
        GameError::from(LuckyError::Closed)
    );
    assert_eq!(count(&p, TICKET), 5);
}

#[test]
fn full_bag_refuses_the_first_flip_and_stops_a_batch() {
    let cat = cat_with(vec![prize(1, 415, 1, 1)], 0);
    // Túi đầy món khác, chỉ ô vé: lượt đầu không nhận được Đá (vé còn nên không trống ô).
    let mut p = player(20);
    p.bag.extend((1..BAG_CAPACITY).map(|slot| BagItem {
        slot,
        item_id: 3,
        qty: 1,
        ..Default::default()
    }));
    let before = p.clone();
    let e = flip(
        &cat,
        &mut p,
        SINGLE,
        0,
        T,
        &mut Rng::new(1),
        test_translate(),
        &mut Outcome::default(),
    )
    .unwrap_err();
    assert_eq!(e, GameError::from(crate::action::CommonError::FullBag));
    assert_eq!(p, before);

    // Còn một ô trống: Đá cấp 5 chồng lên nhau nên cả 10 lượt vào một ô.
    p.bag.retain(|b| b.slot != 41);
    let mut out = Outcome::default();
    let f = flip(
        &cat,
        &mut p,
        BATCH,
        0,
        T,
        &mut Rng::new(1),
        test_translate(),
        &mut out,
    )
    .unwrap();
    assert_eq!(f.rewards.len(), 10);
    assert_eq!(count(&p, 415), 10);
    assert!(out.notices.is_empty());
}

#[test]
fn batch_stops_when_items_stop_fitting() {
    // Trang bị không chồng: mỗi lượt một ô. Còn 3 ô trống → 3 lượt rồi dừng.
    let cat = cat_with(vec![prize(1, 48, 1, 1)], 0);
    assert_eq!(cat.stack(48), 1);
    let mut p = player(10);
    p.bag.extend((1..BAG_CAPACITY - 3).map(|slot| BagItem {
        slot,
        item_id: 3,
        qty: 1,
        ..Default::default()
    }));
    let mut out = Outcome::default();
    let f = flip(
        &cat,
        &mut p,
        BATCH,
        2,
        T,
        &mut Rng::new(3),
        test_translate(),
        &mut out,
    )
    .unwrap();
    assert_eq!(f.rewards.len(), 3);
    assert_eq!(count(&p, TICKET), 7);
    assert_eq!(count(&p, 48), 3);
    assert_eq!(
        out.notices,
        [Notice::from(LuckyNotice::Stopped {
            reason: Box::new(crate::action::CommonError::FullBag.into()),
            after: 3
        })]
    );
    assert_eq!(flips_today(&p.welfare, T), 3);
}

#[test]
fn money_prizes_go_to_the_wallet() {
    let cat = cat_with(vec![prize(1, 41, 1500, 1500)], 0);
    let mut p = player(2);
    let f = flip(
        &cat,
        &mut p,
        SINGLE,
        0,
        T,
        &mut Rng::new(1),
        test_translate(),
        &mut Outcome::default(),
    )
    .unwrap();
    assert_eq!(p.character.xu_khoa, 1500);
    assert_eq!(
        f.text,
        Notice::from(LuckyNotice::Received {
            list: vec![LuckyRow {
                name: Name::Money(Currency::XuKhoa),
                qty: "1.500".into(),
            }]
            .into()
        })
    );
    assert_eq!(count(&p, TICKET), 1);
    assert!(p.bag.iter().all(|b| b.item_id == TICKET));
}

#[test]
fn daily_limit_counts_vietnam_days() {
    let cat = cat_with(vec![prize(1, 415, 1, 1)], 3);
    let mut p = player(30);
    let mut out = Outcome::default();
    flip(
        &cat,
        &mut p,
        SINGLE,
        0,
        T,
        &mut Rng::new(1),
        test_translate(),
        &mut out,
    )
    .unwrap();
    flip(
        &cat,
        &mut p,
        SINGLE,
        0,
        T,
        &mut Rng::new(2),
        test_translate(),
        &mut out,
    )
    .unwrap();
    assert_eq!(
        flip(
            &cat,
            &mut p,
            BATCH,
            0,
            T,
            &mut Rng::new(3),
            test_translate(),
            &mut out
        )
        .unwrap_err(),
        GameError::from(LuckyError::DailyFull { max: 3 })
    );
    flip(
        &cat,
        &mut p,
        SINGLE,
        0,
        T,
        &mut Rng::new(4),
        test_translate(),
        &mut out,
    )
    .unwrap();
    assert_eq!(
        flip(
            &cat,
            &mut p,
            SINGLE,
            0,
            T,
            &mut Rng::new(5),
            test_translate(),
            &mut out
        )
        .unwrap_err(),
        GameError::from(LuckyError::DailyFull { max: 3 })
    );
    // 00:00 giờ Việt Nam hôm sau: về 0.
    let tomorrow = crate::welfare::next_reset(T);
    assert_eq!(flips_today(&p.welfare, tomorrow), 0);
    assert_eq!(flips_today(&p.welfare, tomorrow - 1), 3);
    flip(
        &cat,
        &mut p,
        SINGLE,
        0,
        tomorrow + DAY_MS / 2,
        &mut Rng::new(6),
        test_translate(),
        &mut out,
    )
    .unwrap();
    assert_eq!(flips_today(&p.welfare, tomorrow + DAY_MS / 2), 1);
}

#[test]
fn received_list_merges_names_like_the_client() {
    let cat = Catalog::builtin();
    let c = |item, qty| Card {
        item,
        qty,
        locked: true,
    };
    assert_eq!(received_list(&cat, &[]), List::Empty);
    let row = |name, qty: &str| LuckyRow {
        name,
        qty: qty.into(),
    };
    assert_eq!(
        received_list(&cat, &[c(415, 1), c(41, 1000), c(415, 2), c(41, 2000)]),
        vec![
            row(Name::Text("Đá cấp 5".into()), "3"),
            row(Name::Money(Currency::XuKhoa), "3.000")
        ]
        .into()
    );
}

#[test]
fn config_problems() {
    let mut cat = stones();
    cat.lucky_flip.batch = 0;
    cat.lucky_flip.prizes.push(prize(1, 999_999, 1, 1));
    cat.lucky_flip.prizes.push(prize(1, 415, 3, 2));
    cat.lucky_flip.prizes.push(prize(1, 41, 1, 2_000_000));
    let p = cat.problems();
    assert!(
        p.contains(&"lucky_flip: batch cần 1–10".to_string()),
        "{p:?}"
    );
    assert!(
        p.contains(&"lucky_flip: quà 999999 không có".to_string()),
        "{p:?}"
    );
    assert!(
        p.contains(&"lucky_flip: quà 415 cần 1 ≤ min ≤ max ≤ 999".to_string()),
        "{p:?}"
    );
    assert!(
        p.contains(&"lucky_flip: quà 41 cần 1 ≤ min ≤ max ≤ 1000000".to_string()),
        "{p:?}"
    );
    let mut zero = stones();
    zero.lucky_flip.prizes = vec![prize(0, 415, 1, 1)];
    assert_eq!(zero.problems(), ["lucky_flip: tổng weight phải > 0"]);
}

fn prize_lock(item: u32, lock_rate: Option<u16>, locked: bool) -> LuckyPrize {
    LuckyPrize {
        lock_rate,
        locked,
        ..prize(1, item, 1, 1)
    }
}

#[test]
fn prize_lock_rate_overrides_locked() {
    assert_eq!(prize_lock(415, None, true).lock(), 10_000);
    assert_eq!(prize_lock(415, None, false).lock(), 0);
    assert_eq!(prize_lock(415, Some(0), true).lock(), 0);
    assert_eq!(prize_lock(415, Some(10_000), false).lock(), 10_000);
    assert_eq!(prize_lock(415, Some(3_000), true).lock(), 3_000);
}

#[test]
fn a_middle_lock_rate_rolls_once_per_card_and_the_bag_matches_the_card() {
    let cat = cat_with(vec![prize_lock(415, Some(3_000), true)], 0);
    let mut rng = Rng::new(9);
    let mut locked = 0;
    for _ in 0..200 {
        locked += deal(&cat.lucky_flip, &mut rng)
            .iter()
            .filter(|c| c.locked)
            .count();
    }
    // 30% của 1 800 ô.
    assert!((450..=630).contains(&locked), "{locked}");

    let mut p = player(10);
    let mut out = Outcome::default();
    let f = flip(
        &cat,
        &mut p,
        BATCH,
        0,
        T,
        &mut Rng::new(4),
        test_translate(),
        &mut out,
    )
    .unwrap();
    let want = f.rewards.iter().filter(|c| c.locked).count() as u32;
    let in_bag = |l: bool| -> u32 {
        p.bag
            .iter()
            .filter(|b| b.item_id == 415 && b.locked == l)
            .map(|b| b.qty as u32)
            .sum()
    };
    assert_eq!((in_bag(true), in_bag(false)), (want, 10 - want));
}

#[test]
fn always_and_never_lock_rates_do_not_change_the_random_sequence() {
    let base = cat_with(vec![prize(1, 415, 1, 3), prize(1, 416, 1, 3)], 0);
    let free = cat_with(
        vec![
            LuckyPrize {
                lock_rate: Some(0),
                ..prize(1, 415, 1, 3)
            },
            LuckyPrize {
                lock_rate: Some(10_000),
                ..prize(1, 416, 1, 3)
            },
        ],
        0,
    );
    let a = deal(&base.lucky_flip, &mut Rng::new(3));
    let b = deal(&free.lucky_flip, &mut Rng::new(3));
    let strip = |v: &[Card]| v.iter().map(|c| (c.item, c.qty)).collect::<Vec<_>>();
    assert_eq!(strip(&a), strip(&b));
    assert!(b.iter().all(|c| c.locked == (c.item == 416)));
}

#[test]
fn config_checks_the_prize_lock_rate() {
    let mut cat = stones();
    cat.lucky_flip
        .prizes
        .push(prize_lock(417, Some(10_001), true));
    cat.lucky_flip
        .prizes
        .push(prize_lock(41, Some(5_000), true));
    let p = cat.problems();
    assert!(
        p.contains(&"lucky_flip: quà 417 lock_rate 0–10000".to_string()),
        "{p:?}"
    );
    assert!(
        p.contains(&"lucky_flip: quà 41 là tiền (vào ví), bỏ lock_rate".to_string()),
        "{p:?}"
    );
}

#[test]
fn history_keeps_unlocked_flips_apart() {
    let cat = cat_with(vec![prize_lock(415, Some(5_000), true)], 0);
    let mut p = player(10);
    let f = flip(
        &cat,
        &mut p,
        BATCH,
        0,
        T,
        &mut Rng::new(4),
        test_translate(),
        &mut Outcome::default(),
    )
    .unwrap();
    let locked = f.rewards.iter().filter(|c| c.locked).count() as u32;
    assert!(locked > 0 && locked < 10, "{locked}");
    let log: Vec<(u32, u32, bool)> = f
        .action(&cat)
        .received
        .iter()
        .map(|r| (r.item, r.qty, r.locked))
        .collect();
    let mut want = vec![(415, locked, true), (415, 10 - locked, false)];
    if !f.rewards[0].locked {
        want.reverse();
    }
    assert_eq!(log, want);
}
