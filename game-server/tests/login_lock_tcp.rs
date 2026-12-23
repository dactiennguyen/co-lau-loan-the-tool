//! Chặn dò mật khẩu qua TCP (`docs/rules/register-guard.md#chặn-dò-mật-khẩu`): lần sai đếm qua mọi kết nối, đang chặn
//! (theo IP hay theo tài khoản) thì mật khẩu đúng cũng bị từ chối trừ lần kèm vé, hết khoảng thì mở. Server tính cả loopback và dùng đồng hồ giả, nên
//! test không chờ theo giờ thật. IP khác nhau: test trong `game_server::register_guard` (qua TCP mọi kết nối là 127.0.0.1).

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;

use common::*;
use game_core::common::time::MINUTE_MS;
use game_core::data::Catalog;
use game_core::register_guard::GuardRules;
use game_protocol::{c2s, s2c};
use game_server::client::{self, read_frame, write_frame};
use game_server::limits::Limits;
use game_server::register_guard::set_settings;
use game_server::{Shared, MAX_LOGIN_FAILS};
use game_storage::MemoryStore;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const WRONG: &str = "Sai tên tài khoản hoặc mật khẩu";
const LOCKED_15: &str = "Đăng nhập sai quá nhiều lần, hãy thử lại sau 15 phút.";

/// Server tính cả loopback (mọi kết nối của test là 127.0.0.1), đồng hồ `clock`.
async fn start_with(rules: GuardRules, clock: fn() -> u64) -> (std::net::SocketAddr, Shared) {
    let mut kept = None;
    let addr = start(
        Arc::new(MemoryStore::default()),
        Catalog::sample(),
        fixed_day,
        |s| {
            let s = s.with_clock(clock).with_limits(Limits {
                limit_loopback: true,
                ..Limits::none()
            });
            kept = Some(s.clone());
            s
        },
    )
    .await;
    let shared = kept.unwrap();
    set_settings(&shared, rules, "admin").await.unwrap();
    (addr, shared)
}

async fn hello(addr: std::net::SocketAddr) -> (OwnedReadHalf, OwnedWriteHalf) {
    let (mut r, mut w) = connect(addr).await;
    let f = call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    assert_eq!(f.opcode, s2c::WELCOME);
    (r, w)
}

/// Đăng ký trên một kết nối riêng, trả vé đăng nhập server cấp.
async fn register(addr: std::net::SocketAddr, user: &str) -> String {
    let (mut r, mut w) = hello(addr).await;
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form(user)),
    )
    .await;
    assert!(client::result(find(&got, s2c::REGISTER_RESULT))
        .unwrap()
        .is_ok());
    client::ticket(find(&got, s2c::LOGIN_TICKET)).unwrap()
}

/// Một lần Login trên kết nối mới: các gói trả lời và câu lỗi (`None`: đăng nhập được).
async fn login_once(
    addr: std::net::SocketAddr,
    body: &[u8],
) -> (Vec<u16>, Option<String>, Option<String>) {
    let (mut r, mut w) = hello(addr).await;
    let got = exchange(&mut r, &mut w, c2s::LOGIN, body).await;
    let ticket = got
        .iter()
        .find(|f| f.opcode == s2c::LOGIN_TICKET)
        .and_then(|f| client::ticket(&f.payload));
    let error = client::result(find(&got, s2c::LOGIN_RESULT)).unwrap().err();
    (opcodes(&got), error, ticket)
}

/// `n` lần sai mật khẩu của `user`, mỗi kết nối tối đa 4 lần (lần thứ 5 thì server ngắt kết nối).
async fn fail_logins(addr: std::net::SocketAddr, user: &str, n: u32) {
    let per_conn = MAX_LOGIN_FAILS - 1;
    let mut left = n;
    while left > 0 {
        let (mut r, mut w) = hello(addr).await;
        for _ in 0..left.min(per_conn) {
            let body = client::login(user, "sai-mat-khau");
            let got = exchange(&mut r, &mut w, c2s::LOGIN, &body).await;
            assert_eq!(opcodes(&got), vec![s2c::LOGIN_RESULT]);
            let e = client::result(&got[0].payload).unwrap().unwrap_err();
            assert_eq!(e, WRONG);
            left -= 1;
        }
    }
}

static IP_CLOCK: AtomicU64 = AtomicU64::new(1_800_000_000_000);

fn ip_clock() -> u64 {
    IP_CLOCK.load(Ordering::Relaxed)
}

