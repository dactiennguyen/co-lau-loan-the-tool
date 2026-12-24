//! Ghi nhớ máy qua TCP (docs/rules/remember.md, giao thức 19): đổi một lần mật khẩu đúng lấy mã, đăng nhập bằng mã không
//! gửi mật khẩu, mã sai bị từ chối và bị đếm, đổi mật khẩu hay khoá là thu hồi, hết hạn, tối đa 5 máy. Bản game dưới giao
//! thức 20 bị từ chối ở Hello (tests/refused_tcp.rs).

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::history::LoginResult;
use game_core::register_guard::GuardRules;
use game_protocol::{c2s, s2c, Frame};
use game_server::accounts::remember::{
    FORGETS_PER_CONN, TOKENS_PER_ACCOUNT, TOKEN_DAYS, TOKEN_TTL_MS,
};
use game_server::client::security::op;
use game_server::client::{self, read_frame};
use game_server::{Shared, MAX_LOGIN_FAILS};
use game_storage::{AdminStore, LoginFilter, LoginTokenStore, MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const EXPIRED: &str = "Ghi nhớ đăng nhập trên máy này đã hết hạn, hãy nhập lại mật khẩu";
const DAY_MS: u64 = 24 * 3_600_000;
const START: u64 = 1_800_000_000_000;

type Conn = (OwnedReadHalf, OwnedWriteHalf);

async fn start_with(
    store: Arc<dyn Store>,
    clock: Option<fn() -> u64>,
    rules: Option<GuardRules>,
) -> (std::net::SocketAddr, Shared) {
    let mut kept = None;
    let addr = start(store, Catalog::sample(), fixed_day, |s| {
        let s = match clock {
            Some(clock) => s.with_clock(clock),
            None => s,
        };
        // Tính cả loopback, để lần sai của test chạm được bộ đếm theo IP.
        let s = s.with_limits(game_server::limits::Limits {
            limit_loopback: true,
            ..game_server::limits::Limits::none()
        });
        kept = Some(s.clone());
        s
    })
    .await;
    let shared = kept.unwrap();
    if let Some(rules) = rules {
        game_server::register_guard::set_settings(&shared, rules, "admin")
            .await
            .unwrap();
    }
    (addr, shared)
}

async fn server() -> (std::net::SocketAddr, Shared) {
    start_with(Arc::new(MemoryStore::default()), None, None).await
}

/// Nối và chào bằng giao thức `version`, đọc hết gói sau Welcome (RegisterGuard khi captcha bật).
async fn hello(addr: std::net::SocketAddr, version: u16) -> Conn {
    let (mut r, mut w) = connect(addr).await;
    let got = exchange(&mut r, &mut w, c2s::HELLO, &version.to_be_bytes()).await;
    assert_eq!(got[0].opcode, s2c::WELCOME);
    assert_eq!(got[0].payload[..2], version.to_be_bytes());
    (r, w)
}

async fn newest(addr: std::net::SocketAddr) -> Conn {
    hello(addr, game_protocol::PROTOCOL_VERSION).await
}

/// Register trên kết nối `c`: các gói server trả.
async fn register(c: &mut Conn, user: &str) -> Vec<Frame> {
    let body = client::register(&form(user));
    let got = exchange(&mut c.0, &mut c.1, c2s::REGISTER, &body).await;
    assert!(client::result(find(&got, s2c::REGISTER_RESULT))
        .unwrap()
        .is_ok());
    got
}

/// Login bằng mật khẩu trên kết nối `c`: các gói server trả.
async fn password_login(c: &mut Conn, user: &str, password: &str) -> Vec<Frame> {
    let body = client::login(user, password);
    let got = exchange(&mut c.0, &mut c.1, c2s::LOGIN, &body).await;
    assert!(client::result(find(&got, s2c::LOGIN_RESULT))
        .unwrap()
        .is_ok());
    got
}

/// RememberDevice: mã server cấp, rỗng khi không cấp. Luôn đúng một gói LoginToken.
async fn remember(c: &mut Conn, device: &str) -> String {
    let body = client::remember_device(device);
    let got = exchange(&mut c.0, &mut c.1, c2s::REMEMBER_DEVICE, &body).await;
    let tokens = all(&got, s2c::LOGIN_TOKEN);
    assert_eq!(tokens.len(), 1, "{:?}", opcodes(&got));
    client::token(tokens[0]).unwrap()
}

/// Kết nối mới, đăng nhập bằng mật khẩu, xin mã cho máy `device`.
async fn token_of(addr: std::net::SocketAddr, user: &str, password: &str, device: &str) -> String {
    let mut c = newest(addr).await;
    password_login(&mut c, user, password).await;
    let token = remember(&mut c, device).await;
    assert_eq!(token.len(), 64, "{token}");
    token
}

/// Như [`token_of`], kèm vé của lần mật khẩu đúng (rỗng khi server không cấp vé).
async fn token_and_ticket(
    addr: std::net::SocketAddr,
    user: &str,
    password: &str,
    device: &str,
) -> (String, String) {
    let mut c = newest(addr).await;
    let ticket = ticket_in(&password_login(&mut c, user, password).await);
    let token = remember(&mut c, device).await;
    assert_eq!(token.len(), 64, "{token}");
    (token, ticket)
}

async fn token_frames(c: &mut Conn, user: &str, token: &str) -> Vec<Frame> {
    exchange(
        &mut c.0,
        &mut c.1,
        c2s::LOGIN_TOKEN,
        &client::login_token(user, token),
    )
    .await
}

/// LoginToken trên kết nối mới: `Ok` khi vào được (LoginResult, trước nó là LoginTicket khi server cấp vé), `Err(câu)` khi
/// bị từ chối.
async fn token_login(addr: std::net::SocketAddr, user: &str, token: &str) -> Result<Conn, String> {
    let mut c = newest(addr).await;
    let got = token_frames(&mut c, user, token).await;
    match client::result(find(&got, s2c::LOGIN_RESULT)).unwrap() {
        Ok(_) => {
            assert!(
                [
                    vec![s2c::LOGIN_RESULT],
                    vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]
                ]
                .contains(&opcodes(&got)),
                "{:?}",
                opcodes(&got)
            );
            Ok(c)
        }
        Err(text) => Err(text),
    }
}

