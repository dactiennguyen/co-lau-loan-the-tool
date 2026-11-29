//! Chạy server thật trên một cổng ngẫu nhiên của 127.0.0.1 và nói chuyện qua TCP.

use std::sync::Arc;

use game_server::pg::PgStore;
use game_server::protocol::{c2s, s2c, write_frame as raw_write, Frame, Reader};
use game_server::rules::{Date, RegisterForm};
use game_server::server::client::{self, read_frame, write_frame};
use game_server::server::{serve, Shared, MAX_LOGIN_FAILS};
use game_server::store::{MemoryStore, Store};
use tokio::io::AsyncWriteExt;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::net::{TcpListener, TcpStream};

async fn start() -> std::net::SocketAddr {
    start_with(Arc::new(MemoryStore::default())).await
}

async fn start_with(store: Arc<dyn Store>) -> std::net::SocketAddr {
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let shared = Shared::with_today(store, || Date {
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

/// Đọc ba gói server gửi khi vào game có nhân vật: EnterResult, CharacterInfo, Bag.
async fn enter_with_character(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
) -> (client::Info, Vec<client::BagRow>) {
    let f = call(r, w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(f.opcode, s2c::ENTER_RESULT);
    assert_eq!(client::enter_result(&f.payload), Some(true));
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::CHARACTER_INFO);
    let info = client::character_info(&f.payload).unwrap();
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::BAG);
    let (capacity, rows) = client::bag(&f.payload).unwrap();
    assert_eq!(capacity, 42);
    (info, rows)
}

/// Đăng ký xong: vào game (chưa có nhân vật), bảng lựa chọn, tạo nhân vật, vào game lại thì nhận
/// thông tin nhân vật và túi đồ khởi đầu.
async fn character_flow(addr: std::net::SocketAddr, user: &str, name: &str) {
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form(user)),
    )
    .await;
    assert!(
        matches!(client::result(&f.payload), Some(Ok(_))),
        "{:?}",
        client::result(&f.payload)
    );

    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(f.opcode, s2c::ENTER_RESULT);
    assert_eq!(client::enter_result(&f.payload), Some(false));

    let f = call(&mut r, &mut w, c2s::CHARACTER_OPTIONS, &[]).await;
    let opts = client::options(&f.payload).unwrap();
    assert_eq!(opts.len(), 6);
    assert_eq!(opts[0].0, "Giới Tính");
    assert_eq!(
        opts[5].1.iter().map(|c| c.0.as_str()).collect::<Vec<_>>(),
        ["Hỏa", "Lôi", "Thủy"]
    );
    assert_eq!(opts[4].1[0].1, vec![0xFF2B1B10]);

    let f = call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create("Hùng", [0; 6]),
    )
    .await;
    assert_eq!(
        client::create_result(&f.payload),
        Some(Err("Tên nhân vật từ 5 đến 15 ký tự!".into()))
    );
    let f = call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create(name, [1, 2, 3, 4, 5, 2]),
    )
    .await;
    assert_eq!(f.opcode, s2c::CREATE_RESULT);
    let c = client::create_result(&f.payload).unwrap().unwrap();
    assert_eq!((c.name.as_str(), c.element, c.level), (name, 4, 1));
    assert_eq!(c.appearance, [1, 2, 3, 4, 5, 2]);
    let f = call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create("Tên Khác Nữa", [0; 6]),
    )
    .await;
    assert_eq!(
        client::create_result(&f.payload),
        Some(Err("Tài khoản đã có nhân vật".into()))
    );

    let (info, bag) = enter_with_character(&mut r, &mut w).await;
    let c = &info.character;
    assert_eq!((c.name.as_str(), c.element, c.level), (name, 4, 1));
    assert_eq!((c.exp, info.exp_to_next), (0, 100));
    assert_eq!((c.hp, info.max_hp, c.mp, info.max_mp), (100, 100, 50, 50));
    assert_eq!((c.xu, c.map, c.x, c.y), (0, 1, 200, 300));
    assert_eq!(c.appearance, [1, 2, 3, 4, 5, 2]);
    assert_eq!(
        bag.iter()
            .map(|b| (b.slot, b.name.as_str(), b.qty))
            .collect::<Vec<_>>(),
        [
            (0, "Bình máu nhỏ", 10),
            (1, "Bình nội lực nhỏ", 10),
            (2, "Kiếm gỗ", 1),
            (3, "Áo vải", 1)
        ]
    );
}

#[tokio::test]
async fn enter_game_create_character_then_info_and_bag() {
    let addr = start().await;
    character_flow(addr, "tester_02", "Lý Công Uẩn").await;

    // Người khác không lấy được tên đã có (không phân biệt hoa thường).
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("tester_03")),
    )
    .await;
    let f = call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create("lý công uẩn", [0; 6]),
    )
    .await;
    assert_eq!(
        client::create_result(&f.payload),
        Some(Err("Tên nhân vật đã có người dùng".into()))
    );
}

#[tokio::test]
async fn character_packets_need_a_login() {
    let addr = start().await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(f.opcode, s2c::ERROR);
    assert_eq!(
        Reader::new(&f.payload).str().as_deref(),
        Some("Chưa đăng nhập")
    );
}

/// Cả luồng trên PostgreSQL thật. Chạy khi có `TEST_DATABASE_URL`, ví dụ
/// `TEST_DATABASE_URL=postgres://game:...@127.0.0.1:5434/game cargo test` (README.md).
#[tokio::test]
async fn the_same_flow_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    // Tên riêng cho mỗi lần chạy để chạy lại nhiều lần trên cùng database.
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    let user = format!("pg_{tag}");
    let name = format!("Thử {tag}");
    let addr = start_with(Arc::new(pg)).await;
    character_flow(addr, &user, &name).await;

    // Đăng nhập lại ở kết nối mới vẫn có nhân vật và túi đồ (đã lưu vào database).
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    let (info, bag) = enter_with_character(&mut r, &mut w).await;
    assert_eq!(info.character.name, name);
    assert_eq!(bag.len(), 4);
}
