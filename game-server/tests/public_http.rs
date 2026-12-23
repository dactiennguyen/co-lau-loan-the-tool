//! API công khai qua HTTP thật (docs/rules/public-api.md): đăng ký từ web rồi đăng nhập qua cổng game, lỗi từng ô,
//! trùng tên, giới hạn đăng ký theo IP dùng chung với cổng game, X-Forwarded-For chỉ khi bật, giới hạn request, lỗi
//! HTTP dạng JSON, số liệu ngày đăng ký; trên bộ nhớ và PostgreSQL (`TEST_DATABASE_URL`).

mod common;

use game_core::register_guard::GuardRules;
use game_server::register_guard::set_settings;
use std::net::SocketAddr;
use std::sync::{Arc, OnceLock};
use std::time::Duration;

use common::*;
use game_core::common::Date;
use game_core::data::Catalog;
use game_protocol::c2s;
use game_public::Public;
use game_server::client;
use game_server::limits::Limits;
use game_server::{serve, Shared};
use game_storage::{MemoryStore, PgStore, Store};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::{TcpListener, TcpStream};

const LIMITED: &str = "Địa chỉ này đã đăng ký quá nhiều tài khoản, hãy thử lại sau";

/// Số ngày riêng của lần chạy (sau 29/11/2026, chưa tới 2080): số liệu đăng ký trên PostgreSQL dùng chung không lẫn với
/// lần chạy khác. Ngày sinh 2000-01-15 của form vẫn hợp lệ.
fn run_day() -> Date {
    static DAY: OnceLock<i64> = OnceLock::new();
    let d = *DAY.get_or_init(|| {
        let ms = std::time::SystemTime::now()
            .duration_since(std::time::UNIX_EPOCH)
            .unwrap()
            .as_millis() as i64;
        fixed_day().days() + 1 + ms % 19_000
    });
    Date::from_days(d)
}

fn tag() -> String {
    let ms = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_nanos();
    format!("{:08}", ms / 1000 % 100_000_000)
}

/// Cổng game và API công khai dùng chung một `Shared`.
async fn start_pair(
    store: Arc<dyn Store>,
    limits: Limits,
    tune: impl FnOnce(Public) -> Public,
) -> (SocketAddr, SocketAddr) {
    // Giới hạn đếm trong database (docs/rules/register-guard.md) không reset khi dựng server mới: tắt ở đây để các test
    // này chỉ đo bộ đếm trong bộ nhớ (`GAME_REGISTERS_PER_IP`); giới hạn database có test riêng.
    let no_db_limits = GuardRules {
        per_ip_hour: 0,
        per_subnet_hour: 0,
        ..GuardRules::default()
    };
    start_pair_with(store, limits, no_db_limits, tune).await
}

/// Như `start_pair`, với luật chống lập nick cho trước.
async fn start_pair_with(
    store: Arc<dyn Store>,
    limits: Limits,
    rules: GuardRules,
    tune: impl FnOnce(Public) -> Public,
) -> (SocketAddr, SocketAddr) {
    let game = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let public = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addrs = (game.local_addr().unwrap(), public.local_addr().unwrap());
    let shared = Shared::with_today(store, run_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(Catalog::sample())
        .with_seed(42)
        .with_limits(limits);
    set_settings(&shared, rules, "test").await.unwrap();
    tokio::spawn(serve(game, shared.clone()));
    let p = tune(Public::new(shared).with_requests_per_min(0));
    tokio::spawn(game_public::serve(public, p));
    addrs
}

struct Reply {
    status: u16,
    head: String,
    /// Envelope đầy đủ.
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

/// HTTP/1.1 tối thiểu (một request mỗi kết nối) để khỏi thêm thư viện client.
async fn http(addr: SocketAddr, method: &str, path: &str, extra: &str, body: &str) -> Reply {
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
    assert_eq!(body["status"], status, "envelope: {body}");
    assert_eq!(body["success"], (200..300).contains(&status), "{body}");
    assert!(body["traceId"].as_str().is_some_and(|t| t.len() == 36));
    // Envelope ghi đường dẫn không kèm tham số.
    assert_eq!(body["path"], path.split('?').next().unwrap());
    assert!(
        head.to_lowercase()
            .contains("content-type: application/json"),
        "{head}"
    );
    Reply {
        status,
        head: head.to_string(),
        body,
    }
}

const JSON: &str = "Content-Type: application/json\r\n";

fn web_form(user: &str) -> Value {
    json!({
        "username": user,
        "password": "secret1",
        "confirm": "secret1",
        "fullName": "Nguyễn Văn An",
        "birthday": "2000-01-15",
        "email": gmail(user.trim()),
    })
}

async fn register(addr: SocketAddr, extra: &str, body: &Value) -> Reply {
    http(
        addr,
        "POST",
        "/api/v1/account/register",
        &format!("{JSON}{extra}"),
        &body.to_string(),
    )
    .await
}

/// Đăng ký qua cổng game (gói Register).
async fn tcp_register(game: SocketAddr, user: &str) -> Result<(), String> {
    let (mut r, mut w) = connect(game).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form(user)),
    )
    .await;
    client::result(&f.payload).unwrap().map(|_| ())
}

async fn signups(store: &dyn Store) -> (u32, u32) {
    let d = run_day().days();
    store
        .day_counts(d, d)
        .await
        .unwrap()
        .first()
        .map_or((0, 0), |c| (c.signups, c.active))
}