/// Vé trong các gói server trả; rỗng khi không có gói LoginTicket.
fn ticket_in(got: &[Frame]) -> String {
    all(got, s2c::LOGIN_TICKET)
        .first()
        .map(|p| client::ticket(p).unwrap())
        .unwrap_or_default()
}

/// Chờ task ghi lịch sử (mỗi giây một lô) tới khi `user` có đủ các kết quả `want`.
async fn logged(store: &dyn Store, user: &str, want: &[LoginResult]) {
    let f = LoginFilter {
        username: Some(user.to_string()),
        ..Default::default()
    };
    for _ in 0..200 {
        let rows = store.login_log(&f, 50, 0).await.unwrap().rows;
        if want.iter().all(|w| rows.iter().any(|r| r.result == *w)) {
            return;
        }
        tokio::time::sleep(std::time::Duration::from_millis(50)).await;
    }
    panic!("lịch sử đăng nhập của {user} chưa có đủ {want:?}");
}

#[tokio::test]
async fn one_password_login_buys_a_token_that_logs_in_without_the_password() {
    let store = Arc::new(MemoryStore::default());
    let (addr, _) = start_with(store.clone(), None, None).await;
    // Đăng ký trong game là vào luôn: máy này xin được mã, đúng một mã.
    let (r, w) = new_player(addr, "nho_may_01", "NhoMayMot").await;
    let mut first = (r, w);
    let token = remember(&mut first, "0123456789abcdef0123456789abcdef").await;
    assert_eq!(token.len(), 64);
    assert!(token.bytes().all(|b| b.is_ascii_hexdigit()));
    assert_eq!(
        remember(&mut first, "").await,
        "",
        "mỗi lần mật khẩu đúng một mã"
    );

    // Kết nối mới: chỉ tên và mã. Vào game như đăng nhập thường, máy cũ bị đẩy ra như khi đăng nhập hai nơi.
    let mut second = token_login(addr, "NHO_MAY_01", &token).await.unwrap();
    assert_eq!(
        remember(&mut second, "").await,
        "",
        "vào bằng mã thì không xin thêm mã"
    );
    enter(&mut second.0, &mut second.1).await;
    loop {
        let f = read_frame(&mut first.0).await.unwrap();
        if f.opcode == s2c::KICKED {
            break;
        }
    }
    // Mã dùng lại được nhiều lần (tự nối lại), mật khẩu vẫn đăng nhập được.
    token_login(addr, "nho_may_01", &token).await.unwrap();
    password_login(&mut newest(addr).await, "nho_may_01", "secret1").await;
    logged(
        store.as_ref(),
        "nho_may_01",
        &[LoginResult::Registered, LoginResult::Token, LoginResult::Ok],
    )
    .await;
}

