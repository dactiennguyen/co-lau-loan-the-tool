//! Lịch sử đập, mở, lịch sử đăng nhập, Nhật ký nhân vật qua TCP thật và HTTP thật (docs/rules/admin.md#lịch-sử-đập-mở,
//! #lịch-sử-đăng-nhập, #nhật-ký-nhân-vật): nâng cấp hỏng rồi thành công (số bốc từ hạt giống cố định), đập trứng, đăng
//! ký, thoát, nhập sai mật khẩu, đăng nhập lại, quản trị viên sửa cấp và đẩy ra; đọc lại bằng API quản trị.

mod common;

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_admin::Admin;
use game_core::daily::DailyKind;
use game_core::data::{Catalog, Start};
use game_core::model::BagItem;
use game_core::open;
use game_core::rng::Rng;
use game_core::smith;
use game_protocol::{c2s, s2c};
use game_server::client;
use game_server::client::open as oc;
use game_server::{serve, Shared};
use game_storage::{MemoryStore, PgStore, Store};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::{TcpListener, TcpStream};

const SEED: u64 = 42;
const SMITH: (u16, u16) = (712, 512);
const EGG: u32 = 10003;

/// Như smith_tcp: vào game cạnh Pháp sư, chỉ nhiệm vụ ngày Nâng cấp, không chấm đỏ Phúc lợi.
fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 1,
        x: SMITH.0,
        y: SMITH.1,
    };
    for q in &mut cat.daily.quests {
        q.enabled = q.kind == DailyKind::Upgrade;
    }
    cat.welfare = Default::default();
    cat
}

