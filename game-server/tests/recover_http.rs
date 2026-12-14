//! Quên mật khẩu qua HTTP thật (docs/rules/public-api.md#quên-mật-khẩu, docs/rules/recover.md): tắt khi chưa cấu hình,
//! gửi mã tới Gmail (thư giả, không gọi Resend), chờ gửi lại, mã sai, đặt lại rồi đăng nhập bằng mật khẩu mới, giới hạn
//! request chỉ tính `POST`.

use std::net::SocketAddr;
use std::sync::{Arc, Mutex};
use std::time::Duration;

use game_core::common::Date;
use game_core::rules::RegisterForm;
use game_public::Public;
use game_server::email::{self, KeyChange, MailSender, OutMail};
use game_server::Shared;
use game_storage::{BoxFuture, MemoryStore, Store};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::{TcpListener, TcpStream};

#[derive(Default)]
struct Fake {
    sent: Mutex<Vec<OutMail>>,
}

impl MailSender for Fake {
    fn send<'a>(
        &'a self,
        _api_key: &'a str,
        _from: &'a str,
        mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>> {
        Box::pin(async move {
            self.sent.lock().unwrap().push(mail.clone());
            Ok(())
        })
    }
}

impl Fake {
    fn last_code(&self) -> String {
        let sent = self.sent.lock().unwrap();
        let text = &sent.last().expect("có thư").text;
        let at = text.find("là:").expect("có mã") + "là:".len();
        text[at..].trim_start()[..6].to_string()
    }
}

struct Reply {
    status: u16,
    head: String,
    body: Value,
}

impl Reply {
    fn error(&self) -> &str {
        self.body["error"].as_str().unwrap_or_default()
    }
    fn field(&self) -> &str {
        self.body["details"]["field"].as_str().unwrap_or_default()
    }
}

/// HTTP/1.1 tối thiểu (một request mỗi kết nối), như public_http.rs.
async fn http(addr: SocketAddr, method: &str, path: &str, body: &str) -> Reply {
    http_with(addr, method, path, "", body).await
}

