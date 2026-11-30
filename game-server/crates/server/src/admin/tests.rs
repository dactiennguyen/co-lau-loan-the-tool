use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;

use axum::body::Body as HttpBody;
use axum::http::{header, Method, Request, StatusCode};
use axum::Router;
use serde_json::{json, Value};
use tower::ServiceExt;

use game_core::data::Catalog;
use game_core::rules::{Date, RegisterForm};
use game_storage::{MemoryStore, Store};

use super::*;
use crate::Shared;

const TOKEN: &str = "0123456789abcdef0123456789abcdef-test";

fn day() -> Date {
    Date {
        year: 2026,
        month: 11,
        day: 30,
    }
}

fn shared_with(store: Arc<dyn Store>) -> Shared {
    Shared::with_today(store, day).with_catalog(Catalog::sample())
}

fn app_with(shared: Shared, ui: Option<&Path>) -> Router {
    router(Admin::new(shared, TOKEN, "bộ nhớ"), ui)
}

fn app() -> Router {
    app_with(shared_with(Arc::new(MemoryStore::default())), None)
}

struct Res {
    status: StatusCode,
    headers: axum::http::HeaderMap,
    text: String,
}

impl Res {
    fn json(&self) -> Value {
        serde_json::from_str(&self.text)
            .unwrap_or_else(|_| panic!("không phải JSON: {}", self.text))
    }

    fn error(&self) -> String {
        self.json()["error"].as_str().unwrap_or("").to_string()
    }
}

async fn send(app: &Router, req: Request<HttpBody>) -> Res {
    let res = app.clone().oneshot(req).await.unwrap();
    let status = res.status();
    let headers = res.headers().clone();
    let bytes = axum::body::to_bytes(res.into_body(), 1 << 20)
        .await
        .unwrap();
    Res {
        status,
        headers,
        text: String::from_utf8_lossy(&bytes).into_owned(),
    }
}

fn req(method: Method, path: &str, body: Option<Value>) -> axum::http::request::Builder {
    let b = Request::builder().method(method).uri(path);
    if body.is_some() {
        b.header(header::CONTENT_TYPE, "application/json")
    } else {
        b
    }
}

fn body(v: Option<Value>) -> HttpBody {
    v.map_or_else(HttpBody::empty, |v| HttpBody::from(v.to_string()))
}

/// Request có token.
async fn call(app: &Router, method: Method, path: &str, v: Option<Value>) -> Res {
    let r = req(method, path, v.clone())
        .header(header::AUTHORIZATION, format!("Bearer {TOKEN}"))
        .body(body(v))
        .unwrap();
    send(app, r).await
}

async fn get(app: &Router, path: &str) -> Res {
    call(app, Method::GET, path, None).await
}

async fn post(app: &Router, path: &str, v: Value) -> Res {
    call(app, Method::POST, path, Some(v)).await
}

async fn login(app: &Router, token: &str) -> Res {
    let r = req(Method::POST, "/admin/v1/login", Some(json!({})))
        .body(body(Some(json!({ "token": token }))))
        .unwrap();
    send(app, r).await
}

fn session_cookie(res: &Res) -> String {
    let c = res.headers[header::SET_COOKIE].to_str().unwrap();
    c.split(';').next().unwrap().to_string()
}

async fn with_cookie(app: &Router, method: Method, path: &str, cookie: &str, x_admin: bool) -> Res {
    let mut b = req(method, path, Some(json!({}))).header(header::COOKIE, cookie);
    if x_admin {
        b = b.header("x-admin", "1");
    }
    send(
        app,
        b.body(body(Some(json!({ "text": "Bảo trì lúc 22:00" }))))
            .unwrap(),
    )
    .await
}

async fn new_player(store: &dyn Store, cat: &Catalog, user: &str, name: &str) -> i64 {
    let form = RegisterForm {
        username: user.into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        phone: "0385123456".into(),
    };
    let sem = tokio::sync::Semaphore::new(1);
    crate::accounts::register(store, &sem, form, day())
        .await
        .unwrap();
    crate::characters::create(store, cat, user, name, [0; 6])
        .await
        .unwrap()
        .id
}