#[tokio::test]
async fn a_wrong_or_foreign_token_is_refused_counted_and_closes_the_connection() {
    let store = Arc::new(MemoryStore::default());
    let rules = GuardRules {
        captcha_login_game: true,
        login_fails_after: 3,
        ..GuardRules::default()
    };
    let (addr, _) = start_with(store.clone(), None, Some(rules)).await;
    for user in ["chu_ma_01", "ke_la_001"] {
        register(&mut newest(addr).await, user).await;
    }
    let (mine, mine_ticket) = token_and_ticket(addr, "chu_ma_01", "secret1", "").await;
    assert_eq!(mine_ticket.len(), 32);
    let theirs = token_of(addr, "ke_la_001", "secret1", "").await;

    let mut c = newest(addr).await;
    let garbage = "0".repeat(64);
    let tries = [
        ("chu_ma_01", theirs.as_str()),
        ("chu_ma_01", garbage.as_str()),
        ("chu_ma_01", "khong-phai-ma"),
        ("khong_co_ai", mine.as_str()),
    ];
    assert!(tries.len() < MAX_LOGIN_FAILS as usize);
    for (user, token) in tries {
        let got = token_frames(&mut c, user, token).await;
        // LoginToken rỗng (xoá mã đang giữ) rồi LoginResult lỗi.
        assert_eq!(
            opcodes(&got),
            vec![s2c::LOGIN_TOKEN, s2c::LOGIN_RESULT],
            "{user}"
        );
        assert_eq!(client::token(&got[0].payload).unwrap(), "");
        assert_eq!(
            client::result(&got[1].payload).unwrap().unwrap_err(),
            EXPIRED
        );
    }
    // Lần sai thứ năm của kết nối: đóng như sai mật khẩu năm lần.
    let body = client::login_token("ke_la_001", &garbage);
    let f = call(&mut c.0, &mut c.1, c2s::LOGIN_TOKEN, &body).await;
    assert_eq!(f.opcode, s2c::LOGIN_TOKEN);
    assert_eq!(
        read_frame(&mut c.0).await.unwrap().opcode,
        s2c::LOGIN_RESULT
    );
    let f = read_frame(&mut c.0).await.unwrap();
    assert_eq!(f.opcode, s2c::ERROR);
    assert_eq!(
        client::notice(&f.payload).as_deref(),
        Some("Sai mật khẩu quá nhiều lần")
    );
    assert!(read_frame(&mut c.0).await.is_err(), "đã đóng kết nối");

    // Ba lần sai của tài khoản từ IP này đã tính vào bộ đếm hỏi mã xác nhận: mật khẩu đúng cũng bị hỏi mã.
    let mut c = newest(addr).await;
    let got = exchange(
        &mut c.0,
        &mut c.1,
        c2s::LOGIN,
        &client::login("chu_ma_01", "secret1"),
    )
    .await;
    assert!(client::result(find(&got, s2c::LOGIN_RESULT))
        .unwrap()
        .is_err());
    // Mã thật không bị tiêu vì người khác thử. Tài khoản đã chạm ngưỡng hỏi mã: vào bằng mã ghi nhớ cũng bị hỏi mã xác nhận
    // (mở app lại phải nhập mã), kèm vé của lần vào trước (tự nối lại) thì vào thẳng.
    let refused = token_login(addr, "chu_ma_01", &mine).await.unwrap_err();
    assert!(refused.contains("mã xác nhận"), "{refused}");
    let mut c = newest(addr).await;
    let body = client::login_token_captcha("chu_ma_01", &mine, 0, &mine_ticket);
    let got = exchange(&mut c.0, &mut c.1, c2s::LOGIN_TOKEN, &body).await;
    assert!(client::result(find(&got, s2c::LOGIN_RESULT))
        .unwrap()
        .is_ok());
    assert_eq!(ticket_in(&got), mine_ticket, "vé giữ nguyên");
    token_login(addr, "ke_la_001", &theirs).await.unwrap();
    logged(store.as_ref(), "chu_ma_01", &[LoginResult::BadToken]).await;
}

