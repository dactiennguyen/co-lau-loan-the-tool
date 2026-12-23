//! Phúc lợi qua TCP (`docs/rules/welfare.md`): điểm danh, quà online, quà thăng cấp, chấm đỏ, trên bộ nhớ và
//! PostgreSQL; nhận cùng lúc hai lần không nhận đôi.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::action::Outcome;
use game_core::data::Catalog;
use game_core::items::BAG_CAPACITY;
use game_core::model::{BagItem, Player};
use game_core::welfare::{self as wf, ALL, DOT_CHECK_IN, DOT_LEVEL, DOT_ONLINE};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::welfare::{self, Info, ResultInfo};
use game_server::client::{self, read_frame};
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const FULL_BAG: &str = "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";

type Conn = (OwnedReadHalf, OwnedWriteHalf);

const CHECKED: &str = "Hôm nay bạn đã điểm danh";
const NOTHING: &str = "Không có phần thưởng nào để nhận";

/// 20/11/2026 10:00 giờ Việt Nam (ngày của PL1).
const T: u64 = 1_795_143_600_000;
const MIN: u64 = 60_000;

/// Mỗi test một đồng hồ giả: các test trong file chạy song song.
static CLOCK_MEMORY: AtomicU64 = AtomicU64::new(T);
static CLOCK_PG: AtomicU64 = AtomicU64::new(T);

fn clock_memory() -> u64 {
    CLOCK_MEMORY.load(Ordering::SeqCst)
}

fn clock_pg() -> u64 {
    CLOCK_PG.load(Ordering::SeqCst)
}

/// Thế giới thật (có `[welfare]`): bảng quà chủ game chọn (admin production 12/12), bảng gốc PL1 ở test của
/// `game_core::welfare`.
async fn server(store: Arc<dyn Store>, clock: Option<fn() -> u64>) -> std::net::SocketAddr {
    start(store, Catalog::builtin(), fixed_day, |s| match clock {
        Some(c) => s.with_clock(c),
        None => s,
    })
    .await
}

async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    exchange(&mut c.0, &mut c.1, opcode, body).await
}

fn info(got: &[Frame]) -> Info {
    welfare::read_info(find(got, s2c::WELFARE_INFO)).unwrap()
}

fn result(got: &[Frame]) -> ResultInfo {
    welfare::read_result(find(got, s2c::WELFARE_RESULT)).unwrap()
}

fn dots(got: &[Frame]) -> Option<u8> {
    all(got, s2c::WELFARE_DOTS)
        .last()
        .map(|p| welfare::read_dots(p).unwrap())
}