#[tokio::test]
async fn every_data_path_needs_the_token_or_a_session() {
    let app = app();
    let r = send(
        &app,
        req(Method::GET, "/admin/v1/status", None)
            .body(body(None))
            .unwrap(),
    )
    .await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    assert_eq!(r.error(), "Chưa đăng nhập");
    let r = send(
        &app,
        req(Method::GET, "/admin/v1/status", None)
            .header(header::AUTHORIZATION, "Bearer sai-token")
            .body(body(None))
            .unwrap(),
    )
    .await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    let r = get(&app, "/admin/v1/status").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let s = r.json();
    assert_eq!(s["store"], "bộ nhớ");
    assert_eq!(s["online"], 0);
    assert_eq!(
        s["maps"].as_u64().unwrap() as usize,
        Catalog::sample().maps.len()
    );
    assert_eq!(r.headers[header::X_FRAME_OPTIONS], "DENY");
    assert_eq!(r.headers[header::CONTENT_SECURITY_POLICY], CSP);
    assert_eq!(r.headers[header::CACHE_CONTROL], "no-cache");
}

#[tokio::test]
async fn a_cookie_session_works_and_writes_need_x_admin() {
    let app = app();
    let r = login(&app, TOKEN).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let set = r.headers[header::SET_COOKIE].to_str().unwrap().to_string();
    assert!(set.starts_with("cllt_admin="), "{set}");
    for part in [
        "HttpOnly",
        "SameSite=Strict",
        "Path=/admin/v1",
        "Max-Age=28800",
    ] {
        assert!(set.contains(part), "{set}");
    }
    let cookie = session_cookie(&r);
    let id = cookie.trim_start_matches("cllt_admin=");
    assert_eq!(id.len(), 64);
    assert!(!r.text.contains(id) && !r.text.contains(TOKEN));

    let ok = with_cookie(&app, Method::GET, "/admin/v1/status", &cookie, false).await;
    assert_eq!(ok.status, StatusCode::OK);
    let s = with_cookie(&app, Method::GET, "/admin/v1/session", &cookie, false).await;
    assert_eq!(s.json()["ok"], true);
    assert!(s.json()["actor"].as_str().unwrap().starts_with("session:"));
    assert!(!s.text.contains(id));

    let no = with_cookie(&app, Method::POST, "/admin/v1/announce", &cookie, false).await;
    assert_eq!(no.status, StatusCode::FORBIDDEN);
    assert_eq!(no.error(), "Thiếu header X-Admin");
    let yes = with_cookie(&app, Method::POST, "/admin/v1/announce", &cookie, true).await;
    assert_eq!(yes.status, StatusCode::OK, "{}", yes.text);
    assert_eq!(yes.json()["recipients"], 0);
    // Bearer không cần X-Admin.
    let b = post(&app, "/admin/v1/announce", json!({ "text": "Chào" })).await;
    assert_eq!(b.status, StatusCode::OK);

    let out = with_cookie(&app, Method::POST, "/admin/v1/logout", &cookie, true).await;
    assert_eq!(out.status, StatusCode::OK);
    assert!(out.headers[header::SET_COOKIE]
        .to_str()
        .unwrap()
        .contains("Max-Age=0"));
    let gone = with_cookie(&app, Method::GET, "/admin/v1/status", &cookie, false).await;
    assert_eq!(gone.status, StatusCode::UNAUTHORIZED);
}

#[tokio::test]
async fn five_wrong_logins_in_a_minute_lock_the_login() {
    let app = app();
    for _ in 0..5 {
        let r = login(&app, "sai").await;
        assert_eq!(r.status, StatusCode::UNAUTHORIZED);
        assert_eq!(r.error(), "Sai token");
    }
    let r = login(&app, TOKEN).await;
    assert_eq!(r.status, StatusCode::TOO_MANY_REQUESTS);
    assert!(r.error().starts_with("Sai quá nhiều lần"), "{}", r.text);
    // Token vẫn dùng được cho script.
    assert_eq!(get(&app, "/admin/v1/status").await.status, StatusCode::OK);
}

