//! Quên mật khẩu qua HTTP thật (docs/rules/public-api.md#quên-mật-khẩu, docs/rules/recover.md): tắt khi chưa cấu hình,
//! gửi mã tới Gmail (thư giả, không gọi Resend), trả lời như nhau dù có tài khoản hay không, mã sai, đặt lại rồi đăng
//! nhập bằng mật khẩu mới, giới hạn xin mã mỗi IP, giới hạn sai mã mỗi ngày, giới hạn request chỉ tính `POST`.

use std::net::SocketAddr;
use std::sync::atomic::{AtomicU64, Ordering};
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

    fn count(&self) -> usize {
        self.sent.lock().unwrap().len()
    }

    /// Chờ tới khi đã có `n` thư: server gửi thư ở task riêng sau khi đã trả lời `POST /account/forgot`.
    async fn until(&self, n: usize) {
        for _ in 0..3000 {
            if self.count() >= n {
                return;
            }
            tokio::time::sleep(Duration::from_millis(10)).await;
        }
        panic!("chưa có thư thứ {n} sau 30 giây");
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
    start_at(per_min, game_core::common::time::now_ms).await
}

/// Catalog của world.toml với đăng nhập, đăng ký trên web bật (world.toml tắt tới ngày mở cửa).
fn open_web() -> game_core::data::Catalog {
    let mut cat = game_core::data::Catalog::builtin();
    cat.site.login = true;
    cat.site.register = true;
    cat
}

