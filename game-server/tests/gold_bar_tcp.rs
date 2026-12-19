//! Thanh vàng qua TCP (`docs/rules/gold-bar.md`), trên bộ nhớ và PostgreSQL: thỏi vàng của trận thắng quái cộng điểm chứ
//! không trả Xu, thua thì không cộng, thanh đầy tự đổi thưởng (lần đầu của kỳ rồi các lần sau, dồn nhiều lần một lúc),
//! sang tuần mới lại có lần đầu, mọi lần đổi vào lịch sử và lịch sử đồ có nguồn `gold_bar`; `via_mail` bật thì thưởng vào
//! Hòm thư, người đang chơi được báo ngay và nhận được.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::common::Date;
use game_core::data::{Catalog, Start};
use game_core::gold_bar::Tier;
use game_core::match3::{self, piece, Board};
use game_core::model::Player;
use game_core::wallet::{Currency, MONEY_LUONG, MONEY_XU};
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_storage::{GoldBarFilter, MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const DAY_MS: u64 = 86_400_000;
/// 2026-12-09 12:00 giờ Việt Nam (thứ Tư; tuần bắt đầu thứ Hai 2026-12-07).
const NOON: u64 = 1_796_792_400_000;
const CAP: u64 = 10_000;

/// Lợn Rừng (mob 1) tấn công 0 (mỗi đòn vẫn mất ít nhất 1 máu), đủ máu để trận kéo vài lượt; cho 5 Xu gốc, không rơi gì.
fn world() -> Catalog {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    (m.hp, m.attack, m.xu) = (150, 0, 5);
    m.drops.clear();
    cat.drop_bands.clear();
    cat.welfare = Default::default();
    cat.gold_bar.via_mail = false;
    cat
}

/// `world` với thưởng gửi qua thư (mặc định của server).
fn mail_world() -> Catalog {
    let mut cat = world();
    cat.gold_bar.via_mail = true;
    cat
}

/// Nước ăn được nhiều thỏi vàng nhất (không có thì nước nhiều kiếm nhất).
fn gold_move(b: &Board) -> match3::Move {
    let gold = |m: &match3::Move| {
        let mut t = b.clone();
        t.swap(m);
        let (hit, _) = match3::find_runs(&t);
        (0..64)
            .filter(|&i| hit[i] && piece::kind(t.cells[i]) == piece::GOLD)
            .count()
    };
    match3::legal_moves(b)
        .into_iter()
        .max_by_key(&gold)
        .filter(|m| gold(m) > 0)
        .unwrap_or_else(|| best_sword_move(b))
}

/// Đánh Lợn Rừng tới hết trận, ưu tiên ăn thỏi vàng trong 12 nước đầu; trả mọi gói của nước cuối.
async fn fight(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<Frame> {
    let got = exchange(r, w, c2s::CHALLENGE, &client::challenge(1)).await;
    let mut board = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;
    let mut seq = 0;
    for turn in 0..500 {
        let mv = if turn < 12 {
            gold_move(&board)
        } else {
            best_sword_move(&board)
        };
        let got = exchange(r, w, c2s::BATTLE_MOVE, &client::battle_move(&mv, seq)).await;
        replay_all(&mut board, &got);
        seq = seq_after(&got, seq);
        if got.iter().any(|f| f.opcode == s2c::BATTLE_END) {
            return got;
        }
    }
    panic!("trận không kết thúc");
}

/// Kết quả một trận: mã kết quả, Xu và điểm thanh vàng của BattleEnd, CharacterInfo sau trận, các gói Notice.
struct Won {
    result: u8,
    xu: u64,
    gold: u64,
    info: client::Info,
    notices: Vec<String>,
    /// Mã và tiêu đề các gói MailNew.
    mails: Vec<(u64, String)>,
}

async fn battle(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Won {
    let got = fight(r, w).await;
    let end = find(&got, s2c::BATTLE_END);
    let (result, _, xu, _) = client::battle_end(end).unwrap();
    Won {
        result,
        xu,
        gold: client::battle_end_gold(end).unwrap(),
        info: client::character_info(all(&got, s2c::CHARACTER_INFO).last().unwrap()).unwrap(),
        notices: all(&got, s2c::NOTICE)
            .into_iter()
            .filter_map(client::notice)
            .collect(),
        mails: all(&got, s2c::MAIL_NEW)
            .into_iter()
            .map(|f| client::mail_new(f).unwrap())
            .map(|m| (m.id, m.title))
            .collect(),
    }
}

async fn edit(store: &Arc<dyn Store>, user: &str, f: impl FnOnce(&mut Player) + Send + 'static) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store.update_player(id, Box::new(f)).await.unwrap();
}

/// Đặt số điểm của thanh và hồi đầy máu (máu mất ở trận trước mang sang trận sau).
async fn set_bar(store: &Arc<dyn Store>, user: &str, bar: u64) {
    let cat = world();
    edit(store, user, move |p| {
        p.character.gold_bar = bar;
        game_core::stats::refill(&cat, p);
    })
    .await;
}

fn bar_notices(w: &Won) -> Vec<&str> {
    w.notices
        .iter()
        .map(String::as_str)
        .filter(|n| n.starts_with("Thanh vàng"))
        .collect()
}

#[tokio::test]
async fn gold_pieces_fill_the_bar_on_a_win_and_pay_no_xu() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("vang_01")),
    )
    .await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create("VangMot", [0; 6]),
    )
    .await;
    let info = enter(&mut r, &mut w).await;
    assert_eq!((info.character.gold_bar, info.gold_bar_cap), (0, CAP));
    let xu = info.character.xu;

    // Thắng: Xu chỉ còn Xu gốc của quái; mỗi thỏi vàng 2 điểm vào thanh.
    let a = battle(&mut r, &mut w).await;
    assert_eq!((a.result, a.xu), (1, 5));
    assert!(a.gold >= 6 && a.gold % 2 == 0, "điểm thanh vàng {}", a.gold);
    assert_eq!(a.info.character.xu, xu + 5);
    assert_eq!(
        (a.info.character.gold_bar, a.info.gold_bar_cap),
        (a.gold, CAP)
    );
    assert!(bar_notices(&a).is_empty(), "{:?}", a.notices);

    // Trận sau cộng dồn.
    set_bar(&store, "vang_01", a.gold).await;
    let b = battle(&mut r, &mut w).await;
    assert_eq!((b.result, b.xu), (1, 5));
    assert_eq!(b.info.character.gold_bar, a.gold + b.gold);
    assert_eq!(b.info.character.xu, xu + 10);

    // Chưa đầy: không có lần đổi nào; vào lại game thấy đúng số đã lưu.
    let log = store
        .gold_bar_log(&GoldBarFilter::default(), 50, 0)
        .await
        .unwrap();
    assert_eq!(log.total, 0);
    drop((r, w));
    let (mut r, mut w) = login(addr, "vang_01").await;
    let info = enter(&mut r, &mut w).await;
    assert_eq!(
        (info.character.gold_bar, info.gold_bar_cap),
        (a.gold + b.gold, CAP)
    );
}