static CLOCK: AtomicU64 = AtomicU64::new(1_000_000);

fn clock() -> u64 {
    CLOCK.load(Ordering::Relaxed)
}

#[tokio::test]
async fn a_session_ends_after_eight_hours() {
    let shared = shared_with(Arc::new(MemoryStore::default())).with_clock(clock);
    let app = app_with(shared, None);
    let cookie = session_cookie(&login(&app, TOKEN).await);
    CLOCK.fetch_add(SESSION_TTL_MS - 1, Ordering::Relaxed);
    let r = with_cookie(&app, Method::GET, "/admin/v1/status", &cookie, false).await;
    assert_eq!(r.status, StatusCode::OK);
    CLOCK.fetch_add(1, Ordering::Relaxed);
    let r = with_cookie(&app, Method::GET, "/admin/v1/status", &cookie, false).await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
}

#[test]
fn sessions_are_capped_and_the_oldest_goes_first() {
    let s = Sessions::default();
    let first = s.open(1).unwrap().0;
    for i in 0..SESSION_MAX as u64 {
        s.open(2 + i).unwrap();
    }
    assert_eq!(s.len(), SESSION_MAX);
    assert!(s.check(&first, 10).is_none());
}

#[tokio::test]
async fn the_ui_is_served_with_index_html_for_any_page_but_not_for_the_api() {
    let dir = std::env::temp_dir().join(format!("cllt-admin-ui-{}", std::process::id()));
    std::fs::create_dir_all(dir.join("assets")).unwrap();
    std::fs::write(
        dir.join("index.html"),
        "<!doctype html><title>Quản trị</title>",
    )
    .unwrap();
    std::fs::write(dir.join("assets/app-1a2b.js"), "console.log(1)").unwrap();
    let app = app_with(shared_with(Arc::new(MemoryStore::default())), Some(&dir));
    for path in ["/", "/players/1", "/index.html"] {
        let r = send(&app, req(Method::GET, path, None).body(body(None)).unwrap()).await;
        assert_eq!(r.status, StatusCode::OK, "{path}");
        assert!(r.text.contains("Quản trị"), "{path}: {}", r.text);
        assert_eq!(r.headers[header::CACHE_CONTROL], "no-cache");
    }
    let r = send(
        &app,
        req(Method::GET, "/assets/app-1a2b.js", None)
            .body(body(None))
            .unwrap(),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK);
    assert!(r.headers[header::CACHE_CONTROL]
        .to_str()
        .unwrap()
        .contains("immutable"));
    let r = get(&app, "/admin/v1/khong-co").await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
    assert_eq!(r.error(), "Không có đường dẫn API này");
    std::fs::remove_dir_all(&dir).unwrap();

    let r = send(
        &app_with(shared_with(Arc::new(MemoryStore::default())), None),
        req(Method::GET, "/", None).body(body(None)).unwrap(),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
}

#[test]
fn the_config_refuses_missing_short_tokens_and_open_addresses() {
    let vars = |pairs: &'static [(&'static str, &'static str)]| {
        move |k: &str| {
            pairs
                .iter()
                .find(|(n, _)| *n == k)
                .map(|(_, v)| v.to_string())
        }
    };
    assert!(Config::from_vars(vars(&[])).unwrap().is_none());
    let e = Config::from_vars(vars(&[("GAME_ADMIN_ADDR", "127.0.0.1:7780")])).unwrap_err();
    assert!(e.contains("GAME_ADMIN_TOKEN"), "{e}");
    let e = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_TOKEN", "ngan"),
    ]))
    .unwrap_err();
    assert!(e.contains("32"), "{e}");
    let e = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "0.0.0.0:7780"),
        ("GAME_ADMIN_TOKEN", TOKEN),
    ]))
    .unwrap_err();
    assert!(e.contains("TLS"), "{e}");
    let e = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_TOKEN", TOKEN),
        ("GAME_ADMIN_UI", "/khong/co/thu/muc"),
    ]))
    .unwrap_err();
    assert!(e.contains("index.html"), "{e}");
    let c = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_TOKEN", TOKEN),
    ]))
    .unwrap()
    .unwrap();
    assert_eq!(c.addr.port(), 7780);
}