async fn flow(store: Arc<dyn Store>, tag: &str) {
    let (game, web) = start_pair(store.clone(), Limits::none(), |p| p).await;

    let r = http(web, "GET", "/api/v1/health", "", "").await;
    assert_eq!((r.status, &r.body["data"]), (200, &json!({ "ok": true })));

    // Đăng ký: tên chuẩn hoá như trong game, rồi đăng nhập được qua cổng game.
    let user = format!("web_{tag}");
    let before = signups(store.as_ref()).await;
    let r = register(web, "", &web_form(&format!("  WEB_{tag} "))).await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(r.body["data"], json!({ "username": user }));
    assert!(r.head.to_lowercase().contains("cache-control: no-store"));
    let a = store.find_account(&user).await.unwrap().unwrap();
    assert_eq!(
        (a.full_name.as_str(), a.email.as_str()),
        ("Nguyễn Văn An", gmail(&user).as_str())
    );
    // Ngày đăng ký được ghi; chưa vào game nên chưa tính người vào game.
    assert_eq!(signups(store.as_ref()).await, (before.0 + 1, before.1));
    let (_r, _w) = login(game, &user).await;
    assert_eq!(signups(store.as_ref()).await, (before.0 + 1, before.1 + 1));

    // Trùng tên (khác hoa thường): 409, câu của game, ô tên.
    // Mỗi Gmail một nick: tên khác, Gmail cũ (thêm dấu chấm) thì báo ở ô email.
    let mut same = web_form(&format!("khac_{tag}"));
    same["email"] = json!(gmail(&user).replacen("web", "w.eb", 1));
    let r = register(web, "", &same).await;
    assert_eq!(r.status, 400, "{}", r.body);
    assert_eq!(r.body["details"]["field"], "email");
    let r = register(web, "", &web_form(&user.to_uppercase())).await;
    assert_eq!(
        (r.status, r.error(), r.field()),
        (409, "Tên tài khoản đã có người dùng", "username")
    );

    // Mỗi ô sai: 400, câu báo như trong game, đúng ô.
    let bad = format!("bad_{tag}");
    let cases: [(&str, Value, &str); 9] = [
        ("username", json!("abc"), "Tên tài khoản từ 6 đến 50 ký tự!"),
        (
            "username",
            json!("tên có dấu"),
            "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!",
        ),
        ("password", json!("123"), "Mật khẩu từ 6 đến 50 ký tự!"),
        (
            "confirm",
            json!("secret2"),
            "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!",
        ),
        ("fullName", json!("  "), "Vui lòng nhập họ và tên!"),
        ("birthday", json!(""), "Vui lòng chọn ngày sinh!"),
        ("birthday", json!("2000-02-30"), "Ngày sinh không hợp lệ!"),
        (
            "email",
            json!("nguyenvanan@yahoo.com"),
            "Chỉ nhận email Gmail (đuôi @gmail.com)!",
        ),
        (
            "email",
            json!("an@gmail.com"),
            "Địa chỉ Gmail không hợp lệ!",
        ),
    ];
    for (key, value, msg) in cases {
        let mut f = web_form(&bad);
        f[key] = value;
        let r = register(web, "", &f).await;
        assert_eq!((r.status, r.error(), r.field()), (400, msg, key), "{key}");
    }
    // Ngày sinh sau hôm nay (giờ server).
    let mut f = web_form(&bad);
    let d = Date::from_days(run_day().days() + 1);
    f["birthday"] = json!(format!("{:04}-{:02}-{:02}", d.year, d.month, d.day));
    let r = register(web, "", &f).await;
    assert_eq!(
        (r.status, r.error(), r.field()),
        (400, "Ngày sinh không được sau hôm nay!", "birthday")
    );
    // Thiếu trường như để trống ô đó.
    let mut f = web_form(&bad);
    f.as_object_mut().unwrap().remove("email");
    let r = register(web, "", &f).await;
    assert_eq!((r.status, r.field()), (400, "email"));
    assert!(store.find_account(&bad).await.unwrap().is_none());

    // Trường lạ, JSON hỏng, thiếu Content-Type: 400 không có ô.
    let mut f = web_form(&bad);
    f["role"] = json!("admin");
    let r = register(web, "", &f).await;
    assert_eq!(r.status, 400);
    assert!(r.error().contains("role"), "{}", r.body);
    assert!(r.body.get("details").is_none());
    let r = http(
        web,
        "POST",
        "/api/v1/account/register",
        JSON,
        "{\"username\":",
    )
    .await;
    assert_eq!(r.status, 400);
    let r = http(
        web,
        "POST",
        "/api/v1/account/register",
        "",
        &web_form(&bad).to_string(),
    )
    .await;
    assert_eq!(
        (r.status, r.error()),
        (
            400,
            "Thân request phải là JSON (Content-Type: application/json)"
        )
    );
    // Thân quá 4 KB: 413.
    let mut f = web_form(&bad);
    f["fullName"] = json!("a".repeat(5000));
    let r = register(web, "", &f).await;
    assert_eq!(
        (r.status, r.error()),
        (413, "Thân request quá lớn (tối đa 4 KB)")
    );
    // Sai method, đường dẫn không có: JSON tiếng Việt.
    let r = http(web, "GET", "/api/v1/account/register", "", "").await;
    assert_eq!(
        (r.status, r.error()),
        (405, "Đường dẫn này không nhận method đó")
    );
    let r = http(web, "POST", "/api/v1/health", JSON, "{}").await;
    assert_eq!(r.status, 405);
    for path in ["/", "/api/v1/admin/auth/login", "/api/v1/account"] {
        let r = http(web, "GET", path, "", "").await;
        assert_eq!((r.status, r.error()), (404, "Không có đường dẫn API này"));
    }
    assert!(store.find_account(&bad).await.unwrap().is_none());
}