/// Như `start`, server dùng đồng hồ `clock`.
async fn start_at(per_min: u32, clock: fn() -> u64) -> (SocketAddr, Shared, Arc<Fake>) {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = Shared::new(store)
        .with_catalog(open_web())
        .with_clock(clock);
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
        "Thập Nhị Sứ Quân <no-reply@thapnhisuquan.com>",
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

    let r = http(web, "POST", FORGOT, r#"{"username":"  "}"#).await;
    assert_eq!((r.status, r.field()), (400, "username"));
    // Tên không có: cùng mã, cùng dạng thân với tên có thật (không 404, không có Gmail đã che), không có thư nào.
    let r = http(web, "POST", FORGOT, r#"{"username":" Nobody_X "}"#).await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "username": "nobody_x", "resendAfter": 60 })
    );
    let r = http(web, "POST", FORGOT, r#"{"username":" Tester_01 "}"#).await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "username": "tester_01", "resendAfter": 60 })
    );
    fake.until(1).await;
    assert_eq!(fake.sent.lock().unwrap()[0].to, "nguyenvanan@gmail.com");
    let code = fake.last_code();
    // Xin lại quá sớm: vẫn 200 như trên, không có thư mới (mã đã gửi còn dùng được: đặt lại ở dưới dùng mã đó).
    let r = http(web, "POST", FORGOT, r#"{"username":"tester_01"}"#).await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "username": "tester_01", "resendAfter": 60 })
    );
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
    // Cả buổi chỉ có một thư: tên không có và lần xin lại quá sớm không gửi gì.
    assert_eq!(fake.count(), 1);
}

/// Tài khoản không có Gmail (tài khoản cũ giữ số điện thoại): trả lời như mọi tên khác, không có thư.
#[tokio::test]
async fn an_account_without_gmail_gets_the_same_reply() {
    let (web, shared, fake) = start(0).await;
    turn_on(&shared).await;
    let mut old = shared
        .store
        .find_account("tester_01")
        .await
        .unwrap()
        .unwrap();
    old.username = "tester_cu".into();
    old.email = "0912345678".into();
    shared.store.insert_account(old).await.unwrap();
    let r = http(web, "POST", FORGOT, r#"{"username":"tester_cu"}"#).await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "username": "tester_cu", "resendAfter": 60 })
    );
    // Tài khoản có Gmail xin sau đó nhận thư: lúc ấy task của lần xin trước đã chạy xong mà không gửi gì.
    let r = http(web, "POST", FORGOT, r#"{"username":"tester_01"}"#).await;
    assert_eq!(r.status, 200, "{}", r.body);
    fake.until(1).await;
    assert_eq!(fake.count(), 1);
    assert_eq!(fake.sent.lock().unwrap()[0].to, "nguyenvanan@gmail.com");
}

/// Mỗi IP xin 5 lần mỗi giờ, tên nào cũng tính: một máy không dò tên, không đốt số thư của dịch vụ gửi thư.
#[tokio::test]
async fn one_ip_asks_for_five_codes_an_hour() {
    let (web, shared, fake) = start(0).await;
    turn_on(&shared).await;
    for n in 0..5 {
        let body = json!({ "username": format!("khong_co_{n}") }).to_string();
        assert_eq!(http(web, "POST", FORGOT, &body).await.status, 200, "{n}");
    }
    let r = http(web, "POST", FORGOT, r#"{"username":"tester_01"}"#).await;
    assert_eq!(r.status, 429, "{}", r.body);
    assert_eq!(
        r.error(),
        "Địa chỉ này đã xin mã quá nhiều lần, hãy thử lại sau 60 phút"
    );
    assert!(
        r.head.to_lowercase().contains("retry-after: 3600"),
        "{}",
        r.head
    );
    // IP khác (header `X-Forwarded-For` sau cùng) không bị ảnh hưởng.
    let other = "X-Forwarded-For: 203.0.113.10\r\n";
    let r = http_with(web, "POST", FORGOT, other, r#"{"username":"tester_01"}"#).await;
    assert_eq!(r.status, 200, "{}", r.body);
    fake.until(1).await;
    assert_eq!(fake.count(), 1);
}

/// 00:30 giờ Việt Nam của một ngày.
static DAY_CLOCK: AtomicU64 = AtomicU64::new(
    20_000 * game_core::common::time::DAY_MS - game_core::common::time::VN_OFFSET_MS
        + 30 * game_core::common::time::MINUTE_MS,
);

fn day_clock() -> u64 {
    DAY_CLOCK.load(Ordering::Relaxed)
}

/// Xin mã mới sau mỗi 4 lần sai (để không chạm 5 lần sai của một mã): trước đây dò được mãi, giờ lần sai thứ 20 trong
/// ngày khoá đặt lại của tài khoản tới hôm sau.
#[tokio::test]
async fn twenty_wrong_codes_in_a_day_lock_the_reset_until_tomorrow() {
    use game_core::common::time::{DAY_MS, MINUTE_MS};
    const DAY_LIMIT: &str =
        "Tài khoản này đã xin mã hoặc nhập sai mã quá nhiều lần trong hôm nay, hãy thử lại vào ngày mai";
    let (web, shared, fake) = start_at(0, day_clock).await;
    turn_on(&shared).await;
    let reset = |code: String| {
        json!({ "username": "tester_01", "code": code, "password": "newpass1", "confirm": "newpass1" })
            .to_string()
    };
    let ask = |n: usize| async move {
        // Mỗi lần một IP: không chạm giới hạn xin mã của IP.
        let from = format!("X-Forwarded-For: 203.0.113.{}\r\n", 100 + n);
        http_with(web, "POST", FORGOT, &from, r#"{"username":"tester_01"}"#).await
    };
    let mut wrongs = 0;
    for sent in 1..=5 {
        assert_eq!(ask(sent).await.status, 200);
        fake.until(sent).await;
        let code = fake.last_code();
        let wrong = if code == "000000" { "111111" } else { "000000" };
        for _ in 0..4 {
            wrongs += 1;
            let r = http(web, "POST", RESET, &reset(wrong.into())).await;
            if wrongs < 20 {
                assert_eq!(
                    (r.status, r.error()),
                    (400, "Mã không đúng"),
                    "lần sai {wrongs}"
                );
            } else {
                assert_eq!((r.status, r.error()), (429, DAY_LIMIT));
                // Mã đúng cũng không dùng được nữa.
                let r = http(web, "POST", RESET, &reset(code.clone())).await;
                assert_eq!((r.status, r.error()), (429, DAY_LIMIT));
            }
        }
        DAY_CLOCK.fetch_add(13 * MINUTE_MS, Ordering::Relaxed);
    }
    // Xin mã nữa trong ngày: web vẫn nhận 200 như mọi khi, nhưng server không gửi thư.
    assert_eq!(ask(6).await.status, 200);
    let now = day_clock();
    match game_server::email::request_code(&shared, "tester_01", now).await {
        Err(game_server::email::ForgotError::Recover(e)) => {
            assert_eq!(e, game_core::recover::RecoverError::DayLimit)
        }
        other => panic!("{other:?}"),
    }
    assert_eq!(fake.count(), 5);
    // Hôm sau: xin được mã, đặt lại được.
    DAY_CLOCK.fetch_add(DAY_MS, Ordering::Relaxed);
    assert_eq!(ask(7).await.status, 200);
    fake.until(6).await;
    let r = http(web, "POST", RESET, &reset(fake.last_code())).await;
    assert_eq!(r.status, 200, "{}", r.body);
}

/// Đổi mật khẩu trên web thì mã Quên mật khẩu gửi trước đó hết dùng (như khi quản trị viên đặt lại).
#[tokio::test]
async fn changing_the_password_drops_the_pending_code() {
    let (web, shared, fake) = start(0).await;
    turn_on(&shared).await;
    let r = http(web, "POST", FORGOT, r#"{"username":"tester_01"}"#).await;
    assert_eq!(r.status, 200, "{}", r.body);
    fake.until(1).await;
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