#[tokio::test]
async fn a_lost_battle_adds_no_points() {
    let mut cat = world();
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    (m.hp, m.attack, m.accuracy) = (1_000_000, 100_000, 100_000);
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "vang_02", "VangHai").await;
    set_bar(&store, "vang_02", 9_999).await;

    let got = fight(&mut r, &mut w).await;
    let end = find(&got, s2c::BATTLE_END);
    assert_eq!(client::battle_end(end).unwrap().0, 0, "thua");
    assert_eq!(client::battle_end_gold(end), Some(0));
    let info = client::character_info(all(&got, s2c::CHARACTER_INFO).last().unwrap()).unwrap();
    assert_eq!((info.character.gold_bar, info.character.luong), (9_999, 0));
    let log = store
        .gold_bar_log(&GoldBarFilter::default(), 50, 0)
        .await
        .unwrap();
    assert_eq!(log.total, 0);
}

static MEMORY_CLOCK: AtomicU64 = AtomicU64::new(NOON);
static PG_CLOCK: AtomicU64 = AtomicU64::new(NOON);

fn memory_clock() -> u64 {
    MEMORY_CLOCK.load(Ordering::Relaxed)
}

fn pg_clock() -> u64 {
    PG_CLOCK.load(Ordering::Relaxed)
}