#[tokio::test]
async fn changing_the_password_or_locking_the_account_revokes_every_token() {
    let store = Arc::new(MemoryStore::default());
    let (addr, _) = start_with(store.clone(), None, None).await;
    let (r, w) = new_player(addr, "doi_mk_001", "DoiMatKhau").await;
    let mut playing = (r, w);
    let here = remember(&mut playing, "").await;
    let phone = token_of(addr, "doi_mk_001", "secret1", "").await;
    // Một kết nối khác đã đăng nhập bằng mật khẩu cũ, chưa xin mã.
    let mut stale = newest(addr).await;
    password_login(&mut stale, "doi_mk_001", "secret1").await;

    // Đổi mật khẩu trong game: mọi mã mất, kể cả của máy vừa đổi.
    let body = op(1, &["secret1", "secret2", "secret2"]);
    let got = exchange(&mut playing.0, &mut playing.1, c2s::SECURITY, &body).await;
    assert!(
        client::security::state(all(&got, s2c::SECURITY).last().unwrap())
            .unwrap()
            .ok
    );
    for token in [&here, &phone] {
        assert_eq!(
            token_login(addr, "doi_mk_001", token).await.unwrap_err(),
            EXPIRED
        );
    }
    // Phiên của mật khẩu cũ không đổi được lấy mã; máy vừa gõ đúng mật khẩu thì xin được mã mới.
    assert_eq!(remember(&mut stale, "").await, "");
    let fresh = remember(&mut playing, "").await;
    assert_eq!(fresh.len(), 64);
    token_login(addr, "doi_mk_001", &fresh).await.unwrap();

    // Đặt lại mật khẩu ở nơi khác (web, quên mật khẩu, quản trị viên đều ghi qua `set_password`).
    let (salt, hash, iterations) =
        game_server::accounts::new_password(&tokio::sync::Semaphore::new(1), "secret3")
            .await
            .unwrap();
    assert!(store
        .set_password("doi_mk_001", salt, hash, iterations)
        .await
        .unwrap());
    assert_eq!(
        token_login(addr, "doi_mk_001", &fresh).await.unwrap_err(),
        EXPIRED
    );

    // Khoá tài khoản: mã mất; mở khoá rồi vẫn phải gõ mật khẩu.
    let locked = token_of(addr, "doi_mk_001", "secret3", "").await;
    // Một kết nối đăng nhập xong trước lệnh khoá, chưa vào game (lệnh khoá không đẩy ra được), chưa xin mã.
    let mut before_lock = newest(addr).await;
    password_login(&mut before_lock, "doi_mk_001", "secret3").await;
    assert!(store.lock("doi_mk_001", u64::MAX, "thử").await.unwrap());
    assert_eq!(
        token_login(addr, "doi_mk_001", &locked).await.unwrap_err(),
        EXPIRED
    );
    // Đang khoá: kết nối đó không xin được mã (không thì mã ấy dùng được sau khi mở khoá).
    assert_eq!(remember(&mut before_lock, "").await, "");
    assert_eq!(store.login_token_count("doi_mk_001", 0).await.unwrap(), 0);
    assert!(store.unlock("doi_mk_001").await.unwrap());
    assert_eq!(
        token_login(addr, "doi_mk_001", &locked).await.unwrap_err(),
        EXPIRED
    );
    token_of(addr, "doi_mk_001", "secret3", "").await;
}

static EXPIRY_CLOCK: AtomicU64 = AtomicU64::new(START);

fn expiry_clock() -> u64 {
    EXPIRY_CLOCK.load(Ordering::SeqCst)
}

#[tokio::test]
async fn a_token_lives_30_days_from_its_last_use() {
    assert_eq!(TOKEN_TTL_MS, TOKEN_DAYS * DAY_MS);
    assert_eq!(TOKEN_DAYS, 30);
    let (addr, _) = start_with(Arc::new(MemoryStore::default()), Some(expiry_clock), None).await;
    register(&mut newest(addr).await, "het_han_01").await;
    let token = token_of(addr, "het_han_01", "secret1", "").await;
    // Ngày 29: còn hạn, và tính lại 30 ngày từ đây.
    EXPIRY_CLOCK.store(START + 29 * DAY_MS, Ordering::SeqCst);
    token_login(addr, "het_han_01", &token).await.unwrap();
    EXPIRY_CLOCK.store(START + 59 * DAY_MS - 1, Ordering::SeqCst);
    token_login(addr, "het_han_01", &token).await.unwrap();
    // Để yên đủ 30 ngày: hết hạn, và hết hẳn.
    let last = START + 59 * DAY_MS - 1;
    EXPIRY_CLOCK.store(last + TOKEN_TTL_MS, Ordering::SeqCst);
    assert_eq!(
        token_login(addr, "het_han_01", &token).await.unwrap_err(),
        EXPIRED
    );
    EXPIRY_CLOCK.store(last + 1, Ordering::SeqCst);
    token_login(addr, "het_han_01", &token).await.unwrap();
}

static CAP_CLOCK: AtomicU64 = AtomicU64::new(START);

fn cap_clock() -> u64 {
    CAP_CLOCK.load(Ordering::SeqCst)
}

