//! Mã xác nhận khi đăng nhập trong game qua TCP (`docs/rules/register-guard.md#mã-xác-nhận-khi-đăng-nhập`). Mã đúng thì test ở
//! `game_server::register_guard` (test TCP không đọc được đáp án); ở đây dùng vé cấp lúc đăng ký.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::register_guard::{GuardRules, LoginWhen};
use game_protocol::{c2s, s2c};
use game_server::client::{self, read_frame, write_frame};
use game_server::register_guard::set_settings;
use game_server::Shared;
use game_storage::MemoryStore;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const OLD_APP: &str =
    "Cần nhập mã xác nhận để đăng nhập. Bản game cũ chưa có ô mã: hãy cập nhật bản mới.";

async fn start_with(rules: GuardRules) -> (std::net::SocketAddr, Shared) {
    let mut kept = None;
    let addr = start(
        Arc::new(MemoryStore::default()),
        Catalog::sample(),
        fixed_day,
        |s| {
            kept = Some(s.clone());
            s
        },
    )
    .await;
    let shared = kept.unwrap();
    set_settings(&shared, rules, "admin").await.unwrap();
    (addr, shared)
}

fn always() -> GuardRules {
    GuardRules {
        captcha_login_game: true,
        login_when: LoginWhen::Always,
        ..GuardRules::default()
    }
}

/// Nối, Hello, đọc hết gói sau Welcome.
async fn hello(addr: std::net::SocketAddr) -> (OwnedReadHalf, OwnedWriteHalf, Vec<u16>) {
    let (mut r, mut w) = connect(addr).await;
    let got = exchange(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    (r, w, opcodes(&got))
}

fn failed(frames: &[game_protocol::Frame]) -> String {
    client::result(find(frames, s2c::LOGIN_RESULT))
        .unwrap()
        .unwrap_err()
}

fn ok(frames: &[game_protocol::Frame]) -> bool {
    client::result(find(frames, s2c::LOGIN_RESULT))
        .unwrap()
        .is_ok()
}

/// Captcha đăng nhập tắt và không có giới hạn lần sai nào (theo tài khoản, theo IP): không cấp vé, đúng giao thức cũ.
fn all_off() -> GuardRules {
    GuardRules {
        login_account_fails: 0,
        login_ip_fails: 0,
        ..GuardRules::default()
    }
}

#[tokio::test]
async fn off_is_the_old_protocol_for_old_and_new_apps() {
    let (addr, _) = start_with(all_off()).await;
    let (mut r, mut w, after_welcome) = hello(addr).await;
    assert_eq!(after_welcome, vec![s2c::WELCOME]);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("an_off")),
    )
    .await;
    // Không có LoginTicket.
    assert_eq!(opcodes(&got), vec![s2c::REGISTER_RESULT]);
    // Bản cũ: Login hai ô.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("an_off", "secret1"),
    )
    .await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_RESULT]);
    assert!(ok(&got));
    // Bản mới còn giữ vé cũ hay mã cũ (admin vừa tắt): hai ô thêm bị bỏ qua.
    for (id, text) in [(0, "0123456789abcdef0123456789abcdef"), (77, "ABCDE")] {
        let body = client::login_captcha("an_off", "secret1", id, text);
        let got = exchange(&mut r, &mut w, c2s::LOGIN, &body).await;
        assert_eq!(opcodes(&got), vec![s2c::LOGIN_RESULT], "{id}");
        assert!(ok(&got));
    }
    // Sai mật khẩu: như cũ.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("an_off", "sai-mat-khau"),
    )
    .await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_RESULT]);
    // Gói Login thừa byte vẫn là gói sai.
    let mut bad = client::login("an_off", "secret1");
    bad.push(9);
    let f = call(&mut r, &mut w, c2s::LOGIN, &bad).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

