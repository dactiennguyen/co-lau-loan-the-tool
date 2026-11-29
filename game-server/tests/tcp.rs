//! Chạy server thật trên một cổng ngẫu nhiên của 127.0.0.1 và nói chuyện qua TCP.

use std::sync::Arc;

use game_server::match3::{self, Board};
use game_server::pg::PgStore;
use game_server::protocol::{c2s, s2c, write_frame as raw_write, Frame, Reader};
use game_server::rules::{Date, RegisterForm};
use game_server::server::client::{self, read_frame, write_frame};
use game_server::server::{serve, Shared, MAX_LOGIN_FAILS};
use game_server::store::{MemoryStore, Store};
use game_server::world::{Catalog, Start};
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
    assert_eq!(f.opcode, s2c::MOBS);
    client::mobs(&f.payload).unwrap();
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::BAG);
    let (capacity, rows) = client::bag(&f.payload).unwrap();
    assert_eq!(capacity, 42);
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::EQUIPMENT);
    client::equipment(&f.payload).unwrap();
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::SKILLS);
    client::skills(&f.payload).unwrap();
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
    assert_eq!(
        (c.exp, info.exp_to_next),
        (0, 50),
        "bảng mốc của game gốc: cấp 1 cần 50"
    );
    // Thủy cấp 1: tiềm năng [10, 20, 10, 10], HP 5 × Thể Lực, Tấn công ⌊1,3 × Nội Lực⌋.
    assert_eq!((c.hp, info.max_hp), (50, 50));
    assert_eq!(info.potentials, [10, 20, 10, 10]);
    assert_eq!(
        (
            info.attack,
            info.defense,
            info.accuracy,
            info.evasion,
            info.crit
        ),
        (13, 10, 40, 60, 7)
    );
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
        (2, 50, 500),
        "100 EXP: cấp 1 cần 50, dư 50"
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
    assert_eq!(
        opcodes(&got),
        [s2c::MAP, s2c::MOBS, s2c::CHARACTER_INFO, s2c::QUESTS]
    );
    let mobs = client::mobs(find(&got, s2c::MOBS)).unwrap();
    assert_eq!(
        mobs.iter()
            .map(|m| (m.spawn, m.name.as_str(), m.state))
            .collect::<Vec<_>>(),
        [
            (1, "Lợn Rừng", 0),
            (2, "Lợn Rừng", 0),
            (3, "Lợn Rừng", 0),
            (4, "Sói Xám", 0),
            (5, "Sói Xám", 0)
        ]
    );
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

/// Đấu trường cho test trận: nhân vật mới xuất hiện ở Rừng Tre cạnh Lợn Rừng (spawn 1, ở 800, 400); Lợn Rừng
/// 20 HP, không gây sát thương, chắc chắn rơi bình máu. `turn_secs` để thử hết giờ lượt. Nhân vật tạo bằng
/// `arena_player` là hệ Hỏa: cấp 1 có 60 HP, Tấn công 20.
fn arena(turn_secs: u8) -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    m.hp = 20;
    m.attack = 0;
    m.drops[0].chance = 1.0;
    cat.battle.turn_secs = turn_secs;
    cat
}

async fn start_arena(store: Arc<dyn Store>, turn_secs: u8) -> std::net::SocketAddr {
    start_arena_with(store, arena(turn_secs)).await
}

async fn start_arena_with(store: Arc<dyn Store>, cat: Catalog) -> std::net::SocketAddr {
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let shared = Shared::with_today(store, || Date {
        year: 2026,
        month: 11,
        day: 29,
    })
    .with_walk_speed(u32::MAX)
    .with_catalog(cat)
    .with_seed(42);
    tokio::spawn(serve(listener, shared));
    addr
}

/// Đăng ký, tạo nhân vật, vào game ở đấu trường.
async fn arena_player(
    addr: std::net::SocketAddr,
    user: &str,
    name: &str,
) -> (OwnedReadHalf, OwnedWriteHalf) {
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form(user)),
    )
    .await;
    call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create(name, [0; 6]),
    )
    .await;
    enter_with_character(&mut r, &mut w).await;
    (r, w)
}

/// Nước ăn được nhiều kiếm nhất ở đợt đầu.
fn best_sword_move(b: &Board) -> match3::Move {
    let moves = match3::legal_moves(b);
    *moves
        .iter()
        .max_by_key(|m| {
            let mut t = b.clone();
            t.swap(m);
            let (hit, _) = match3::find_runs(&t);
            (0..64)
                .filter(|&i| hit[i] && match3::piece::kind(t.cells[i]) == match3::piece::SWORD)
                .count()
        })
        .unwrap()
}