/// `headers`: thêm vào request, mỗi dòng kết thúc bằng `\r\n`.
async fn http_with(addr: SocketAddr, method: &str, path: &str, headers: &str, body: &str) -> Reply {
    let mut s = TcpStream::connect(addr).await.unwrap();
    let extra = if body.is_empty() {
        ""
    } else {
        "Content-Type: application/json\r\n"
    };
    let req = format!(
        "{method} {path} HTTP/1.1\r\nHost: 127.0.0.1\r\nX-Forwarded-For: 203.0.113.9\r\n{headers}{extra}Content-Length: {}\r\nConnection: close\r\n\r\n{body}",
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
    assert_eq!(body["status"], status, "envelope: {body}");
    Reply {
        status,
        head: head.to_string(),
        body,
    }
}

async fn start(per_min: u32) -> (SocketAddr, Shared, Arc<Fake>) {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = Shared::new(store);
    let fake = Arc::new(Fake::default());
    shared.email.set_sender(fake.clone());
    let form = RegisterForm {
        username: "tester_01".into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        email: "nguyenvanan@gmail.com".into(),
    };
    let today = Date {
        year: 2026,
        month: 12,
        day: 12,
    };
    game_server::accounts::register(shared.store.as_ref(), &shared.hashing, form, today)
        .await
        .unwrap();
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    // Qua X-Forwarded-For để IP không phải loopback (loopback không bị giới hạn).
    let p = Public::new(shared.clone())
        .with_trust_proxy(true)
        .with_session_secret(SECRET)
        .with_requests_per_min(per_min);
    tokio::spawn(game_public::serve(listener, p));
    (addr, shared, fake)
}

async fn turn_on(shared: &Shared) {
    email::set_settings(
        shared,
        true,
        "Anh Hùng Loạn Thế <no-reply@anhhungloanthe.com>",
        KeyChange::Set("re_test_123456789".into()),
        "admin",
    )
    .await
    .unwrap();
}

/// Khoá phiên giả cho test.
const SECRET: &[u8] = b"khoa-phien-gia-chi-dung-trong-test-0123456789";
const FORGOT: &str = "/api/v1/account/forgot";
const RESET: &str = "/api/v1/account/reset";

#[tokio::test]
async fn forgot_password_by_gmail_code_over_http() {
    let (web, shared, fake) = start(0).await;

    let r = http(web, "GET", FORGOT, "").await;
    assert_eq!(
        (r.status, &r.body["data"]),
        (200, &json!({ "enabled": false }))
    );
    let r = http(web, "POST", FORGOT, r#"{"username":"tester_01"}"#).await;
    assert_eq!(r.status, 503);
    assert_eq!(
        r.error(),
        "Chức năng quên mật khẩu đang tắt, hãy liên hệ quản trị viên"
    );

    turn_on(&shared).await;
    assert_eq!(
        http(web, "GET", FORGOT, "").await.body["data"]["enabled"],
        true
    );

    let r = http(web, "POST", FORGOT, r#"{"username":"nobody_x"}"#).await;
    assert_eq!((r.status, r.field()), (404, "username"));
    let r = http(web, "POST", FORGOT, r#"{"username":" Tester_01 "}"#).await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "username": "tester_01", "email": "ng•••@gmail.com", "resendAfter": 60 })
    );
    let r = http(web, "POST", FORGOT, r#"{"username":"tester_01"}"#).await;
    assert_eq!(r.status, 429);
    assert!(
        r.head.to_lowercase().contains("retry-after: "),
        "{}",
        r.head
    );
    assert!(r.error().starts_with("Vừa gửi mã, hãy chờ "));

    let code = fake.last_code();
    let body = |code: &str, p: &str, c: &str| {
        json!({ "username": "tester_01", "code": code, "password": p, "confirm": c }).to_string()
    };
    let r = http(web, "POST", RESET, &body(&code, "newpass1", "other")).await;
    assert_eq!((r.status, r.field()), (400, "confirm"));
    let r = http(web, "POST", RESET, &body(&code, "123", "123")).await;
    assert_eq!((r.status, r.field()), (400, "password"));
    let wrong = if code == "000000" { "111111" } else { "000000" };
    let r = http(web, "POST", RESET, &body(wrong, "newpass1", "newpass1")).await;
    assert_eq!(
        (r.status, r.field(), r.error()),
        (400, "code", "Mã không đúng")
    );
    let r = http(web, "POST", RESET, &body("", "newpass1", "newpass1")).await;
    assert_eq!((r.status, r.field()), (400, "code"));

    let r = http(web, "POST", RESET, &body(&code, "newpass1", "newpass1")).await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(r.body["data"], json!({ "username": "tester_01" }));
    let store = shared.store.as_ref();
    let login = |p: &'static str| {
        game_server::accounts::login_checked(store, &shared.hashing, "tester_01", p, 0)
    };
    assert!(login("newpass1").await.is_ok());
    assert!(login("secret1").await.is_err());
    // Mã chỉ dùng một lần.
    let r = http(web, "POST", RESET, &body(&code, "again12", "again12")).await;
    assert_eq!((r.status, r.field()), (400, "code"));
}

/// Đổi mật khẩu trên web thì mã Quên mật khẩu gửi trước đó hết dùng (như khi quản trị viên đặt lại).
#[tokio::test]
async fn changing_the_password_drops_the_pending_code() {
    let (web, shared, fake) = start(0).await;
    turn_on(&shared).await;
    let r = http(web, "POST", FORGOT, r#"{"username":"tester_01"}"#).await;
    assert_eq!(r.status, 200, "{}", r.body);
    let code = fake.last_code();

    let login = r#"{"username":"tester_01","password":"secret1"}"#;
    let r = http(web, "POST", "/api/v1/account/login", login).await;
    assert_eq!(r.status, 200, "{}", r.body);
    let cookie = r
        .head
        .lines()
        .find_map(|l| {
            l.split_once(": ")
                .filter(|(k, _)| k.eq_ignore_ascii_case("set-cookie"))
        })
        .and_then(|(_, v)| v.split(';').next())
        .expect("có cookie phiên");
    let r = http_with(
        web,
        "POST",
        "/api/v1/account/password",
        &format!("Cookie: {cookie}\r\n"),
        r#"{"current":"secret1","password":"matkhau_moi","confirm":"matkhau_moi"}"#,
    )
    .await;
    assert_eq!(r.status, 200, "{}", r.body);

    let body = json!({ "username": "tester_01", "code": code, "password": "newpass1", "confirm": "newpass1" });
    let r = http(web, "POST", RESET, &body.to_string()).await;
    assert_eq!((r.status, r.field()), (400, "code"), "{}", r.body);
}

#[tokio::test]
async fn only_posts_count_against_the_request_limit() {
    let (web, shared, _) = start(1).await;
    turn_on(&shared).await;
    for _ in 0..3 {
        assert_eq!(http(web, "GET", FORGOT, "").await.status, 200);
    }
    assert_eq!(
        http(web, "POST", FORGOT, r#"{"username":"tester_01"}"#)
            .await
            .status,
        200
    );
    let r = http(web, "POST", RESET, r#"{"username":"tester_01"}"#).await;
    assert_eq!(r.status, 429);
    assert_eq!(r.error(), "Gửi quá nhiều yêu cầu, hãy thử lại sau ít phút");
}