/// Mặc định (captcha tắt, có giới hạn lần sai theo tài khoản): không hỏi mã, không có RegisterGuard; chỉ thêm vé đăng
/// nhập trước kết quả, bản game cũ bỏ qua gói đó.
#[tokio::test]
async fn by_default_only_a_ticket_is_added_and_nobody_is_asked_for_a_code() {
    let (addr, _) = start_with(GuardRules::default()).await;
    let (mut r, mut w, after_welcome) = hello(addr).await;
    assert_eq!(after_welcome, vec![s2c::WELCOME]);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("an_mac_dinh")),
    )
    .await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::REGISTER_RESULT]);
    let first = client::ticket(find(&got, s2c::LOGIN_TICKET)).unwrap();
    assert_eq!(first.len(), 32);
    // Bản cũ (Login hai ô): vào được, vé mới thay vé cũ.
    let login = client::login("an_mac_dinh", "secret1");
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &login).await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
    assert!(ok(&got));
    let second = client::ticket(find(&got, s2c::LOGIN_TICKET)).unwrap();
    assert_ne!(second, first);
    // Bản mới kèm vé đang cầm: vào được, giữ nguyên vé. Sai mật khẩu: không có vé, không có ảnh mã.
    let with_ticket = client::login_captcha("an_mac_dinh", "secret1", 0, &second);
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &with_ticket).await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
    assert_eq!(
        client::ticket(find(&got, s2c::LOGIN_TICKET)).unwrap(),
        second
    );
    let wrong = client::login_captcha("an_mac_dinh", "sai-mat-khau", 0, &second);
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &wrong).await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_RESULT]);
    // Xin ảnh mã lúc captcha tắt: mã 0 (không hiện ô).
    let got = exchange(&mut r, &mut w, c2s::CAPTCHA, &[1]).await;
    assert_eq!(client::captcha_for_login(&got[0].payload).unwrap().0, 0);
}

#[tokio::test]
async fn always_tells_the_app_and_refuses_old_apps_with_a_clear_message() {
    let (addr, _) = start_with(always()).await;
    let (mut r, mut w) = connect(addr).await;
    let f = call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    assert_eq!(f.opcode, s2c::WELCOME);
    // Đăng ký không hỏi mã (byte đầu 0), đăng nhập có (byte hai 1).
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(
        (f.opcode, f.payload.as_slice()),
        (s2c::REGISTER_GUARD, &[0u8, 1][..])
    );
    // Đăng ký được, kèm vé.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("an_old")),
    )
    .await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::REGISTER_RESULT]);

    // Bản cũ đăng nhập: báo cập nhật, không tính là sai mật khẩu (5 lần thì ngắt); bị chặn 20 lần mới ngắt kết nối.
    let (mut r, mut w, _) = hello(addr).await;
    for _ in 0..19 {
        let got = exchange(
            &mut r,
            &mut w,
            c2s::LOGIN,
            &client::login("an_old", "secret1"),
        )
        .await;
        assert_eq!(opcodes(&got), vec![s2c::REGISTER_GUARD, s2c::LOGIN_RESULT]);
        assert_eq!(find(&got, s2c::REGISTER_GUARD), &[0u8, 1][..]);
        assert_eq!(failed(&got), OLD_APP);
    }
    write_frame(&mut w, c2s::LOGIN, &client::login("an_old", "secret1"))
        .await
        .unwrap();
    let mut last = Vec::new();
    while let Ok(f) = read_frame(&mut r).await {
        last.push(f);
    }
    assert_eq!(
        opcodes(&last),
        vec![s2c::REGISTER_GUARD, s2c::LOGIN_RESULT, s2c::ERROR]
    );
    // Error: `str câu báo`.
    assert!(String::from_utf8_lossy(find(&last, s2c::ERROR))
        .ends_with("Đăng nhập thiếu hay sai mã xác nhận quá nhiều lần, hãy thử lại sau."));
}