/// Chạy lại trên bàn của client mọi BattleTurn, BattleCast trong `got` theo thứ tự, kiểm CRC sau mỗi gói.
fn replay_all(board: &mut Board, got: &[Frame]) {
    for f in got {
        if f.opcode == s2c::BATTLE_TURN {
            let t = client::battle_turn(&f.payload).unwrap();
            assert!(client::replay(board, &t), "CRC lệch sau lượt {t:?}");
        } else if f.opcode == s2c::BATTLE_CAST {
            let c = client::battle_cast(&f.payload).unwrap();
            assert!(client::replay_cast(board, &c), "CRC lệch sau kỹ năng {c:?}");
        }
    }
}

/// Đánh tới hết trận, chạy lại từng lượt trên bàn của mình và kiểm CRC. Trả các gói sau cùng (có BattleEnd).
async fn fight_to_the_end(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    mut board: Board,
) -> Vec<Frame> {
    for _ in 0..500 {
        let got = exchange(
            r,
            w,
            c2s::BATTLE_MOVE,
            &client::battle_move(&best_sword_move(&board)),
        )
        .await;
        replay_all(&mut board, &got);
        // Quái đủ nội lực thì có lúc dùng kỹ năng (phá quân, kiếm lửa: bàn đổi, đã chạy lại ở trên).
        for f in got.iter().filter(|f| f.opcode == s2c::BATTLE_CAST) {
            let c = client::battle_cast(&f.payload).unwrap();
            assert!(c.side == 1 && c.mp >= 25 && c.level == 1, "{c:?}");
        }
        if got.iter().any(|f| f.opcode == s2c::BATTLE_END) {
            return got;
        }
    }
    panic!("trận không kết thúc");
}

/// Thắng Lợn Rừng: EXP, Xu, bình máu; quái biến mất tới khi hồi sinh.
async fn battle_flow(addr: std::net::SocketAddr, user: &str, name: &str) {
    let (mut r, mut w) = arena_player(addr, user, name).await;

    // Đứng ở (780, 400): Sói Xám (spawn 4, ở 1900) quá xa.
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(4)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy lại gần Sói Xám để thách đấu")
    );

    // Mặc Áo vải (+20 HP tối đa): vào trận với 60/80 HP để thử uống bình.
    let got = exchange(&mut r, &mut w, c2s::EQUIP, &[3]).await;
    assert_eq!(
        client::equipment(find(&got, s2c::EQUIPMENT)),
        Some(vec![(1, 4, "Áo vải".to_string())])
    );
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert_eq!(
        (
            start.spawn,
            start.name.as_str(),
            start.foe.hp,
            start.player.hp,
            start.player.max_hp
        ),
        (1, "Lợn Rừng", 20, 60, 80)
    );
    assert_eq!(
        (start.player.mp, start.player.max_mp),
        (0, 100),
        "vào trận nội lực là 0"
    );
    assert_eq!((start.level, start.element), (1, 1));
    assert_eq!((start.turn_secs, start.first), (30, 0));
    assert!(start.board.is_full() && !match3::has_run(&start.board));

    // Trong trận: không đi lại, không thách đấu con khác; nước sai chỉ bị báo.
    let got = exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(790, 400)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Đang trong trận")
    );
    let bad = match3::Move::new(0, 0, 7, 7);
    let got = exchange(&mut r, &mut w, c2s::BATTLE_MOVE, &client::battle_move(&bad)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Nước đi không hợp lệ")
    );

    // Uống bình máu trong trận: hồi 20 HP (tới mức tối đa), mất lượt, quái đi.
    let mut board = start.board;
    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &client::use_item(0)).await;
    let (side, item, name, hp, mp, me) = client::battle_item(find(&got, s2c::BATTLE_ITEM)).unwrap();
    assert_eq!(
        (side, item, name.as_str(), hp, mp, me.hp),
        (0, 1, "Bình máu nhỏ", 20, 0, 80)
    );
    assert_eq!(client::bag(find(&got, s2c::BAG)).unwrap().1[0].qty, 9);
    let turns: Vec<_> = got
        .iter()
        .filter(|f| f.opcode == s2c::BATTLE_TURN)
        .map(|f| client::battle_turn(&f.payload).unwrap())
        .collect();
    assert!(!turns.is_empty() && turns.iter().all(|t| t.side == 1));
    for t in &turns {
        assert!(client::replay(&mut board, t));
    }
    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &client::use_item(0)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("HP đã đầy")
    );

    let got = fight_to_the_end(&mut r, &mut w, board).await;
    let (result, exp, xu, items) = client::battle_end(find(&got, s2c::BATTLE_END)).unwrap();
    assert_eq!(result, 1, "thắng");
    assert!(
        exp >= 1,
        "EXP {exp} (Lợn Rừng cấp 1 cho 1 EXP gốc, cộng sao và giọt nước ăn trong trận)"
    );
    assert_eq!(items, [(1, "Bình máu nhỏ".to_string(), 1)]);
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu, xu);
    // Áo vải + 6 HP mỗi cấp Thể Lực tự cộng nếu trận này lên cấp.
    assert_eq!(info.max_hp, 80 + 6 * (info.character.level as u32 - 1));
    // 10 − 1 bình đã uống + 1 bình rơi.
    assert_eq!(client::bag(find(&got, s2c::BAG)).unwrap().1[0].qty, 10);
    let mobs = client::mobs(find(&got, s2c::MOBS)).unwrap();
    assert_eq!(mobs[0].state, 2, "chưa hồi sinh");
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Quái chưa hồi sinh")
    );
}

