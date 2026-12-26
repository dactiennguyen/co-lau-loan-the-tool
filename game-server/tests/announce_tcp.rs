//! Thông báo hẹn giờ (docs/rules/admin.md#thông-báo-hẹn-giờ) qua cổng admin và cổng game thật: tạo bằng HTTP, tới giờ
//! thì người đang online nhận ở kênh chat Hệ Thống và thư gửi kèm; dựng lại server trên cùng database thì không gửi lại.
//! Dòng tiền và giá Chợ trời chạy SQL thật trên PostgreSQL (`TEST_DATABASE_URL`).

mod common;

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_admin::Admin;
use game_core::data::Catalog;
use game_core::model::BagItem;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::{serve, Shared};
use game_storage::{ItemRow, MemoryStore, PgStore, Store};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::net::{TcpListener, TcpStream};

fn shared_of(store: Arc<dyn Store>) -> Shared {
    Shared::with_today(store, fixed_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(Catalog::sample())
        .with_seed(42)
}

/// Cổng game và cổng admin trên cùng một `Shared`.
async fn start_both(store: Arc<dyn Store>, tag: &str) -> (SocketAddr, AdminApi, Shared) {
    let game = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let admin = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let (user, id, pwd) = test_admin(store.as_ref(), tag).await;
    let api = AdminApi {
        addr: admin.local_addr().unwrap(),
        user,
        id,
        pwd,
    };
    let shared = shared_of(store);
    let addr = game.local_addr().unwrap();
    tokio::spawn(serve(game, shared.clone()));
    tokio::spawn(game_admin::serve(
        admin,
        Admin::new(shared.clone(), "test")
            .with_iterations(1_000)
            .with_jwt_secret(ADMIN_JWT_SECRET),
        None,
    ));
    (addr, api, shared)
}

/// HTTP/1.1 tối thiểu; trả `data` khi thành công, cả envelope khi lỗi.
async fn http(api: AdminApi, method: &str, path: &str, body: Option<Value>) -> (u16, Value) {
    http_as(api, &api.auth(), method, path, body).await
}

/// Như `http` với header `Authorization` cho sẵn.
async fn http_as(
    api: AdminApi,
    auth: &str,
    method: &str,
    path: &str,
    body: Option<Value>,
) -> (u16, Value) {
    let mut s = TcpStream::connect(api.addr).await.unwrap();
    let body = body.map(|b| b.to_string()).unwrap_or_default();
    let req = format!(
        "{method} {path} HTTP/1.1\r\nHost: 127.0.0.1\r\nAuthorization: {}\r\n\
         Content-Type: application/json\r\nContent-Length: {}\r\nConnection: close\r\n\r\n{body}",
        auth,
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
    let data = if status == 200 { v["data"].clone() } else { v };
    (status, data)
}

/// Tin kênh chat Hệ Thống (kênh 2, người gửi 0) có đúng `text`.
fn is_server_chat(f: &Frame, text: &str) -> bool {
    f.opcode == s2c::CHAT
        && client::chat_message(&f.payload)
            .is_some_and(|(ch, from, _, t)| ch == 2 && from == 0 && t == text)
}

/// Gói server tự đẩy tới giờ (đọc tới PONG của một PING).
async fn pushed(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<Frame> {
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

/// Đọc tới khi thấy cả tin chat và MailNew (tối đa 15 giây); trả mọi gói đã đọc.
async fn until_chat_and_mail(r: &mut OwnedReadHalf, text: &str) -> Vec<Frame> {
    let mut got = Vec::new();
    let read = async {
        loop {
            let f = client::read_frame(r).await.unwrap();
            got.push(f);
            if got.iter().any(|f| is_server_chat(f, text))
                && got.iter().any(|f| f.opcode == s2c::MAIL_NEW)
            {
                return;
            }
        }
    };
    tokio::time::timeout(Duration::from_secs(15), read)
        .await
        .expect("nhận thông báo và thư kịp");
    got
}

async fn announce_flow(store: Arc<dyn Store>, tag: &str) {
    let (game, api, shared) = start_both(store.clone(), &format!("ann_{tag}")).await;
    let (mut r, mut w) = new_player(game, &format!("an{tag}"), &format!("An{tag}")).await;
    pushed(&mut r, &mut w).await;

    let text = format!("Bảo trì lúc 22:00 ({tag})");
    let now = game_core::common::time::now_ms();
    let (st, a) = http(
        api,
        "POST",
        "/api/v1/admin/scheduled-announcements",
        Some(json!({ "text": text, "startMs": now, "repeat": "once", "mailTitle": format!("Thư {tag}") })),
    )
    .await;
    assert_eq!(st, 200, "{a}");
    let id = a["id"].as_u64().unwrap();

    // Tới giờ: việc chạy nền của server (mỗi 10 giây) hay lần gọi này, ai giữ được mốc thì gửi; người online nhận một lần.
    game_server::fire_announcements(&shared, now + 1).await;
    let got = until_chat_and_mail(&mut r, &text).await;
    assert_eq!(got.iter().filter(|f| is_server_chat(f, &text)).count(), 1);

    // Dựng lại server trên cùng database (cổng mới, việc chạy nền mới): mốc đã gửi không gửi lại.
    let again = shared_of(store.clone());
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let game2 = listener.local_addr().unwrap();
    tokio::spawn(serve(listener, again.clone()));
    assert_eq!(
        game_server::fire_announcements(&again, now + 2_000).await,
        0
    );
    assert_eq!(
        game_server::fire_announcements(&shared, now + 3_000).await,
        0
    );
    let later = pushed(&mut r, &mut w).await;
    assert!(
        !later
            .iter()
            .any(|f| is_server_chat(f, &text) || f.opcode == s2c::MAIL_NEW),
        "không gửi lại: {:?}",
        opcodes(&later)
    );
    // Người vào server mới cũng không nhận lại.
    let (mut r2, mut w2) = new_player(game2, &format!("bn{tag}"), &format!("Bn{tag}")).await;
    let fresh = pushed(&mut r2, &mut w2).await;
    assert!(!fresh.iter().any(|f| is_server_chat(f, &text)));

    let (st, a) = http(api, "GET", "/api/v1/admin/scheduled-announcements", None).await;
    assert_eq!(st, 200, "{a}");
    let row = a["items"]
        .as_array()
        .unwrap()
        .iter()
        .find(|x| x["id"] == id)
        .unwrap()
        .clone();
    assert_eq!(row["sentCount"], 1);
    assert_eq!(row["status"], "done");
    assert!(row["mailedAt"].is_u64());
    // Lịch sử: lần gửi của server (thư ghi khi gửi xong).
    let path = format!("/api/v1/admin/logs?target=announcement:{id}&limit=50");
    let deadline = tokio::time::Instant::now() + Duration::from_secs(10);
    loop {
        let (_, logs) = http(api, "GET", &path, None).await;
        let actions: Vec<String> = logs["items"]
            .as_array()
            .unwrap()
            .iter()
            .map(|l| {
                format!(
                    "{} {}",
                    l["actor"].as_str().unwrap(),
                    l["action"].as_str().unwrap()
                )
            })
            .collect();
        if ["system announcement.fire", "system announcement.mail"]
            .iter()
            .all(|w| actions.iter().any(|a| a == w))
        {
            assert!(actions.iter().any(|a| a.ends_with("announcement.create")));
            break;
        }
        assert!(tokio::time::Instant::now() < deadline, "{actions:?}");
        tokio::time::sleep(Duration::from_millis(100)).await;
    }

    // Database dùng chung không giữ thông báo và tài khoản quản trị test.
    let (st, _) = http(
        api,
        "DELETE",
        &format!("/api/v1/admin/scheduled-announcements/{id}"),
        None,
    )
    .await;
    assert_eq!(st, 200);
    drop_admin(store.as_ref(), api).await;
}

#[tokio::test]
async fn a_due_announcement_reaches_online_players_once_in_memory() {
    announce_flow(Arc::new(MemoryStore::default()), "mem01").await;
}

fn tag() -> String {
    let t = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    format!("{t:08}")
}

#[tokio::test]
async fn a_due_announcement_reaches_online_players_once_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    announce_flow(pg, &tag()).await;
}

/// Đồng hồ ở năm 2039 để các dòng của test không lẫn với dòng thật của test khác trên database dùng chung.
fn future_clock() -> u64 {
    2_200_000_000_000
}

/// Access token còn hạn theo `future_clock` (cổng admin kiểm hạn theo đồng hồ của server).
fn future_auth(api: AdminApi) -> String {
    let at = future_clock() / 1000;
    let token = game_admin::jwt::Keys::new(ADMIN_JWT_SECRET).sign(&game_admin::jwt::Claims {
        iss: game_admin::jwt::ISSUER.into(),
        sub: api.id.to_string(),
        name: api.user.into(),
        sid: "test".into(),
        pwd: api.pwd,
        ep: 0,
        iat: at,
        exp: at + 900,
    });
    format!("Bearer {token}")
}

/// Dòng tiền và giá Chợ trời trên store thật: các dòng nằm ở ngày của `future_clock`.
async fn stats_flow(store: Arc<dyn Store>, tag: &str) {
    let game = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let admin = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let (user, id, pwd) = test_admin(store.as_ref(), &format!("stats_{tag}")).await;
    let api = AdminApi {
        addr: admin.local_addr().unwrap(),
        user,
        id,
        pwd,
    };
    let shared = shared_of(store.clone()).with_clock(future_clock);
    let addr = game.local_addr().unwrap();
    tokio::spawn(serve(game, shared.clone()));
    tokio::spawn(game_admin::serve(
        admin,
        Admin::new(shared.clone(), "test")
            .with_iterations(1_000)
            .with_jwt_secret(ADMIN_JWT_SECRET),
        None,
    ));
    let cat = shared.cat();
    let char_id = |name: String| {
        let store = store.clone();
        async move { store.character(&name).await.unwrap().unwrap().id }
    };
    let (seller_user, buyer_user) = (format!("ba{tag}"), format!("mu{tag}"));
    drop(new_player(addr, &seller_user, &format!("Ban{tag}")).await);
    drop(new_player(addr, &buyer_user, &format!("Mua{tag}")).await);
    // Đợi kết nối rời game (lưu nhân vật) trước khi sửa thẳng.
    tokio::time::sleep(Duration::from_millis(300)).await;
    let (s, b) = (char_id(seller_user).await, char_id(buyer_user).await);
    let now = future_clock();

    // Dòng tiền: hai nhân vật của test, nguồn riêng của test.
    let row = |cid: i64, qty: i64, source: &str| ItemRow {
        id: 0,
        at: now - 1_000,
        character_id: cid,
        item_id: 40,
        qty,
        source: source.into(),
        roll: 0,
        quality: 0,
        plus: 0,
        element: None,
        locked: None,
        balance_after: 0,
        term: Default::default(),
        gems: Default::default(),
    };
    store
        .history_write(game_storage::HistoryBatch {
            items: vec![
                row(s, 5_000, "battle"),
                row(s, -1_200, "shop"),
                row(b, -300, "repair"),
            ],
            ..Default::default()
        })
        .await
        .unwrap();
    let auth = future_auth(api);
    let (st, e) = http_as(
        api,
        &auth,
        "GET",
        "/api/v1/admin/stats/economy?days=1&top=100",
        None,
    )
    .await;
    assert_eq!(st, 200, "{e}");
    let src = |name: &str| {
        e["bySource"]
            .as_array()
            .unwrap()
            .iter()
            .find(|x| x["source"] == name)
            .cloned()
            .unwrap_or(Value::Null)
    };
    // Database dùng chung: ngày 2039 chỉ có dòng của các lần chạy test này; so ít nhất phần của mình.
    assert!(src("battle")["created"].as_u64().unwrap() >= 5_000, "{e}");
    assert!(src("shop")["destroyed"].as_u64().unwrap() >= 1_200, "{e}");
    let gainer = e["gainers"]
        .as_array()
        .unwrap()
        .iter()
        .find(|g| g["characterId"] == s)
        .cloned();
    assert_eq!(gainer.unwrap()["net"], 3_800, "{e}");
    let loser = e["losers"]
        .as_array()
        .unwrap()
        .iter()
        .find(|g| g["characterId"] == b)
        .cloned();
    assert_eq!(loser.unwrap()["name"], format!("Mua{tag}"));

    // Chợ trời: bốn lần bán cùng cặp, một lần rất rẻ.
    let item = cat
        .items
        .iter()
        .find(|i| i.id > 42 && cat.max_durability(i.id) == 0)
        .unwrap()
        .id;
    for (cid, n) in [(s, 4u8), (b, 0)] {
        store
            .update_player(
                cid,
                Box::new(move |p| {
                    p.character.xu = 10_000_000;
                    p.bag.clear();
                    for slot in 0..n {
                        p.bag.push(BagItem {
                            slot,
                            item_id: item,
                            qty: 1,
                            ..Default::default()
                        });
                    }
                }),
            )
            .await
            .unwrap();
    }
    for (slot, price) in [(0u8, 20_000u64), (1, 21_000), (2, 19_000), (3, 1_000)] {
        let at = now - 10_000 + slot as u64 * 1_000;
        let l = store
            .market_list(
                &cat,
                s,
                slot,
                1,
                price,
                game_core::wallet::Currency::Xu,
                at - 500,
            )
            .await
            .unwrap()
            .unwrap();
        store
            .market_buy(&cat, b, l.listing.id, at, game_i18n::translate_vi())
            .await
            .unwrap()
            .unwrap();
    }
    let (st, m) = http_as(
        api,
        &auth,
        "GET",
        &format!("/api/v1/admin/stats/market?days=1&item={item}"),
        None,
    )
    .await;
    assert_eq!(st, 200, "{m}");
    let d = &m["detail"];
    let mine: Vec<&Value> = d["recent"]
        .as_array()
        .unwrap()
        .iter()
        .filter(|x| x["sellerId"] == s)
        .collect();
    assert_eq!(mine.len(), 4, "{m}");
    assert_eq!(mine[0]["price"], 1_000, "mới nhất trước");
    assert_eq!(mine[0]["buyer"], format!("Mua{tag}"));
    assert!(m["suspicious"]
        .as_array()
        .unwrap()
        .iter()
        .any(|x| x["sellerId"] == s && x["price"] == 1_000));
    let pair = m["pairs"]
        .as_array()
        .unwrap()
        .iter()
        .find(|p| p["sellerId"] == s && p["buyerId"] == b)
        .cloned()
        .expect("cặp mua bán lặp lại");
    assert_eq!(pair["trades"], 4);
    assert_eq!(pair["total"], 61_000);
    assert!(d["daily"][0]["listings"].as_u64().unwrap() >= 4);
    drop_admin(store.as_ref(), api).await;
}

#[tokio::test]
async fn economy_and_market_stats_in_memory() {
    stats_flow(Arc::new(MemoryStore::default()), "mem01").await;
}

#[tokio::test]
async fn economy_and_market_stats_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    stats_flow(pg, &tag()).await;
}
