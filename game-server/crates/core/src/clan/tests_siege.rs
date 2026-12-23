//! 12 châu (`siege.rs`, docs/rules/clan.md#12-châu): khởi binh, giờ Công thành, điểm, chốt châu, thuế, quyền lợi.

use super::*;
use crate::arena::ranked::week_of;
use crate::common::time::{DAY_MS, MINUTE_MS};
use crate::data::Catalog;
use crate::npc_menu::{self, Action};

/// Thứ Hai 2026-12-07 09:40 giờ Việt Nam (ms).
const NOW: u64 = 1_796_611_200_000;
/// Bạch Nham (cấp 50, đá rơi 25%) và Lam Lĩnh (cấp 120, +1 lượt Tiễu phỉ, +1 lượt Phỉ tướng) trong world.toml.
const BACH_NHAM: u8 = 4;
const LAM_LINH: u8 = 11;

fn actor(id: i64, level: u16) -> Actor {
    Actor {
        id,
        name: format!("NguoiChoi{id}"),
        level,
    }
}

/// Sổ có hai sứ quân: 1 "SuQuanA" (Chủ soái 1, thành viên 2) và 2 "SuQuanB" (Chủ soái 11, thành viên 12), vào lúc `NOW`.
fn book() -> Book {
    let mut b = Book::default();
    for (clan, leader, member, name) in [(1, 1, 2, "SuQuanA"), (2, 11, 12, "SuQuanB")] {
        let plan = b.create(&actor(leader, 124), name, 2, clan, NOW).unwrap();
        b.apply(&plan);
        let plan = b.apply_to(&actor(member, 100), clan, NOW).unwrap();
        b.apply(&plan);
        let plan = b.approve(leader, member, NOW).unwrap();
        b.apply(&plan);
    }
    b
}

fn err(e: ClanError) -> GameError {
    e.into()
}

fn cat() -> Catalog {
    Catalog::builtin()
}

/// Việc nền như server khi ghi được: tính rồi `apply`.
fn tick(b: &mut Book, cat: &Catalog, now: u64) -> SiegeTick {
    let t = b.siege_tick(cat, now);
    b.apply(&t.plan);
    t
}

fn declare(b: &mut Book, cat: &Catalog, who: i64, chau: u8, now: u64) {
    let plan = b.siege_declare(cat, who, chau, now).unwrap();
    b.apply(&plan);
}

/// Giờ bắt đầu Công thành của tuần có `NOW`.
fn start(cat: &Catalog) -> u64 {
    cat.clan_siege.start_at(week_of(NOW))
}

fn end(cat: &Catalog) -> u64 {
    cat.clan_siege.end_at(week_of(NOW))
}

/// Thắng `n` quái `mob` ở châu `chau` lúc `now`.
fn win(b: &mut Book, cat: &Catalog, who: i64, chau: u8, mob: u32, n: u32, now: u64) {
    let map = cat.clan_siege.chau(chau).unwrap().map;
    for _ in 0..n {
        let c = b.siege_fight(cat, who, map, mob, now).unwrap();
        assert!(b.siege_won(cat, who, c.ticket, now).is_some());
    }
}

