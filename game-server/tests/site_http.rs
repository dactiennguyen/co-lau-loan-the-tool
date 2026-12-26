//! Cài đặt trang web (docs/rules/site.md) qua HTTP thật: `GET /api/v1/site` trả cài đặt đang chạy và cho cache; quản trị
//! sửa mục `site` thì lần gọi sau thấy ngay; tắt đăng ký, đăng nhập thì API công khai từ chối (đăng ký trong game và phiên
//! đã đăng nhập không đổi); link không phải https bị từ chối.

mod common;

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_admin::Admin;
use game_core::data::Catalog;
use game_protocol::c2s;
use game_public::Public;
use game_server::client;
use game_server::{serve, Shared};
use game_storage::{MemoryStore, Store};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::{TcpListener, TcpStream};

const SESSION: &[u8] = b"khoa-thu-phien-dang-nhap-du-32-byte!!";
const SITE: &str = "/api/v1/site";
const JSON: &str = "Content-Type: application/json\r\n";

fn tag() -> String {
    let ns = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_nanos();
    format!("{:08}", ns / 1000 % 100_000_000)
}

/// Cổng game, web và quản trị chung một `Shared`.
async fn start_all(store: Arc<dyn Store>, t: &str) -> (SocketAddr, SocketAddr, AdminApi) {
    let game = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let public = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let admin = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let (user, id, pwd) = test_admin(store.as_ref(), &format!("tw_{t}")).await;
    let api = AdminApi {
        addr: admin.local_addr().unwrap(),
        user,
        id,
        pwd,
    };
    let addrs = (
        game.local_addr().unwrap(),
        public.local_addr().unwrap(),
        api,
    );
    let shared = Shared::with_today(store, fixed_day)
        .with_catalog(Catalog::sample())
        .with_seed(42);
    tokio::spawn(serve(game, shared.clone()));
    let a = Admin::new(shared.clone(), "bộ nhớ")
        .with_iterations(1_000)
        .with_jwt_secret(ADMIN_JWT_SECRET);
    tokio::spawn(game_admin::serve(admin, a, None));
    let p = Public::new(shared)
        .with_requests_per_min(0)
        .with_session_secret(SESSION);
    tokio::spawn(game_public::serve(public, p));
    addrs
}

/// HTTP/1.1 tối thiểu; trả mã, thân JSON và phần đầu.
async fn http(
    addr: SocketAddr,
    method: &str,
    path: &str,
    extra: &str,
    body: &str,
) -> (u16, Value, String) {
    let mut s = TcpStream::connect(addr).await.unwrap();
    let req = format!(
        "{method} {path} HTTP/1.1\r\nHost: 127.0.0.1\r\n{extra}Content-Length: {}\r\nConnection: close\r\n\r\n{body}",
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
    let body: Value =
        serde_json::from_str(rest).unwrap_or_else(|_| panic!("không phải JSON: {rest}"));
    (status, body, head.to_string())
}

fn header<'a>(head: &'a str, name: &str) -> Option<&'a str> {
    head.lines().find_map(|l| {
        let (k, v) = l.split_once(':')?;
        k.eq_ignore_ascii_case(name).then_some(v.trim())
    })
}

/// Gọi API quản trị: trả mã và cả envelope.
async fn admin(api: AdminApi, method: &str, path: &str, body: Option<Value>) -> (u16, Value) {
    let body = body.map(|b| b.to_string()).unwrap_or_default();
    let extra = format!("Authorization: {}\r\n{JSON}", api.auth());
    let (status, v, _) = http(
        api.addr,
        method,
        &format!("/api/v1/admin{path}"),
        &extra,
        &body,
    )
    .await;
    (status, v)
}

/// Sửa vài ô của mục `site`; trả mã và envelope của lệnh ghi.
async fn save(api: AdminApi, edit: impl FnOnce(&mut Value)) -> (u16, Value) {
    let (status, now) = admin(api, "GET", "/config/site", None).await;
    assert_eq!(status, 200, "{now}");
    let mut value = now["data"]["value"].clone();
    edit(&mut value);
    let body = json!({ "value": value, "version": now["data"]["version"] });
    admin(api, "PUT", "/config/site", Some(body)).await
}

async fn site(web: SocketAddr) -> Value {
    let (status, body, _) = http(web, "GET", SITE, "", "").await;
    assert_eq!(status, 200, "{body}");
    body["data"].clone()
}