#[tokio::test]
async fn new_app_gets_an_image_and_a_fresh_one_after_each_failure() {
    let (addr, _) = start_with(always()).await;
    let (mut r, mut w, _) = hello(addr).await;
    let got = exchange(&mut r, &mut w, c2s::CAPTCHA, &[1]).await;
    assert_eq!(opcodes(&got), vec![s2c::CAPTCHA]);
    // Ảnh cho đăng nhập có byte 1 ở cuối; bản 22/12 (chỉ biết ảnh đăng ký) không đọc byte này.
    assert!(client::captcha(&got[0].payload).is_none());
    let (id, len, png) = client::captcha_for_login(&got[0].payload).unwrap();
    assert!(id != 0 && len == 5);
    assert_eq!(&png[..8], b"\x89PNG\r\n\x1a\n");

    // Chưa nhập mã: ảnh mới, không có RegisterGuard.
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &client::login("an", "secret1")).await;
    assert_eq!(opcodes(&got), vec![s2c::CAPTCHA, s2c::LOGIN_RESULT]);
    assert_eq!(failed(&got), "Nhập mã xác nhận trong ảnh.");
    let (next, _, _) = client::captcha_for_login(&got[0].payload).unwrap();
    assert!(next != 0 && next != id);

    // Mã sai: ảnh mới.
    let body = client::login_captcha("an", "secret1", next, "ZZZZ");
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &body).await;
    assert_eq!(opcodes(&got), vec![s2c::CAPTCHA, s2c::LOGIN_RESULT]);
    assert_eq!(failed(&got), "Mã xác nhận không đúng.");

    // Xin ảnh đăng ký trên cùng kết nối: đăng ký không bật nên mã 0, không có byte cuối.
    let got = exchange(&mut r, &mut w, c2s::CAPTCHA, &[]).await;
    assert_eq!(client::captcha(&got[0].payload).unwrap().0, 0);
    // Gói Captcha lạ.
    let f = call(&mut r, &mut w, c2s::CAPTCHA, &[2]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn a_ticket_logs_in_again_without_a_code() {
    let (addr, _) = start_with(always()).await;
    let (mut r, mut w, _) = hello(addr).await;
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("an_ticket")),
    )
    .await;
    let first = client::ticket(find(&got, s2c::LOGIN_TICKET)).unwrap();
    assert_eq!(first.len(), 32);

    // Tự nối lại: kết nối mới, Login kèm vé. Mật khẩu vẫn phải đúng.
    let (mut r, mut w, _) = hello(addr).await;
    let body = client::login_captcha("an_ticket", "sai-mat-khau", 0, &first);
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &body).await;
    // Kết nối đã gửi hai ô thêm: nhận ảnh mới trước kết quả, không có vé.
    assert_eq!(opcodes(&got), vec![s2c::CAPTCHA, s2c::LOGIN_RESULT]);
    assert!(client::captcha_for_login(&got[0].payload).unwrap().0 != 0);
    assert_ne!(failed(&got), "Nhập mã xác nhận trong ảnh.");

    let body = client::login_captcha("an_ticket", "secret1", 0, &first);
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &body).await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
    assert!(ok(&got));
    // Vé giữ nguyên: gói LoginTicket này không tới client (rớt mạng) thì lần nối lại sau vẫn dùng được vé đang cầm.
    assert_eq!(
        client::ticket(find(&got, s2c::LOGIN_TICKET)).unwrap(),
        first
    );

    // Vé sai: hỏi mã (câu cho bản có ô mã), kèm ảnh mới.
    let (mut r, mut w, _) = hello(addr).await;
    let body = client::login_captcha(
        "an_ticket",
        "secret1",
        0,
        "0123456789abcdef0123456789abcdef",
    );
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &body).await;
    assert_eq!(opcodes(&got), vec![s2c::CAPTCHA, s2c::LOGIN_RESULT]);
    assert_eq!(failed(&got), "Nhập mã xác nhận trong ảnh.");
    // Vé đúng thì vào, rồi vào game được.
    let body = client::login_captcha("an_ticket", "secret1", 0, &first);
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &body).await;
    assert!(ok(&got));
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(find(&got, s2c::ENTER_RESULT), &[0u8][..]);
}

#[tokio::test]
async fn after_fails_leaves_everyone_alone_until_an_ip_keeps_failing() {
    // Loopback không đếm lần sai, nên qua TCP không chạm ngưỡng được: ở đây chỉ kiểm bật kiểu này thì bản cũ đăng nhập như
    // thường, sai mật khẩu nhiều lần vẫn là câu sai mật khẩu. Ngưỡng theo IP: test trong `game_server::register_guard`.
    let rules = GuardRules {
        captcha_login_game: true,
        login_fails_after: 1,
        ..GuardRules::default()
    };
    let (addr, _) = start_with(rules).await;
    let (mut r, mut w) = connect(addr).await;
    let f = call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    assert_eq!(f.opcode, s2c::WELCOME);
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(
        (f.opcode, f.payload.as_slice()),
        (s2c::REGISTER_GUARD, &[0u8, 1][..])
    );
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("an_fails")),
    )
    .await;
    assert!(client::result(find(&got, s2c::REGISTER_RESULT))
        .unwrap()
        .is_ok());
    let (mut r, mut w, _) = hello(addr).await;
    for _ in 0..2 {
        let got = exchange(
            &mut r,
            &mut w,
            c2s::LOGIN,
            &client::login("an_fails", "sai-mat-khau"),
        )
        .await;
        assert_eq!(opcodes(&got), vec![s2c::LOGIN_RESULT]);
    }
    let got = exchange(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("an_fails", "secret1"),
    )
    .await;
    // Bản cũ bỏ qua LoginTicket.
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
    assert!(ok(&got));
    // Bản mới xin ảnh lúc mở màn Đăng nhập: mã 0, không hiện ô.
    let got = exchange(&mut r, &mut w, c2s::CAPTCHA, &[1]).await;
    assert_eq!(client::captcha_for_login(&got[0].payload).unwrap().0, 0);
}