#[test]
fn the_builtin_twelve_chau_are_valid_and_match_the_original_table() {
    let cat = cat();
    let r = &cat.clan_siege;
    assert!(r.enabled());
    let mut out = Vec::new();
    siege::problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
    let levels: Vec<u16> = r.chaus.iter().map(|c| c.level).collect();
    assert_eq!(
        levels,
        vec![20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 130]
    );
    let c = r.chau(BACH_NHAM).unwrap();
    assert_eq!((c.name.as_str(), c.stone_percent), ("Bạch Nham", 25));
    let c = r.chau(LAM_LINH).unwrap();
    assert_eq!((c.raid_turns, c.warlord_turns), (1, 1));
    // Thuế Bạch Nham (cấp 50): 10.000 + 1.000 × 50 = 60.000 Xu, 1.000 Thanh thế [Đo nhật ký 321].
    assert_eq!(r.tax_of(r.chau(BACH_NHAM).unwrap()), (60_000, 1_000));
    // Lịch: thứ Hai–thứ Bảy khởi binh, Chủ nhật 19:00–21:00.
    assert_eq!(siege::weekday(NOW), 0);
    assert_eq!(siege::weekday(start(&cat)), 6);
    assert_eq!(end(&cat) - start(&cat), 120 * MINUTE_MS);
    for c in &r.chaus {
        for soldier in [r.soldier, r.general] {
            assert!(cat
                .spawns
                .iter()
                .any(|s| s.map == c.map && s.mob == soldier));
        }
        assert_eq!(
            npc_menu::action(&cat, c.npc, &r.enter_label),
            Some(Action::SiegeEnter)
        );
        assert_eq!(
            npc_menu::action(&cat, c.npc, &r.leave_label),
            Some(Action::SiegeLeave)
        );
    }
}

#[test]
fn phases_follow_the_week() {
    let cat = cat();
    let r = &cat.clan_siege;
    assert_eq!(r.phase(NOW), SiegePhase::Declare);
    let sunday = start(&cat) - 60 * MINUTE_MS;
    assert_eq!(r.phase(sunday), SiegePhase::Waiting);
    assert_eq!(r.phase(start(&cat)), SiegePhase::Running);
    assert_eq!(r.phase(end(&cat) - 1), SiegePhase::Running);
    assert_eq!(r.phase(end(&cat)), SiegePhase::Over);
}

#[test]
fn only_the_leader_declares_on_declare_days() {
    let cat = cat();
    let mut b = book();
    let e = b.siege_declare(&cat, 2, BACH_NHAM, NOW).unwrap_err();
    assert_eq!(e, err(ClanError::SiegeNeedLeader));
    let e = b.siege_declare(&cat, 99, BACH_NHAM, NOW).unwrap_err();
    assert_eq!(e, err(ClanError::NotInClan));
    let e = b.siege_declare(&cat, 1, 0, NOW).unwrap_err();
    assert_eq!(e, err(ClanError::SiegeNotDeclared));
    let e = b.siege_declare(&cat, 1, 99, NOW).unwrap_err();
    assert_eq!(e, err(ClanError::NoSuchChau));
    declare(&mut b, &cat, 1, BACH_NHAM, NOW);
    let e = b.siege_declare(&cat, 1, BACH_NHAM, NOW).unwrap_err();
    assert!(matches!(e, GameError::Clan(ClanError::SiegeAlready { .. })));
    // Đổi sang châu khác, rồi huỷ.
    declare(&mut b, &cat, 1, LAM_LINH, NOW);
    assert_eq!(b.clan(1).unwrap().siege.declared(week_of(NOW)), LAM_LINH);
    declare(&mut b, &cat, 1, 0, NOW);
    assert_eq!(b.clan(1).unwrap().siege.declared(week_of(NOW)), 0);
    // Chủ nhật: đã hết ngày khởi binh.
    let e = b
        .siege_declare(&cat, 1, BACH_NHAM, start(&cat) - MINUTE_MS)
        .unwrap_err();
    assert_eq!(e, err(ClanError::SiegeClosed));
}