/// Lượt đăng ký của một IP là một bộ đếm cho cả web và cổng game; lần không thành không tốn lượt.
async fn limits_shared(store: Arc<dyn Store>, tag: &str) {
    let limits = Limits {
        registers_per_ip: 2,
        register_window: Duration::from_secs(3600),
        limit_loopback: true,
        ..Limits::none()
    };
    // Web làm hết lượt thì cổng game cũng bị chặn.
    let (game, web) = start_pair(store.clone(), limits, |p| p).await;
    let mut bad = web_form(&format!("la_{tag}"));
    bad["email"] = json!("x@yahoo.com");
    assert_eq!(register(web, "", &bad).await.status, 400);
    assert_eq!(
        register(web, "", &web_form(&format!("la_{tag}")))
            .await
            .status,
        200
    );
    assert_eq!(
        register(web, "", &web_form(&format!("la_{tag}")))
            .await
            .status,
        409,
        "trùng tên không tốn lượt"
    );
    assert_eq!(
        register(web, "", &web_form(&format!("lb_{tag}")))
            .await
            .status,
        200
    );
    assert_eq!(
        tcp_register(game, &format!("lc_{tag}")).await,
        Err(LIMITED.into())
    );
    let r = register(web, "", &web_form(&format!("ld_{tag}"))).await;
    assert_eq!((r.status, r.error()), (429, LIMITED));
    assert!(store
        .find_account(&format!("ld_{tag}"))
        .await
        .unwrap()
        .is_none());

    // Cổng game làm hết lượt thì web cũng bị chặn.
    let (game, web) = start_pair(store.clone(), limits, |p| p).await;
    tcp_register(game, &format!("le_{tag}")).await.unwrap();
    assert_eq!(
        register(web, "", &web_form(&format!("lf_{tag}")))
            .await
            .status,
        200
    );
    let r = register(web, "", &web_form(&format!("lg_{tag}"))).await;
    assert_eq!((r.status, r.error()), (429, LIMITED));
    assert_eq!(
        tcp_register(game, &format!("lh_{tag}")).await,
        Err(LIMITED.into())
    );
}

#[tokio::test]
async fn register_on_the_web_in_memory() {
    flow(Arc::new(MemoryStore::default()), &tag()).await;
}

#[tokio::test]
async fn register_limits_are_shared_with_the_game_port_in_memory() {
    limits_shared(Arc::new(MemoryStore::default()), &tag()).await;
}

#[tokio::test]
async fn register_and_login_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let t = tag();
    // Một test cho cả ba (cùng ngày `run_day` trên database dùng chung: chạy song song thì đếm số liệu lẫn nhau).
    flow(pg.clone(), &t).await;
    limits_shared(pg.clone(), &t).await;
    login_flow(pg.clone(), &t).await;
    password_flow(pg, &t).await;
}

/// `X-Forwarded-For` chỉ có hiệu lực khi bật `GAME_PUBLIC_TRUST_PROXY`; loopback không bị giới hạn theo IP (như cổng game).
#[tokio::test]
async fn forwarded_for_only_counts_when_trusted() {
    let limits = Limits {
        registers_per_ip: 1,
        register_window: Duration::from_secs(3600),
        ..Limits::none()
    };
    let t = tag();
    let xff = |ip: &str| format!("X-Forwarded-For: {ip}\r\n");

    // Không tin proxy: header bị bỏ qua, IP là 127.0.0.1 (không tính), nên không bị chặn.
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (_, web) = start_pair(store, limits, |p| p).await;
    for i in 0..3 {
        let r = register(web, &xff("203.0.113.5"), &web_form(&format!("xa{i}_{t}"))).await;
        assert_eq!(r.status, 200, "{}", r.body);
    }

    // Tin proxy: mỗi IP trong header một lượt; người gọi tự thêm IP ở đầu header không có tác dụng.
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (game, web) = start_pair(store, limits, |p| p.with_trust_proxy(true)).await;
    let r = register(web, &xff("203.0.113.5"), &web_form(&format!("xb0_{t}"))).await;
    assert_eq!(r.status, 200);
    let r = register(web, &xff("203.0.113.5"), &web_form(&format!("xb1_{t}"))).await;
    assert_eq!((r.status, r.error()), (429, LIMITED));
    let r = register(
        web,
        &xff("198.51.100.1, 203.0.113.5"),
        &web_form(&format!("xb2_{t}")),
    )
    .await;
    assert_eq!(r.status, 429);
    let r = register(web, &xff("203.0.113.6"), &web_form(&format!("xb3_{t}"))).await;
    assert_eq!(r.status, 200);
    // Không có header: IP kết nối (loopback, không tính); cổng game cũng vậy.
    let r = register(web, "", &web_form(&format!("xb4_{t}"))).await;
    assert_eq!(r.status, 200);
    tcp_register(game, &format!("xb5_{t}")).await.unwrap();
}