fn web_form(user: &str) -> Value {
    json!({
        "username": user,
        "password": "secret1",
        "confirm": "secret1",
        "fullName": "Nguyễn Văn An",
        "birthday": "2000-01-15",
        "email": gmail(user),
    })
}

async fn web_register(web: SocketAddr, user: &str) -> (u16, Value) {
    let (status, body, _) = http(
        web,
        "POST",
        "/api/v1/account/register",
        JSON,
        &web_form(user).to_string(),
    )
    .await;
    (status, body)
}

async fn web_login(web: SocketAddr, user: &str) -> (u16, Value, String) {
    http(
        web,
        "POST",
        "/api/v1/account/login",
        JSON,
        &json!({ "username": user, "password": "secret1" }).to_string(),
    )
    .await
}

fn cookie_of(head: &str) -> String {
    let cookie = header(head, "set-cookie").expect("có cookie phiên");
    format!("Cookie: {}\r\n", cookie.split(';').next().unwrap())
}

#[tokio::test]
async fn the_site_settings_reach_the_web_and_close_login_and_register() {
    let t = tag();
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (game, web, api) = start_all(store.clone(), &t).await;

    // Chưa ai sửa (sample-world.toml không có [site]): mọi thứ mở, link trống, không thông báo; response cho cache.
    let (status, body, head) = http(web, "GET", SITE, "", "").await;
    assert_eq!(status, 200, "{body}");
    assert_eq!(
        body["data"],
        json!({
            "login": true,
            "register": true,
            "downloads": true,
            "androidUrl": "",
            "iosUrl": "",
            "pcUrl": "",
            "macUrl": "",
            "zalo": { "show": true, "url": "" },
            "facebook": { "show": true, "url": "" },
            "telegram": { "show": true, "url": "" },
            // TikTok thêm sau: mặc định ẩn.
            "tiktok": { "show": false, "url": "" },
            "notice": null,
            "countdowns": [],
        })
    );
    assert_eq!(
        header(&head, "cache-control"),
        Some("public, max-age=30"),
        "{head}"
    );
    // Các đường dẫn khác vẫn không cache.
    let (_, _, head) = http(web, "GET", "/api/v1/donate/config", "", "").await;
    assert_eq!(header(&head, "cache-control"), Some("no-store"), "{head}");

    // Đang mở: đăng ký và đăng nhập trên web được.
    let old = format!("cu{t}");
    let (status, body) = web_register(web, &old).await;
    assert_eq!(status, 200, "{body}");
    let (status, body, head) = web_login(web, &old).await;
    assert_eq!(status, 200, "{body}");
    let session = cookie_of(&head);

    // Quản trị đặt thông báo, link tải, link Telegram, bật TikTok, ẩn Facebook, tắt mục tải game: lần gọi sau thấy ngay.
    let (status, out) = save(api, |v| {
        v["notice_show"] = json!(true);
        v["notice_title"] = json!("  OPEN BETA  ");
        v["notice_text"] = json!("  Mở cửa lúc 12h ngày 27/12  ");
        v["notice_url"] = json!("https://zalo.me/g/abc");
        v["android_url"] = json!("https://play.google.com/store/apps/details?id=x");
        v["ios_url"] = json!("https://testflight.apple.com/join/ABC");
        v["pc_url"] = json!("https://example.com/Setup.exe");
        // Windows có link nhưng tắt riêng: API trả link trống (nút ghi "Sắp ra mắt").
        v["pc_show"] = json!(false);
        v["zalo_url"] = json!("https://zalo.me/g/abc");
        v["facebook_show"] = json!(false);
        v["telegram_url"] = json!("https://t.me/abc");
        v["tiktok_show"] = json!(true);
        v["tiktok_url"] = json!("https://www.tiktok.com/@abc");
        v["downloads"] = json!(false);
        v["countdown1_show"] = json!(true);
        v["countdown1_title"] = json!("Open Alpha");
        v["countdown1_at"] = json!("2027-01-03T12:00");
        v["countdown2_show"] = json!(true);
        v["countdown2_title"] = json!(" Open Test ");
        v["countdown2_at"] = json!("2026-12-27T12:00");
    })
    .await;
    assert_eq!(status, 200, "{out}");
    let d = site(web).await;
    // Mốc đếm ngược: giờ Việt Nam ra giây Unix, mốc gần nhất đứng đầu.
    assert_eq!(
        d["countdowns"],
        json!([{ "title": "Open Test", "at": 1_798_347_600 }, { "title": "Open Alpha", "at": 1_798_952_400 }])
    );
    assert_eq!(
        d["notice"],
        json!({ "title": "OPEN BETA", "text": "Mở cửa lúc 12h ngày 27/12", "url": "https://zalo.me/g/abc" })
    );
    assert_eq!(
        d["androidUrl"],
        "https://play.google.com/store/apps/details?id=x"
    );
    assert_eq!(d["iosUrl"], "https://testflight.apple.com/join/ABC");
    assert_eq!(d["pcUrl"], "");
    assert_eq!(
        d["zalo"],
        json!({ "show": true, "url": "https://zalo.me/g/abc" })
    );
    assert_eq!(d["facebook"]["show"], false);
    assert_eq!(
        d["telegram"],
        json!({ "show": true, "url": "https://t.me/abc" })
    );
    assert_eq!(
        d["tiktok"],
        json!({ "show": true, "url": "https://www.tiktok.com/@abc" })
    );
    assert_eq!(d["downloads"], false);
    assert_eq!(
        (d["login"].clone(), d["register"].clone()),
        (json!(true), json!(true))
    );

    // Link không phải https, thông báo hay mốc đếm ngược bật mà trống, giờ sai dạng: không lưu, cài đặt cũ giữ nguyên.
    for edit in [
        (|v: &mut Value| v["android_url"] = json!("javascript:alert(1)")) as fn(&mut Value),
        |v| v["facebook_url"] = json!("http://facebook.com/x"),
        |v| v["telegram_url"] = json!("t.me/abc"),
        |v| v["tiktok_url"] = json!("http://www.tiktok.com/@abc"),
        |v| v["notice_title"] = json!(""),
        |v| v["notice_title"] = json!("x".repeat(61)),
        |v| v["notice_text"] = json!("x".repeat(301)),
        |v| v["countdown1_at"] = json!("27/12/2026 12:00"),
        |v| v["countdown2_title"] = json!(""),
    ] {
        let (status, out) = save(api, edit).await;
        assert_eq!(status, 400, "{out}");
        assert!(out["details"]["problems"][0]
            .as_str()
            .unwrap()
            .starts_with("site: "));
    }
    assert_eq!(site(web).await, d);

    // Tắt đăng ký: API từ chối bằng câu cho người chơi; đăng nhập vẫn được; đăng ký trong game không theo công tắc này.
    let (status, out) = save(api, |v| v["register"] = json!(false)).await;
    assert_eq!(status, 200, "{out}");
    assert_eq!(site(web).await["register"], false);
    let (status, body) = web_register(web, &format!("moi{t}")).await;
    assert_eq!(status, 403, "{body}");
    assert_eq!(body["error"], "Đăng ký trên web đang tạm đóng");
    let (status, body, _) = web_login(web, &old).await;
    assert_eq!(status, 200, "{body}");
    let (mut r, mut w) = connect(game).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form(&format!("game{t}"))),
    )
    .await;
    assert!(client::result(&f.payload).unwrap().is_ok());

    // Tắt đăng nhập: không đăng nhập mới được; phiên đã có vẫn đọc được tài khoản.
    let (status, out) = save(api, |v| {
        v["register"] = json!(true);
        v["login"] = json!(false);
    })
    .await;
    assert_eq!(status, 200, "{out}");
    let d = site(web).await;
    assert_eq!(
        (d["login"].clone(), d["register"].clone()),
        (json!(false), json!(true))
    );
    let (status, body, _) = web_login(web, &old).await;
    assert_eq!(status, 403, "{body}");
    assert_eq!(body["error"], "Đăng nhập trên web đang tạm đóng");
    let (status, body, _) = http(web, "GET", "/api/v1/account/me", &session, "").await;
    assert_eq!(status, 200, "{body}");
    assert_eq!(body["data"]["username"], old);
    let (status, body) = web_register(web, &format!("lai{t}")).await;
    assert_eq!(status, 200, "{body}");

    // Lời để trống thì hộp chỉ có tiêu đề.
    let (status, out) = save(api, |v| v["notice_text"] = json!("")).await;
    assert_eq!(status, 200, "{out}");
    assert_eq!(site(web).await["notice"]["text"], "");
    assert_eq!(site(web).await["notice"]["title"], "OPEN BETA");

    // Tắt thông báo: chữ còn trong cấu hình, trang web không nhận.
    let (status, out) = save(api, |v| v["notice_show"] = json!(false)).await;
    assert_eq!(status, 200, "{out}");
    assert_eq!(site(web).await["notice"], Value::Null);

    drop_admin(store.as_ref(), api).await;
}
