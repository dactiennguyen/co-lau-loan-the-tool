//! Xác minh và đổi Gmail trên web qua HTTP thật (docs/rules/public-api.md#gmail, docs/rules/verify.md#trên-web): tắt khi
//! chưa cấu hình, gửi mã (thư giả, không gọi Resend), chờ gửi lại, mã sai, xác minh; đổi Gmail cần mật khẩu và mã gửi tới
//! Gmail mới (Gmail cũ đã xác minh: cả mã gửi tới Gmail cũ), Gmail cũ nhận thư báo, mã Quên mật khẩu cũ hết dùng, chờ một
//! ngày mới đổi tiếp.

use std::net::SocketAddr;
use std::sync::{Arc, Mutex};
use std::time::Duration;

use game_core::common::Date;
use game_core::rules::RegisterForm;
use game_core::verify::VerifyRules;
use game_public::Public;
use game_server::email::{self, KeyChange, MailSender, OutMail};
use game_server::{verify, Shared};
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
    fn last(&self) -> OutMail {
        self.sent.lock().unwrap().last().expect("có thư").clone()
    }

    fn last_code(&self) -> String {
        let text = self.last().text;
        let at = text.find("là:").expect("có mã") + "là:".len();
        text[at..].trim_start()[..6].to_string()
    }

    fn count(&self) -> usize {
        self.sent.lock().unwrap().len()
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
    fn retry_after(&self) -> Option<u64> {
        self.head.lines().find_map(|l| {
            let (k, v) = l.split_once(": ")?;
            k.eq_ignore_ascii_case("retry-after")
                .then(|| v.trim().parse().ok())?
        })
    }
}