/// Giới hạn request mỗi IP (`GAME_PUBLIC_REQUESTS_PER_MIN`): chỉ đăng ký, đăng nhập (có băm mật khẩu) tính.
#[tokio::test]
async fn requests_per_minute_per_ip() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (_, web) = start_pair(store, Limits::none(), |p| {
        p.with_trust_proxy(true)
            .with_requests_per_min(2)
            .with_session_secret(SECRET)
    })
    .await;
    let a = "X-Forwarded-For: 203.0.113.7\r\n";
    let t = tag();
    assert_eq!(
        register(web, a, &web_form(&format!("rl_{t}"))).await.status,
        200
    );
    assert_eq!(
        login_web(web, a, &format!("rl_{t}"), "sai_roi")
            .await
            .status,
        401
    );
    let r = register(web, a, &web_form(&format!("rm_{t}"))).await;
    assert_eq!(
        (r.status, r.error()),
        (429, "Gửi quá nhiều yêu cầu, hãy thử lại sau ít phút")
    );
    // Cửa sổ 60 s bắt đầu từ request đầu; băm mật khẩu ở bản debug trên máy bận có thể mất vài giây.
    let retry: u64 = r
        .head
        .to_lowercase()
        .lines()
        .find_map(|l| l.strip_prefix("retry-after: "))
        .and_then(|v| v.trim().parse().ok())
        .unwrap_or_else(|| panic!("{}", r.head));
    assert!((20..=30).contains(&retry), "{}", r.head);
    assert_eq!(login_web(web, a, "abcdef", "abcdef").await.status, 429);
    // Đường dẫn khác không tính.
    for _ in 0..5 {
        assert_eq!(http(web, "GET", "/api/v1/health", a, "").await.status, 200);
        assert_eq!(
            http(web, "GET", "/api/v1/account/me", a, "").await.status,
            401
        );
        assert_eq!(http(web, "GET", "/api/v1/nope", a, "").await.status, 404);
    }
    let b = "X-Forwarded-For: 203.0.113.8\r\n";
    assert_eq!(login_web(web, b, "abcdef", "abcdef").await.status, 401);
    // Loopback (không header) không tính, như giới hạn theo IP của cổng game.
    for _ in 0..4 {
        assert_eq!(login_web(web, "", "abcdef", "abcdef").await.status, 401);
    }
}

const SECRET: &[u8] = b"khoa-thu-phien-dang-nhap-du-32-byte!!";

fn cookie_of(r: &Reply) -> Option<String> {
    r.head
        .lines()
        .find(|l| l.to_lowercase().starts_with("set-cookie:"))
        .map(|l| l.split_once(':').unwrap().1.trim().to_string())
}

fn session_header(set_cookie: &str) -> String {
    format!("Cookie: {}\r\n", set_cookie.split(';').next().unwrap())
}

async fn login_web(web: SocketAddr, extra: &str, user: &str, password: &str) -> Reply {
    http(
        web,
        "POST",
        "/api/v1/account/login",
        &format!("{JSON}{extra}"),
        &json!({ "username": user, "password": password }).to_string(),
    )
    .await
}

async fn me(web: SocketAddr, cookie: &str) -> Reply {
    http(web, "GET", "/api/v1/account/me", cookie, "").await
}

