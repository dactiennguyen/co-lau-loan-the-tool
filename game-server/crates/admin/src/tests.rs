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
use game_server::Shared;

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
    /// Cả envelope `{success, status, traceId, timestamp, path, data|error}`.
    fn raw(&self) -> Value {
        serde_json::from_str(&self.text)
            .unwrap_or_else(|_| panic!("không phải JSON: {}", self.text))
    }

    /// Phần `data`.
    fn json(&self) -> Value {
        self.raw()["data"].clone()
    }

    fn error(&self) -> String {
        self.raw()["error"].as_str().unwrap_or("").to_string()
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

async fn patch(app: &Router, path: &str, v: Value) -> Res {
    call(app, Method::PATCH, path, Some(v)).await
}

async fn login(app: &Router, token: &str) -> Res {
    let r = req(Method::POST, "/api/v1/admin/auth/login", Some(json!({})))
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
    game_server::accounts::register(store, &sem, form, day())
        .await
        .unwrap();
    game_server::characters::create(store, cat, user, name, [0; 6])
        .await
        .unwrap()
        .id
}

#[tokio::test]
async fn every_data_path_needs_the_token_or_a_session() {
    let app = app();
    let r = send(
        &app,
        req(Method::GET, "/api/v1/admin/dashboard/overview", None)
            .body(body(None))
            .unwrap(),
    )
    .await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    assert_eq!(r.error(), "Chưa đăng nhập");
    let r = send(
        &app,
        req(Method::GET, "/api/v1/admin/dashboard/overview", None)
            .header(header::AUTHORIZATION, "Bearer sai-token")
            .body(body(None))
            .unwrap(),
    )
    .await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    let r = get(&app, "/api/v1/admin/dashboard/overview").await;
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
        "Path=/api/v1/admin",
        "Max-Age=28800",
    ] {
        assert!(set.contains(part), "{set}");
    }
    let cookie = session_cookie(&r);
    let id = cookie.trim_start_matches("cllt_admin=");
    assert_eq!(id.len(), 64);
    assert!(!r.text.contains(id) && !r.text.contains(TOKEN));

    let ok = with_cookie(
        &app,
        Method::GET,
        "/api/v1/admin/dashboard/overview",
        &cookie,
        false,
    )
    .await;
    assert_eq!(ok.status, StatusCode::OK);
    let s = with_cookie(&app, Method::GET, "/api/v1/admin/auth/me", &cookie, false).await;
    assert!(s.json()["actor"].as_str().unwrap().starts_with("session:"));
    assert!(!s.text.contains(id));

    let no = with_cookie(
        &app,
        Method::POST,
        "/api/v1/admin/announcements",
        &cookie,
        false,
    )
    .await;
    assert_eq!(no.status, StatusCode::FORBIDDEN);
    assert_eq!(no.error(), "Thiếu header X-Admin");
    let yes = with_cookie(
        &app,
        Method::POST,
        "/api/v1/admin/announcements",
        &cookie,
        true,
    )
    .await;
    assert_eq!(yes.status, StatusCode::OK, "{}", yes.text);
    assert_eq!(yes.json()["recipients"], 0);
    // Bearer không cần X-Admin.
    let b = post(
        &app,
        "/api/v1/admin/announcements",
        json!({ "text": "Chào" }),
    )
    .await;
    assert_eq!(b.status, StatusCode::OK);

    let out = with_cookie(
        &app,
        Method::POST,
        "/api/v1/admin/auth/logout",
        &cookie,
        true,
    )
    .await;
    assert_eq!(out.status, StatusCode::OK);
    assert!(out.headers[header::SET_COOKIE]
        .to_str()
        .unwrap()
        .contains("Max-Age=0"));
    let gone = with_cookie(
        &app,
        Method::GET,
        "/api/v1/admin/dashboard/overview",
        &cookie,
        false,
    )
    .await;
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
    assert_eq!(
        get(&app, "/api/v1/admin/dashboard/overview").await.status,
        StatusCode::OK
    );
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
    let r = with_cookie(
        &app,
        Method::GET,
        "/api/v1/admin/dashboard/overview",
        &cookie,
        false,
    )
    .await;
    assert_eq!(r.status, StatusCode::OK);
    CLOCK.fetch_add(1, Ordering::Relaxed);
    let r = with_cookie(
        &app,
        Method::GET,
        "/api/v1/admin/dashboard/overview",
        &cookie,
        false,
    )
    .await;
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
    let r = get(&app, "/api/v1/admin/khong-co").await;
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

    let r = get(&app, "/api/v1/admin/players?q=L%C3%BD").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["total"], 1);
    assert_eq!(r.json()["items"][0]["username"], "tester01");
    assert_eq!(
        get(&app, "/api/v1/admin/players?q=").await.json()["total"],
        2
    );

    let r = get(&app, &format!("/api/v1/admin/players/{id}")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    assert_eq!(p["character"]["name"], "Lý Công Uẩn");
    assert_eq!(p["account"]["phone"], "*******456");
    assert_eq!(p["online"], false);
    assert!(!r.text.contains("0385123456") && !r.text.contains("salt") && !r.text.contains("hash"));
    assert_eq!(
        get(&app, "/api/v1/admin/players/999").await.status,
        StatusCode::NOT_FOUND
    );
    assert_eq!(
        get(&app, "/api/v1/admin/players/abc").await.status,
        StatusCode::BAD_REQUEST
    );

    // Thư: gửi lại cùng dedup_key không thành hai thư.
    let item = cat.items[0].id;
    let mail = json!({
        "to": [id], "title": "Quà bảo trì", "body": "Cảm ơn", "xuKhoa": 500,
        "items": [{ "item": item, "qty": 1 }], "dedupKey": "bao-tri-30-11",
    });
    let r = post(&app, "/api/v1/admin/mails", mail.clone()).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["sent"], 1);
    let r = post(&app, "/api/v1/admin/mails", mail).await;
    assert_eq!(r.json()["sent"], 0);
    assert_eq!(r.json()["duplicate"], 1);
    let got = store.mails(id, 50).await.unwrap();
    assert_eq!(got.len(), 1);
    assert_eq!(got[0].xu_khoa, 500);
    let r = post(
        &app,
        "/api/v1/admin/mails",
        json!({ "to": "all", "title": "Tết", "dedupKey": "tet" }),
    )
    .await;
    assert_eq!(r.json()["recipients"], 2, "{}", r.text);
    let r = post(
        &app,
        "/api/v1/admin/mails",
        json!({ "to": [id], "title": "", "dedupKey": "x" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    assert_eq!(r.error(), "Cần tiêu đề");
    let r = post(&app, "/api/v1/admin/mails", json!({ "to": [id], "title": "a", "dedupKey": "x", "items": [{ "item": 999_999, "qty": 1 }] })).await;
    assert_eq!(r.error(), "Không có vật phẩm 999999");
    let r = post(
        &app,
        "/api/v1/admin/mails",
        json!({ "to": [12345], "title": "a", "dedupKey": "x" }),
    )
    .await;
    assert!(r.error().starts_with("Không có nhân vật"), "{}", r.text);
    let r = post(&app, "/api/v1/admin/mails", json!({ "title": "a" })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    assert!(r.error().starts_with("Thân request sai"), "{}", r.text);

    // Sửa khi offline.
    let map = &cat.maps[1];
    let r = patch(
        &app,
        &format!("/api/v1/admin/players/{id}"),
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
    let r = patch(
        &app,
        &format!("/api/v1/admin/players/{id}"),
        json!({ "level": 9999 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    let r = patch(&app, &format!("/api/v1/admin/players/{id}"), json!({})).await;
    assert_eq!(r.error(), "Không có gì để sửa");
    let q = &cat.quests[0];
    let r = patch(
        &app,
        &format!("/api/v1/admin/players/{id}"),
        json!({ "quest": { "id": q.id, "step": 0 } }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let stuck = get(&app, "/api/v1/admin/quests/stuck").await.json();
    assert!(
        stuck
            .as_array()
            .unwrap()
            .iter()
            .any(|s| s["questId"] == q.id),
        "{stuck}"
    );

    // Kick khi không online.
    let r = post(&app, &format!("/api/v1/admin/players/{id}/kick"), json!({})).await;
    assert_eq!(r.status, StatusCode::CONFLICT);
    assert_eq!(r.error(), "Người chơi không online");

    // Khoá rồi mở khoá.
    let r = post(
        &app,
        "/api/v1/admin/accounts/TESTER01/lock",
        json!({ "untilMs": null, "reason": "Dùng phần mềm thứ ba" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["account"]["locked"], true);
    let a = store.find_account("tester01").await.unwrap().unwrap();
    assert_eq!(a.locked_until, Some(u64::MAX));
    let r = post(
        &app,
        "/api/v1/admin/accounts/tester01/lock",
        json!({ "untilMs": 1, "reason": "x" }),
    )
    .await;
    assert_eq!(r.error(), "Thời hạn khoá phải sau bây giờ");
    let r = post(
        &app,
        "/api/v1/admin/accounts/khongco99/lock",
        json!({ "untilMs": null, "reason": "x" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
    let r = post(&app, "/api/v1/admin/accounts/tester01/unlock", json!({})).await;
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
    let r = get(&app, "/api/v1/admin/logs?limit=200").await;
    assert_eq!(r.json()["limit"], 200);
    let rows = r.json()["items"].clone();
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
    let older = get(&app, "/api/v1/admin/logs?offset=1&limit=1")
        .await
        .json();
    assert_eq!(older["items"][0]["id"].as_u64().unwrap(), first - 1);
    assert_eq!(older["total"].as_u64().unwrap(), first);
}

#[tokio::test]
async fn items_market_bosses_events_and_sim() {
    let app = app();
    let cat = Catalog::sample();
    let r = get(&app, "/api/v1/admin/items?q=").await;
    assert_eq!(r.json().as_array().unwrap().len(), cat.items.len().min(50));
    let name = &cat.items[0].name;
    let r = get(
        &app,
        &format!("/api/v1/admin/items?q={}", urlenc(&name.to_uppercase())),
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

    let r = get(&app, "/api/v1/admin/market/listings").await;
    assert_eq!(r.json()["total"], 0);
    let r = post(&app, "/api/v1/admin/market/listings/7/remove", json!({})).await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);

    let r = get(&app, "/api/v1/admin/bosses").await;
    let b = r.json();
    assert_eq!(b.as_array().unwrap().len(), cat.world_bosses.len(), "{b}");
    assert_eq!(b[0]["phase"], "open");
    let spawn = b[0]["spawn"].as_u64().unwrap();
    let r = post(
        &app,
        &format!("/api/v1/admin/bosses/{spawn}/start"),
        json!({}),
    )
    .await;
    assert_eq!(r.status, StatusCode::CONFLICT);
    assert_eq!(
        post(&app, "/api/v1/admin/bosses/9999/start", json!({}))
            .await
            .status,
        StatusCode::NOT_FOUND
    );

    let r = get(&app, "/api/v1/admin/events").await;
    assert_eq!(r.json()["xuKhoaPercent"], cat.ground.xu_khoa_percent);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/events",
        Some(json!({ "xuKhoaPercent": 200 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        get(&app, "/api/v1/admin/events").await.json()["xuKhoaPercent"],
        200
    );
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/events",
        Some(json!({ "xuKhoaPercent": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);

    let r = post(&app, "/api/v1/admin/world/validate", json!({})).await;
    assert_eq!(r.status, StatusCode::CONFLICT);

    let mob = cat.mobs[0].id;
    let r = post(
        &app,
        "/api/v1/admin/sim/battle",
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
        "/api/v1/admin/sim/battle",
        json!({ "player": { "level": 30, "element": 1 }, "mob": mob, "runs": 50, "seed": 3, "policy": "greedy" }),
    )
    .await
    .json();
    assert_eq!(s["wins"], again["wins"]);
    let r = post(&app, "/api/v1/admin/sim/battle", json!({ "mob": mob })).await;
    assert_eq!(r.error(), "Cần characterId hay player");
    let r = post(
        &app,
        "/api/v1/admin/sim/battle",
        json!({ "player": { "level": 1, "element": 1 }, "mob": mob, "runs": 20000 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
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
        let r = post(&router(a, None), "/api/v1/admin/world/validate", json!({})).await;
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

#[tokio::test]
async fn every_api_response_has_the_ola_envelope() {
    let app = app();
    let r = get(&app, "/api/v1/admin/dashboard/overview").await;
    let e = r.raw();
    assert_eq!(e["success"], true);
    assert_eq!(e["status"], 200);
    assert_eq!(e["path"], "/api/v1/admin/dashboard/overview");
    let trace = e["traceId"].as_str().unwrap();
    assert_eq!(trace.len(), 36, "{trace}");
    assert_eq!(&trace[14..15], "4");
    assert_eq!(r.headers["x-trace-id"], trace);
    let ts = e["timestamp"].as_str().unwrap();
    assert!(ts.len() == 20 && ts.ends_with('Z'), "{ts}");
    assert!(e.get("error").is_none());

    let r = send(
        &app,
        req(Method::GET, "/api/v1/admin/maps", None)
            .body(body(None))
            .unwrap(),
    )
    .await;
    let e = r.raw();
    assert_eq!(
        (e["success"].clone(), e["status"].clone()),
        (json!(false), json!(401))
    );
    assert_eq!(e["error"], "Chưa đăng nhập");
    assert!(e.get("data").is_none());
    // Lỗi không do handler (sai method) cũng bọc.
    let r = call(&app, Method::DELETE, "/api/v1/admin/maps", None).await;
    assert_eq!(r.status, StatusCode::METHOD_NOT_ALLOWED);
    assert_eq!(r.raw()["success"], false);
    assert!(!r.error().is_empty());
    assert_eq!(api::iso_utc(1_796_095_800_000), "2026-12-01T03:30:00Z");
}

#[tokio::test]
async fn swagger_ui_and_the_openapi_file_are_served_without_login() {
    let app = app();
    let r = send(
        &app,
        req(Method::GET, OPENAPI_PATH, None)
            .body(body(None))
            .unwrap(),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK);
    let spec: Value = serde_json::from_str(&r.text).unwrap();
    assert_eq!(spec["servers"][0]["url"], API_PREFIX);
    assert!(spec["paths"]["/players/{id}"]["patch"].is_object());
    let r = send(
        &app,
        req(Method::GET, "/swagger/", None)
            .body(body(None))
            .unwrap(),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK);
    assert!(r.text.contains("swagger"), "{}", r.text);

    let off = router(
        Admin::new(
            shared_with(Arc::new(MemoryStore::default())),
            TOKEN,
            "bộ nhớ",
        )
        .with_swagger(false),
        None,
    );
    let r = send(
        &off,
        req(Method::GET, OPENAPI_PATH, None)
            .body(body(None))
            .unwrap(),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
}

#[test]
fn the_openapi_file_lists_every_route_and_is_up_to_date() {
    let spec = openapi();
    let json = serde_json::to_value(&spec).unwrap();
    let mut ops = Vec::new();
    for (path, item) in json["paths"].as_object().unwrap() {
        for (method, op) in item.as_object().unwrap() {
            ops.push(format!("{} {path}", method.to_uppercase()));
            let codes = op["responses"].as_object().unwrap();
            assert!(codes.contains_key("200"), "{method} {path}");
            assert!(codes.contains_key("500"), "{method} {path}");
            // Đăng xuất không cần đăng nhập; đăng nhập có 401 riêng (sai token).
            assert_eq!(
                codes.contains_key("401"),
                path != "/auth/logout",
                "{method} {path}"
            );
            let public = path.starts_with("/auth/log");
            assert_eq!(op["security"] == json!([{}]), public, "{method} {path}");
        }
    }
    ops.sort();
    assert_eq!(ops.len(), 25, "{ops:#?}");
    let file =
        std::path::Path::new(env!("CARGO_MANIFEST_DIR")).join("../../docs/admin-openapi.json");
    let text = spec.to_pretty_json().unwrap() + "\n";
    if std::env::var_os("UPDATE_OPENAPI").is_some() {
        std::fs::write(&file, &text).unwrap();
    }
    let saved = std::fs::read_to_string(&file).unwrap_or_default();
    assert!(
        saved == text,
        "docs/admin-openapi.json cũ; chạy lại với UPDATE_OPENAPI=1 cargo test -p game-admin openapi"
    );
}
