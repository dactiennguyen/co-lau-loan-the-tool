//! Sự kiện Noel (docs/rules/snow.md).

use super::*;
use crate::action::{test_translate, Notice};
use crate::model::{BagItem, Character};
use crate::spend::SpendError;
use crate::wallet::Currency;
use crate::welfare::{WelfareNotice, CLAIMED, DAY_MS, NOT_YET};

/// 16/12/2026 10:00 giờ Việt Nam.
const T: u64 = 1_797_390_000_000;
const START: u64 = T - 3_600_000;
const END: u64 = START + 14 * DAY_MS;
const CLOSE: u64 = END + 3 * DAY_MS;

const RED: u32 = 823;
const GREEN: u32 = 824;
const TOKEN: u32 = 821;
const SNOW: u32 = 822;

/// Bản world.toml với đợt [START, END).
fn cat() -> Catalog {
    with(|_| ())
}

fn with(edit: impl FnOnce(&mut SnowRules)) -> Catalog {
    let mut cat = Catalog::builtin();
    cat.snow_event.enabled = true;
    cat.snow_event.event_start = START;
    cat.snow_event.event_end = END;
    edit(&mut cat.snow_event);
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

/// Đứng cạnh Cây Thông Noel, túi có `items`.
fn player(cat: &Catalog, items: &[(u32, u16)]) -> Player {
    let npc = &cat.snow_event.npc;
    let (x, y) = npc.feet();
    Player {
        character: Character {
            id: 7,
            name: "noel".into(),
            level: 30,
            map: npc.map,
            x,
            y,
            xu_khoa: 1_000_000,
            luong: 100,
            ..Default::default()
        },
        bag: items
            .iter()
            .enumerate()
            .map(|(i, &(item_id, qty))| BagItem {
                slot: i as u8,
                item_id,
                qty,
                locked: true,
                ..Default::default()
            })
            .collect(),
        ..Default::default()
    }
}

fn have(p: &Player, item: u32) -> u32 {
    items::count(&p.bag, item)
}

fn run(
    p: &mut Player,
    f: impl FnOnce(&mut Player, Translate, &mut Outcome) -> Result<(), GameError>,
) -> (Result<(), GameError>, Outcome) {
    let mut out = Outcome::default();
    let before = p.clone();
    let r = f(p, test_translate(), &mut out);
    if r.is_err() {
        *p = before; // như Store::update_player
    }
    (r, out)
}

#[test]
fn world_toml_is_off_and_valid_until_the_owner_sets_the_time() {
    let cat = Catalog::builtin();
    let r = &cat.snow_event;
    assert!(!r.enabled, "công tắc mặc định tắt");
    assert_eq!(r.phase(T), Phase::Off);
    assert!(r.npc_at(T).is_none() && view(r, &Snow::default(), T).is_none());
    assert_eq!(r.recipes.len(), 2);
    assert!(save_warnings(r, &cat, T).is_empty());
    // Hai hộp mở được, không ra món nào ngoài bảng vật phẩm.
    for b in [RED, GREEN] {
        assert_eq!(
            crate::open::def(&cat, b).map(|o| o.total_weight()),
            Some(10_000)
        );
    }
}

#[test]
fn phases_follow_the_clock() {
    let cat = cat();
    let r = &cat.snow_event;
    for (now, phase, next) in [
        (START - 1, Phase::Upcoming, Some(START)),
        (START, Phase::Running, Some(END)),
        (END, Phase::Cleanup, Some(CLOSE)),
        (CLOSE, Phase::Ended, None),
    ] {
        assert_eq!((r.phase(now), r.next_change(now)), (phase, next));
        assert_eq!(r.npc_at(now).is_some(), phase.visible());
    }
}

#[test]
fn crafting_takes_materials_and_the_fee_and_gives_locked_boxes() {
    let cat = cat();
    let mut p = player(&cat, &[(819, 5), (818, 3), (817, 2)]);
    let (r, out) = run(&mut p, |p, t, o| craft(&cat, p, RED, 2, T, t, o));
    assert_eq!(r, Ok(()));
    assert!(out.bag_changed && out.character_changed);
    assert_eq!(p.character.xu_khoa, 980_000);
    assert_eq!([819, 818, 817, RED].map(|i| have(&p, i)), [3, 1, 0, 2]);
    assert!(p.bag.iter().all(|b| b.item_id != RED || b.locked));

    let (r, _) = run(&mut p, |p, t, o| craft(&cat, p, RED, 1, T, t, o));
    let lack = SnowError::Lack {
        item: "Người Tuyết Đỏ".into(),
        need: 1,
        have: 0,
    };
    assert_eq!(r, Err(lack.into()));
    assert_eq!(have(&p, 819), 3, "thiếu một món thì không mất món nào");
    let (r, _) = run(&mut p, |p, t, o| craft(&cat, p, 744, 1, T, t, o));
    assert_eq!(r, Err(SnowError::NoRecipe.into()));

    let mut poor = player(&cat, &[(819, 5), (818, 3), (817, 2)]);
    poor.character.xu_khoa = 9_999;
    let (r, _) = run(&mut poor, |p, t, o| craft(&cat, p, RED, 1, T, t, o));
    let currency = Currency::XuKhoa;
    assert_eq!(r, Err(CommonError::NoMoney { currency }.into()));
}

#[test]
fn one_craft_makes_at_most_a_thousand_boxes_and_costs_nothing_when_the_bag_is_full() {
    let cat = cat();
    let mut p = player(&cat, &[(819, 1503), (818, 1503), (817, 1503)]);
    p.character.xu_khoa = 15_000_000;
    let mut full = p.clone();
    let (r, _) = run(&mut p, |p, t, o| craft(&cat, p, RED, u16::MAX, T, t, o));
    assert_eq!(r, Ok(()));
    assert_eq!(
        [819, 818, 817, RED].map(|i| have(&p, i)),
        [503, 503, 503, 1000]
    );
    assert_eq!(p.character.xu_khoa, 5_000_000);
    let mut stacks: Vec<u16> = p
        .bag
        .iter()
        .filter(|b| b.item_id == RED)
        .map(|b| b.qty)
        .collect();
    stacks.sort_unstable();
    assert_eq!(stacks, [1, 999], "một ô chứa 999");

    // Chế xong vẫn không có ô nào cho hộp: không mất gì.
    let cap = items::capacity(&full.character);
    while items::give(&cat, &mut full, &[Grant::locked(744, 999)]) {}
    assert!(full.bag.len() >= cap as usize);
    let before = full.clone();
    let (r, _) = run(&mut full, |p, t, o| craft(&cat, p, RED, 1000, T, t, o));
    assert_eq!(r, Err(CommonError::FullBag.into()));
    assert_eq!(have(&full, 819), have(&before, 819));
    assert_eq!(full.character.xu_khoa, 15_000_000);
}

#[test]
fn each_box_has_its_own_craft_limit_for_the_whole_round() {
    let cat = with(|r| {
        r.recipes[0].limit = 5;
        r.recipes[1].limit = 0;
    });
    let goods = [819, 818, 817, 820, TOKEN].map(|i| (i, 100));
    let mut p = player(&cat, &goods);
    assert_eq!(
        run(&mut p, |p, t, o| craft(&cat, p, RED, 3, T, t, o)).0,
        Ok(())
    );
    let over = |have| {
        Err(SnowError::CraftLimit {
            item: "Hộp Quà Tuyết Đỏ".into(),
            have,
            max: 5,
        }
        .into())
    };
    let (r, _) = run(&mut p, |p, t, o| craft(&cat, p, RED, 3, T, t, o));
    assert_eq!(r, over(3));
    assert_eq!(
        (have(&p, RED), have(&p, 817)),
        (3, 97),
        "quá giới hạn thì không mất gì"
    );
    assert_eq!(
        run(&mut p, |p, t, o| craft(&cat, p, RED, 2, T, t, o)).0,
        Ok(())
    );
    // Hôm sau, và cả lúc đã mở hết hộp, vẫn tính là đã chế đủ.
    items::remove(&mut p.bag, RED, 5);
    let next = T + DAY_MS;
    assert_eq!(
        run(&mut p, |p, t, o| craft(&cat, p, RED, 1, next, t, o)).0,
        over(5)
    );
    // Hộp kia không giới hạn, không chung số với hộp này.
    assert_eq!(
        run(&mut p, |p, t, o| craft(&cat, p, GREEN, 50, T, t, o)).0,
        Ok(())
    );
    assert_eq!(p.welfare.snow.crafted, [(RED, 5), (GREEN, 50)]);
    let red = CraftLimit {
        item: RED,
        crafted: 5,
        max: 5,
    };
    assert_eq!(limits(&cat.snow_event, &p.welfare.snow, T), [red]);
    assert!(limits(&cat.snow_event, &p.welfare.snow, CLOSE).is_empty());
    // Đợt mới đếm lại từ 0.
    let mut later = cat.clone();
    (later.snow_event.event_start, later.snow_event.event_end) = (CLOSE, CLOSE + DAY_MS);
    let again = limits(&later.snow_event, &p.welfare.snow, CLOSE);
    assert_eq!(again, [CraftLimit { crafted: 0, ..red }]);
}

/// Bản sửa lưu trong database trước khi có `limit` (production) vẫn đọc được và nhận giới hạn mặc định.
#[test]
fn a_saved_recipe_without_a_limit_gets_the_default_one() {
    let mut v = serde_json::to_value(&cat().snow_event).unwrap();
    v["recipes"][0].as_object_mut().unwrap().remove("limit");
    let r: SnowRules = serde_json::from_value(v).unwrap();
    assert_eq!(r.recipes[0].limit, 1000);
}

#[test]
fn a_limit_below_a_milestone_warns_and_a_huge_one_is_refused() {
    let on = cat().snow_event;
    let low = with(|r| r.recipes[0].limit = 499);
    let warned = save_warnings(&on, &low, T);
    assert_eq!(warned.len(), 1, "{warned:?}");
    assert!(warned[0].contains("499 hộp, ít hơn mốc 500 hộp"));
    assert_eq!(limit_warnings(&low), warned, "lúc khởi động cũng báo");
    let free = with(|r| r.recipes[0].limit = 0);
    assert!(limit_warnings(&free).is_empty() && limit_warnings(&cat()).is_empty());
    let mut huge = cat();
    huge.snow_event.recipes[0].limit = 100_001;
    assert_eq!(huge.problems().len(), 1);
}

#[test]
fn every_action_needs_the_npc_and_an_open_event() {
    let cat = cat();
    let mut p = player(&cat, &[(819, 5), (818, 3), (817, 2), (SNOW, 3)]);
    p.character.x += 400;
    let (r, _) = run(&mut p, |p, t, o| craft(&cat, p, RED, 1, T, t, o));
    assert!(matches!(
        r,
        Err(GameError::Common(CommonError::TalkCloser { .. }))
    ));
    let mut p = player(&cat, &[(819, 5), (818, 3), (817, 2), (SNOW, 3)]);
    // Ngày thu dọn: chế, đắp được; nhận và mua Hoa Tuyết thì không.
    let late = END + 1;
    assert_eq!(
        run(&mut p, |p, t, o| craft(&cat, p, RED, 1, late, t, o)).0,
        Ok(())
    );
    assert_eq!(
        run(&mut p, |p, t, o| build(&cat, p, 1, late, t, o)).0,
        Ok(())
    );
    let closed: Result<(), GameError> = Err(SnowError::Closed.into());
    assert_eq!(
        run(&mut p, |p, t, o| take_free(&cat, p, late, t, o)).0,
        closed
    );
    assert_eq!(run(&mut p, |p, t, o| buy(&cat, p, 1, late, t, o)).0, closed);
    assert_eq!(
        run(&mut p, |p, t, o| craft(&cat, p, RED, 1, CLOSE, t, o)).0,
        closed
    );
}

#[test]
fn tokens_are_free_once_a_day_bought_within_the_cap_and_come_with_daily_quests() {
    let cat = cat();
    let mut p = player(&cat, &[]);
    assert_eq!(run(&mut p, |p, t, o| take_free(&cat, p, T, t, o)).0, Ok(()));
    assert_eq!(
        run(&mut p, |p, t, o| take_free(&cat, p, T, t, o)).0,
        Err(SnowError::FreeTaken.into())
    );
    assert_eq!(run(&mut p, |p, t, o| buy(&cat, p, 10, T, t, o)).0, Ok(()));
    assert_eq!((have(&p, TOKEN), p.character.luong), (15, 90));
    assert_eq!(
        run(&mut p, |p, t, o| buy(&cat, p, 3, T, t, o)).0,
        Err(SnowError::BuyLimit { left: 2 }.into())
    );
    let mut out = Outcome::default();
    for _ in 0..5 {
        quest_rewarded(&cat, &mut p, T, test_translate(), &mut out);
    }
    assert_eq!(have(&p, TOKEN), 18, "chỉ 3 nhiệm vụ đầu ngày");
    // Hôm sau nhận lại từ đầu.
    let next = T + DAY_MS;
    assert_eq!(
        run(&mut p, |p, t, o| take_free(&cat, p, next, t, o)).0,
        Ok(())
    );
    let s = &p.welfare.snow;
    assert_eq!((s.quests, s.bought, s.free_taken), (0, 0, true));
}

#[test]
fn opened_boxes_count_and_roll_snow_blocks_until_the_event_closes() {
    let cat = with(|r| r.recipes[1].snow_percent = 100.0);
    let mut p = player(&cat, &[]);
    let open = |p: &mut Player, item, n, now| {
        let mut out = Outcome::default();
        opened(&cat, p, item, n, 9, now, test_translate(), &mut out);
        out
    };
    open(&mut p, 744, 5, T);
    assert_eq!(p.welfare.snow, Snow::default(), "rương khác không tính");
    let out = open(&mut p, GREEN, 4, T);
    assert!(out.bag_changed);
    assert_eq!((p.welfare.snow.boxes, have(&p, SNOW)), (4, 4));
    open(&mut p, RED, 6, END + 1);
    assert_eq!(p.welfare.snow.boxes, 10);
    open(&mut p, GREEN, 6, CLOSE);
    assert_eq!((p.welfare.snow.boxes, have(&p, SNOW)), (10, 4));
    assert_eq!(p.welfare.snow.opened, [(GREEN, 4), (RED, 6)]);
}

#[test]
fn each_box_has_its_own_milestone_table() {
    let cat = cat();
    let mut p = player(&cat, &[]);
    p.welfare.snow = Snow {
        event: START,
        boxes: 150,
        opened: vec![(RED, 120), (GREEN, 30)],
        ..Snow::default()
    };
    let v = view(&cat.snow_event, &p.welfare.snow, T).unwrap();
    let tables: Vec<_> = v
        .box_tables()
        .iter()
        .map(|t| {
            let rows: Vec<_> = t.rows.iter().map(|r| (r.milestone.id, r.status)).collect();
            (t.item, t.opened, rows)
        })
        .collect();
    let row = |id, status| (id, status);
    assert_eq!(
        tables,
        [
            (
                RED,
                120,
                vec![
                    row(1, READY),
                    row(2, READY),
                    row(3, NOT_YET),
                    row(4, NOT_YET),
                    row(5, NOT_YET)
                ]
            ),
            (
                GREEN,
                30,
                vec![
                    row(6, NOT_YET),
                    row(7, NOT_YET),
                    row(8, NOT_YET),
                    row(9, NOT_YET),
                    row(10, NOT_YET)
                ]
            ),
        ],
        "150 hộp cả hai loại nhưng Tuyết Xanh mới 30"
    );
    let (r, _) = run(&mut p, |p, t, o| claim(&cat, p, Track::Boxes, ALL, T, t, o));
    assert_eq!(r, Ok(()));
    assert_eq!(p.welfare.snow.box_claimed, [1, 2]);
    let (r, out) = run(&mut p, |p, t, o| claim(&cat, p, Track::Boxes, 6, T, t, o));
    assert_eq!(r, Ok(()));
    assert_eq!(out.notices, [Notice::from(WelfareNotice::NotYet)]);
    assert_eq!(p.welfare.snow.box_claimed, [1, 2]);
}

#[test]
fn a_box_table_must_name_a_box_of_the_recipes() {
    let problems = |edit: fn(&mut SnowRules)| {
        let mut cat = cat();
        edit(&mut cat.snow_event);
        cat.problems()
    };
    assert_eq!(
        problems(|r| r.box_milestones[0].item = 744),
        ["snow_event.box_milestones: mốc 1: item 744 không phải hộp nào của bảng này"]
    );
    assert_eq!(
        problems(|r| r.build_milestones[0].item = RED),
        ["snow_event.build_milestones: mốc 1: item 823 không phải hộp nào của bảng này"]
    );
    assert_eq!(
        problems(|r| r.box_milestones[1].need = r.box_milestones[0].need),
        ["snow_event.box_milestones: mốc 2: need 50 trùng mốc khác"]
    );
    assert!(
        problems(|r| r.box_milestones[5].need = r.box_milestones[0].need).is_empty(),
        "hai hộp được trùng số cần"
    );
    // Giới hạn số mốc đếm theo từng bảng hộp, như trang admin.
    fn grow(r: &mut SnowRules, item: u32, upto: usize) {
        let base = r
            .box_milestones
            .iter()
            .find(|m| m.item == item)
            .unwrap()
            .clone();
        let mut id = r.box_seq;
        while r.box_milestones.iter().filter(|m| m.item == item).count() < upto {
            id += 1;
            r.box_milestones.push(Milestone {
                id,
                need: 1000 + id,
                ..base.clone()
            });
        }
        r.box_seq = id;
    }
    assert!(
        problems(|r| {
            grow(r, RED, 20);
            grow(r, GREEN, 20);
        })
        .is_empty(),
        "mỗi hộp 20 mốc, cả hai 40"
    );
    assert_eq!(
        problems(|r| grow(r, RED, 21)),
        ["snow_event.box_milestones: hộp 823 tối đa 20 mốc"]
    );
}

#[test]
fn a_full_bag_sends_snow_blocks_by_mail() {
    let cat = with(|r| r.recipes[0].snow_percent = 100.0);
    let cap = items::capacity(&Character::default());
    let mut p = player(&cat, &vec![(411, 999); cap as usize]);
    let mut out = Outcome::default();
    opened(&cat, &mut p, RED, 3, 1, T, test_translate(), &mut out);
    assert_eq!(have(&p, SNOW), 0);
    let got: Vec<_> = p.outbox[0]
        .mail
        .items
        .iter()
        .map(|i| (i.item_id, i.qty))
        .collect();
    assert_eq!(got, [(SNOW, 3)]);
    // Lần sau là thư khác, không bị chống trùng bỏ mất.
    opened(&cat, &mut p, RED, 3, 1, T, test_translate(), &mut out);
    assert_ne!(p.outbox[0].mail.key, p.outbox[1].mail.key);
}

#[test]
fn building_stops_at_the_last_milestone() {
    let cat = cat();
    let mut p = player(&cat, &[(SNOW, 60)]);
    assert_eq!(cat.snow_event.build_top(), 50);
    assert_eq!(run(&mut p, |p, t, o| build(&cat, p, 99, T, t, o)).0, Ok(()));
    assert_eq!((p.welfare.snow.built, have(&p, SNOW)), (50, 10));
    assert_eq!(
        run(&mut p, |p, t, o| build(&cat, p, 1, T, t, o)).0,
        Err(SnowError::BuildDone.into())
    );
}

#[test]
fn milestones_are_claimed_once_per_track() {
    let cat = cat();
    let mut p = player(&cat, &[(SNOW, 20)]);
    let mut out = Outcome::default();
    opened(&cat, &mut p, RED, 50, 3, T, test_translate(), &mut out);
    run(&mut p, |p, t, o| build(&cat, p, 5, T, t, o)).0.unwrap();
    let xu = p.character.xu_khoa;
    let (r, out) = run(&mut p, |p, t, o| claim(&cat, p, Track::Boxes, 1, T, t, o));
    assert_eq!(r, Ok(()));
    assert_eq!(out.notices, [Notice::from(WelfareNotice::Claimed { n: 1 })]);
    assert_eq!((p.character.xu_khoa - xu, have(&p, 416)), (100_000, 5));
    let (_, out) = run(&mut p, |p, t, o| claim(&cat, p, Track::Boxes, 1, T, t, o));
    assert_eq!(out.notices, [Notice::from(WelfareNotice::Already)]);
    let v = view(&cat.snow_event, &p.welfare.snow, T).unwrap();
    let first = |t: Track| {
        v.rows[t.id() as usize][..2]
            .iter()
            .map(|r| r.status)
            .collect::<Vec<_>>()
    };
    assert_eq!(first(Track::Boxes), [CLAIMED, NOT_YET]);
    assert_eq!(first(Track::Build), [READY, NOT_YET]);
    let (r, _) = run(&mut p, |p, t, o| claim(&cat, p, Track::Build, ALL, T, t, o));
    assert_eq!(r, Ok(()));
    assert_eq!(p.welfare.snow.build_claimed, [1]);
    let (r, _) = run(&mut p, |p, t, o| claim(&cat, p, Track::Build, 99, T, t, o));
    assert_eq!(r, Err(SnowError::NoMilestone { id: 99 }.into()));
    assert_ne!(r, Err(SpendError::NoMilestone { id: 99 }.into()));
}

#[test]
fn unclaimed_gifts_are_mailed_after_the_cleanup_days() {
    let cat = cat();
    let mut p = player(&cat, &[]);
    p.welfare.snow = Snow {
        event: START,
        boxes: 120,
        opened: vec![(RED, 120)],
        built: 5,
        box_claimed: vec![1],
        ..Snow::default()
    };
    let t = test_translate();
    assert_eq!(settle(&cat, &mut p, END, t), 0, "còn ngày thu dọn");
    assert_eq!(settle(&cat, &mut p, CLOSE, t), 2);
    let keys: Vec<_> = p
        .outbox
        .iter()
        .map(|q| q.mail.key.clone().unwrap())
        .collect();
    assert_eq!(
        keys,
        [
            mail_key(START, Track::Boxes, 2),
            mail_key(START, Track::Build, 1)
        ]
    );
    assert_eq!(settle(&cat, &mut p, CLOSE, t), 0);
}

#[test]
fn a_new_round_pays_the_old_one_first_and_starts_from_zero() {
    let old = cat();
    let mut next = old.snow_event.clone();
    (next.event_start, next.event_end) = (CLOSE + DAY_MS, CLOSE + 5 * DAY_MS);
    next.box_milestones.truncate(1);
    next.name = "Sự kiện mới".into();
    carry(&old.snow_event, &mut next, CLOSE + 1);
    assert_eq!(next.box_seq, 10);
    assert_eq!(next.closed.len(), 1);
    assert_eq!(next.closed[0].name, "Sự kiện Noel");
    let mut cat = old.clone();
    cat.snow_event = next;
    let mut p = player(&cat, &[]);
    p.welfare.snow = Snow {
        event: START,
        boxes: 130,
        opened: vec![(RED, 130)],
        ..Snow::default()
    };
    let now = CLOSE + DAY_MS + 5;
    let mut out = Outcome::default();
    opened(&cat, &mut p, RED, 2, 3, now, test_translate(), &mut out);
    let mails: Vec<_> = p.outbox.iter().filter(|q| q.mail.key.is_some()).collect();
    assert_eq!(mails.len(), 2, "mốc 50, 100 theo bảng của đợt cũ");
    assert!(mails[0].mail.title.contains("Sự kiện Noel"));
    let s = &p.welfare.snow;
    assert_eq!((s.event, s.boxes), (cat.snow_event.event_key(), 2));
}

#[test]
fn moving_the_end_of_a_running_round_keeps_the_count() {
    let old = cat().snow_event;
    let mut next = old.clone();
    next.event_end += DAY_MS;
    carry(&old, &mut next, T);
    assert_eq!(next.event_key(), old.event_key());
    assert!(next.closed.is_empty());
}

/// Công tắc tắt giữa đợt: trong game như không có sự kiện, số đã làm còn nguyên, hết giờ vẫn trả quà.
#[test]
fn the_switch_hides_the_round_without_ending_it() {
    let on = cat().snow_event;
    let mut cat = with(|r| r.enabled = false);
    carry(&on, &mut cat.snow_event, T);
    let off = cat.snow_event.clone();
    assert_eq!((off.event_key(), off.closed.len()), (on.event_key(), 0));
    assert_eq!((off.phase(T), off.next_change(T)), (Phase::Off, None));
    assert!(off.npc_at(T).is_none());
    assert_eq!(save_warnings(&on, &cat, T).len(), 1);

    let mut p = player(&cat, &[(RED, 1)]);
    begin(&cat, &mut p, T, test_translate());
    p.welfare.snow.boxes = 49;
    opened(
        &cat,
        &mut p,
        RED,
        1,
        1,
        T,
        test_translate(),
        &mut Outcome::default(),
    );
    assert_eq!(p.welfare.snow.boxes, 49, "mở hộp khi tắt không tính mốc");

    assert!(off.over(CLOSE - 1).is_empty());
    assert_eq!(off.over(CLOSE).len(), 1, "tắt rồi vẫn trả quà khi hết đợt");
    let mut back = on.clone();
    carry(&off, &mut back, T);
    assert_eq!(back.event_key(), on.event_key(), "bật lại là đợt cũ");
}

#[test]
fn drops_stop_at_the_daily_cap_and_outside_the_event() {
    let cat = with(|r| {
        r.map_drops.percent = 100.0;
        r.map_drops.per_day = 3;
        r.ln_drops.percent = 100.0;
        r.ln_drops.per_day = 1;
    });
    let map_mob = cat
        .mobs
        .iter()
        .find(|m| !crate::luyen_nguc::floor_mob(&cat, m.id))
        .unwrap();
    let ln_mob = cat
        .mobs
        .iter()
        .find(|m| crate::luyen_nguc::floor_mob(&cat, m.id))
        .unwrap();
    let mut p = player(&cat, &[]);
    let mut rng = Rng::new(5);
    let mut roll = |p: &mut Player, mob, now| {
        roll_drop(&cat, p, mob, now, &mut rng, test_translate()).map(|d| d.item_id)
    };
    assert_eq!(roll(&mut p, map_mob, START - 1), None);
    for _ in 0..3 {
        assert!([817, 818, 819].contains(&roll(&mut p, map_mob, T).unwrap()));
    }
    assert_eq!(roll(&mut p, map_mob, T), None);
    assert_eq!(roll(&mut p, ln_mob, T), Some(820));
    assert_eq!(roll(&mut p, ln_mob, T), None);
    assert!(roll(&mut p, map_mob, T + DAY_MS).is_some());
    assert_eq!(roll(&mut p, map_mob, END), None);
}

#[test]
fn a_drop_has_its_quantity_and_lock_and_never_passes_the_daily_cap() {
    let drops = |min, max, unlocked| {
        let cat = with(|r| {
            r.map_drops.percent = 100.0;
            r.map_drops.per_day = 100;
            for i in &mut r.map_drops.items {
                (i.min, i.max, i.unlocked) = (min, max, unlocked);
            }
        });
        let mob = cat
            .mobs
            .iter()
            .find(|m| !crate::luyen_nguc::floor_mob(&cat, m.id))
            .unwrap();
        let mut p = player(&cat, &[]);
        let mut rng = Rng::new(5);
        let mut out = Vec::new();
        while let Some(d) = roll_drop(&cat, &mut p, mob, T, &mut rng, test_translate()) {
            out.push((d.qty, d.unlocked));
        }
        assert_eq!(p.welfare.snow.map_drops, 100);
        out
    };
    let plain = drops(1, 1, 0.0);
    assert_eq!(plain, vec![(1, false); 100], "mặc định một cái, luôn khoá");

    let many = drops(2, 4, 1.0);
    assert!(many.iter().all(|d| d.1));
    let (last, rest) = many.split_last().unwrap();
    let seen: std::collections::BTreeSet<u32> = rest.iter().map(|d| d.0).collect();
    assert_eq!(seen.into_iter().collect::<Vec<_>>(), [2, 3, 4]);
    assert!((1..=4).contains(&last.0), "lần cuối chỉ ra phần còn lại");
    assert_eq!(many.iter().map(|d| d.0).sum::<u32>(), 100);

    let free = drops(1, 1, 0.5).iter().filter(|d| d.1).count();
    assert!((30..=70).contains(&free), "{free}");

    // Bản sửa cũ chỉ có `item`, `weight`: đọc được và ghi lại đúng dạng cũ.
    let old = r#"{"item":819,"weight":40}"#;
    let item: DropItem = serde_json::from_str(old).unwrap();
    assert_eq!((item.min, item.max, item.unlocked), (1, 1, 0.0));
    assert_eq!(serde_json::to_string(&item).unwrap(), old);
}

#[test]
fn the_npc_menu_opens_the_tabs_and_the_guide() {
    let cat = cat();
    let r = &cat.snow_event;
    let (_, rows) = menu(r);
    assert_eq!(rows.len(), 5);
    let picks: Vec<_> = (0..6).map(|i| pick(r, i)).collect();
    assert_eq!(
        picks,
        [
            Some(MenuAction::Tab(TAB_CRAFT)),
            Some(MenuAction::Tab(TAB_BOXES)),
            Some(MenuAction::Tab(TAB_BUILD)),
            Some(MenuAction::Guide),
            Some(MenuAction::Close),
            None
        ]
    );
    let quiet = with(|r| r.labels.guide_text.clear());
    assert_eq!(menu(&quiet.snow_event).1.len(), 4);
}

#[test]
fn bad_settings_are_refused_and_odd_ones_only_warned() {
    let bad = |edit: fn(&mut SnowRules)| {
        let mut cat = Catalog::builtin();
        edit(&mut cat.snow_event);
        let mut out = Vec::new();
        problems(&cat, &mut out);
        assert!(!out.is_empty());
    };
    bad(|r| r.event_start = 5);
    bad(|r| r.npc.id = 104);
    bad(|r| r.npc.x = 60_000);
    bad(|r| r.mob_gap = 21);
    bad(|r| r.name.clear());
    bad(|r| r.snow_item = 41);
    bad(|r| r.map_drops.percent = 101.0);
    bad(|r| r.map_drops.items.clear());
    bad(|r| r.map_drops.items[0].min = 2);
    bad(|r| r.map_drops.items[0].min = 0);
    bad(|r| r.ln_drops.items[0].max = 1_000);
    bad(|r| r.ln_drops.items[0].unlocked = 1.5);
    bad(|r| r.token.currency = 9);
    bad(|r| r.token.price = 0);
    bad(|r| r.recipes[0].materials.clear());
    bad(|r| r.recipes[0].item = r.recipes[1].item);
    bad(|r| r.recipes[0].materials[0].item = 99_999);
    bad(|r| r.build_milestones[0].id = 2);
    bad(|r| r.recipes[0].gifts.clear());
    bad(|r| r.recipes[0].gifts[0].weight = 0);
    bad(|r| r.recipes[0].item = 720); // hộp của màn Mở hộp

    let mut cat = cat();
    let cur = cat.snow_event.clone();
    cat.snow_event.recipes.remove(0);
    assert_eq!(save_warnings(&cur, &cat, T).len(), 1, "hộp còn trong túi");
    cat.snow_event.box_milestones.remove(0);
    assert_eq!(save_warnings(&cur, &cat, T).len(), 2);

    // Rương Cải Trang 0,2% thành 20%: báo quà hiếm như màn Mở hộp.
    let default = Catalog::builtin();
    assert!(warnings(&default, &default).is_empty());
    let next = with(|r| r.recipes[0].gifts[10].weight = 2_000);
    assert_eq!(warnings(&next, &default).len(), 1);
}