/// HTTP/1.1 tối thiểu (một request mỗi kết nối), như recover_http.rs.
async fn http(addr: SocketAddr, method: &str, path: &str, cookie: &str, body: &str) -> Reply {
    let mut s = TcpStream::connect(addr).await.unwrap();
    let extra = if body.is_empty() {
        ""
    } else {
        "Content-Type: application/json\r\n"
    };
    let req = format!(
        "{method} {path} HTTP/1.1\r\nHost: 127.0.0.1\r\nX-Forwarded-For: 203.0.113.9\r\n{cookie}{extra}Content-Length: {}\r\nConnection: close\r\n\r\n{body}",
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

/// Khoá phiên giả cho test.
const SECRET: &[u8] = b"khoa-phien-gia-chi-dung-trong-test-0123456789";
const ME: &str = "/api/v1/account/me";
const VERIFY_SEND: &str = "/api/v1/account/verify/send";
const VERIFY: &str = "/api/v1/account/verify";
const EMAIL_SEND: &str = "/api/v1/account/email/send";
const EMAIL: &str = "/api/v1/account/email";

async fn register(shared: &Shared, username: &str, email: &str) {
    let form = RegisterForm {
        username: username.into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        email: email.into(),
    };
    let today = Date {
        year: 2026,
        month: 12,
        day: 18,
    };
    game_server::accounts::register(shared.store.as_ref(), &shared.hashing, form, today)
        .await
        .unwrap();
}

/// Catalog của world.toml với đăng nhập, đăng ký trên web bật (world.toml tắt tới ngày mở cửa).
fn open_web() -> game_core::data::Catalog {
    let mut cat = game_core::data::Catalog::builtin();
    cat.site.login = true;
    cat.site.register = true;
    cat
}

async fn start() -> (SocketAddr, Shared, Arc<Fake>, String) {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = Shared::new(store).with_catalog(open_web());
    let fake = Arc::new(Fake::default());
    shared.email.set_sender(fake.clone());
    register(&shared, "tester_01", "nguyenvanan@gmail.com").await;
    register(&shared, "other_01", "nguoikhac99@gmail.com").await;
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    // Qua X-Forwarded-For để IP không phải loopback (loopback không bị giới hạn).
    let p = Public::new(shared.clone())
        .with_trust_proxy(true)
        .with_session_secret(SECRET)
        .with_requests_per_min(0);
    tokio::spawn(game_public::serve(listener, p));
    let r = http(
        addr,
        "POST",
        "/api/v1/account/login",
        "",
        r#"{"username":"tester_01","password":"secret1"}"#,
    )
    .await;
    assert_eq!(r.status, 200, "{}", r.body);
    let cookie = r
        .head
        .lines()
        .find_map(|l| {
            l.split_once(": ")
                .filter(|(k, _)| k.eq_ignore_ascii_case("set-cookie"))
        })
        .and_then(|(_, v)| v.split(';').next())
        .map(|c| format!("Cookie: {c}\r\n"))
        .expect("có cookie phiên");
    (addr, shared, fake, cookie)
}

async fn mail_on(shared: &Shared) {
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

async fn verify_on(shared: &Shared) {
    let rules = VerifyRules {
        enabled: true,
        required: false,
        ..VerifyRules::default()
    };
    verify::set_settings(shared, rules, "admin").await.unwrap();
}

fn other(code: &str) -> &'static str {
    if code == "000000" {
        "111111"
    } else {
        "000000"
    }
}

#[tokio::test]
async fn verify_gmail_on_the_account_page() {
    let (web, shared, fake, cookie) = start().await;
    let me = http(web, "GET", ME, &cookie, "").await;
    let flags = |r: &Reply| {
        let d = &r.body["data"];
        (
            d["emailVerified"].clone(),
            d["verifyOn"].clone(),
            d["emailChangeOn"].clone(),
            d["emailChangeWait"].clone(),
        )
    };
    assert_eq!(
        flags(&me),
        (json!(false), json!(false), json!(false), json!(0))
    );

    // Chưa đăng nhập: 401; xác minh tắt: 503.
    assert_eq!(http(web, "POST", VERIFY_SEND, "", "").await.status, 401);
    let r = http(web, "POST", VERIFY_SEND, &cookie, "").await;
    assert_eq!(
        (r.status, r.error()),
        (503, "Chức năng xác minh Gmail đang tắt")
    );

    mail_on(&shared).await;
    verify_on(&shared).await;
    let me = http(web, "GET", ME, &cookie, "").await;
    assert_eq!(
        flags(&me),
        (json!(false), json!(true), json!(true), json!(0))
    );

    let r = http(web, "POST", VERIFY_SEND, &cookie, "").await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "email": "ng•••@gmail.com", "resendAfter": 60 })
    );
    assert_eq!(fake.last().to, "nguyenvanan@gmail.com");
    let code = fake.last_code();
    let r = http(web, "POST", VERIFY_SEND, &cookie, "").await;
    assert_eq!(r.status, 429);
    assert!(r.retry_after().is_some(), "{}", r.head);
    assert!(
        r.error().starts_with("Vừa gửi mã, hãy chờ "),
        "{}",
        r.error()
    );

    let body = |c: &str| json!({ "code": c }).to_string();
    let r = http(web, "POST", VERIFY, &cookie, &body(other(&code))).await;
    assert_eq!(
        (r.status, r.field(), r.error()),
        (400, "code", "Mã không đúng")
    );
    let r = http(web, "POST", VERIFY, &cookie, &body("")).await;
    assert_eq!((r.status, r.field()), (400, "code"));
    let r = http(web, "POST", VERIFY, &cookie, &body(&code)).await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "email": "nguyenvanan@gmail.com", "emailVerified": true })
    );
    let me = http(web, "GET", ME, &cookie, "").await;
    assert_eq!(
        flags(&me),
        (json!(true), json!(true), json!(true), json!(24))
    );

    // Đã xác minh: không gửi mã nữa; vừa xác minh thì chưa đổi Gmail được.
    let r = http(web, "POST", VERIFY_SEND, &cookie, "").await;
    assert_eq!(
        (r.status, r.error()),
        (409, "Gmail của tài khoản đã xác minh rồi")
    );
    let sent = fake.count();
    let r = http(
        web,
        "POST",
        EMAIL_SEND,
        &cookie,
        r#"{"password":"secret1","email":"hommoi2026@gmail.com"}"#,
    )
    .await;
    assert_eq!(r.status, 429, "{}", r.body);
    assert_eq!(
        r.error(),
        "Gmail vừa được xác minh hoặc vừa đổi, hãy chờ 24 giờ nữa rồi mới đổi tiếp"
    );
    assert_eq!(r.retry_after(), Some(24 * 3600));
    assert_eq!(fake.count(), sent);
}

