//! Captcha khi đăng ký trong game qua TCP (`docs/rules/register-guard.md#giao-thức`). Mã đúng thì test ở
//! `game_server::register_guard` (test TCP không đọc được đáp án).

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::register_guard::GuardRules;
use game_protocol::{c2s, s2c};
use game_server::client::{self, read_frame};
use game_server::register_guard::set_settings;
use game_storage::MemoryStore;

async fn start_with(rules: GuardRules) -> std::net::SocketAddr {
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
    // Luật dùng chung (Arc) với server đang chạy: lưu như trang quản trị.
    set_settings(&kept.unwrap(), rules, "admin").await.unwrap();
    addr
}

fn captcha_on() -> GuardRules {
    GuardRules {
        captcha_game: true,
        ..GuardRules::default()
    }
}

fn failed(frames: &[game_protocol::Frame]) -> String {
    client::result(find(frames, s2c::REGISTER_RESULT))
        .unwrap()
        .unwrap_err()
}

#[tokio::test]
async fn captcha_off_sends_no_captcha_packets() {
    let addr = start_with(GuardRules::default()).await;
    let (mut r, mut w) = connect(addr).await;
    let got = exchange(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    // Không có RegisterGuard sau Welcome.
    assert_eq!(opcodes(&got), vec![s2c::WELCOME]);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("an_off")),
    )
    .await;
    // Gói thêm duy nhất là vé đăng nhập (mặc định có giới hạn lần sai theo tài khoản, theo IP); bản game cũ bỏ qua gói này.
    assert_eq!(opcodes(&got), vec![s2c::LOGIN_TICKET, s2c::REGISTER_RESULT]);
    assert!(client::result(&got[1].payload).unwrap().is_ok());

    // Tắt cả hai giới hạn đó: đúng như server cũ, không gói nào thêm.
    let addr = start_with(GuardRules {
        login_account_fails: 0,
        login_ip_fails: 0,
        ..GuardRules::default()
    })
    .await;
    let (mut r, mut w) = connect(addr).await;
    let got = exchange(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    assert_eq!(opcodes(&got), vec![s2c::WELCOME]);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("an_off")),
    )
    .await;
    assert_eq!(opcodes(&got), vec![s2c::REGISTER_RESULT]);
    assert!(client::result(&got[0].payload).unwrap().is_ok());
}

#[tokio::test]
async fn new_app_gets_an_image_and_a_fresh_one_after_each_failure() {
    let addr = start_with(captcha_on()).await;
    let (mut r, mut w) = connect(addr).await;
    let f = call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    assert_eq!(f.opcode, s2c::WELCOME);
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(
        (f.opcode, f.payload.as_slice()),
        (s2c::REGISTER_GUARD, &[1u8, 0][..])
    );

    let got = exchange(&mut r, &mut w, c2s::CAPTCHA, &[]).await;
    let (id, len, png) = client::captcha(find(&got, s2c::CAPTCHA)).unwrap();
    assert!(id != 0 && len == 5);
    assert_eq!(&png[..8], b"\x89PNG\r\n\x1a\n");

    // Chưa nhập mã.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("an_new")),
    )
    .await;
    assert_eq!(opcodes(&got), vec![s2c::CAPTCHA, s2c::REGISTER_RESULT]);
    assert_eq!(failed(&got), "Nhập mã xác nhận trong ảnh.");
    let (next, _, _) = client::captcha(&got[0].payload).unwrap();
    assert!(next != 0 && next != id);

    // Mã sai: ảnh mới, mã cũ không dùng lại được.
    let body = client::register_captcha(&form("an_new"), next, "ZZZZ");
    let got = exchange(&mut r, &mut w, c2s::REGISTER, &body).await;
    assert_eq!(opcodes(&got), vec![s2c::CAPTCHA, s2c::REGISTER_RESULT]);
    assert_eq!(failed(&got), "Mã xác nhận không đúng.");
}

#[tokio::test]
async fn old_app_is_told_to_update() {
    let addr = start_with(captcha_on()).await;
    let (mut r, mut w) = connect(addr).await;
    let f = call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    assert_eq!(f.opcode, s2c::WELCOME);
    // Bản cũ bỏ qua RegisterGuard, không xin ảnh: không nhận ảnh mới. Server báo lại RegisterGuard trước kết quả (bản mới
    // mở kết nối trước khi bật captcha thì hiện ô mã).
    let got = exchange(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("an_old")),
    )
    .await;
    assert_eq!(
        opcodes(&got),
        vec![
            s2c::REGISTER_GUARD,
            s2c::REGISTER_GUARD,
            s2c::REGISTER_RESULT
        ]
    );
    assert_eq!(
        failed(&got),
        "Cần nhập mã xác nhận để đăng ký. Bản game cũ chưa có ô mã: cập nhật bản mới."
    );
}