fn date(day: u32) -> Date {
    Date {
        year: 2026,
        month: 12,
        day,
    }
}

/// Thanh đầy thì đổi ngay sau trận thắng: lần đầu của tuần 10 Ken, các lần sau 10.000 Xu, dồn 4 lần một lúc, tuần mới
/// lại có lần đầu. `clock` là đồng hồ của server (`shared.clock`).
async fn exchange_flow(
    store: Arc<dyn Store>,
    addr: std::net::SocketAddr,
    clock: &AtomicU64,
    user: &str,
    name: &str,
) {
    let (mut r, mut w) = new_player(addr, user, name).await;
    let id = store.character(user).await.unwrap().unwrap().id;

    // Lần đầu của tuần: 10 Ken, trừ đúng 10.000 điểm, phần dư ở lại.
    set_bar(&store, user, CAP - 1).await;
    let a = battle(&mut r, &mut w).await;
    assert_eq!(a.result, 1);
    assert!(a.gold >= 6, "điểm thanh vàng {}", a.gold);
    assert_eq!(
        bar_notices(&a),
        ["Thanh vàng đã đầy, bạn nhận được 10 Ken."]
    );
    assert!(a.mails.is_empty(), "cộng thẳng: không có thư");
    assert_eq!(
        (
            a.info.character.luong,
            a.info.character.gold_bar,
            a.info.gold_bar_cap
        ),
        (10, a.gold - 1, CAP)
    );
    let xu = a.info.character.xu;

    // Lần sau trong cùng tuần: 10.000 Xu (cộng 5 Xu gốc của quái).
    set_bar(&store, user, CAP - 1).await;
    let b = battle(&mut r, &mut w).await;
    assert_eq!(
        bar_notices(&b),
        ["Thanh vàng đã đầy, bạn nhận được 10.000 Xu."]
    );
    assert_eq!(
        (
            b.info.character.luong,
            b.info.character.xu,
            b.info.character.gold_bar
        ),
        (10, xu + 5 + 10_000, b.gold - 1)
    );

    // Dồn 4 lần một lúc.
    set_bar(&store, user, 4 * CAP - 1).await;
    let c = battle(&mut r, &mut w).await;
    assert_eq!(
        bar_notices(&c),
        ["Thanh vàng đầy 4 lần, bạn nhận được 40.000 Xu."]
    );
    assert_eq!(
        (c.info.character.xu, c.info.character.gold_bar),
        (xu + 10 + 50_000, c.gold - 1)
    );
    assert_eq!(store.gold_bar_first_day(user).await.unwrap(), Some(date(9)));

    // Tuần mới (thứ Tư 16/12): lần đầu lại là 10 Ken, lần thứ hai trong cùng trận là 10.000 Xu; điểm dư mang sang.
    clock.fetch_add(7 * DAY_MS, Ordering::Relaxed);
    set_bar(&store, user, 2 * CAP - 1).await;
    let d = battle(&mut r, &mut w).await;
    assert_eq!(
        bar_notices(&d),
        [
            "Thanh vàng đã đầy, bạn nhận được 10 Ken.",
            "Thanh vàng đã đầy, bạn nhận được 10.000 Xu."
        ]
    );
    assert_eq!(
        (
            d.info.character.luong,
            d.info.character.xu,
            d.info.character.gold_bar
        ),
        (20, xu + 15 + 60_000, d.gold - 1)
    );
    assert_eq!(
        store.gold_bar_first_day(user).await.unwrap(),
        Some(date(16))
    );

    // Lịch sử: 8 lần, mới trước; mỗi dòng trừ đúng mức đầy.
    let f = GoldBarFilter {
        character_id: Some(id),
        ..Default::default()
    };
    let log = store.gold_bar_log(&f, 50, 0).await.unwrap();
    assert_eq!((log.total, log.rows.len()), (8, 8));
    assert!(log
        .rows
        .iter()
        .all(|r| r.username == user && r.name == name && r.character_id == id));
    assert!(log
        .rows
        .iter()
        .all(|r| r.exchange.cap == CAP && r.exchange.before == r.exchange.after + CAP));
    let brief: Vec<(u64, Date, Tier, Currency, u64, u64)> = log
        .rows
        .iter()
        .rev()
        .map(|r| {
            let e = r.exchange;
            (r.at, e.period, e.tier, e.currency, e.amount, e.before / CAP)
        })
        .collect();
    let week2 = NOON + 7 * DAY_MS;
    assert_eq!(
        brief,
        [
            (NOON, date(7), Tier::First, Currency::Luong, 10, 1),
            (NOON, date(7), Tier::Next, Currency::Xu, 10_000, 1),
            (NOON, date(7), Tier::Next, Currency::Xu, 10_000, 4),
            (NOON, date(7), Tier::Next, Currency::Xu, 10_000, 3),
            (NOON, date(7), Tier::Next, Currency::Xu, 10_000, 2),
            (NOON, date(7), Tier::Next, Currency::Xu, 10_000, 1),
            (week2, date(14), Tier::First, Currency::Luong, 10, 2),
            (week2, date(14), Tier::Next, Currency::Xu, 10_000, 1),
        ]
    );
    // Lọc theo tài khoản và khoảng giờ.
    let f = GoldBarFilter {
        username: Some(user.to_uppercase()),
        from: Some(week2),
        ..Default::default()
    };
    assert_eq!(store.gold_bar_log(&f, 1, 0).await.unwrap().total, 2);
    let f = GoldBarFilter {
        name: Some(name.to_lowercase()),
        to: Some(week2),
        ..Default::default()
    };
    assert_eq!(store.gold_bar_log(&f, 1, 1).await.unwrap().total, 6);

    // Lịch sử đồ: thưởng của thanh vàng có nguồn riêng (server ghi theo lô nên chờ một chút).
    let mut sums = (0, 0);
    for _ in 0..100 {
        let page = store
            .item_log(id, Some("gold_bar"), None, 50, 0)
            .await
            .unwrap();
        let of = |item| {
            page.rows
                .iter()
                .filter(|r| r.item_id == item)
                .map(|r| r.qty)
                .sum::<i64>()
        };
        sums = (of(MONEY_LUONG), of(MONEY_XU));
        if sums == (20, 60_000) {
            break;
        }
        tokio::time::sleep(Duration::from_millis(50)).await;
    }
    assert_eq!(sums, (20, 60_000), "Ken, Xu có nguồn gold_bar");
}