#[test]
fn guards_fight_only_while_running_and_score_points() {
    let cat = cat();
    let r = &cat.clan_siege;
    let mut b = book();
    let map = r.chau(BACH_NHAM).unwrap().map;
    declare(&mut b, &cat, 1, BACH_NHAM, NOW);
    let e = b.siege_room(&cat, 2, map, NOW).unwrap_err();
    assert_eq!(e, err(ClanError::SiegeNotRunning));
    let at = start(&cat) + MINUTE_MS;
    assert_eq!(b.siege_room(&cat, 2, map, at), Ok(1));
    // Sứ quân 2 chưa khởi binh châu này; người ngoài sứ quân.
    assert!(matches!(
        b.siege_room(&cat, 12, map, at).unwrap_err(),
        GameError::Clan(ClanError::SiegeNotHere { .. })
    ));
    assert_eq!(
        b.siege_room(&cat, 99, map, at).unwrap_err(),
        err(ClanError::NotInClan)
    );
    // Quái thường ở khu Công thành: không tính.
    let other = cat
        .spawns
        .iter()
        .find(|s| s.map == map && !r.is_guard(s.mob))
        .unwrap()
        .mob;
    assert_eq!(
        b.siege_fight(&cat, 2, map, other, at).unwrap_err(),
        err(ClanError::SiegeWrongMob)
    );
    let c = b.siege_fight(&cat, 2, map, r.general, at).unwrap();
    assert_eq!(c.mob.level, 50, "quái thủ thành mang cấp map của châu");
    assert!(c.mob.drops.is_empty() && c.mob.xu == 0);
    let w = b.siege_won(&cat, 2, c.ticket, at).unwrap();
    assert_eq!((w.points, w.total, w.mine), (r.general_points, 3, 3));
    win(&mut b, &cat, 1, BACH_NHAM, r.soldier, 2, at);
    let s = &b.clan(1).unwrap().siege;
    assert_eq!((s.points, s.fighters[&1], s.fighters[&2]), (5, 2, 3));
    // Trận thách đấu trước giờ chốt mà thắng sau 21:00: không tính.
    let c = b.siege_fight(&cat, 2, map, r.soldier, at).unwrap();
    assert!(b.siege_won(&cat, 2, c.ticket, end(&cat)).is_none());
    // Huỷ / đổi châu thì vé cũ không tính (khởi binh lại tuần này không được nữa nên kiểm bằng vé sai châu).
    let mut t = c.ticket;
    t.chau = LAM_LINH;
    assert!(b.siege_won(&cat, 2, t, at).is_none());
}

#[test]
fn the_top_scorer_holds_ties_go_to_the_earlier_and_nobody_keeps_the_holder() {
    let cat = cat();
    let r = &cat.clan_siege;
    let mut b = book();
    declare(&mut b, &cat, 1, BACH_NHAM, NOW);
    declare(&mut b, &cat, 11, BACH_NHAM, NOW);
    let at = start(&cat) + MINUTE_MS;
    // Cùng 2 điểm, sứ quân 2 đạt trước.
    win(&mut b, &cat, 12, BACH_NHAM, r.soldier, 2, at);
    win(&mut b, &cat, 2, BACH_NHAM, r.soldier, 2, at + MINUTE_MS);
    let board = b.siege_board(&cat, 2, at + 2 * MINUTE_MS);
    let row = board.rows.iter().find(|x| x.id == BACH_NHAM).unwrap();
    assert_eq!((row.declared, row.best, row.holder), (2, 2, 0));
    assert_eq!(
        (board.mine, board.clan_points, board.my_points),
        (BACH_NHAM, 2, 2)
    );
    assert!(board.in_clan && !board.leader);
    let t = tick(&mut b, &cat, end(&cat));
    assert!(t.ended);
    assert_eq!(b.siege_holder(BACH_NHAM).map(|c| c.id), Some(2));
    assert!(b.clan(1).unwrap().siege.settled && b.clan(2).unwrap().siege.settled);
    // Chủ soái nhận quà tuần đầu ngay (tuần đã chốt), thuế vào quỹ một lần.
    let c2 = b.clan(2).unwrap();
    let (xu, prestige) = r.tax_of(r.chau(BACH_NHAM).unwrap());
    assert_eq!(c2.siege.unpaid.len(), 1);
    assert_eq!(
        (c2.siege.unpaid[0].character, c2.siege.unpaid[0].xu),
        (11, xu)
    );
    let fund = c2.fund;
    let pres = c2.prestige;
    tick(&mut b, &cat, end(&cat) + MINUTE_MS);
    let c2 = b.clan(2).unwrap();
    assert_eq!(
        (c2.fund, c2.prestige, c2.siege.unpaid.len()),
        (fund, pres, 1)
    );
    let paid = c2.siege.unpaid.clone();
    b.siege_paid(2, &paid);
    assert!(b.clan(2).unwrap().siege.unpaid.is_empty());
    // Tuần sau không ai khởi binh: chủ cũ giữ, thuế tuần mới thêm một lần.
    let next = end(&cat) + 7 * DAY_MS;
    tick(&mut b, &cat, next);
    let c2 = b.clan(2).unwrap();
    assert!(c2.siege.holds(BACH_NHAM));
    assert_eq!(c2.fund, fund + xu);
    assert_eq!(c2.prestige, pres + prestige);
    assert_eq!(c2.siege.unpaid.len(), 1);
}

