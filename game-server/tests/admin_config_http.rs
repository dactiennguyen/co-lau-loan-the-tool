//! Cấu hình sửa lúc chạy qua HTTP thật, người chơi qua TCP thật (docs/rules/admin.md#cấu-hình): bảng rơi đổi thì
//! trận sau rơi theo bảng mới; dựng lại server trên cùng database thì bản sửa còn.

mod common;

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_admin::Admin;
use game_core::data::{Catalog, Start};
use game_core::ground::{DropBand, DropRoll};
use game_protocol::{c2s, s2c};
use game_server::client::{self, GroundRow};
use game_server::{serve, Shared};
use game_storage::{MemoryStore, PgStore, Store};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::net::{TcpListener, TcpStream};

/// Các test PostgreSQL của file này chạy lần lượt: chúng đổi cấu hình lưu chung trong database (sự kiện Xu khóa 200%,
/// bảng đồ rơi, cửa hàng, boss bản đồ) và server dựng lúc đó đọc cấu hình ấy. Chạy song song thì test lịch sử có lúc
/// thấy Xu khóa gấp đôi (CI 01/12: 274 thay vì 137).
static PG_SERIAL: tokio::sync::Mutex<()> = tokio::sync::Mutex::const_new(());

fn roll(item: u32, qty: u32) -> DropRoll {
    DropRoll {
        chance: 1.0,
        items: vec![item],
        gear_level: None,
        min: qty,
        max: qty,
        quality: 1,
        unlocked: 0.0,
    }
}

/// Lợn Rừng (quái 1) yếu, hồi sinh ngay; mặc định chỉ rơi 137 Xu khóa.
fn arena() -> Catalog {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    (m.hp, m.attack) = (20, 0);
    m.drops.clear();
    cat.spawns
        .iter_mut()
        .find(|s| s.id == 1)
        .unwrap()
        .respawn_secs = 0;
    cat.drop_bands = vec![DropBand {
        min_level: 1,
        max_level: 30,
        chests: Vec::new(),
        rolls: vec![roll(41, 137)],
    }];
    cat
}

/// Dữ liệu đi kèm, vào game cạnh Lái Buôn (NPC 106: Vũ khí, Dược phẩm, Cửa hàng [Kim]).
fn market_world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 1,
        x: 576,
        y: 416,
    };
    // Như smith_tcp: chỉ nhiệm vụ ngày Nâng cấp (dữ liệu vẫn hợp lệ, không có gói nhiệm vụ chen vào).
    for q in &mut cat.daily.quests {
        q.enabled = q.kind == game_core::daily::DailyKind::Upgrade;
    }
    cat.welfare = Default::default();
    cat
}

fn shared_of(store: Arc<dyn Store>) -> Shared {
    shared_with(store, arena())
}