/// Mặc định (captcha tắt hết): lần sai thứ 31 của một IP qua nhiều kết nối bị từ chối, mật khẩu đúng cũng vậy, tới khi
/// hết khoảng. Người đang chơi sau cùng IP đó (Login kèm vé còn hạn của tài khoản mình) vẫn vào được.
#[tokio::test]
async fn the_thirty_first_wrong_login_from_an_ip_is_refused_unless_it_carries_a_ticket() {
    let (addr, shared) = start_with(GuardRules::default(), ip_clock).await;
    let rules = shared.guard.rules();
    assert!(!rules.captcha_login_game && !rules.captcha_login_web);
    assert_eq!(rules.login_ip_fails, 30);
    let ticket = register(addr, "an_khoa_ip").await;
    let other_ticket = register(addr, "binh_khoa_ip").await;

    // Ba mươi lần sai với tên không có tài khoản, trên nhiều kết nối (trước đây mỗi kết nối mới lại được 5 lần, không
    // giới hạn): chỉ tính cho IP, không tài khoản nào bị chặn riêng.
    fail_logins(addr, "ten_bia_khoa_ip", 30).await;
    // Lần kế tiếp, kết nối mới: bị từ chối, không kiểm mật khẩu (mật khẩu đúng cũng không vào), tài khoản nào cũng vậy.
    let wrong = client::login("an_khoa_ip", "sai-mat-khau");
    let right = client::login("an_khoa_ip", "secret1");
    let other = client::login("binh_khoa_ip", "secret1");
    for body in [&wrong, &right, &other] {
        let (ops, error, _) = login_once(addr, body).await;
        assert_eq!(ops, vec![s2c::LOGIN_RESULT]);
        assert_eq!(error.as_deref(), Some(LOCKED_15));
    }
    // Vé của tài khoản khác, vé bịa: như không có vé.
    for bad in [other_ticket.as_str(), "0123456789abcdef0123456789abcdef"] {
        let body = client::login_captcha("an_khoa_ip", "secret1", 0, bad);
        assert_eq!(
            login_once(addr, &body).await.1.as_deref(),
            Some(LOCKED_15),
            "{bad}"
        );
    }
    // Máy đang chơi tự nối lại kèm vé của mình: IP đang bị chặn vẫn được kiểm mật khẩu, vào được, vé giữ nguyên.
    let with_ticket = client::login_captcha("an_khoa_ip", "secret1", 0, &ticket);
    let (ops, error, kept) = login_once(addr, &with_ticket).await;
    assert_eq!(error, None);
    assert_eq!(ops, vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
    assert_eq!(kept.as_deref(), Some(ticket.as_str()));
    // Kèm vé mà sai mật khẩu: là một lần sai thường, và vé bị bỏ (không dò tiếp được bằng vé đó).
    let stale = client::login_captcha("binh_khoa_ip", "sai-mat-khau", 0, &other_ticket);
    assert_eq!(login_once(addr, &stale).await.1.as_deref(), Some(WRONG));
    let again = client::login_captcha("binh_khoa_ip", "secret1", 0, &other_ticket);
    assert_eq!(login_once(addr, &again).await.1.as_deref(), Some(LOCKED_15));

    // Một kết nối bị từ chối mãi thì bị ngắt như sai mật khẩu (5 lần).
    let (mut r, mut w) = hello(addr).await;
    for _ in 1..MAX_LOGIN_FAILS {
        let got = exchange(&mut r, &mut w, c2s::LOGIN, &right).await;
        assert_eq!(opcodes(&got), vec![s2c::LOGIN_RESULT]);
    }
    write_frame(&mut w, c2s::LOGIN, &right).await.unwrap();
    let mut last = Vec::new();
    while let Ok(f) = read_frame(&mut r).await {
        last.push(f);
    }
    assert_eq!(opcodes(&last), vec![s2c::LOGIN_RESULT, s2c::ERROR]);

    // Các lần bị từ chối không tính thêm: đúng 15 phút sau các lần sai là vào được.
    let t0 = ip_clock();
    IP_CLOCK.store(t0 + 15 * MINUTE_MS - 1, Ordering::Relaxed);
    let (_, error, _) = login_once(addr, &right).await;
    assert_eq!(
        error.as_deref(),
        Some("Đăng nhập sai quá nhiều lần, hãy thử lại sau 1 phút.")
    );
    IP_CLOCK.store(t0 + 15 * MINUTE_MS, Ordering::Relaxed);
    let (ops, error, _) = login_once(addr, &right).await;
    assert_eq!(error, None);
    assert_eq!(ops, vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
}

static ACCOUNT_CLOCK: AtomicU64 = AtomicU64::new(1_800_000_000_000);

fn account_clock() -> u64 {
    ACCOUNT_CLOCK.load(Ordering::Relaxed)
}

/// Chặn theo tài khoản (tắt giới hạn theo IP vì mọi kết nối của test chung một IP): mật khẩu đúng không kèm vé bị từ
/// chối, kèm vé còn hạn thì vào được; tài khoản khác không bị ảnh hưởng.
#[tokio::test]
async fn a_locked_account_refuses_the_right_password_unless_the_login_carries_its_ticket() {
    let rules = GuardRules {
        login_ip_fails: 0,
        ..GuardRules::default()
    };
    let (addr, _) = start_with(rules, account_clock).await;
    let ticket = register(addr, "an_khoa_nick").await;
    let other_ticket = register(addr, "binh_khoa_nick").await;
    fail_logins(addr, "an_khoa_nick", 10).await;

    // Người dò (không có vé): mật khẩu đúng cũng bị từ chối, tên gõ kiểu khác vẫn là tài khoản đó.
    let right = client::login(" An_Khoa_Nick ", "secret1");
    let (ops, error, _) = login_once(addr, &right).await;
    assert_eq!(ops, vec![s2c::LOGIN_RESULT]);
    assert_eq!(error.as_deref(), Some(LOCKED_15));
    // Vé của tài khoản khác, vé bịa: như không có vé.
    for bad in [other_ticket.as_str(), "0123456789abcdef0123456789abcdef"] {
        let body = client::login_captcha("an_khoa_nick", "secret1", 0, bad);
        assert_eq!(
            login_once(addr, &body).await.1.as_deref(),
            Some(LOCKED_15),
            "{bad}"
        );
    }
    // Tài khoản khác, cùng IP: đăng nhập như thường.
    let other = client::login("binh_khoa_nick", "secret1");
    assert_eq!(login_once(addr, &other).await.1, None);

    // Máy của chủ tài khoản tự nối lại kèm vé: vào được, vé giữ nguyên, vào game được.
    let with_ticket = client::login_captcha("an_khoa_nick", "secret1", 0, &ticket);
    let (mut r, mut w) = hello(addr).await;
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &with_ticket).await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
    assert!(client::result(find(&got, s2c::LOGIN_RESULT))
        .unwrap()
        .is_ok());
    assert_eq!(
        client::ticket(find(&got, s2c::LOGIN_TICKET)).unwrap(),
        ticket
    );
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(find(&got, s2c::ENTER_RESULT), &[0u8][..]);
    // Vẫn đang chặn với người không có vé.
    assert_eq!(login_once(addr, &right).await.1.as_deref(), Some(LOCKED_15));

    // Kèm vé mà sai mật khẩu (người cầm vé cũ sau khi mật khẩu bị đổi): là một lần sai thường, và vé bị bỏ.
    let stale = client::login_captcha("an_khoa_nick", "sai-mat-khau", 0, &ticket);
    assert_eq!(login_once(addr, &stale).await.1.as_deref(), Some(WRONG));
    assert_eq!(
        login_once(addr, &with_ticket).await.1.as_deref(),
        Some(LOCKED_15)
    );

    // Hết khoảng (tính từ lần sai kèm vé vừa rồi): đăng nhập bằng mật khẩu như thường, có vé mới.
    ACCOUNT_CLOCK.fetch_add(15 * MINUTE_MS, Ordering::Relaxed);
    let (ops, error, fresh) = login_once(addr, &right).await;
    assert_eq!(error, None);
    assert_eq!(ops, vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
    assert_ne!(fresh.unwrap(), ticket);
}

static OFF_CLOCK: AtomicU64 = AtomicU64::new(1_800_000_000_000);

fn off_clock() -> u64 {
    OFF_CLOCK.load(Ordering::Relaxed)
}

/// Quản trị viên tắt cả hai giới hạn: như server cũ (chỉ còn 5 lần sai mỗi kết nối), không có vé.
#[tokio::test]
async fn both_limits_off_is_the_old_behaviour() {
    let rules = GuardRules {
        login_ip_fails: 0,
        login_account_fails: 0,
        ..GuardRules::default()
    };
    let (addr, shared) = start_with(rules, off_clock).await;
    let (mut r, mut w) = hello(addr).await;
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("an_tat")),
    )
    .await;
    assert_eq!(opcodes(&got), vec![s2c::REGISTER_RESULT]);
    fail_logins(addr, "an_tat", 30).await;
    let right = client::login("an_tat", "secret1");
    let (ops, error, _) = login_once(addr, &right).await;
    assert_eq!((ops, error), (vec![s2c::LOGIN_RESULT], None));

    // Bật lại giới hạn theo tài khoản với 2 lần: có hiệu lực ngay ở lần sai sau.
    let rules = GuardRules {
        login_ip_fails: 0,
        login_account_fails: 2,
        ..GuardRules::default()
    };
    set_settings(&shared, rules, "admin").await.unwrap();
    fail_logins(addr, "an_tat", 2).await;
    assert_eq!(login_once(addr, &right).await.1.as_deref(), Some(LOCKED_15));
}