#[test]
fn a_new_winner_takes_the_chau_and_too_few_points_keep_the_holder() {
    let cat = cat();
    let r = &cat.clan_siege;
    let mut b = book();
    // Tuần 1: sứ quân 1 chiếm.
    declare(&mut b, &cat, 1, BACH_NHAM, NOW);
    win(
        &mut b,
        &cat,
        2,
        BACH_NHAM,
        r.soldier,
        1,
        start(&cat) + MINUTE_MS,
    );
    tick(&mut b, &cat, end(&cat));
    assert_eq!(b.siege_holder(BACH_NHAM).map(|c| c.id), Some(1));
    // Tuần 2: sứ quân 2 khởi binh mà 0 điểm: sứ quân 1 vẫn giữ.
    let week2 = NOW + 7 * DAY_MS;
    declare(&mut b, &cat, 11, BACH_NHAM, week2);
    tick(&mut b, &cat, end(&cat) + 7 * DAY_MS);
    assert_eq!(b.siege_holder(BACH_NHAM).map(|c| c.id), Some(1));
    // Tuần 3: sứ quân 2 có điểm, chiếm; sứ quân 1 mất châu.
    let week3 = NOW + 14 * DAY_MS;
    declare(&mut b, &cat, 11, BACH_NHAM, week3);
    win(
        &mut b,
        &cat,
        12,
        BACH_NHAM,
        r.soldier,
        1,
        start(&cat) + 14 * DAY_MS + MINUTE_MS,
    );
    tick(&mut b, &cat, end(&cat) + 14 * DAY_MS);
    assert_eq!(b.siege_holder(BACH_NHAM).map(|c| c.id), Some(2));
    assert!(!b.clan(1).unwrap().siege.holds(BACH_NHAM));
}

#[test]
fn perks_need_three_days_in_the_clan_before_the_lock() {
    let cat = cat();
    let r = &cat.clan_siege;
    let mut b = book();
    declare(&mut b, &cat, 1, BACH_NHAM, NOW);
    declare(&mut b, &cat, 11, LAM_LINH, NOW);
    win(
        &mut b,
        &cat,
        2,
        BACH_NHAM,
        r.soldier,
        1,
        start(&cat) + MINUTE_MS,
    );
    win(
        &mut b,
        &cat,
        12,
        LAM_LINH,
        r.soldier,
        1,
        start(&cat) + MINUTE_MS,
    );
    let at = end(&cat);
    tick(&mut b, &cat, at);
    // Vào lúc NOW (6 ngày trước), trước giờ chốt: có quyền lợi.
    let p = b.siege_perks(&cat, 2, at + MINUTE_MS);
    assert_eq!((p.stone_percent, p.xu_khoa_percent), (25, 0));
    // Người vào sau giờ chốt: chưa có.
    let plan = b.apply_to(&actor(3, 100), 1, at + MINUTE_MS).unwrap();
    b.apply(&plan);
    let plan = b.approve(1, 3, at + MINUTE_MS).unwrap();
    b.apply(&plan);
    assert_eq!(
        b.siege_perks(&cat, 3, at + 4 * DAY_MS),
        siege::Perks::default()
    );
    // Lam Lĩnh: +1 lượt Tiễu phỉ; Phỉ tướng cần sứ quân đủ cấp.
    let before = b.raid_turns(&cat, 12, NOW);
    let t = b.clan(2).unwrap().raid_turns(&cat);
    assert_eq!(t.total, cat.clan_raid.weekly + 1);
    assert_eq!(before.total, t.total);
}

