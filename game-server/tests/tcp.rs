//! Chạy server thật trên một cổng ngẫu nhiên của 127.0.0.1 và nói chuyện qua TCP.

use std::sync::Arc;

use game_server::accounts::MemoryStore;
use game_server::protocol::{c2s, s2c, write_frame as raw_write, Frame, Reader};
use game_server::rules::{Date, RegisterForm};
use game_server::server::client::{self, read_frame, write_frame};
use game_server::server::{serve, Shared, MAX_LOGIN_FAILS};
use tokio::io::AsyncWriteExt;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::net::{TcpListener, TcpStream};

async fn start() -> std::net::SocketAddr {
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let shared = Shared::with_today(Arc::new(MemoryStore::default()), || Date {
        year: 2026,
        month: 11,
        day: 29,
    });
    tokio::spawn(serve(listener, shared));
    addr
}

async fn connect(addr: std::net::SocketAddr) -> (OwnedReadHalf, OwnedWriteHalf) {
    TcpStream::connect(addr).await.unwrap().into_split()
}

async fn call(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, opcode: u16, body: &[u8]) -> Frame {
    write_frame(w, opcode, body).await.unwrap();
    read_frame(r).await.unwrap()
}

fn form(user: &str) -> RegisterForm {
    RegisterForm {
        username: user.into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        phone: "0385123456".into(),
    }
}

#[tokio::test]
async fn hello_register_login_ping() {
    let addr = start().await;
    let (mut r, mut w) = connect(addr).await;

    let f = call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    assert_eq!(f.opcode, s2c::WELCOME);
    assert_eq!(Reader::new(&f.payload).u16(), Some(1));

    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("Tester_01")),
    )
    .await;
    assert_eq!(f.opcode, s2c::REGISTER_RESULT);
    assert_eq!(
        client::result(&f.payload),
        Some(Ok(("tester_01".into(), "Nguyễn Văn An".into())))
    );

    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("tester_01")),
    )
    .await;
    assert_eq!(
        client::result(&f.payload),
        Some(Err("Tên tài khoản đã có người dùng".into()))
    );

    let mut bad = form("abcdef");
    bad.confirm = "khac123".into();
    let f = call(&mut r, &mut w, c2s::REGISTER, &client::register(&bad)).await;
    assert_eq!(
        client::result(&f.payload),
        Some(Err("Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!".into()))
    );

    // Kết nối khác đăng nhập vào tài khoản vừa tạo.
    let (mut r2, mut w2) = connect(addr).await;
    call(&mut r2, &mut w2, c2s::HELLO, &client::hello()).await;
    let f = call(
        &mut r2,
        &mut w2,
        c2s::LOGIN,
        &client::login("TESTER_01", "secret1"),
    )
    .await;
    assert_eq!(f.opcode, s2c::LOGIN_RESULT);
    assert_eq!(
        client::result(&f.payload),
        Some(Ok(("tester_01".into(), "Nguyễn Văn An".into())))
    );
    let f = call(
        &mut r2,
        &mut w2,
        c2s::LOGIN,
        &client::login("tester_01", "sai"),
    )
    .await;
    assert_eq!(
        client::result(&f.payload),
        Some(Err("Sai tên tài khoản hoặc mật khẩu".into()))
    );

    let f = call(&mut r2, &mut w2, c2s::PING, &7u32.to_be_bytes()).await;
    assert_eq!(f.opcode, s2c::PONG);
    assert_eq!(Reader::new(&f.payload).u32(), Some(7));
}

#[tokio::test]
async fn hello_must_come_first_with_the_right_version() {
    let addr = start().await;
    let (mut r, mut w) = connect(addr).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("abcdef", "secret1"),
    )
    .await;
    assert_eq!(f.opcode, s2c::ERROR);
    assert_eq!(
        Reader::new(&f.payload).str().as_deref(),
        Some("Phải gửi Hello trước")
    );
    assert!(
        read_frame(&mut r).await.is_err(),
        "server đóng kết nối sau gói Error"
    );

    let (mut r, mut w) = connect(addr).await;
    let f = call(&mut r, &mut w, c2s::HELLO, &99u16.to_be_bytes()).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn garbage_length_and_unknown_opcodes_close_the_connection() {
    let addr = start().await;
    let (mut r, mut w) = connect(addr).await;
    w.write_all(&u32::MAX.to_be_bytes()).await.unwrap();
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(f.opcode, s2c::ERROR);

    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    raw_write(&mut w, 999, &[]).await.unwrap();
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(f.opcode, s2c::ERROR);
    assert_eq!(
        Reader::new(&f.payload).str().as_deref(),
        Some("Opcode không hỗ trợ: 999")
    );
}

#[tokio::test]
async fn too_many_wrong_passwords_close_the_connection() {
    let addr = start().await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    for _ in 0..MAX_LOGIN_FAILS {
        let f = call(
            &mut r,
            &mut w,
            c2s::LOGIN,
            &client::login("khongco1", "secret1"),
        )
        .await;
        assert_eq!(f.opcode, s2c::LOGIN_RESULT);
    }
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(f.opcode, s2c::ERROR);
    assert_eq!(
        Reader::new(&f.payload).str().as_deref(),
        Some("Sai mật khẩu quá nhiều lần")
    );
}