/// Đăng ký → đăng nhập → xem tài khoản; cookie; token sai, hết hạn; đổi mật khẩu, khoá tài khoản; đăng xuất.
async fn login_flow(store: Arc<dyn Store>, tag: &str) {
    let (game, web) = start_pair(store.clone(), Limits::none(), |p| {
        p.with_session_secret(SECRET)
    })
    .await;
    let user = format!("dn_{tag}");
    assert_eq!(register(web, "", &web_form(&user)).await.status, 200);

    let r = login_web(web, "", &user, "sai_mat_khau").await;
    assert_eq!(
        (r.status, r.error()),
        (401, "Sai tên tài khoản hoặc mật khẩu")
    );
    assert!(cookie_of(&r).is_none());
    let r = login_web(web, "", "khongco_ai_ca", "secret1").await;
    assert_eq!(r.status, 401);
    let r = login_web(web, "", "", "").await;
    assert_eq!(
        (r.status, r.error()),
        (400, "Chưa nhập tài khoản và mật khẩu!")
    );
    let r = http(
        web,
        "POST",
        "/api/v1/account/login",
        JSON,
        &json!({ "username": user, "password": "secret1", "remember": true }).to_string(),
    )
    .await;
    assert_eq!(r.status, 400, "trường lạ");

    // Đăng nhập (tên khác hoa thường): cookie HttpOnly, Secure, SameSite=Strict, Path=/api, 7 ngày.
    let r = login_web(web, "", &format!(" {} ", user.to_uppercase()), "secret1").await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(r.body["data"], json!({ "username": user }));
    let set = cookie_of(&r).expect("có Set-Cookie");
    assert!(set.starts_with("ahlt_session="), "{set}");
    for part in [
        "Path=/api",
        "Max-Age=604800",
        "HttpOnly",
        "SameSite=Strict",
        "Secure",
    ] {
        assert!(set.split("; ").any(|p| p == part), "{part} trong {set}");
    }
    let cookie = session_header(&set);

    // Chưa có, sai, hết hạn: 401.
    let r = me(web, "").await;
    assert_eq!((r.status, r.error()), (401, "Bạn chưa đăng nhập"));
    let r = me(web, "Cookie: ahlt_session=abc.def.ghi\r\n").await;
    assert_eq!(
        (r.status, r.error()),
        (401, "Phiên đăng nhập đã hết, hãy đăng nhập lại")
    );
    assert!(cookie_of(&r).unwrap().contains("Max-Age=0"));
    let keys = game_public::Keys::new(SECRET);
    let a = store.find_account(&user).await.unwrap().unwrap();
    let now = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_secs();
    let old = keys.sign(&game_public::session::Claims {
        iss: game_public::session::ISSUER.into(),
        sub: user.clone(),
        pw: keys.password_tag(&a),
        iat: now - 8 * 86_400,
        exp: now - 86_400,
    });
    let r = me(web, &format!("Cookie: ahlt_session={old}\r\n")).await;
    assert_eq!(r.status, 401);
    // Token ký bằng khoá khác.
    let other =
        game_public::Keys::new(b"mot-khoa-khac-hoan-toan-du-32-byte!!").issue(&a, now * 1000);
    assert_eq!(
        me(web, &format!("Cookie: ahlt_session={other}\r\n"))
            .await
            .status,
        401
    );

    // Có phiên: thông tin tài khoản, chưa có nhân vật.
    let r = me(web, &cookie).await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(
        r.body["data"],
        json!({
            "username": user,
            "fullName": "Nguyễn Văn An",
            "email": gmail(&user),
            "emailVerified": false,
            "verifyOn": false,
            "emailChangeOn": false,
            "emailChangeWait": 0,
            "birthday": "2000-01-15",
            "character": null,
        })
    );
    // Tạo nhân vật và vào game qua cổng game: /me thấy nhân vật đang online.
    let (mut gr, mut gw) = login(game, &user).await;
    let name = format!("Web{}", &tag[tag.len() - 5..]);
    call(
        &mut gr,
        &mut gw,
        c2s::CREATE_CHARACTER,
        &client::create(&name, [1, 0, 0, 0, 0, 0]),
    )
    .await;
    enter(&mut gr, &mut gw).await;
    let r = me(web, &cookie).await;
    let c = &r.body["data"]["character"];
    assert_eq!(c["name"], name.as_str(), "{}", r.body);
    assert_eq!((c["level"].as_u64(), &c["online"]), (Some(1), &json!(true)));
    assert_eq!(c["gender"], "Nữ");
    assert!(["Hỏa", "Lôi", "Thủy"].contains(&c["element"].as_str().unwrap()));
    for k in ["xu", "xuKhoa", "kim"] {
        assert!(c[k].is_u64(), "{k}: {c}");
    }
    assert!(!c["map"].as_str().unwrap().is_empty(), "{c}");
    drop((gr, gw));

    // Đổi mật khẩu (quản trị viên đặt lại): phiên cũ hết dùng, mật khẩu mới đăng nhập được.
    let sem = tokio::sync::Semaphore::new(1);
    let (salt, hash, iters) = game_server::accounts::new_password(&sem, "matkhau_moi")
        .await
        .unwrap();
    assert!(store.set_password(&user, salt, hash, iters).await.unwrap());
    let r = me(web, &cookie).await;
    assert_eq!(
        (r.status, r.error()),
        (401, "Phiên đăng nhập đã hết, hãy đăng nhập lại")
    );
    assert_eq!(login_web(web, "", &user, "secret1").await.status, 401);
    let r = login_web(web, "", &user, "matkhau_moi").await;
    assert_eq!(r.status, 200);
    let cookie = session_header(&cookie_of(&r).unwrap());
    assert_eq!(me(web, &cookie).await.status, 200);

    // Khoá tài khoản: phiên đang có bị từ chối ngay bằng câu khoá của game, đăng nhập lại cũng vậy.
    assert!(store.lock(&user, u64::MAX, "phá game").await.unwrap());
    let locked = "Tài khoản đã bị khoá vĩnh viễn. Lý do: phá game";
    let r = me(web, &cookie).await;
    assert_eq!((r.status, r.error()), (403, locked));
    assert!(cookie_of(&r).unwrap().contains("Max-Age=0"));
    let r = login_web(web, "", &user, "matkhau_moi").await;
    assert_eq!((r.status, r.error()), (403, locked));
    assert!(store.unlock(&user).await.unwrap());
    assert_eq!(
        me(web, &cookie).await.status,
        200,
        "mở khoá thì phiên còn hạn dùng lại được"
    );

    // Đăng xuất: xoá cookie.
    let r = http(web, "POST", "/api/v1/account/logout", &cookie, "").await;
    assert_eq!(r.status, 200);
    let set = cookie_of(&r).unwrap();
    assert!(
        set.starts_with("ahlt_session=;") && set.contains("Max-Age=0"),
        "{set}"
    );
    assert_eq!(
        http(web, "GET", "/api/v1/account/logout", "", "")
            .await
            .status,
        405
    );
}

#[tokio::test]
async fn login_and_profile_in_memory() {
    login_flow(Arc::new(MemoryStore::default()), &tag()).await;
}

/// Không đặt khoá phiên: đăng nhập, xem tài khoản trả 503; đăng ký, đăng xuất vẫn chạy; cookie không Secure khi tắt.
#[tokio::test]
async fn login_is_off_without_a_session_secret() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (_, web) = start_pair(store.clone(), Limits::none(), |p| p).await;
    let user = format!("ns_{}", tag());
    assert_eq!(register(web, "", &web_form(&user)).await.status, 200);
    let off = "Đăng nhập trên web chưa được bật, hãy đăng nhập trong game";
    let r = login_web(web, "", &user, "secret1").await;
    assert_eq!((r.status, r.error()), (503, off));
    assert_eq!(
        (
            me(web, "").await.status,
            me(web, "").await.error().to_string()
        ),
        (503, off.to_string())
    );
    assert_eq!(
        http(web, "POST", "/api/v1/account/logout", "", "")
            .await
            .status,
        200
    );

    let (_, web) = start_pair(store, Limits::none(), |p| {
        p.with_session_secret(SECRET).with_cookie_secure(false)
    })
    .await;
    let r = login_web(web, "", &user, "secret1").await;
    let set = cookie_of(&r).unwrap();
    assert!(!set.contains("Secure") && set.contains("HttpOnly"), "{set}");
}