#[test]
fn the_board_and_ranking_show_every_chau() {
    let cat = cat();
    let r = &cat.clan_siege;
    let mut b = book();
    let board = b.siege_board(&cat, 1, NOW);
    assert_eq!(board.rows.len(), 12);
    assert_eq!(board.phase, SiegePhase::Declare);
    assert!(board.leader && board.in_clan && board.mine == 0);
    declare(&mut b, &cat, 1, BACH_NHAM, NOW);
    win(
        &mut b,
        &cat,
        2,
        BACH_NHAM,
        r.soldier,
        1,
        start(&cat) + MINUTE_MS,
    );
    tick(&mut b, &cat, end(&cat));
    let ranking = b.siege_ranking(&cat);
    assert_eq!(ranking.len(), 12);
    let held: Vec<u8> = ranking
        .iter()
        .filter(|(_, c)| c.is_some())
        .map(|(d, _)| d.id)
        .collect();
    assert_eq!(held, vec![BACH_NHAM]);
    let board = b.siege_board(&cat, 99, end(&cat));
    assert!(!board.in_clan);
    let row = board.rows.iter().find(|x| x.id == BACH_NHAM).unwrap();
    assert_eq!((row.holder, row.holder_name.as_str()), (1, "SuQuanA"));
}

#[test]
fn reward_mail_carries_the_leader_gift_and_a_stable_key() {
    let cat = cat();
    let m = SiegeMail {
        character: 1,
        chau: BACH_NHAM,
        week: 5,
        xu: 60_000,
        prestige: 1_000,
    };
    assert_eq!(m.key(7), "clan-siege:7:5:4:1");
    let mail = siege::reward_mail(&cat, "SuQuanA", &m, &|msg| msg.key().to_string());
    assert_eq!(mail.items.len(), cat.clan_siege.leader_reward.len());
    assert_eq!(mail.items[0].item_id, 6);
}

/// Việc nền không đổi sổ: ghi lỗi (không `apply`) thì lần sau tính lại đúng như cũ; ghi được rồi thì không chốt, không thu
/// thuế lần nữa. Sứ quân chưa rõ (`sync.rs`) để lần sau.
#[test]
fn a_failed_tick_write_is_retried_without_paying_twice() {
    let cat = cat();
    let r = &cat.clan_siege;
    let mut b = book();
    declare(&mut b, &cat, 1, BACH_NHAM, NOW);
    win(
        &mut b,
        &cat,
        2,
        BACH_NHAM,
        r.soldier,
        1,
        start(&cat) + MINUTE_MS,
    );
    let before = b.clan(1).unwrap().clone();
    let t = b.siege_tick(&cat, end(&cat));
    assert!(t.ended && t.plan.save.len() == 1);
    assert_eq!(b.clan(1).unwrap(), &before, "tính không đổi sổ");
    // Ghi lỗi: lần sau ra cùng kết quả.
    let again = b.siege_tick(&cat, end(&cat));
    assert_eq!(again.plan.save, t.plan.save);
    // Sứ quân chưa rõ: không chốt, không thu thuế.
    b.suspect.insert(1);
    assert!(b.siege_tick(&cat, end(&cat)).plan.save.is_empty());
    b.suspect.clear();
    b.apply(&t.plan);
    let c1 = b.clan(1).unwrap().clone();
    assert!(c1.siege.settled && c1.siege.holds(BACH_NHAM));
    assert_eq!(c1.siege.unpaid.len(), 1);
    let t = b.siege_tick(&cat, end(&cat) + MINUTE_MS);
    assert!(t.plan.save.is_empty() && !t.ended, "đã chốt, đã thu thuế");
    assert_eq!(b.clan(1).unwrap(), &c1);
}