#[tokio::test]
async fn the_sixth_device_drops_the_one_unused_the_longest() {
    assert_eq!(TOKENS_PER_ACCOUNT, 5);
    let (addr, _) = start_with(Arc::new(MemoryStore::default()), Some(cap_clock), None).await;
    register(&mut newest(addr).await, "nam_may_01").await;
    let mut tokens = Vec::new();
    for i in 0..TOKENS_PER_ACCOUNT {
        CAP_CLOCK.fetch_add(1000, Ordering::SeqCst);
        tokens.push(token_of(addr, "nam_may_01", "secret1", "").await);
        assert_eq!(tokens.len(), i + 1);
    }
    for token in &tokens {
        CAP_CLOCK.fetch_add(1000, Ordering::SeqCst);
        token_login(addr, "nam_may_01", token).await.unwrap();
    }
    // Máy thứ sáu: mã dùng lâu nhất (cái đầu) bị bỏ, năm cái còn lại dùng được.
    CAP_CLOCK.fetch_add(1000, Ordering::SeqCst);
    let sixth = token_of(addr, "nam_may_01", "secret1", "").await;
    assert_eq!(
        token_login(addr, "nam_may_01", &tokens[0])
            .await
            .unwrap_err(),
        EXPIRED
    );
    for token in tokens[1..].iter().chain([&sixth]) {
        token_login(addr, "nam_may_01", token).await.unwrap();
    }

    // Cùng một máy xin lại (đăng nhập lại bằng mật khẩu): mã cũ của máy đó bị thay, không chiếm thêm chỗ.
    let device = "00112233445566778899aabbccddeeff";
    let old = token_of(addr, "nam_may_01", "secret1", device).await;
    let new = token_of(addr, "nam_may_01", "secret1", device).await;
    assert_eq!(
        token_login(addr, "nam_may_01", &old).await.unwrap_err(),
        EXPIRED
    );
    token_login(addr, "nam_may_01", &new).await.unwrap();
}

#[tokio::test]
async fn forgetting_a_device_removes_only_that_token() {
    let (addr, _) = server().await;
    register(&mut newest(addr).await, "bo_nho_001").await;
    let gone = token_of(addr, "bo_nho_001", "secret1", "").await;
    let kept = token_of(addr, "bo_nho_001", "secret1", "").await;

    // Màn Đăng nhập (chưa đăng nhập): sai tên hay sai mã thì không xoá gì, không trả lời.
    let mut c = newest(addr).await;
    for (user, token) in [
        ("ke_la_001", gone.as_str()),
        ("bo_nho_001", "khong-phai-ma"),
    ] {
        let body = client::forget_device(user, token);
        assert!(exchange(&mut c.0, &mut c.1, c2s::FORGET_DEVICE, &body)
            .await
            .is_empty());
    }
    token_login(addr, "bo_nho_001", &gone).await.unwrap();
    let body = client::forget_device("BO_NHO_001", &gone);
    assert!(exchange(&mut c.0, &mut c.1, c2s::FORGET_DEVICE, &body)
        .await
        .is_empty());
    assert_eq!(
        token_login(addr, "bo_nho_001", &gone).await.unwrap_err(),
        EXPIRED
    );
    token_login(addr, "bo_nho_001", &kept).await.unwrap();

    // Một kết nối gửi quá nhiều ForgetDevice: các gói sau bị bỏ qua (mã vẫn còn), kết nối không bị đóng.
    let mut c = newest(addr).await;
    let junk = client::forget_device("bo_nho_001", &"0".repeat(64));
    for _ in 0..FORGETS_PER_CONN {
        assert!(exchange(&mut c.0, &mut c.1, c2s::FORGET_DEVICE, &junk)
            .await
            .is_empty());
    }
    let body = client::forget_device("bo_nho_001", &kept);
    assert!(exchange(&mut c.0, &mut c.1, c2s::FORGET_DEVICE, &body)
        .await
        .is_empty());
    token_login(addr, "bo_nho_001", &kept).await.unwrap();
}

struct NoMail;

impl game_server::email::MailSender for NoMail {
    fn send<'a>(
        &'a self,
        _key: &'a str,
        _from: &'a str,
        _mail: &'a game_server::email::OutMail,
    ) -> game_storage::BoxFuture<'a, Result<(), String>> {
        Box::pin(async { Ok(()) })
    }
}

