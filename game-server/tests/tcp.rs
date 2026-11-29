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

/// Server với tốc độ đi rất nhanh, để test đi tới NPC không phải chờ.
async fn start_with(store: Arc<dyn Store>) -> std::net::SocketAddr {
    start_at_speed(store, u32::MAX).await
}

async fn start_at_speed(store: Arc<dyn Store>, walk_speed: u32) -> std::net::SocketAddr {
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let shared = Shared::with_today(store, || Date {
        year: 2026,
        month: 11,
        day: 29,
    })
    .with_walk_speed(walk_speed);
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

/// Gửi gói rồi Ping, đọc mọi gói server trả tới khi gặp Pong: biết chắc đã nhận đủ các gói của thao tác đó.
async fn exchange(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    opcode: u16,
    body: &[u8],
) -> Vec<Frame> {
    write_frame(w, opcode, body).await.unwrap();
    write_frame(w, c2s::PING, &0xC0FFEEu32.to_be_bytes())
        .await
        .unwrap();
    let mut got = Vec::new();
    loop {
        let f = read_frame(r).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        got.push(f);
    }
}

fn opcodes(frames: &[Frame]) -> Vec<u16> {
    frames.iter().map(|f| f.opcode).collect()
}

fn find(frames: &[Frame], opcode: u16) -> &[u8] {
    &frames
        .iter()
        .find(|f| f.opcode == opcode)
        .unwrap_or_else(|| panic!("không có gói {opcode} trong {:?}", opcodes(frames)))
        .payload
}

/// Đi tới `(x, y)`; server nhận thì không trả gói nào.
async fn walk(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, x: u16, y: u16) {
    let got = exchange(r, w, c2s::MOVE, &client::move_to(x, y)).await;
    assert!(got.is_empty(), "Move bị từ chối: {:?}", opcodes(&got));
}

/// Đọc các gói server gửi khi vào game có nhân vật: EnterResult, CharacterInfo, Map, Bag, Quests.
async fn enter_with_character(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
) -> (client::Info, Vec<client::BagRow>, Vec<client::QuestRow>) {
    let f = call(r, w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(f.opcode, s2c::ENTER_RESULT);
    assert_eq!(client::enter_result(&f.payload), Some(true));
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::CHARACTER_INFO);
    let info = client::character_info(&f.payload).unwrap();
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::MAP);
    let map = client::map(&f.payload).unwrap();
    assert_eq!(
        (map.id, map.x, map.y),
        (info.character.map, info.character.x, info.character.y)
    );
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::BAG);
    let (capacity, rows) = client::bag(&f.payload).unwrap();
    assert_eq!(capacity, 42);
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::QUESTS);
    let quests = client::quests(&f.payload).unwrap();
    (info, rows, quests)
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

    let (info, bag, quests) = enter_with_character(&mut r, &mut w).await;
    assert_eq!(
        quests.iter().map(|q| (q.id, q.step)).collect::<Vec<_>>(),
        [(1, 0)]
    );
    assert_eq!(quests[0].steps[0], ("Nói chuyện với Trưởng Làng".into(), 1));
    let c = &info.character;
    assert_eq!((c.name.as_str(), c.element, c.level), (name, 4, 1));
    assert_eq!((c.exp, info.exp_to_next), (0, 100));
    assert_eq!((c.hp, info.max_hp, c.mp, info.max_mp), (100, 100, 50, 50));
    assert_eq!((c.xu, c.map, c.x, c.y), (0, 1, 200, 400));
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
    let (info, bag, _) = enter_with_character(&mut r, &mut w).await;
    assert_eq!(info.character.name, name);
    assert_eq!(bag.len(), 4);
    quest_flow(&mut r, &mut w).await;

    // Kết nối mới: tiến độ nhiệm vụ, cấp, Xu, túi đều đã lưu.
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    let (info, bag, quests) = enter_with_character(&mut r, &mut w).await;
    assert_eq!((info.character.level, info.character.xu), (2, 500));
    // Vị trí lúc nói chuyện lần cuối (cạnh Trưởng Làng) đã lưu.
    assert_eq!((info.character.x, info.character.y), (300, 400));
    assert_eq!(bag[0].qty, 15);
    assert_eq!(
        quests.iter().map(|q| (q.id, q.step)).collect::<Vec<_>>(),
        [(2, 1)]
    );

    // Hai kết nối cùng tài khoản cùng trả nhiệm vụ 2 một lúc: chỉ một bên nhận thưởng (khoá dòng nhân vật).
    walk(&mut r, &mut w, 880, 400).await;
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(2)).await;
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(2)).await; // đưa 5 bình máu
    walk(&mut r, &mut w, 300, 400).await;
    let (mut r2, mut w2) = connect(addr).await;
    call(&mut r2, &mut w2, c2s::HELLO, &client::hello()).await;
    call(
        &mut r2,
        &mut w2,
        c2s::LOGIN,
        &client::login(&user, "secret1"),
    )
    .await;
    enter_with_character(&mut r2, &mut w2).await;
    walk(&mut r2, &mut w2, 300, 400).await;
    let to_chief = client::talk(1);
    let (a, b) = tokio::join!(
        exchange(&mut r, &mut w, c2s::TALK_NPC, &to_chief),
        exchange(&mut r2, &mut w2, c2s::TALK_NPC, &to_chief),
    );
    let done = [&a, &b]
        .iter()
        .filter(|got| got.iter().any(|f| f.opcode == s2c::QUEST_DONE))
        .count();
    assert_eq!(done, 1, "{:?} / {:?}", opcodes(&a), opcodes(&b));
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    let (info, _, quests) = enter_with_character(&mut r, &mut w).await;
    assert_eq!((info.character.level, info.character.xu), (3, 1300));
    assert_eq!(quests[0].id, 3);
}