/// Sai mật khẩu nhiều lần từ một IP: chặn IP đó (kể cả mật khẩu đúng), IP khác vẫn đăng nhập được.
#[tokio::test]
async fn login_fails_are_limited_per_ip() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (_, web) = start_pair(store, Limits::none(), |p| {
        p.with_session_secret(SECRET)
            .with_trust_proxy(true)
            .with_login_fails(2)
    })
    .await;
    let user = format!("lf_{}", tag());
    assert_eq!(register(web, "", &web_form(&user)).await.status, 200);
    let a = "X-Forwarded-For: 203.0.113.20\r\n";
    for _ in 0..2 {
        assert_eq!(login_web(web, a, &user, "sai_roi").await.status, 401);
    }
    let r = login_web(web, a, &user, "secret1").await;
    assert_eq!(
        (r.status, r.error()),
        (429, "Sai mật khẩu quá nhiều lần, hãy thử lại sau ít phút")
    );
    assert!(r.head.to_lowercase().contains("retry-after:"));
    let b = "X-Forwarded-For: 203.0.113.21\r\n";
    assert_eq!(login_web(web, b, &user, "secret1").await.status, 200);
    // Loopback không tính (như giới hạn đăng ký): không header là IP 127.0.0.1.
    for _ in 0..3 {
        assert_eq!(login_web(web, "", &user, "sai_roi").await.status, 401);
    }
    assert_eq!(login_web(web, "", &user, "secret1").await.status, 200);
}

/// Chặn dò mật khẩu trên web (docs/rules/register-guard.md#chặn-dò-mật-khẩu), captcha tắt hết: tài khoản bị sai mật
/// khẩu từ nhiều IP (không IP nào chạm giới hạn của IP) thì mật khẩu đúng từ IP mới cũng bị từ chối; tài khoản khác thì
/// không.
#[tokio::test]
async fn login_is_refused_for_an_account_guessed_from_many_ips() {
    const LOCKED: &str = "Đăng nhập sai quá nhiều lần, hãy thử lại sau 15 phút.";
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (_, web) = start_pair(store, Limits::none(), |p| {
        p.with_session_secret(SECRET).with_trust_proxy(true)
    })
    .await;
    let user = format!("lk_{}", tag());
    let other = format!("lm_{}", tag());
    assert_eq!(register(web, "", &web_form(&user)).await.status, 200);
    assert_eq!(register(web, "", &web_form(&other)).await.status, 200);
    // Mười lần sai từ năm IP, mỗi IP hai lần.
    for n in 0..10 {
        let from = format!("X-Forwarded-For: 203.0.113.{}\r\n", 50 + n / 2);
        let r = login_web(web, &from, &user, "sai_roi").await;
        assert_eq!(r.status, 401, "{n}: {}", r.body);
    }
    let fresh = "X-Forwarded-For: 203.0.113.99\r\n";
    let r = login_web(web, fresh, &format!(" {} ", user.to_uppercase()), "secret1").await;
    assert_eq!((r.status, r.error()), (429, LOCKED));
    assert!(
        r.head.to_lowercase().contains("retry-after: 900"),
        "{}",
        r.head
    );
    assert!(cookie_of(&r).is_none());
    // Từ một IP vừa sai cũng vậy; tài khoản khác từ các IP đó vẫn đăng nhập được.
    let used = "X-Forwarded-For: 203.0.113.50\r\n";
    assert_eq!(login_web(web, used, &user, "secret1").await.status, 429);
    assert_eq!(login_web(web, fresh, &other, "secret1").await.status, 200);
    assert_eq!(login_web(web, used, &other, "secret1").await.status, 200);
    // Loopback không tính, không bị chặn (như các giới hạn khác).
    assert_eq!(login_web(web, "", &user, "secret1").await.status, 200);
}

/// Giới hạn lần sai theo IP của chặn dò mật khẩu cũng chạy trên web (tắt giới hạn riêng của web để chỉ đo cái chung):
/// tên bịa cũng tính, đủ ba mươi lần (mặc định) thì IP đó bị từ chối với mọi tài khoản, IP khác thì không.
#[tokio::test]
async fn the_shared_login_lock_counts_wrong_logins_per_ip_on_the_web() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (_, web) = start_pair(store, Limits::none(), |p| {
        p.with_session_secret(SECRET)
            .with_trust_proxy(true)
            .with_login_fails(0)
    })
    .await;
    let user = format!("li_{}", tag());
    assert_eq!(register(web, "", &web_form(&user)).await.status, 200);
    let a = "X-Forwarded-For: 203.0.113.70\r\n";
    for n in 0..GuardRules::default().login_ip_fails {
        // Chưa đủ: mật khẩu đúng vẫn vào được (lần đúng không xoá số đếm).
        if n == 10 {
            assert_eq!(login_web(web, a, &user, "secret1").await.status, 200);
        }
        let r = login_web(web, a, &format!("khong_co_{n}"), "sai_roi").await;
        assert_eq!(r.status, 401, "{n}: {}", r.body);
    }
    let r = login_web(web, a, &user, "secret1").await;
    assert_eq!(r.status, 429);
    assert!(
        r.error().starts_with("Đăng nhập sai quá nhiều lần"),
        "{}",
        r.body
    );
    // Tên bịa không khoá tài khoản nào: IP khác đăng nhập như thường.
    let b = "X-Forwarded-For: 203.0.113.71\r\n";
    assert_eq!(login_web(web, b, &user, "secret1").await.status, 200);
}