#[tokio::test]
async fn winning_a_battle_against_a_mob() {
    let addr = start_arena(Arc::new(MemoryStore::default()), 30).await;
    battle_flow(addr, "dau_si_01", "Đấu Sĩ Một").await;
}

#[tokio::test]
async fn fleeing_and_disconnecting_free_the_mob() {
    let addr = start_arena(Arc::new(MemoryStore::default()), 30).await;
    let (mut r, mut w) = arena_player(addr, "dau_si_02", "Đấu Sĩ Hai").await;
    exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;

    // Người khác không đánh được con đang bị đánh.
    let (mut r2, mut w2) = arena_player(addr, "dau_si_03", "Đấu Sĩ Ba").await;
    let got = exchange(&mut r2, &mut w2, c2s::CHALLENGE, &client::challenge(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Quái đang bị người khác đánh")
    );

    // Bỏ chạy: không thưởng, quái sẵn sàng ngay.
    let got = exchange(&mut r, &mut w, c2s::FLEE, &[]).await;
    assert_eq!(
        client::battle_end(find(&got, s2c::BATTLE_END)),
        Some((2, 0, 0, vec![]))
    );
    assert_eq!(client::mobs(find(&got, s2c::MOBS)).unwrap()[0].state, 0);

    // Người thứ hai đánh, rồi mất kết nối giữa trận: quái được thả.
    let got = exchange(&mut r2, &mut w2, c2s::CHALLENGE, &client::challenge(1)).await;
    assert!(got.iter().any(|f| f.opcode == s2c::BATTLE_START));
    drop((r2, w2));
    let mut freed = false;
    for _ in 0..50 {
        tokio::time::sleep(std::time::Duration::from_millis(20)).await;
        let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
        if got.iter().any(|f| f.opcode == s2c::BATTLE_START) {
            freed = true;
            break;
        }
    }
    assert!(freed, "quái vẫn bị giữ sau khi người đánh mất kết nối");
}

#[tokio::test]
async fn running_out_of_time_loses_the_turn() {
    let addr = start_arena(Arc::new(MemoryStore::default()), 1).await;
    let (mut r, mut w) = arena_player(addr, "dau_si_04", "Đấu Sĩ Bốn").await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    let mut board = start.board;
    // Không đi gì: sau 1 giây server báo mất lượt, rồi quái đi.
    let f = tokio::time::timeout(std::time::Duration::from_secs(3), read_frame(&mut r))
        .await
        .expect("server phải báo hết giờ")
        .unwrap();
    assert_eq!(
        (f.opcode, f.payload.as_slice()),
        (s2c::BATTLE_SKIP, &[0u8][..])
    );
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(f.opcode, s2c::BATTLE_TURN);
    let t = client::battle_turn(&f.payload).unwrap();
    assert_eq!(t.side, 1, "quái đi");
    assert!(client::replay(&mut board, &t));
}

#[tokio::test]
async fn the_battle_is_saved_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    let user = format!("bt_{tag}");
    let addr = start_arena(Arc::new(pg), 30).await;
    battle_flow(addr, &user, &format!("Đấu {tag}")).await;
    // Kết nối mới: EXP, Xu, bình máu đã lưu.
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    let (info, bag, _) = enter_with_character(&mut r, &mut w).await;
    assert!(info.character.level > 1 || info.character.exp >= 1);
    assert_eq!(bag[0].qty, 10);
    assert_eq!(
        info.max_hp,
        80 + 6 * (info.character.level as u32 - 1),
        "Áo vải vẫn đang mặc"
    );
}