fn shared_with(store: Arc<dyn Store>, cat: Catalog) -> Shared {
    Shared::with_today(store, fixed_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(cat)
        .with_seed(42)
}

/// Cổng game và cổng admin trên một `Shared`, đã áp dụng cấu hình đã lưu như lúc khởi động.
async fn start_both(store: Arc<dyn Store>, tag: &str) -> (SocketAddr, AdminApi) {
    start_with(store, arena(), tag).await
}

/// `tag` riêng cho mỗi test (tài khoản quản trị test `test_<tag>`, xoá ở cuối bằng `drop_admin`).
async fn start_with(store: Arc<dyn Store>, cat: Catalog, tag: &str) -> (SocketAddr, AdminApi) {
    let game = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let admin = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let (user, id, pwd) = test_admin(store.as_ref(), tag).await;
    let addrs = (
        game.local_addr().unwrap(),
        AdminApi {
            addr: admin.local_addr().unwrap(),
            user,
            id,
            pwd,
        },
    );
    let shared = shared_with(store.clone(), cat);
    shared.apply_saved().await.unwrap();
    tokio::spawn(serve(game, shared.clone()));
    tokio::spawn(game_admin::serve(
        admin,
        Admin::new(shared, "test")
            .with_iterations(1_000)
            .with_jwt_secret(ADMIN_JWT_SECRET),
        None,
    ));
    addrs
}

/// HTTP/1.1 tối thiểu; trả `data` khi thành công, cả envelope khi lỗi.
async fn http(api: AdminApi, method: &str, path: &str, body: Option<Value>) -> (u16, Value) {
    let mut s = TcpStream::connect(api.addr).await.unwrap();
    let body = body.map(|b| b.to_string()).unwrap_or_default();
    let req = format!(
        "{method} {path} HTTP/1.1\r\nHost: 127.0.0.1\r\nAuthorization: {}\r\n\
         Content-Type: application/json\r\nContent-Length: {}\r\nConnection: close\r\n\r\n{body}",
        api.auth(),
        body.len()
    );
    s.write_all(req.as_bytes()).await.unwrap();
    let mut raw = Vec::new();
    tokio::time::timeout(Duration::from_secs(30), s.read_to_end(&mut raw))
        .await
        .expect("HTTP trả lời kịp")
        .unwrap();
    let text = String::from_utf8_lossy(&raw);
    let (head, rest) = text.split_once("\r\n\r\n").expect("có phần thân");
    let status: u16 = head.split(' ').nth(1).unwrap().parse().unwrap();
    let v: Value = serde_json::from_str(rest).unwrap_or_else(|_| panic!("không phải JSON: {rest}"));
    if v["success"] == true {
        (status, v["data"].clone())
    } else {
        (status, v)
    }
}

/// Thắng một trận Lợn Rừng, trả các món rơi xuống đất.
async fn win(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<GroundRow> {
    win_exp(r, w).await.1
}

/// Thắng một trận Lợn Rừng, trả EXP nhận được và các món rơi xuống đất.
async fn win_exp(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> (u64, Vec<GroundRow>) {
    let got = exchange(r, w, c2s::CHALLENGE, &client::challenge(1)).await;
    let board = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;
    let got = fight_to_the_end(r, w, board).await;
    let end = client::battle_end(find(&got, s2c::BATTLE_END)).unwrap();
    assert_eq!(end.0, 1, "thắng");
    let ground = all(&got, s2c::GROUND_ADD)
        .into_iter()
        .flat_map(|p| client::ground_items(p).unwrap().1)
        .collect();
    (end.1, ground)
}

async fn drops_flow(store: Arc<dyn Store>, tag: &str) {
    let (game, admin) = start_both(store.clone(), &format!("drops_{tag}")).await;
    let (mut r, mut w) = new_player(game, &format!("cf{tag}"), &format!("Cau{tag}")).await;
    let items: Vec<u32> = win(&mut r, &mut w)
        .await
        .iter()
        .map(|g| g.item_id)
        .collect();
    assert_eq!(items, [41], "mặc định chỉ có Xu khóa");

    // Admin thêm một dòng rơi 100% Áo vải (món 4) vào nhóm cấp 1–30.
    let bands = json!([{ "min_level": 1, "max_level": 30, "rolls": [
        { "chance": 1.0, "items": [41], "min": 137, "max": 137, "quality": 1 },
        { "chance": 1.0, "items": [4], "min": 1, "max": 1, "quality": 1 },
    ] }]);
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/drop_bands?dryRun=true",
        Some(json!({ "value": bands })),
    )
    .await;
    assert_eq!((st, &d["applied"]), (200, &json!(false)), "{d}");
    assert!(!d["changes"].as_array().unwrap().is_empty(), "{d}");
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/drop_bands",
        Some(json!({ "value": bands, "note": format!("test {tag}") })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    let mut items: Vec<u32> = win(&mut r, &mut w)
        .await
        .iter()
        .map(|g| g.item_id)
        .collect();
    items.sort();
    assert_eq!(items, [4, 41], "trận sau rơi theo bảng mới");
    drop((r, w));

    // Dựng lại server trên cùng database: bản sửa còn.
    let again = shared_of(store.clone());
    again.catalog.apply_saved(store.as_ref()).await.unwrap();
    assert_eq!(again.cat().drop_bands[0].rolls.len(), 2);

    // Về mặc định để database dùng chung (PostgreSQL dev) không giữ bản sửa của test.
    let (st, _) = http(admin, "DELETE", "/api/v1/admin/config/drop_bands", None).await;
    assert_eq!(st, 200);
    let again = shared_of(store.clone());
    again.catalog.apply_saved(store.as_ref()).await.unwrap();
    assert_eq!(again.cat().drop_bands[0].rolls.len(), 1);
    // Database dùng chung không giữ tài khoản quản trị test.
    drop_admin(store.as_ref(), admin).await;
}

#[tokio::test]
async fn drop_table_changes_apply_to_the_next_battle_in_memory() {
    drops_flow(Arc::new(MemoryStore::default()), "mem01").await;
}

#[tokio::test]
async fn drop_table_changes_apply_to_the_next_battle_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let _one = PG_SERIAL.lock().await;
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    drops_flow(pg, &format!("{tag:08}")).await;
}

async fn shop_flow(store: Arc<dyn Store>, tag: &str) {
    let cat = market_world();
    let user = format!("cs{tag}");
    game_server::accounts::register(
        store.as_ref(),
        &tokio::sync::Semaphore::new(1),
        form(&user),
        fixed_day(),
    )
    .await
    .unwrap();
    let id =
        game_server::characters::create(store.as_ref(), &cat, &user, &format!("Shop{tag}"), [0; 6])
            .await
            .unwrap()
            .id;
    store
        .update_player(id, Box::new(|p| p.character.xu_khoa = 100_000))
        .await
        .unwrap();
    let (game, admin) = start_with(store.clone(), cat, &format!("shop_{tag}")).await;
    let (mut r, mut w) = login(game, &user).await;
    enter(&mut r, &mut w).await;

    // Mở cửa hàng: Hoàn Linh Dược (cửa hàng 6, ô 4) giá 1.000 Xu khóa.
    let got = exchange(&mut r, &mut w, c2s::OPEN_SHOP, &106u32.to_be_bytes()).await;
    let list = client::shop(find(&got, s2c::SHOP)).unwrap();
    let price = |l: &client::ShopList| {
        l.shops
            .iter()
            .find(|s| s.id == 6)
            .unwrap()
            .rows
            .iter()
            .find(|r| r.slot == 4)
            .unwrap()
            .price
    };
    assert_eq!(price(&list), 1_000);

    // Admin đổi giá lúc người chơi đang mở cửa hàng.
    let (_, cfg) = http(admin, "GET", "/api/v1/admin/config/shops", None).await;
    let mut shops = cfg["value"].clone();
    for s in shops.as_array_mut().unwrap() {
        if s["id"] == 6 {
            for r in s["rows"].as_array_mut().unwrap() {
                if r["slot"] == 4 {
                    r["price"] = json!(2_000);
                }
            }
        }
    }
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/shops",
        Some(json!({ "value": shops, "version": cfg["version"] })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    assert!(d["warnings"].as_array().unwrap().is_empty(), "{d}");

    // Mua theo cửa hàng cũ: bị từ chối, nhận lại cửa hàng mới; mở lại thì mua theo giá mới.
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(106, 6, 4, 1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).unwrap(),
        "Cửa hàng vừa cập nhật, hãy mở lại"
    );
    assert_eq!(price(&client::shop(find(&got, s2c::SHOP)).unwrap()), 2_000);
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(106, 6, 4, 1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).unwrap(),
        "Bạn vừa mua thành công! 1 Hoàn Linh Dược"
    );
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu_khoa, 100_000 - 2_000);
    drop((r, w));

    let (st, _) = http(admin, "DELETE", "/api/v1/admin/config/shops", None).await;
    assert_eq!(st, 200);
    // Database dùng chung không giữ tài khoản quản trị test.
    drop_admin(store.as_ref(), admin).await;
}

#[tokio::test]
async fn a_price_change_refuses_the_old_shop_then_sells_at_the_new_price() {
    shop_flow(Arc::new(MemoryStore::default()), "mem01").await;
}