/// Một lần đăng nhập ghi vào lịch sử cái tên client gửi. Tên có byte 0 hay dài cả gói không được làm hỏng lô lịch sử
/// đang ghi (PostgreSQL không nhận byte 0 trong TEXT, không lập chỉ mục được tên quá dài): `history::login_row` làm
/// sạch tên, các dòng khác trong cùng lô vẫn vào database. Cần PostgreSQL (`TEST_DATABASE_URL`).
#[tokio::test]
async fn a_hostile_username_does_not_cost_the_other_history_rows_of_its_batch() {
    use game_core::history::{LoginChannel, LoginResult};
    use game_server::history::{login_row, LOGIN_NAME_MAX};
    use game_storage::{HistoryBatch, LoginFilter, PgStore, Store};

    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect_with(&url, 2).await.unwrap());
    let t = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_nanos();
    let tag = format!("lsu{:x}{:x}", t & 0xffff_ffff, std::process::id());
    let rows_of = |user: String| {
        let pg = pg.clone();
        async move {
            let f = LoginFilter {
                username: Some(user),
                ..Default::default()
            };
            pg.login_log(&f, 50, 0).await.unwrap().rows
        }
    };

    // Một lô ghi thẳng: tên có byte 0, tên dài 20 000 ký tự không nén được, và một dòng bình thường của người khác.
    let mut seed = t as u64 | 1;
    let noise: String = (0..20_000)
        .map(|_| {
            seed = seed
                .wrapping_mul(6_364_136_223_846_793_005)
                .wrapping_add(1_442_695_040_888_963_407);
            char::from(b'a' + ((seed >> 59) as u8 % 26))
        })
        .collect();
    let ip = "203.0.113.7".parse().unwrap();
    let row = |name: String| {
        login_row(
            1,
            name,
            LoginChannel::Game,
            LoginResult::Wrong,
            ip,
            Some(19),
            None,
        )
    };
    let batch = HistoryBatch {
        logins: vec![
            row(format!("{tag}\0nul\u{1}")),
            row(format!("{tag}dai{noise}")),
            row(format!("{tag}thuong")),
        ],
        ..Default::default()
    };
    let long = batch.logins[1].username.clone();
    assert_eq!(long.chars().count(), LOGIN_NAME_MAX);
    pg.history_write(batch).await.unwrap();
    for user in [format!("{tag}nul"), long, format!("{tag}thuong")] {
        assert_eq!(rows_of(user.clone()).await.len(), 1, "{user}");
    }

    // Qua cổng game: Login với tên có byte 0 và tên rất dài, rồi một lần sai tên bình thường trên cùng kết nối (cùng lô
    // ghi). Dòng của lần bình thường phải vào database.
    let addr = start(pg.clone(), Catalog::sample(), fixed_day, |s| s).await;
    let (mut r, mut w) = hello(addr).await;
    let plain = format!("{tag}tcp");
    let hostile = [
        format!("{tag}\0tcp0"),
        format!("{tag}{}", "x".repeat(2_000)),
        plain.clone(),
    ];
    for user in &hostile {
        let body = client::login(user, "sai-mat-khau");
        let got = exchange(&mut r, &mut w, c2s::LOGIN, &body).await;
        // Tên không thể là tài khoản được trả lời như sai tên (và được đếm), không thành "lỗi máy chủ" của một câu
        // truy vấn PostgreSQL từ chối.
        let refused = client::result(find(&got, s2c::LOGIN_RESULT)).unwrap();
        assert_eq!(refused.err().as_deref(), Some(WRONG), "{user:?}");
    }
    let short: String = hostile[1].chars().take(LOGIN_NAME_MAX).collect();
    for user in [plain, format!("{tag}tcp0"), short] {
        let mut found = false;
        for _ in 0..200 {
            if !rows_of(user.clone()).await.is_empty() {
                found = true;
                break;
            }
            tokio::time::sleep(std::time::Duration::from_millis(50)).await;
        }
        assert!(found, "lịch sử đăng nhập thiếu dòng của {user}");
    }
}
