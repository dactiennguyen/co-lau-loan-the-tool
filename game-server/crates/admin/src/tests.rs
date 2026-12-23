use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;

use axum::body::Body as HttpBody;
use axum::http::{header, Method, Request, StatusCode};
use axum::Router;
use serde_json::{json, Value};
use tower::ServiceExt;

use game_core::common::Date;
use game_core::data::Catalog;
use game_core::rules::RegisterForm;
use game_storage::{BossStore, MemoryStore, Store};

use super::*;
use game_server::Shared;

/// Dòng tiền, giá Chợ trời, thông báo hẹn giờ.
mod stats;

/// Hoàn đồ, cảnh báo bất thường.
mod restore_alerts;

/// Vai trò và quyền, tìm không dấu.
mod roles;

/// Sứ quân: danh sách, chi tiết, sửa cáo thị, đổi tên, giải tán, BXH Sứ quân.
mod clans;

/// Thanh vàng: khoá cấu hình `gold_bar`, lịch sử đổi thưởng.
mod gold_bar;

/// Sự kiện Noel: khoá cấu hình `snow_event`, thống kê đợt.
mod snow;
/// Mốc tiêu Kim: khoá cấu hình `spend_event`, thống kê đợt.
mod spend;

/// Khoá `elements` (hệ số theo hệ) và `item_groups` (nhóm vật phẩm).
mod elements_groups;

/// Khoá `pets` (dòng chỉ số gốc của thú cưng).
mod pets;

/// Trang Xác minh Gmail, dấu đã xác minh của tài khoản.
mod verify;

/// Giới hạn theo IP: thùng request, chặn đăng nhập sai theo tên trên từng IP, IP thật sau proxy.
mod limits;

/// Tài khoản quản trị có sẵn trong mọi test (`seed`).
const ADMIN: &str = "quantri";
const PASSWORD: &str = "mat-khau-thu-123";
/// Băm ít vòng cho test nhanh (chuỗi băm giữ số vòng nên kiểm vẫn đúng).
const ITER: u32 = 1_000;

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

/// Chạy một future của `MemoryStore` (luôn xong ngay) trong hàm thường.
fn ready<T>(f: impl std::future::Future<Output = T>) -> T {
    let mut f = std::pin::pin!(f);
    let mut cx = std::task::Context::from_waker(std::task::Waker::noop());
    match f.as_mut().poll(&mut cx) {
        std::task::Poll::Ready(v) => v,
        std::task::Poll::Pending => panic!("store bộ nhớ phải trả ngay"),
    }
}

fn account(username: &str, password: &str) -> game_storage::AdminAccount {
    game_storage::AdminAccount {
        id: 0,
        username: username.into(),
        password_hash: hash_password(password, ITER),
        locked: false,
        created_at: 1,
        last_login_at: None,
        password_changed_at: 1,
        token_epoch: 0,
        role: game_core::admin::perms::Role::Super,
        perms: Vec::new(),
    }
}

/// Khoá ký access token trong test.
const JWT_SECRET: &[u8] = b"khoa-ky-access-token-cua-test-0123456789";

/// `Admin` có sẵn tài khoản `ADMIN` / `PASSWORD` (đã có thì thôi).
fn admin_of(shared: Shared) -> Admin {
    ready(shared.store.admin_account_create(account(ADMIN, PASSWORD))).unwrap();
    Admin::new(shared, "bộ nhớ")
        .with_iterations(ITER)
        .with_jwt_secret(JWT_SECRET)
}

fn app_with(shared: Shared, ui: Option<&Path>) -> Router {
    router(admin_of(shared), ui)
}

/// Hạn 10 năm: vài test đặt đồng hồ server tới tương lai (`history_clock`).
fn claims(id: u64, user: &str, pwd: u64) -> jwt::Claims {
    let now = game_core::common::time::now_ms() / 1000;
    jwt::Claims {
        iss: jwt::ISSUER.into(),
        sub: id.to_string(),
        name: user.into(),
        sid: "test".into(),
        pwd,
        ep: 0,
        iat: now,
        exp: now + 10 * 365 * 86_400,
    }
}

/// `Authorization: Bearer …` ký bằng `JWT_SECRET` cho tài khoản `id` / `user`, mật khẩu đổi lúc `pwd`.
fn bearer(id: u64, user: &str, pwd: u64) -> String {
    format!(
        "Bearer {}",
        jwt::Keys::new(JWT_SECRET).sign(&claims(id, user, pwd))
    )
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

    /// Mã lỗi cho máy đọc (`code` của envelope).
    fn code(&self) -> String {
        self.raw()["code"].as_str().unwrap_or("").to_string()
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

/// Request bằng access token của tài khoản `ADMIN` (mã 1, tạo trước mọi tài khoản khác).
async fn call(app: &Router, method: Method, path: &str, v: Option<Value>) -> Res {
    let r = req(method, path, v.clone())
        .header(header::AUTHORIZATION, bearer(1, ADMIN, 1))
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

async fn put(app: &Router, path: &str, v: Value) -> Res {
    call(app, Method::PUT, path, Some(v)).await
}

async fn login(app: &Router, username: &str, password: &str) -> Res {
    let r = req(Method::POST, "/api/v1/admin/auth/login", Some(json!({})))
        .body(body(Some(
            json!({ "username": username, "password": password }),
        )))
        .unwrap();
    send(app, r).await
}

/// `cllt_refresh=<token>` từ Set-Cookie (để gửi lại bằng header Cookie).
fn refresh_cookie(res: &Res) -> String {
    let c = res.headers[header::SET_COOKIE].to_str().unwrap();
    assert!(c.starts_with("cllt_refresh="), "{c}");
    c.split(';').next().unwrap().to_string()
}

/// `Bearer <accessToken>` từ thân trả về của login / refresh.
fn token_of(res: &Res) -> String {
    let t = res.json()["accessToken"]
        .as_str()
        .unwrap_or_else(|| panic!("không có accessToken: {}", res.text))
        .to_string();
    format!("Bearer {t}")
}

async fn with_token(app: &Router, method: Method, path: &str, auth: &str, v: Option<Value>) -> Res {
    let r = req(method, path, v.clone())
        .header(header::AUTHORIZATION, auth)
        .body(body(v))
        .unwrap();
    send(app, r).await
}

/// POST tới `/auth/refresh` hay `/auth/logout` với cookie refresh token.
async fn auth_post(app: &Router, path: &str, cookie: Option<&str>) -> Res {
    let mut b = req(Method::POST, path, None);
    if let Some(c) = cookie {
        b = b.header(header::COOKIE, c);
    }
    send(app, b.body(body(None)).unwrap()).await
}

async fn new_player(store: &dyn Store, cat: &Catalog, user: &str, name: &str) -> i64 {
    let form = RegisterForm {
        username: user.into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        email: "nguyenvanan@gmail.com".into(),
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
async fn every_data_path_needs_a_valid_access_token() {
    let app = app();
    let overview = |auth: Option<String>| {
        let app = app.clone();
        async move {
            let mut b = req(Method::GET, "/api/v1/admin/dashboard/overview", None);
            if let Some(a) = auth {
                b = b.header(header::AUTHORIZATION, a);
            }
            send(&app, b.body(body(None)).unwrap()).await
        }
    };
    let r = overview(None).await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    assert_eq!(r.error(), "Chưa đăng nhập");
    assert_eq!(r.code(), "unauthorized");
    // Basic đã bỏ.
    let r = overview(Some("Basic cXVhbnRyaTptYXQta2hhdS10aHUtMTIz".into())).await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    assert!(r.error().contains("Basic đã bỏ"), "{}", r.text);
    assert_eq!(r.code(), "basic_auth_removed");
    // Token rác, ký bằng khoá khác, alg none, sai tên/mã/mốc mật khẩu, hết hạn, sai iss: đều 401 hết hạn.
    let other = jwt::Keys::new(b"mot-khoa-khac-hoan-toan-0123456789abcdef");
    let good = claims(1, ADMIN, 1);
    let none = {
        use base64::Engine;
        let b64 = base64::engine::general_purpose::URL_SAFE_NO_PAD;
        format!(
            "{}.{}.",
            b64.encode(r#"{"alg":"none","typ":"JWT"}"#),
            b64.encode(serde_json::to_vec(&good).unwrap())
        )
    };
    let keys = jwt::Keys::new(JWT_SECRET);
    for (bad, why) in [
        ("Bearer 0123456789abcdef".to_string(), "rác"),
        (format!("Bearer {}", other.sign(&good)), "khoá khác"),
        (format!("Bearer {none}"), "alg none"),
        (bearer(1, "khong-co", 1), "tên không có"),
        (bearer(2, ADMIN, 1), "sai mã"),
        (bearer(1, ADMIN, 2), "mốc đổi mật khẩu khác"),
        (
            format!(
                "Bearer {}",
                keys.sign(&jwt::Claims {
                    exp: 1,
                    ..good.clone()
                })
            ),
            "hết hạn",
        ),
        (
            format!(
                "Bearer {}",
                keys.sign(&jwt::Claims {
                    iss: "khac".into(),
                    ..good.clone()
                })
            ),
            "sai iss",
        ),
    ] {
        let r = overview(Some(bad)).await;
        assert_eq!(r.status, StatusCode::UNAUTHORIZED, "{why}");
        assert_eq!(r.error(), "Phiên đăng nhập đã hết hạn", "{why}");
        assert_eq!(r.code(), "token_expired", "{why}");
    }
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
async fn login_gives_a_bearer_token_and_a_refresh_cookie_that_rotates() {
    let app = app();
    let r = login(&app, "QuanTri", PASSWORD).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let j = r.json();
    assert_eq!(
        (
            j["username"].as_str(),
            j["tokenType"].as_str(),
            j["expiresIn"].as_u64()
        ),
        (Some(ADMIN), Some("Bearer"), Some(900))
    );
    let set = r.headers[header::SET_COOKIE].to_str().unwrap().to_string();
    for part in [
        "HttpOnly",
        "SameSite=Strict",
        "Path=/api/v1/admin/auth",
        "Max-Age=604800",
    ] {
        assert!(set.contains(part), "{set}");
    }
    assert!(!set.contains("Secure"), "http thì không Secure: {set}");
    let cookie = refresh_cookie(&r);
    let raw = cookie.trim_start_matches("cllt_refresh=");
    assert_eq!(raw.len(), 64);
    assert!(!r.text.contains(raw) && !r.text.contains(PASSWORD));
    let token = token_of(&r);

    // Access token dùng được cho đọc và ghi (không cần X-Admin).
    let ok = with_token(
        &app,
        Method::GET,
        "/api/v1/admin/dashboard/overview",
        &token,
        None,
    )
    .await;
    assert_eq!(
        (ok.status, ok.json()["sessions"].as_u64()),
        (StatusCode::OK, Some(1))
    );
    let me = with_token(&app, Method::GET, "/api/v1/admin/auth/me", &token, None).await;
    assert_eq!(
        (me.json()["actor"].as_str(), me.json()["username"].as_str()),
        (Some(ADMIN), Some(ADMIN))
    );
    assert_eq!(me.json()["expiresAt"], j["expiresAt"]);
    let w = with_token(
        &app,
        Method::POST,
        "/api/v1/admin/announcements",
        &token,
        Some(json!({ "text": "Bảo trì lúc 22:00" })),
    )
    .await;
    assert_eq!(w.status, StatusCode::OK, "{}", w.text);

    // Làm mới: access token mới, refresh token mới; token cũ còn đổi được trong 30 giây (tab khác) nhưng không ra cookie.
    let r2 = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&cookie)).await;
    assert_eq!(r2.status, StatusCode::OK, "{}", r2.text);
    let cookie2 = refresh_cookie(&r2);
    assert_ne!(cookie2, cookie);
    let t2 = token_of(&r2);
    assert_eq!(
        with_token(&app, Method::GET, "/api/v1/admin/auth/me", &t2, None)
            .await
            .status,
        StatusCode::OK
    );
    let again = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&cookie)).await;
    assert_eq!(again.status, StatusCode::OK, "{}", again.text);
    assert!(again.headers.get(header::SET_COOKIE).is_none());
    // Sau HTTPS (Caddy) cookie có Secure.
    let s = send(
        &app,
        req(Method::POST, "/api/v1/admin/auth/refresh", None)
            .header(header::COOKIE, &cookie2)
            .header("x-forwarded-proto", "https")
            .body(body(None))
            .unwrap(),
    )
    .await;
    assert_eq!(s.status, StatusCode::OK, "{}", s.text);
    assert!(s.headers[header::SET_COOKIE]
        .to_str()
        .unwrap()
        .contains("; Secure"));
    let cookie3 = refresh_cookie(&s);

    // Không có cookie, cookie lạ: 401 và xoá cookie.
    for c in [None, Some("cllt_refresh=khong-co")] {
        let r = auth_post(&app, "/api/v1/admin/auth/refresh", c).await;
        assert_eq!(
            (r.status, r.error().as_str()),
            (
                StatusCode::UNAUTHORIZED,
                "Phiên đăng nhập đã hết, đăng nhập lại"
            )
        );
        assert!(r.headers[header::SET_COOKIE]
            .to_str()
            .unwrap()
            .contains("Max-Age=0"));
    }

    // Đăng xuất: huỷ cả lần đăng nhập, xoá cookie.
    let out = auth_post(&app, "/api/v1/admin/auth/logout", Some(&cookie3)).await;
    assert_eq!(out.status, StatusCode::OK);
    assert!(out.headers[header::SET_COOKIE]
        .to_str()
        .unwrap()
        .contains("Max-Age=0"));
    for c in [&cookie, &cookie2, &cookie3] {
        let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(c)).await;
        assert_eq!(r.status, StatusCode::UNAUTHORIZED, "{c}");
    }
    let s = get(&app, "/api/v1/admin/dashboard/overview").await;
    assert_eq!(s.json()["sessions"], 0);
    // Lịch sử đăng nhập không có token.
    let logs = get(&app, "/api/v1/admin/logs?action=admin.&limit=50").await;
    assert!(!logs.text.contains(raw) && !logs.text.contains(t2.trim_start_matches("Bearer ")));
}

#[tokio::test]
async fn five_wrong_logins_in_a_minute_lock_that_username() {
    let app = app();
    for _ in 0..5 {
        let r = login(&app, ADMIN, "sai-mat-khau-123").await;
        assert_eq!(r.status, StatusCode::UNAUTHORIZED);
        assert_eq!(r.error(), "Sai tên đăng nhập hoặc mật khẩu");
        assert_eq!(r.code(), "wrong_login");
    }
    let r = login(&app, ADMIN, PASSWORD).await;
    assert_eq!(r.status, StatusCode::TOO_MANY_REQUESTS);
    assert!(r.error().starts_with("Sai quá nhiều lần"), "{}", r.text);
    assert_eq!(r.code(), "login_throttled");
    // Token đang có vẫn dùng được; tên khác không bị chặn.
    assert_eq!(
        get(&app, "/api/v1/admin/dashboard/overview").await.status,
        StatusCode::OK
    );
    let r = login(&app, "nguoi-khac", "sai-mat-khau-123").await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
}

static CLOCK: AtomicU64 = AtomicU64::new(1_000_000);

fn clock() -> u64 {
    CLOCK.load(Ordering::Relaxed)
}

#[tokio::test]
async fn access_tokens_last_15_minutes_refresh_tokens_7_days_and_reuse_ends_the_login() {
    let shared = shared_with(Arc::new(MemoryStore::default())).with_clock(clock);
    let app = app_with(shared, None);
    let r = login(&app, ADMIN, PASSWORD).await;
    let (token, cookie) = (token_of(&r), refresh_cookie(&r));
    let expires = r.json()["expiresAt"].as_u64().unwrap();
    assert_eq!(expires, (clock() + ACCESS_TTL_MS) / 1000 * 1000);
    let me = |t: String| {
        let app = app.clone();
        async move { with_token(&app, Method::GET, "/api/v1/admin/auth/me", &t, None).await }
    };
    CLOCK.store(expires - 1, Ordering::Relaxed);
    assert_eq!(me(token.clone()).await.status, StatusCode::OK);
    CLOCK.store(expires, Ordering::Relaxed);
    let r = me(token.clone()).await;
    assert_eq!(
        (r.status, r.error().as_str()),
        (StatusCode::UNAUTHORIZED, "Phiên đăng nhập đã hết hạn")
    );
    // Refresh token còn 7 ngày: đổi được, token mới dùng được.
    let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&cookie)).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let cookie2 = refresh_cookie(&r);
    assert_eq!(me(token_of(&r)).await.status, StatusCode::OK);
    // Quá 30 giây mà dùng lại token cũ: bị lộ, huỷ cả lần đăng nhập (cả token mới).
    CLOCK.fetch_add(REFRESH_GRACE_MS + 1, Ordering::Relaxed);
    let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&cookie)).await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&cookie2)).await;
    assert_eq!(
        r.status,
        StatusCode::UNAUTHORIZED,
        "cả lần đăng nhập đã huỷ"
    );
    let logs = get(&app, "/api/v1/admin/logs?action=admin.refresh.reuse").await;
    assert_eq!(logs.json()["items"][0]["actor"], ADMIN);

    // Lần đăng nhập mới: hết 7 ngày không làm mới thì phải đăng nhập lại.
    let c = refresh_cookie(&login(&app, ADMIN, PASSWORD).await);
    CLOCK.fetch_add(REFRESH_TTL_MS - 1, Ordering::Relaxed);
    let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&c)).await;
    assert_eq!(r.status, StatusCode::OK, "còn 1 ms");
    let c = refresh_cookie(&r);
    CLOCK.fetch_add(REFRESH_TTL_MS, Ordering::Relaxed);
    let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&c)).await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
}

#[tokio::test]
async fn each_account_keeps_ten_logins_and_the_oldest_goes_first() {
    let app = app();
    let mut cookies = Vec::new();
    for _ in 0..=SESSIONS_PER_ACCOUNT {
        let r = login(&app, ADMIN, PASSWORD).await;
        assert_eq!(r.status, StatusCode::OK, "{}", r.text);
        cookies.push(refresh_cookie(&r));
    }
    let list = get(&app, "/api/v1/admin/admin-accounts").await.json();
    assert_eq!(list[0]["sessions"], SESSIONS_PER_ACCOUNT as u64);
    let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&cookies[0])).await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED, "lần cũ nhất bị bỏ");
    let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&cookies[1])).await;
    assert_eq!(r.status, StatusCode::OK);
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
    assert_eq!(r.code(), "route_not_found");
    std::fs::remove_dir_all(&dir).unwrap();

    let r = send(
        &app_with(shared_with(Arc::new(MemoryStore::default())), None),
        req(Method::GET, "/", None).body(body(None)).unwrap(),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
}

#[test]
fn the_config_checks_the_first_account_and_refuses_open_addresses() {
    let vars = |pairs: &'static [(&'static str, &'static str)]| {
        move |k: &str| {
            pairs
                .iter()
                .find(|(n, _)| *n == k)
                .map(|(_, v)| v.to_string())
        }
    };
    assert!(Config::from_vars(vars(&[])).unwrap().is_none());
    // Không có tài khoản đầu tiên vẫn đọc được (database có thể đã có tài khoản; `bootstrap` kiểm lúc chạy).
    let c = Config::from_vars(vars(&[("GAME_ADMIN_ADDR", "127.0.0.1:7780")]))
        .unwrap()
        .unwrap();
    assert!(c.first.is_none());
    let e = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_USER", "quantri"),
    ]))
    .unwrap_err();
    assert!(e.contains("phải đặt cùng nhau"), "{e}");
    let e = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_USER", "quantri"),
        ("GAME_ADMIN_PASSWORD", "ngan"),
    ]))
    .unwrap_err();
    assert!(e.contains("12"), "{e}");
    let e = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_USER", "q"),
        ("GAME_ADMIN_PASSWORD", "mat-khau-thu-123"),
    ]))
    .unwrap_err();
    assert!(e.contains("GAME_ADMIN_USER"), "{e}");
    let e = Config::from_vars(vars(&[("GAME_ADMIN_ADDR", "0.0.0.0:7780")])).unwrap_err();
    assert!(e.contains("TLS"), "{e}");
    // Trong Docker: GAME_BIND_ANY=1 cho nghe 0.0.0.0 (compose chỉ mở cổng ra 127.0.0.1 của máy).
    let c = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "0.0.0.0:7780"),
        ("GAME_BIND_ANY", "1"),
    ]))
    .unwrap()
    .unwrap();
    assert!(c.addr.ip().is_unspecified());
    let e = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_UI", "/khong/co/thu/muc"),
    ]))
    .unwrap_err();
    assert!(e.contains("index.html"), "{e}");
    let c = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_USER", " QuanTri "),
        ("GAME_ADMIN_PASSWORD", "mat-khau-thu-123"),
    ]))
    .unwrap()
    .unwrap();
    assert_eq!(c.addr.port(), 7780);
    assert_eq!(c.first.as_ref().unwrap().0, "quantri");
    assert!(!format!("{c:?}").contains("mat-khau-thu-123"));
    assert!(c.jwt_secret.is_none());
    // Khoá ký access token: ít nhất 32 ký tự, không in ra.
    let e = Config::from_vars(vars(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_JWT_SECRET", "ngan-qua"),
    ]))
    .unwrap_err();
    assert!(
        e.contains("GAME_ADMIN_JWT_SECRET") && e.contains("32"),
        "{e}"
    );
    let key = "0123456789abcdef0123456789abcdef-khoa";
    let c = Config::from_vars(move |k: &str| match k {
        "GAME_ADMIN_ADDR" => Some("127.0.0.1:7780".into()),
        "GAME_ADMIN_JWT_SECRET" => Some(key.into()),
        _ => None,
    })
    .unwrap()
    .unwrap();
    assert_eq!(c.jwt_secret.as_ref().unwrap().0, key);
    assert!(!format!("{c:?}").contains(key));
}

#[test]
fn access_tokens_are_signed_and_checked() {
    let k = jwt::Keys::new(JWT_SECRET);
    let c = claims(7, "phong", 42);
    let t = k.sign(&c);
    assert_eq!(t.split('.').count(), 3);
    let now = c.iat * 1000;
    assert_eq!(k.verify(&t, now), Some(c.clone()));
    assert_eq!(k.verify(&t, c.exp * 1000), None, "hết hạn");
    // Sửa một ký tự của phần nội dung hay chữ ký thì hỏng.
    let mut parts: Vec<String> = t.split('.').map(String::from).collect();
    parts[1].push('A');
    assert_eq!(k.verify(&parts.join("."), now), None);
    assert_eq!(k.verify(&format!("{t}x"), now), None);
    assert_eq!(k.verify(&format!("{t}.thua"), now), None);
    assert_eq!(jwt::Keys::random().verify(&t, now), None);
}

#[test]
fn emails_keep_two_letters_and_the_domain() {
    assert_eq!(
        view::mask_email("nguyenvanan@gmail.com"),
        "ng*********@gmail.com"
    );
    assert_eq!(view::mask_email("a@gmail.com"), "a@gmail.com");
    // Tài khoản cũ còn số điện thoại.
    assert_eq!(view::mask_email("0385123456"), "*******456");
    assert_eq!(view::mask_email("12"), "12");
}

