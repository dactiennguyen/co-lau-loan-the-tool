//! Tự động đánh quái qua TCP (`docs/rules/auto.md`): mở cửa sổ, các lần từ chối bắt đầu, bắt đầu → đếm giờ → dừng,
//! Bùa Tự Động, hết giờ, chạy vắt qua 0:00, rời game giữa chừng, cả trên PostgreSQL.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::auto::{self, AutoRules, Status};
use game_core::data::{Catalog, SpawnDef};
use game_core::model::{AutoTime, BagItem};
use game_core::welfare::next_reset;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::auto::{self as ac, AutoStatus};
use game_storage::{MemoryStore, PgStore, Store};

/// Lời của client game gốc mà server gửi lại (`locales/auto/vi.toml`).
const PICK_MOBS: &str = "Hãy chọn ít nhất một loại quái.";
const OUT_OF_TIME: &str = "Đã hết giờ tự động, dùng Bùa Tự Động để cộng thêm giờ.";

/// 02/12/2026 10:00 giờ Việt Nam.
const T: u64 = 1_796_180_400_000;
const MIN: u64 = 60_000;
const CHARM: u32 = 727;

static CLOCK_MEMORY: AtomicU64 = AtomicU64::new(T);
static CLOCK_PG: AtomicU64 = AtomicU64::new(T);
static CLOCK_UNLIMITED: AtomicU64 = AtomicU64::new(T);

fn clock_memory() -> u64 {
    CLOCK_MEMORY.load(Ordering::SeqCst)
}

fn clock_pg() -> u64 {
    CLOCK_PG.load(Ordering::SeqCst)
}

fn clock_unlimited() -> u64 {
    CLOCK_UNLIMITED.load(Ordering::SeqCst)
}

/// Thế giới mẫu, quái 1 có ở bản đồ xuất phát (1), Bùa Tự Động như thế giới thật, 60 phút miễn phí mỗi ngày.
fn world() -> Catalog {
    let mut cat = Catalog::sample();
    cat.auto = AutoRules {
        level: 10,
        free_minutes: 60,
        unlimited: false,
    };
    cat.spawns.push(SpawnDef {
        id: 900,
        mob: 1,
        map: cat.start.map,
        x: 600,
        y: 400,
        respawn_secs: 10,
    });
    cat.items
        .push(Catalog::builtin().item(CHARM).unwrap().clone());
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

fn status(got: &[Frame]) -> Vec<AutoStatus> {
    all(got, s2c::AUTO_STATUS)
        .into_iter()
        .map(|p| ac::auto_status(p).unwrap())
        .collect()
}

fn one(got: &[Frame]) -> AutoStatus {
    let s = status(got);
    assert_eq!(s.len(), 1, "{s:?}");
    s.into_iter().next().unwrap()
}

fn st(running: bool, left: u64, used: u64) -> Status {
    Status {
        running,
        left_ms: left,
        free_used_ms: used,
        free_max_ms: 60 * MIN,
        level: 10,
    }
}

async fn account(store: &Arc<dyn Store>, user: &str) -> AutoTime {
    let id = store.character(user).await.unwrap().unwrap().id;
    let mut a = AutoTime::default();
    store
        .update_player(id, Box::new(|p| a = p.welfare.auto))
        .await
        .unwrap();
    a
}

async fn update(
    store: &Arc<dyn Store>,
    user: &str,
    f: impl FnOnce(&mut game_core::model::Player) + Send + 'static,
) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store.update_player(id, Box::new(f)).await.unwrap();
}

