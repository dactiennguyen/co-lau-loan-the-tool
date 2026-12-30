//! Đăng nhập trang quản trị kiểu JWT có refresh token qua HTTP thật, trên bộ nhớ và PostgreSQL
//! (docs/rules/admin.md#đăng-nhập): đăng nhập, gọi bằng Bearer, làm mới đổi token, dùng lại token cũ thì huỷ cả lần
//! đăng nhập, đăng xuất, khoá tài khoản, giới hạn số lần đăng nhập mỗi tài khoản.

mod common;

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_admin::{Admin, SESSIONS_PER_ACCOUNT};
use game_core::data::Catalog;
use game_server::Shared;
use game_storage::{AdminRefresh, MemoryStore, PgStore, Store};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::{TcpListener, TcpStream};

struct Res {
    status: u16,
    /// `Set-Cookie: cllt_refresh=…` (phần trước dấu `;`), nếu có.
    cookie: Option<String>,
    cookie_line: Option<String>,
    body: Value,
}

impl Res {
    fn token(&self) -> String {
        format!(
            "Bearer {}",
            self.body["data"]["accessToken"]
                .as_str()
                .unwrap_or_else(|| panic!("không có accessToken: {}", self.body))
        )
    }
}

/// HTTP/1.1 tối thiểu (một request mỗi kết nối).
async fn http(
    addr: SocketAddr,
    method: &str,
    path: &str,
    headers: &[(&str, &str)],
    body: Option<Value>,
) -> Res {
    let mut s = TcpStream::connect(addr).await.unwrap();
    let body = body.map(|b| b.to_string()).unwrap_or_default();
    let extra: String = headers
        .iter()
        .map(|(k, v)| format!("{k}: {v}\r\n"))
        .collect();
    let req = format!(
        "{method} /api/v1/admin{path} HTTP/1.1\r\nHost: 127.0.0.1\r\n{extra}Content-Type: application/json\r\n\
         Content-Length: {}\r\nConnection: close\r\n\r\n{body}",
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
    let cookie_line = head
        .lines()
        .find_map(|l| {
            l.strip_prefix("set-cookie: ")
                .or_else(|| l.strip_prefix("Set-Cookie: "))
        })
        .map(String::from);
    let cookie = cookie_line
        .as_deref()
        .map(|l| l.split(';').next().unwrap().to_string())
        .filter(|c| c != "cllt_refresh=");
    let body: Value =
        serde_json::from_str(rest).unwrap_or_else(|_| panic!("không phải JSON: {rest}"));
    Res {
        status,
        cookie,
        cookie_line,
        body,
    }
}

async fn start(store: Arc<dyn Store>, tag: &str) -> (SocketAddr, AdminApi) {
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let (user, id, pwd) = test_admin(store.as_ref(), tag).await;
    let api = AdminApi {
        addr: listener.local_addr().unwrap(),
        user,
        id,
        pwd,
    };
    let shared = Shared::with_today(store, fixed_day).with_catalog(Catalog::sample());
    let a = Admin::new(shared, "test")
        .with_iterations(1_000)
        .with_jwt_secret(ADMIN_JWT_SECRET);
    tokio::spawn(game_admin::serve(listener, a, None));
    (api.addr, api)
}

async fn login(addr: SocketAddr, user: &str) -> Res {
    let r = http(
        addr,
        "POST",
        "/auth/login",
        &[],
        Some(json!({ "username": user, "password": ADMIN_PASSWORD })),
    )
    .await;
    assert_eq!(r.status, 200, "{}", r.body);
    r
}

async fn refresh(addr: SocketAddr, cookie: &str) -> Res {
    http(addr, "POST", "/auth/refresh", &[("Cookie", cookie)], None).await
}

async fn me(addr: SocketAddr, token: &str) -> u16 {
    http(addr, "GET", "/auth/me", &[("Authorization", token)], None)
        .await
        .status
}

async fn flow(store: Arc<dyn Store>, tag: &str) {
    let (addr, api) = start(store.clone(), tag).await;

    // Đăng nhập: access token trong thân, refresh token chỉ trong cookie HttpOnly.
    let r = login(addr, api.user).await;
    let (t1, c1) = (r.token(), r.cookie.clone().expect("có cookie"));
    let line = r.cookie_line.unwrap();
    assert!(
        line.contains("HttpOnly") && line.contains("Path=/api/v1/admin/auth"),
        "{line}"
    );
    assert!(!r
        .body
        .to_string()
        .contains(c1.trim_start_matches("cllt_refresh=")));
    assert_eq!(me(addr, &t1).await, 200);
    // Ghi bằng Bearer, không cần X-Admin.
    let w = http(
        addr,
        "POST",
        "/announcements",
        &[("Authorization", &t1)],
        Some(json!({ "text": "Thử JWT" })),
    )
    .await;
    assert_eq!(w.status, 200, "{}", w.body);
    // Basic đã bỏ.
    let b = http(
        addr,
        "GET",
        "/auth/me",
        &[("Authorization", "Basic YTpi")],
        None,
    )
    .await;
    assert_eq!(b.status, 401);
    // Tên cách xác thực không phân biệt hoa thường.
    let lower = t1.replacen("Bearer ", "bearer ", 1);
    assert_eq!(me(addr, &lower).await, 200);
    let upper = t1.replacen("Bearer ", "BEARER ", 1);
    assert_eq!(me(addr, &upper).await, 200);
    assert_eq!(me(addr, "Bearer").await, 401);

    // Làm mới: token mới, cookie mới; cookie cũ trong 30 giây chỉ ra access token.
    let r = refresh(addr, &c1).await;
    assert_eq!(r.status, 200, "{}", r.body);
    let c2 = r.cookie.clone().expect("cookie mới");
    assert_ne!(c2, c1);
    assert_eq!(me(addr, &r.token()).await, 200);
    let r = refresh(addr, &c1).await;
    assert_eq!((r.status, r.cookie.is_none()), (200, true), "{}", r.body);

    // Dùng lại token đã đổi từ lâu: huỷ cả lần đăng nhập. Giả "từ lâu" bằng cách đặt lại used_at trong database.
    let hash = |c: &str| {
        use sha2::Digest;
        sha2::Sha256::digest(c.trim_start_matches("cllt_refresh=").as_bytes())
            .iter()
            .map(|b| format!("{b:02x}"))
            .collect::<String>()
    };
    let old = store
        .admin_refresh_get(&hash(&c1))
        .await
        .unwrap()
        .expect("token cũ còn");
    assert!(old.used_at.is_some());
    assert!(
        !store.admin_refresh_use(old.id, 1).await.unwrap(),
        "đã dùng thì không dùng lại được"
    );
    let family = old.family.clone();
    store.admin_refresh_revoke(&family).await.unwrap();
    store
        .admin_refresh_create(
            AdminRefresh {
                used_at: Some(1),
                created_at: game_core::common::time::now_ms(),
                ..old
            },
            SESSIONS_PER_ACCOUNT,
        )
        .await
        .unwrap();
    let r = refresh(addr, &c1).await;
    assert_eq!(r.status, 401, "{}", r.body);
    assert!(
        store.admin_refresh_get(&hash(&c1)).await.unwrap().is_none(),
        "cả lần đăng nhập đã xoá"
    );

    // Đăng xuất: cookie bị xoá, làm mới không được nữa.
    let r = login(addr, api.user).await;
    let c3 = r.cookie.clone().unwrap();
    let out = http(addr, "POST", "/auth/logout", &[("Cookie", &c3)], None).await;
    assert_eq!(out.status, 200);
    assert!(out.cookie_line.unwrap().contains("Max-Age=0"));
    assert_eq!(refresh(addr, &c3).await.status, 401);

    // Mỗi tài khoản giữ tối đa 10 lần đăng nhập: lần cũ nhất bị bỏ.
    let mut cookies = Vec::new();
    for _ in 0..=SESSIONS_PER_ACCOUNT {
        cookies.push(login(addr, api.user).await.cookie.unwrap());
    }
    let live = store
        .admin_refresh_sessions(game_core::common::time::now_ms())
        .await
        .unwrap();
    assert!(
        live.contains(&(api.id, SESSIONS_PER_ACCOUNT as u64)),
        "{live:?}"
    );
    assert_eq!(refresh(addr, &cookies[0]).await.status, 401);
    let r = refresh(addr, &cookies[1]).await;
    assert_eq!(r.status, 200, "{}", r.body);

    // Khoá tài khoản (thẳng trong database, như một quản trị viên khác khoá): access token và refresh token hết dùng.
    let t = r.token();
    assert_eq!(me(addr, &t).await, 200);
    store.admin_account_lock(api.id, true).await.unwrap();
    assert_eq!(me(addr, &t).await, 401);
    assert_eq!(
        refresh(addr, r.cookie.as_deref().unwrap()).await.status,
        401
    );
    store.admin_account_lock(api.id, false).await.unwrap();
    assert_eq!(
        me(addr, &t).await,
        401,
        "mở khoá lại không làm access token cấp trước lúc khoá sống lại"
    );
    // Đăng nhập lại sau khi mở khoá thì dùng được.
    let fresh = login(addr, api.user).await;
    assert_eq!(me(addr, &fresh.token()).await, 200);
    let gone = store
        .admin_refresh_get(&hash(fresh.cookie.as_deref().unwrap()))
        .await
        .unwrap()
        .unwrap()
        .family;
    store.admin_refresh_revoke(&gone).await.unwrap();
    // Huỷ mọi lần đăng nhập trừ một (như đổi mật khẩu của mình): còn 9 lần (lần vừa làm mới đã huỷ khi khoá), giữ 1.
    let keep = store
        .admin_refresh_get(&hash(&cookies[2]))
        .await
        .unwrap()
        .expect("lần thứ 3 còn")
        .family;
    let n = store
        .admin_refresh_revoke_account(api.id, Some(&keep))
        .await
        .unwrap();
    assert_eq!(n, SESSIONS_PER_ACCOUNT as u64 - 2);
    assert_eq!(refresh(addr, &cookies[3]).await.status, 401);
    assert!(store
        .admin_refresh_get(&hash(&cookies[2]))
        .await
        .unwrap()
        .is_some());

    // Xoá tài khoản thì refresh token còn lại cũng mất (ON DELETE CASCADE).
    drop_admin(store.as_ref(), api).await;
    let left = store.admin_refresh_get(&hash(&cookies[2])).await.unwrap();
    assert!(left.is_none(), "xoá tài khoản thì xoá refresh token");
}

#[tokio::test]
async fn jwt_login_refresh_and_logout_in_memory() {
    flow(Arc::new(MemoryStore::default()), "jwt_mem").await;
}

#[tokio::test]
async fn jwt_login_refresh_and_logout_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    flow(pg, "jwt_pg").await;
}