/// Đã vào game với nhân vật mới (nhiệm vụ 1 bước đầu): làm xong nhiệm vụ 1 bằng TalkNpc.
async fn quest_flow(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) {
    // NPC không có, NPC ở bản đồ khác: chỉ báo, không đóng kết nối.
    let got = exchange(r, w, c2s::TALK_NPC, &client::talk(99)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Không có NPC 99")
    );
    let got = exchange(r, w, c2s::TALK_NPC, &client::talk(3)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy đến Rừng Tre để gặp Người Đốn Củi")
    );

    // Đứng ở chỗ xuất hiện (200, 400), Trưởng Làng ở (320, 400): xa quá, không báo cáo từ xa được.
    let got = exchange(r, w, c2s::TALK_NPC, &client::talk(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy lại gần Trưởng Làng để nói chuyện")
    );
    walk(r, w, 300, 400).await;
    let got = exchange(r, w, c2s::TALK_NPC, &client::talk(1)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_SAY, s2c::QUESTS]);
    let (npc, npc_name, text) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!((npc, npc_name.as_str()), (1, "Trưởng Làng"));
    assert!(text.contains("Thợ Rèn"));
    assert_eq!(client::quests(find(&got, s2c::QUESTS)).unwrap()[0].step, 1);

    walk(r, w, 880, 400).await;
    exchange(r, w, c2s::TALK_NPC, &client::talk(2)).await;
    walk(r, w, 300, 400).await;
    let got = exchange(r, w, c2s::TALK_NPC, &client::talk(1)).await;
    assert_eq!(
        opcodes(&got),
        [
            s2c::NPC_SAY,
            s2c::QUEST_DONE,
            s2c::NOTICE,
            s2c::CHARACTER_INFO,
            s2c::BAG,
            s2c::QUESTS
        ]
    );
    assert_eq!(
        client::quest_done(find(&got, s2c::QUEST_DONE)),
        Some((
            1,
            "Ngày Đầu Ở Làng".into(),
            vec![
                "100 kinh nghiệm".into(),
                "500 Xu".into(),
                "5 Bình máu nhỏ".into()
            ]
        ))
    );
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Lên cấp 2!")
    );
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(
        (info.character.level, info.character.exp, info.character.xu),
        (2, 0, 500)
    );
    assert_eq!(client::bag(find(&got, s2c::BAG)).unwrap().1[0].qty, 15);
    // Nhiệm vụ 2 nhận ngay, bước "Đạt cấp độ 2" đã thoả nên đang ở bước 2 (chỉ số 1).
    let quests = client::quests(find(&got, s2c::QUESTS)).unwrap();
    assert_eq!(
        quests.iter().map(|q| (q.id, q.step)).collect::<Vec<_>>(),
        [(2, 1)]
    );
}