#[tokio::test]
async fn fame_and_the_title_book_can_be_edited() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    // Thế giới mẫu thêm các thẻ danh hiệu 723–726 của world.toml để sửa Sổ danh hiệu (docs/rules/arena.md#danh-hiệu).
    let mut cat = Catalog::sample();
    let full = Catalog::builtin();
    cat.items
        .extend((723..=726).filter_map(|i| full.item(i).cloned()));
    cat.arena.titles = full
        .arena
        .titles
        .iter()
        .filter(|c| (723..=726).contains(&c.item))
        .cloned()
        .collect();
    let id = new_player(store.as_ref(), &cat, "tester01", "LyCongUan").await;
    let app = app_with(
        Shared::with_today(store.clone(), day).with_catalog(cat.clone()),
        None,
    );
    // Danh vọng, Sổ danh hiệu (docs/rules/arena.md#danh-hiệu): cấp + đeo, xem cả sổ ở chi tiết, cấp không đeo, đổi danh hiệu
    // đang đeo, đổi hạn, tháo, bỏ; mã không phải danh hiệu, thiếu hạn, quá trần, bỏ dòng sổ không có.
    let url = format!("/api/v1/admin/players/{id}");
    let until = 1_900_000_000_000u64;
    let r = patch(
        &app,
        &url,
        json!({ "fame": 1234, "title": 726, "titleUntil": until }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        (
            r.json()["after"]["fame"].as_u64(),
            r.json()["after"]["title"].as_u64(),
            r.json()["after"]["titleUntil"].as_u64()
        ),
        (Some(1234), Some(726), Some(until))
    );
    assert_eq!(r.json()["before"]["titles"], json!([]));
    assert_eq!(
        r.json()["after"]["titles"],
        json!([{ "title": 726, "until": until }])
    );
    // Cấp 723 (đã hết hạn theo giờ máy chủ) và 724 mà không đổi danh hiệu đang đeo.
    let r = patch(
        &app,
        &url,
        json!({ "grantTitles": [{ "title": 723, "until": 5 }, { "title": 724, "until": until + 1 }] }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let c = &get(&app, &url).await.json()["character"];
    assert_eq!(
        (
            c["fame"].as_u64(),
            c["title"].as_u64(),
            c["titleName"].as_str()
        ),
        (Some(1234), Some(726), Some("Dũng Sĩ Lôi Đài"))
    );
    assert!(c["now"].as_u64().unwrap() > 5);
    let rows: Vec<(u64, &str, u64, bool, bool)> = c["titles"]
        .as_array()
        .unwrap()
        .iter()
        .map(|t| {
            (
                t["title"].as_u64().unwrap(),
                t["name"].as_str().unwrap(),
                t["until"].as_u64().unwrap(),
                t["worn"].as_bool().unwrap(),
                t["expired"].as_bool().unwrap(),
            )
        })
        .collect();
    assert_eq!(
        rows,
        [
            (723, "Đấu Trường Vô Song", 5, false, true),
            (724, "Đấu Trường Á Quân", until + 1, false, false),
            (726, "Dũng Sĩ Lôi Đài", until, true, false),
        ]
    );
    for (body, err) in [
        (
            json!({ "title": 48 }),
            "Không có danh hiệu 48 trong thẻ danh hiệu Đấu Trường",
        ),
        (
            json!({ "grantTitles": [{ "title": 48, "until": 9 }] }),
            "Không có danh hiệu 48 trong thẻ danh hiệu Đấu Trường",
        ),
        (
            // 725 chưa có trong sổ: đeo thì cần hạn.
            json!({ "title": 725 }),
            "Đặt danh hiệu thì cần hạn (ngày giờ hết hạn)",
        ),
        (
            json!({ "grantTitles": [{ "title": 725, "until": 0 }] }),
            "Đặt danh hiệu thì cần hạn (ngày giờ hết hạn)",
        ),
        (
            json!({ "fame": 2_000_000_001u64 }),
            "Danh vọng từ 0 tới 2000000000",
        ),
        (
            json!({ "title": 726, "titleUntil": u64::MAX }),
            "Hạn danh hiệu quá lớn",
        ),
        (
            json!({ "removeTitles": [725] }),
            "Sổ danh hiệu của nhân vật không có danh hiệu 725",
        ),
        // Nửa đúng nửa sai: phần đúng (bỏ 723, đổi danh vọng, đeo 724) cũng không được ghi.
        (
            json!({ "removeTitles": [723], "grantTitles": [{ "title": 48, "until": 9 }] }),
            "Không có danh hiệu 48 trong thẻ danh hiệu Đấu Trường",
        ),
        (
            json!({ "fame": 7, "title": 724, "removeTitles": [723, 725] }),
            "Sổ danh hiệu của nhân vật không có danh hiệu 725",
        ),
    ] {
        let r = patch(&app, &url, body).await;
        assert_eq!(
            (r.status, r.error()),
            (StatusCode::BAD_REQUEST, err.to_string())
        );
    }
    let p = store.player(id).await.unwrap().unwrap().1;
    assert_eq!((p.character.fame, p.character.title), (1234, 726));
    assert_eq!(
        p.titles
            .iter()
            .map(|t| (t.title, t.until))
            .collect::<Vec<_>>(),
        [(723, 5), (724, until + 1), (726, until)],
        "lệnh bị từ chối không đổi gì"
    );
    // Đeo 724 đang có trong sổ (không cần hạn), rồi đổi hạn danh hiệu đang đeo.
    let r = patch(&app, &url, json!({ "title": 724 })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = patch(&app, &url, json!({ "titleUntil": until + 7 })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = store.player(id).await.unwrap().unwrap().1;
    assert_eq!(
        (p.character.title, p.character.title_until),
        (724, until + 7)
    );
    assert_eq!(
        p.titles
            .iter()
            .map(|t| (t.title, t.until))
            .collect::<Vec<_>>(),
        [(723, 5), (724, until + 7), (726, until)]
    );
    // Tháo: sổ giữ nguyên. Không đeo gì thì `titleUntil` một mình bị từ chối.
    let r = patch(&app, &url, json!({ "title": 0 })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = store.player(id).await.unwrap().unwrap().1;
    let c = &p.character;
    assert_eq!((c.fame, c.title, c.title_until), (1234, 0, 0));
    assert_eq!(p.titles.len(), 3, "tháo không bỏ khỏi sổ");
    let r = patch(&app, &url, json!({ "titleUntil": until })).await;
    assert_eq!(
        (r.status, r.error()),
        (
            StatusCode::BAD_REQUEST,
            "Nhân vật không đeo danh hiệu nào (gửi kèm mã danh hiệu)".to_string()
        )
    );
    // Bỏ khỏi sổ: danh hiệu đang đeo bị bỏ thì tháo luôn.
    let r = patch(&app, &url, json!({ "title": 726 })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = patch(&app, &url, json!({ "removeTitles": [723, 726] })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["after"]["title"].as_u64(), Some(0));
    assert_eq!(
        r.json()["after"]["titles"],
        json!([{ "title": 724, "until": until + 7 }])
    );
    let p = store.player(id).await.unwrap().unwrap().1;
    assert_eq!((p.character.title, p.character.title_until), (0, 0));
    assert_eq!(p.titles.len(), 1);
}

#[tokio::test]
async fn players_can_be_searched_read_mailed_edited_and_locked() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    let id = new_player(store.as_ref(), &cat, "tester01", "LyCongUan").await;
    new_player(store.as_ref(), &cat, "khac0001", "TranHung").await;
    let app = app_with(
        Shared::with_today(store.clone(), day).with_catalog(cat.clone()),
        None,
    );

    let r = get(&app, "/api/v1/admin/players?q=Ly").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["total"], 1);
    assert_eq!(r.json()["items"][0]["username"], "tester01");
    assert_eq!(
        get(&app, "/api/v1/admin/players?q=").await.json()["total"],
        2
    );
    // ID trong game (người chơi đọc ở Bản thân) tìm đúng một nhân vật; ID của nhân vật không có thì không ra ai.
    let code = game_core::characters::code(id);
    let r = get(&app, &format!("/api/v1/admin/players?q={code}")).await;
    assert_eq!(r.json()["total"], 1, "{}", r.text);
    assert_eq!(r.json()["items"][0]["name"], "LyCongUan");
    assert_eq!(r.json()["items"][0]["gameId"], code);
    let r = get(&app, &format!("/api/v1/admin/players?q={}", code + 1000)).await;
    assert_eq!(r.json()["total"], 0, "{}", r.text);

    let r = get(&app, &format!("/api/v1/admin/players/{id}")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    assert_eq!(p["character"]["name"], "LyCongUan");
    assert_eq!(p["character"]["gameId"], code);
    assert_eq!(p["account"]["email"], "ng*********@gmail.com");
    assert_eq!(p["online"], false);
    assert!(
        !r.text.contains("nguyenvanan") && !r.text.contains("salt") && !r.text.contains("hash")
    );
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
    assert_eq!(r.code(), "invalid");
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
    assert_eq!(r.code(), "bad_request");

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
    assert!(
        p.character.keep_spot,
        "dời chỗ: lần vào game sau đứng đúng chỗ"
    );
    let r = patch(
        &app,
        &format!("/api/v1/admin/players/{id}"),
        json!({ "level": 9999 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    // Cộng EXP: lên cấp như EXP của trận, phần dư ở lại cấp mới, cộng điểm mỗi cấp lên.
    let before = store.player(id).await.unwrap().unwrap().1.character;
    let add = cat.exp_to_next(10) + cat.exp_to_next(11) + 5;
    let r = patch(
        &app,
        &format!("/api/v1/admin/players/{id}"),
        json!({ "addExp": add }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        (
            r.json()["after"]["level"].as_u64(),
            r.json()["after"]["exp"].as_u64()
        ),
        (Some(12), Some(5))
    );
    let after = store.player(id).await.unwrap().unwrap().1.character;
    assert_eq!(
        (after.points, after.skill_points),
        (
            before.points + 2 * cat.character.points_per_level,
            before.skill_points + 2 * cat.character.skill_points_per_level
        )
    );
    let r = patch(
        &app,
        &format!("/api/v1/admin/players/{id}"),
        json!({ "addExp": 0 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    assert!(r.error().starts_with("EXP cộng thêm cần 1–"), "{}", r.text);
    // Chi tiết người chơi kèm luật lên cấp để form Sửa xem trước ô Cộng EXP.
    let lv = &get(&app, &format!("/api/v1/admin/players/{id}"))
        .await
        .json()["leveling"];
    let table = lv["expToNext"].as_array().unwrap();
    assert_eq!(table.len(), cat.max_level() as usize);
    assert_eq!(table[9].as_u64(), Some(cat.exp_to_next(10)));
    assert_eq!(
        lv["pointsPerLevel"].as_u64(),
        Some(cat.character.points_per_level.into())
    );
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
    assert_eq!(r.code(), "player_offline");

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
    assert!(rows.as_array().unwrap().iter().all(|e| e["actor"] == ADMIN));
    assert!(!r.text.contains(PASSWORD));
    let first = rows[0]["id"].as_u64().unwrap();
    let older = get(&app, "/api/v1/admin/logs?offset=1&limit=1")
        .await
        .json();
    assert_eq!(older["items"][0]["id"].as_u64().unwrap(), first - 1);
    assert_eq!(older["total"].as_u64().unwrap(), first);
}

#[tokio::test]
async fn the_pin_lock_can_be_removed() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let id = new_player(store.as_ref(), &shared.cat(), "tester01", "LyCongUan").await;
    let url = format!("/api/v1/admin/players/{id}/pin-lock");
    let page = format!("/api/v1/admin/players/{id}");
    assert!(get(&app, &page).await.json()["pinLock"].is_null());
    let r = delete(&app, &url).await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
    assert_eq!(r.error(), "Nhân vật chưa đặt mã khoá đồ");

    let lock = game_core::model::PinLock {
        salt: [0xAB; 16],
        hash: [0xCD; 32],
        set_at: 0,
        auto_minutes: Some(30),
        open_until: 0,
        device: "máy a".into(),
        fails: 5,
        blocked_until: 7,
    };
    store
        .update_player(id, Box::new(move |p| p.character.pin_lock = Some(lock)))
        .await
        .unwrap();
    let r = get(&app, &page).await;
    assert_eq!(
        r.json()["pinLock"],
        json!({ "autoMinutes": 30, "openUntil": 0, "fails": 5, "blockedUntil": 7 }),
        "không có muối, băm, mã máy"
    );
    let r = delete(&app, &url).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let c = store.character("tester01").await.unwrap().unwrap();
    assert!(c.pin_lock.is_none());
    let logs = get(&app, "/api/v1/admin/logs?limit=1").await.json();
    assert_eq!(logs["items"][0]["action"], "player.pin_unlock");
}

#[test]
fn pets_are_given_without_plus() {
    // Thú cưng lên + bằng Khai Linh (cấp nằm trong mã bốc): admin cho thú kèm + thì tên và cấp lệch nhau.
    let cat = Catalog::builtin();
    let mut rng = game_core::rng::Rng::new(1);
    let req = |plus: u8| -> crate::bag::GiveReq {
        serde_json::from_value(json!({ "item": 425, "qty": 1, "plus": plus })).unwrap()
    };
    let err = crate::bag::check_give(&cat, &req(3), &mut rng).unwrap_err();
    assert!(
        format!("{err:?}").contains("lên + bằng Khai Linh"),
        "{err:?}"
    );
    let got = crate::bag::check_give(&cat, &req(0), &mut rng).unwrap();
    assert_eq!((got[0].plus, got[0].roll), (0, 0));
}

#[test]
fn costumes_are_given_up_to_plus_8_and_only_costumes_take_days() {
    use game_core::model::Term;
    let cat = Catalog::builtin();
    let mut rng = game_core::rng::Rng::new(1);
    let mut give = |item: u32, plus: u8, days: u32| {
        let r =
            serde_json::from_value(json!({ "item": item, "qty": 1, "plus": plus, "days": days }))
                .unwrap();
        crate::bag::check_give(&cat, &r, &mut rng)
    };
    let got = give(800, 8, 7).unwrap();
    assert_eq!((got[0].plus, got[0].term), (8, Term::Days(7)));
    assert_eq!(give(800, 0, 0).unwrap()[0].term, Term::Forever);
    for (item, plus, days, want) in [
        (800, 9, 0, "+8"),
        (802, 0, 7, "Rương Cải Trang"),
        (800, 0, 60_000, "ngày"),
    ] {
        let err = format!("{:?}", give(item, plus, days).unwrap_err());
        assert!(err.contains(want), "{item} +{plus} {days} ngày: {err}");
    }
}

#[test]
fn items_show_kind_slot_level_khai_linh_and_element_bonus() {
    use game_core::data::EquipSlot;
    use game_core::model::{BagItem, Equipped};
    let cat = Catalog::builtin();
    let gear_in = |slot: EquipSlot| {
        cat.items
            .iter()
            .find(|i| {
                i.equip
                    .as_ref()
                    .is_some_and(|e| e.slot == slot && e.level > 0)
            })
            .expect("trang bị")
    };

    // Trang bị: loại, ô, cấp cần; không phải thú nên không có Khai Linh.
    let weapon = gear_in(EquipSlot::Weapon);
    let b = BagItem {
        item_id: weapon.id,
        qty: 1,
        element: 2,
        quality: 2,
        ..Default::default()
    };
    let out = crate::view::bag_out(&cat, &b);
    assert_eq!(out.kind, "Trang bị");
    assert_eq!(out.equip_slot, Some(0));
    assert_eq!(out.level, weapon.equip.as_ref().unwrap().level);
    assert_eq!(out.spirit_level, None);
    assert!(out.lines.iter().all(|l| !l.spirit));

    // Thú cưng Khai Linh 2 lần cùng một dòng: cấp 2, một dòng thêm ở cuối.
    let pet = gear_in(EquipSlot::Pet);
    let b = BagItem {
        item_id: pet.id,
        qty: 1,
        plus: 2,
        roll: 1 | (1 << 4),
        ..Default::default()
    };
    let out = crate::view::bag_out(&cat, &b);
    assert_eq!(out.equip_slot, Some(EquipSlot::Pet.index()));
    assert_eq!(out.spirit_level, Some(2));
    let last = out.lines.last().unwrap();
    assert!(last.spirit && last.pct, "{:?}", last.stat);
    assert_eq!(out.lines.iter().filter(|l| l.spirit).count(), 1);

    // Món không phải trang bị.
    let other = cat.items.iter().find(|i| i.equip.is_none()).unwrap();
    let out = crate::view::bag_out(
        &cat,
        &BagItem {
            item_id: other.id,
            qty: 1,
            ..Default::default()
        },
    );
    assert_eq!(
        (out.equip_slot, out.level, out.spirit_level),
        (None, 0, None)
    );

    // Nhân vật Hỏa mặc 4 món Hỏa Sử Thi: đúng hệ và bộ cùng hệ đang chạy; món Lôi trong túi thì không. Quý có
    // đúng hệ +5%, không kích bộ (`active_quality` 3).
    let mut p = game_core::model::Player::default();
    p.character.element = 1;
    for slot in [
        EquipSlot::Weapon,
        EquipSlot::Armor,
        EquipSlot::Hat,
        EquipSlot::Shoes,
    ] {
        let it = gear_in(slot);
        p.equipment.push(Equipped {
            slot: slot.index(),
            item_id: it.id,
            durability: it.equip.as_ref().unwrap().durability.max(1),
            locked: false,
            plus: 0,
            element: 1,
            quality: 2,
            roll: 0,
            term: Default::default(),
        });
    }
    let worn =
        crate::view::with_bonus(&cat, &p, true, crate::view::worn_out(&cat, &p.equipment[0]));
    assert!(worn.element_match && !worn.set_active, "Quý không kích bộ");
    assert_eq!(worn.match_percent, 5, "Quý vẫn có đúng hệ +5% (07/12)");
    for e in &mut p.equipment {
        e.quality = 3;
    }
    let worn =
        crate::view::with_bonus(&cat, &p, true, crate::view::worn_out(&cat, &p.equipment[0]));
    assert!(worn.element_match && worn.set_active);
    assert_eq!(
        worn.match_percent,
        game_core::gear::element_match_percent(&cat, 3)
    );
    let lightning = BagItem {
        item_id: weapon.id,
        qty: 1,
        element: 2,
        quality: 2,
        ..Default::default()
    };
    let bag = crate::view::with_bonus(&cat, &p, false, crate::view::bag_out(&cat, &lightning));
    assert!(!bag.element_match && !bag.set_active);
    assert_eq!(bag.match_percent, 0);
}

#[tokio::test]
async fn items_can_be_added_to_and_removed_from_a_bag() {
    use game_core::data::EquipSlot;

    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    let id = new_player(store.as_ref(), &cat, "tester01", "LyCongUan").await;
    let app = app_with(shared_with(store.clone()), None);
    let path = format!("/api/v1/admin/players/{id}/items");
    let stack = cat
        .items
        .iter()
        .find(|i| i.equip.is_none() && i.stack >= 10)
        .expect("món xếp chồng");
    let gear = cat
        .items
        .iter()
        .find(|i| i.equip.is_some() && i.stack <= 1)
        .expect("trang bị");
    let of = |slot| {
        cat.items
            .iter()
            .find(|i| i.equip.as_ref().is_some_and(|e| e.slot == slot))
            .expect("món của ô")
            .id
    };
    let (armor, weapon) = (of(EquipSlot::Armor), of(EquipSlot::Weapon));
    let rollable = game_core::gear::rollable(&cat, gear.id);
    let bag_before = store.player(id).await.unwrap().unwrap().1.bag;

    // Món xếp chồng: một ô, khoá mặc định.
    let r = post(&app, &path, json!({ "item": stack.id, "qty": 5 })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = store.player(id).await.unwrap().unwrap().1;
    let got = p
        .bag
        .iter()
        .find(|b| b.item_id == stack.id && b.locked)
        .unwrap();
    assert_eq!(got.qty, 5);
    assert_eq!(r.json()["slots"][0]["slot"], got.slot);

    // Trang bị: mỗi cái một ô (bốc chỉ số được thì mã bốc riêng), đúng cường hoá, hệ, phẩm chất.
    let r = post(
        &app,
        &path,
        json!({ "item": gear.id, "qty": 2, "locked": false, "plus": 7, "element": 4, "quality": 3 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["slots"].as_array().unwrap().len(), 2);
    let p = store.player(id).await.unwrap().unwrap().1;
    let made: Vec<_> = p
        .bag
        .iter()
        .filter(|b| b.item_id == gear.id && b.plus == 7)
        .collect();
    assert_eq!(made.len(), 2);
    assert!(made
        .iter()
        .all(|b| (b.plus, b.element, b.quality) == (7, 4, 3)));
    if rollable {
        assert!(made.iter().all(|b| b.roll != 0));
        assert_ne!(made[0].roll, made[1].roll);
    }

    // Kiểm request.
    for (body, err) in [
        (
            json!({ "item": 999_999, "qty": 1 }),
            "Không có vật phẩm 999999",
        ),
        (json!({ "item": stack.id, "qty": 0 }), "Số lượng cần 1–999"),
        (
            json!({ "item": stack.id, "qty": 1, "plus": 1 }),
            "không phải trang bị",
        ),
        (
            json!({ "item": armor, "qty": 1, "plus": 21 }),
            "Cường hoá cần 0–20",
        ),
        (
            json!({ "item": weapon, "qty": 1, "plus": 21 }),
            "Cường hoá cần 0–20",
        ),
        (json!({ "item": gear.id, "qty": 1, "element": 3 }), "Hệ cần"),
        (
            json!({ "item": gear.id, "qty": 1, "quality": 4 }),
            "Phẩm chất cần",
        ),
    ] {
        let r = post(&app, &path, body).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
        assert!(r.error().contains(err), "{} / {err}", r.error());
    }
    // Túi không đủ ô: không thêm gì.
    let r = post(&app, &path, json!({ "item": gear.id, "qty": 999 })).await;
    assert_eq!(r.status, StatusCode::CONFLICT, "{}", r.text);
    assert!(
        r.error().starts_with("Túi không đủ ô trống"),
        "{}",
        r.error()
    );
    assert_eq!(
        store.player(id).await.unwrap().unwrap().1.bag.len(),
        bag_before.len() + 3
    );
    assert_eq!(
        post(
            &app,
            "/api/v1/admin/players/999/items",
            json!({ "item": stack.id, "qty": 1 })
        )
        .await
        .status,
        StatusCode::NOT_FOUND
    );

    // Bớt 2 rồi bỏ cả ô.
    let remove = format!("{path}/remove");
    let r = post(
        &app,
        &remove,
        json!({ "place": "bag", "slot": got.slot, "item": stack.id, "qty": 2 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        (r.json()["removed"]["qty"].clone(), r.json()["left"].clone()),
        (json!(2), json!(3))
    );
    let r = post(
        &app,
        &remove,
        json!({ "place": "bag", "slot": got.slot, "item": stack.id, "qty": 9 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    let r = post(
        &app,
        &remove,
        json!({ "place": "bag", "slot": got.slot, "item": gear.id }),
    )
    .await;
    assert_eq!(r.status, StatusCode::CONFLICT, "{}", r.text);
    let r = post(
        &app,
        &remove,
        json!({ "place": "bag", "slot": got.slot, "item": stack.id }),
    )
    .await;
    assert_eq!(r.json()["left"], 0, "{}", r.text);
    let p = store.player(id).await.unwrap().unwrap().1;
    assert!(p.bag.iter().all(|b| b.slot != got.slot));
    let r = post(
        &app,
        &remove,
        json!({ "place": "bag", "slot": got.slot, "item": stack.id }),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND, "{}", r.text);

    // Bỏ món đang mặc.
    store
        .update_player(
            id,
            Box::new(|p| {
                let b = *p
                    .bag
                    .iter()
                    .find(|b| b.item_id == gear.id && b.plus == 7)
                    .unwrap();
                p.bag.retain(|x| x.slot != b.slot);
                p.equipment.push(game_core::model::Equipped::worn(0, &b));
            }),
        )
        .await
        .unwrap();
    let r = post(
        &app,
        &remove,
        json!({ "place": "worn", "slot": 0, "item": gear.id, "qty": 2 }),
    )
    .await;
    assert_eq!(r.error(), "Đồ đang mặc chỉ bỏ được cả món");
    let r = post(
        &app,
        &remove,
        json!({ "place": "worn", "slot": 0, "item": gear.id }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["removed"]["plus"], 7);
    assert!(store
        .player(id)
        .await
        .unwrap()
        .unwrap()
        .1
        .equipment
        .is_empty());

    // Lịch sử thao tác có cả lần bị từ chối.
    let rows = get(&app, "/api/v1/admin/logs?action=player.items.&limit=200")
        .await
        .json()["items"]
        .clone();
    let rows = rows.as_array().unwrap();
    assert!(rows
        .iter()
        .any(|e| e["action"] == "player.items.add" && e["ok"] == true));
    assert!(rows
        .iter()
        .any(|e| e["action"] == "player.items.remove" && e["ok"] == false));
    assert!(rows
        .iter()
        .any(|e| e["target"] == format!("character:{id}")));
    assert!(rows
        .iter()
        .any(|e| e["target"] == "character:999" && e["ok"] == false));
}

#[tokio::test]
async fn an_item_can_be_unlocked_and_locked_without_changing_it() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    let id = new_player(store.as_ref(), &cat, "tester01", "LyCongUan").await;
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let gear = cat.items.iter().find(|i| i.equip.is_some()).unwrap().id;
    let stack = cat
        .items
        .iter()
        .find(|i| i.equip.is_none() && i.stack >= 10)
        .unwrap()
        .id;
    let sword = game_core::model::BagItem {
        slot: 6,
        item_id: gear,
        qty: 1,
        durability: 12,
        locked: true,
        plus: 9,
        element: 2,
        quality: 3,
        roll: 777,
        ..Default::default()
    };
    let worn = game_core::model::Equipped::worn(0, &sword);
    let pile = game_core::model::BagItem {
        slot: 7,
        item_id: stack,
        qty: 5,
        locked: true,
        ..Default::default()
    };
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.bag = vec![sword, pile];
                p.equipment = vec![worn];
            }),
        )
        .await
        .unwrap();
    let path = format!("/api/v1/admin/players/{id}/items/lock");
    let body = |place: &str, slot: u8, item: u32, locked: bool| json!({ "place": place, "slot": slot, "item": item, "locked": locked });

    // Mở khoá: chỉ cờ khoá đổi, món khác trong túi giữ nguyên.
    let r = post(&app, &path, body("bag", 6, gear, false)).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        (
            r.json()["item"]["locked"].clone(),
            r.json()["kicked"].clone()
        ),
        (json!(false), json!(false))
    );
    let p = store.player(id).await.unwrap().unwrap().1;
    let free = game_core::model::BagItem {
        locked: false,
        ..sword
    };
    assert_eq!(p.bag, vec![free, pile]);
    // Món mở khoá rồi: bấm lần nữa từ trang cũ thì báo ô đã đổi.
    let r = post(&app, &path, body("bag", 6, gear, false)).await;
    assert_eq!(r.status, StatusCode::CONFLICT, "{}", r.text);
    // Khoá lại như cũ; chồng thì cả ô.
    let r = post(&app, &path, body("bag", 6, gear, true)).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = post(&app, &path, body("bag", 7, stack, false)).await;
    assert_eq!(r.json()["item"]["qty"], 5, "{}", r.text);
    // Đồ đang mặc.
    let r = post(&app, &path, body("worn", 0, gear, false)).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = store.player(id).await.unwrap().unwrap().1;
    assert_eq!(
        p.bag,
        vec![
            sword,
            game_core::model::BagItem {
                locked: false,
                ..pile
            }
        ]
    );
    assert_eq!(
        p.equipment,
        vec![game_core::model::Equipped {
            locked: false,
            ..worn
        }]
    );

    // Không có dòng "mất đồ" nào: dòng đó hoàn được thành món thứ hai.
    assert_eq!(shared.history.queued(), 0);
    let give = format!("/api/v1/admin/players/{id}/items");
    let r = post(&app, &give, json!({ "item": stack, "qty": 1 })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.history.queued(), 1, "thêm đồ thì có ghi");
    let p = store.player(id).await.unwrap().unwrap().1;

    // Ô trống, món khác ở ô đó, nhân vật không có, thiếu cờ.
    for (path, body, want) in [
        (&path, body("bag", 30, gear, false), StatusCode::NOT_FOUND),
        (&path, body("worn", 3, gear, false), StatusCode::NOT_FOUND),
        (&path, body("bag", 6, stack, false), StatusCode::CONFLICT),
        (
            &"/api/v1/admin/players/999/items/lock".to_string(),
            body("bag", 6, gear, false),
            StatusCode::NOT_FOUND,
        ),
        (
            &path,
            json!({ "place": "bag", "slot": 6, "item": gear }),
            StatusCode::BAD_REQUEST,
        ),
    ] {
        let r = post(&app, path, body).await;
        assert_eq!(r.status, want, "{}", r.text);
    }
    assert_eq!(store.player(id).await.unwrap().unwrap().1.bag, p.bag);

    let rows = get(
        &app,
        "/api/v1/admin/logs?action=player.items.lock&limit=200",
    )
    .await
    .json()["items"]
        .clone();
    let rows = rows.as_array().unwrap();
    let ok = |e: &&Value| e["ok"] == true && e["target"] == format!("character:{id}");
    assert_eq!(rows.iter().filter(ok).count(), 4);
    assert!(rows.iter().any(|e| e["ok"] == false));
}

#[test]
fn a_costume_whose_term_is_running_or_over_stays_locked() {
    use crate::bag::{apply_lock, LockReq};
    use game_core::model::{BagItem, Equipped, Player, Term};
    let cat = Catalog::builtin();
    let costume = cat
        .items
        .iter()
        .find(|i| game_core::items::is_costume(&cat, i.id))
        .unwrap()
        .id;
    let req = |place: &str, slot: u8, locked: bool| -> LockReq {
        let body = json!({ "place": place, "slot": slot, "item": costume, "locked": locked });
        serde_json::from_value(body).unwrap()
    };
    for (term, unlocks) in [
        (Term::Forever, true),
        (Term::Days(7), true),
        (Term::Until(1_797_000_000_000), false),
        (Term::Ended, false),
    ] {
        let it = BagItem {
            slot: 2,
            item_id: costume,
            qty: 1,
            locked: true,
            term,
            ..Default::default()
        };
        let mut p = Player {
            bag: vec![it],
            equipment: vec![Equipped::worn(8, &it)],
            ..Default::default()
        };
        for (place, slot) in [("bag", 2), ("worn", 8)] {
            let before = p.clone();
            let done = apply_lock(&cat, &mut p, &req(place, slot, false)).is_ok();
            assert_eq!(done, unlocks, "{term:?} {place}");
            assert_eq!(p != before, unlocks, "{term:?} {place}");
            p = before;
        }
        // Món lỡ không khoá mà đang đếm hạn thì vẫn khoá lại được.
        p.bag[0].locked = false;
        assert!(apply_lock(&cat, &mut p, &req("bag", 2, true)).is_ok());
    }
}

#[tokio::test]
async fn gift_batches_are_created_listed_exported_and_disabled() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    let id = new_player(store.as_ref(), &cat, "tester01", "LyCongUan").await;
    let app = app_with(shared_with(store.clone()), None);
    let item = cat.items[0].id;
    let body = json!({
        "name": "Fanpage Tết", "prefix": "tet-", "length": 8, "count": 25,
        "template": { "title": "Quà Tết", "xu_khoa": 500, "items": [[item, 2]], "until": "2027-02-28" },
    });
    let r = post(&app, "/api/v1/admin/gift-batches", body.clone()).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let b = r.json();
    let bid = b["id"].as_i64().unwrap();
    assert_eq!(
        (b["prefix"].clone(), b["total"].clone(), b["used"].clone()),
        (json!("TET-"), json!(25), json!(0))
    );
    assert_eq!(b["perCharacter"], true);
    assert_eq!(b["createdBy"], ADMIN);
    assert_eq!(b["template"]["xu_khoa"], 500);

    let codes = get(&app, &format!("/api/v1/admin/gift-batches/{bid}/export"))
        .await
        .json()["codes"]
        .clone();
    let codes: Vec<String> = serde_json::from_value(codes).unwrap();
    assert_eq!(codes.len(), 25);
    assert!(codes.iter().all(|c| c.len() == 12 && c.starts_with("TET-")));
    assert_eq!(
        codes.iter().collect::<std::collections::HashSet<_>>().len(),
        25
    );

    // Dùng một mã (như handler nhập mã), rồi lọc đã dùng / chưa dùng.
    let (batch, _) = store.gift_batch_of_code(&codes[3]).await.unwrap().unwrap();
    let mail = game_core::giftcode::redeem(
        &cat,
        &batch.template,
        id,
        1,
        // Giờ cố định: lô mẫu hết hạn 28/02/2027.
        game_core::common::time::vn_date_minute("2026-11-30 12:00").unwrap(),
        game_i18n::translate_vi(),
    )
    .unwrap()
    .with_key(game_core::giftcode::batch_key(bid, true, &codes[3]));
    let claim = game_storage::GiftClaim {
        to: id,
        mail,
        max_uses: 0,
        batch_code: Some(codes[3].clone()),
    };
    assert!(matches!(
        store.claim_gift(claim, 5).await.unwrap(),
        game_storage::Claimed::Sent(_)
    ));
    let r = get(
        &app,
        &format!("/api/v1/admin/gift-batches/{bid}/codes?used=true"),
    )
    .await;
    assert_eq!(r.json()["total"], 1, "{}", r.text);
    assert_eq!(r.json()["items"][0]["code"], codes[3].as_str());
    assert_eq!(r.json()["items"][0]["usedName"], "LyCongUan");
    let r = get(
        &app,
        &format!("/api/v1/admin/gift-batches/{bid}/codes?used=false&limit=10&offset=20"),
    )
    .await;
    assert_eq!(
        (
            r.json()["total"].clone(),
            r.json()["items"].as_array().unwrap().len()
        ),
        (json!(24), 4)
    );
    let unused = get(
        &app,
        &format!("/api/v1/admin/gift-batches/{bid}/export?used=false"),
    )
    .await
    .json();
    assert_eq!(unused["codes"].as_array().unwrap().len(), 24);
    let list = get(&app, "/api/v1/admin/gift-batches").await.json();
    assert_eq!(
        (list[0]["id"].as_i64(), list[0]["used"].clone()),
        (Some(bid), json!(1))
    );

    // Ngừng rồi mở lại.
    let path = format!("/api/v1/admin/gift-batches/{bid}");
    let r = patch(&app, &path, json!({ "disabled": true })).await;
    assert_eq!(r.json()["disabled"], true, "{}", r.text);
    assert_eq!(get(&app, &path).await.json()["disabled"], true);
    assert_eq!(
        patch(&app, &path, json!({ "disabled": false }))
            .await
            .json()["disabled"],
        false
    );
    assert_eq!(
        patch(
            &app,
            "/api/v1/admin/gift-batches/999",
            json!({ "disabled": true })
        )
        .await
        .status,
        StatusCode::NOT_FOUND
    );
    assert_eq!(
        get(&app, "/api/v1/admin/gift-batches/999/codes")
            .await
            .status,
        StatusCode::NOT_FOUND
    );

    // Đổi thời gian: có giờ, rồi bỏ kết thúc là vĩnh viễn; mã đã phát và quà giữ nguyên.
    let time = format!("{path}/time");
    let r = put(
        &app,
        &time,
        json!({ "from": "2026-12-14 20:00", "until": " 2027-01-31 22:30 " }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let t = get(&app, &path).await.json()["template"].clone();
    assert_eq!(
        (t["from"].clone(), t["until"].clone(), t["xu_khoa"].clone()),
        (
            json!("2026-12-14 20:00"),
            json!("2027-01-31 22:30"),
            json!(500)
        )
    );
    let r = put(&app, &time, json!({ "from": "", "until": null })).await;
    let t = r.json()["template"].clone();
    assert_eq!(
        (t["from"].clone(), t["until"].clone()),
        (Value::Null, Value::Null),
        "{}",
        r.text
    );
    assert_eq!(
        (r.json()["total"].clone(), r.json()["used"].clone()),
        (json!(25), json!(1))
    );
    for v in [
        json!({ "from": "2026-12-14 20:00", "until": "2026-12-14 20:00" }),
        json!({ "until": "14/12/2026 20:00" }),
    ] {
        let r = put(&app, &time, v).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    }
    assert_eq!(
        put(&app, "/api/v1/admin/gift-batches/999/time", json!({}))
            .await
            .status,
        StatusCode::NOT_FOUND
    );
    let logs = get(&app, "/api/v1/admin/logs?action=gift_batch.time")
        .await
        .json()["items"]
        .clone();
    assert!(
        logs.as_array().unwrap().iter().any(|e| e["ok"] == true
            && e.to_string().contains("2027-01-31 22:30")
            && e.to_string().contains("before")),
        "{logs}"
    );

    // Kiểm request.
    let bad = |patch: Value| {
        let mut b = body.clone();
        for (k, v) in patch.as_object().unwrap() {
            if k == "template" {
                for (tk, tv) in v.as_object().unwrap() {
                    b["template"][tk] = tv.clone();
                }
            } else {
                b[k] = v.clone();
            }
        }
        b
    };
    for (b, err) in [
        (bad(json!({ "name": " " })), "Tên lô cần"),
        (bad(json!({ "prefix": "tết" })), "Tiền tố cần"),
        (bad(json!({ "length": 3 })), "Phần ngẫu nhiên cần"),
        (bad(json!({ "count": 0 })), "Số mã cần 1–10000"),
        (bad(json!({ "count": 10001 })), "Số mã cần"),
        (
            bad(json!({ "template": { "title": "" } })),
            "thiếu tiêu đề thư",
        ),
        (
            bad(json!({ "template": { "items": [[999999, 1]] } })),
            "không có vật phẩm 999999",
        ),
        (
            bad(json!({ "template": { "from": "2027-03-01" } })),
            "lúc bắt đầu (from) phải trước lúc kết thúc (until)",
        ),
    ] {
        let r = post(&app, "/api/v1/admin/gift-batches", b).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
        assert!(r.error().contains(err), "{} / {err}", r.error());
    }
    let rows = get(&app, "/api/v1/admin/logs?action=gift_batch.")
        .await
        .json()["items"]
        .clone();
    let actions: Vec<&str> = rows
        .as_array()
        .unwrap()
        .iter()
        .map(|e| e["action"].as_str().unwrap())
        .collect();
    assert!(
        actions.contains(&"gift_batch.create") && actions.contains(&"gift_batch.edit"),
        "{actions:?}"
    );
    assert!(rows
        .as_array()
        .unwrap()
        .iter()
        .any(|e| e["target"] == format!("gift_batch:{bid}")));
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
    // Cả bảng cho ô chọn món: tiền đứng đầu, không giới hạn 50.
    let all = get(&app, "/api/v1/admin/items/all").await.json();
    let all = all.as_array().unwrap();
    let money = all.iter().filter(|i| i["kind"] == "Tiền").count();
    assert_eq!(all.len(), cat.items.len() + money);
    assert_eq!(
        all[..3]
            .iter()
            .map(|i| i["id"].as_u64().unwrap())
            .collect::<Vec<_>>(),
        [40, 41, 42]
    );
    // Nhóm vật phẩm cho rương rơi.
    let groups = get(&app, "/api/v1/admin/items/groups").await.json();
    assert_eq!(groups.as_array().unwrap().len(), cat.item_groups.len());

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
    assert_eq!(
        r.json()["base"]["xuKhoaPercent"],
        cat.ground.xu_khoa_percent
    );
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/events",
        Some(json!({ "xuKhoaPercent": 200 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        get(&app, "/api/v1/admin/events").await.json()["effective"]["xuKhoaPercent"],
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
async fn pvp_preview_reads_both_sides_and_a_draft_of_the_character_rules() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    let id = new_player(store.as_ref(), &cat, "tester01", "LyCongUan").await;
    let app = app_with(
        Shared::with_today(store.clone(), day).with_catalog(cat.clone()),
        None,
    );
    let fake = json!({ "level": 60, "element": 2, "alloc": [0, 100, 50, 80] });
    let r = post(
        &app,
        "/api/v1/admin/sim/pvp",
        json!({ "a": { "characterId": id }, "b": { "player": fake } }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let v = r.json();
    assert_eq!(v["a"]["name"], "LyCongUan");
    assert_eq!(v["b"]["name"], "");
    assert_eq!(v["b"]["level"], 60);
    assert_eq!(v["rules"]["mpMax"], cat.character.mp_max);
    let miss = v["a"]["vs"]["miss"].as_f64().unwrap();
    assert!((0.0..1.0).contains(&miss));
    // Nhân vật cấp 1 đánh cấp 60 nhiều Thân Pháp: hụt nhiều hơn chiều ngược lại.
    assert!(miss > v["b"]["vs"]["miss"].as_f64().unwrap());
    let yin = v["b"]["yin"].as_f64().unwrap();
    assert_eq!(v["b"]["yinRow"], (3.0 * yin).round() as u64);

    // Bản nháp `character` đổi số âm dương mà không lưu.
    let mut draft = serde_json::to_value(&cat.character).unwrap();
    draft["yin_per_sqrt_inner"] = json!(cat.character.yin_per_sqrt_inner * 2.0);
    let r = post(
        &app,
        "/api/v1/admin/sim/pvp",
        json!({ "a": { "characterId": id }, "b": { "player": fake }, "character": draft }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert!((r.json()["b"]["yin"].as_f64().unwrap() - 2.0 * yin).abs() < 1e-9);

    // Bản nháp `elements`: HP mỗi Thể Lực của hệ 2 gấp đôi (nhân vật giả không đồ), tên hệ giữ như đang chạy.
    let mut els = serde_json::to_value(&cat.elements).unwrap();
    let i = cat.elements.iter().position(|e| e.id == 2).unwrap();
    els[i]["hp_per_vitality"] = json!(cat.elements[i].hp_per_vitality * 2);
    els[i]["name"] = json!("Khác");
    let r = post(
        &app,
        "/api/v1/admin/sim/pvp",
        json!({ "a": { "characterId": id }, "b": { "player": fake }, "elements": els }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        r.json()["b"]["maxHp"],
        v["b"]["maxHp"].as_u64().unwrap() * 2
    );
    assert_eq!(r.json()["b"]["elementName"], v["b"]["elementName"]);

    let r = post(
        &app,
        "/api/v1/admin/sim/pvp",
        json!({ "a": {}, "b": { "player": fake } }),
    )
    .await;
    assert_eq!(r.error(), "Cần characterId hay player");
    let r = post(
        &app,
        "/api/v1/admin/sim/pvp",
        json!({ "a": { "characterId": 999_999 }, "b": { "player": fake } }),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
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
        let a = admin_of(shared.clone()).with_data_path(path.to_str().unwrap());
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
    assert_eq!(e["code"], "unauthorized");
    assert!(e.get("data").is_none());
    // Lỗi không do handler (sai method) cũng bọc, mã lỗi theo mã HTTP.
    let r = call(&app, Method::DELETE, "/api/v1/admin/maps", None).await;
    assert_eq!(r.status, StatusCode::METHOD_NOT_ALLOWED);
    assert_eq!(r.raw()["success"], false);
    assert!(!r.error().is_empty());
    assert_eq!(r.code(), "method_not_allowed");
    // Thành công thì không có `code`.
    let r = get(&app, "/api/v1/admin/maps").await;
    assert!(r.raw().get("code").is_none(), "{}", r.text);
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
    // Swagger đăng nhập bằng access token (JWT), không còn Basic hay cookie phiên.
    let schemes = &spec["components"]["securitySchemes"];
    assert_eq!(
        (
            schemes["bearerAuth"]["scheme"].as_str(),
            schemes["bearerAuth"]["bearerFormat"].as_str()
        ),
        (Some("bearer"), Some("JWT"))
    );
    assert!(schemes["basicAuth"].is_null() && schemes["cookieAuth"].is_null());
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
        admin_of(shared_with(Arc::new(MemoryStore::default()))).with_swagger(false),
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
            // Đăng xuất không cần đăng nhập; đăng nhập và làm mới có 401 riêng (sai mật khẩu, refresh token hết dùng).
            assert_eq!(
                codes.contains_key("401"),
                path != "/auth/logout",
                "{method} {path}"
            );
            let public = ["/auth/login", "/auth/refresh", "/auth/logout"].contains(&path.as_str());
            assert_eq!(op["security"] == json!([{}]), public, "{method} {path}");
        }
    }
    ops.sort();
    assert_eq!(ops.len(), 148, "{ops:#?}");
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

async fn delete(app: &Router, path: &str) -> Res {
    call(app, Method::DELETE, path, None).await
}

#[tokio::test]
async fn config_is_checked_previewed_saved_and_survives_a_restart() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    // Bản đi kèm (có [kim_exchange]); sample-world không có.
    let full = |s: Arc<dyn Store>| Shared::with_today(s, day).with_catalog(Catalog::builtin());
    let shared = full(store.clone());
    let app = app_with(shared.clone(), None);
    let before = shared.cat().kim_exchange.clone();
    assert!(before.npc != 0, "sample-world cần [kim_exchange]");

    let r = get(&app, "/api/v1/admin/config").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let keys: Vec<String> = r
        .json()
        .as_array()
        .unwrap()
        .iter()
        .map(|k| k["key"].as_str().unwrap().to_string())
        .collect();
    assert_eq!(keys, game_core::tuning::KEYS);
    assert!(r
        .json()
        .as_array()
        .unwrap()
        .iter()
        .all(|k| k["overridden"] == false && k["version"] == 0));

    // Thử trước: không lưu, không đổi.
    let mut next = serde_json::to_value(&before).unwrap();
    next["xu"] = json!(before.xu + 1000);
    let path = "/api/v1/admin/config/kim_exchange";
    let r = call(
        &app,
        Method::PUT,
        &format!("{path}?dryRun=true"),
        Some(json!({ "value": next, "version": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = r.json();
    assert_eq!(
        (d["applied"].clone(), d["version"].clone()),
        (json!(false), json!(0))
    );
    assert_eq!(d["changes"][0]["path"], "xu", "{d}");
    assert_eq!(shared.cat().kim_exchange, before);
    assert!(store.config_latest().await.unwrap().is_empty());

    // Sai luật: 400 kèm details.problems; dry run thì 200 kèm problems.
    let bad = json!({ "value": { "npc": before.npc, "kim": 0, "xu": 0, "xu_khoa": 0 } });
    let r = call(&app, Method::PUT, path, Some(bad.clone())).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.error().starts_with("Bản sửa có 1 lỗi"), "{}", r.text);
    assert_eq!(r.code(), "config_invalid");
    assert_eq!(r.raw()["details"]["problems"].as_array().unwrap().len(), 1);
    let r = call(&app, Method::PUT, &format!("{path}?dryRun=true"), Some(bad)).await;
    assert_eq!(
        r.json()["problems"].as_array().unwrap().len(),
        1,
        "{}",
        r.text
    );

    // Áp dụng: có hiệu lực ngay, cửa hàng đổi phiên bản, có lịch sử thao tác.
    let shops_before = shared.catalog.shop_version();
    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": next, "version": 0, "note": "Tăng Xu" })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let v1 = r.json()["version"].as_u64().unwrap();
    assert_eq!(r.json()["applied"], true);
    assert_eq!(shared.cat().kim_exchange.xu, before.xu + 1000);
    assert!(shared.catalog.shop_version() > shops_before);
    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": next, "version": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::CONFLICT, "{}", r.text);
    assert_eq!(r.code(), "stale_version");
    let g = get(&app, path).await.json();
    assert_eq!(
        (g["overridden"].clone(), g["version"].clone()),
        (json!(true), json!(v1))
    );
    assert_eq!(g["default"]["xu"], before.xu);
    assert_eq!(g["note"], "Tăng Xu");

    // Khởi động lại trên cùng database: bản sửa còn.
    let again = full(store.clone());
    assert!(again
        .catalog
        .apply_saved(store.as_ref())
        .await
        .unwrap()
        .is_empty());
    assert_eq!(again.cat().kim_exchange.xu, before.xu + 1000);

    // Về mặc định, rồi quay lại bản 1.
    let r = delete(&app, &format!("{path}?version={v1}")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().kim_exchange, before);
    let h = get(&app, &format!("{path}/history")).await.json();
    assert_eq!(h["total"], 2);
    assert_eq!(h["items"][0]["reset"], true);
    let r = post(&app, &format!("{path}/restore/{v1}"), json!({})).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().kim_exchange.xu, before.xu + 1000);
    assert_eq!(
        get(&app, &format!("{path}/history")).await.json()["items"][0]["note"],
        format!("Quay lại phiên bản {v1}")
    );
    assert_eq!(
        get(&app, "/api/v1/admin/config/khong_co").await.status,
        StatusCode::NOT_FOUND
    );
    assert_eq!(
        post(&app, &format!("{path}/restore/999"), json!({}))
            .await
            .status,
        StatusCode::NOT_FOUND
    );

    let logs = get(&app, "/api/v1/admin/logs?limit=50").await.json();
    let actions: Vec<String> = logs["items"]
        .as_array()
        .unwrap()
        .iter()
        .map(|e| e["action"].as_str().unwrap().to_string())
        .collect();
    for a in [
        "config.kim_exchange.set",
        "config.kim_exchange.reset",
        "config.kim_exchange.restore",
    ] {
        assert!(actions.iter().any(|x| x == a), "{actions:?}");
    }

    // Bản đã lưu không còn hợp lệ: khởi động vẫn chạy bằng mặc định và GET /config báo.
    store
        .config_save(game_storage::ConfigVersion {
            id: 0,
            key: "kim_exchange".into(),
            value: Some(r#"{"npc": 999999, "kim": 1, "xu": 1, "xu_khoa": 0}"#.into()),
            at: 1,
            actor: "token".into(),
            note: None,
            base_hash: None,
        })
        .await
        .unwrap();
    let broken = full(store.clone());
    let warnings = broken.catalog.apply_saved(store.as_ref()).await.unwrap();
    assert_eq!(warnings.len(), 1, "{warnings:?}");
    assert_eq!(broken.cat().kim_exchange, before);
    let list = get(&app_with(broken, None), "/api/v1/admin/config")
        .await
        .json();
    let row = list
        .as_array()
        .unwrap()
        .iter()
        .find(|k| k["key"] == "kim_exchange")
        .unwrap()
        .clone();
    assert!(
        row["invalid"][0].as_str().unwrap().contains("999999"),
        "{row}"
    );
}

/// Báo lệch world.toml (docs/rules/admin.md#báo-lệch-worldtoml): lưu bản sửa, "đổi world.toml" (dựng lại server trên
/// cùng store với catalog khác), cờ bật; Giữ bản sửa thì tắt; quay lại bản cũ giữ dấu cũ; về mặc định thì tắt; dòng cũ
/// không có dấu thì `baseUnknown`.
#[tokio::test]
async fn config_flags_a_world_toml_change_after_a_saved_override() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let boot = |cat: Catalog| {
        let s = Shared::with_today(store.clone(), day).with_catalog(cat);
        let warnings = ready(s.catalog.apply_saved(store.as_ref())).unwrap();
        (s, warnings)
    };
    let path = "/api/v1/admin/config/kim_exchange";
    let flags = |v: &Value| (v["defaultChanged"].clone(), v["baseUnknown"].clone());
    let off = (json!(false), json!(false));
    let row_of = |list: Value, key: &str| {
        list.as_array()
            .unwrap()
            .iter()
            .find(|k| k["key"] == key)
            .unwrap()
            .clone()
    };

    let (shared, _) = boot(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let list = get(&app, "/api/v1/admin/config").await.json();
    assert!(
        list.as_array().unwrap().iter().all(|k| flags(k) == off),
        "{list}"
    );
    let before = shared.cat().kim_exchange.clone();
    let mut next = serde_json::to_value(&before).unwrap();
    next["xu"] = json!(before.xu + 1000);
    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": next, "note": "Tăng Xu" })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let v1 = r.json()["version"].as_u64().unwrap();
    assert_eq!(flags(&get(&app, path).await.json()), off);
    // Dòng lưu kèm dấu world.toml lúc lưu.
    let saved = ready(store.config_get(v1)).unwrap().unwrap();
    assert_eq!(saved.base_hash, shared.catalog.default_hash("kim_exchange"));
    assert_eq!(saved.base_hash.as_ref().map(String::len), Some(64));

    // world.toml đổi mục khác: không báo.
    let mut other = Catalog::builtin();
    other.shops[0].rows[0].price += 1;
    let (s2, warnings) = boot(other);
    assert!(warnings.is_empty(), "{warnings:?}");
    assert_eq!(flags(&get(&app_with(s2, None), path).await.json()), off);

    // world.toml đổi đúng mục này: bản sửa vẫn chạy, cờ bật, khởi động có cảnh báo.
    let mut changed = Catalog::builtin();
    changed.kim_exchange.xu_khoa += 7;
    let (s3, warnings) = boot(changed.clone());
    assert_eq!(warnings.len(), 1, "{warnings:?}");
    assert!(warnings[0].contains("kim_exchange"), "{warnings:?}");
    assert_eq!(s3.cat().kim_exchange.xu, before.xu + 1000);
    assert_eq!(
        s3.cat().kim_exchange.xu_khoa,
        before.xu_khoa,
        "chạy bản sửa"
    );
    let app3 = app_with(s3.clone(), None);
    let g = get(&app3, path).await.json();
    assert_eq!(flags(&g), (json!(true), json!(false)), "{g}");
    assert_eq!(g["default"]["xu_khoa"], before.xu_khoa + 7);
    let list = get(&app3, "/api/v1/admin/config").await.json();
    assert_eq!(
        flags(&row_of(list.clone(), "kim_exchange")),
        (json!(true), json!(false))
    );
    assert_eq!(flags(&row_of(list, "shops")), off);

    // So với mặc định = thử về mặc định: thấy ô world.toml mới.
    let d = call(&app3, Method::DELETE, &format!("{path}?dryRun=true"), None)
        .await
        .json();
    let paths: Vec<&str> = d["changes"]
        .as_array()
        .unwrap()
        .iter()
        .map(|c| c["path"].as_str().unwrap())
        .collect();
    assert_eq!(paths, ["xu", "xu_khoa"], "{d}");

    // Giữ bản sửa: dry run không cần ghi chú, áp dụng thì cần.
    let keep = format!("{path}/keep");
    let r = post(
        &app3,
        &format!("{keep}?dryRun=true"),
        json!({ "version": v1 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["applied"], false);
    assert!(
        r.json()["changes"].as_array().unwrap().is_empty(),
        "{}",
        r.text
    );
    let r = post(&app3, &keep, json!({ "version": v1, "note": "  " })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(
        r.error().starts_with("Giữ bản sửa cần ghi chú"),
        "{}",
        r.text
    );
    let r = post(&app3, &keep, json!({ "version": v1 + 99, "note": "x" })).await;
    assert_eq!(r.status, StatusCode::CONFLICT, "{}", r.text);
    let r = post(&app3, &keep, json!({ "version": v1, "note": "Giữ giá Xu" })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let v2 = r.json()["version"].as_u64().unwrap();
    let g = get(&app3, path).await.json();
    assert_eq!(flags(&g), off, "{g}");
    assert_eq!(g["value"]["xu"], before.xu + 1000);
    assert_eq!(
        g["value"]["xu_khoa"], before.xu_khoa,
        "giữ đúng bản đang chạy"
    );
    assert_eq!(g["note"], "Giữ giá Xu");
    assert_eq!(
        ready(store.config_get(v2)).unwrap().unwrap().base_hash,
        s3.catalog.default_hash("kim_exchange")
    );
    // Khởi động lại trên world.toml mới: hết cảnh báo.
    assert!(boot(changed.clone()).1.is_empty());

    // Quay lại bản 1 giữ dấu của bản 1 (làm trên world.toml cũ): cờ bật lại.
    let r = post(&app3, &format!("{path}/restore/{v1}"), json!({})).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        flags(&get(&app3, path).await.json()),
        (json!(true), json!(false))
    );
    // Sửa tiếp bản đang lệch (một ô) không tắt cờ: các ô khác vẫn là số của world.toml cũ.
    let mut edited = get(&app3, path).await.json()["value"].clone();
    edited["xu"] = json!(before.xu + 2000);
    let r = call(
        &app3,
        Method::PUT,
        path,
        Some(json!({ "value": edited, "note": "Sửa tiếp" })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        flags(&get(&app3, path).await.json()),
        (json!(true), json!(false)),
        "sửa tiếp giữ dấu cũ"
    );

    // Về mặc định: cờ tắt; không còn bản sửa để giữ.
    let r = delete(&app3, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(flags(&get(&app3, path).await.json()), off);
    assert_eq!(s3.cat().kim_exchange, changed.kim_exchange);
    let r = post(&app3, &keep, json!({ "note": "x" })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.error().contains("đang chạy mặc định"), "{}", r.text);

    let logs = get(&app3, "/api/v1/admin/logs?limit=50").await.json();
    assert!(
        logs["items"]
            .as_array()
            .unwrap()
            .iter()
            .any(|e| e["action"] == "config.kim_exchange.keep"),
        "{logs}"
    );

    // Dòng lưu trước migration 0041 (không có dấu): không biết gốc, không báo lệch.
    ready(store.config_save(game_storage::ConfigVersion {
        id: 0,
        key: "kim_exchange".into(),
        value: Some(next.to_string()),
        at: 1,
        actor: "token".into(),
        note: None,
        base_hash: None,
    }))
    .unwrap();
    let (s4, warnings) = boot(changed);
    assert!(warnings.is_empty(), "{warnings:?}");
    let app4 = app_with(s4, None);
    assert_eq!(
        flags(&get(&app4, path).await.json()),
        (json!(false), json!(true))
    );
    // Giữ bản sửa ghi dấu cho dòng đó.
    let r = post(&app4, &keep, json!({ "note": "Ghi dấu" })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(flags(&get(&app4, path).await.json()), off);
}

#[tokio::test]
async fn drops_list_mobs_and_preview_the_running_table_against_a_draft() {
    let shared = shared_with(Arc::new(MemoryStore::default()));
    let app = app_with(shared.clone(), None);
    let cat = shared.cat();
    let mob = cat
        .mobs
        .iter()
        .find(|m| !m.drops.is_empty())
        .unwrap()
        .clone();

    let r = get(&app, "/api/v1/admin/config/drops/mobs").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let list = r.json();
    assert_eq!(list.as_array().unwrap().len(), cat.mobs.len());
    let row = list
        .as_array()
        .unwrap()
        .iter()
        .find(|m| m["id"] == mob.id)
        .unwrap()
        .clone();
    assert_eq!(row["overridden"], false);
    assert_eq!(row["drops"][0]["item"], mob.drops[0].item);
    assert_eq!(row["drops"][0]["name"], cat.item_name(mob.drops[0].item));

    let r = get(
        &app,
        &format!("/api/v1/admin/config/drops/preview?mob={}", mob.id),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    let want = game_core::ground::expect(&cat, &mob, shared.events.rates());
    assert_eq!(p["current"]["items"].as_f64().unwrap(), want.items);
    assert_eq!(p["current"]["rows"][0]["source"], "mob");
    assert!(p["draft"].is_null());

    // Bản nháp: quái này rơi 100% món của nó, số lượng 3.
    let item = mob.drops[0].item;
    let draft = json!({ "mob": mob.id, "draft": { "mob_drops": { mob.id.to_string(): [{ "item": item, "qty": 3, "chance": 1.0 }] } } });
    let r = post(&app, "/api/v1/admin/config/drops/preview", draft).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = &r.json()["draft"];
    assert_eq!(d["rows"][0]["chance"], 1.0);
    assert!(d["items"].as_f64().unwrap() >= 3.0, "{d}");
    // Bản nháp chưa lưu: bản đang chạy không đổi.
    assert_eq!(shared.cat().mob(mob.id).unwrap().drops, mob.drops);

    let bad = json!({ "mob": mob.id, "draft": { "mob_drops": { mob.id.to_string(): [{ "item": item, "qty": 3, "chance": 2.0 }] } } });
    let r = post(&app, "/api/v1/admin/config/drops/preview", bad).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(
        r.raw()["details"]["problems"][0]
            .as_str()
            .unwrap()
            .contains("chance"),
        "{}",
        r.text
    );
    assert_eq!(
        get(&app, "/api/v1/admin/config/drops/preview?mob=999999")
            .await
            .status,
        StatusCode::NOT_FOUND
    );

    // Lưu thật thì danh sách quái báo đã sửa.
    let value = json!({ mob.id.to_string(): [{ "item": item, "qty": 3, "chance": 1.0 }] });
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/mob_drops",
        Some(json!({ "value": value })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let list = get(&app, "/api/v1/admin/config/drops/mobs").await.json();
    let row = list
        .as_array()
        .unwrap()
        .iter()
        .find(|m| m["id"] == mob.id)
        .unwrap()
        .clone();
    assert_eq!(
        (row["overridden"].clone(), row["drops"][0]["qty"].clone()),
        (json!(true), json!(3))
    );
    assert_eq!(row["defaultDrops"][0]["qty"], mob.drops[0].qty);
}

/// docs/rules/luyen-nguc.md#bảng-rơi-riêng: bảng rơi riêng của Luyện Ngục qua bản nháp xem trước và qua lưu thật; quái
/// ngoài không đổi, danh sách quái báo bậc của bảng riêng.
#[tokio::test]
async fn luyen_nguc_own_drop_bands_preview_and_save() {
    let shared =
        Shared::with_today(Arc::new(MemoryStore::default()), day).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let cat = shared.cat();
    let ln = cat
        .mobs
        .iter()
        .find(|m| game_core::luyen_nguc::floor_mob(&cat, m.id))
        .unwrap()
        .clone();
    let outside = cat
        .mobs
        .iter()
        .find(|m| {
            !m.boss
                && !game_core::luyen_nguc::floor_mob(&cat, m.id)
                && game_core::ground::band(&cat, m.level).is_some()
        })
        .unwrap()
        .clone();
    let stone = cat.items.iter().find(|i| i.stone > 0).unwrap().id;
    let mut value = serde_json::to_value(&cat.luyen_nguc).unwrap();
    // world.toml có sẵn bảng rương riêng của Luyện Ngục; bản nháp thay bằng một bậc kiểu dòng cũ.
    assert!(value["drop_bands"]
        .as_array()
        .is_some_and(|a| !a.is_empty()));
    value["drop_bands"] = json!([{ "min_level": ln.level, "max_level": ln.level,
        "rolls": [{ "chance": 0.25, "items": [stone], "min": 1, "max": 1, "quality": 0, "unlocked": 1.0 }] }]);
    let band_rows = |p: &Value| -> Vec<Value> {
        p["rows"]
            .as_array()
            .unwrap()
            .iter()
            .filter(|r| r["source"] == "band")
            .cloned()
            .collect()
    };

    let path = "/api/v1/admin/config/drops/preview";
    let r = post(
        &app,
        path,
        json!({ "mob": ln.id, "draft": { "luyen_nguc": value } }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    assert!(band_rows(&p["current"]).len() > 1, "{}", p["current"]);
    let rows = band_rows(&p["draft"]);
    assert_eq!(rows.len(), 1, "{}", p["draft"]);
    assert_eq!(
        (
            rows[0]["chance"].clone(),
            rows[0]["unlocked"].clone(),
            rows[0]["items"][0]["id"].clone()
        ),
        (json!(0.25), json!(1.0), json!(stone))
    );
    assert_eq!(p["draft"]["band"], json!([ln.level, ln.level]));
    let r = post(
        &app,
        path,
        json!({ "mob": outside.id, "draft": { "luyen_nguc": value } }),
    )
    .await;
    let p = r.json();
    assert_eq!(band_rows(&p["draft"]), band_rows(&p["current"]));

    let mut bad = value.clone();
    bad["drop_bands"][0]["rolls"][0]["chance"] = json!(2.0);
    let r = post(
        &app,
        path,
        json!({ "mob": ln.id, "draft": { "luyen_nguc": bad } }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(
        r.raw()["details"]["problems"][0]
            .as_str()
            .unwrap()
            .contains("luyen_nguc.drop_bands"),
        "{}",
        r.text
    );

    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/luyen_nguc",
        Some(json!({ "value": value })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().luyen_nguc.drop_bands.len(), 1);
    let list = get(&app, "/api/v1/admin/config/drops/mobs").await.json();
    let band_of = |id: u32| {
        list.as_array()
            .unwrap()
            .iter()
            .find(|m| m["id"] == id)
            .unwrap()["band"]
            .clone()
    };
    assert_eq!(band_of(ln.id), json!([ln.level, ln.level]));
    let b = game_core::ground::band(&cat, outside.level).unwrap();
    assert_eq!(band_of(outside.id), json!([b.min_level, b.max_level]));
}

/// Boss `drop_one`: dòng "không rơi gì" (`none`) và phần không khóa (`unlocked`) đi qua bản nháp, lưu, danh sách quái.
#[tokio::test]
async fn drop_one_none_weight_and_unlocked_shares_preview_and_save() {
    let shared = shared_with(Arc::new(MemoryStore::default())).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let cat = shared.cat();
    let boss = cat.mobs.iter().find(|m| m.drop_one).unwrap().clone();
    let item = boss
        .drops
        .iter()
        .find(|d| game_core::wallet::Currency::of_item(d.item).is_none())
        .unwrap()
        .item;
    let row_of = |list: &Value| {
        list.as_array()
            .unwrap()
            .iter()
            .find(|m| m["id"] == boss.id)
            .unwrap()
            .clone()
    };
    let row = row_of(&get(&app, "/api/v1/admin/config/drops/mobs").await.json());
    assert_eq!(
        (
            row["dropOne"].clone(),
            row["none"].clone(),
            row["defaultNone"].clone()
        ),
        (json!(true), json!(0.0), json!(0.0))
    );
    let p = get(
        &app,
        &format!("/api/v1/admin/config/drops/preview?mob={}", boss.id),
    )
    .await
    .json();
    assert_eq!(
        (
            p["current"]["none"].clone(),
            p["current"]["nothing"].clone()
        ),
        (json!(0.0), json!(0.0))
    );

    // Một món 1 phần, không rơi gì 3 phần: 25% ra món, một nửa số đó không khóa.
    let value = json!({ boss.id.to_string(): { "drops": [{ "item": item, "qty": 1, "chance": 0.25, "unlocked": 0.5 }], "none": 0.75 } });
    let r = post(
        &app,
        "/api/v1/admin/config/drops/preview",
        json!({ "mob": boss.id, "draft": { "mob_drops": value } }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = &r.json()["draft"];
    assert_eq!(d["none"], 0.75);
    assert_eq!(d["nothing"], 0.75);
    assert_eq!(d["anyItem"], 0.25);
    assert_eq!(d["unlockedItems"], 0.125);
    assert_eq!(d["rows"][0]["unlocked"], 0.5);

    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/mob_drops",
        Some(json!({ "value": value })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().mob(boss.id).unwrap().drop_none, 0.75);
    let row = row_of(&get(&app, "/api/v1/admin/config/drops/mobs").await.json());
    assert_eq!(
        (
            row["overridden"].clone(),
            row["none"].clone(),
            row["drops"][0]["unlocked"].clone()
        ),
        (json!(true), json!(0.75), json!(0.5))
    );
    let got = get(&app, "/api/v1/admin/config/mob_drops").await.json();
    assert_eq!(
        got["value"][boss.id.to_string()],
        value[boss.id.to_string()],
        "{got}"
    );

    // Tiền không có khóa hay không khóa; "không rơi gì" chỉ cho quái `drop_one`.
    let other = cat.mobs.iter().find(|m| !m.drop_one).unwrap();
    for bad in [
        json!({ boss.id.to_string(): [{ "item": game_core::wallet::MONEY_XU, "qty": 1, "chance": 1.0, "unlocked": 0.5 }] }),
        json!({ other.id.to_string(): { "drops": [], "none": 0.5 } }),
    ] {
        let r = call(
            &app,
            Method::PUT,
            "/api/v1/admin/config/mob_drops",
            Some(json!({ "value": bad })),
        )
        .await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    }
}

#[tokio::test]
async fn shop_edits_warn_on_big_price_jumps_and_list_npcs() {
    let shared =
        Shared::with_today(Arc::new(MemoryStore::default()), day).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let npcs = get(&app, "/api/v1/admin/config/shops/npcs").await.json();
    assert!(
        npcs.as_array()
            .unwrap()
            .iter()
            .any(|n| n["id"] == 106 && n["shops"].as_u64().unwrap() >= 3),
        "{npcs}"
    );

    let cfg = get(&app, "/api/v1/admin/config/shops").await.json();
    let mut shops = cfg["value"].clone();
    let old = shops[0]["rows"][0]["price"].as_u64().unwrap();
    shops[0]["rows"][0]["price"] = json!(old * 3);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/shops?dryRun=true",
        Some(json!({ "value": shops })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let w = r.json()["warnings"].clone();
    assert_eq!(w.as_array().unwrap().len(), 1, "{w}");
    assert!(w[0].as_str().unwrap().contains("300%"), "{w}");
    assert_eq!(r.json()["changes"][0]["after"], old * 3);

    let items = get(
        &app,
        &format!("/api/v1/admin/items?ids={}", shops[0]["rows"][0]["item"]),
    )
    .await
    .json();
    assert_eq!(items.as_array().unwrap().len(), 1);
    assert!(items[0]["sell"].as_u64().is_some());
}

#[tokio::test]
async fn events_have_a_saved_base_and_a_schedule_that_takes_the_largest_value() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let now = (shared.clock)();
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/events",
        Some(json!({ "expPercent": 150, "version": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let v1 = r.json()["version"].as_u64().unwrap();
    assert_eq!(r.json()["effective"]["expPercent"], 150);

    // Sự kiện đang trong giờ: lớn nhất của mức gốc và sự kiện.
    let ev = json!({ "name": "Cuối tuần", "startMs": now - 60_000, "endMs": now + 3_600_000, "expPercent": 120, "xuKhoaPercent": 300, "version": v1 });
    let r = post(&app, "/api/v1/admin/events/schedule", ev).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let e = r.json();
    assert_eq!(
        (
            e["effective"]["expPercent"].clone(),
            e["effective"]["xuKhoaPercent"].clone()
        ),
        (json!(150), json!(300))
    );
    assert_eq!(e["schedule"][0]["status"], "active");
    assert_eq!(e["schedule"][0]["summary"], "Xu khóa ×3, EXP ×1,2");
    assert_eq!(shared.events.rates().xu_khoa_percent, 300);
    assert_eq!(shared.events.exp_percent(), 150);
    let id = e["schedule"][0]["id"].as_u64().unwrap();

    // Sai giờ, version cũ.
    let bad = json!({ "name": "x", "startMs": now, "endMs": now - 1, "dropPercent": 200 });
    let r = post(&app, "/api/v1/admin/events/schedule", bad).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.error().contains("sau lúc bắt đầu"), "{}", r.text);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/events",
        Some(json!({ "dropPercent": 200, "version": v1 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::CONFLICT);

    // Khởi động lại trên cùng database: còn nguyên.
    let again = shared_with(store.clone());
    assert!(again.apply_saved().await.unwrap().is_empty());
    assert_eq!(again.events.config().base.exp_percent, 150);
    assert_eq!(again.events.config().schedule.len(), 1);

    let r = delete(&app, &format!("/api/v1/admin/events/schedule/{id}")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        r.json()["effective"]["xuKhoaPercent"],
        Catalog::sample().ground.xu_khoa_percent
    );
    assert_eq!(
        delete(&app, "/api/v1/admin/events/schedule/999")
            .await
            .status,
        StatusCode::NOT_FOUND
    );
    let logs = get(&app, "/api/v1/admin/logs?limit=20").await.json();
    let actions: Vec<String> = logs["items"]
        .as_array()
        .unwrap()
        .iter()
        .map(|e| e["action"].as_str().unwrap().to_string())
        .collect();
    for a in [
        "events.set",
        "events.schedule.add",
        "events.schedule.delete",
    ] {
        assert!(actions.iter().any(|x| x == a), "{actions:?}");
    }
}

fn battle_row(
    id: i64,
    mob: &game_core::data::MobDef,
    at: u64,
    drops: &[game_core::ground::Drop],
) -> game_storage::BattleRow {
    game_storage::BattleRow {
        id: 0,
        at,
        character_id: id,
        mob_id: mob.id,
        spawn: 1,
        map: 1,
        level: mob.level,
        mob_level: mob.level,
        result: game_storage::RESULT_WON,
        turns: 3,
        ms: 9_000,
        exp: 10,
        xu: 5,
        drops: drops
            .iter()
            .map(|d| game_storage::DropRow {
                item: d.item_id,
                qty: d.qty,
                quality: d.quality,
                unlocked: d.unlocked,
            })
            .collect(),
        rolled: true,
        drop_percent: 100,
        xu_khoa_percent: 100,
        auto: None,
        pace: None,
    }
}

fn history_clock() -> u64 {
    1_800_000_000_000
}

#[tokio::test]
async fn history_lists_battles_and_items_and_drop_stats_match_the_table() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = Shared::with_today(store.clone(), day)
        .with_catalog(Catalog::builtin())
        .with_clock(history_clock);
    let app = app_with(shared.clone(), None);
    let cat = shared.cat();
    let id = new_player(store.as_ref(), &cat, "lichsu1", "LichSu").await;
    let now = history_clock();
    // Quái có bảng nhóm cấp, ưu tiên quái có cả rơi riêng.
    let banded =
        |m: &&game_core::data::MobDef| !m.boss && game_core::ground::band(&cat, m.level).is_some();
    let mob = cat
        .mobs
        .iter()
        .filter(banded)
        .max_by_key(|m| m.drops.len())
        .unwrap()
        .clone();
    let rates = game_core::ground::Rates {
        xu_khoa_percent: 100,
        drop_percent: 100,
    };
    let mut rng = game_core::rng::Rng::new(7);
    let rows: Vec<_> = (0..3000)
        .map(|i| {
            let d = game_core::ground::roll_with(&cat, &mob, &mut rng, rates);
            battle_row(id, &mob, now - 1000 - i, &d)
        })
        .collect();
    // Một quái khác không bao giờ ra gì: lệch.
    let other = cat
        .mobs
        .iter()
        .find(|m| !m.boss && m.id != mob.id && game_core::ground::band(&cat, m.level).is_some())
        .unwrap()
        .clone();
    let empty: Vec<_> = (0..500)
        .map(|i| battle_row(id, &other, now - 5000 - i, &[]))
        .collect();
    let mut old = battle_row(id, &mob, now - 30 * 86_400_000, &[]);
    old.result = game_storage::RESULT_LOST;
    store
        .history_write(game_storage::HistoryBatch {
            battles: [rows, empty, vec![old]].concat(),
            ..Default::default()
        })
        .await
        .unwrap();

    let r = get(&app, &format!("/api/v1/admin/players/{id}/battles?limit=2")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    assert_eq!(
        (p["total"].clone(), p["limit"].clone()),
        (json!(3501), json!(2))
    );
    assert_eq!(p["items"][0]["mobName"], mob.name);
    assert_eq!(p["items"][0]["result"], "won");
    assert_eq!(
        get(&app, "/api/v1/admin/players/999999/battles")
            .await
            .status,
        StatusCode::NOT_FOUND
    );

    let r = get(&app, "/api/v1/admin/stats/drops?days=7").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let s = r.json();
    assert_eq!(
        s["battles"], 3500,
        "trận thua và trận cũ hơn 7 ngày không tính"
    );
    let by_mob = s["byMob"].as_array().unwrap();
    let g = by_mob.iter().find(|g| g["mob"] == mob.id).unwrap();
    assert_eq!(g["battles"], 3000);
    // Rơi thật bốc bằng đúng luật nên kỳ vọng khớp: so nhiều món cùng lúc thì vài món lọt khoảng 95% là chuyện
    // thường, nên test cho phép tới 4 sai số chuẩn (seed cố định).
    for it in g["items"].as_array().unwrap() {
        let f = |k: &str| it[k].as_f64().unwrap();
        let se = (f("high") - f("actual")) / 1.96;
        assert!(
            (f("actual") - f("expected")).abs() <= 4.0 * se + 1e-9,
            "{it}"
        );
        assert!(f("expected") > 0.0, "{it}");
    }
    let ok = g["items"]
        .as_array()
        .unwrap()
        .iter()
        .filter(|it| it["ok"] == true)
        .count();
    assert!(ok * 10 >= g["items"].as_array().unwrap().len() * 8, "{g}");
    let g = by_mob.iter().find(|g| g["mob"] == other.id).unwrap();
    assert!(
        g["items"]
            .as_array()
            .unwrap()
            .iter()
            .any(|it| it["ok"] == false),
        "{g}"
    );
    assert!(!s["byBand"].as_array().unwrap().is_empty());
    let r = get(
        &app,
        &format!("/api/v1/admin/stats/drops?days=7&mobs={}", other.id),
    )
    .await;
    assert_eq!(r.json()["battles"], 500);
    assert_eq!(
        get(&app, "/api/v1/admin/stats/drops?days=0").await.status,
        StatusCode::BAD_REQUEST
    );
    assert_eq!(
        get(&app, "/api/v1/admin/stats/drops?days=9999")
            .await
            .status,
        StatusCode::BAD_REQUEST
    );

    let item = |qty: i64, source: &str| game_storage::ItemRow {
        id: 0,
        at: now,
        character_id: id,
        item_id: game_core::wallet::MONEY_XU,
        qty,
        source: source.into(),
        roll: 0,
        quality: 0,
        plus: 0,
        element: None,
        locked: None,
        balance_after: 100,
        term: Default::default(),
    };
    store
        .history_write(game_storage::HistoryBatch {
            items: vec![item(-50, "shop"), item(20, "sell"), item(5, "shop")],
            ..Default::default()
        })
        .await
        .unwrap();
    let r = get(
        &app,
        &format!("/api/v1/admin/players/{id}/items?source=shop"),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    assert_eq!(p["total"], 2);
    assert_eq!(p["items"][0]["qty"], 5, "mới nhất trước");
    assert_eq!(p["items"][0]["name"], "Xu", "tiền có tên như trong game");
    let r = get(
        &app,
        &format!("/api/v1/admin/players/{id}/items?source=khong-co"),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    let r = get(&app, "/api/v1/admin/history/sources").await;
    assert!(r.json()["sources"]
        .as_array()
        .unwrap()
        .contains(&json!("admin")));
    assert_eq!(r.json()["recorder"]["keepDays"], 60);
}

#[tokio::test]
async fn drops_curve_and_toml_export_follow_the_running_config() {
    let shared =
        Shared::with_today(Arc::new(MemoryStore::default()), day).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let cat = shared.cat();

    let r = get(&app, "/api/v1/admin/config/export").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert!(r.json()["toml"]
        .as_str()
        .unwrap()
        .contains("Không có mục nào"));
    assert_eq!(r.json()["keys"], json!([]));

    let mut bands = serde_json::to_value(&cat.drop_bands).unwrap();
    // Bảng world.toml kiểu rương: Rương đồ của nhóm đầu ra một nửa (world.toml chủ game chọn, admin production 12/12: luôn ra).
    assert_eq!(bands[0]["chests"][0]["chance"], json!(1.0));
    bands[0]["chests"][0]["chance"] = json!(0.5);
    let r = post(
        &app,
        "/api/v1/admin/config/drops/curve",
        json!({ "draft": { "drop_bands": bands } }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let rows = r.json();
    let rows = rows.as_array().unwrap();
    assert_eq!(rows.len(), cat.mobs.iter().filter(|m| !m.boss).count());
    assert!(rows
        .windows(2)
        .all(|w| w[0]["level"].as_u64() <= w[1]["level"].as_u64()));
    assert!(rows.iter().all(|r| r["draft"].is_object()));
    let r = post(&app, "/api/v1/admin/config/drops/curve", json!({})).await;
    assert!(r.json()[0]["draft"].is_null());

    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/drop_bands",
        Some(json!({ "value": bands, "version": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = get(&app, "/api/v1/admin/config/export").await;
    let t = r.json()["toml"].as_str().unwrap().to_string();
    assert!(t.contains("[[drop_band]]"), "{t}");
    assert!(t.contains("chests"), "{t}");
    assert_eq!(r.json()["keys"], json!(["drop_bands"]));
}

#[tokio::test]
async fn players_filter_by_element_money_lock_device_ip_and_clan() {
    use game_core::device::{DeviceReport, Platform};
    use game_core::history::{LoginChannel, LoginResult};
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let cat = shared.cat();
    let a = new_player(store.as_ref(), &cat, "locmoi_a", "MoiAn").await;
    let b = new_player(store.as_ref(), &cat, "locmoi_b", "MoiBinh").await;
    for (id, element, xu, kim, gold) in [(a, 1u8, 500u64, 10u64, 0u64), (b, 4, 9_000, 3, 7)] {
        store
            .update_player(
                id,
                Box::new(move |p| {
                    p.character.element = element;
                    p.character.xu = xu;
                    p.character.kim = kim;
                    p.character.gold_bar = gold;
                }),
            )
            .await
            .unwrap();
    }
    let now = game_core::common::time::now_ms();
    store.lock("locmoi_b", u64::MAX, "test").await.unwrap();
    let report = DeviceReport {
        platform: Platform::Ios,
        ..Default::default()
    };
    store.device_save(a, &report, now).await.unwrap();
    let login = |user: &str, result: LoginResult, ip: &str| game_storage::LoginRow {
        id: 0,
        at: now,
        username: user.into(),
        channel: LoginChannel::Game,
        result,
        ip: ip.into(),
        protocol: Some(5),
        session: None,
        character_id: None,
        character_name: None,
        entered_at: None,
        ended_at: None,
        end_reason: None,
        end_note: None,
        device: None,
    };
    store
        .history_write(game_storage::HistoryBatch {
            logins: vec![
                login("locmoi_a", LoginResult::Ok, "10.1.1.1"),
                login("locmoi_b", LoginResult::Wrong, "10.1.1.1"),
                login("locmoi_b", LoginResult::Ok, "10.2.2.2"),
            ],
            ..Default::default()
        })
        .await
        .unwrap();

    let names = |r: &Res| -> Vec<String> {
        r.json()["items"]
            .as_array()
            .unwrap()
            .iter()
            .map(|i| i["name"].as_str().unwrap().to_string())
            .collect()
    };
    for (query, want) in [
        ("element=4", vec!["MoiBinh"]),
        ("minXu=1000", vec!["MoiBinh"]),
        ("maxKim=5", vec!["MoiBinh"]),
        ("minGoldBar=1", vec!["MoiBinh"]),
        ("maxGoldBar=0", vec!["MoiAn"]),
        ("locked=true", vec!["MoiBinh"]),
        ("locked=false", vec!["MoiAn"]),
        ("platform=ios", vec!["MoiAn"]),
        ("platform=unknown", vec!["MoiBinh"]),
        ("ip=10.1.1.1", vec!["MoiAn"]),
        ("ip=10.2.2.2", vec!["MoiBinh"]),
        ("clan=none", vec!["MoiAn", "MoiBinh"]),
        ("clan=any", Vec::<&str>::new()),
        ("clan=1&online=false", Vec::<&str>::new()),
        ("sort=xu", vec!["MoiBinh", "MoiAn"]),
        ("sort=-kim", vec!["MoiBinh", "MoiAn"]),
        ("sort=goldBar", vec!["MoiBinh", "MoiAn"]),
    ] {
        let r = get(&app, &format!("/api/v1/admin/players?q=moi&{query}")).await;
        assert_eq!(
            (r.status, names(&r)),
            (
                StatusCode::OK,
                want.iter().map(|s| s.to_string()).collect::<Vec<_>>()
            ),
            "{query}: {}",
            r.text
        );
    }
    let r = get(&app, "/api/v1/admin/players?q=moi&sort=xu").await;
    let row = &r.json()["items"][0];
    assert_eq!(
        (
            &row["element"],
            &row["xu"],
            &row["kim"],
            &row["goldBar"],
            &row["locked"],
            &row["platform"]
        ),
        (
            &json!(4),
            &json!(9_000),
            &json!(3),
            &json!(7),
            &json!(true),
            &json!("unknown")
        ),
        "{row}"
    );
    assert_eq!(r.json()["items"][1]["platform"], "ios");
    assert_eq!(row["clanName"], Value::Null);
    for bad in [
        "element=3",
        "platform=beos",
        "minXu=9&maxXu=1",
        "clan=abc",
        "sort=-tien",
    ] {
        let r = get(&app, &format!("/api/v1/admin/players?{bad}")).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{bad}: {}", r.text);
    }
}

#[test]
fn narrowing_two_id_sets_keeps_the_meaning_of_both() {
    let n = |a: (Vec<i64>, bool), b: (Vec<i64>, bool)| {
        let (mut v, out) = super::view::narrow(Some(a), b);
        v.sort();
        (v, out)
    };
    assert_eq!(
        n((vec![1, 2, 3], false), (vec![2, 3, 4], false)),
        (vec![2, 3], false)
    );
    assert_eq!(
        n((vec![1, 2, 3], false), (vec![2], true)),
        (vec![1, 3], false)
    );
    assert_eq!(
        n((vec![2], true), (vec![1, 2, 3], false)),
        (vec![1, 3], false)
    );
    assert_eq!(n((vec![1], true), (vec![2], true)), (vec![1, 2], true));
}

#[tokio::test]
async fn players_market_and_logs_can_be_filtered_and_sorted() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let cat = shared.cat();
    let a = new_player(store.as_ref(), &cat, "locloc_a", "LocAn").await;
    let b = new_player(store.as_ref(), &cat, "locloc_b", "LocBinh").await;
    let item = cat.items[0].id;
    for (id, level) in [(a, 12), (b, 30)] {
        store
            .update_player(
                id,
                Box::new(move |p| {
                    p.character.level = level;
                    p.character.xu = 1_000_000;
                    p.bag = vec![game_core::model::BagItem {
                        slot: 0,
                        item_id: item,
                        qty: 1,
                        ..Default::default()
                    }];
                }),
            )
            .await
            .unwrap();
    }

    let total = |r: &Res| r.json()["total"].as_u64().unwrap();
    let names = |r: &Res| -> Vec<String> {
        r.json()["items"]
            .as_array()
            .unwrap()
            .iter()
            .map(|i| i["name"].as_str().unwrap().to_string())
            .collect()
    };
    let r = get(&app, "/api/v1/admin/players?q=loc&minLevel=20").await;
    assert_eq!(
        (r.status, names(&r)),
        (StatusCode::OK, vec!["LocBinh".to_string()]),
        "{}",
        r.text
    );
    let r = get(&app, "/api/v1/admin/players?q=loc&sort=level").await;
    assert_eq!(names(&r), ["LocBinh", "LocAn"]);
    let r = get(&app, "/api/v1/admin/players?q=loc&sort=-level").await;
    assert_eq!(names(&r), ["LocAn", "LocBinh"]);
    let r = get(&app, "/api/v1/admin/players?q=loc&online=true").await;
    assert_eq!(total(&r), 0);
    let r = get(&app, "/api/v1/admin/players?q=loc&online=false").await;
    assert_eq!(total(&r), 2);
    let r = get(&app, "/api/v1/admin/players?minLevel=9&maxLevel=3").await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);

    // Hai tin: An bán 5.000, Bình bán 9.000.
    let now = game_core::common::time::now_ms();
    for (id, price) in [(a, 5_000), (b, 9_000)] {
        store
            .market_list(&cat, id, 0, 1, price, game_core::wallet::Currency::Xu, now)
            .await
            .unwrap()
            .unwrap();
    }
    let sellers = |r: &Res| -> Vec<String> {
        r.json()["items"]
            .as_array()
            .unwrap()
            .iter()
            .map(|i| i["seller"].as_str().unwrap().to_string())
            .collect()
    };
    let r = get(&app, "/api/v1/admin/market/listings").await;
    assert_eq!(sellers(&r), ["LocBinh", "LocAn"], "mới nhất trước");
    assert_eq!(r.json()["items"][0]["currency"], "xu");
    let r = get(&app, "/api/v1/admin/market/listings?currency=kim").await;
    assert_eq!(total(&r), 0, "chưa có tin Kim");
    let r = get(&app, "/api/v1/admin/market/listings?currency=xu").await;
    assert_eq!(total(&r), 2);
    let r = get(&app, "/api/v1/admin/market/listings?currency=vang").await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    let r = get(&app, "/api/v1/admin/market/listings?sort=price").await;
    assert_eq!(sellers(&r), ["LocAn", "LocBinh"]);
    let r = get(&app, "/api/v1/admin/market/listings?minPrice=6000").await;
    assert_eq!(sellers(&r), ["LocBinh"]);
    let r = get(
        &app,
        &format!("/api/v1/admin/market/listings?seller={}", urlenc("loca")),
    )
    .await;
    assert_eq!(sellers(&r), ["LocAn"], "{}", r.text);
    let r = get(
        &app,
        &format!("/api/v1/admin/market/listings?item={}&expired=false", item),
    )
    .await;
    assert_eq!(total(&r), 2);
    let r = get(&app, "/api/v1/admin/market/listings?expired=true").await;
    assert_eq!(total(&r), 0);
    let r = get(&app, "/api/v1/admin/market/listings?minPrice=9&maxPrice=1").await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);

    // Lịch sử: một lệnh thành công, một lệnh bị từ chối.
    let r = patch(
        &app,
        &format!("/api/v1/admin/players/{a}"),
        json!({ "xu": 7 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = patch(&app, &format!("/api/v1/admin/players/{b}"), json!({})).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    let r = get(&app, "/api/v1/admin/logs?action=player.&ok=false").await;
    assert_eq!(total(&r), 1, "{}", r.text);
    assert_eq!(r.json()["items"][0]["target"], format!("character:{b}"));
    let r = get(&app, &format!("/api/v1/admin/logs?target=character:{a}")).await;
    assert_eq!(total(&r), 1);
    let r = get(&app, "/api/v1/admin/logs?actor=quantri&action=player.edit").await;
    assert_eq!(total(&r), 2, "{}", r.text);
    // Như PostgreSQL (`like_prefix`): không phân biệt hoa thường.
    let r = get(&app, "/api/v1/admin/logs?actor=QUANTRI&action=Player.Edit").await;
    assert_eq!(total(&r), 2, "{}", r.text);
    let r = get(&app, "/api/v1/admin/logs?from=5&to=5").await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
}

fn now_ms() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
}

#[tokio::test]
async fn map_bosses_are_listed_edited_checked_and_respawned() {
    let shared =
        Shared::with_today(Arc::new(MemoryStore::default()), day).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let cat = Catalog::builtin();
    let r = get(&app, "/api/v1/admin/map-bosses").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = r.json();
    assert_eq!(
        (d["version"].as_u64(), d["overridden"].as_bool()),
        (Some(0), Some(false))
    );
    let rows = d["bosses"].as_array().unwrap();
    assert_eq!(rows.len(), cat.map_bosses.len());
    let b = &rows[0];
    let spawn = b["spawn"].as_u64().unwrap();
    assert_eq!(spawn, cat.map_bosses[0].spawn as u64);
    assert_eq!(
        (b["wanted"].as_u64(), b["live"].as_array().unwrap().len()),
        (Some(10), 10),
        "{b}"
    );
    assert_eq!(b["live"][0]["hp"], b["defaultHp"]);
    assert!(b["hp"].is_null() && b["mapName"].as_str().is_some_and(|s| !s.is_empty()));
    let url = format!("/api/v1/admin/map-bosses/{spawn}");

    // Thử trước: trả khác biệt theo spawn, không lưu.
    let r = patch(
        &app,
        &format!("{url}?dryRun=true"),
        json!({ "enabled": false }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["applied"], false);
    assert_eq!(
        r.json()["changes"][0]["path"],
        format!("[spawn={spawn}].enabled")
    );
    assert_eq!(
        shared
            .map_bosses
            .lock()
            .unwrap()
            .zones_of(spawn as u32)
            .len(),
        10
    );

    // Sai: khu ≥ 100, count > số khu, trường lạ, không đổi gì, spawn không phải boss bản đồ.
    let r = patch(&app, &url, json!({ "zones": [0, 100] })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    assert!(
        r.raw()["details"]["problems"][0]
            .as_str()
            .unwrap()
            .contains("khu phải nhỏ hơn"),
        "{}",
        r.text
    );
    let r = patch(&app, &url, json!({ "zones": [1, 2], "count": 3 })).await;
    assert!(r.error().contains("count lớn hơn"), "{}", r.text);
    let r = patch(&app, &url, json!({ "respawn_secs": 5 })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert_eq!(
        patch(&app, &url, json!({})).await.status,
        StatusCode::BAD_REQUEST
    );
    let r = patch(
        &app,
        "/api/v1/admin/map-bosses/999999",
        json!({ "enabled": false }),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);

    // Lưu: có hiệu lực ngay (không chờ đồng hồ 0,5 s).
    let r = patch(
        &app,
        &url,
        json!({ "zones": [1, 2, 3], "count": 2, "hp": 5000, "respawnSecs": 3600, "version": 0, "note": "thử" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let version = r.json()["version"].as_u64().unwrap();
    assert!(version > 0);
    let zones = shared.map_bosses.lock().unwrap().zones_of(spawn as u32);
    assert_eq!(zones.len(), 2);
    assert!(zones.iter().all(|z| [1, 2, 3].contains(z)), "{zones:?}");
    let d = get(&app, "/api/v1/admin/map-bosses").await.json();
    let b = &d["bosses"][0];
    assert_eq!(
        (d["version"].as_u64(), d["overridden"].as_bool()),
        (Some(version), Some(true))
    );
    assert_eq!(
        (
            b["hp"].as_u64(),
            b["respawnSecs"].as_u64(),
            b["overridden"].as_bool()
        ),
        (Some(5000), Some(3600), Some(true))
    );
    assert_eq!(d["bosses"][1]["overridden"], false);
    // Phiên bản cũ: 409. `hp: null` là về máu của quái.
    let r = patch(&app, &url, json!({ "count": 1, "version": 0 })).await;
    assert_eq!(r.status, StatusCode::CONFLICT, "{}", r.text);
    let r = patch(&app, &url, json!({ "hp": null })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = get(&app, "/api/v1/admin/map-bosses").await.json();
    assert!(d["bosses"][0]["hp"].is_null());
    assert_eq!(
        d["bosses"][0]["respawnSecs"], 3600,
        "các trường không gửi giữ nguyên"
    );

    // Ra ngay: đủ con thì 409; hạ một con rồi gọi thì con mới ra luôn.
    let respawn = format!("{url}/respawn");
    assert_eq!(
        post(&app, &respawn, json!({})).await.status,
        StatusCode::CONFLICT
    );
    {
        let c = shared.cat();
        let mut m = shared.map_bosses.lock().unwrap();
        let zone = m.zones_of(spawn as u32)[0];
        let j = m.join(spawn as u32, zone, 1).unwrap();
        assert!(
            m.hit(&c, spawn as u32, zone, j.gen, 1, j.hp as u64, now_ms())
                .unwrap()
                .killed
        );
    }
    let d = get(&app, "/api/v1/admin/map-bosses").await.json();
    assert_eq!(
        (
            d["bosses"][0]["pending"].as_u64(),
            d["bosses"][0]["live"].as_array().unwrap().len()
        ),
        (Some(1), 1)
    );
    assert!(d["bosses"][0]["nextSpawn"].as_u64().unwrap() > now_ms() + 3_000_000);
    let r = post(&app, &respawn, json!({})).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["zones"].as_array().unwrap().len(), 1);
    assert_eq!(
        shared
            .map_bosses
            .lock()
            .unwrap()
            .zones_of(spawn as u32)
            .len(),
        2
    );

    // Tắt: các con biến mất ngay; Ra ngay thì 409.
    let r = patch(&app, &url, json!({ "enabled": false })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert!(shared
        .map_bosses
        .lock()
        .unwrap()
        .zones_of(spawn as u32)
        .is_empty());
    let r = post(&app, &respawn, json!({})).await;
    assert!(
        r.status == StatusCode::CONFLICT && r.error().contains("tắt"),
        "{}",
        r.text
    );

    // Lịch sử thao tác và lịch sử cấu hình; về mặc định thì con lại ra.
    let logs = get(&app, "/api/v1/admin/logs?action=map_boss.")
        .await
        .json();
    assert_eq!(logs["total"], 9, "{logs}");
    let edit = logs["items"]
        .as_array()
        .unwrap()
        .iter()
        .find(|e| e["action"] == "map_boss.edit" && e["ok"] == true)
        .unwrap();
    assert_eq!(edit["request"]["patch"]["spawn"], spawn);
    assert_eq!(edit["target"], "config:map_bosses");
    let h = get(&app, "/api/v1/admin/config/map_bosses/history")
        .await
        .json();
    assert_eq!(h["total"], 3);
    let r = delete(&app, "/api/v1/admin/config/map_bosses").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        shared
            .map_bosses
            .lock()
            .unwrap()
            .zones_of(spawn as u32)
            .len(),
        10
    );
}

/// Đăng nhập rồi trả (access token, cookie refresh token).
async fn signed_in(app: &Router, user: &str, pw: &str) -> (String, String) {
    let r = login(app, user, pw).await;
    assert_eq!(r.status, StatusCode::OK, "{user}: {}", r.text);
    (token_of(&r), refresh_cookie(&r))
}

#[tokio::test]
async fn admin_accounts_are_created_locked_unlocked_and_reset() {
    let app = app();
    let list = get(&app, "/api/v1/admin/admin-accounts").await;
    assert_eq!(list.status, StatusCode::OK, "{}", list.text);
    let me = list.json()[0].clone();
    assert_eq!(
        (me["username"].as_str(), me["me"].as_bool()),
        (Some(ADMIN), Some(true))
    );
    assert!(
        !list.text.contains("password\"") && !list.text.contains("pbkdf2"),
        "{}",
        list.text
    );
    let my_id = me["id"].as_u64().unwrap();

    // Tạo: tên đổi chữ thường; trùng 409; sai dạng 400.
    let pw2 = "mat-khau-nguoi-2";
    let r = post(
        &app,
        "/api/v1/admin/admin-accounts",
        json!({ "username": "Nguoi2", "password": pw2, "role": "super" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["username"], "nguoi2");
    assert_eq!(r.json()["role"], "super");
    let id2 = r.json()["id"].as_u64().unwrap();
    let r = post(
        &app,
        "/api/v1/admin/admin-accounts",
        json!({ "username": "nguoi2", "password": pw2 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::CONFLICT);
    for (u, p) in [("Có Dấu", pw2), ("ab", pw2), ("nguoi3", "ngan")] {
        let r = post(
            &app,
            "/api/v1/admin/admin-accounts",
            json!({ "username": u, "password": p }),
        )
        .await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{u}: {}", r.text);
    }

    // Người 2 đăng nhập; lịch sử ghi đúng tên.
    let (t2, c2) = signed_in(&app, "nguoi2", pw2).await;
    let r = with_token(
        &app,
        Method::POST,
        "/api/v1/admin/announcements",
        &t2,
        Some(json!({ "text": "Chào" })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let list = get(&app, "/api/v1/admin/admin-accounts").await.json();
    let row2 = list
        .as_array()
        .unwrap()
        .iter()
        .find(|x| x["id"] == id2)
        .unwrap()
        .clone();
    assert_eq!(row2["sessions"], 1);
    assert!(row2["lastLoginAt"].as_u64().is_some());

    // Không khoá được chính mình. Khoá người 2: access token và refresh token hết dùng ngay, đăng nhập báo khoá.
    let r = patch(
        &app,
        &format!("/api/v1/admin/admin-accounts/{my_id}"),
        json!({ "locked": true }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    let r = patch(
        &app,
        &format!("/api/v1/admin/admin-accounts/{id2}"),
        json!({ "locked": true }),
    )
    .await;
    assert_eq!(
        (
            r.status,
            r.json()["locked"].as_bool(),
            r.json()["sessions"].as_u64()
        ),
        (StatusCode::OK, Some(true), Some(0)),
        "{}",
        r.text
    );
    let r = with_token(&app, Method::GET, "/api/v1/admin/auth/me", &t2, None).await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&c2)).await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    let r = login(&app, "nguoi2", pw2).await;
    assert_eq!(
        (r.status, r.error().as_str()),
        (StatusCode::UNAUTHORIZED, "Tài khoản quản trị đã bị khoá")
    );
    let r = patch(
        &app,
        &format!("/api/v1/admin/admin-accounts/{id2}"),
        json!({ "locked": false }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK);
    let r = with_token(&app, Method::GET, "/api/v1/admin/auth/me", &t2, None).await;
    assert_eq!(
        r.status,
        StatusCode::UNAUTHORIZED,
        "mở lại thì access token cấp trước lúc khoá vẫn hết dùng (token_epoch)"
    );
    let (t2, c2) = signed_in(&app, "nguoi2", pw2).await;

    // Đặt lại mật khẩu người 2: lần đăng nhập cũ bị huỷ, token cũ và mật khẩu cũ hết dùng. Không đặt lại cho chính mình.
    let pw2b = "mat-khau-moi-cua-2";
    let r = post(
        &app,
        &format!("/api/v1/admin/admin-accounts/{id2}/password"),
        json!({ "password": pw2b }),
    )
    .await;
    assert_eq!(
        (r.status, r.json()["closedSessions"].as_u64()),
        (StatusCode::OK, Some(1)),
        "{}",
        r.text
    );
    assert_eq!(
        with_token(&app, Method::GET, "/api/v1/admin/auth/me", &t2, None)
            .await
            .status,
        StatusCode::UNAUTHORIZED
    );
    assert_eq!(
        auth_post(&app, "/api/v1/admin/auth/refresh", Some(&c2))
            .await
            .status,
        StatusCode::UNAUTHORIZED
    );
    assert_eq!(
        login(&app, "nguoi2", pw2).await.status,
        StatusCode::UNAUTHORIZED
    );
    assert_eq!(login(&app, "nguoi2", pw2b).await.status, StatusCode::OK);
    let r = post(
        &app,
        &format!("/api/v1/admin/admin-accounts/{my_id}/password"),
        json!({ "password": pw2b }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    let r = patch(
        &app,
        "/api/v1/admin/admin-accounts/999",
        json!({ "locked": true }),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);

    // Lịch sử: đúng tên người làm, không bao giờ có mật khẩu.
    let logs = get(&app, "/api/v1/admin/logs?action=admin.&limit=200").await;
    for pw in [PASSWORD, pw2, pw2b] {
        assert!(!logs.text.contains(pw), "lộ mật khẩu: {}", logs.text);
    }
    let items = logs.json()["items"].as_array().unwrap().clone();
    let has = |action: &str, actor: &str| {
        items
            .iter()
            .any(|e| e["action"] == action && e["actor"] == actor)
    };
    assert!(has("admin.account.create", ADMIN) && has("admin.account.lock", ADMIN));
    assert!(has("admin.account.unlock", ADMIN) && has("admin.account.password", ADMIN));
    assert!(has("admin.login", "nguoi2"));
    let ann = get(&app, "/api/v1/admin/logs?action=server.announce")
        .await
        .json();
    assert_eq!(ann["items"][0]["actor"], "nguoi2");
}

#[tokio::test]
async fn changing_my_password_ends_my_other_logins_and_gives_a_new_token() {
    let app = app();
    let (ta, ca) = signed_in(&app, ADMIN, PASSWORD).await;
    let (_, cb) = signed_in(&app, ADMIN, PASSWORD).await;
    let new = "mat-khau-moi-123456";
    for (body, why) in [
        (
            json!({ "current": "sai-mat-khau-123", "new": new }),
            "sai mật khẩu cũ",
        ),
        (
            json!({ "current": PASSWORD, "new": PASSWORD }),
            "trùng mật khẩu cũ",
        ),
        (json!({ "current": PASSWORD, "new": "ngan" }), "ngắn"),
    ] {
        let r = with_token(
            &app,
            Method::POST,
            "/api/v1/admin/auth/password",
            &ta,
            Some(body),
        )
        .await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{why}: {}", r.text);
    }
    let r = with_token(
        &app,
        Method::POST,
        "/api/v1/admin/auth/password",
        &ta,
        Some(json!({ "current": PASSWORD, "new": new })),
    )
    .await;
    assert_eq!(
        (r.status, r.json()["closedSessions"].as_u64()),
        (StatusCode::OK, Some(1)),
        "{}",
        r.text
    );
    let fresh = format!(
        "Bearer {}",
        r.json()["token"]["accessToken"].as_str().unwrap()
    );
    // Token mới dùng được; token cũ (cả token test ký sẵn) hết dùng vì mốc đổi mật khẩu đã khác.
    let me = |t: String| {
        let app = app.clone();
        async move {
            with_token(&app, Method::GET, "/api/v1/admin/auth/me", &t, None)
                .await
                .status
        }
    };
    assert_eq!(me(fresh).await, StatusCode::OK);
    assert_eq!(me(ta).await, StatusCode::UNAUTHORIZED);
    assert_eq!(me(bearer(1, ADMIN, 1)).await, StatusCode::UNAUTHORIZED);
    // Lần đăng nhập đang dùng giữ nguyên, lần kia bị huỷ.
    let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&ca)).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(me(token_of(&r)).await, StatusCode::OK);
    let r = auth_post(&app, "/api/v1/admin/auth/refresh", Some(&cb)).await;
    assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    // Lịch sử không có token.
    let logs = get_with(
        &app,
        "/api/v1/admin/logs?action=admin.password",
        &token_of(&login(&app, ADMIN, new).await),
    )
    .await;
    assert_eq!(
        logs.json()["items"][0]["result"]["closedSessions"],
        1,
        "{}",
        logs.text
    );
    assert!(!logs.text.contains("accessToken"), "{}", logs.text);
}

async fn get_with(app: &Router, path: &str, auth: &str) -> Res {
    with_token(app, Method::GET, path, auth, None).await
}

#[tokio::test]
async fn the_first_account_is_created_only_while_the_table_is_empty() {
    let shared = shared_with(Arc::new(MemoryStore::default()));
    let admin = Admin::new(shared.clone(), "bộ nhớ").with_iterations(ITER);
    let e = admin.bootstrap(None).await.unwrap_err();
    assert!(
        e.contains("GAME_ADMIN_USER") && e.contains("GAME_ADMIN_PASSWORD"),
        "{e}"
    );
    let e = admin.bootstrap(Some(("Phong", "ngan"))).await.unwrap_err();
    assert!(e.contains("GAME_ADMIN_PASSWORD"), "{e}");
    let lines = admin.bootstrap(Some(("Phong", PASSWORD))).await.unwrap();
    assert!(lines[0].contains("\"phong\""), "{lines:?}");
    let list = shared.store.admin_accounts().await.unwrap();
    assert_eq!(list.len(), 1);
    assert_eq!(list[0].username, "phong");
    assert!(verify_password(&list[0].password_hash, PASSWORD));
    assert!(!list[0].password_hash.contains(PASSWORD));
    // Đã có tài khoản: bỏ qua hai biến (nhắc xoá mật khẩu), không đổi mật khẩu.
    let lines = admin
        .bootstrap(Some(("phong", "mat-khau-khac-123")))
        .await
        .unwrap();
    assert!(lines[0].contains("bỏ qua"), "{lines:?}");
    assert!(admin.bootstrap(None).await.unwrap().is_empty());
    let list = shared.store.admin_accounts().await.unwrap();
    assert!(list.len() == 1 && verify_password(&list[0].password_hash, PASSWORD));
    let logs = shared
        .store
        .audit_list(&Default::default(), 10, 0)
        .await
        .unwrap();
    assert_eq!(
        (logs.rows[0].action.as_str(), logs.rows[0].actor.as_str()),
        ("admin.bootstrap", "system")
    );
    assert!(!logs.rows[0].request.contains(PASSWORD));
}

#[test]
fn password_hashes_are_salted_and_checked_in_constant_form() {
    let a = hash_password("mat-khau-thu-123", ITER);
    let b = hash_password("mat-khau-thu-123", ITER);
    assert_ne!(a, b, "muối khác nhau");
    assert!(a.starts_with("pbkdf2_sha256$1000$"), "{a}");
    assert!(verify_password(&a, "mat-khau-thu-123"));
    assert!(!verify_password(&a, "mat-khau-thu-124"));
    for broken in [
        "",
        "pbkdf2_sha256$0$00$00",
        "md5$1$00$00",
        "pbkdf2_sha256$10$zz$00",
    ] {
        assert!(!verify_password(broken, "x"));
    }
}

/// Bạn bè, thư, bảng xếp hạng, mã quà đã nhận: chỉ đọc, đúng nhân vật.
#[tokio::test]
async fn friends_mails_ranking_and_gift_usage_are_readable() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    let a = new_player(store.as_ref(), &cat, "tester01", "LyCongUan").await;
    let b = new_player(store.as_ref(), &cat, "khac0001", "TranHung").await;
    store.add_friend(a, b, 100).await.unwrap();
    let gift = game_core::mail::NewMail::system("Hệ Thống", "Quà Tết", "Chúc mừng")
        .with_key(game_core::giftcode::mail_key("TET2027"));
    store.send_mail(a, gift, 1_000).await.unwrap();
    let app = app_with(shared_with(store.clone()), None);

    let r = get(&app, &format!("/api/v1/admin/players/{a}/friends")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()[0]["name"], "TranHung");
    assert_eq!(r.json()[0]["online"], false);
    let r = get(&app, &format!("/api/v1/admin/players/{b}/friends")).await;
    assert_eq!(r.json().as_array().unwrap().len(), 0, "kết bạn một chiều");
    assert_eq!(
        get(&app, "/api/v1/admin/players/999999/friends")
            .await
            .status,
        StatusCode::NOT_FOUND
    );

    let r = get(&app, &format!("/api/v1/admin/players/{a}/mails")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let inbox = r.json()["inbox"].as_array().unwrap().clone();
    assert!(inbox.iter().any(|m| m["title"] == "Quà Tết"), "{inbox:?}");
    assert_eq!(r.json()["sent"].as_array().unwrap().len(), 0);

    let r = get(&app, "/api/v1/admin/ranking?tab=0").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["tabs"].as_array().unwrap().len(), 8);
    assert_eq!(r.json()["rows"].as_array().unwrap().len(), 2);
    assert_eq!(r.json()["rows"][0]["rank"], 1);
    // Tab Danh vọng (mã 11): chỉ nhân vật có danh vọng, nhiều trước.
    assert_eq!(
        r.json()["tabs"][7],
        json!({ "id": 11, "name": "Danh vọng", "column": "Danh vọng", "empty": false, "clans": false })
    );
    let r = get(&app, "/api/v1/admin/ranking?tab=11").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["rows"], json!([]));
    for (who, fame) in [(a, 40), (b, 110)] {
        store
            .update_player(who, Box::new(move |p| p.character.fame = fame))
            .await
            .unwrap();
    }
    let r = get(&app, "/api/v1/admin/ranking?tab=11").await;
    let rows = r.json()["rows"].clone();
    assert_eq!(
        (&rows[0]["name"], &rows[0]["value"], &rows[0]["rank"]),
        (&json!("TranHung"), &json!(110), &json!(1))
    );
    assert_eq!(
        (&rows[1]["name"], &rows[1]["value"]),
        (&json!("LyCongUan"), &json!(40))
    );
    assert!(rows[0]["at"].as_u64().unwrap() > 0);
    assert_eq!(
        get(&app, "/api/v1/admin/ranking?tab=9").await.status,
        StatusCode::BAD_REQUEST
    );

    let r = get(&app, "/api/v1/admin/gift-codes/usage").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json(), json!([{ "code": "TET2027", "used": 1 }]));
    let r = get(&app, "/api/v1/admin/gift-codes/tet2027/players").await;
    assert_eq!(r.json()["total"], 1);
    assert_eq!(r.json()["items"][0]["id"], a);

    let r = get(&app, "/api/v1/admin/skills").await;
    assert!(!r.json().as_array().unwrap().is_empty());
}

/// Các mục mới của cấu hình đi qua `/config/{key}` như mục cũ: sửa chỉ số quái, thêm mã quà, đổi tên bản đồ.
#[tokio::test]
async fn world_lists_are_editable_through_config() {
    let app = app();
    let r = get(&app, "/api/v1/admin/config").await;
    let keys: Vec<String> = r
        .json()
        .as_array()
        .unwrap()
        .iter()
        .map(|k| k["key"].as_str().unwrap().to_string())
        .collect();
    for k in [
        "maps",
        "npcs",
        "portals",
        "mobs",
        "spawns",
        "quests",
        "gift_codes",
    ] {
        assert!(keys.iter().any(|x| x == k), "{keys:?}");
    }

    let r = get(&app, "/api/v1/admin/config/mobs").await;
    let mut mobs = r.json()["value"].clone();
    let version = r.json()["version"].as_u64().unwrap();
    let id = mobs[0]["id"].clone();
    mobs[0]["hp"] = json!(4321);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/mobs?dryRun=true",
        Some(json!({ "value": mobs, "version": version })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["changes"][0]["path"], format!("[id={id}].hp"));
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/mobs",
        Some(json!({ "value": mobs, "version": version })),
    )
    .await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    let r = get(&app, "/api/v1/admin/mobs").await;
    let row = r
        .json()
        .as_array()
        .unwrap()
        .iter()
        .find(|m| m["id"] == id)
        .cloned()
        .unwrap();
    assert_eq!(row["hp"], 4321, "{row}");

    let code = json!([{ "code": "TET2027", "title": "Quà Tết", "body": "", "xu": 1000, "xu_khoa": 0, "kim": 0,
        "items": [], "min_level": 0 }]);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/gift_codes",
        Some(json!({ "value": code })),
    )
    .await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    let bad = json!([{ "code": "co dau cach", "title": "x", "body": "", "xu": 1, "xu_khoa": 0, "kim": 0,
        "items": [], "min_level": 0 }]);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/gift_codes",
        Some(json!({ "value": bad })),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);

    let r = get(&app, "/api/v1/admin/config/maps").await;
    let mut maps = r.json()["value"].clone();
    maps[0]["width"] = json!(maps[0]["width"].as_u64().unwrap() + 1);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/maps?dryRun=true",
        Some(json!({ "value": maps })),
    )
    .await;
    assert!(
        r.json()["problems"][0]
            .as_str()
            .unwrap()
            .contains("chỉ đổi được tên"),
        "{}",
        r.text
    );
}

/// Đợt 2 (docs/remake/admin-config-plan.md#đợt-2): Pháp sư, Chế tạo, Phúc lợi, nhiệm vụ ngày, boss thế giới sửa qua
/// `/config` như các mục khác; boss thế giới đang mở phiên thì chờ.
#[tokio::test]
async fn round_two_keys_are_editable_and_world_bosses_wait_for_the_open_session() {
    let shared = shared_with(Arc::new(MemoryStore::default()));
    let app = app_with(shared.clone(), None);
    let r = get(&app, "/api/v1/admin/config").await;
    let keys: Vec<String> = r
        .json()
        .as_array()
        .unwrap()
        .iter()
        .map(|k| k["key"].as_str().unwrap().to_string())
        .collect();
    for k in [
        "smith",
        "crafts",
        "welfare",
        "daily",
        "world_bosses",
        "lucky_flip",
    ] {
        assert!(keys.iter().any(|x| x == k), "{keys:?}");
    }

    // Pháp sư: bảng mặc định đủ 20 dòng; đổi một phí thì catalog đang chạy thấy ngay.
    let r = get(&app, "/api/v1/admin/config/smith").await;
    let r0 = r.json()["value"].clone();
    let mut smith = r0.clone();
    assert_eq!(smith["steps"].as_array().unwrap().len(), 20, "{smith}");
    smith["steps"][0]["fee_ring"] = json!(77);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/smith",
        Some(json!({ "value": smith })),
    )
    .await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    assert_eq!(shared.cat().smith.steps[0].fee_ring, 77);
    smith["steps"][3]["cap"] = json!(0);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/smith?dryRun=true",
        Some(json!({ "value": smith })),
    )
    .await;
    assert!(
        r.json()["problems"][0]
            .as_str()
            .unwrap()
            .contains("trần cap cần 1–100%"),
        "{}",
        r.text
    );
    // Đập rẻ hơn tách: thử trước có cảnh báo, không chặn.
    smith["steps"][3]["cap"] = r0["steps"][3]["cap"].clone();
    smith["steps"][0]["need"] = json!(1);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/smith?dryRun=true",
        Some(json!({ "value": smith })),
    )
    .await;
    assert_eq!(r.json()["problems"], json!([]), "{}", r.text);
    assert!(
        r.json()["warnings"]
            .as_array()
            .unwrap()
            .iter()
            .any(|w| w.as_str().unwrap().contains("đập rồi tách có thể sinh đá")),
        "{}",
        r.text
    );

    // Boss thế giới mẫu mở ngay lúc chạy: sửa bị từ chối.
    let spawn = shared.cat().world_bosses[0].spawn;
    let r = get(&app, "/api/v1/admin/config/world_bosses").await;
    let mut bosses = r.json()["value"].clone();
    bosses[0]["hp"] = json!(999);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/world_bosses",
        Some(json!({ "value": bosses })),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.text.contains("Boss đang mở phiên"), "{}", r.text);
    // Thử trước lúc bị chặn vẫn trả khác biệt thật (không báo "giống hệt").
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/world_bosses?dryRun=true",
        Some(json!({ "value": bosses })),
    )
    .await;
    let d = r.json();
    assert_eq!(d["applied"], false, "{d}");
    assert!(!d["problems"].as_array().unwrap().is_empty(), "{d}");
    assert!(
        d["changes"]
            .as_array()
            .unwrap()
            .iter()
            .any(|c| c["path"].as_str().unwrap().ends_with("hp")),
        "{d}"
    );
    // Hạ boss (phiên hết, chờ ra lại): sửa được; boss đã chết giữ máu 0, phiên sau lấy máu mới.
    {
        let now = game_core::common::time::now_ms();
        let mut pool = shared.bosses.get(spawn).unwrap();
        let s = pool.join(1, "An", 10, now).unwrap();
        pool.hit(s.session, 1, u64::MAX, now);
        assert!(matches!(pool.phase, game_core::boss::Phase::Over(_)));
    }
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/world_bosses",
        Some(json!({ "value": bosses })),
    )
    .await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    {
        let pool = shared.bosses.get(spawn).unwrap();
        assert_eq!((pool.def.hp, pool.hp), (999, 0));
    }
    // Ô ngẫu nhiên của quà (docs/rules/boss.md#ô-ngẫu-nhiên): Kim bị từ chối; ô đúng luật thì lưu, đọc lại đủ các ô của món.
    bosses[0]["top_reward"]["random"] = json!([{ "picks": [{ "item": 42 }] }]);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/world_bosses?dryRun=true",
        Some(json!({ "value": bosses })),
    )
    .await;
    assert!(r.text.contains("không nhận Kim"), "{}", r.text);
    bosses[0]["top_reward"]["random"] = json!([{ "picks": [
        { "item": 40, "min": 10, "max": 20, "weight": 3 },
        { "item": 1, "lock_rate": 2500 },
    ] }]);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/world_bosses",
        Some(json!({ "value": bosses })),
    )
    .await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    let r = get(&app, "/api/v1/admin/config/world_bosses").await;
    assert_eq!(
        r.json()["value"][0]["top_reward"]["random"][0]["picks"],
        json!([
            { "item": 40, "min": 10, "max": 20, "weight": 3, "locked": true },
            { "item": 1, "min": 1, "max": 1, "weight": 1, "locked": true, "lock_rate": 2500 },
        ]),
        "{}",
        r.text
    );
    assert_eq!(
        shared.bosses.get(spawn).unwrap().def.top_reward.random[0]
            .picks
            .len(),
        2
    );
    bosses = r.json()["value"].clone();
    bosses[0]["spawn"] = json!(spawn + 1000);
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/world_bosses?dryRun=true",
        Some(json!({ "value": bosses })),
    )
    .await;
    assert!(
        r.text.contains("không thêm, bớt hay đổi spawn"),
        "{}",
        r.text
    );

    // Chế tạo (bản đồ mẫu chưa có công thức: thêm một), nhiệm vụ ngày, Phúc lợi: có hiệu lực ngay.
    for (key, field) in [("crafts", "xu"), ("daily", "per_day"), ("welfare", "day")] {
        let r = get(&app, &format!("/api/v1/admin/config/{key}")).await;
        let mut v = r.json()["value"].clone();
        match key {
            "crafts" => {
                v = json!([{ "id": 1, "group": 0, "name": "Thử", "inputs": [[1, 2]], "xu": 4321,
                    "output": { "item": 1 } }])
            }
            "daily" => v[field] = json!(5),
            _ => v[field] = json!([{ "xu_khoa": 4321 }]),
        }
        let r = call(
            &app,
            Method::PUT,
            &format!("/api/v1/admin/config/{key}"),
            Some(json!({ "value": v })),
        )
        .await;
        assert_eq!(r.json()["applied"], true, "{key}: {}", r.text);
    }
    let cat = shared.cat();
    assert_eq!(cat.crafts[0].xu, 4321);
    assert_eq!(cat.daily.per_day, 5);
    assert_eq!(cat.welfare.day[0].xu_khoa, 4321);
}

/// Đợt 3 (docs/remake/admin-config-plan.md#đợt-3-0412…): Mở hộp, `[gear]`, quà lên cấp đi đúng khuôn: thử trước không đổi
/// gì, áp dụng thì bản đang chạy thấy ngay, có lịch sử thao tác, quay lại, về mặc định; sai thì 400 với câu của
/// `Catalog::problems`.
#[tokio::test]
async fn round_three_keys_are_editable_restored_and_reset() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = Shared::with_today(store.clone(), day).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let def = shared.cat();
    let r = get(&app, "/api/v1/admin/config").await;
    let list = r.json();
    for (k, label) in [
        ("open", "Mở hộp"),
        ("gear", "Trang bị"),
        ("level_mail", "Quà lên cấp"),
    ] {
        let row = list
            .as_array()
            .unwrap()
            .iter()
            .find(|x| x["key"] == k)
            .unwrap_or_else(|| panic!("{k}: {list}"));
        assert_eq!(row["label"], label, "{row}");
        assert_eq!(row["overridden"], false);
    }

    // Mở hộp: Trứng Gà ra 5–5 Kim Thạch, phí 800.
    let path = "/api/v1/admin/config/open";
    let g = get(&app, path).await.json();
    assert_eq!(g["value"], g["default"]);
    let mut opens = g["value"].clone();
    assert_eq!(opens[0]["item"], 10003);
    opens[0]["fee"] = json!(800);
    opens[0]["gifts"] = json!([{ "weight": 1, "item": 9, "min": 5, "max": 5 }]);
    let r = call(
        &app,
        Method::PUT,
        &format!("{path}?dryRun=true"),
        Some(json!({ "value": opens, "version": 0 })),
    )
    .await;
    assert_eq!(r.json()["applied"], false, "{}", r.text);
    assert_eq!(r.json()["problems"], json!([]), "{}", r.text);
    assert!(
        r.json()["changes"]
            .as_array()
            .unwrap()
            .iter()
            .any(|c| c["path"] == "[item=10003].fee"),
        "{}",
        r.text
    );
    assert_eq!(shared.cat().opens, def.opens, "thử trước không đổi gì");
    // Quà hiếm ra nhiều hơn: cảnh báo trong lần thử, không chặn.
    let mut rare = g["value"].clone();
    for gift in rare[0]["gifts"].as_array_mut().unwrap() {
        if gift["item"] == 10004 {
            gift["weight"] = json!(300);
        }
    }
    let r = call(
        &app,
        Method::PUT,
        &format!("{path}?dryRun=true"),
        Some(json!({ "value": rare })),
    )
    .await;
    assert_eq!(r.json()["problems"], json!([]), "{}", r.text);
    assert!(r.text.contains("gấp"), "{}", r.text);
    // Sai luật: 400, không đổi gì.
    let mut bad = opens.clone();
    bad[0]["gifts"][0]["weight"] = json!(0);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": bad }))).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(
        r.text.contains("open 10003: phần quà 1 cần weight > 0"),
        "{}",
        r.text
    );
    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": opens, "version": 0, "note": "Trứng Gà thử" })),
    )
    .await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    let v1 = r.json()["version"].as_u64().unwrap();
    let cat = shared.cat();
    assert_eq!(cat.opens[0].fee, 800);
    assert_eq!(cat.opens[0].gifts.len(), 1);
    assert_eq!(cat.opens[1..], def.opens[1..]);
    // Về mặc định rồi quay lại bản 1.
    let r = delete(&app, &format!("{path}?version={v1}")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().opens, def.opens);
    let r = post(&app, &format!("{path}/restore/{v1}"), json!({})).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().opens[0].fee, 800);
    let h = get(&app, &format!("{path}/history")).await.json();
    assert_eq!(h["total"], 3, "{h}");
    // Xuất TOML có mục này.
    let t = get(&app, "/api/v1/admin/config/export").await.json();
    assert_eq!(t["keys"], json!(["open"]), "{t}");
    assert!(
        t["toml"].as_str().unwrap().contains("open: thay [[open]]"),
        "{t}"
    );
    // Khởi động lại trên cùng database: bản sửa còn.
    let again = Shared::with_today(store.clone(), day).with_catalog(Catalog::builtin());
    assert!(again
        .catalog
        .apply_saved(store.as_ref())
        .await
        .unwrap()
        .is_empty());
    assert_eq!(again.cat().opens[0].fee, 800);

    // Trang bị: đổi % đúng hệ và phẩm chất đồ cửa hàng; drop_quality giữ nguyên.
    let path = "/api/v1/admin/config/gear";
    let g = get(&app, path).await.json();
    let mut gear = g["value"].clone();
    assert!(gear.get("drop_quality").is_none(), "{gear}");
    gear["element_match_percent"] = json!([1, 2, 7, 9]);
    gear["shop_quality"] = json!(2);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": gear }))).await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    let v1 = r.json()["version"].as_u64().unwrap();
    assert_eq!(shared.cat().gear.element_match_percent, [1, 2, 7, 9]);
    assert_eq!(shared.cat().gear.shop_quality, 2);
    assert_eq!(shared.cat().gear.drop_quality, def.gear.drop_quality);
    let mut bad = gear.clone();
    bad["quality_percent"] = json!([0, 100, 115, 130]);
    let r = call(
        &app,
        Method::PUT,
        &format!("{path}?dryRun=true"),
        Some(json!({ "value": bad })),
    )
    .await;
    assert!(
        r.json()["problems"][0]
            .as_str()
            .unwrap()
            .contains("quality_percent cần 1–1000"),
        "{}",
        r.text
    );
    let r = delete(&app, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().gear, def.gear);
    let r = post(&app, &format!("{path}/restore/{v1}"), json!({})).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().gear.shop_quality, 2);

    // Quà lên cấp: mốc 20 đổi Xu khóa; mốc trùng bị từ chối.
    let path = "/api/v1/admin/config/level_mail";
    let g = get(&app, path).await.json();
    let mut rows = g["value"].clone();
    assert_eq!(rows[0]["level"], 20);
    rows[0]["gift"]["xu_khoa"] = json!(12345);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": rows }))).await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    assert_eq!(shared.cat().level_mails[0].gift.xu_khoa, 12345);
    let mut dup = rows.clone();
    dup[1]["level"] = json!(20);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": dup }))).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.text.contains("level_mail 20: mốc bị trùng"), "{}", r.text);
    let r = delete(&app, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().level_mails, def.level_mails);

    let logs = get(&app, "/api/v1/admin/logs?limit=100").await.json();
    let actions: Vec<String> = logs["items"]
        .as_array()
        .unwrap()
        .iter()
        .map(|e| e["action"].as_str().unwrap().to_string())
        .collect();
    for a in [
        "config.open.set",
        "config.open.reset",
        "config.open.restore",
        "config.gear.set",
        "config.gear.reset",
        "config.gear.restore",
        "config.level_mail.set",
        "config.level_mail.reset",
    ] {
        assert!(actions.iter().any(|x| x == a), "{a}: {actions:?}");
    }
}

/// Thống kê mã quà tặng: lượt mã dùng chung (cả mã đã bỏ), lô, theo ngày, thư chưa bấm nhận, quà đã phát.
#[tokio::test]
async fn gift_stats_count_codes_batches_days_and_unclaimed_mails() {
    use game_core::giftcode::{batch_key, mail_key, redeem};
    use game_core::mail::{NewMail, Pick};
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    let a = new_player(store.as_ref(), &cat, "tester01", "LyCongUan").await;
    let b = new_player(store.as_ref(), &cat, "khac0001", "TranHung").await;
    let app = app_with(shared_with(store.clone()), None);
    let now = game_core::common::time::now_ms();

    let tanthu = game_core::giftcode::find(&cat, "TANTHU").unwrap();
    for who in [a, b] {
        let m = redeem(&cat, tanthu, who, 1, now, game_i18n::translate_vi()).unwrap();
        store.send_mail(who, m, now).await.unwrap();
    }
    // Mã đã bỏ khỏi cấu hình mà có người nhận.
    let mut old = NewMail::system("Hệ Thống", "Quà cũ", "").with_key(mail_key("BOCU"));
    old.xu = 1;
    store.send_mail(a, old, now).await.unwrap();
    // a bấm nhận hết; b chưa nhận.
    store.claim_mail(&cat, a, Pick::All, now).await.unwrap();

    let item = cat.items[0].id;
    let r = post(
        &app,
        "/api/v1/admin/gift-batches",
        json!({ "name": "Lô", "prefix": "L", "count": 2,
                "template": { "title": "Quà lô", "kim": 7, "items": [[item, 2, false]] } }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        r.json()["template"]["items"],
        json!([[item, 2, false]]),
        "món không khoá giữ nguyên"
    );
    let bid = r.json()["id"].as_i64().unwrap();
    let codes: Vec<String> = serde_json::from_value(
        get(&app, &format!("/api/v1/admin/gift-batches/{bid}/export"))
            .await
            .json()["codes"]
            .clone(),
    )
    .unwrap();
    let (batch, _) = store.gift_batch_of_code(&codes[0]).await.unwrap().unwrap();
    let mail = redeem(&cat, &batch.template, b, 1, now, game_i18n::translate_vi())
        .unwrap()
        .with_key(batch_key(bid, true, &codes[0]));
    assert!(!mail.items[0].locked);
    let claim = game_storage::GiftClaim {
        to: b,
        mail,
        max_uses: 0,
        batch_code: Some(codes[0].clone()),
    };
    store.claim_gift(claim, now).await.unwrap();

    let r = get(&app, "/api/v1/admin/gift-codes/stats?days=3").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let s = r.json();
    let t = &s["totals"];
    assert_eq!(
        (
            t["shared"].clone(),
            t["batch"].clone(),
            t["today"].clone(),
            t["week"].clone()
        ),
        (json!(3), json!(1), json!(4), json!(4)),
        "{s}"
    );
    // b chưa nhận TANTHU và thư của lô.
    assert_eq!(t["unclaimed"], 2, "{s}");
    // TANTHU, CAP10, MOTLUOT, SAPTOI, RIENG; HETHAN đã hết hạn.
    assert_eq!(t["activeCodes"], 5, "{s}");
    assert_eq!(
        t["given"],
        json!({ "xu": 0, "xuKhoa": 10000, "kim": 7, "items": 8 }),
        "{s}"
    );

    let days = s["days"].as_array().unwrap();
    assert_eq!(days.len(), 3);
    let td = Date::today_vn();
    assert_eq!(
        days[2]["day"],
        format!("{:04}-{:02}-{:02}", td.year, td.month, td.day)
    );
    assert_eq!(
        (days[2]["shared"].clone(), days[2]["batch"].clone()),
        (json!(3), json!(1))
    );
    assert_eq!(
        (days[0]["shared"].clone(), days[0]["batch"].clone()),
        (json!(0), json!(0))
    );

    let first = &s["codes"][0];
    assert_eq!(
        (
            first["code"].clone(),
            first["used"].clone(),
            first["unclaimed"].clone()
        ),
        (json!("TANTHU"), json!(2), json!(1))
    );
    assert_eq!(first["active"], true);
    assert_eq!(first["lastAt"], now);
    let gone = s["codes"]
        .as_array()
        .unwrap()
        .iter()
        .find(|c| c["code"] == "BOCU")
        .unwrap();
    assert_eq!(
        (
            gone["active"].clone(),
            gone["used"].clone(),
            gone["unclaimed"].clone()
        ),
        (json!(false), json!(1), json!(0))
    );
    let lo = &s["batches"][0];
    assert_eq!(
        (
            lo["id"].clone(),
            lo["used"].clone(),
            lo["total"].clone(),
            lo["unclaimed"].clone()
        ),
        (json!(bid), json!(1), json!(2), json!(1))
    );
}

#[tokio::test]
async fn player_password_is_reset_generated_or_typed_and_never_logged() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    new_player(store.as_ref(), &cat, "quenmk01", "QuenMatKhau").await;
    let app = app_with(shared_with(store.clone()), None);
    let acc = || async { store.find_account("quenmk01").await.unwrap().unwrap() };

    // Không gửi mật khẩu: server tạo 10 ký tự, mật khẩu cũ hết dùng.
    let r = post(&app, "/api/v1/admin/accounts/QuenMK01/password", json!({})).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let generated = r.json()["password"].as_str().unwrap().to_string();
    assert_eq!(generated.len(), actions::GENERATED_LEN);
    assert!(
        generated
            .chars()
            .all(|c| "abcdefghjkmnpqrstuvwxyz23456789".contains(c)),
        "{generated}"
    );
    assert_eq!(
        (r.json()["username"].clone(), r.json()["kicked"].clone()),
        (json!("quenmk01"), json!(false))
    );
    let a = acc().await;
    assert!(game_server::accounts::verify(&a, &generated));
    assert!(!game_server::accounts::verify(&a, "secret1"));
    let again = post(
        &app,
        "/api/v1/admin/accounts/quenmk01/password",
        json!({ "password": null }),
    )
    .await;
    assert_ne!(
        again.json()["password"].as_str().unwrap(),
        generated,
        "mỗi lần một mật khẩu"
    );

    // Tự nhập: không trả lại mật khẩu.
    let r = post(
        &app,
        "/api/v1/admin/accounts/quenmk01/password",
        json!({ "password": "matkhau9" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["password"], Value::Null);
    assert!(game_server::accounts::verify(&acc().await, "matkhau9"));

    let r = post(
        &app,
        "/api/v1/admin/accounts/quenmk01/password",
        json!({ "password": "abc" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    assert_eq!(r.error(), "Mật khẩu từ 6 đến 50 ký tự!");
    let r = post(
        &app,
        "/api/v1/admin/accounts/quenmk01/password",
        json!({ "password": "matkhau10 " }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    assert_eq!(
        r.error(),
        "Mật khẩu không được có khoảng trắng ở đầu hay cuối"
    );
    assert!(
        game_server::accounts::verify(&acc().await, "matkhau9"),
        "lỗi thì không đổi"
    );
    let r = post(&app, "/api/v1/admin/accounts/khongco99/password", json!({})).await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);

    // Lịch sử thao tác có đủ lần, không có mật khẩu.
    let logs = get(&app, "/api/v1/admin/logs?action=account.password&limit=50").await;
    assert_eq!(logs.json()["total"], 6, "{}", logs.text);
    assert!(
        !logs.text.contains(&generated) && !logs.text.contains("matkhau9"),
        "{}",
        logs.text
    );
    assert_eq!(logs.json()["items"][0]["target"], "account:khongco99");
}

/// 10:30 giờ Việt Nam của `day()` (30/11/2026).
fn metrics_clock() -> u64 {
    (day().days() * 86_400_000 + 3 * 3_600_000 + 30 * 60_000) as u64
}

#[tokio::test]
async fn metrics_count_active_signups_peak_online_and_retention() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone()).with_clock(metrics_clock);
    let app = app_with(shared, None);
    let today = day().days();
    // a, b đăng ký 8 ngày trước; a vào lại sau 1 và 7 ngày (hôm qua), b chỉ sau 1 ngày. c đăng ký hôm qua: D1 của c là
    // hôm nay, chưa hết ngày nên chưa tính.
    for (user, signup) in [("a", today - 8), ("b", today - 8), ("c", today - 1)] {
        store.mark_signup(user, signup).await.unwrap();
        store.mark_active(user, signup).await.unwrap();
    }
    for (user, d) in [
        ("a", today - 7),
        ("b", today - 7),
        ("a", today - 1),
        ("c", today),
        ("a", today),
    ] {
        store.mark_active(user, d).await.unwrap();
    }
    let now = metrics_clock();
    let hour = 3_600_000;
    // Hôm nay 2 mẫu trong giờ này, 1 mẫu giờ trước; mẫu 3 ngày trước (ngoài 48 giờ) vẫn tính đỉnh của ngày đó.
    for (at, n) in [
        (now - 20 * 60_000, 4),
        (now - 5 * 60_000, 6),
        (now - hour, 9),
        (now - 72 * hour, 12),
    ] {
        store.sample_online(at, n).await.unwrap();
    }

    let r = get(&app, "/api/v1/admin/metrics?days=10").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let m = r.json();
    assert_eq!(m["now"], now);
    assert_eq!(m["online"], 0);
    let daily = m["daily"].as_array().unwrap();
    assert_eq!(daily.len(), 10);
    assert_eq!(
        daily[9],
        json!({"day": "2026-11-30", "active": 2, "signups": 0, "peakOnline": 9})
    );
    assert_eq!(
        daily[8],
        json!({"day": "2026-11-29", "active": 2, "signups": 1, "peakOnline": null})
    );
    assert_eq!(
        daily[1],
        json!({"day": "2026-11-22", "active": 2, "signups": 2, "peakOnline": null})
    );
    assert_eq!(daily[2]["active"], 2);
    assert_eq!(daily[6]["peakOnline"], 12, "{daily:?}");
    let ret = m["retention"].as_array().unwrap();
    assert_eq!(
        ret[1],
        json!({"day": "2026-11-22", "size": 2, "d1": 2, "d7": 1, "d30": null})
    );
    assert_eq!(
        ret[8],
        json!({"day": "2026-11-29", "size": 1, "d1": null, "d7": null, "d30": null})
    );
    assert_eq!(
        ret[9],
        json!({"day": "2026-11-30", "size": 0, "d1": null, "d7": null, "d30": null})
    );
    let hourly = m["hourly"].as_array().unwrap();
    assert_eq!(hourly.len(), 2, "{hourly:?}");
    let this_hour = now - now % hour;
    assert_eq!(hourly[1], json!({"at": this_hour, "max": 6, "avg": 5.0}));
    assert_eq!(
        hourly[0],
        json!({"at": this_hour - hour, "max": 9, "avg": 9.0})
    );

    // Số ngày ngoài 1–90 bị kẹp lại.
    assert_eq!(
        get(&app, "/api/v1/admin/metrics?days=500").await.json()["daily"]
            .as_array()
            .unwrap()
            .len(),
        90
    );
    assert_eq!(
        get(&app, "/api/v1/admin/metrics?days=0").await.json()["daily"]
            .as_array()
            .unwrap()
            .len(),
        1
    );
    assert_eq!(
        get(&app, "/api/v1/admin/metrics").await.json()["daily"]
            .as_array()
            .unwrap()
            .len(),
        30
    );
}

/// Mỗi mã lỗi có đúng một dòng `| `mã` | HTTP | … |` trong bảng của docs/rules/admin.md#lỗi, mã HTTP khớp; mã không trùng.
#[test]
fn error_codes_are_documented() {
    use super::error::ErrorCode;
    let doc = std::fs::read_to_string(
        std::path::Path::new(env!("CARGO_MANIFEST_DIR")).join("../../docs/rules/admin.md"),
    )
    .unwrap();
    let mut seen = std::collections::BTreeSet::new();
    for c in ErrorCode::ALL {
        assert!(seen.insert(c.as_str()), "mã {} trùng", c.as_str());
        let row = format!("| `{}` | {} |", c.as_str(), c.status().as_u16());
        assert_eq!(
            doc.matches(&row).count(),
            1,
            "docs/rules/admin.md thiếu dòng {row}"
        );
        assert_eq!(ErrorCode::of_status(c.status()).status(), c.status());
    }
    let rows = doc
        .lines()
        .filter(|l| {
            l.starts_with("| `") && l.contains("` | ") && {
                let code = l[3..].split('`').next().unwrap_or("");
                !code.is_empty()
                    && code.chars().all(|ch| ch.is_ascii_lowercase() || ch == '_')
                    && l.split('|')
                        .nth(2)
                        .is_some_and(|s| s.trim().parse::<u16>().is_ok())
            }
        })
        .count();
    assert_eq!(rows, ErrorCode::ALL.len(), "bảng mã lỗi có dòng thừa");
}

/// Báo cáo người chơi (`docs/rules/social.md`): mới nhất trước, có tên hai bên, lý do và số lần; chỉ đọc.
#[tokio::test]
async fn player_reports_are_listed_newest_first() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    let a = new_player(store.as_ref(), &cat, "tester01", "LyCongUan").await;
    let b = new_player(store.as_ref(), &cat, "khac0001", "TranHung").await;
    let app = app_with(shared_with(store.clone()), None);
    let r = get(&app, "/api/v1/admin/reports").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["total"], 0);

    store.report(a, b, 1, 100).await.unwrap();
    store.report(a, b, 2, 100).await.unwrap();
    let r = get(&app, "/api/v1/admin/reports?limit=10").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["total"], 1);
    let row = &r.json()["items"][0];
    assert_eq!(row["reporter"], "LyCongUan");
    assert_eq!(row["target"], "TranHung");
    assert_eq!(row["reason"], 2);
    assert_eq!(row["reasonName"], "insult");
    assert_eq!(row["count"], 2);
    assert_eq!(row["targetOnline"], false);
}

/// Bảng EXP (`level_exp`) và Chợ trời (`market`): sửa, thử trước có cảnh báo, không hạ cấp tối đa dưới cấp nhân vật cao
/// nhất (cả về mặc định), về mặc định, quay lại, khởi động lại vẫn còn (bảng EXP đi trước các mục có cấp).
#[tokio::test]
async fn level_exp_and_market_keys_are_editable_and_max_level_is_guarded() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = Shared::with_today(store.clone(), day).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let def = shared.cat();
    let list = get(&app, "/api/v1/admin/config").await.json();
    for (k, label) in [("level_exp", "Bảng EXP lên cấp"), ("market", "Chợ trời")] {
        let row = list
            .as_array()
            .unwrap()
            .iter()
            .find(|x| x["key"] == k)
            .unwrap_or_else(|| panic!("{k}: {list}"));
        assert_eq!(row["label"], label, "{row}");
        assert_eq!(row["overridden"], false);
    }

    // Bảng EXP: cấp 3 cần 300, thêm cấp 301.
    let path = "/api/v1/admin/config/level_exp";
    let g = get(&app, path).await.json();
    assert_eq!(g["value"], g["default"]);
    let rows = g["value"].as_array().unwrap().clone();
    assert_eq!(rows.len(), 300);
    assert_eq!(rows[0], json!({ "level": 1, "exp": 50 }));
    let mut up = rows.clone();
    up[2]["exp"] = json!(300);
    up.push(json!({ "level": 301, "exp": 9_000_000 }));
    let r = call(
        &app,
        Method::PUT,
        &format!("{path}?dryRun=true"),
        Some(json!({ "value": up, "version": 0 })),
    )
    .await;
    assert_eq!(r.json()["problems"], json!([]), "{}", r.text);
    assert!(r.text.contains("[level=3].exp"), "{}", r.text);
    assert!(r.text.contains("cấp tối đa 301"), "{}", r.text);
    assert_eq!(shared.cat().max_level(), 300, "thử trước không đổi gì");
    let r = call(&app, Method::PUT, path, Some(json!({ "value": up }))).await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    let v1 = r.json()["version"].as_u64().unwrap();
    assert_eq!(shared.cat().max_level(), 301);
    assert_eq!(shared.cat().exp_to_next(3), 300);
    // Sai: cấp không liền nhau.
    let mut gap = up.clone();
    gap[4]["level"] = json!(9);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": gap }))).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.text.contains("dòng 5 phải là cấp 5"), "{}", r.text);

    // Có người cấp 301: không về mặc định (300) được, cũng không hạ xuống 240.
    let id = new_player(store.as_ref(), &shared.cat(), "toplevel01", "CaoNhat").await;
    store
        .update_player(id, Box::new(|p| p.character.level = 301))
        .await
        .unwrap();
    let r = delete(&app, &format!("{path}?dryRun=true")).await;
    assert_eq!(r.json()["applied"], false, "{}", r.text);
    assert!(
        r.json()["problems"][0]
            .as_str()
            .unwrap()
            .contains("cấp tối đa mới 300 thấp hơn cấp 301 của nhân vật CaoNhat"),
        "{}",
        r.text
    );
    assert!(!r.json()["changes"].as_array().unwrap().is_empty());
    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": rows[..240].to_vec() })),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert_eq!(shared.cat().max_level(), 301);
    // Người đó về cấp 200: về mặc định được.
    store
        .update_player(id, Box::new(|p| p.character.level = 200))
        .await
        .unwrap();
    let r = delete(&app, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().level_exp, def.level_exp);
    let r = post(&app, &format!("{path}/restore/{v1}"), json!({})).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().max_level(), 301);

    // Chợ trời: phí chợ 10%, bán 1 giờ.
    let path = "/api/v1/admin/config/market";
    let g = get(&app, path).await.json();
    assert_eq!(g["value"]["fee_percent"], 5);
    let mut m = g["value"].clone();
    m["fee_percent"] = json!(10);
    m["list_hours"] = json!(1);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": m }))).await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    assert!(r.text.contains("fee_percent 10%"), "{}", r.text);
    assert_eq!(shared.cat().market.fee_percent, 10);
    assert_eq!(shared.cat().market.list_ms(), 3_600_000);
    let mut bad = m.clone();
    bad["price_min"] = json!(0);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": bad }))).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.text.contains("price_min"), "{}", r.text);

    // Xuất TOML có cả hai mục; khởi động lại trên cùng database thì còn.
    let t = get(&app, "/api/v1/admin/config/export").await.json();
    assert_eq!(t["keys"], json!(["level_exp", "market"]), "{t}");
    assert!(t["toml"].as_str().unwrap().contains("level_exp = ["), "{t}");
    assert!(t["toml"].as_str().unwrap().contains("[market]"), "{t}");
    let again = Shared::with_today(store.clone(), day).with_catalog(Catalog::builtin());
    assert!(again
        .catalog
        .apply_saved(store.as_ref())
        .await
        .unwrap()
        .is_empty());
    assert_eq!(again.cat().max_level(), 301);
    assert_eq!(again.cat().market.fee_percent, 10);
    let r = delete(&app, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().market, def.market);

    let logs = get(&app, "/api/v1/admin/logs?limit=100").await.json();
    let actions: Vec<String> = logs["items"]
        .as_array()
        .unwrap()
        .iter()
        .map(|e| e["action"].as_str().unwrap().to_string())
        .collect();
    for a in [
        "config.level_exp.set",
        "config.level_exp.reset",
        "config.level_exp.restore",
        "config.market.set",
        "config.market.reset",
    ] {
        assert!(actions.iter().any(|x| x == a), "{a}: {actions:?}");
    }
}

/// Khởi động: bản sửa bảng EXP hạ cấp tối đa chỉ hợp lệ khi bản sửa quái và nhiệm vụ (đi sau trong `KEYS`) đã hạ cấp;
/// lần thử lại sau các mục khác áp dụng được cả hai.
#[tokio::test]
async fn a_lower_max_level_applies_after_the_keys_it_depends_on() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = Shared::with_today(store.clone(), day).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let def = shared.cat();
    // world.toml: quái tới cấp 228 (boss M31 Hỏa Diệm Sơn), quà lên cấp tới 200.
    let top = def.mobs.iter().map(|m| m.level).max().unwrap();
    // Không dưới 210: cấp ô M31 Hỏa Diệm Sơn trên Bản đồ thế giới (không sửa trong admin), cổng phải bằng cấp ô.
    let new_max = 210;
    assert!(top > new_max, "có quái cấp {top} > {new_max}");
    // Quái cao hạ cấp trước, rồi bảng EXP hạ cấp tối đa.
    let mut mobs = get(&app, "/api/v1/admin/config/mobs").await.json()["value"].clone();
    for m in mobs.as_array_mut().unwrap() {
        if m["level"].as_u64().unwrap() > new_max as u64 {
            m["level"] = json!(new_max);
        }
    }
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/mobs",
        Some(json!({ "value": mobs })),
    )
    .await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    // Bước "đạt cấp" của nhiệm vụ cũng phải nằm trong 1..=cấp tối đa (chuỗi Tuyết Lĩnh đòi tới cấp 208).
    let mut quests = get(&app, "/api/v1/admin/config/quests").await.json()["value"].clone();
    for q in quests.as_array_mut().unwrap() {
        for s in q["steps"].as_array_mut().unwrap() {
            if s["level"].as_u64().is_some_and(|l| l > new_max as u64) {
                s["level"] = json!(new_max);
            }
        }
    }
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/quests",
        Some(json!({ "value": quests })),
    )
    .await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    // Cấp tối thiểu của cổng cũng vậy (cổng xoáy M30 → M31 Hỏa Diệm Sơn đòi cấp 210).
    let mut portals = get(&app, "/api/v1/admin/config/portals").await.json()["value"].clone();
    for p in portals.as_array_mut().unwrap() {
        if p["min_level"].as_u64().is_some_and(|l| l > new_max as u64) {
            p["min_level"] = json!(new_max);
        }
    }
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/portals",
        Some(json!({ "value": portals })),
    )
    .await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    let rows = get(&app, "/api/v1/admin/config/level_exp").await.json()["value"].clone();
    let short = rows.as_array().unwrap()[..new_max as usize].to_vec();
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/level_exp",
        Some(json!({ "value": short })),
    )
    .await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    assert_eq!(shared.cat().max_level(), new_max);

    let again = Shared::with_today(store.clone(), day).with_catalog(Catalog::builtin());
    let w = again.catalog.apply_saved(store.as_ref()).await.unwrap();
    assert!(w.is_empty(), "{w:?}");
    assert!(again.catalog.invalid().is_empty());
    assert_eq!(again.cat().max_level(), new_max);
}

fn action_row(id: i64, at: u64, a: game_core::history::Action) -> game_storage::ActionRow {
    game_storage::ActionRow {
        id: 0,
        at,
        character_id: id,
        name: String::new(),
        action: a,
    }
}

/// Nâng cấp Nhẫn Trơn (306) từ +`from` lên +`from + 1`, tỉ lệ `rate`, số bốc `roll`; hỏng thì về +4 (không Bùa).
fn upgrade_row(id: i64, at: u64, from: u8, rate: u32, roll: u32) -> game_storage::ActionRow {
    use game_core::history::{Action, ActionItem, ActionKind, ActionResult, Spent};
    let ok = roll < rate;
    let after = if ok { from + 1 } else { from.min(4) };
    action_row(
        id,
        at,
        Action {
            result: ActionResult::of(ok, from, after),
            slot: Some(0),
            plus_before: from,
            plus_after: after,
            rate: Some(rate),
            roll: Some(roll),
            spent: Spent::of(game_core::wallet::Currency::XuKhoa, 10),
            materials: vec![ActionItem::plain(411, 1)],
            received: Vec::new(),
            ..Action::new(ActionKind::Upgrade, 306)
        },
    )
}

#[tokio::test]
async fn action_logins_and_journal_are_listed_filtered_and_checked() {
    use game_core::history::{
        Action, ActionItem, ActionKind, JournalKind, LoginChannel, LoginResult, SessionEnd,
    };
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = Shared::with_today(store.clone(), day)
        .with_catalog(Catalog::builtin())
        .with_clock(history_clock);
    let app = app_with(shared.clone(), None);
    let cat = shared.cat();
    let id = new_player(store.as_ref(), &cat, "dapmo1", "DapMo").await;
    let other = new_player(store.as_ref(), &cat, "dapmo2", "KhacTen").await;
    let now = history_clock();

    // 400 lần +9 → +10 với 20%: số bốc i % 100 nên đúng 20% thành công; 100 lần +4 → +5 với 50% mà luôn hỏng (lệch).
    let mut rows: Vec<_> = (0..400)
        .map(|i| upgrade_row(id, now - 10_000 + i, 9, 20, (i % 100) as u32))
        .collect();
    rows.extend((0..100).map(|i| upgrade_row(other, now - 20_000 + i, 4, 50, 99)));
    let egg = Action {
        slot: Some(3),
        spent: game_core::history::Spent::of(game_core::wallet::Currency::Xu, 500),
        materials: vec![ActionItem::plain(306, 1)],
        received: vec![ActionItem::plain(game_core::wallet::MONEY_XU, 1234)],
        ..Action::new(ActionKind::Open, 306)
    };
    rows.push(action_row(id, now - 100, egg));
    rows.push(upgrade_row(id, now - 40 * 86_400_000, 9, 20, 0));
    let login = |at: u64, user: &str, result: LoginResult, ip: &str, session: Option<i64>| {
        game_storage::LoginRow {
            id: 0,
            at,
            username: user.into(),
            channel: LoginChannel::Game,
            result,
            ip: ip.into(),
            protocol: Some(5),
            session,
            character_id: None,
            character_name: None,
            entered_at: None,
            ended_at: None,
            end_reason: None,
            end_note: None,
            device: None,
        }
    };
    store
        .history_write(game_storage::HistoryBatch {
            actions: rows,
            logins: vec![
                login(now - 5000, "dapmo1", LoginResult::Ok, "10.0.0.1", Some(77)),
                login(now - 4000, "dapmo1", LoginResult::Wrong, "10.0.0.2", None),
                login(now - 3000, "dapmo2", LoginResult::Ok, "10.0.0.1", Some(78)),
                login(now - 2000, "khac", LoginResult::Locked, "10.0.0.9", None),
                login(now - 1000, "", LoginResult::OldClient, "10.0.0.1", None),
            ],
            login_updates: vec![
                game_storage::LoginUpdate::Enter {
                    session: 77,
                    at: now - 4900,
                    character_id: id,
                    character_name: "DapMo".into(),
                },
                game_storage::LoginUpdate::End {
                    session: 77,
                    at: now - 3500,
                    reason: SessionEnd::Kicked,
                    note: Some("Đăng nhập nơi khác".into()),
                },
                // Hai tài khoản cùng một máy.
                game_storage::LoginUpdate::Device {
                    session: 77,
                    device: game_storage::LoginDevice {
                        platform: game_core::device::Platform::Android,
                        model: "Pixel 7".into(),
                        os: "Android OS 14".into(),
                        id: "0123456789abcdef0123456789abcdef".into(),
                    },
                },
                game_storage::LoginUpdate::Device {
                    session: 78,
                    device: game_storage::LoginDevice {
                        platform: game_core::device::Platform::Android,
                        model: "Pixel 7".into(),
                        os: "Android OS 15".into(),
                        id: "0123456789abcdef0123456789abcdef".into(),
                    },
                },
            ],
            journal: vec![
                game_storage::JournalRow {
                    id: 0,
                    at: now - 600,
                    character_id: id,
                    kind: JournalKind::Level,
                    source: "quest".into(),
                    detail: json!({ "from": 9, "to": 10 }),
                },
                game_storage::JournalRow {
                    id: 0,
                    at: now - 500,
                    character_id: id,
                    kind: JournalKind::QuestAccepted,
                    source: "npc".into(),
                    detail: json!({ "quest": cat.quests[0].id }),
                },
            ],
            ..Default::default()
        })
        .await
        .unwrap();

    // Theo người chơi: mới nhất trước, đủ cột, tên món và tiền.
    let r = get(&app, &format!("/api/v1/admin/players/{id}/actions?limit=2")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    assert_eq!(p["total"], 402, "{p}");
    let open = &p["items"][0];
    assert_eq!(
        (
            open["kind"].clone(),
            open["result"].clone(),
            open["rate"].clone()
        ),
        (json!("open"), json!("success"), Value::Null),
        "{open}"
    );
    assert_eq!(
        (open["xu"].clone(), open["slot"].clone()),
        (json!(500), json!(3))
    );
    assert_eq!(open["received"][0]["qty"], 1234);
    assert_eq!(open["received"][0]["name"], "Xu");
    assert_eq!(open["characterName"], "DapMo");
    let up = &p["items"][1];
    assert_eq!(
        (
            up["plusBefore"].clone(),
            up["rate"].clone(),
            up["xuKhoa"].clone()
        ),
        (json!(9), json!(20), json!(10)),
        "{up}"
    );
    assert_eq!(up["materials"][0]["item"], 411);
    // +9 hỏng không Bùa về +4: tụt cấp; 400 lần × 80% (lần cũ bốc 0 nên thành công).
    let r = get(
        &app,
        &format!("/api/v1/admin/players/{id}/actions?kind=upgrade&result=downgrade"),
    )
    .await;
    assert_eq!(r.json()["total"], 320, "{}", r.text);
    assert_eq!(
        get(&app, "/api/v1/admin/players/999999/actions")
            .await
            .status,
        StatusCode::NOT_FOUND
    );

    // Cả server: lọc tên, món, cấp + sau, khoảng giờ.
    let r = get(&app, "/api/v1/admin/actions?name=khac&result=downgrade").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        r.json()["total"],
        0,
        "+4 hỏng giữ +4 là thất bại, không tụt"
    );
    let r = get(&app, "/api/v1/admin/actions?name=khac&kind=upgrade").await;
    assert_eq!(r.json()["total"], 100);
    assert_eq!(r.json()["items"][0]["result"], "fail");
    let r = get(&app, "/api/v1/admin/actions?minPlus=10&result=success").await;
    assert_eq!(r.json()["total"], 81, "80 lần trong 7 ngày + 1 lần cũ");
    let r = get(
        &app,
        &format!("/api/v1/admin/actions?minPlus=10&from={}", now - 86_400_000),
    )
    .await;
    assert_eq!(r.json()["total"], 80);
    let r = get(&app, "/api/v1/admin/actions?item=306&kind=open").await;
    assert_eq!(r.json()["total"], 1);
    let r = get(&app, &format!("/api/v1/admin/actions?characterId={other}")).await;
    assert_eq!(r.json()["total"], 100);
    for bad in [
        "/api/v1/admin/actions?kind=vo",
        "/api/v1/admin/actions?result=vo",
        "/api/v1/admin/actions?minPlus=21",
        "/api/v1/admin/actions?from=10&to=10",
        "/api/v1/admin/stats/actions?days=0",
        "/api/v1/admin/stats/actions?days=9999",
        "/api/v1/admin/logins?result=vo",
        "/api/v1/admin/logins?channel=vo",
        "/api/v1/admin/logins/ips",
        "/api/v1/admin/logins/ips?username=dapmo1&days=0",
        "/api/v1/admin/logins/devices?username=dapmo1&days=0",
    ] {
        let r = get(&app, bad).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{bad}: {}", r.text);
    }
    let r = get(&app, "/api/v1/admin/actions?kind=vo").await;
    assert!(
        r.error().contains("upgrade"),
        "liệt kê mã đúng: {}",
        r.error()
    );

    // Thống kê: +10 thật 20% = đã dùng 20% (ok), +5 thật 0% so với 50% (lệch); lần cũ hơn 7 ngày không tính.
    let r = get(&app, "/api/v1/admin/stats/actions?days=7").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let s = r.json();
    assert_eq!(s["total"], 501, "{s}");
    let groups = s["groups"].as_array().unwrap();
    let g = |plus: u64| {
        groups
            .iter()
            .find(|g| g["kind"] == "upgrade" && g["plus"] == plus)
            .unwrap_or_else(|| panic!("{s}"))
    };
    assert_eq!(
        (g(10)["count"].clone(), g(10)["success"].clone()),
        (json!(400), json!(80))
    );
    assert_eq!(g(10)["configured"], 20.0);
    assert_eq!(g(10)["ratedActual"], 20.0);
    assert_eq!(g(10)["downgraded"], 320);
    assert_eq!(g(10)["ok"], true, "{}", g(10));
    assert_eq!(
        (g(5)["actual"].clone(), g(5)["ok"].clone()),
        (json!(0.0), json!(false))
    );
    let open = groups.iter().find(|g| g["kind"] == "open").unwrap();
    assert_eq!(
        (
            open["plus"].clone(),
            open["rated"].clone(),
            open["configured"].clone(),
            open["ok"].clone()
        ),
        (Value::Null, json!(0), Value::Null, json!(true))
    );
    assert_eq!(open["xu"], 500);

    // Đăng nhập: cả server, theo người chơi (tài khoản của nhân vật), cùng IP.
    let r = get(&app, "/api/v1/admin/logins").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["total"], 5);
    assert_eq!(r.json()["items"][0]["result"], "old_client");
    let r = get(&app, &format!("/api/v1/admin/players/{id}/logins")).await;
    let p = r.json();
    assert_eq!(p["total"], 2, "{p}");
    let first = &p["items"][1];
    assert_eq!(
        (
            first["characterName"].clone(),
            first["enteredAt"].clone(),
            first["durationMs"].clone(),
            first["endReason"].clone(),
            first["endNote"].clone()
        ),
        (
            json!("DapMo"),
            json!(now - 4900),
            json!(1500),
            json!("kicked"),
            json!("Đăng nhập nơi khác")
        ),
        "{first}"
    );
    assert_eq!(p["items"][0]["result"], "wrong");
    assert_eq!(p["items"][0]["endReason"], Value::Null);
    let r = get(
        &app,
        &format!("/api/v1/admin/players/{id}/logins?result=ok"),
    )
    .await;
    assert_eq!(r.json()["total"], 1);
    let r = get(&app, "/api/v1/admin/logins?ip=10.0.0.1").await;
    assert_eq!(r.json()["total"], 3);
    let r = get(&app, "/api/v1/admin/logins?q=DAPMO").await;
    assert_eq!(
        r.json()["total"],
        3,
        "tiền tố tên tài khoản, không phân biệt hoa thường"
    );
    let r = get(&app, "/api/v1/admin/logins?q=dapm&result=locked").await;
    assert_eq!(r.json()["total"], 0);
    let r = get(&app, "/api/v1/admin/logins/ips?username=DapMo1&days=7").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let ips = r.json();
    assert_eq!(ips["username"], "dapmo1");
    let list = ips["ips"].as_array().unwrap();
    assert_eq!(list.len(), 2, "{ips}");
    assert_eq!(list[0]["ip"], "10.0.0.1", "IP có tài khoản khác trước");
    assert_eq!(list[0]["others"], 1);
    let names: Vec<_> = list[0]["accounts"]
        .as_array()
        .unwrap()
        .iter()
        .map(|a| a["username"].as_str().unwrap().to_string())
        .collect();
    assert_eq!(
        names,
        ["dapmo2", "dapmo1"],
        "lần cuối mới trước, bỏ dòng tên rỗng"
    );
    assert_eq!(list[1]["others"], 0);

    // Cùng máy: hai tài khoản, tên máy và hệ điều hành của lần vào mới nhất; dòng đăng nhập có máy, lọc được theo máy.
    let r = get(&app, "/api/v1/admin/logins/devices?username=DapMo1&days=7").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = r.json();
    let list = d["devices"].as_array().unwrap();
    assert_eq!(list.len(), 1, "{d}");
    assert_eq!(list[0]["id"], "0123456789abcdef0123456789abcdef");
    assert_eq!(
        (list[0]["model"].as_str(), list[0]["os"].as_str()),
        (Some("Pixel 7"), Some("Android OS 15"))
    );
    assert_eq!(list[0]["others"], 1);
    assert_eq!(list[0]["accounts"][0]["username"], "dapmo2");
    let r = get(&app, "/api/v1/admin/logins/devices?username=khac&days=7").await;
    assert_eq!(r.json()["devices"], json!([]));
    let r = get(&app, "/api/v1/admin/logins/devices?days=7").await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "thiếu tên");
    let r = get(
        &app,
        "/api/v1/admin/logins?device=0123456789ABCDEF0123456789ABCDEF",
    )
    .await;
    let rows = r.json();
    assert_eq!(rows["total"], 2, "mã máy không phân biệt hoa thường");
    assert_eq!(rows["items"][1]["device"]["platform"], "android");
    assert_eq!(rows["items"][1]["device"]["os"], "Android OS 14");

    // Nhật ký: mới nhất trước, có tên nhiệm vụ, lọc loại.
    let r = get(&app, &format!("/api/v1/admin/players/{id}/journal")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let j = r.json();
    assert_eq!(j["total"], 2);
    assert_eq!(j["items"][0]["kind"], "quest_accept");
    assert_eq!(j["items"][0]["detail"]["questName"], cat.quests[0].name);
    assert_eq!(j["items"][1]["detail"], json!({ "from": 9, "to": 10 }));
    let r = get(
        &app,
        &format!("/api/v1/admin/players/{id}/journal?kind=level"),
    )
    .await;
    assert_eq!(r.json()["total"], 1);
    let r = get(&app, &format!("/api/v1/admin/players/{id}/journal?kind=vo")).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    let r = get(&app, &format!("/api/v1/admin/players/{other}/journal")).await;
    assert_eq!(r.json()["total"], 0);

    let r = get(&app, "/api/v1/admin/history/labels").await;
    let l = r.json();
    assert_eq!(
        l["actionKinds"][0],
        json!({ "code": "upgrade", "name": "Nâng cấp" })
    );
    assert_eq!(l["actionResults"].as_array().unwrap().len(), 3);
    assert!(l["loginResults"]
        .as_array()
        .unwrap()
        .iter()
        .any(|x| x["code"] == "register"));
    assert_eq!(l["journalKinds"].as_array().unwrap().len(), 17);
}

#[tokio::test]
async fn world_boss_board_lists_damage_per_tier_live() {
    let shared = shared_with(Arc::new(MemoryStore::default()));
    let app = app_with(shared.clone(), None);
    let spawn = shared.bosses.spawns()[0];
    let r = get(&app, &format!("/api/v1/admin/bosses/{spawn}/board")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let b = r.json();
    assert_eq!(b["phase"], "open", "{b}");
    assert!(b["tiers"]
        .as_array()
        .unwrap()
        .iter()
        .all(|t| t["rows"].as_array().unwrap().is_empty()));
    {
        let now = game_core::common::time::now_ms();
        let mut pool = shared.bosses.get(spawn).unwrap();
        let s = pool.join(1, "An", 40, now).unwrap();
        pool.join(2, "Binh", 41, now).unwrap();
        pool.hit(s.session, 1, 3, now);
        pool.hit(s.session, 2, 7, now);
    }
    let b = get(&app, &format!("/api/v1/admin/bosses/{spawn}/board"))
        .await
        .json();
    let tier = b["tiers"]
        .as_array()
        .unwrap()
        .iter()
        .find(|t| t["count"] == 2)
        .unwrap_or_else(|| panic!("{b}"));
    let rows: Vec<(u64, &str, u64)> = tier["rows"]
        .as_array()
        .unwrap()
        .iter()
        .map(|r| {
            (
                r["rank"].as_u64().unwrap(),
                r["name"].as_str().unwrap(),
                r["damage"].as_u64().unwrap(),
            )
        })
        .collect();
    assert_eq!(rows, [(1, "Binh", 7), (2, "An", 3)], "sát thương giảm dần");
    let threshold = tier["threshold"].as_u64().unwrap();
    assert_eq!(tier["totalDamage"], 10, "tổng cả bậc");
    assert_eq!(
        tier["reached"].as_u64().unwrap(),
        [7u64, 3].iter().filter(|&&d| d >= threshold).count() as u64
    );
    assert_eq!(b["hp"].as_u64().unwrap() + 10, b["maxHp"].as_u64().unwrap());
    assert_eq!(
        get(&app, "/api/v1/admin/bosses/9999/board").await.status,
        StatusCode::NOT_FOUND
    );
}

#[tokio::test]
async fn world_boss_history_lists_sessions_and_the_whole_board() {
    use game_core::boss::Event;
    let store = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let spawn = shared.bosses.spawns()[0];
    let r = get(&app, "/api/v1/admin/bosses/history").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["total"], 0);
    // Một phiên bị tiêu diệt (máu 300): 70 người mỗi người 1 sát thương (bảng đang mở chỉ có 64 dòng), người 70 kết liễu.
    let record = {
        let now = game_core::common::time::now_ms();
        let mut pool = shared.bosses.get(spawn).unwrap();
        let session = pool.join(1, "Nv1", 40, now).unwrap().session;
        for id in 1..=70 {
            pool.join(id, &format!("Nv{id}"), 40, now).unwrap();
            pool.hit(session, id, 1, now);
        }
        let left = pool.hp as u64;
        pool.hit(session, 70, left, now);
        let (events, _) = pool.tick(now);
        events
            .into_iter()
            .find_map(|e| match e {
                Event::Ended { record, .. } => Some(record),
                _ => None,
            })
            .unwrap()
    };
    let id = store.boss_session_insert(&record).await.unwrap();
    let r = get(
        &app,
        &format!("/api/v1/admin/bosses/history?spawn={spawn}&limit=5"),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    assert_eq!(
        (p["total"].as_u64(), p["limit"].as_u64()),
        (Some(1), Some(5))
    );
    let s = &p["items"][0];
    assert_eq!(s["id"], id);
    assert_eq!(s["outcome"], "killed");
    assert_eq!(s["participants"], 70);
    assert_eq!(s["killer"]["id"], 70);
    assert_eq!(s["bossName"], "Hổ Trắng");
    assert_eq!(s["leaders"][0]["id"], 70, "{s}");
    assert_eq!(
        get(&app, "/api/v1/admin/bosses/history?spawn=9999")
            .await
            .json()["total"],
        0
    );
    let d = get(&app, &format!("/api/v1/admin/bosses/history/{id}"))
        .await
        .json();
    assert_eq!(d["id"], id);
    let tier = d["tiers"]
        .as_array()
        .unwrap()
        .iter()
        .find(|t| t["count"] == 70)
        .unwrap_or_else(|| panic!("{d}"));
    let rows = tier["rows"].as_array().unwrap();
    assert_eq!(rows.len(), 70, "cả bảng, không cắt ở 64");
    assert_eq!(
        (rows[0]["rank"].as_u64(), rows[0]["id"].as_i64()),
        (Some(1), Some(70))
    );
    let threshold = tier["threshold"].as_u64().unwrap();
    let reached = rows.iter().filter(|r| r["reached"] == true).count() as u64;
    assert_eq!(tier["reached"].as_u64(), Some(reached));
    assert!(rows
        .iter()
        .all(|r| (r["damage"].as_u64().unwrap() >= threshold) == (r["reached"] == true)));
    let r = get(&app, "/api/v1/admin/bosses/history/9999").await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
    assert_eq!(r.error(), "Không có phiên boss 9999", "{}", r.text);
}

/// Khoá `ground`: lưu là `Ground` (giữ bản riêng) theo số mới ngay; khởi động lại thì nạp lại; `xu_khoa_percent` khác
/// world.toml bị từ chối (sửa ở trang Sự kiện).
#[tokio::test]
async fn ground_rules_apply_to_the_live_ground_and_after_a_restart() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let path = "/api/v1/admin/config/ground";
    let cfg = get(&app, path).await;
    assert_eq!(cfg.status, StatusCode::OK, "{}", cfg.text);
    assert_eq!(cfg.json()["label"], "Đồ rơi trên đất");
    let mut next = cfg.json()["value"].clone();
    next["expire_secs"] = json!(120);
    next["protect_secs"] = json!(20);
    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": next, "version": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.ground.rules().expire_secs, 120);
    assert_eq!(shared.ground.rules().protect_secs, 20);

    let mut xk = next.clone();
    xk["xu_khoa_percent"] = json!(300);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": xk }))).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(
        r.text
            .contains("xu_khoa_percent chỉ sửa được trong world.toml"),
        "{}",
        r.text
    );

    let again = shared_with(store.clone());
    assert_eq!(
        again.ground.rules().expire_secs,
        Catalog::sample().ground.expire_secs
    );
    assert!(again.apply_saved().await.unwrap().is_empty());
    assert_eq!(again.ground.rules().expire_secs, 120);
    assert_eq!(again.ground.rules().protect_secs, 20);
}

/// Lưu `lucky_flip`: server đặt mã đợt và id mốc lớn nhất theo bản đang chạy (docs/rules/lucky.md#mã-đợt-và-mã-mốc):
/// sửa giờ đợt đang chạy giữ mã, xoá mốc không làm giảm `milestone_seq`, mốc mang lại id đã xoá thì cảnh báo.
#[tokio::test]
async fn lucky_flip_save_keeps_event_id_and_milestone_seq() {
    // world.toml (chủ game chọn, admin production 12/12) có đợt và mốc đang chạy: test bắt đầu từ bản không đặt đợt, không
    // mốc như world.toml trước 12/12.
    let mut cat = Catalog::builtin();
    let l = &mut cat.lucky_flip;
    (l.event_start, l.event_end, l.event_id, l.milestone_seq) = (0, 0, 0, 0);
    l.milestones.clear();
    let shared = shared_with(Arc::new(MemoryStore::default())).with_catalog(cat);
    let app = app_with(shared.clone(), None);
    let now = (shared.clock)();
    let start = now - 3_600_000;
    let ms = |id: u32, need: u32| json!({ "id": id, "need": need, "items": [{ "item": 41, "qty": 100 }] });
    let mut value = serde_json::to_value(&shared.cat().lucky_flip).unwrap();
    value["event_start"] = json!(start);
    value["event_end"] = json!(start + 7 * 86_400_000);
    value["event_id"] = json!(999);
    value["milestones"] = json!([ms(1, 10), ms(2, 20)]);
    let put = |value: Value| {
        let app = app.clone();
        async move {
            call(
                &app,
                Method::PUT,
                "/api/v1/admin/config/lucky_flip",
                Some(json!({ "value": value })),
            )
            .await
        }
    };
    let r = put(value.clone()).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let l = shared.cat().lucky_flip.clone();
    assert_eq!(
        (l.event_id, l.milestone_seq),
        (start, 2),
        "mã gửi lên bị bỏ qua"
    );

    // Dời giờ bắt đầu sớm hơn, xoá mốc id 2: cùng đợt, seq vẫn 2.
    value["event_start"] = json!(start - 3_600_000);
    value["milestones"] = json!([ms(1, 10)]);
    let r = put(value.clone()).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let l = shared.cat().lucky_flip.clone();
    assert_eq!((l.event_id, l.milestone_seq), (start, 2));

    // Thêm lại id 2: lưu được nhưng cảnh báo.
    value["milestones"] = json!([ms(1, 10), ms(2, 200)]);
    let r = put(value).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let w = r.json()["warnings"].to_string();
    assert!(w.contains("id 2"), "{}", r.text);

    // Về mặc định: `world.toml` không đặt đợt; vẫn lưu thành một bản giữ mã đợt và id mốc lớn nhất, để sau khi khởi động
    // lại không thành đợt khác.
    let r = call(
        &app,
        Method::DELETE,
        "/api/v1/admin/config/lucky_flip",
        None,
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let l = shared.cat().lucky_flip.clone();
    assert_eq!((l.event_start, l.event_id, l.milestone_seq), (0, start, 2));
    let saved = shared.store.config_latest().await.unwrap();
    let row = saved.iter().find(|r| r.key == "lucky_flip").unwrap();
    let v: Value = serde_json::from_str(row.value.as_deref().unwrap()).unwrap();
    assert_eq!(
        (v["event_id"].clone(), v["milestone_seq"].clone()),
        (json!(start), json!(2))
    );
}

/// Độ khôn quái (docs/rules/admin.md#độ-khôn-quái): % của từng bộ trọng số, và bộ cùng tính cách cho một %; sửa bậc qua
/// `PUT /config/mob_ai` thì quái theo bậc mới.
#[tokio::test]
async fn mob_ai_smartness_dials_and_saves() {
    let shared = Shared::new(Arc::new(MemoryStore::default())).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let cat = shared.cat();
    let tiers: Vec<Value> = cat
        .ai_tiers
        .iter()
        .map(|t| serde_json::to_value(&t.ai).unwrap())
        .collect();
    let r = post(
        &app,
        "/api/v1/admin/config/mob-ai/smartness",
        json!({ "weights": tiers }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let smart: Vec<f64> = serde_json::from_value(r.json()["smart"].clone()).unwrap();
    assert_eq!(smart.len(), cat.ai_tiers.len());
    // Chủ game chọn (admin production 12/12): bậc 1–10 khôn 10%; bản trước bậc 1–9 20%.
    assert!((smart[0] - 10.0).abs() < 1.0, "bậc 1–10: {smart:?}");
    assert!(smart.windows(2).all(|w| w[0] < w[1]), "{smart:?}");

    let r = post(
        &app,
        "/api/v1/admin/config/mob-ai/smartness",
        json!({ "weights": [] }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    let r = post(
        &app,
        "/api/v1/admin/config/mob-ai/weights",
        json!({ "base": tiers[1], "smart": 101 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);

    let r = post(
        &app,
        "/api/v1/admin/config/mob-ai/weights",
        json!({ "base": tiers[1], "smart": 10 }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert!(
        (r.json()["smart"].as_f64().unwrap() - 10.0).abs() < 1.0,
        "{}",
        r.text
    );
    let easy = r.json()["ai"].clone();

    let mut v = game_core::tuning::Patch::current("mob_ai", &cat, &cat)
        .unwrap()
        .to_json();
    v["tiers"][1]["ai"] = easy.clone();
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/mob_ai",
        Some(json!({ "value": v, "version": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let mut mob = shared
        .cat()
        .mobs
        .iter()
        .find(|m| !m.boss && m.ai.is_none())
        .unwrap()
        .clone();
    mob.level = 20;
    assert_eq!(
        serde_json::to_value(shared.cat().mob_ai(&mob)).unwrap(),
        easy
    );
}

#[test]
fn battle_drops_say_which_items_are_trade_locked() {
    use game_core::wallet::Currency;
    let row = |item: u32, unlocked: bool| game_storage::DropRow {
        item,
        qty: 1,
        quality: 0,
        unlocked,
    };
    let item = 9_999_001;
    assert!(super::history::drop_locked(&row(item, false)));
    assert!(!super::history::drop_locked(&row(item, true)));
    assert!(super::history::drop_locked(&row(
        Currency::XuKhoa.item_id(),
        false
    )));
    assert!(!super::history::drop_locked(&row(
        Currency::Xu.item_id(),
        false
    )));
    assert!(!super::history::drop_locked(&row(
        Currency::Kim.item_id(),
        false
    )));
    // Dòng cũ không có `unlocked` đọc ra khóa; món khóa ghi ra vẫn đúng dạng cũ.
    let old: game_storage::DropRow =
        serde_json::from_str(r#"{"item":9999001,"qty":2,"quality":1}"#).unwrap();
    assert!(!old.unlocked);
    assert_eq!(
        serde_json::to_string(&old).unwrap(),
        r#"{"item":9999001,"qty":2,"quality":1}"#
    );
    assert_eq!(
        serde_json::to_value(row(item, true)).unwrap()["unlocked"],
        true
    );
}

/// Bản sửa `gear` đã lưu không còn hợp lệ lúc khởi động (docs/rules/items.md#sửa-bảng-dòng): server chạy bảng của
/// world.toml nhưng giữ các bảng cũ của bản đó, món bốc lúc này lấy số mới; lưu lại từ trang quản trị vẫn giữ đủ.
#[tokio::test]
async fn a_broken_saved_gear_keeps_its_wing_tables() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let def = Catalog::builtin();
    let mut saved = game_core::tuning::Patch::current(game_core::tuning::GEAR, &def, &def)
        .unwrap()
        .to_json();
    let mut old = saved["wing"].clone();
    old["lines"] = json!(2);
    old["version"] = json!(1);
    old.as_object_mut().unwrap().remove("plus_cap");
    saved["wing"]["version"] = json!(2);
    saved["wing"]["former"] = json!([old]);
    // Cánh riêng là một món không có: bản sửa này bị bỏ.
    saved["wing"]["items"] =
        json!([{ "item": 999_999, "lines": 1, "pool": saved["wing"]["pool"] }]);
    // Cải trang ở bảng 4, tự nó hợp lệ; một ô lạ làm cả bản không đọc được.
    saved["costume"]["version"] = json!(4);
    saved["no_such_field"] = json!(1);
    store
        .config_save(game_storage::ConfigVersion {
            id: 0,
            key: "gear".into(),
            value: Some(saved.to_string()),
            at: 1,
            actor: "token".into(),
            note: None,
            base_hash: None,
        })
        .await
        .unwrap();
    let s = Shared::with_today(store.clone(), day).with_catalog(def.clone());
    let warnings = s.catalog.apply_saved(store.as_ref()).await.unwrap();
    assert_eq!(warnings.len(), 1, "{warnings:?}");
    assert!(s.catalog.invalid().contains_key("gear"));
    let wing = s.cat().gear.wing.clone();
    assert_eq!(wing.table(), def.gear.wing.table());
    assert_eq!(wing.version, 3);
    let kept: Vec<u32> = wing.former.iter().map(|f| f.version).collect();
    assert_eq!(kept, [1, 2]);
    let cat = s.cat();
    let first = game_core::gear::lines(&cat, 393, 1 << 32 | 7, 0, 0);
    assert_eq!(first.len(), 2, "cánh của bảng 1 giữ 2 dòng");
    let now = game_core::gear::stamp(&cat, 393, 7);
    assert_eq!(game_core::gear::table_version(now), 3);
    assert_eq!(game_core::gear::lines(&cat, 393, now, 0, 0).len(), 3);
    // Bảng cải trang đã lưu hợp lệ: chạy đúng bảng đó, không cấp số mới.
    assert_eq!(
        (cat.gear.costume.version, cat.gear.costume.former.len()),
        (4, 0)
    );
    let list = get(&app_with(s.clone(), None), "/api/v1/admin/config")
        .await
        .json();
    let row = list
        .as_array()
        .unwrap()
        .iter()
        .find(|k| k["key"] == "gear")
        .unwrap()
        .clone();
    assert!(row["invalid"][0].as_str().is_some(), "{row}");

    // Lưu lại bảng đang chạy từ trang quản trị: không mất bảng nào.
    let app = app_with(s.clone(), None);
    let path = "/api/v1/admin/config/gear";
    let mut value = get(&app, path).await.json()["value"].clone();
    // Bảng cũ không gửi ra (bản gửi lại khi sửa không lớn dần); lưu vẫn giữ đủ.
    assert!(value["wing"].get("former").is_none(), "{value}");
    assert_eq!(value["wing"]["version"], json!(3));
    value["shop_quality"] = json!(1);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": value }))).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let wing = s.cat().gear.wing.clone();
    assert_eq!(wing.version, 3);
    assert_eq!(wing.former.len(), 2);
    assert!(!s.catalog.invalid().contains_key("gear"));

    // Về mặc định: các bảng cũ vẫn giữ, nhưng `gear` không còn là "đã sửa".
    let v = get(&app, path).await.json()["version"].clone();
    let r = delete(&app, &format!("{path}?version={v}")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(s.cat().gear.wing.former.len(), 2);
    let list = get(&app, "/api/v1/admin/config").await.json();
    let row = list
        .as_array()
        .unwrap()
        .iter()
        .find(|k| k["key"] == "gear")
        .unwrap()
        .clone();
    assert_eq!(row["overridden"], json!(false), "{row}");
}

/// Phần `wing` đã lưu không đọc được cả phần (một ô lạ): server chạy bảng của world.toml nhưng giữ số bảng và các bảng cũ
/// đọc được, nên lần sửa sau không cấp lại số mà món đã có đang dùng (docs/rules/items.md#sửa-bảng-dòng).
#[tokio::test]
async fn an_unreadable_saved_wing_keeps_its_table_numbers() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let def = Catalog::builtin();
    let mut saved = game_core::tuning::Patch::current(game_core::tuning::GEAR, &def, &def)
        .unwrap()
        .to_json();
    let mut old = saved["wing"].clone();
    old["lines"] = json!(2);
    old["version"] = json!(2);
    old.as_object_mut().unwrap().remove("plus_cap");
    saved["wing"]["version"] = json!(5);
    saved["wing"]["former"] = json!([old, { "version": 4, "junk": 1 }]);
    saved["wing"]["junk"] = json!(1);
    store
        .config_save(game_storage::ConfigVersion {
            id: 0,
            key: "gear".into(),
            value: Some(saved.to_string()),
            at: 1,
            actor: "token".into(),
            note: None,
            base_hash: None,
        })
        .await
        .unwrap();
    let s = Shared::with_today(store.clone(), day).with_catalog(def.clone());
    s.catalog.apply_saved(store.as_ref()).await.unwrap();
    assert!(s.catalog.invalid().contains_key("gear"));
    let wing = s.cat().gear.wing.clone();
    assert_eq!(wing.table(), def.gear.wing.table());
    assert_eq!(wing.version, 5);
    let kept: Vec<u32> = wing.former.iter().map(|f| f.version).collect();
    assert_eq!(kept, [2]);
    let cat = s.cat();
    assert_eq!(
        game_core::gear::lines(&cat, 393, 2 << 32 | 7, 0, 0).len(),
        2
    );

    // Đổi bảng từ trang quản trị: bảng mới lấy số chưa ai dùng.
    let app = app_with(s.clone(), None);
    let path = "/api/v1/admin/config/gear";
    let mut value = get(&app, path).await.json()["value"].clone();
    value["wing"]["lines"] = json!(1);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": value }))).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let wing = s.cat().gear.wing.clone();
    assert_eq!(wing.version, 6);
    let kept: Vec<u32> = wing.former.iter().map(|f| f.version).collect();
    assert_eq!(kept, [2, 5]);
}