async fn auto_flow(
    store: Arc<dyn Store>,
    clock: &'static AtomicU64,
    tick: fn() -> u64,
    user: &str,
    name: &str,
) {
    clock.store(T, Ordering::SeqCst);
    let at = |m: u64| clock.store(T + m * MIN, Ordering::SeqCst);
    let addr = start(store.clone(), world(), fixed_day, |s| s.with_clock(tick)).await;
    let (mut r, mut w) = new_player(addr, user, name).await;

    // Cấp 1: Bắt đầu bị từ chối với lời của client game gốc, không chạy.
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::start(&[1], 3)).await;
    assert_eq!(
        one(&got),
        AutoStatus {
            kind: auto::START,
            code: auto::LOW_LEVEL,
            text: "Đạt cấp 10 để dùng tự động.".into(),
            status: st(false, 60 * MIN, 0),
        }
    );
    assert!(all(&got, s2c::NOTICE).is_empty());

    update(&store, user, |p| p.character.level = 10).await;
    // Mở cửa sổ: 60 phút miễn phí, chưa dùng.
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::open()).await;
    assert_eq!(one(&got).kind, auto::OPEN);
    assert_eq!(one(&got).status, st(false, 60 * MIN, 0));

    // Không chọn quái; quái không có ở bản đồ này.
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::start(&[], 0)).await;
    assert_eq!(
        (one(&got).code, one(&got).text.as_str()),
        (auto::NO_MOBS, PICK_MOBS)
    );
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::start(&[2], 0)).await;
    assert_eq!(one(&got).code, auto::BAD_MOB);

    // Bắt đầu → 10 phút → mở lại thấy giờ đang trôi → Dừng chốt vào database.
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::start(&[1], 3)).await;
    assert_eq!(
        one(&got),
        AutoStatus {
            kind: auto::START,
            code: auto::OK,
            text: String::new(),
            status: st(true, 60 * MIN, 0),
        }
    );
    at(10);
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::open()).await;
    assert_eq!(one(&got).status, st(true, 50 * MIN, 10 * MIN));
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::stop(auto::STOP_PLAIN)).await;
    assert_eq!(one(&got).kind, auto::STOP);
    assert_eq!(one(&got).status, st(false, 50 * MIN, 10 * MIN));
    assert_eq!(account(&store, user).await.free_used_ms, 10 * MIN);

    // Đang dừng thì giờ không trôi.
    at(40);
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::open()).await;
    assert_eq!(one(&got).status, st(false, 50 * MIN, 10 * MIN));

    // Bùa Tự Động: +60 phút, server gửi số mới.
    update(&store, user, |p| {
        p.bag.push(BagItem {
            slot: 30,
            item_id: CHARM,
            qty: 1,
            ..Default::default()
        })
    })
    .await;
    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &client::use_item(30)).await;
    let s = one(&got);
    assert_eq!(
        (s.kind, s.status),
        (auto::PUSH, st(false, 110 * MIN, 10 * MIN))
    );
    let notices: Vec<String> = all(&got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect();
    assert_eq!(
        notices,
        ["Đã dùng Bùa Tự Động 1 giờ: giờ tự động còn 1:50:00"]
    );
    assert_eq!(account(&store, user).await.bought_ms, 60 * MIN);

    // Chạy tới hết giờ: server tự dừng, báo hết giờ; Bắt đầu lại bị từ chối.
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::start(&[1], 0)).await;
    assert!(one(&got).status.running);
    at(40 + 200);
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::open()).await;
    let s = status(&got);
    assert_eq!(s.len(), 2, "{s:?}");
    assert_eq!(
        s[0],
        AutoStatus {
            kind: auto::PUSH,
            code: auto::OK,
            text: OUT_OF_TIME.into(),
            status: st(false, 0, 60 * MIN),
        }
    );
    assert_eq!(s[1].status, st(false, 0, 60 * MIN));
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::start(&[1], 0)).await;
    assert_eq!(
        (one(&got).code, one(&got).text.as_str()),
        (auto::NO_TIME, OUT_OF_TIME)
    );
    assert_eq!(
        account(&store, user).await,
        AutoTime {
            bought_ms: 0,
            day: Some(game_core::welfare::day_of(T)),
            free_used_ms: 60 * MIN,
        }
    );

    // Chạy vắt qua 0:00: ngày cũ đã hết miễn phí nên 23:00 → 0:00 trừ Bùa; 0:00 server chốt, miễn phí ngày mới về đủ
    // 60 phút và chạy tiếp; 0:30 Dừng chỉ trừ miễn phí của ngày mới.
    let midnight = next_reset(T);
    update(&store, user, |p| p.welfare.auto.bought_ms = 120 * MIN).await;
    clock.store(midnight - 60 * MIN, Ordering::SeqCst);
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::start(&[1], 0)).await;
    assert_eq!(one(&got).status, st(true, 120 * MIN, 60 * MIN));
    clock.store(midnight, Ordering::SeqCst);
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::open()).await;
    let s = status(&got);
    assert_eq!(s.len(), 2, "{s:?}");
    assert_eq!((s[0].kind, s[0].text.as_str()), (auto::PUSH, ""));
    assert_eq!(s[0].status, st(true, 120 * MIN, 0));
    assert_eq!(s[1].status, st(true, 120 * MIN, 0));
    assert_eq!(account(&store, user).await.bought_ms, 60 * MIN);
    clock.store(midnight + 30 * MIN, Ordering::SeqCst);
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::stop(auto::STOP_PLAIN)).await;
    assert_eq!(one(&got).status, st(false, 90 * MIN, 30 * MIN));
    assert_eq!(
        account(&store, user).await,
        AutoTime {
            bought_ms: 60 * MIN,
            day: Some(game_core::welfare::day_of(midnight)),
            free_used_ms: 30 * MIN,
        }
    );

    // Rời game giữa lúc chạy: server chốt 5 phút đã chạy.
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::start(&[1], 0)).await;
    assert!(one(&got).status.running);
    clock.store(midnight + 35 * MIN, Ordering::SeqCst);
    drop((r, w));
    let mut used = 0;
    for _ in 0..100 {
        used = auto::free_used(&account(&store, user).await, midnight + 35 * MIN);
        if used != 30 * MIN {
            break;
        }
        tokio::time::sleep(Duration::from_millis(20)).await;
    }
    assert_eq!(used, 35 * MIN);
}