#[tokio::test]
async fn shops_gear_and_points() {
    let addr = start().await;
    character_flow(addr, "tester_07", "Trần Quang Khải").await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("tester_07", "secret1"),
    )
    .await;
    enter_with_character(&mut r, &mut w).await;
    // Xong nhiệm vụ 1: cấp 2, 500 Xu, 15 bình máu, 4 điểm tiềm năng, 1 điểm kỹ năng; đứng cạnh Trưởng Làng.
    quest_flow(&mut r, &mut w).await;

    // Mở cửa hàng phải đứng gần.
    let got = exchange(&mut r, &mut w, c2s::OPEN_SHOP, &2u32.to_be_bytes()).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy lại gần Thợ Rèn để mua bán")
    );
    walk(&mut r, &mut w, 880, 400).await;
    let got = exchange(&mut r, &mut w, c2s::OPEN_SHOP, &2u32.to_be_bytes()).await;
    let (npc, name, list) = client::shop(find(&got, s2c::SHOP)).unwrap();
    assert_eq!((npc, name.as_str()), (2, "Thợ Rèn"));
    assert_eq!(
        list.iter().map(|i| (i.0, i.2)).collect::<Vec<_>>(),
        [(3, 100), (4, 100), (5, 150), (6, 500)]
    );

    // Bán 4 bình máu (5 Xu mỗi bình), rồi mua thử món Thợ Rèn không bán, món quá tiền.
    let got = exchange(&mut r, &mut w, c2s::SELL, &client::sell(2, 0, 4)).await;
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu, 520);
    assert_eq!(client::bag(find(&got, s2c::BAG)).unwrap().1[0].qty, 11);
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(2, 1, 1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Thợ Rèn không bán Bình máu nhỏ")
    );
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(2, 6, 2)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Không đủ Xu: cần 1000, có 520")
    );
    walk(&mut r, &mut w, 580, 400).await;
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(4, 1, 1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Đã mua 1 Bình máu nhỏ với 20 Xu")
    );
    assert_eq!(
        client::character_info(find(&got, s2c::CHARACTER_INFO))
            .unwrap()
            .character
            .xu,
        500
    );

    // Mặc Kiếm gỗ: Tấn công 13 → 15 (Thủy: ⌊1,3 × Nội Lực 10⌋ + 2).
    assert_eq!(info.attack, 13);
    let got = exchange(&mut r, &mut w, c2s::EQUIP, &[2]).await;
    assert_eq!(
        client::character_info(find(&got, s2c::CHARACTER_INFO))
            .unwrap()
            .attack,
        15
    );
    let got = exchange(&mut r, &mut w, c2s::UNEQUIP, &[0]).await;
    assert_eq!(client::equipment(find(&got, s2c::EQUIPMENT)), Some(vec![]));

    // Bình máu khi HP đầy (lên cấp thì hồi đầy).
    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &client::use_item(0)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("HP đã đầy")
    );

    // Điểm tiềm năng: không cộng quá số đang có; cộng 3 vào Thể Lực (Thủy cấp 2: HP 5 × 11 → 5 × 14).
    let got = exchange(&mut r, &mut w, c2s::ADD_POINTS, &client::add_points(0, 6)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Chỉ còn 4 điểm tiềm năng")
    );
    let got = exchange(&mut r, &mut w, c2s::ADD_POINTS, &client::add_points(3, 3)).await;
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(
        (
            info.character.points,
            info.character.alloc,
            info.character.skill_points,
            info.max_hp
        ),
        (1, [0, 0, 0, 3], 1, 70)
    );
}