/// Mã xác nhận khi đăng nhập trên web (docs/rules/register-guard.md#mã-xác-nhận-khi-đăng-nhập): chỉ IP vừa sai mật khẩu
/// đủ lần mới bị hỏi; mã kiểm trước mật khẩu. Mã đúng: test trong `game_server::register_guard` (HTTP không đọc được đáp án).
#[tokio::test]
async fn login_asks_for_a_code_after_enough_fails() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let rules = GuardRules {
        captcha_login_web: true,
        login_fails_after: 2,
        ..GuardRules::default()
    };
    let (_, web) = start_pair_with(store, Limits::none(), rules, |p| {
        p.with_session_secret(SECRET)
            .with_trust_proxy(true)
            .with_login_fails(50)
    })
    .await;
    let user = format!("lc_{}", tag());
    assert_eq!(register(web, "", &web_form(&user)).await.status, 200);
    let a = "X-Forwarded-For: 203.0.113.40\r\n";
    const FOR_LOGIN: &str = "/api/v1/account/captcha?for=login";
    let mine = format!("{FOR_LOGIN}&username={user}");

    // Chưa sai lần nào: không cần mã; đăng ký cũng không (mã đăng ký tắt).
    let r = http(web, "GET", &mine, a, "").await;
    assert_eq!(
        (
            r.status,
            &r.body["data"]["for"],
            &r.body["data"]["required"]
        ),
        (200, &json!("login"), &json!(false))
    );
    let r = http(web, "GET", "/api/v1/account/captcha", a, "").await;
    assert_eq!(
        (&r.body["data"]["for"], &r.body["data"]["required"]),
        (&json!("register"), &json!(false))
    );
    for _ in 0..2 {
        assert_eq!(login_web(web, a, &user, "sai_roi").await.status, 401);
    }
    // Tài khoản này đã sai đủ 2 lần từ IP này: mật khẩu đúng cũng phải có mã.
    let r = login_web(web, a, &user, "secret1").await;
    assert_eq!(
        (r.status, r.error(), r.field()),
        (400, "Nhập mã xác nhận trong ảnh.", "captcha")
    );
    assert!(cookie_of(&r).is_none());
    // Chưa gõ tên (hay tên khác): chưa có ảnh. Kèm tên tài khoản đó: có ảnh.
    let r = http(web, "GET", FOR_LOGIN, a, "").await;
    assert_eq!(r.body["data"]["required"], false);
    let r = http(web, "GET", &mine, a, "").await;
    let data = &r.body["data"];
    assert_eq!(
        (&data["for"], &data["required"]),
        (&json!("login"), &json!(true))
    );
    let id = data["id"].as_u64().unwrap();
    assert!(id != 0 && data["length"] == 5);
    assert!(data["image"]
        .as_str()
        .unwrap()
        .starts_with("data:image/png;base64,iVBOR"));
    let r = http(
        web,
        "POST",
        "/api/v1/account/login",
        &format!("{JSON}{a}"),
        &json!({ "username": user, "password": "secret1", "captchaId": id, "captcha": "ZZZZ" })
            .to_string(),
    )
    .await;
    assert_eq!(
        (r.status, r.error(), r.field()),
        (400, "Mã xác nhận không đúng.", "captcha")
    );
    // Người khác chung IP không bị hỏi; tài khoản đó từ IP khác cũng không.
    let other = format!("lo_{}", tag());
    assert_eq!(register(web, "", &web_form(&other)).await.status, 200);
    assert_eq!(login_web(web, a, &other, "secret1").await.status, 200);
    let b = "X-Forwarded-For: 203.0.113.41\r\n";
    assert_eq!(login_web(web, b, &user, "secret1").await.status, 200);
    // Tham số lạ: coi như ảnh đăng ký.
    let r = http(web, "GET", "/api/v1/account/captcha?for=khac", a, "").await;
    assert_eq!(r.body["data"]["for"], "register");
}

async fn change_password(web: SocketAddr, extra: &str, body: Value) -> Reply {
    http(
        web,
        "POST",
        "/api/v1/account/password",
        &format!("{JSON}{extra}"),
        &body.to_string(),
    )
    .await
}

fn pw(current: &str, password: &str, confirm: &str) -> Value {
    json!({ "current": current, "password": password, "confirm": confirm })
}

async fn until_kicked(r: &mut tokio::net::tcp::OwnedReadHalf) -> String {
    tokio::time::timeout(Duration::from_secs(20), async {
        loop {
            let f = game_server::client::read_frame(r)
                .await
                .expect("kết nối còn mở");
            if f.opcode == game_protocol::s2c::KICKED {
                return client::kicked(&f.payload).unwrap();
            }
        }
    })
    .await
    .expect("nhận được gói Kicked")
}