#[tokio::test]
async fn one_connection_cannot_ask_for_images_forever() {
    let (addr, _) = start_with(always()).await;
    let (mut r, mut w, _) = hello(addr).await;
    for n in 0..game_server::MAX_CAPTCHA_REQUESTS {
        // Xen ảnh đăng nhập và ảnh đăng ký: đếm chung trên kết nối.
        let body: &[u8] = if n % 2 == 0 { &[1] } else { &[] };
        let f = call(&mut r, &mut w, c2s::CAPTCHA, body).await;
        assert_eq!(f.opcode, s2c::CAPTCHA, "{n}");
    }
    let f = call(&mut r, &mut w, c2s::CAPTCHA, &[1]).await;
    assert_eq!(f.opcode, s2c::ERROR);
    assert!(String::from_utf8_lossy(&f.payload).contains("Đổi mã quá nhiều lần"));
    assert!(read_frame(&mut r).await.is_err());
}

/// Một máy chung IP xin hết ảnh của IP: kết nối khác vẫn có ảnh riêng để đăng nhập (docs/rules/register-guard.md).
#[tokio::test]
async fn each_connection_keeps_its_own_images_when_the_ip_runs_out() {
    let (addr, shared) = start_counting_loopback(always()).await;
    let me: std::net::IpAddr = "127.0.0.1".parse().unwrap();
    let now = (shared.clock)();
    while shared.guard.issue_login(Some(me), now).is_ok() {}

    for _ in 0..2 {
        let (mut r, mut w, _) = hello(addr).await;
        // Chưa gõ mã: được nhắc nhập mã kèm ảnh (ảnh riêng thứ nhất), không phải "đổi mã quá nhiều lần".
        let body = client::login_captcha("an", "secret1", 0, "");
        let got = exchange(&mut r, &mut w, c2s::LOGIN, &body).await;
        assert_eq!(opcodes(&got), vec![s2c::CAPTCHA, s2c::LOGIN_RESULT]);
        assert!(client::captcha_for_login(&got[0].payload).unwrap().0 != 0);
        assert_eq!(failed(&got), "Nhập mã xác nhận trong ảnh.");
        let free = game_server::register_guard::FREE_IMAGES_PER_CONN;
        for n in 1..free {
            let got = exchange(&mut r, &mut w, c2s::CAPTCHA, &[1]).await;
            let (id, _, _) = client::captcha_for_login(&got[0].payload).unwrap();
            assert!(id != 0, "ảnh riêng thứ {}", n + 1);
        }
        // Hết ảnh riêng: mã 0, và đăng nhập báo rõ.
        let got = exchange(&mut r, &mut w, c2s::CAPTCHA, &[1]).await;
        assert_eq!(client::captcha_for_login(&got[0].payload).unwrap().0, 0);
        let got = exchange(&mut r, &mut w, c2s::LOGIN, &body).await;
        assert_eq!(
            failed(&got),
            "Đổi mã quá nhiều lần, hãy thử lại sau ít phút."
        );
        // Vòng hai: kết nối mới lại có ảnh riêng.
    }
}