#[tokio::test]
async fn an_account_that_must_verify_its_gmail_is_held_back_like_with_a_password() {
    let (addr, shared) = server().await;
    register(&mut newest(addr).await, "chua_xm_01").await;
    let token = token_of(addr, "chua_xm_01", "secret1", "").await;

    // Bật bắt buộc xác minh Gmail sau khi máy đã có mã.
    shared.email.set_sender(Arc::new(NoMail));
    let key = game_server::email::KeyChange::Set("re_test_123456789".into());
    game_server::email::set_settings(&shared, true, "no-reply@thapnhisuquan.com", key, "admin")
        .await
        .unwrap();
    let rules = game_core::verify::VerifyRules {
        enabled: true,
        required: true,
        ..Default::default()
    };
    game_server::verify::set_settings(&shared, rules, "admin")
        .await
        .unwrap();

    // Mã đúng: EmailVerify, vé cho lần LoginToken sau khi xác minh xong (như mật khẩu đúng), rồi LoginResult lỗi như Login;
    // mã vẫn còn (không có LoginToken rỗng), kết nối được xin mã Gmail.
    let mut c = newest(addr).await;
    let got = token_frames(&mut c, "chua_xm_01", &token).await;
    assert_eq!(
        opcodes(&got),
        vec![s2c::EMAIL_VERIFY, s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]
    );
    let refused = client::result(&got[2].payload).unwrap().unwrap_err();
    assert!(refused.contains("chưa xác minh Gmail"), "{refused}");
    let f = call(&mut c.0, &mut c.1, c2s::EMAIL_VERIFY_SEND, &[]).await;
    assert!(client::verify::answer(&f.payload).unwrap().ok);
    // Chưa vào: không xin được mã ghi nhớ khác, không vào game được.
    assert_eq!(remember(&mut c, "").await, "");
    let f = call(&mut c.0, &mut c.1, c2s::ENTER_GAME, &[]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn bad_layouts_close_the_connection() {
    let (addr, _) = server().await;
    for (opcode, body) in [
        (c2s::LOGIN_TOKEN, vec![0, 1, b'a']),
        (c2s::REMEMBER_DEVICE, vec![0, 0, 9]),
        (c2s::FORGET_DEVICE, Vec::new()),
    ] {
        let mut c = newest(addr).await;
        let f = call(&mut c.0, &mut c.1, opcode, &body).await;
        assert_eq!(f.opcode, s2c::ERROR, "{opcode}");
    }
    // Chưa đăng nhập mà xin mã: không cấp, không đóng kết nối.
    let mut c = newest(addr).await;
    assert_eq!(remember(&mut c, "").await, "");
}

#[tokio::test]
async fn postgres_keeps_tokens_across_connections() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = Arc::new(game_storage::PgStore::connect_with(&url, 4).await.unwrap());
    let (addr, _) = start_with(pg.clone(), None, None).await;
    let t = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_nanos();
    let user = format!("pg_nho_{:x}", t & 0xffff_ffff);
    register(&mut newest(addr).await, &user).await;
    let token = token_of(addr, &user, "secret1", "").await;
    token_login(addr, &user, &token).await.unwrap();
    // Đường ghi chung của mọi cách đổi mật khẩu.
    let (salt, hash, iterations) =
        game_server::accounts::new_password(&tokio::sync::Semaphore::new(1), "secret2")
            .await
            .unwrap();
    assert!(pg
        .set_password(&user, salt, hash, iterations)
        .await
        .unwrap());
    assert_eq!(token_login(addr, &user, &token).await.unwrap_err(), EXPIRED);
    let token = token_of(addr, &user, "secret2", "").await;
    token_login(addr, &user, &token).await.unwrap();
    sqlx::query("DELETE FROM accounts WHERE username = $1")
        .bind(&user)
        .execute(pg.pool())
        .await
        .unwrap();
    assert_eq!(pg.login_token_count(&user, 0).await.unwrap(), 0);
}

static GATE_CLOCK: AtomicU64 = AtomicU64::new(START);

fn gate_clock() -> u64 {
    GATE_CLOCK.load(Ordering::SeqCst)
}

/// Một lần Login sai mật khẩu trên kết nối mới: câu từ chối.
async fn wrong_password(addr: std::net::SocketAddr, user: &str) -> String {
    let mut c = newest(addr).await;
    let body = client::login(user, "khong-dung-1");
    let got = exchange(&mut c.0, &mut c.1, c2s::LOGIN, &body).await;
    client::result(find(&got, s2c::LOGIN_RESULT))
        .unwrap()
        .unwrap_err()
}

/// Chặn dò mật khẩu (docs/rules/register-guard.md#chặn-dò-mật-khẩu) với mã ghi nhớ máy: tài khoản đang bị dò hay IP
/// đang bị chặn (nhiều người chơi chung một IP của nhà mạng) thì đường mật khẩu đóng nhưng máy cầm mã đúng vẫn vào
/// được. Mã không dùng được gửi từ IP đang bị chặn: bị từ chối, máy được bảo xoá mã, không tính thêm lần sai.
#[tokio::test]
async fn a_valid_token_logs_in_through_an_account_lock_and_an_ip_lock() {
    const LOCKED: &str = "Đăng nhập sai quá nhiều lần, hãy thử lại sau 15 phút.";
    const LOCKED_5: &str = "Đăng nhập sai quá nhiều lần, hãy thử lại sau 5 phút.";
    // Chỉ giới hạn theo tài khoản.
    let by_account = GuardRules {
        login_ip_fails: 0,
        login_account_fails: 3,
        ..GuardRules::default()
    };
    let (addr, _) = start_with(
        Arc::new(MemoryStore::default()),
        Some(gate_clock),
        Some(by_account),
    )
    .await;
    register(&mut newest(addr).await, "bi_do_01").await;
    let token = token_of(addr, "bi_do_01", "secret1", "").await;
    for _ in 0..3 {
        assert_ne!(wrong_password(addr, "bi_do_01").await, LOCKED);
    }
    // Mật khẩu đúng cũng bị từ chối, mã ghi nhớ thì vào được.
    let right_password = |addr, user: &'static str| async move {
        let mut c = newest(addr).await;
        let body = client::login(user, "secret1");
        let got = exchange(&mut c.0, &mut c.1, c2s::LOGIN, &body).await;
        client::result(find(&got, s2c::LOGIN_RESULT))
            .unwrap()
            .map(|_| ())
    };
    assert_eq!(right_password(addr, "bi_do_01").await.unwrap_err(), LOCKED);
    token_login(addr, "bi_do_01", &token).await.unwrap();

    // Chỉ giới hạn theo IP, 3 lần: hai lần sai lúc đầu, lần thứ ba mười phút sau.
    let by_ip = GuardRules {
        login_ip_fails: 3,
        login_account_fails: 0,
        ..GuardRules::default()
    };
    let (addr, _) = start_with(
        Arc::new(MemoryStore::default()),
        Some(gate_clock),
        Some(by_ip),
    )
    .await;
    register(&mut newest(addr).await, "bi_do_02").await;
    let token = token_of(addr, "bi_do_02", "secret1", "").await;
    for _ in 0..2 {
        assert_ne!(wrong_password(addr, "ten_khong_co").await, LOCKED);
    }
    GATE_CLOCK.fetch_add(10 * 60_000, Ordering::SeqCst);
    assert_ne!(wrong_password(addr, "ten_khong_co").await, LOCKED_5);
    // IP bị chặn: đường mật khẩu đóng với mọi tài khoản, máy cầm mã đúng vẫn vào được.
    assert_eq!(
        right_password(addr, "bi_do_02").await.unwrap_err(),
        LOCKED_5
    );
    token_login(addr, "bi_do_02", &token).await.unwrap();
    // Mã bịa từ IP đang bị chặn: LoginToken rỗng (xoá mã đang giữ) rồi câu của chặn dò mật khẩu.
    let garbage = "0".repeat(64);
    let mut c = newest(addr).await;
    for _ in 0..2 {
        let got = token_frames(&mut c, "bi_do_02", &garbage).await;
        assert_eq!(opcodes(&got), vec![s2c::LOGIN_TOKEN, s2c::LOGIN_RESULT]);
        assert_eq!(client::token(&got[0].payload).unwrap(), "");
        assert_eq!(
            client::result(&got[1].payload).unwrap().unwrap_err(),
            LOCKED_5
        );
    }
    // Hai mã bịa đó không tính thêm lần sai: hai lần sai đầu ra khỏi khoảng là IP còn đúng một lần, mật khẩu vào được.
    GATE_CLOCK.fetch_add(5 * 60_000, Ordering::SeqCst);
    right_password(addr, "bi_do_02").await.unwrap();
    // IP không bị chặn: mã bịa tính như một lần sai của IP (hai mã nữa là đủ ba lần trong khoảng).
    let mut c = newest(addr).await;
    for _ in 0..2 {
        let got = token_frames(&mut c, "bi_do_02", &garbage).await;
        assert_eq!(
            client::result(find(&got, s2c::LOGIN_RESULT))
                .unwrap()
                .unwrap_err(),
            EXPIRED
        );
    }
    assert!(right_password(addr, "bi_do_02")
        .await
        .unwrap_err()
        .starts_with("Đăng nhập sai quá nhiều lần"));
    token_login(addr, "bi_do_02", &token).await.unwrap();
}