#[tokio::test]
async fn a_price_change_works_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let _one = PG_SERIAL.lock().await;
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    shop_flow(pg, &format!("{tag:08}")).await;
}

async fn events_flow(store: Arc<dyn Store>, tag: &str) {
    // EXP theo ô rơi, ô sao trong trận thay đổi theo bàn cờ; bỏ đi để hai trận so được với nhau.
    let mut cat = arena();
    (cat.battle.exp_per_drop, cat.battle.exp_per_star) = (0, 0);
    let (game, admin) = start_with(store.clone(), cat, &format!("events_{tag}")).await;
    let xu_khoa = |g: &[GroundRow]| {
        g.iter()
            .filter(|g| g.item_id == 41)
            .map(|g| g.qty)
            .sum::<u32>()
    };

    let (mut r, mut w) = new_player(game, &format!("ea{tag}"), &format!("EvA{tag}")).await;
    let (exp, ground) = win_exp(&mut r, &mut w).await;
    assert!(exp > 0);
    assert_eq!(xu_khoa(&ground), 137, "mức gốc 100%");
    drop((r, w));

    // Admin bật EXP ×2 và Xu khóa ×2 ở mức gốc; người chơi mới cùng cấp thắng cùng quái.
    let (_, ev) = http(admin, "GET", "/api/v1/admin/events", None).await;
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/events",
        Some(json!({ "expPercent": 200, "xuKhoaPercent": 200, "version": ev["version"] })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    assert_eq!(d["effective"]["expPercent"], 200, "{d}");
    let (mut r, mut w) = new_player(game, &format!("eb{tag}"), &format!("EvB{tag}")).await;
    let (doubled, ground) = win_exp(&mut r, &mut w).await;
    assert_eq!(doubled, exp * 2, "EXP gấp đôi");
    assert_eq!(xu_khoa(&ground), 274, "Xu khóa gấp đôi");
    drop((r, w));

    // Dựng lại server trên cùng database: mức gốc còn.
    let again = shared_of(store.clone());
    again.apply_saved().await.unwrap();
    assert_eq!(again.events.exp_percent(), 200);

    // Về mức mặc định để database dùng chung không giữ sự kiện của test.
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/events",
        Some(
            json!({ "expPercent": 100, "xuKhoaPercent": ev["xuKhoaDefault"], "dropPercent": 100 }),
        ),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    assert_eq!(d["effective"]["expPercent"], 100, "{d}");
    // Database dùng chung không giữ tài khoản quản trị test.
    drop_admin(store.as_ref(), admin).await;
}

#[tokio::test]
async fn an_exp_event_doubles_the_exp_of_the_next_battle_in_memory() {
    events_flow(Arc::new(MemoryStore::default()), "mem01").await;
}

#[tokio::test]
async fn an_exp_event_works_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let _one = PG_SERIAL.lock().await;
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    events_flow(pg, &format!("{tag:08}")).await;
}