async fn start_both(store: Arc<dyn Store>, tag: &str) -> (SocketAddr, AdminApi) {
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
    let shared = Shared::with_today(store, fixed_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(world())
        .with_seed(SEED);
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

/// Đợi task ghi lịch sử (gom lô tối đa 1 giây): hỏi lại tới khi `ok` đúng.
async fn wait_for(admin: AdminApi, path: &str, ok: impl Fn(&Value) -> bool) -> Value {
    let mut last = Value::Null;
    for _ in 0..60 {
        let (st, d) = http(admin, "GET", path, None).await;
        assert_eq!(st, 200, "{d}");
        if ok(&d) {
            return d;
        }
        last = d;
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    panic!("{path}: chưa đủ: {last}");
}

fn bag_item(slot: u8, item_id: u32, qty: u16, locked: bool) -> BagItem {
    BagItem {
        slot,
        item_id,
        qty,
        locked,
        durability: Catalog::builtin().max_durability(item_id),
        ..Default::default()
    }
}

async fn action_flow(store: Arc<dyn Store>, tag: &str) {
    let (game, admin) = start_both(store.clone(), &format!("actlog_{tag}")).await;
    let user = format!("al{tag}");
    let name = format!("Đập {tag}");
    let (mut r, mut w) = new_player(game, &user, &name).await;
    let id = store.character(&user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                let c = &mut p.character;
                (c.level, c.xu, c.xu_khoa, c.luong) = (60, 100_000, 100_000, 200);
                p.bag = vec![
                    bag_item(0, 306, 1, false), // Nhẫn Trơn +0
                    bag_item(1, 411, 5, true),  // Đá cấp 1 ×5
                    bag_item(2, 415, 2, true),  // Đá cấp 5 ×2
                    BagItem {
                        slot: 5,
                        item_id: EGG,
                        qty: 1,
                        locked: true,
                        ..Default::default()
                    },
                ];
            }),
        )
        .await
        .unwrap();

    // Kết nối đầu tiên: Rng::new(SEED ^ 1); mỗi lần Nâng cấp lấy một số, mỗi lần đập trứng ba số.
    let mut dice = Rng::new(SEED ^ 1);
    let n = smith::roll(&mut dice);
    assert!(n >= 16, "SEED phải cho lần đầu thất bại (số {n})");
    let go = client::smith_upgrade(true, false, 0, None, &[(1, 1)]);
    let got = exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &go).await;
    let res = client::read_smith_result(find(&got, s2c::SMITH_RESULT)).unwrap();
    assert!(!res.success);
    let n2 = smith::roll(&mut dice);
    let careful = client::smith_upgrade(true, true, 0, None, &[(2, 2)]);
    let got = exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &careful).await;
    let res = client::read_smith_result(find(&got, s2c::SMITH_RESULT)).unwrap();
    assert!(res.success);
    let cat = world();
    let d = (dice.next_u64(), dice.next_u64());
    dice.next_u64();
    let (gift, qty) = open::pick(open::def(&cat, EGG).unwrap(), d);
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(5)).await;
    let opened = oc::open_result(find(&got, s2c::OPEN_RESULT)).unwrap();
    let gift = gift.item.unwrap();
    assert_eq!((opened.1, opened.2), (gift, qty));
    // Thoát: phiên đăng ký kết thúc lý do `quit`.
    drop((r, w));

    let p = wait_for(admin, &format!("/api/v1/admin/players/{id}/actions"), |d| {
        d["total"] == 3
    })
    .await;
    let rows = p["items"].as_array().unwrap();
    let open_row = &rows[0];
    assert_eq!(
        (
            open_row["kind"].clone(),
            open_row["item"].clone(),
            open_row["slot"].clone(),
            open_row["xuKhoa"].clone(),
            open_row["rate"].clone()
        ),
        (json!("open"), json!(EGG), json!(5), json!(500), Value::Null),
        "{open_row}"
    );
    assert_eq!(
        (
            open_row["received"][0]["item"].clone(),
            open_row["received"][0]["qty"].clone()
        ),
        (json!(gift), json!(qty)),
        "{open_row}"
    );
    assert_eq!(open_row["materials"][0]["item"], EGG);
    let ok = &rows[1];
    assert_eq!(
        (
            ok["result"].clone(),
            ok["plusBefore"].clone(),
            ok["plusAfter"].clone(),
            ok["rate"].clone(),
            ok["roll"].clone(),
            ok["luong"].clone()
        ),
        (
            json!("success"),
            json!(0),
            json!(1),
            json!(100),
            json!(n2),
            json!(5)
        ),
        "{ok}"
    );
    assert_eq!(ok["materials"][0]["item"], 415);
    assert_eq!(ok["materials"][0]["qty"], 2);
    let fail = &rows[2];
    assert_eq!(
        (
            fail["kind"].clone(),
            fail["result"].clone(),
            fail["item"].clone(),
            fail["slot"].clone(),
            fail["rate"].clone(),
            fail["roll"].clone(),
            fail["xuKhoa"].clone()
        ),
        (
            json!("upgrade"),
            json!("fail"),
            json!(306),
            json!(0),
            json!(16),
            json!(n),
            json!(10)
        ),
        "{fail}"
    );
    assert_eq!(fail["characterName"], name);
    let (st, d) = http(
        admin,
        "GET",
        &format!("/api/v1/admin/actions?characterId={id}&kind=upgrade&result=fail"),
        None,
    )
    .await;
    assert_eq!((st, d["total"].clone()), (200, json!(1)), "{d}");
    let (st, s) = http(admin, "GET", "/api/v1/admin/stats/actions?days=1", None).await;
    assert_eq!(st, 200, "{s}");
    let g = s["groups"]
        .as_array()
        .unwrap()
        .iter()
        .find(|g| g["kind"] == "upgrade" && g["plus"] == 1)
        .unwrap_or_else(|| panic!("{s}"));
    assert!(g["count"].as_u64().unwrap() >= 2, "{g}");

    // Sai mật khẩu, rồi đăng nhập lại, vào game; quản trị viên sửa cấp và đẩy ra.
    let (mut r, mut w) = connect(game).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login(&user, "sai-mat-khau"),
    )
    .await;
    assert!(matches!(client::result(&f.payload), Some(Err(_))));
    drop((r, w));
    let (mut r, mut w) = login(game, &user).await;
    enter(&mut r, &mut w).await;
    let (st, d) = http(
        admin,
        "PATCH",
        &format!("/api/v1/admin/players/{id}"),
        Some(json!({ "level": 61, "kick": true })),
    )
    .await;
    assert_eq!(st, 200, "{d}");

    let path = format!("/api/v1/admin/players/{id}/logins");
    let p = wait_for(admin, &path, |d| {
        d["total"] == 3 && d["items"][0]["endReason"] == "kicked"
    })
    .await;
    let rows = p["items"].as_array().unwrap();
    let (again, wrong, first) = (&rows[0], &rows[1], &rows[2]);
    assert_eq!(
        (
            first["result"].clone(),
            first["channel"].clone(),
            first["ip"].clone(),
            first["characterId"].clone(),
            first["characterName"].clone(),
            first["endReason"].clone()
        ),
        (
            json!("register"),
            json!("game"),
            json!("127.0.0.1"),
            json!(id),
            json!(name),
            json!("quit")
        ),
        "{first}"
    );
    assert!(first["protocol"].as_u64().is_some(), "{first}");
    assert!(first["enteredAt"].as_u64().is_some() && first["durationMs"].as_u64().is_some());
    assert_eq!(
        (
            wrong["result"].clone(),
            wrong["username"].clone(),
            wrong["endReason"].clone()
        ),
        (json!("wrong"), json!(user), Value::Null),
        "{wrong}"
    );
    assert_eq!(
        (again["result"].clone(), again["characterId"].clone()),
        (json!("ok"), json!(id)),
        "{again}"
    );
    assert!(
        again["endNote"].as_str().is_some_and(|s| !s.is_empty()),
        "câu đã gửi lúc đẩy ra: {again}"
    );
    let (st, d) = http(
        admin,
        "GET",
        &format!("/api/v1/admin/logins?username={user}&result=wrong"),
        None,
    )
    .await;
    assert_eq!((st, d["total"].clone()), (200, json!(1)), "{d}");
    let (st, d) = http(
        admin,
        "GET",
        &format!("/api/v1/admin/logins/ips?username={user}&days=1"),
        None,
    )
    .await;
    assert_eq!(st, 200, "{d}");
    assert_eq!(d["ips"][0]["ip"], "127.0.0.1", "{d}");
    let me = d["ips"][0]["accounts"]
        .as_array()
        .unwrap()
        .iter()
        .find(|a| a["username"] == json!(user))
        .cloned()
        .unwrap_or_else(|| panic!("{d}"));
    assert_eq!(me["count"], 3, "{me}");

    // Nhật ký: quản trị viên đổi cấp 60 → 61, nguồn `admin`.
    let j = wait_for(
        admin,
        &format!("/api/v1/admin/players/{id}/journal?kind=level"),
        |d| d["items"][0]["source"] == "admin",
    )
    .await;
    assert_eq!(
        j["items"][0]["detail"],
        json!({ "from": 60, "to": 61 }),
        "{j}"
    );
    drop((r, w));
    drop_admin(store.as_ref(), admin).await;
}

#[tokio::test]
async fn upgrades_opens_logins_and_journal_are_recorded_in_memory() {
    action_flow(Arc::new(MemoryStore::default()), "mem01").await;
}

#[tokio::test]
async fn upgrades_opens_logins_and_journal_are_recorded_on_postgres() {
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
    action_flow(pg, &format!("{tag:08}")).await;
}