#[tokio::test]
async fn a_full_bar_is_exchanged_first_then_next_and_a_new_week_starts_over() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| {
        s.with_clock(memory_clock)
    })
    .await;
    exchange_flow(store, addr, &MEMORY_CLOCK, "vang_03", "VangBa").await;
}

/// Gửi qua thư: ví không đổi tới lúc nhận, mỗi trận một thư cho mỗi loại tiền (hai trận cùng một ms vẫn hai thư), nhận được đúng số tiền.
async fn mail_flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, user: &str, name: &str) {
    let (mut r, mut w) = new_player(addr, user, name).await;
    let id = store.character(user).await.unwrap().unwrap().id;

    // Đầy 3 lần một lúc: một thư 10 Ken, một thư 2 × 10.000 Xu.
    set_bar(&store, user, 3 * CAP - 1).await;
    let a = battle(&mut r, &mut w).await;
    assert_eq!(a.result, 1);
    assert_eq!(
        bar_notices(&a),
        [
            "Thanh vàng đã đầy, 10 Ken đã gửi vào Hòm thư.",
            "Thanh vàng đầy 2 lần, 20.000 Xu đã gửi vào Hòm thư."
        ]
    );
    let xu = a.info.character.xu;
    assert!(xu < 10_000, "Xu chưa vào ví: {xu}");
    assert_eq!(
        (a.info.character.luong, a.info.character.gold_bar),
        (0, a.gold - 1)
    );
    let mut mails = store.mails(id, 50).await.unwrap();
    mails.sort_by_key(|m| m.id);
    let got: Vec<_> = mails
        .iter()
        .map(|m| (m.body.as_str(), m.luong, m.xu, m.expires_at))
        .collect();
    assert_eq!(
        got,
        [
            (
                "Thanh vàng của bạn đã đầy 1 lần. Bấm nhận để lấy thưởng.",
                10,
                0,
                None
            ),
            (
                "Thanh vàng của bạn đã đầy 2 lần. Bấm nhận để lấy thưởng.",
                0,
                20_000,
                None
            ),
        ]
    );
    assert!(mails.iter().all(|m| m.title == "Thưởng Thanh vàng"));
    let ids: Vec<_> = mails.iter().map(|m| (m.id, m.title.clone())).collect();
    assert_eq!(a.mails, ids);

    // Trận sau, đồng hồ đứng yên: vẫn là một thư mới, không mất thưởng.
    set_bar(&store, user, CAP - 1).await;
    let b = battle(&mut r, &mut w).await;
    assert_eq!(
        bar_notices(&b),
        ["Thanh vàng đã đầy, 10.000 Xu đã gửi vào Hòm thư."]
    );
    let mails = store.mails(id, 50).await.unwrap();
    assert_eq!(mails.len(), 3);
    assert_eq!(mails.iter().map(|m| m.xu).sum::<u64>(), 30_000);
    assert_eq!(b.mails.len(), 1);

    // Thanh chưa đầy: không có thư.
    let c = battle(&mut r, &mut w).await;
    assert!(bar_notices(&c).is_empty() && c.mails.is_empty());

    // Nhận hết: tiền vào ví.
    exchange(&mut r, &mut w, c2s::MAIL_CLAIM_ALL, &[]).await;
    let p = store.character(user).await.unwrap().unwrap();
    assert_eq!((p.luong, p.xu), (10, c.info.character.xu + 30_000));
    let log = store
        .gold_bar_log(
            &GoldBarFilter {
                character_id: Some(id),
                ..Default::default()
            },
            50,
            0,
        )
        .await
        .unwrap();
    assert_eq!(log.total, 4, "gửi thư vẫn ghi lịch sử đổi");
}

#[tokio::test]
async fn rewards_by_mail_are_announced_and_claimed() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), mail_world(), fixed_day, |s| {
        s.with_clock(|| NOON)
    })
    .await;
    mail_flow(store, addr, "vang_04", "VangBon").await;
}

#[tokio::test]
async fn rewards_by_mail_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    let addr = start(pg.clone(), mail_world(), fixed_day, |s| {
        s.with_clock(|| NOON)
    })
    .await;
    mail_flow(pg, addr, &format!("thu_{tag}"), &format!("Thu{tag}")).await;
}

#[tokio::test]
async fn the_exchange_flow_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    let addr = start(pg.clone(), world(), fixed_day, |s| s.with_clock(pg_clock)).await;
    exchange_flow(
        pg,
        addr,
        &PG_CLOCK,
        &format!("vang_{tag}"),
        &format!("Vang{tag}"),
    )
    .await;
}