#[tokio::test]
async fn learning_and_using_a_skill() {
    // Lợn Rừng cho 100 EXP: thắng một trận là lên cấp 2, có 1 điểm kỹ năng.
    let mut cat = arena(30);
    cat.mobs.iter_mut().find(|m| m.id == 1).unwrap().exp = Some(100);
    let addr = start_arena_with(Arc::new(MemoryStore::default()), cat).await;
    let (mut r, mut w) = arena_player(addr, "phap_su_01", "Pháp Sư Một").await; // hệ Hỏa

    let got = exchange(&mut r, &mut w, c2s::LEARN_SKILL, &client::skill_id(1000)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Cần đạt cấp 2 để học Hỏa Cầu Thuật cấp 1")
    );
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    let got = fight_to_the_end(&mut r, &mut w, start.board).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Lên cấp 2!")
    );

    let got = exchange(&mut r, &mut w, c2s::LEARN_SKILL, &client::skill_id(2000)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Xích Lôi Công không thuộc hệ của bạn")
    );
    let got = exchange(&mut r, &mut w, c2s::LEARN_SKILL, &client::skill_id(1003)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Phải học Hỏa Cầu Thuật trước")
    );
    let got = exchange(&mut r, &mut w, c2s::LEARN_SKILL, &client::skill_id(1000)).await;
    let skills = client::skills(find(&got, s2c::SKILLS)).unwrap();
    // Cây Hỏa của game gốc: 9 kỹ năng, 20 cấp, mô tả đúng chữ.
    assert_eq!(skills.len(), 9);
    let k = &skills[0];
    assert_eq!(
        (
            k.id,
            k.name.as_str(),
            k.level,
            k.max_level,
            k.mp,
            k.damage,
            k.usable
        ),
        (1000, "Hỏa Cầu Thuật", 1, 20, 25, 11, true)
    );
    assert_eq!(
        k.text,
        "Tấn công và gây 11 sát thương cho đối phương, đồng thời phá hủy từ 1 đến 2 vùng 2x2 các quân cờ."
    );
    assert_eq!((k.next_level, k.next_points), (7, 1));
    assert!(k.next_text.starts_with("Tấn công và gây 19 sát thương"));
    let k = &skills[1];
    assert_eq!(
        (k.id, k.requires, k.level, k.next_level, k.next_points, k.mp),
        (1001, 1000, 0, 10, 2, 50)
    );
    assert_eq!(
        k.text,
        "Biến từ 5 đến 7 quân cờ thành kiếm lửa, và có 51% cơ hội đi tiếp 1 lượt."
    );
    assert!(
        !skills[2].usable,
        "Đại Lực Công (tăng tấn công) chưa dùng được trong trận"
    );
    assert_eq!(
        client::character_info(find(&got, s2c::CHARACTER_INFO))
            .unwrap()
            .character
            .skill_points,
        0
    );

    // Đánh con Lợn Rừng thứ hai (spawn 2, ở 1100). Vào trận nội lực là 0: kỹ năng chưa dùng được.
    walk(&mut r, &mut w, 1080, 400).await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(2)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    let mut board = start.board;
    assert_eq!(start.player.mp, 0);
    let got = exchange(&mut r, &mut w, c2s::BATTLE_SKILL, &client::skill_id(1003)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Chưa học Liệt Hỏa Chi Kiếm")
    );
    let got = exchange(&mut r, &mut w, c2s::BATTLE_SKILL, &client::skill_id(1000)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Không đủ nội lực: cần 25, có 0")
    );
    // Uống bình nội lực (+25, mất lượt, quái đi), rồi Hỏa Cầu Thuật: phá 1–2 vùng 2×2, đánh W × (3 + kiếm) + 11 ≥
    // đòn 3 kiếm (Tấn công 20 đánh P.Thủ 4: 20) + 11, Lợn Rừng chỉ còn 20 HP nên hết trận.
    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &client::use_item(1)).await;
    let (_, item, _, _, mp, me) = client::battle_item(find(&got, s2c::BATTLE_ITEM)).unwrap();
    assert_eq!((item, mp, me.mp), (2, 25, 25));
    replay_all(&mut board, &got);
    let got = exchange(&mut r, &mut w, c2s::BATTLE_SKILL, &client::skill_id(1000)).await;
    let c = client::battle_cast(find(&got, s2c::BATTLE_CAST)).unwrap();
    assert_eq!(
        (
            c.side,
            c.name.as_str(),
            c.level,
            c.mp,
            c.mode,
            c.damage,
            c.foe.hp,
            c.next
        ),
        (0, "Hỏa Cầu Thuật", 1, 25, 1, 20, 0, 255)
    );
    assert!([4, 6, 7, 8].contains(&c.cells.len()), "{:?}", c.cells);
    assert_eq!(
        c.player.mp, c.mana,
        "nội lực còn lại là phần âm dương bị phá"
    );
    replay_all(&mut board, &got);
    assert_eq!(
        client::battle_end(find(&got, s2c::BATTLE_END)).unwrap().0,
        1
    );
}