#[tokio::test]
async fn quests_by_talking_to_npcs() {
    let addr = start().await;
    character_flow(addr, "tester_04", "Trần Thủ Độ").await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("tester_04", "secret1"),
    )
    .await;
    // Chưa EnterGame thì chưa được nói chuyện với NPC.
    let f = call(&mut r, &mut w, c2s::TALK_NPC, &client::talk(1)).await;
    assert_eq!(
        (f.opcode, Reader::new(&f.payload).str().as_deref()),
        (s2c::ERROR, Some("Chưa vào game"))
    );

    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("tester_04", "secret1"),
    )
    .await;
    enter_with_character(&mut r, &mut w).await;
    quest_flow(&mut r, &mut w).await;
}

#[tokio::test]
async fn whole_chain_through_the_portal() {
    let addr = start().await;
    character_flow(addr, "tester_05", "Ngô Quyền").await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("tester_05", "secret1"),
    )
    .await;
    enter_with_character(&mut r, &mut w).await;

    // Cấp 1 chưa qua được cổng (cần cấp 3).
    walk(&mut r, &mut w, 1560, 400).await;
    let got = exchange(&mut r, &mut w, c2s::USE_PORTAL, &client::portal(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Cần đạt cấp 3 để đi qua Đường ra Rừng Tre")
    );
    walk(&mut r, &mut w, 200, 400).await;

    quest_flow(&mut r, &mut w).await; // xong nhiệm vụ 1, cấp 2
    walk(&mut r, &mut w, 880, 400).await;
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(2)).await;
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(2)).await; // đưa 5 bình máu
    walk(&mut r, &mut w, 300, 400).await;
    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(1)).await;
    assert!(got.iter().any(|f| f.opcode == s2c::QUEST_DONE));
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(1)).await; // nhận việc nhiệm vụ 3

    // Qua cổng: phải đứng gần cổng.
    let got = exchange(&mut r, &mut w, c2s::USE_PORTAL, &client::portal(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy lại gần Đường ra Rừng Tre để đi qua")
    );
    walk(&mut r, &mut w, 1560, 400).await;
    let got = exchange(&mut r, &mut w, c2s::USE_PORTAL, &client::portal(1)).await;
    assert_eq!(opcodes(&got), [s2c::MAP, s2c::CHARACTER_INFO, s2c::QUESTS]);
    let map = client::map(find(&got, s2c::MAP)).unwrap();
    assert_eq!(
        (map.id, map.name.as_str(), map.x, map.y),
        (2, "Rừng Tre", 96, 400)
    );
    assert_eq!(map.npcs, [(3, "Người Đốn Củi".to_string(), 500, 400)]);
    assert_eq!(map.portals, [(2, "Đường về Làng".to_string(), 32, 400)]);
    // Bước "Đến Rừng Tre" xong khi vào bản đồ: giờ là bước diệt Lợn Rừng.
    let quests = client::quests(find(&got, s2c::QUESTS)).unwrap();
    assert_eq!(
        quests.iter().map(|q| (q.id, q.step)).collect::<Vec<_>>(),
        [(3, 2)]
    );
    // Cổng ở bản đồ khác không dùng được.
    let got = exchange(&mut r, &mut w, c2s::USE_PORTAL, &client::portal(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy lại gần Đường ra Rừng Tre để đi qua")
    );
}

/// Tốc độ thật: không dịch chuyển tức thời, không ra ngoài bản đồ, không nói chuyện từ xa.
#[tokio::test]
async fn movement_is_checked_by_the_server() {
    let addr = start_at_speed(Arc::new(MemoryStore::default()), 160).await;
    character_flow(addr, "tester_06", "Lê Hoàn Thử").await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("tester_06", "secret1"),
    )
    .await;
    enter_with_character(&mut r, &mut w).await;

    // Nhảy thẳng tới cạnh Thợ Rèn (680 đơn vị): bị từ chối, server trả vị trí cũ.
    let got = exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(880, 400)).await;
    assert_eq!(
        client::position(find(&got, s2c::POSITION)),
        Some((200, 400))
    );
    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(2)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy lại gần Thợ Rèn để nói chuyện")
    );
    // Ra ngoài bản đồ: bị từ chối.
    let got = exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(200, 900)).await;
    assert_eq!(
        client::position(find(&got, s2c::POSITION)),
        Some((200, 400))
    );

    // Đi từng bước ngắn thì được.
    walk(&mut r, &mut w, 224, 400).await;
    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(1)).await;
    assert!(
        got.iter().any(|f| f.opcode == s2c::NPC_SAY),
        "{:?}",
        opcodes(&got)
    );
}