fn notes(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

fn xu_khoa(got: &[Frame]) -> u64 {
    client::character_info(find(got, s2c::CHARACTER_INFO))
        .unwrap()
        .character
        .xu_khoa
}

async fn id_of(store: &dyn Store, user: &str) -> i64 {
    store.character(user).await.unwrap().unwrap().id
}

async fn set(store: &dyn Store, id: i64, f: impl FnOnce(&mut Player) + Send) {
    store.update_player(id, Box::new(f)).await.unwrap();
}

async fn count(store: &dyn Store, id: i64, item: u32) -> u32 {
    game_core::items::count(&store.bag(id).await.unwrap(), item)
}

fn full_bag() -> Vec<BagItem> {
    (0..BAG_CAPACITY)
        .map(|slot| BagItem {
            slot,
            item_id: 3,
            qty: 1,
            ..Default::default()
        })
        .collect()
}

/// Các gói server đã gửi mà chưa đọc, tới Pong của một Ping.
async fn rest(c: &mut Conn) -> Vec<Frame> {
    client::write_frame(&mut c.1, c2s::PING, &7u32.to_be_bytes())
        .await
        .unwrap();
    let mut got = Vec::new();
    loop {
        let f = read_frame(&mut c.0).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        got.push(f);
    }
}

/// Vào game rồi lấy các gói còn lại sau gói vào game (chấm đỏ, nếu có).
async fn enter_and_rest(c: &mut Conn) -> Vec<Frame> {
    enter(&mut c.0, &mut c.1).await;
    rest(c).await
}

async fn flow(
    store: Arc<dyn Store>,
    addr: std::net::SocketAddr,
    clock: &'static AtomicU64,
    user: &str,
    name: &str,
) {
    let st = store.as_ref();
    clock.store(T, Ordering::SeqCst);
    let mut a = new_player(addr, user, name).await;
    let me = id_of(st, user).await;
    // Chấm đỏ sau gói vào game: chưa điểm danh hôm nay.
    let got = rest(&mut a).await;
    assert_eq!(dots(&got), Some(DOT_CHECK_IN), "{:?}", opcodes(&got));

    let got = ask(&mut a, c2s::WELFARE_OPEN, &[]).await;
    let i = info(&got);
    assert_eq!(
        (
            i.month.as_str(),
            i.checked_today,
            i.day,
            i.month_days,
            i.days
        ),
        ("2026-11", false, 20, 30, 0)
    );
    assert_eq!(i.reset_at, wf::next_reset(T));
    assert_eq!(i.gifts.len(), 8);
    assert_eq!(i.statuses(wf::MONTH), [0; 4]);
    assert_eq!(i.statuses(wf::LEVEL), [0; 7]);
    assert_eq!(i.statuses(wf::ONLINE), [0; 4]);
    assert!(all(&got, s2c::WELFARE_RESULT).is_empty());

    // Điểm danh: quà vào thẳng túi hay ví, khoá.
    let got = ask(&mut a, c2s::WELFARE_CHECK_IN, &[]).await;
    let r = result(&got);
    assert!(r.ok, "{r:?}");
    assert_eq!(r.what, wf::CHECK_IN);
    let cat = Catalog::builtin();
    let pick = wf::day_pick(cat.welfare.day.len(), me, wf::day_of(T), 42);
    assert_eq!(r.pick as usize, pick);
    let g = &cat.welfare.day[pick];
    assert_eq!(
        r.text,
        format!("Điểm danh ngày 20: nhận {}", game_i18n::vi(&g.text(&cat)))
    );
    assert!(notes(&got).is_empty());
    let i = info(&got);
    assert!(i.checked_today);
    assert_eq!(i.days, 1 << 19);
    assert_eq!(i.part(wf::MONTH).unwrap().progress, 1);
    assert_eq!(dots(&got), Some(0));
    let bag = st.bag(me).await.unwrap();
    for &game_core::items::RewardItem { item: id, qty, .. } in &g.items {
        let it = bag.iter().find(|b| b.item_id == id).unwrap();
        assert!(it.locked && it.qty >= qty);
    }
    let got = ask(&mut a, c2s::WELFARE_CHECK_IN, &[]).await;
    let r = result(&got);
    assert_eq!(
        (r.ok, r.text.as_str(), r.pick),
        (false, CHECKED, wf::NO_PICK)
    );
    assert_eq!(notes(&got), [CHECKED]);
    assert!(all(&got, s2c::CHARACTER_INFO).is_empty() && all(&got, s2c::BAG_SLOTS).is_empty());
    assert_eq!(dots(&got), None, "không đổi thì không gửi lại");

    // 30 phút online: server tự đếm, chấm đỏ bật bit 0.
    clock.store(T + 30 * MIN, Ordering::SeqCst);
    let got = ask(&mut a, c2s::WELFARE_OPEN, &[]).await;
    assert_eq!(info(&got).part(wf::ONLINE).unwrap().progress, 30);
    assert_eq!(info(&got).statuses(wf::ONLINE), [1, 0, 0, 0]);
    assert_eq!(dots(&got), Some(DOT_ONLINE));
    let before = st.character(user).await.unwrap().unwrap().xu_khoa;
    let got = ask(&mut a, c2s::WELFARE_CLAIM, &welfare::claim(wf::ONLINE, ALL)).await;
    let r = result(&got);
    assert_eq!((r.ok, r.claimed.as_slice()), (true, &[47][..]));
    assert_eq!(notes(&got), ["Đã nhận 1 phần thưởng"]);
    assert_eq!(xu_khoa(&got), before + 5_000);
    assert_eq!(info(&got).statuses(wf::ONLINE), [2, 0, 0, 0]);
    assert_eq!(dots(&got), Some(0));
    let got = ask(&mut a, c2s::WELFARE_CLAIM, &welfare::claim(wf::ONLINE, ALL)).await;
    assert_eq!(notes(&got), [NOTHING]);
    assert!(!result(&got).ok);

    // Lên cấp (ngoài Phúc lợi): gói kế tiếp của người chơi mang chấm đỏ thăng cấp.
    set(st, me, |p| p.character.level = 54).await;
    let got = ask(&mut a, c2s::WELFARE_OPEN, &[]).await;
    assert_eq!(info(&got).statuses(wf::LEVEL), [1, 1, 1, 1, 1, 0, 0]);
    assert_eq!(dots(&got), Some(DOT_LEVEL));
    // Hai gói Nhận liền nhau: chỉ gói đầu được. So phần tăng, không so tổng: quà điểm danh, quà online ở trên cũng vào
    // túi và ví (quà điểm danh theo mã nhân vật, `day_pick`; trên PostgreSQL mã đổi mỗi lần chạy).
    let before = st.character(user).await.unwrap().unwrap().xu_khoa;
    let (stones, eggs) = (count(st, me, 414).await, count(st, me, 10003).await);
    client::write_frame(
        &mut a.1,
        c2s::WELFARE_CLAIM,
        &welfare::claim(wf::LEVEL, ALL),
    )
    .await
    .unwrap();
    let got = ask(&mut a, c2s::WELFARE_CLAIM, &welfare::claim(wf::LEVEL, ALL)).await;
    let results: Vec<ResultInfo> = all(&got, s2c::WELFARE_RESULT)
        .iter()
        .map(|p| welfare::read_result(p).unwrap())
        .collect();
    assert_eq!(results.len(), 2);
    assert_eq!(results[0].claimed, [303, 304, 305, 306, 307]);
    assert_eq!(results[0].text, "Đã nhận 5 phần thưởng");
    assert_eq!((results[1].ok, results[1].text.as_str()), (false, NOTHING));
    // Mốc 303–307: 10.000 + 20.000 + 30.000 + 40.000 + 50.000 Xu khóa, Đá cấp 4 10 + 15 + 20, Trứng Gà 5 + 10 + 15 + 20.
    let c = st.character(user).await.unwrap().unwrap();
    assert_eq!(c.xu_khoa, before + 150_000);
    assert_eq!(count(st, me, 414).await, stones + 45);
    assert_eq!(count(st, me, 10003).await, eggs + 50);

    // Túi đầy: mốc giữ lại, không mất.
    clock.store(T + 60 * MIN, Ordering::SeqCst);
    let bag = st.bag(me).await.unwrap();
    set(st, me, |p| p.bag = full_bag()).await;
    let got = ask(&mut a, c2s::WELFARE_CLAIM, &welfare::claim(wf::ONLINE, 48)).await;
    assert_eq!(notes(&got), [FULL_BAG]);
    assert!(!result(&got).ok);
    assert_eq!(info(&got).statuses(wf::ONLINE), [2, 1, 0, 0]);
    set(st, me, move |p| p.bag = bag).await;
    let stones = count(st, me, 415).await;
    let got = ask(&mut a, c2s::WELFARE_CLAIM, &welfare::claim(wf::ONLINE, 48)).await;
    assert_eq!(result(&got).claimed, [48]);
    assert_eq!(count(st, me, 415).await, stones + 2);
    assert!(!all(&got, s2c::BAG_SLOTS).is_empty() || !all(&got, s2c::BAG).is_empty());

    // Mã mốc lạ: chỉ bị báo; gói sai bố cục: đóng kết nối.
    let got = ask(&mut a, c2s::WELFARE_CLAIM, &welfare::claim(wf::LEVEL, 47)).await;
    assert_eq!(notes(&got), ["Không có mốc 47 trong Quà thăng cấp"]);
    assert!(all(&got, s2c::WELFARE_RESULT).is_empty());

    // Thoát lúc 70 phút, vào lại sau: phút online cộng dồn.
    clock.store(T + 70 * MIN, Ordering::SeqCst);
    drop(a);
    tokio::time::sleep(Duration::from_millis(200)).await;
    clock.store(T + 5 * 60 * MIN, Ordering::SeqCst);
    let mut a = login(addr, user).await;
    let got = enter_and_rest(&mut a).await;
    assert_eq!(dots(&got), None, "không còn gì để nhận");
    clock.store(T + 5 * 60 * MIN + 50 * MIN, Ordering::SeqCst);
    let got = ask(&mut a, c2s::WELFARE_OPEN, &[]).await;
    let i = info(&got);
    assert_eq!(i.part(wf::ONLINE).unwrap().progress, 120);
    assert_eq!(i.statuses(wf::ONLINE), [2, 2, 1, 0]);
    assert_eq!(dots(&got), Some(DOT_ONLINE));

    // Sang ngày mới (vẫn online từ hôm qua): điểm danh lại được, phút online chỉ tính từ 00:00, mốc nhận lại được.
    let tomorrow = wf::next_reset(T) + 3_600_000;
    clock.store(tomorrow, Ordering::SeqCst);
    let got = ask(&mut a, c2s::WELFARE_OPEN, &[]).await;
    let i = info(&got);
    assert!(!i.checked_today);
    assert_eq!((i.day, i.days.count_ones()), (21, 1));
    assert_eq!(i.part(wf::ONLINE).unwrap().progress, 60);
    assert_eq!(i.part(wf::ONLINE).unwrap().period, "2026-11-21");
    assert_eq!(i.statuses(wf::ONLINE), [1, 1, 0, 0]);
    assert_eq!(dots(&got), Some(DOT_CHECK_IN | DOT_ONLINE));
    let got = ask(&mut a, c2s::WELFARE_CHECK_IN, &[]).await;
    assert!(result(&got).ok);
    assert_eq!(info(&got).days, (1 << 19) | (1 << 20));

    let f = call(&mut a.0, &mut a.1, c2s::WELFARE_CLAIM, &[1, 2]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn welfare_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let addr = server(store.clone(), Some(clock_memory)).await;
    flow(store, addr, &CLOCK_MEMORY, "phuc_loi_01", "PhucLoiMot").await;
}

/// Đồng hồ thật: server tự gửi chấm đỏ lúc đủ 30 phút, không cần gói nào của client.
#[tokio::test]
async fn online_dot_comes_by_itself() {
    let store = Arc::new(MemoryStore::default());
    let addr = server(store.clone(), None).await;
    drop(new_player(addr, "phuc_loi_02", "PhucLoiHai").await);
    tokio::time::sleep(Duration::from_millis(100)).await;
    let me = id_of(store.as_ref(), "phuc_loi_02").await;
    let now = game_core::common::time::now_ms();
    set(store.as_ref(), me, move |p| {
        wf::check_in(&Catalog::builtin(), p, now, 0, &mut Outcome::default()).unwrap();
        p.welfare.online_day = Some(wf::day_of(now));
        p.welfare.online_secs = 30 * 60 - 1;
    })
    .await;
    let mut a = login(addr, "phuc_loi_02").await;
    let got = enter_and_rest(&mut a).await;
    assert_eq!(dots(&got), None, "29 phút 59 giây, đã điểm danh");
    let f = tokio::time::timeout(Duration::from_secs(3), read_frame(&mut a.0))
        .await
        .expect("server phải tự gửi chấm đỏ")
        .unwrap();
    assert_eq!(
        (f.opcode, welfare::read_dots(&f.payload)),
        (s2c::WELFARE_DOTS, Some(DOT_ONLINE))
    );
}

#[tokio::test]
async fn claims_are_refused_in_battle() {
    let store = Arc::new(MemoryStore::default());
    let mut cat = Catalog::builtin();
    let sp = cat.spawns.iter().find(|s| s.map == 1).unwrap().clone();
    cat.start = game_core::data::Start {
        map: sp.map,
        x: sp.x,
        y: sp.y,
    };
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let mut a = new_player(addr, "phuc_loi_03", "PhucLoiBa").await;
    let got = ask(&mut a, c2s::CHALLENGE, &client::challenge(sp.id)).await;
    assert!(
        !all(&got, s2c::BATTLE_START).is_empty(),
        "{:?}",
        notes(&got)
    );
    for (op, body) in [
        (c2s::WELFARE_CHECK_IN, Vec::new()),
        (c2s::WELFARE_CLAIM, welfare::claim(wf::ONLINE, ALL)),
    ] {
        assert_eq!(notes(&ask(&mut a, op, &body).await), ["Đang trong trận"]);
    }
    assert!(!all(
        &ask(&mut a, c2s::WELFARE_OPEN, &[]).await,
        s2c::WELFARE_INFO
    )
    .is_empty());
}

/// Hai transaction cùng nhận một phần: đúng một bên được.
async fn race(store: Arc<dyn Store>, id: i64) {
    let cat = Arc::new(Catalog::builtin());
    store
        .update_player(
            id,
            Box::new(|p| {
                p.character.level = 54;
                p.character.xu_khoa = 0;
                p.bag.clear();
                p.welfare.level_claimed.clear();
            }),
        )
        .await
        .unwrap();
    let claim_once = |store: Arc<dyn Store>, cat: Arc<Catalog>| async move {
        let mut got = Vec::new();
        store
            .update_player(
                id,
                Box::new(|p| {
                    let mut out = Outcome::default();
                    got = wf::claim(&cat, p, wf::LEVEL, ALL, None, T, &mut out)
                        .unwrap()
                        .claimed;
                }),
            )
            .await
            .unwrap();
        got
    };
    let (x, y) = tokio::join!(
        claim_once(store.clone(), cat.clone()),
        claim_once(store.clone(), cat.clone())
    );
    assert_eq!(x.len() + y.len(), 5, "{x:?} {y:?}");
    assert!(x.is_empty() || y.is_empty(), "{x:?} {y:?}");
    let mut p = Player::default();
    store
        .update_player(id, Box::new(|q| p = q.clone()))
        .await
        .unwrap();
    assert_eq!(p.character.xu_khoa, 150_000);
    assert_eq!(p.welfare.level_claimed, [303, 304, 305, 306, 307]);
    assert_eq!(game_core::items::count(&p.bag, 10003), 50);
}

#[tokio::test]
async fn parallel_claims_on_memory() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = server(store.clone(), None).await;
    drop(new_player(addr, "phuc_loi_04", "PhucLoiBon").await);
    let id = id_of(store.as_ref(), "phuc_loi_04").await;
    race(store, id).await;
}

#[tokio::test]
async fn welfare_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = game_core::common::time::now_ms() % 100_000_000;
    let addr = server(pg.clone(), Some(clock_pg)).await;
    let user = format!("pl{tag}");
    flow(pg.clone(), addr, &CLOCK_PG, &user, &format!("Phuc{tag}")).await;

    // Đọc lại từ database: mặt nạ, mốc đã nhận, phút online.
    let id = id_of(pg.as_ref(), &user).await;
    let mut p = Player::default();
    pg.update_player(id, Box::new(|q| p = q.clone()))
        .await
        .unwrap();
    let w = &p.welfare;
    assert_eq!(w.month, 202_611);
    assert_eq!(w.days, (1 << 19) | (1 << 20));
    assert_eq!(w.level_claimed, [303, 304, 305, 306, 307]);
    assert_eq!(w.online_day, Some(wf::day_of(wf::next_reset(T))));

    let other = format!("pr{tag}");
    drop(new_player(addr, &other, &format!("Dua{tag}")).await);
    let id = id_of(pg.as_ref(), &other).await;
    race(pg, id).await;
}