/// Báo lệch world.toml (migration 0041): `base_hash` đọc lại đúng ở mọi hàm của `ConfigStore`; khởi động trên
/// `world.toml` đã đổi thì `apply_saved` cảnh báo mà vẫn chạy bản sửa.
async fn base_hash_flow(store: Arc<dyn Store>, tag: &str) {
    use game_storage::ConfigVersion;
    let row = |key: &str, value: Option<&str>, base: Option<&str>| ConfigVersion {
        id: 0,
        key: key.into(),
        value: value.map(Into::into),
        at: 1,
        actor: "test".into(),
        note: None,
        base_hash: base.map(Into::into),
    };
    // Khoá riêng của lần chạy này (không phải mục của world.toml: server bỏ qua).
    let key = format!("test_base_{tag}");
    let a = store
        .config_save(row(&key, Some(r#"{"x": 1}"#), Some("ab12")))
        .await
        .unwrap();
    let b = store.config_save(row(&key, None, None)).await.unwrap();
    let c = store
        .config_save(row(&key, Some(r#"{"x": 2}"#), None))
        .await
        .unwrap();
    assert_eq!(
        store
            .config_get(a)
            .await
            .unwrap()
            .unwrap()
            .base_hash
            .as_deref(),
        Some("ab12")
    );
    assert_eq!(store.config_get(b).await.unwrap().unwrap().base_hash, None);
    let latest = store.config_latest().await.unwrap();
    let last = latest.iter().find(|r| r.key == key).unwrap();
    assert_eq!((last.id, last.base_hash.clone()), (c, None));
    let h = store.config_history(&key, 10, 0).await.unwrap();
    let hashes: Vec<Option<&str>> = h.rows.iter().map(|r| r.base_hash.as_deref()).collect();
    assert_eq!(hashes, [None, None, Some("ab12")]);

    // Bản sửa Đổi Kim làm trên world.toml lúc đó, rồi world.toml đổi mục này.
    let _one = PG_SERIAL.lock().await;
    let cat = Catalog::builtin();
    let first = shared_with(store.clone(), cat.clone());
    let mut ex = cat.kim_exchange.clone();
    ex.xu += 1000;
    let value = serde_json::to_string(&ex).unwrap();
    let hash = first.catalog.default_hash("kim_exchange").unwrap();
    store
        .config_save(row("kim_exchange", Some(&value), Some(&hash)))
        .await
        .unwrap();
    let same = shared_with(store.clone(), cat.clone());
    // Chỉ xét câu của Đổi Kim: database dùng chung có thể còn bản sửa cũ của mục khác.
    let w = same.apply_saved().await.unwrap();
    assert!(!w.iter().any(|x| x.contains("kim_exchange")), "{w:?}");
    let mut changed = cat.clone();
    changed.kim_exchange.xu_khoa += 7;
    let again = shared_with(store.clone(), changed);
    let w = again.apply_saved().await.unwrap();
    assert!(
        w.iter()
            .any(|x| x.contains("kim_exchange") && x.contains("world.toml cũ")),
        "{w:?}"
    );
    assert_eq!(again.cat().kim_exchange.xu, ex.xu, "vẫn chạy bản sửa");
    // Database dùng chung không giữ bản sửa của test.
    store
        .config_save(row("kim_exchange", None, None))
        .await
        .unwrap();
}

#[tokio::test]
async fn config_rows_keep_their_world_toml_hash_in_memory() {
    base_hash_flow(Arc::new(MemoryStore::default()), "mem01").await;
}

#[tokio::test]
async fn config_rows_keep_their_world_toml_hash_on_postgres() {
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
    base_hash_flow(pg, &format!("{tag:08}")).await;
}

/// Đợi task ghi lịch sử (gom lô tối đa 1 giây) ghi xong: hỏi lại tới khi `total` đủ.
async fn wait_total(admin: AdminApi, path: &str, at_least: u64) -> Value {
    for _ in 0..50 {
        let (st, d) = http(admin, "GET", path, None).await;
        assert_eq!(st, 200, "{d}");
        if d["total"].as_u64().unwrap_or(0) >= at_least {
            return d;
        }
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    panic!("{path}: chưa có {at_least} dòng");
}

async fn history_flow(store: Arc<dyn Store>, tag: &str) {
    let (game, admin) = start_both(store.clone(), &format!("history_{tag}")).await;
    let user = format!("ch{tag}");
    let (mut r, mut w) = new_player(game, &user, &format!("Su{tag}")).await;
    let id = store.character(&user).await.unwrap().unwrap().id;

    // Một trận thắng: dòng trận có 137 Xu khóa rơi; nhặt lên thì có dòng đồ nguồn "pickup".
    let ground = win(&mut r, &mut w).await;
    assert_eq!(ground.len(), 1);
    let got = exchange(&mut r, &mut w, c2s::PICK_UP, &client::pick_up(ground[0].id)).await;
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    let b = wait_total(admin, &format!("/api/v1/admin/players/{id}/battles"), 1).await;
    let row = &b["items"][0];
    assert_eq!(
        (row["mob"].clone(), row["result"].clone()),
        (json!(1), json!("won")),
        "{row}"
    );
    assert_eq!(
        row["drops"],
        json!([{ "item": 41, "name": row["drops"][0]["name"], "qty": 137, "quality": 0, "locked": true }])
    );
    assert_eq!(
        (row["rolled"].clone(), row["dropPercent"].clone()),
        (json!(true), json!(100))
    );
    let items = wait_total(
        admin,
        &format!("/api/v1/admin/players/{id}/items?source=pickup"),
        1,
    )
    .await;
    let it = &items["items"][0];
    assert_eq!(
        (it["item"].clone(), it["qty"].clone()),
        (json!(41), json!(137)),
        "{it}"
    );
    assert_eq!(it["balanceAfter"], json!(info.character.xu_khoa));

    // Thư có Xu: nhận thư đổi túi trong database rồi mới qua `act`, vẫn có dòng nguồn "mail".
    let (st, d) = http(
        admin,
        "POST",
        "/api/v1/admin/mails",
        Some(
            json!({ "to": [id], "title": "Quà", "body": "", "xu": 777, "xuKhoa": 0, "kim": 0,
                     "items": [], "dedupKey": format!("hist-{tag}") }),
        ),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    exchange(&mut r, &mut w, c2s::MAIL_CLAIM_ALL, &[]).await;
    let items = wait_total(
        admin,
        &format!("/api/v1/admin/players/{id}/items?source=mail"),
        1,
    )
    .await;
    let it = &items["items"][0];
    assert_eq!(
        (it["item"].clone(), it["qty"].clone()),
        (json!(40), json!(777)),
        "{it}"
    );

    // Quản trị viên sửa tiền: nguồn "admin" (đẩy ra trước vì đang online).
    let (st, d) = http(
        admin,
        "PATCH",
        &format!("/api/v1/admin/players/{id}"),
        Some(json!({ "xu": 12_345, "kick": true })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    let items = wait_total(
        admin,
        &format!("/api/v1/admin/players/{id}/items?source=admin"),
        1,
    )
    .await;
    let it = &items["items"][0];
    assert_eq!(
        (it["item"].clone(), it["balanceAfter"].clone()),
        (json!(40), json!(12_345)),
        "{it}"
    );

    let (st, s) = http(
        admin,
        "GET",
        "/api/v1/admin/stats/drops?days=1&mobs=1",
        None,
    )
    .await;
    assert_eq!(st, 200, "{s}");
    assert!(s["battles"].as_u64().unwrap() >= 1, "{s}");
    let g = &s["byMob"][0];
    assert_eq!(g["mob"], 1);
    let xk = g["items"]
        .as_array()
        .unwrap()
        .iter()
        .find(|i| i["item"] == 41)
        .unwrap();
    // Database dùng chung: thống kê 1 ngày gồm cả trận của test khác (cùng quái, cùng đồ rơi cố định), nên không so
    // đúng 137 mà so kỳ vọng với số rơi thật và cờ `ok`.
    assert!(
        (xk["expected"].as_f64().unwrap() - xk["actual"].as_f64().unwrap()).abs() < 1e-6,
        "{xk}"
    );
    assert_eq!(xk["ok"], true, "{xk}");
    // Database dùng chung không giữ tài khoản quản trị test.
    drop_admin(store.as_ref(), admin).await;
}

#[tokio::test]
async fn battles_and_item_changes_are_recorded_in_memory() {
    history_flow(Arc::new(MemoryStore::default()), "mem01").await;
}

#[tokio::test]
async fn battles_and_item_changes_are_recorded_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let _one = PG_SERIAL.lock().await;
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    history_flow(pg, &format!("{tag:08}")).await;
}

/// Gói server tự đẩy tới giờ (đọc tới PONG của một PING).
async fn pushed(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<game_protocol::Frame> {
    client::write_frame(w, c2s::PING, &7u32.to_be_bytes())
        .await
        .unwrap();
    let mut got = Vec::new();
    loop {
        let f = client::read_frame(r).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        got.push(f);
    }
}

/// Trạng thái của Thủ Lĩnh Sơn Tặc (spawn 34, Làng Thanh Khê) trong gói Mobs; 2 là không có ở khu này.
fn boss_state(frames: &[game_protocol::Frame]) -> Option<u8> {
    let f = frames.iter().rev().find(|f| f.opcode == s2c::MOBS)?;
    client::mobs(&f.payload)?
        .iter()
        .find(|m| m.spawn == 34)
        .map(|m| m.state)
}

/// Admin tắt boss bản đồ qua HTTP: người đứng trong khu nhận gói Mobs mới ngay (boss biến mất); bản sửa còn sau khi
/// dựng lại server; về mặc định thì boss lại ra.
async fn map_boss_flow(store: Arc<dyn Store>, tag: &str) {
    let (game, admin) = start_with(store.clone(), market_world(), &format!("mapboss_{tag}")).await;
    let (mut r, mut w) = new_player(game, &format!("mb{tag}"), &format!("Boss{tag}")).await;
    let got = exchange(&mut r, &mut w, c2s::ZONE_SWITCH, &client::zones::switch(3)).await;
    let alive = boss_state(&got);
    assert!(alive.is_some_and(|s| s != 2), "boss có ở khu 3: {alive:?}");

    let (st, d) = http(admin, "GET", "/api/v1/admin/map-bosses", None).await;
    assert_eq!(st, 200, "{d}");
    let version = d["version"].as_u64().unwrap();
    let row = d["bosses"]
        .as_array()
        .unwrap()
        .iter()
        .find(|b| b["spawn"] == 34)
        .unwrap()
        .clone();
    assert!(
        row["live"]
            .as_array()
            .unwrap()
            .iter()
            .any(|l| l["zone"] == 3),
        "{row}"
    );

    let (st, d) = http(
        admin,
        "PATCH",
        "/api/v1/admin/map-bosses/34",
        Some(json!({ "enabled": false, "version": version, "note": format!("test {tag}") })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    assert_eq!(
        boss_state(&pushed(&mut r, &mut w).await),
        Some(2),
        "gói Mobs đẩy ngay khi tắt"
    );

    // Dựng lại server trên cùng database: vẫn tắt.
    let again = shared_with(store.clone(), market_world());
    again.catalog.apply_saved(store.as_ref()).await.unwrap();
    assert!(!again.cat().map_boss(34).unwrap().enabled);

    // Về mặc định (database dùng chung không giữ bản sửa của test): boss lại ra ở khu 3.
    let (st, d) = http(admin, "DELETE", "/api/v1/admin/config/map_bosses", None).await;
    assert_eq!(st, 200, "{d}");
    assert!(boss_state(&pushed(&mut r, &mut w).await).is_some_and(|s| s != 2));
    // Database dùng chung không giữ tài khoản quản trị test.
    drop_admin(store.as_ref(), admin).await;
}

#[tokio::test]
async fn disabling_a_map_boss_over_http_hides_it_in_memory() {
    map_boss_flow(Arc::new(MemoryStore::default()), "mem01").await;
}

#[tokio::test]
async fn disabling_a_map_boss_works_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let _one = PG_SERIAL.lock().await;
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    map_boss_flow(pg, &format!("{tag:08}")).await;
}

/// Pháp sư (khoá `smith`, docs/remake/admin-config-plan.md#đợt-2): admin đổi R và phí của +0→+1, người đang đứng ở Pháp
/// sư hỏi giá lần sau thấy tỉ lệ và phí mới, không cần vào lại game.
#[tokio::test]
async fn a_smith_change_shows_in_the_next_quote() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let mut cat = market_world();
    cat.start = Start {
        map: 1,
        x: 712,
        y: 512,
    };
    let user = "csmith01".to_string();
    game_server::accounts::register(
        store.as_ref(),
        &tokio::sync::Semaphore::new(1),
        form(&user),
        fixed_day(),
    )
    .await
    .unwrap();
    let id = game_server::characters::create(store.as_ref(), &cat, &user, "Smithmem01", [0; 6])
        .await
        .unwrap()
        .id;
    let durability = cat.max_durability(306);
    store
        .update_player(
            id,
            Box::new(move |p| {
                (p.character.level, p.character.xu_khoa) = (60, 100_000);
                p.bag = vec![
                    game_core::model::BagItem {
                        slot: 0,
                        item_id: 306, // Nhẫn Trơn +0
                        qty: 1,
                        durability,
                        ..Default::default()
                    },
                    game_core::model::BagItem {
                        slot: 1,
                        item_id: 411, // Đá cấp 1
                        qty: 5,
                        locked: true,
                        ..Default::default()
                    },
                ];
            }),
        )
        .await
        .unwrap();
    let (game, admin) = start_with(store.clone(), cat, "smith_mem01").await;
    let (mut r, mut w) = login(game, &user).await;
    enter(&mut r, &mut w).await;
    let ask = client::smith_upgrade(false, false, 0, None, &[(1, 1)]);
    let quote = |got: &[game_protocol::Frame]| {
        client::read_smith_quote(find(got, s2c::SMITH_QUOTE)).unwrap()
    };
    let q = quote(&exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &ask).await);
    // Mặc định đo từ game gốc: 1 Đá cấp 1 / R 6 = 16%, phí nhẫn 10 Xu khóa.
    assert_eq!((q.rate, q.fee), (16, 10));

    let (_, cfg) = http(admin, "GET", "/api/v1/admin/config/smith", None).await;
    let mut smith = cfg["value"].clone();
    smith["steps"][0]["need"] = json!(2);
    smith["steps"][0]["fee_ring"] = json!(55);
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/smith",
        Some(json!({ "value": smith, "version": cfg["version"] })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    let q = quote(&exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &ask).await);
    assert_eq!((q.rate, q.fee), (50, 55));
    drop((r, w));
    drop_admin(store.as_ref(), admin).await;
}

/// Tài khoản và nhân vật tạo sẵn (offline), sửa bằng `f` trước khi server chạy.
async fn ready_player(
    store: &Arc<dyn Store>,
    cat: &Catalog,
    user: &str,
    name: &str,
    f: impl FnOnce(&mut game_core::model::Player) + Send + 'static,
) {
    game_server::accounts::register(
        store.as_ref(),
        &tokio::sync::Semaphore::new(1),
        form(user),
        fixed_day(),
    )
    .await
    .unwrap();
    let id = game_server::characters::create(store.as_ref(), cat, user, name, [0; 6])
        .await
        .unwrap()
        .id;
    store.update_player(id, Box::new(f)).await.unwrap();
}

/// Mở hộp (khoá `open`, docs/remake/admin-config-plan.md#đợt-3): admin đổi phí và bảng quà của Trứng Gà, người đang
/// online hỏi bảng phí thấy phí mới, đập ra đúng quà mới; về mặc định thì phí cũ.
async fn open_box_flow(store: Arc<dyn Store>, tag: &str) {
    use game_server::client::open as oc;
    let cat = market_world();
    let user = format!("copen{tag}");
    ready_player(&store, &cat, &user, &format!("Open{tag}"), |p| {
        p.character.xu_khoa = 10_000;
        p.bag = vec![game_core::model::BagItem {
            slot: 0,
            item_id: 10003, // Trứng Gà
            qty: 2,
            locked: true,
            ..Default::default()
        }];
    })
    .await;
    let (game, admin) = start_with(store.clone(), cat, &format!("open_{tag}")).await;
    let (mut r, mut w) = login(game, &user).await;
    enter(&mut r, &mut w).await;
    let fee = |got: &[game_protocol::Frame]| {
        oc::open_fees(find(got, s2c::OPEN_FEES))
            .unwrap()
            .into_iter()
            .find(|f| f.0 == 10003)
            .unwrap()
    };
    assert_eq!(
        fee(&exchange(&mut r, &mut w, c2s::OPEN_FEES, &[]).await),
        (10003, 500, 1)
    );

    let (_, cfg) = http(admin, "GET", "/api/v1/admin/config/open", None).await;
    let mut opens = cfg["value"].clone();
    assert_eq!(opens[0]["item"], 10003);
    opens[0]["fee"] = json!(800);
    opens[0]["gifts"] = json!([{ "weight": 1, "item": 9, "min": 5, "max": 5 }]);
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/open",
        Some(json!({ "value": opens, "version": cfg["version"], "note": format!("test {tag}") })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    assert_eq!(
        fee(&exchange(&mut r, &mut w, c2s::OPEN_FEES, &[]).await),
        (10003, 800, 1)
    );
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(0)).await;
    // Bảng mới chỉ có 5 Kim Thạch (mã 9): mọi lần đập ra đúng quà đó.
    assert_eq!(
        oc::open_result(find(&got, s2c::OPEN_RESULT)).unwrap(),
        (10003, 9, 5, 800, 1)
    );
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu_khoa, 10_000 - 800);

    // Về mặc định (database dùng chung không giữ bản sửa của test): phí cũ.
    let (st, d) = http(admin, "DELETE", "/api/v1/admin/config/open", None).await;
    assert_eq!(st, 200, "{d}");
    assert_eq!(
        fee(&exchange(&mut r, &mut w, c2s::OPEN_FEES, &[]).await),
        (10003, 500, 1)
    );
    drop((r, w));
    drop_admin(store.as_ref(), admin).await;
}

#[tokio::test]
async fn an_open_table_change_gives_the_new_gift_in_memory() {
    open_box_flow(Arc::new(MemoryStore::default()), "mem01").await;
}

#[tokio::test]
async fn an_open_table_change_works_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let _one = PG_SERIAL.lock().await;
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    open_box_flow(pg, &format!("{tag:08}")).await;
}

/// Quà lên cấp (khoá `level_mail`): admin đặt mốc 2 với quà mới, người đang online thắng trận lên cấp 2 nhận thư có
/// đúng quà đó.
#[tokio::test]
async fn a_level_mail_change_sends_the_new_gift() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = arena();
    let to_next = cat.exp_to_next(1);
    let user = "clvmail01".to_string();
    ready_player(&store, &cat, &user, "LvMail", move |p| {
        (p.character.level, p.character.exp) = (1, to_next - 1);
    })
    .await;
    let (game, admin) = start_with(store.clone(), cat, "lvmail_mem01").await;
    let (mut r, mut w) = login(game, &user).await;
    enter(&mut r, &mut w).await;

    let (_, cfg) = http(admin, "GET", "/api/v1/admin/config/level_mail", None).await;
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/level_mail",
        Some(json!({
            "value": [{ "level": 2, "gift": { "xu_khoa": 4321, "items": [[4, 2]] } }],
            "version": cfg["version"],
        })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    win(&mut r, &mut w).await;
    pushed(&mut r, &mut w).await;
    let id = store.character(&user).await.unwrap().unwrap().id;
    let mails = store.mails(id, 50).await.unwrap();
    let m = mails
        .iter()
        .find(|m| m.title == "Quà đạt cấp 2")
        .unwrap_or_else(|| panic!("có thư quà cấp 2: {mails:?}"));
    assert_eq!(m.xu_khoa, 4321);
    assert_eq!(
        m.items
            .iter()
            .map(|i| (i.item_id, i.qty, i.locked))
            .collect::<Vec<_>>(),
        [(4, 2, true)]
    );
    drop((r, w));
    drop_admin(store.as_ref(), admin).await;
}

/// `[gear]` (khoá `gear`): admin đổi % phẩm chất Hiếm, người đang online nhận ngay CharacterInfo và Equipment mới (chỉ
/// số món và tấn công tính theo bản mới), không cần vào lại game; về mặc định thì về số cũ.
#[tokio::test]
async fn a_gear_change_resends_character_info_to_online_players() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let mut cat = market_world();
    // % phẩm chất game gốc (Hiếm 100%) để bản sửa 300% đúng gấp ba; world.toml mang số chủ game chọn (admin production
    // 12/12: 100, 110, 120, 130).
    cat.gear.quality_percent = [100, 100, 115, 130];
    let weapon = cat
        .items
        .iter()
        .find(|i| {
            i.equip
                .as_ref()
                .is_some_and(|e| e.slot == game_core::data::EquipSlot::Weapon && e.level == 51)
                && game_core::gear::rollable(&cat, i.id)
        })
        .expect("có vũ khí bậc 51 bốc được")
        .id;
    let user = "cgear01".to_string();
    let durability = cat.max_durability(weapon);
    ready_player(&store, &cat, &user, "GearMem", move |p| {
        p.character.level = 60;
        p.equipment = vec![game_core::model::Equipped {
            slot: 0,
            item_id: weapon,
            durability,
            quality: 1,
            roll: 12_345,
            ..Default::default()
        }];
    })
    .await;
    let (game, admin) = start_with(store.clone(), cat, "gear_mem01").await;
    let (mut r, mut w) = login(game, &user).await;
    let before = enter(&mut r, &mut w).await;
    let weapon_stats = |frames: &[game_protocol::Frame]| -> Vec<(u8, u32)> {
        client::equipment_rows(find(frames, s2c::EQUIPMENT))
            .unwrap()
            .into_iter()
            .find(|row| row.item_id == weapon)
            .unwrap()
            .stats
    };

    let (_, cfg) = http(admin, "GET", "/api/v1/admin/config/gear", None).await;
    let mut gear = cfg["value"].clone();
    assert_eq!(gear["quality_percent"], json!([100, 100, 115, 130]));
    gear["quality_percent"] = json!([100, 300, 115, 130]);
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/gear",
        Some(json!({ "value": gear, "version": cfg["version"] })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    let got = pushed(&mut r, &mut w).await;
    let ops: Vec<u16> = got.iter().map(|f| f.opcode).collect();
    for op in [
        s2c::CHARACTER_INFO,
        s2c::EQUIPMENT,
        s2c::BAG,
        s2c::DURABILITY,
    ] {
        assert!(ops.contains(&op), "{op}: {ops:?}");
    }
    let after = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert!(
        after.attack > before.attack,
        "tấn công {} → {}",
        before.attack,
        after.attack
    );
    let tripled = weapon_stats(&got);

    // Về mặc định: lại nhận gói mới với số cũ.
    let (st, d) = http(admin, "DELETE", "/api/v1/admin/config/gear", None).await;
    assert_eq!(st, 200, "{d}");
    let got = pushed(&mut r, &mut w).await;
    let back = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(back.attack, before.attack);
    let base = weapon_stats(&got);
    assert_eq!(base.len(), tripled.len());
    for ((s1, v1), (s3, v3)) in base.iter().zip(&tripled) {
        assert_eq!(s1, s3);
        assert!(v3.abs_diff(v1 * 3) <= 1, "{s1}: {v1} × 3 ≈ {v3}");
    }
    drop((r, w));
    drop_admin(store.as_ref(), admin).await;
}

/// Admin sửa bảng dòng cánh: cánh người online đang đeo giữ nguyên dòng, cả khi sau đó về mặc định và server khởi động
/// lại; khác biệt trả về không nhắc các ô server tự giữ (docs/rules/items.md#sửa-bảng-dòng).
#[tokio::test]
async fn a_wing_table_change_keeps_the_worn_wing() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = market_world();
    let durability = cat.max_durability(393);
    ready_player(&store, &cat, "cwing01", "WingMem", move |p| {
        p.character.level = 60;
        p.equipment = vec![game_core::model::Equipped {
            slot: 7,
            item_id: 393,
            durability,
            plus: 8,
            roll: 7,
            ..Default::default()
        }];
    })
    .await;
    let (game, admin) = start_with(store.clone(), cat, "wing_mem01").await;
    let (mut r, mut w) = login(game, "cwing01").await;
    enter(&mut r, &mut w).await;
    let id = store.character("cwing01").await.unwrap().unwrap().id;
    let worn = |v: Value| v["equipment"][0]["lines"].clone();
    let path = format!("/api/v1/admin/players/{id}");
    let before = worn(http(admin, "GET", &path, None).await.1);
    assert_eq!(before.as_array().map(Vec::len), Some(3), "{before}");

    let gear_api = "/api/v1/admin/config/gear";
    let (_, cfg) = http(admin, "GET", gear_api, None).await;
    let mut gear = cfg["value"].clone();
    gear["wing"]["lines"] = json!(4);
    gear["wing"]["pool"]
        .as_array_mut()
        .unwrap()
        .push(json!({ "stat": "defense_pct", "min": 5, "max": 10, "cap": 25, "weight": 500 }));
    let body = json!({ "value": gear, "version": cfg["version"] });
    let (st, d) = http(admin, "PUT", gear_api, Some(body)).await;
    assert_eq!(st, 200, "{d}");
    let changed = d["changes"].to_string();
    assert!(changed.contains("wing.lines"), "{changed}");
    assert!(
        !changed.contains("former") && !changed.contains("version"),
        "{changed}"
    );
    let (_, cfg) = http(admin, "GET", gear_api, None).await;
    assert_eq!(cfg["value"]["wing"]["version"], 1);
    // Bảng cũ server tự giữ, không gửi ra cho admin (bản gửi lại khi sửa không lớn dần).
    assert!(cfg["value"]["wing"].get("former").is_none(), "{cfg}");
    assert_eq!(worn(http(admin, "GET", &path, None).await.1), before);

    let (st, d) = http(admin, "DELETE", gear_api, None).await;
    assert_eq!(st, 200, "{d}");
    assert_eq!(worn(http(admin, "GET", &path, None).await.1), before);
    drop((r, w));

    // Khởi động lại: các bảng đã dùng còn trong bản lưu.
    let (_, again) = start_with(store.clone(), market_world(), "wing_mem02").await;
    let (_, cfg) = http(again, "GET", gear_api, None).await;
    assert_eq!(cfg["value"]["wing"]["lines"], 3);
    let rows = store.config_latest().await.unwrap();
    let saved = rows.iter().find(|r| r.key == "gear").unwrap();
    let saved: Value = serde_json::from_str(saved.value.as_deref().unwrap()).unwrap();
    assert_eq!(saved["wing"]["former"][0]["version"], 1, "{saved}");
    assert_eq!(worn(http(again, "GET", &path, None).await.1), before);
    drop_admin(store.as_ref(), admin).await;
    drop_admin(store.as_ref(), again).await;
}

/// Bảng EXP (khoá `level_exp`): admin hạ EXP cấp 1 và 2 xuống 10. Người đang online có 40 EXP ở cấp 1 nhận ngay
/// CharacterInfo mới: lên cấp 3 (hai cấp một lần, 20 EXP còn lại, cần 150, 8 điểm), Notice lên cấp. Người đang offline
/// lên cấp lúc vào game. Cả hai không nhận thư quà mốc 3 (như lên cấp lúc vào game, docs/rules/mail.md); lên mốc sau lúc
/// chơi thì vẫn nhận.
#[tokio::test]
async fn a_level_exp_change_levels_up_online_and_offline_players() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = arena();
    assert_eq!((cat.exp_to_next(1), cat.exp_to_next(3)), (50, 150));
    for (user, name) in [("clvexp01", "LvExpOn"), ("clvexp02", "LvExpOff")] {
        ready_player(&store, &cat, user, name, |p| {
            (p.character.level, p.character.exp) = (1, 40);
        })
        .await;
    }
    let (game, admin) = start_with(store.clone(), cat, "lvexp_mem01").await;
    let (mut r, mut w) = login(game, "clvexp01").await;
    let before = enter(&mut r, &mut w).await;
    assert_eq!((before.character.level, before.exp_to_next), (1, 50));

    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/level_mail",
        Some(json!({ "value": [{ "level": 3, "gift": { "xu_khoa": 777, "items": [] } }] })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    let (_, cfg) = http(admin, "GET", "/api/v1/admin/config/level_exp", None).await;
    let mut rows = cfg["value"].clone();
    rows[0]["exp"] = json!(10);
    rows[1]["exp"] = json!(10);
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/level_exp",
        Some(json!({ "value": rows, "version": cfg["version"] })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    assert!(
        d["warnings"].to_string().contains("ít EXP hơn"),
        "cảnh báo lên cấp ngay: {d}"
    );
    let got = pushed(&mut r, &mut w).await;
    let after = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(
        (
            after.character.level,
            after.character.exp,
            after.exp_to_next
        ),
        (3, 20, 150)
    );
    assert_eq!(after.character.points, before.character.points + 8);
    assert!(got.iter().any(|f| f.opcode == s2c::NOTICE), "{got:?}");
    let gift = |name: &'static str| {
        let store = store.clone();
        async move {
            let id = store.character(name).await.unwrap().unwrap().id;
            store
                .mails(id, 50)
                .await
                .unwrap()
                .into_iter()
                .find(|m| m.title == "Quà đạt cấp 3")
                .map(|m| m.xu_khoa)
        }
    };
    assert_eq!(gift("clvexp01").await, None);

    // Người offline: lên cấp lúc vào game, nhận thư quà mốc 3.
    let (mut r2, mut w2) = login(game, "clvexp02").await;
    let info = enter(&mut r2, &mut w2).await;
    assert_eq!(
        (info.character.level, info.character.exp, info.exp_to_next),
        (3, 20, 150)
    );
    assert_eq!(gift("clvexp02").await, None);
    drop((r, w, r2, w2));
    drop_admin(store.as_ref(), admin).await;
}

/// Chợ trời (khoá `market`): admin đổi phí đăng 300, bán 1 giờ, phí chợ 10%. Người đang online nhận lại MarketInfo
/// với luật mới; lần đăng sau trừ 300 Xu và hết hạn sau đúng 1 giờ.
#[tokio::test]
async fn a_market_change_resends_the_rules_and_applies_to_the_next_listing() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = arena();
    let user = "cmarket01";
    ready_player(&store, &cat, user, "ChoTroi", |p| {
        p.character.xu = 5_000;
        p.bag = vec![game_core::model::BagItem {
            slot: 0,
            item_id: 1,
            qty: 10,
            ..Default::default()
        }];
    })
    .await;
    let (game, admin) = start_with(store.clone(), cat, "market_mem01").await;
    let (mut r, mut w) = login(game, user).await;
    enter(&mut r, &mut w).await;

    let (_, cfg) = http(admin, "GET", "/api/v1/admin/config/market", None).await;
    let mut m = cfg["value"].clone();
    m["list_fee"] = json!(300);
    m["list_hours"] = json!(1);
    m["fee_percent"] = json!(10);
    m["kim_enabled"] = json!(false);
    m["kim_fee_percent"] = json!(8);
    let (st, d) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/market",
        Some(json!({ "value": m, "version": cfg["version"] })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    let got = pushed(&mut r, &mut w).await;
    let info = client::market_info(find(&got, s2c::MARKET_INFO)).unwrap();
    assert_eq!((info.fee, info.hours, info.percent), (300, 1, 10));
    assert_eq!((info.kim_enabled, info.kim_percent), (false, 8));
    assert!(info.rules.contains("300 Xu"), "{}", info.rules);

    let t0 = game_core::common::time::now_ms();
    client::write_frame(
        &mut w,
        c2s::MARKET_SELL,
        &client::market_sell(0, 2, 4_000, 0),
    )
    .await
    .unwrap();
    let got = pushed(&mut r, &mut w).await;
    assert!(
        got.iter().any(|f| f.opcode == s2c::MARKET_LISTED),
        "{got:?}"
    );
    let t1 = game_core::common::time::now_ms();
    let id = store.character(user).await.unwrap().unwrap().id;
    let page = store
        .market_page(game_core::market::MINE, id, 1, &Default::default(), t1)
        .await
        .unwrap();
    let l = &page.rows[0];
    assert_eq!(l.expires_at - l.listed_at, 3_600_000);
    assert!((t0..=t1).contains(&l.listed_at));
    let c = store.character(user).await.unwrap().unwrap();
    assert_eq!(c.xu, 4_700, "phí đăng 300");
    drop((r, w));
    drop_admin(store.as_ref(), admin).await;
}