/// Bảng đọc không khoá cho quyền lợi giữ châu bằng `Book::siege_perks`.
#[test]
fn the_lock_free_perks_match_the_book() {
    use std::sync::{Arc, RwLock};
    let cat = cat();
    let r = &cat.clan_siege;
    let view: SharedView = Arc::new(RwLock::new(TacticView::default()));
    let mut b = book();
    b.share_view(view.clone());
    declare(&mut b, &cat, 1, BACH_NHAM, NOW);
    win(
        &mut b,
        &cat,
        2,
        BACH_NHAM,
        r.soldier,
        1,
        start(&cat) + MINUTE_MS,
    );
    tick(&mut b, &cat, end(&cat));
    let plan = b
        .apply_to(&actor(3, 100), 1, end(&cat) + MINUTE_MS)
        .unwrap();
    b.apply(&plan);
    let plan = b.approve(1, 3, end(&cat) + MINUTE_MS).unwrap();
    b.apply(&plan);
    for at in [
        NOW,
        end(&cat) + MINUTE_MS,
        end(&cat) + 4 * DAY_MS,
        end(&cat) + 8 * DAY_MS,
    ] {
        tick(&mut b, &cat, at);
        let v = view.read().unwrap();
        for id in [1, 2, 3, 11, 12, 99] {
            assert_eq!(
                siege::view_perks(&v, r, id, at),
                b.siege_perks(&cat, id, at),
                "{id} {at}"
            );
        }
    }
    assert_eq!(
        siege::view_perks(&view.read().unwrap(), r, 2, end(&cat) + MINUTE_MS).stone_percent,
        25
    );
}

/// Sứ quân đang giải tán không vào được Công thành (bảng cũng không đếm nó); tuần trước chưa chốt (server tắt qua giờ kết
/// thúc) thì chưa khởi binh tuần mới được, không mất điểm tuần trước.
#[test]
fn disbanding_clans_stay_out_and_last_week_is_settled_before_a_new_declare() {
    let cat = cat();
    let r = &cat.clan_siege;
    let map = r.chau(BACH_NHAM).unwrap().map;
    let mut b = book();
    declare(&mut b, &cat, 1, BACH_NHAM, NOW);
    declare(&mut b, &cat, 11, BACH_NHAM, NOW);
    win(
        &mut b,
        &cat,
        2,
        BACH_NHAM,
        r.soldier,
        2,
        start(&cat) + MINUTE_MS,
    );
    let plan = b.disband(11, "SuQuanB", start(&cat) + MINUTE_MS).unwrap();
    b.apply(&plan);
    let at = start(&cat) + 2 * MINUTE_MS;
    assert_eq!(
        b.siege_room(&cat, 12, map, at).unwrap_err(),
        err(ClanError::Disbanding)
    );
    let row = b
        .siege_board(&cat, 1, at)
        .rows
        .into_iter()
        .find(|x| x.id == BACH_NHAM)
        .unwrap();
    assert_eq!(row.declared, 1);
    // Server tắt từ trước 21:00 tới thứ Hai tuần sau: khởi binh bị từ chối tới khi việc nền chốt.
    let monday = NOW + 7 * DAY_MS;
    assert_eq!(
        b.siege_declare(&cat, 1, LAM_LINH, monday).unwrap_err(),
        err(ClanError::SiegeSettling)
    );
    tick(&mut b, &cat, monday);
    assert_eq!(b.siege_holder(BACH_NHAM).map(|c| c.id), Some(1));
    declare(&mut b, &cat, 1, LAM_LINH, monday);
    assert!(b.clan(1).unwrap().siege.holds(BACH_NHAM));
}