#[test]
fn phone_numbers_keep_only_the_last_three_digits() {
    assert_eq!(view::mask_phone("0385123456"), "*******456");
    assert_eq!(view::mask_phone("12"), "12");
}

#[tokio::test]
async fn players_can_be_searched_read_mailed_edited_and_locked() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    let id = new_player(store.as_ref(), &cat, "tester01", "Lý Công Uẩn").await;
    new_player(store.as_ref(), &cat, "khac0001", "Trần Hưng").await;
    let app = app_with(shared_with(store.clone()), None);

    let r = get(&app, "/admin/v1/players?q=L%C3%BD").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["total"], 1);
    assert_eq!(r.json()["rows"][0]["username"], "tester01");
    assert_eq!(get(&app, "/admin/v1/players?q=").await.json()["total"], 2);

    let r = get(&app, &format!("/admin/v1/players/{id}")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    assert_eq!(p["character"]["name"], "Lý Công Uẩn");
    assert_eq!(p["account"]["phone"], "*******456");
    assert_eq!(p["online"], false);
    assert!(!r.text.contains("0385123456") && !r.text.contains("salt") && !r.text.contains("hash"));
    assert_eq!(
        get(&app, "/admin/v1/players/999").await.status,
        StatusCode::NOT_FOUND
    );
    assert_eq!(
        get(&app, "/admin/v1/players/abc").await.status,
        StatusCode::BAD_REQUEST
    );

    // Thư: gửi lại cùng dedup_key không thành hai thư.
    let item = cat.items[0].id;
    let mail = json!({
        "to": [id], "title": "Quà bảo trì", "body": "Cảm ơn", "xu_khoa": 500,
        "items": [{ "item": item, "qty": 1 }], "dedup_key": "bao-tri-30-11",
    });
    let r = post(&app, "/admin/v1/mail", mail.clone()).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["sent"], 1);
    let r = post(&app, "/admin/v1/mail", mail).await;
    assert_eq!(r.json()["sent"], 0);
    assert_eq!(r.json()["duplicate"], 1);
    let got = store.mails(id, 50).await.unwrap();
    assert_eq!(got.len(), 1);
    assert_eq!(got[0].xu_khoa, 500);
    let r = post(
        &app,
        "/admin/v1/mail",
        json!({ "to": "all", "title": "Tết", "dedup_key": "tet" }),
    )
    .await;
    assert_eq!(r.json()["recipients"], 2, "{}", r.text);
    let r = post(
        &app,
        "/admin/v1/mail",
        json!({ "to": [id], "title": "", "dedup_key": "x" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::UNPROCESSABLE_ENTITY);
    assert_eq!(r.error(), "Cần tiêu đề");
    let r = post(&app, "/admin/v1/mail", json!({ "to": [id], "title": "a", "dedup_key": "x", "items": [{ "item": 999_999, "qty": 1 }] })).await;
    assert_eq!(r.error(), "Không có vật phẩm 999999");
    let r = post(
        &app,
        "/admin/v1/mail",
        json!({ "to": [12345], "title": "a", "dedup_key": "x" }),
    )
    .await;
    assert!(r.error().starts_with("Không có nhân vật"), "{}", r.text);
    let r = post(&app, "/admin/v1/mail", json!({ "title": "a" })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    assert!(r.error().starts_with("Thân request sai"), "{}", r.text);

    // Sửa khi offline.
    let map = &cat.maps[1];
    let r = post(
        &app,
        &format!("/admin/v1/players/{id}/edit"),
        json!({ "level": 10, "map": map.id, "x": 100, "y": 10, "xu": 12345 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["before"]["level"], 1);
    assert_eq!(r.json()["after"]["level"], 10);
    assert_eq!(r.json()["after"]["map"], map.id);
    let p = store.player(id).await.unwrap().unwrap().1;
    assert_eq!(
        (p.character.level, p.character.xu, p.character.map),
        (10, 12345, map.id)
    );
    let r = post(
        &app,
        &format!("/admin/v1/players/{id}/edit"),
        json!({ "level": 9999 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::UNPROCESSABLE_ENTITY);
    let r = post(&app, &format!("/admin/v1/players/{id}/edit"), json!({})).await;
    assert_eq!(r.error(), "Không có gì để sửa");
    let q = &cat.quests[0];
    let r = post(
        &app,
        &format!("/admin/v1/players/{id}/edit"),
        json!({ "quest": { "id": q.id, "step": 0 } }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let stuck = get(&app, "/admin/v1/quests/stuck").await.json();
    assert!(
        stuck
            .as_array()
            .unwrap()
            .iter()
            .any(|s| s["quest_id"] == q.id),
        "{stuck}"
    );

    // Kick khi không online.
    let r = post(&app, &format!("/admin/v1/players/{id}/kick"), json!({})).await;
    assert_eq!(r.status, StatusCode::CONFLICT);
    assert_eq!(r.error(), "Người chơi không online");

    // Khoá rồi mở khoá.
    let r = post(
        &app,
        "/admin/v1/accounts/TESTER01/lock",
        json!({ "until_ms": null, "reason": "Dùng phần mềm thứ ba" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["account"]["locked"], true);
    let a = store.find_account("tester01").await.unwrap().unwrap();
    assert_eq!(a.locked_until, Some(u64::MAX));
    let r = post(
        &app,
        "/admin/v1/accounts/tester01/lock",
        json!({ "until_ms": 1, "reason": "x" }),
    )
    .await;
    assert_eq!(r.error(), "Thời hạn khoá phải sau bây giờ");
    let r = post(
        &app,
        "/admin/v1/accounts/khongco99/lock",
        json!({ "until_ms": null, "reason": "x" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
    let r = post(&app, "/admin/v1/accounts/tester01/unlock", json!({})).await;
    assert_eq!(r.status, StatusCode::OK);
    assert_eq!(
        store
            .find_account("tester01")
            .await
            .unwrap()
            .unwrap()
            .locked_until,
        None
    );

    // Lịch sử có cả lệnh bị từ chối, không có token.
    let r = get(&app, "/admin/v1/audit?limit=200").await;
    let rows = r.json();
    let actions: Vec<&str> = rows
        .as_array()
        .unwrap()
        .iter()
        .map(|e| e["action"].as_str().unwrap())
        .collect();
    for a in [
        "mail.send",
        "player.edit",
        "player.kick",
        "account.lock",
        "account.unlock",
    ] {
        assert!(actions.contains(&a), "{actions:?}");
    }
    assert!(rows.as_array().unwrap().iter().any(|e| e["ok"] == false));
    assert!(rows
        .as_array()
        .unwrap()
        .iter()
        .all(|e| e["actor"] == "token"));
    assert!(!r.text.contains(TOKEN));
    let first = rows[0]["id"].as_u64().unwrap();
    let older = get(&app, &format!("/admin/v1/audit?before={first}&limit=1"))
        .await
        .json();
    assert_eq!(older[0]["id"].as_u64().unwrap(), first - 1);
}

#[tokio::test]
async fn items_market_bosses_events_and_sim() {
    let app = app();
    let cat = Catalog::sample();
    let r = get(&app, "/admin/v1/items?q=").await;
    assert_eq!(r.json().as_array().unwrap().len(), cat.items.len().min(50));
    let name = &cat.items[0].name;
    let r = get(
        &app,
        &format!("/admin/v1/items?q={}", urlenc(&name.to_uppercase())),
    )
    .await;
    assert!(
        r.json()
            .as_array()
            .unwrap()
            .iter()
            .any(|i| i["id"] == cat.items[0].id),
        "{}",
        r.text
    );

    let r = get(&app, "/admin/v1/market").await;
    assert_eq!(r.json()["total"], 0);
    let r = call(&app, Method::DELETE, "/admin/v1/market/7", None).await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);

    let r = get(&app, "/admin/v1/bosses").await;
    let b = r.json();
    assert_eq!(b.as_array().unwrap().len(), cat.world_bosses.len(), "{b}");
    assert_eq!(b[0]["phase"], "open");
    let spawn = b[0]["spawn"].as_u64().unwrap();
    let r = post(&app, &format!("/admin/v1/bosses/{spawn}/start"), json!({})).await;
    assert_eq!(r.status, StatusCode::CONFLICT);
    assert_eq!(
        post(&app, "/admin/v1/bosses/9999/start", json!({}))
            .await
            .status,
        StatusCode::NOT_FOUND
    );

    let r = get(&app, "/admin/v1/events").await;
    assert_eq!(r.json()["xu_khoa_percent"], cat.ground.xu_khoa_percent);
    let r = call(
        &app,
        Method::PUT,
        "/admin/v1/events",
        Some(json!({ "xu_khoa_percent": 200 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        get(&app, "/admin/v1/events").await.json()["xu_khoa_percent"],
        200
    );
    let r = call(
        &app,
        Method::PUT,
        "/admin/v1/events",
        Some(json!({ "xu_khoa_percent": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::UNPROCESSABLE_ENTITY);

    let r = post(&app, "/admin/v1/world/validate", json!({})).await;
    assert_eq!(r.status, StatusCode::CONFLICT);

    let mob = cat.mobs[0].id;
    let r = post(
        &app,
        "/admin/v1/sim/battle",
        json!({ "player": { "level": 30, "element": 1 }, "mob": mob, "runs": 50, "seed": 3, "policy": "greedy" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let s = r.json();
    assert_eq!(s["runs"], 50);
    assert_eq!(
        s["wins"].as_u64().unwrap() + s["losses"].as_u64().unwrap(),
        50
    );
    let again = post(
        &app,
        "/admin/v1/sim/battle",
        json!({ "player": { "level": 30, "element": 1 }, "mob": mob, "runs": 50, "seed": 3, "policy": "greedy" }),
    )
    .await
    .json();
    assert_eq!(s["wins"], again["wins"]);
    let r = post(&app, "/admin/v1/sim/battle", json!({ "mob": mob })).await;
    assert_eq!(r.error(), "Cần character_id hay player");
    let r = post(
        &app,
        "/admin/v1/sim/battle",
        json!({ "player": { "level": 1, "element": 1 }, "mob": mob, "runs": 20000 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::UNPROCESSABLE_ENTITY);
}

#[tokio::test]
async fn world_validate_reads_the_file_the_server_uses() {
    let dir = std::env::temp_dir().join(format!("cllt-admin-world-{}", std::process::id()));
    std::fs::create_dir_all(&dir).unwrap();
    let good = dir.join("good.toml");
    std::fs::write(&good, game_core::data::SAMPLE).unwrap();
    let bad = dir.join("bad.toml");
    std::fs::write(&bad, "start = 1").unwrap();
    let shared = shared_with(Arc::new(MemoryStore::default()));
    for (path, ok) in [(&good, true), (&bad, false)] {
        let a = Admin::new(shared.clone(), TOKEN, "bộ nhớ").with_data_path(path.to_str().unwrap());
        let r = post(&router(a, None), "/admin/v1/world/validate", json!({})).await;
        assert_eq!(r.status, StatusCode::OK, "{}", r.text);
        assert_eq!(r.json()["ok"], ok, "{}", r.text);
        assert_eq!(r.json()["problems"].as_array().unwrap().is_empty(), ok);
    }
    std::fs::remove_dir_all(&dir).unwrap();
}

fn urlenc(s: &str) -> String {
    s.bytes()
        .map(|b| {
            if b.is_ascii_alphanumeric() {
                (b as char).to_string()
            } else {
                format!("%{b:02X}")
            }
        })
        .collect()
}