#[tokio::test]
async fn change_gmail_with_the_password_and_a_code_sent_to_the_new_gmail() {
    let (web, shared, fake, cookie) = start().await;
    let send =
        |password: &str, email: &str| json!({ "password": password, "email": email }).to_string();

    // Gửi email tắt: không đổi được.
    let r = http(
        web,
        "POST",
        EMAIL_SEND,
        &cookie,
        &send("secret1", "hommoi2026@gmail.com"),
    )
    .await;
    assert_eq!(r.status, 503, "{}", r.body);
    assert_eq!(
        r.error(),
        "Chưa đổi được Gmail lúc này vì máy chủ chưa gửi được thư, hãy thử lại sau"
    );

    // Chỉ cần Gửi email chạy, không cần bật xác minh.
    mail_on(&shared).await;
    let me = http(web, "GET", ME, &cookie, "").await;
    assert_eq!(me.body["data"]["emailChangeOn"], true);
    assert_eq!(me.body["data"]["verifyOn"], false);

    // Có mã Quên mật khẩu gửi tới Gmail cũ: đổi Gmail xong thì mã đó hết dùng.
    let r = http(
        web,
        "POST",
        "/api/v1/account/forgot",
        "",
        r#"{"username":"tester_01"}"#,
    )
    .await;
    assert_eq!(r.status, 200, "{}", r.body);
    let reset_code = fake.last_code();

    // Thứ tự lỗi: Gmail sai dạng (trước mật khẩu), mật khẩu, Gmail đang dùng, Gmail của nick khác.
    let r = http(web, "POST", EMAIL_SEND, &cookie, &send("", "")).await;
    assert_eq!((r.status, r.field()), (400, "email"));
    let r = http(
        web,
        "POST",
        EMAIL_SEND,
        &cookie,
        &send("secret1", "ten@yahoo.com"),
    )
    .await;
    assert_eq!((r.status, r.field()), (400, "email"));
    let r = http(
        web,
        "POST",
        EMAIL_SEND,
        &cookie,
        &send("", "hommoi2026@gmail.com"),
    )
    .await;
    assert_eq!(
        (r.status, r.field(), r.error()),
        (400, "password", "Vui lòng nhập mật khẩu hiện tại!")
    );
    let r = http(
        web,
        "POST",
        EMAIL_SEND,
        &cookie,
        &send("sai_mk", "hommoi2026@gmail.com"),
    )
    .await;
    assert_eq!(
        (r.status, r.field(), r.error()),
        (400, "password", "Mật khẩu hiện tại không đúng")
    );
    let r = http(
        web,
        "POST",
        EMAIL_SEND,
        &cookie,
        &send("secret1", "nguyen.vanan@gmail.com"),
    )
    .await;
    assert_eq!(
        (r.status, r.field(), r.error()),
        (400, "email", "Gmail mới phải khác Gmail đang dùng!")
    );
    let r = http(
        web,
        "POST",
        EMAIL_SEND,
        &cookie,
        &send("secret1", "nguoi.khac99@gmail.com"),
    )
    .await;
    assert_eq!((r.status, r.field()), (400, "email"), "{}", r.body);

    let r = http(
        web,
        "POST",
        EMAIL_SEND,
        &cookie,
        &send("secret1", " HomMoi2026@gmail.com "),
    )
    .await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "email": "ho•••@gmail.com", "resendAfter": 60 })
    );
    let mail = fake.last();
    assert_eq!(mail.to, "hommoi2026@gmail.com");
    assert_eq!(mail.subject, "Mã đổi Gmail Thập Nhị Sứ Quân");
    let code = fake.last_code();

    let change = |email: &str, code: &str| json!({ "email": email, "code": code }).to_string();
    let r = http(
        web,
        "POST",
        EMAIL,
        &cookie,
        &change("hommoi2026@gmail.com", other(&code)),
    )
    .await;
    assert_eq!(
        (r.status, r.field(), r.error()),
        (400, "code", "Mã không đúng")
    );
    // Mã gắn với Gmail đã xin: đổi sang hòm khác bằng mã đó không được.
    let r = http(
        web,
        "POST",
        EMAIL,
        &cookie,
        &change("hommoi2027@gmail.com", &code),
    )
    .await;
    assert_eq!((r.status, r.field()), (400, "code"), "{}", r.body);
    let r = http(
        web,
        "POST",
        EMAIL,
        &cookie,
        &change("hommoi2026@gmail.com", &code),
    )
    .await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "email": "hommoi2026@gmail.com", "emailVerified": true })
    );

    // Gmail cũ nhận thư báo.
    let notice = fake.last();
    assert_eq!(notice.to, "nguyenvanan@gmail.com");
    assert_eq!(
        notice.subject,
        "Gmail tài khoản Thập Nhị Sứ Quân đã được đổi"
    );
    assert!(notice.text.contains("ho•••@gmail.com"), "{}", notice.text);

    // Phiên web vẫn dùng được; Gmail mới đã xác minh; phải chờ một ngày mới đổi tiếp.
    let me = http(web, "GET", ME, &cookie, "").await;
    let d = &me.body["data"];
    assert_eq!(
        (&d["email"], &d["emailVerified"], &d["emailChangeWait"]),
        (&json!("hommoi2026@gmail.com"), &json!(true), &json!(24))
    );
    let r = http(
        web,
        "POST",
        EMAIL_SEND,
        &cookie,
        &send("secret1", "hommoi2028@gmail.com"),
    )
    .await;
    assert_eq!(r.status, 429, "{}", r.body);
    // Gửi lại mã cũ cũng bị chặn: vừa đổi, phải chờ một ngày.
    let r = http(
        web,
        "POST",
        EMAIL,
        &cookie,
        &change("hommoi2026@gmail.com", &code),
    )
    .await;
    assert_eq!(r.status, 429, "{}", r.body);

    let r = http(
        web,
        "POST",
        "/api/v1/account/reset",
        "",
        &json!({ "username": "tester_01", "code": reset_code, "password": "newpass1", "confirm": "newpass1" })
            .to_string(),
    )
    .await;
    assert_eq!((r.status, r.field()), (400, "code"), "{}", r.body);

    // Database có Gmail mới, đã xác minh.
    let a = shared
        .store
        .find_account("tester_01")
        .await
        .unwrap()
        .unwrap();
    assert_eq!(a.email, "hommoi2026@gmail.com");
    assert!(a.email_verified_at.is_some());
}