/// Có châu mà thiếu quái thủ thành là lỗi dữ liệu (`soldier = 0` không tắt được: spawn của Lính cũ sẽ thành quái thường);
/// tắt là bỏ hết châu, quái thủ thành vẫn là quái thủ thành (ẩn).
#[test]
fn guards_cannot_be_switched_off_while_chau_exist() {
    let mut cat = cat();
    cat.clan_siege.soldier = 0;
    let mut out = Vec::new();
    siege::problems(&cat, &mut out);
    assert!(
        out.iter().any(|e| e.starts_with("clan_siege: soldier 0")),
        "{out:?}"
    );
    let mut cat = self::cat();
    cat.clan_siege.chaus.clear();
    assert!(!cat.clan_siege.enabled());
    assert!(cat.clan_siege.is_guard(cat.clan_siege.soldier));
    let mut out = Vec::new();
    siege::problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
}

/// Chốt châu để lần sau (sứ quân khởi binh chưa rõ) thì chủ cũ chưa thu thuế tuần đó: chốt xong chỉ người giữ mới thu, một
/// châu một tuần một lần thuế.
#[test]
fn a_deferred_settle_taxes_the_chau_once() {
    let cat = cat();
    let r = &cat.clan_siege;
    let mut b = book();
    declare(&mut b, &cat, 1, BACH_NHAM, NOW);
    win(
        &mut b,
        &cat,
        2,
        BACH_NHAM,
        r.soldier,
        1,
        start(&cat) + MINUTE_MS,
    );
    tick(&mut b, &cat, end(&cat));
    assert_eq!(b.siege_holder(BACH_NHAM).map(|c| c.id), Some(1));
    // Tuần 2: sứ quân 2 khởi binh, có điểm; lúc hết giờ sứ quân 2 chưa rõ.
    let wk = 7 * DAY_MS;
    declare(&mut b, &cat, 11, BACH_NHAM, NOW + wk);
    win(
        &mut b,
        &cat,
        12,
        BACH_NHAM,
        r.soldier,
        1,
        start(&cat) + wk + MINUTE_MS,
    );
    let fund1 = b.clan(1).unwrap().fund;
    b.suspect.insert(2);
    let t = tick(&mut b, &cat, end(&cat) + wk);
    assert!(!t.ended);
    assert_eq!(
        b.clan(1).unwrap().fund,
        fund1,
        "chốt chưa xong: chủ cũ chưa thu thuế"
    );
    b.suspect.clear();
    let fund2 = b.clan(2).unwrap().fund;
    let t = tick(&mut b, &cat, end(&cat) + wk + MINUTE_MS);
    assert!(t.ended);
    assert_eq!(b.siege_holder(BACH_NHAM).map(|c| c.id), Some(2));
    assert_eq!(b.clan(1).unwrap().fund, fund1, "chủ cũ không thu tuần 2");
    assert!(b.clan(2).unwrap().fund > fund2, "người giữ mới thu tuần 2");
    assert!(tick(&mut b, &cat, end(&cat) + wk + 2 * MINUTE_MS)
        .plan
        .save
        .is_empty());
}

/// Châu đã khởi binh bị bỏ khỏi `[clan_siege]`: lúc hết giờ chốt luôn (không ai thắng), tuần sau khởi binh được.
#[test]
fn a_declared_chau_removed_from_the_config_is_settled() {
    let cat = cat();
    let mut b = book();
    {
        let s = &mut b.clans.get_mut(&1).unwrap().siege;
        (s.week, s.chau, s.settled) = (week_of(NOW), 99, false);
    }
    let t = tick(&mut b, &cat, end(&cat));
    assert!(!t.ended);
    assert!(b.clan(1).unwrap().siege.settled);
    assert!(b
        .siege_tick(&cat, end(&cat) + MINUTE_MS)
        .plan
        .save
        .is_empty());
    declare(&mut b, &cat, 1, BACH_NHAM, NOW + 7 * DAY_MS);
}