/// Server tính cả loopback, để test chạm được các bộ đếm theo IP.
async fn start_counting_loopback(rules: GuardRules) -> (std::net::SocketAddr, Shared) {
    let mut kept = None;
    let addr = start(
        Arc::new(MemoryStore::default()),
        Catalog::sample(),
        fixed_day,
        |s| {
            let s = s.with_limits(game_server::limits::Limits {
                limit_loopback: true,
                ..game_server::limits::Limits::none()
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

async fn register(addr: std::net::SocketAddr, user: &str) {
    let (mut r, mut w, _) = hello(addr).await;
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
}

/// `afterFails` đếm theo từng tài khoản trên từng IP: tài khoản bị gõ sai nhiều mới bị hỏi, người khác chung IP thì không.
#[tokio::test]
async fn after_fails_asks_the_account_that_failed_not_its_neighbours() {
    let rules = GuardRules {
        captcha_login_game: true,
        login_fails_after: 2,
        ..GuardRules::default()
    };
    let (addr, _) = start_counting_loopback(rules).await;
    register(addr, "an_sai").await;
    register(addr, "binh_dung").await;

    // Bản mới: mở màn Đăng nhập xin ảnh, chưa cần (mã 0).
    let (mut r, mut w, _) = hello(addr).await;
    let got = exchange(&mut r, &mut w, c2s::CAPTCHA, &[1]).await;
    assert_eq!(client::captcha_for_login(&got[0].payload).unwrap().0, 0);
    // Sai lần một: vẫn mã 0. Sai lần hai: ảnh tới cùng kết quả.
    let wrong = client::login("an_sai", "sai-mat-khau");
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &wrong).await;
    assert_eq!(opcodes(&got), vec![s2c::CAPTCHA, s2c::LOGIN_RESULT]);
    assert_eq!(client::captcha_for_login(&got[0].payload).unwrap().0, 0);
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &wrong).await;
    assert!(client::captcha_for_login(&got[0].payload).unwrap().0 != 0);
    // Mật khẩu đúng mà chưa gõ mã: bị nhắc.
    let right = client::login("an_sai", "secret1");
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &right).await;
    assert_eq!(failed(&got), "Nhập mã xác nhận trong ảnh.");

    // Người khác chung IP, kể cả bản cũ (kết nối mới, không xin ảnh): đăng nhập như thường.
    let (mut r, mut w, _) = hello(addr).await;
    let got = exchange(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("binh_dung", "secret1"),
    )
    .await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
    assert!(ok(&got));
    // Bản cũ đăng nhập tài khoản vừa bị sai nhiều: báo cập nhật.
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &right).await;
    assert_eq!(failed(&got), OLD_APP);
}

/// Bật "Luôn hỏi" lúc có người đang chơi mà không có vé (đăng nhập lúc không cấp vé): người đó tự nối lại một lần không
/// cần mã (Ping ghi nhận còn online).
#[tokio::test]
async fn switching_on_does_not_log_out_players_already_online() {
    let (addr, shared) = start_with(all_off()).await;
    register(addr, "an_online").await;
    register(addr, "binh_vang").await;
    // Đăng nhập lúc còn tắt: không có vé.
    let (mut r, mut w, _) = hello(addr).await;
    let login = client::login("an_online", "secret1");
    let got = exchange(&mut r, &mut w, c2s::LOGIN, &login).await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_RESULT]);

    set_settings(&shared, always(), "admin").await.unwrap();
    // Ping kế tiếp của kết nối đó: server ghi nhận còn online.
    let f = call(&mut r, &mut w, c2s::PING, &1u32.to_be_bytes()).await;
    assert_eq!(f.opcode, s2c::PONG);

    // Rớt mạng, tự nối lại bằng tên và mật khẩu (không vé, không mã): vào được, lần này có vé.
    let (mut r2, mut w2, _) = hello(addr).await;
    let got = exchange(&mut r2, &mut w2, c2s::LOGIN, &login).await;
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::LOGIN_RESULT]);
    assert!(ok(&got));
    let ticket = client::ticket(find(&got, s2c::LOGIN_TICKET)).unwrap();
    // Chỉ một lần: lần sau phải có vé (bản mới giữ) hay mã.
    let (mut r3, mut w3, _) = hello(addr).await;
    let got = exchange(&mut r3, &mut w3, c2s::LOGIN, &login).await;
    assert_eq!(failed(&got), OLD_APP);
    let with_ticket = client::login_captcha("an_online", "secret1", 0, &ticket);
    let got = exchange(&mut r3, &mut w3, c2s::LOGIN, &with_ticket).await;
    assert!(ok(&got));
    // Người không online lúc bật: phải gõ mã.
    let got = exchange(
        &mut r3,
        &mut w3,
        c2s::LOGIN,
        &client::login("binh_vang", "secret1"),
    )
    .await;
    assert_eq!(failed(&got), "Nhập mã xác nhận trong ảnh.");
}