/// Đổi mật khẩu trên web: cần phiên; từng ô sai; sai mật khẩu hiện tại tính vào lần sai của IP; thành công thì cookie
/// mới dùng được, cookie cũ hết, mật khẩu cũ không đăng nhập được, nhân vật đang trong game bị đẩy ra.
async fn password_flow(store: Arc<dyn Store>, tag: &str) {
    let (game, web) = start_pair(store.clone(), Limits::none(), |p| {
        p.with_session_secret(SECRET)
            .with_trust_proxy(true)
            .with_login_fails(2)
    })
    .await;
    let user = format!("dm_{tag}");
    assert_eq!(register(web, "", &web_form(&user)).await.status, 200);

    // Chưa đăng nhập.
    let r = change_password(web, "", pw("secret1", "matkhau_moi", "matkhau_moi")).await;
    assert_eq!((r.status, r.error()), (401, "Bạn chưa đăng nhập"));

    let ip = "X-Forwarded-For: 203.0.113.30\r\n";
    let old = session_header(&cookie_of(&login_web(web, ip, &user, "secret1").await).unwrap());
    let with = format!("{old}{ip}");

    // Từng ô sai: 400 kèm ô.
    for (body, field, msg) in [
        (
            pw("", "matkhau_moi", "matkhau_moi"),
            "current",
            "Vui lòng nhập mật khẩu hiện tại!",
        ),
        (
            pw("secret1", "ngan", "ngan"),
            "password",
            "Mật khẩu từ 6 đến 50 ký tự!",
        ),
        (
            pw("secret1", "matkhau_moi", "matkhau_khac"),
            "confirm",
            "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!",
        ),
        (
            pw("secret1", "secret1", "secret1"),
            "password",
            "Mật khẩu mới phải khác mật khẩu hiện tại!",
        ),
    ] {
        let r = change_password(web, &with, body).await;
        assert_eq!(
            (r.status, r.field(), r.error()),
            (400, field, msg),
            "{}",
            r.body
        );
    }
    let r = http(
        web,
        "POST",
        "/api/v1/account/password",
        &format!("{JSON}{with}"),
        &json!({ "current": "secret1", "password": "matkhau_moi", "confirm": "matkhau_moi", "x": 1 })
            .to_string(),
    )
    .await;
    assert_eq!(r.status, 400, "trường lạ");

    // Sai mật khẩu hiện tại: 400 ô current, tính vào lần sai của IP (2 lần thì chặn, kể cả mật khẩu đúng).
    for _ in 0..2 {
        let r = change_password(web, &with, pw("sai_roi", "matkhau_moi", "matkhau_moi")).await;
        assert_eq!(
            (r.status, r.field(), r.error()),
            (400, "current", "Mật khẩu hiện tại không đúng")
        );
    }
    let r = change_password(web, &with, pw("secret1", "matkhau_moi", "matkhau_moi")).await;
    assert_eq!(r.status, 429, "{}", r.body);
    assert_eq!(
        me(web, &old).await.status,
        200,
        "chưa đổi: phiên còn dùng được"
    );
    assert_eq!(login_web(web, "", &user, "secret1").await.status, 200);

    // Nhân vật đang trong game, một trình duyệt khác cũng đang đăng nhập.
    let (mut gr, mut gw) = login(game, &user).await;
    let name = format!("Doi{}", &tag[tag.len() - 5..]);
    call(
        &mut gr,
        &mut gw,
        c2s::CREATE_CHARACTER,
        &client::create(&name, [0, 0, 0, 0, 0, 0]),
    )
    .await;
    enter(&mut gr, &mut gw).await;
    let other = session_header(&cookie_of(&login_web(web, "", &user, "secret1").await).unwrap());

    // Đổi được (IP khác): cookie mới, đẩy nhân vật ra.
    let ip2 = "X-Forwarded-For: 203.0.113.31\r\n";
    let r = change_password(
        web,
        &format!("{old}{ip2}"),
        pw("secret1", "matkhau_moi", "matkhau_moi"),
    )
    .await;
    assert_eq!(r.status, 200, "{}", r.body);
    assert_eq!(r.body["data"], json!({ "username": user, "kicked": true }));
    let set = cookie_of(&r).expect("cookie mới");
    assert!(
        set.contains("HttpOnly") && set.contains("Max-Age=604800"),
        "{set}"
    );
    assert_eq!(
        until_kicked(&mut gr).await,
        "Mật khẩu của tài khoản vừa được đổi, hãy đăng nhập lại"
    );
    drop((gr, gw));
    let fresh = session_header(&set);
    assert_eq!(
        me(web, &fresh).await.status,
        200,
        "trình duyệt này vẫn đăng nhập"
    );
    for c in [&old, &other] {
        let r = me(web, c).await;
        assert_eq!(
            (r.status, r.error()),
            (401, "Phiên đăng nhập đã hết, hãy đăng nhập lại")
        );
    }
    assert_eq!(login_web(web, "", &user, "secret1").await.status, 401);
    assert_eq!(login_web(web, "", &user, "matkhau_moi").await.status, 200);
    // Cookie cũ không đổi tiếp được.
    let r = change_password(web, &old, pw("matkhau_moi", "matkhau_3", "matkhau_3")).await;
    assert_eq!(r.status, 401);
}

#[tokio::test]
async fn change_password_in_memory() {
    password_flow(Arc::new(MemoryStore::default()), &tag()).await;
}

/// Chưa bật đăng nhập web: đổi mật khẩu trả 503 như `/me`.
#[tokio::test]
async fn change_password_needs_sessions() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (_, web) = start_pair(store, Limits::none(), |p| p).await;
    let r = change_password(
        web,
        "Cookie: ahlt_session=abc\r\n",
        pw("secret1", "matkhau_moi", "matkhau_moi"),
    )
    .await;
    assert_eq!(r.status, 503);
}
