//! Xác minh Gmail lúc đăng nhập qua TCP thật (docs/rules/verify.md): bắt buộc thì LoginResult là lỗi và có EmailVerify đi
//! trước, nhập mã rồi đăng nhập lại là vào được; chỉ nhắc thì vẫn vào; kết nối chưa đăng nhập không xin được mã.

mod common;

use std::sync::{Arc, Mutex};

use common::{call, connect, form, read_reply};
use game_core::verify::VerifyRules;
use game_protocol::{c2s, s2c};
use game_server::client::{self, read_frame, write_frame};
use game_server::email::{self, KeyChange, MailSender, OutMail};
use game_server::{serve, verify, Shared};
use game_storage::{BoxFuture, MemoryStore, Store};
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

async fn start(required: bool) -> (std::net::SocketAddr, Shared, Arc<Fake>) {
    let shared = Shared::new(Arc::new(MemoryStore::default()) as Arc<dyn Store>);
    let fake = Arc::new(Fake::default());
    shared.email.set_sender(fake.clone());
    let key = KeyChange::Set("re_test_123456789".into());
    email::set_settings(&shared, true, "no-reply@anhhungloanthe.com", key, "admin")
        .await
        .unwrap();
    let rules = VerifyRules {
        enabled: true,
        required,
        ..VerifyRules::default()
    };
    verify::set_settings(&shared, rules, "admin").await.unwrap();
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    tokio::spawn(serve(listener, shared.clone()));
    (addr, shared, fake)
}

#[tokio::test]
async fn an_unverified_account_must_enter_the_code_before_playing() {
    let (addr, _shared, fake) = start(true).await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;

    // Chưa đăng nhập: không xin được mã cho ai.
    let f = call(&mut r, &mut w, c2s::EMAIL_VERIFY_SEND, &[]).await;
    assert_eq!(f.opcode, s2c::EMAIL_VERIFY_RESULT);
    assert!(!client::verify::answer(&f.payload).unwrap().ok);
    assert!(fake.0.lock().unwrap().is_empty());

    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("tester_01")),
    )
    .await;
    assert!(client::result(&f.payload).unwrap().is_ok());

    // Đúng mật khẩu: EmailVerify trước, LoginResult là lỗi (bản game cũ hiện câu này).
    let login = client::login("tester_01", "secret1");
    let f = call(&mut r, &mut w, c2s::LOGIN, &login).await;
    assert_eq!(f.opcode, s2c::EMAIL_VERIFY);
    let ask = client::verify::ask(&f.payload).unwrap();
    assert!(ask.required && !ask.has_code && ask.wait == 0);
    assert_eq!(ask.email, "te•••@gmail.com", "không gửi Gmail đầy đủ");
    // Mật khẩu đúng nên có vé đăng nhập trước LoginResult; `read_reply` bỏ qua như bản game cũ.
    let f = read_reply(&mut r).await;
    assert_eq!(f.opcode, s2c::LOGIN_RESULT);
    let refused = client::result(&f.payload).unwrap().unwrap_err();
    assert!(refused.contains("chưa xác minh Gmail"), "{refused}");

    let f = call(&mut r, &mut w, c2s::EMAIL_VERIFY_SEND, &[]).await;
    let sent = client::verify::answer(&f.payload).unwrap();
    assert!(!sent.text.contains("testerx01"), "{sent:?}");
    assert!(sent.ok && sent.step == 1 && sent.wait == 60, "{sent:?}");
    let code: String = {
        let mails = fake.0.lock().unwrap();
        let t = &mails.last().unwrap().text;
        t[t.find("là:").unwrap() + "là:".len()..]
            .trim_start()
            .chars()
            .take(6)
            .collect()
    };

    // Mở Gmail lấy mã thì game có thể rớt mạng: kết nối mới, đăng nhập lại, mã cũ vẫn dùng được.
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &login).await;
    assert!(client::verify::ask(&f.payload).unwrap().has_code);
    assert_eq!(read_reply(&mut r).await.opcode, s2c::LOGIN_RESULT);
    let f = call(
        &mut r,
        &mut w,
        c2s::EMAIL_VERIFY_CODE,
        &client::verify::code(&code),
    )
    .await;
    let done = client::verify::answer(&f.payload).unwrap();
    assert!(done.ok && done.step == 2, "{done:?}");

    let f = call(&mut r, &mut w, c2s::LOGIN, &login).await;
    assert_eq!(f.opcode, s2c::LOGIN_RESULT);
    assert!(client::result(&f.payload).unwrap().is_ok());
    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(f.opcode, s2c::ENTER_RESULT);
}

#[tokio::test]
async fn registering_does_not_open_the_game_before_the_code() {
    let (addr, _shared, _fake) = start(true).await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let body = client::register(&form("tester_01"));
    call(&mut r, &mut w, c2s::REGISTER, &body).await;
    write_frame(&mut w, c2s::ENTER_GAME, &[]).await.unwrap();
    assert_eq!(read_frame(&mut r).await.unwrap().opcode, s2c::ERROR);
}

#[tokio::test]
async fn a_reminder_lets_the_player_in() {
    let (addr, shared, _fake) = start(false).await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let body = client::register(&form("tester_01"));
    call(&mut r, &mut w, c2s::REGISTER, &body).await;
    let login = client::login("tester_01", "secret1");
    let f = call(&mut r, &mut w, c2s::LOGIN, &login).await;
    assert!(!client::verify::ask(&f.payload).unwrap().required);
    let f = read_reply(&mut r).await;
    assert!(client::result(&f.payload).unwrap().is_ok());
    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(f.opcode, s2c::ENTER_RESULT);

    // Chuyển sang bắt buộc sau lúc đăng nhập: kết nối cũ cũng không vào game lại được.
    let mut rules = shared.verify.rules();
    rules.required = true;
    verify::set_settings(&shared, rules, "admin").await.unwrap();
    write_frame(&mut w, c2s::ENTER_GAME, &[]).await.unwrap();
    assert_eq!(read_frame(&mut r).await.unwrap().opcode, s2c::ERROR);

    // Quản trị viên đánh dấu đã xác minh: lần sau không hỏi nữa.
    verify::set_by_admin(&shared, "tester_01", true, 1)
        .await
        .unwrap();
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &login).await;
    assert_eq!(f.opcode, s2c::LOGIN_RESULT);
}