/// Mã xác nhận khi đăng nhập đang bật (docs/rules/register-guard.md#mã-xác-nhận-khi-đăng-nhập): vào bằng mã ghi nhớ máy
/// cũng bị hỏi mã như mật khẩu (mở app lại phải nhập), mã ghi nhớ không bị tiêu khi bị chặn vì mã. Kèm vé còn hạn của tài
/// khoản (tự nối lại trong lần chạy app) thì vào thẳng, và lần vào đó gửi lại vé. Phiên vào bằng mã có vé nên Ping của nó
/// không ghi "một lần đăng nhập lại không cần mã" cho kết nối khác dùng để thử mật khẩu.
#[tokio::test]
async fn a_remembered_device_is_asked_for_the_code_unless_it_reconnects_with_a_ticket() {
    const OLD_APP: &str =
        "Cần nhập mã xác nhận để đăng nhập. Bản game cũ chưa có ô mã: hãy cập nhật bản mới.";
    let rules = GuardRules {
        captcha_login_game: true,
        login_when: game_core::register_guard::LoginWhen::Always,
        ..GuardRules::default()
    };
    let (addr, _) = start_with(Arc::new(MemoryStore::default()), None, Some(rules)).await;
    // Đăng ký được: vé (gói LoginTicket) và mã ghi nhớ của máy.
    let mut c = newest(addr).await;
    let ticket = ticket_in(&register(&mut c, "ve_ma_001").await);
    assert_eq!(ticket.len(), 32);
    let token = remember(&mut c, "").await;
    assert_eq!(token.len(), 64);

    // Bản game chưa có ô mã (không xin ảnh, không kèm hai ô thêm): câu "cập nhật bản mới" và RegisterGuard.
    let mut c = newest(addr).await;
    let got = token_frames(&mut c, "ve_ma_001", &token).await;
    assert_eq!(opcodes(&got), vec![s2c::REGISTER_GUARD, s2c::LOGIN_RESULT]);
    assert_eq!(
        client::result(find(&got, s2c::LOGIN_RESULT))
            .unwrap()
            .unwrap_err(),
        OLD_APP
    );
    // Bản có ô mã: chưa nhập mã, mã sai, vé sai đều bị hỏi lại, mỗi lần một ảnh mới; mã ghi nhớ không bị xoá.
    let mut c = newest(addr).await;
    let got = exchange(&mut c.0, &mut c.1, c2s::CAPTCHA, &[1]).await;
    let (id, _, _) = client::captcha_for_login(find(&got, s2c::CAPTCHA)).unwrap();
    let tries = [
        (
            client::login_token("ve_ma_001", &token),
            "Nhập mã xác nhận trong ảnh.",
        ),
        (
            client::login_token_captcha("ve_ma_001", &token, id, "ZZZZ"),
            "Mã xác nhận không đúng.",
        ),
        (
            client::login_token_captcha("ve_ma_001", &token, 0, &"0".repeat(32)),
            "Nhập mã xác nhận trong ảnh.",
        ),
    ];
    for (body, text) in tries {
        let got = exchange(&mut c.0, &mut c.1, c2s::LOGIN_TOKEN, &body).await;
        assert_eq!(
            opcodes(&got),
            vec![s2c::CAPTCHA, s2c::LOGIN_RESULT],
            "{text}"
        );
        assert!(client::captcha_for_login(&got[0].payload).unwrap().0 != 0);
        assert_eq!(client::result(&got[1].payload).unwrap().unwrap_err(), text);
    }
    // Tự nối lại kèm vé: vào thẳng, vé giữ nguyên.
    let body = client::login_token_captcha("ve_ma_001", &token, 0, &ticket);
    let got = exchange(&mut c.0, &mut c.1, c2s::LOGIN_TOKEN, &body).await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
    assert_eq!(ticket_in(&got), ticket);
    let mut playing = c;
    for n in 0..3u32 {
        let f = call(&mut playing.0, &mut playing.1, c2s::PING, &n.to_be_bytes()).await;
        assert_eq!(f.opcode, s2c::PONG);
    }
    // Kết nối khác thử mật khẩu của tài khoản đó, không mã, không vé: bị hỏi mã, mật khẩu đúng hay sai cũng không được kiểm.
    for password in ["secret1", "khong-dung-1"] {
        let mut other = newest(addr).await;
        let body = client::login("ve_ma_001", password);
        let got = exchange(&mut other.0, &mut other.1, c2s::LOGIN, &body).await;
        let refused = client::result(find(&got, s2c::LOGIN_RESULT))
            .unwrap()
            .unwrap_err();
        assert!(refused.contains("mã xác nhận"), "{password}: {refused}");
        let f = call(
            &mut playing.0,
            &mut playing.1,
            c2s::PING,
            &9u32.to_be_bytes(),
        )
        .await;
        assert_eq!(f.opcode, s2c::PONG);
    }
    // Rớt mạng lần nữa: vẫn nối lại được bằng mã và vé đang cầm.
    let mut c = newest(addr).await;
    let body = client::login_token_captcha("ve_ma_001", &token, 0, &ticket);
    let got = exchange(&mut c.0, &mut c.1, c2s::LOGIN_TOKEN, &body).await;
    assert!(client::result(find(&got, s2c::LOGIN_RESULT))
        .unwrap()
        .is_ok());
}
