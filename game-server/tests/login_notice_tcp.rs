//! Thông báo ở màn Đăng nhập qua TCP (`docs/rules/login-notice.md#gói`): LoginNotice tới ngay sau Welcome khi bật và có lời.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::login_notice::LoginNoticeRules;
use game_protocol::{c2s, s2c};
use game_server::client;
use game_storage::MemoryStore;

async fn hello_with(rules: LoginNoticeRules) -> Vec<game_protocol::Frame> {
    let mut cat = Catalog::sample();
    cat.login_notice = rules;
    let addr = start(Arc::new(MemoryStore::default()), cat, fixed_day, |s| s).await;
    let (mut r, mut w) = connect(addr).await;
    exchange(&mut r, &mut w, c2s::HELLO, &client::hello()).await
}

#[tokio::test]
async fn on_with_text_sends_login_notice_right_after_welcome() {
    let got = hello_with(LoginNoticeRules {
        show: true,
        title: " OPEN TEST ".into(),
        text: "Mở cửa 8h\r\nngày 27".into(),
    })
    .await;
    assert_eq!(opcodes(&got), vec![s2c::WELCOME, s2c::LOGIN_NOTICE]);
    assert_eq!(
        client::login_notice(&got[1].payload),
        Some(("OPEN TEST".into(), "Mở cửa 8h\nngày 27".into()))
    );
}

#[tokio::test]
async fn off_or_empty_sends_nothing_extra() {
    let off = LoginNoticeRules {
        show: false,
        title: "OPEN TEST".into(),
        text: "Mở cửa".into(),
    };
    assert_eq!(opcodes(&hello_with(off).await), vec![s2c::WELCOME]);
    let empty = LoginNoticeRules {
        show: true,
        title: "OPEN TEST".into(),
        text: "  ".into(),
    };
    assert_eq!(opcodes(&hello_with(empty).await), vec![s2c::WELCOME]);
}
