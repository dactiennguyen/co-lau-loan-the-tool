//! Bảo mật trong game qua TCP (docs/rules/security.md): đổi mật khẩu mà vẫn chơi tiếp, gõ sai nhiều thì phải chờ, xác minh Gmail
//! trong cửa sổ.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::{Arc, Mutex};

use common::*;
use game_core::verify::VerifyRules;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::security::{op, SecurityInfo};
use game_server::email::{self, KeyChange, MailSender, OutMail};
use game_server::{serve, verify, Shared};
use game_storage::{BoxFuture, MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::net::TcpListener;

#[derive(Default)]
struct Fake(Mutex<Vec<OutMail>>);

impl MailSender for Fake {
    fn send<'a>(
        &'a self,
        _key: &'a str,
        _from: &'a str,
        mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>> {
        self.0.lock().unwrap().push(mail.clone());
        Box::pin(async { Ok(()) })
    }
}

async fn start(clock: Option<fn() -> u64>) -> (std::net::SocketAddr, Shared) {
    let mut shared = Shared::new(Arc::new(MemoryStore::default()) as Arc<dyn Store>);
    if let Some(clock) = clock {
        shared = shared.with_clock(clock);
    }
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    tokio::spawn(serve(listener, shared.clone()));
    (addr, shared)
}

/// Gói Security cuối: gói đầu có thể là trạng thái gửi lúc vào game.
fn info(got: &[Frame]) -> SecurityInfo {
    client::security::state(
        all(got, s2c::SECURITY)
            .last()
            .expect("không có gói Security"),
    )
    .unwrap()
}

async fn ask(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    what: u8,
    texts: &[&str],
) -> SecurityInfo {
    info(&exchange(r, w, c2s::SECURITY, &op(what, texts)).await)
}

async fn login_with(addr: std::net::SocketAddr, user: &str, password: &str) -> Result<(), String> {
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(user, password)).await;
    client::result(&f.payload).unwrap().map(|_| ())
}

#[tokio::test]
async fn changing_the_password_keeps_the_player_in_the_game() {
    let (addr, _shared) = start(None).await;
    let (mut r, mut w) = new_player(addr, "tester_01", "NhanVatMot").await;

    let i = ask(&mut r, &mut w, 0, &[]).await;
    assert_eq!((i.what, i.ok, i.text.as_str()), (0, true, ""));
    assert_eq!(i.email, "te•••@gmail.com", "không gửi Gmail đầy đủ");
    assert!(!i.verified && !i.open && !i.has_code && i.digits == 6);

    for (texts, says) in [
        (
            ["", "secret2", "secret2"],
            "Vui lòng nhập mật khẩu hiện tại!",
        ),
        (["secret1", "abc", "abc"], "Mật khẩu từ 6 đến 50 ký tự!"),
        (["secret1", "secret2", "secret3"], "chưa khớp"),
        (["secret1", "secret1", "secret1"], "phải khác"),
        (
            ["secret9", "secret2", "secret2"],
            "Mật khẩu hiện tại không đúng",
        ),
    ] {
        let i = ask(&mut r, &mut w, 1, &texts).await;
        assert!(i.what == 1 && !i.ok && i.text.contains(says), "{i:?}");
    }
    assert!(login_with(addr, "tester_01", "secret2").await.is_err());

    let i = ask(&mut r, &mut w, 1, &["secret1", "secret2", "secret2"]).await;
    assert!(i.what == 1 && i.ok, "{i:?}");
    assert!(login_with(addr, "tester_01", "secret1").await.is_err());
    login_with(addr, "tester_01", "secret2").await.unwrap();
    // Kết nối đang chơi vẫn dùng được, kể cả vào lại game.
    enter(&mut r, &mut w).await;
}

static CLOCK: AtomicU64 = AtomicU64::new(1_800_000_000_000);

fn clock() -> u64 {
    CLOCK.load(Ordering::SeqCst)
}

#[tokio::test]
async fn guessing_the_password_has_to_wait_even_after_coming_back() {
    let (addr, _shared) = start(Some(clock)).await;
    let (mut r, mut w) = new_player(addr, "tester_01", "NhanVatMot").await;
    for n in 0..5 {
        let guess = format!("wrong{n}");
        let i = ask(&mut r, &mut w, 1, &[&guess, "secret2", "secret2"]).await;
        assert!(i.text.contains("không đúng"), "{i:?}");
    }
    let right = ["secret1", "secret2", "secret2"];
    let i = ask(&mut r, &mut w, 1, &right).await;
    assert!(!i.ok && i.text.contains("sau 60 phút"), "{i:?}");
    drop((r, w));

    let (mut r, mut w) = login(addr, "tester_01").await;
    enter(&mut r, &mut w).await;
    let i = ask(&mut r, &mut w, 1, &right).await;
    assert!(!i.ok && i.text.contains("quá nhiều lần"), "{i:?}");
    CLOCK.fetch_add(3_600_000, Ordering::SeqCst);
    assert!(ask(&mut r, &mut w, 1, &right).await.ok);
}

#[tokio::test]
async fn the_gmail_is_verified_from_the_window() {
    let (addr, shared) = start(None).await;
    let (mut r, mut w) = new_player(addr, "tester_01", "NhanVatMot").await;
    let i = ask(&mut r, &mut w, 2, &[]).await;
    assert!(!i.ok && i.text.contains("đang tắt"), "{i:?}");

    let fake = Arc::new(Fake::default());
    shared.email.set_sender(fake.clone());
    let key = KeyChange::Set("re_test_123456789".into());
    email::set_settings(&shared, true, "no-reply@anhhungloanthe.com", key, "admin")
        .await
        .unwrap();
    let rules = VerifyRules {
        enabled: true,
        required: false,
        ..VerifyRules::default()
    };
    verify::set_settings(&shared, rules, "admin").await.unwrap();

    let i = ask(&mut r, &mut w, 2, &[]).await;
    assert!(i.ok && i.open && i.has_code && i.wait > 0, "{i:?}");
    let code: String = {
        let mails = fake.0.lock().unwrap();
        let t = &mails.last().unwrap().text;
        t[t.find("là:").unwrap() + "là:".len()..]
            .trim_start()
            .chars()
            .take(6)
            .collect()
    };
    let wrong = if code == "000000" { "000001" } else { "000000" };
    assert!(!ask(&mut r, &mut w, 3, &[wrong]).await.ok);
    let got = exchange(&mut r, &mut w, c2s::SECURITY, &op(3, &[&code])).await;
    let i = info(&got);
    assert!(i.ok && i.what == 3 && i.verified, "{i:?}");
    find(&got, s2c::PIN_LOCK); // Khoá đồ biết đã có Gmail nhận mã
    let i = ask(&mut r, &mut w, 2, &[]).await;
    assert!(!i.ok && i.text.contains("đã xác minh rồi"), "{i:?}");
}