/// Gmail cũ đã xác minh: đổi Gmail cần thêm mã gửi tới Gmail cũ. Người chỉ biết mật khẩu (không có hòm cũ) không đổi được
/// Gmail, nên không chiếm được đường Quên mật khẩu.
#[tokio::test]
async fn a_verified_gmail_must_confirm_the_change_with_its_own_code() {
    let (web, shared, fake, cookie) = start().await;
    mail_on(&shared).await;
    // Xác minh từ hai ngày trước: hết thời gian chờ đổi.
    let two_days_ago = (shared.clock)() - 2 * 24 * 3_600_000;
    verify::set_by_admin(&shared, "tester_01", true, two_days_ago)
        .await
        .unwrap();

    let r = http(
        web,
        "POST",
        EMAIL_SEND,
        &cookie,
        &json!({ "password": "secret1", "email": "hommoi2026@gmail.com" }).to_string(),
    )
    .await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "email": "ho•••@gmail.com", "oldEmail": "ng•••@gmail.com", "resendAfter": 60 })
    );
    let mails = fake.sent.lock().unwrap().clone();
    let (to_new, to_old) = (&mails[mails.len() - 2], &mails[mails.len() - 1]);
    assert_eq!(to_new.to, "hommoi2026@gmail.com");
    assert_eq!(to_old.to, "nguyenvanan@gmail.com");
    assert_eq!(to_old.subject, "Xác nhận đổi Gmail Thập Nhị Sứ Quân");
    assert!(to_old.text.contains("ho•••@gmail.com"), "{}", to_old.text);
    let code_of = |m: &OutMail| {
        let at = m.text.find("là:").expect("có mã") + "là:".len();
        m.text[at..].trim_start()[..6].to_string()
    };
    let (code, old_code) = (code_of(to_new), code_of(to_old));

    let change = |code: &str, old: &str| {
        json!({ "email": "hommoi2026@gmail.com", "code": code, "oldCode": old }).to_string()
    };
    // Thiếu mã Gmail cũ: không đổi.
    let r = http(web, "POST", EMAIL, &cookie, &change(&code, "")).await;
    assert_eq!((r.status, r.field()), (400, "oldCode"), "{}", r.body);
    // Mã Gmail cũ sai: không đổi; mã Gmail mới vẫn dùng được, chỉ gõ lại mã Gmail cũ.
    let r = http(
        web,
        "POST",
        EMAIL,
        &cookie,
        &change(&code, other(&old_code)),
    )
    .await;
    assert_eq!(
        (r.status, r.field(), r.error()),
        (400, "oldCode", "Mã không đúng")
    );
    let a = shared
        .store
        .find_account("tester_01")
        .await
        .unwrap()
        .unwrap();
    assert_eq!(a.email, "nguyenvanan@gmail.com");

    let r = http(web, "POST", EMAIL, &cookie, &change(&code, &old_code)).await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({ "email": "hommoi2026@gmail.com", "emailVerified": true })
    );
    let notice = fake.last();
    assert_eq!(notice.to, "nguyenvanan@gmail.com");
    assert_eq!(
        notice.subject,
        "Gmail tài khoản Thập Nhị Sứ Quân đã được đổi"
    );
}