#[tokio::test]
async fn start_counts_down_and_stop_settles_on_memory() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    auto_flow(store, &CLOCK_MEMORY, clock_memory, "auto_01", "Tự Động").await;
}

#[tokio::test]
async fn start_counts_down_and_stop_settles_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    auto_flow(
        Arc::new(pg),
        &CLOCK_PG,
        clock_pg,
        &format!("au_{tag}"),
        &format!("Tự {tag}"),
    )
    .await;
}

#[tokio::test]
async fn a_bad_auto_packet_closes_the_connection() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, world(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "auto_02", "Tự Động Hai").await;
    let f = call(&mut r, &mut w, c2s::AUTO, &[1, 0, 1]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

/// Không tính giờ rồi quản trị tắt cờ lúc đang chạy: chỉ trừ giờ chạy sau lúc tắt, không trừ 6 giờ chạy miễn phí trước đó.
#[tokio::test]
async fn turning_unlimited_off_mid_run_charges_only_after_the_switch() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let clock = &CLOCK_UNLIMITED;
    clock.store(T, Ordering::SeqCst);
    let mut cat = world();
    cat.auto.unlimited = true;
    let cell = Arc::new(std::sync::Mutex::new(None));
    let keep = cell.clone();
    let addr = start(store.clone(), cat, fixed_day, move |s| {
        *keep.lock().unwrap() = Some(s.catalog.clone());
        s.with_clock(clock_unlimited)
    })
    .await;
    let catalog = cell.lock().unwrap().clone().unwrap();
    let (mut r, mut w) = new_player(addr, "auto_03", "Tự Động Ba").await;
    update(&store, "auto_03", |p| p.character.level = 10).await;

    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::start(&[1], 0)).await;
    let s = one(&got);
    assert!(s.status.running);
    assert_eq!(s.status.left_ms, auto::UNLIMITED_LEFT_MS);

    // 6 giờ chạy không tính giờ; hai gói để chắc `watch` sau gói đầu đã chạy (dời đầu đoạn) trước khi đổi cấu hình.
    clock.store(T + 360 * MIN, Ordering::SeqCst);
    for _ in 0..2 {
        let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::open()).await;
        assert_eq!(one(&got).status.left_ms, auto::UNLIMITED_LEFT_MS);
    }
    catalog.replace(world(), "auto");

    clock.store(T + 370 * MIN, Ordering::SeqCst);
    let got = exchange(&mut r, &mut w, c2s::AUTO, &ac::stop(auto::STOP_PLAIN)).await;
    assert_eq!(one(&got).status, st(false, 50 * MIN, 10 * MIN));
    assert_eq!(account(&store, "auto_03").await.free_used_ms, 10 * MIN);
}