/// Lỗi không do handler và đường dẫn lạ dưới `/api/v1/admin` (docs/rules/admin.md#lỗi): luôn JSON có envelope, câu
/// tiếng Việt; thân có trường lạ thì 400 thay vì bỏ qua.
#[tokio::test]
async fn api_errors_are_json_and_strict() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let (user, _, _) = test_admin(store.as_ref(), "errors").await;
    let ui = std::env::temp_dir().join(format!("cllt-admin-ui-{}", std::process::id()));
    std::fs::create_dir_all(&ui).unwrap();
    std::fs::write(ui.join("index.html"), "<!doctype html><title>ui</title>").unwrap();
    let shared = Shared::with_today(store, fixed_day).with_catalog(Catalog::sample());
    let a = Admin::new(shared, "test")
        .with_iterations(1_000)
        .with_jwt_secret(ADMIN_JWT_SECRET);
    tokio::spawn(game_admin::serve(listener, a, Some(ui)));
    let t = login(addr, user).await.token();
    let auth = [("Authorization", t.as_str())];

    // Dấu `/` cuối của tiền tố không rơi xuống trang quản trị.
    for path in ["/", "", "/nope", "/players/"] {
        let r = http(addr, "GET", path, &auth, None).await;
        assert_eq!(
            (
                r.status,
                r.body["success"].as_bool(),
                r.body["error"].as_str()
            ),
            (404, Some(false), Some("Không có đường dẫn API này")),
            "{path}: {}",
            r.body
        );
    }
    // Sai method: 405 câu tiếng Việt.
    let r = http(addr, "DELETE", "/players", &auth, None).await;
    assert_eq!(r.status, 405, "{}", r.body);
    assert_eq!(r.body["error"], "Đường dẫn này không nhận method đó");
    // Thân quá BODY_MAX (256 KB): 413.
    let big = json!({ "text": "x".repeat(270_000) });
    let r = http(addr, "POST", "/announcements", &auth, Some(big)).await;
    assert_eq!(r.status, 413, "{}", r.body);
    assert_eq!(r.body["error"], "Thân request quá lớn (tối đa 256 KB)");
    // Trường lạ (gõ snake_case thay camelCase): 400, không âm thầm bỏ qua.
    for (method, path, body) in [
        (
            "POST",
            "/mails",
            json!({ "to": "all", "title": "t", "dedupKey": "k", "dedup_key": "k" }),
        ),
        ("PATCH", "/players/1", json!({ "level": 5, "bogus": 1 })),
        ("PUT", "/events", json!({ "exp": 200 })),
        (
            "POST",
            "/players/1/items",
            json!({ "item": 1, "qty": 1, "Locked": false }),
        ),
        (
            "POST",
            "/accounts/abc/lock",
            json!({ "untilMs": null, "reason": "x", "until": 1 }),
        ),
        (
            "POST",
            "/config/drops/preview",
            json!({ "mob": 1, "draft": { "shops": [] } }),
        ),
        (
            "POST",
            "/sim/battle",
            json!({ "mob": 1, "player": { "level": 1, "element": 1, "lvl": 2 } }),
        ),
    ] {
        let r = http(addr, method, path, &auth, Some(body)).await;
        assert_eq!(r.status, 400, "{method} {path}: {}", r.body);
        assert!(
            r.body["error"].as_str().unwrap().contains("unknown field"),
            "{method} {path}: {}",
            r.body
        );
    }
    // Mô phỏng: chỉ một trong characterId hay player.
    let r = http(
        addr,
        "POST",
        "/sim/battle",
        &auth,
        Some(json!({ "mob": 1, "characterId": 1, "player": { "level": 1, "element": 1 } })),
    )
    .await;
    assert_eq!(r.status, 400, "{}", r.body);
    // Tên tiền trong bảng vật phẩm theo mã.
    let r = http(addr, "GET", "/items?ids=1,40,41,42", &auth, None).await;
    let names: Vec<(u64, String)> = r.body["data"]
        .as_array()
        .unwrap()
        .iter()
        .map(|i| {
            (
                i["id"].as_u64().unwrap(),
                i["name"].as_str().unwrap().to_string(),
            )
        })
        .filter(|(id, _)| *id >= 40)
        .collect();
    assert_eq!(
        names,
        [(40, "Xu".to_string()), (42, "Kim".into())],
        "41 từng là một loại tiền, nay không là tiền cũng không là vật phẩm"
    );
    let _ = std::fs::remove_dir_all(
        std::env::temp_dir().join(format!("cllt-admin-ui-{}", std::process::id())),
    );
}
