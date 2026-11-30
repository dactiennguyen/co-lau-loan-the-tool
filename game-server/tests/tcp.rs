//! Chạy server thật trên một cổng ngẫu nhiên của 127.0.0.1 và nói chuyện qua TCP.

use std::sync::Arc;

use game_server::match3::{self, Board};
use game_server::pg::PgStore;
use game_server::protocol::{c2s, s2c, write_frame as raw_write, Frame, Reader};
use game_server::rules::{Date, RegisterForm};
use game_server::server::client::{self, read_frame, write_frame};
use game_server::server::{serve, PlayerInfo, Presence, Shared, MAX_LOGIN_FAILS};
use game_server::store::{MemoryStore, Player, Store, Update};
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
    .with_walk_speed(walk_speed)
    .with_catalog(Catalog::sample());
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

/// Gói server tự gửi vì người khác (vào, ra, đi lại, đổi cấp/trận, chat): không phải trả lời thao tác của mình.
fn from_others(opcode: u16) -> bool {
    matches!(
        opcode,
        s2c::PLAYER_ENTER | s2c::PLAYER_LEAVE | s2c::PLAYER_MOVE | s2c::PLAYER_UPDATE | s2c::CHAT
    )
}

/// Gửi gói rồi Ping, đọc mọi gói server trả tới khi gặp Pong: biết chắc đã nhận đủ các gói của thao tác đó. Bỏ
/// các gói vì người khác (`from_others`); cần cả chúng thì dùng `exchange_all`.
async fn exchange(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    opcode: u16,
    body: &[u8],
) -> Vec<Frame> {
    let mut got = exchange_all(r, w, opcode, body).await;
    got.retain(|f| !from_others(f.opcode));
    got
}

async fn exchange_all(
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

/// Món ở ô `slot` theo gói túi trong `frames`: cả túi (Bag) hay chỉ các ô đổi (BagSlots, ô phải có trong gói).
fn bag_at(frames: &[Frame], slot: u8) -> Option<client::BagRow> {
    if let Some(f) = frames.iter().find(|f| f.opcode == s2c::BAG) {
        let (_, rows) = client::bag(&f.payload).unwrap();
        return rows.into_iter().find(|b| b.slot == slot);
    }
    client::bag_slots(find(frames, s2c::BAG_SLOTS))
        .unwrap()
        .into_iter()
        .find(|(s, _)| *s == slot)
        .unwrap_or_else(|| panic!("BagSlots không có ô {slot}"))
        .1
}

/// Đi tới `(x, y)`; server nhận thì không trả gói nào.
async fn walk(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, x: u16, y: u16) {
    let got = exchange(r, w, c2s::MOVE, &client::move_to(x, y)).await;
    assert!(got.is_empty(), "Move bị từ chối: {:?}", opcodes(&got));
}

/// Đọc các gói server gửi khi vào game có nhân vật: EnterResult, CharacterInfo, Map, Mobs, Players, Bag,
/// Equipment, Skills, Quests, Effects, Durability.
async fn enter_with_character(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
) -> (client::Info, Vec<client::BagRow>, Vec<client::QuestRow>) {
    let (info, bag, quests, _) = enter_seeing(r, w).await;
    (info, bag, quests)
}

/// Như `enter_with_character`, trả thêm những người chơi khác cùng bản đồ (gói Players).
async fn enter_seeing(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
) -> (
    client::Info,
    Vec<client::BagRow>,
    Vec<client::QuestRow>,
    Vec<PlayerInfo>,
) {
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
    assert_eq!(f.opcode, s2c::PLAYERS);
    let players = client::players(&f.payload).unwrap();
    let mut f = read_frame(r).await.unwrap();
    // Bản đồ có đồ rơi trên đất thì có GroundList ngay sau Players.
    if f.opcode == s2c::GROUND_LIST {
        f = read_frame(r).await.unwrap();
    }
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
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::EFFECTS);
    client::effects(&f.payload).unwrap();
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::DURABILITY);
    client::durability(&f.payload).unwrap();
    (info, rows, quests, players)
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
    let pg = Arc::new(PgStore::connect(&url).await.unwrap());
    // Tên riêng cho mỗi lần chạy để chạy lại nhiều lần trên cùng database.
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    let user = format!("pg_{tag}");
    let name = format!("Thử {tag}");
    let addr = start_with(pg.clone()).await;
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

    // Đăng nhập lần hai đẩy lần một ra. Lần một vừa đi về cạnh Trưởng Làng mà chưa lưu: vị trí đó được lưu trước
    // khi lần hai đọc nhân vật.
    walk(&mut r, &mut w, 880, 400).await;
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(2)).await;
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(2)).await; // đưa 5 bình máu
    walk(&mut r, &mut w, 290, 400).await;
    let (mut r2, mut w2) = connect(addr).await;
    call(&mut r2, &mut w2, c2s::HELLO, &client::hello()).await;
    call(
        &mut r2,
        &mut w2,
        c2s::LOGIN,
        &client::login(&user, "secret1"),
    )
    .await;
    let (info, _, _) = enter_with_character(&mut r2, &mut w2).await;
    assert_eq!((info.character.x, info.character.y), (290, 400));
    let f = wait_for(&mut r, s2c::KICKED).await;
    assert_eq!(
        client::kicked(&f.payload).as_deref(),
        Some("Nhân vật đã vào game ở nơi khác")
    );
    assert!(read_frame(&mut r).await.is_err());
    let got = exchange(&mut r2, &mut w2, c2s::TALK_NPC, &client::talk(1)).await;
    assert!(got.iter().any(|f| f.opcode == s2c::QUEST_DONE));

    // Hai thao tác cùng lúc trên một nhân vật: khoá dòng nhân vật (`SELECT … FOR UPDATE`) giữ cho không mất cái nào.
    let me = pg.character(&user).await.unwrap().unwrap();
    let add = |n: u64| -> Update<'static> { Box::new(move |p: &mut Player| p.character.xu += n) };
    let (a, b) = tokio::join!(
        pg.update_player(me.id, add(7)),
        pg.update_player(me.id, add(11))
    );
    a.unwrap();
    b.unwrap();
    assert_eq!(pg.character(&user).await.unwrap().unwrap().xu, me.xu + 18);

    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    let (info, _, quests) = enter_with_character(&mut r, &mut w).await;
    assert_eq!((info.character.level, info.character.xu), (3, 1318));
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
            s2c::BAG_SLOTS,
            s2c::QUESTS,
            s2c::DURABILITY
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
    assert_eq!(bag_at(&got, 0).unwrap().qty, 15);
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
        [
            s2c::MAP,
            s2c::MOBS,
            s2c::PLAYERS,
            s2c::CHARACTER_INFO,
            s2c::QUESTS
        ]
    );
    assert_eq!(client::players(find(&got, s2c::PLAYERS)), Some(vec![]));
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
    let mut cat = Catalog::sample();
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
    assert_eq!(bag_at(&got, 0).unwrap().qty, 9);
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
    let mobs = client::mobs(find(&got, s2c::MOBS)).unwrap();
    // Bình rơi xuống đất chỗ mình đứng, không vào túi; nhặt lên thì vào ô mới, đã khoá (10 − 1 bình đã uống ở ô 0).
    assert!(got.iter().all(|f| f.opcode != s2c::BAG_SLOTS));
    let (map, rows) = client::ground_items(find(&got, s2c::GROUND_ADD)).unwrap();
    assert_eq!(
        (map, rows.len(), rows[0].item_id, rows[0].x, rows[0].y),
        (2, 1, 1, 780, 400)
    );
    let picked = exchange(&mut r, &mut w, c2s::PICK_UP, &client::pick_up(rows[0].id)).await;
    assert_eq!(
        client::notice(find(&picked, s2c::NOTICE)).as_deref(),
        Some("Bạn vừa nhận được Bình máu nhỏ")
    );
    let slots = client::bag_slots(find(&picked, s2c::BAG_SLOTS)).unwrap();
    let (slot, row) = &slots[0];
    assert!(slots.len() == 1 && *slot > 0, "ô 0 (chưa khoá) không đổi");
    let row = row.as_ref().unwrap();
    assert_eq!((row.item_id, row.qty, row.locked), (1, 1, true));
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
    // Kết nối mới: EXP, Xu, bình máu (9 bình cũ, 1 bình nhặt từ đất, đã khoá) đã lưu.
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    let (info, bag, _) = enter_with_character(&mut r, &mut w).await;
    assert!(info.character.level > 1 || info.character.exp >= 1);
    assert_eq!((bag[0].qty, bag[0].locked), (9, false));
    let picked = bag.iter().find(|b| b.item_id == 1 && b.locked).unwrap();
    assert_eq!(picked.qty, 1);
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
    let list = client::shop(find(&got, s2c::SHOP)).unwrap();
    assert_eq!((list.npc, list.name.as_str()), (2, "Thợ Rèn"));
    // NPC của bộ mẫu (`shop = [...]`): một cửa hàng bán bằng Xu (loại tiền 0), ô là mã vật phẩm.
    assert_eq!(list.shops.len(), 1);
    let shop = list.shops[0].id;
    assert_eq!(
        list.shops[0]
            .rows
            .iter()
            .map(|i| (i.slot, i.item, i.currency, i.price, i.sell))
            .collect::<Vec<_>>(),
        [
            (3, 3, 0, 100, 25),
            (4, 4, 0, 100, 25),
            (5, 5, 0, 150, 40),
            (6, 6, 0, 500, 120)
        ]
    );

    // Bán 4 bình máu (5 Xu mỗi bình), rồi mua thử món Thợ Rèn không bán, món quá tiền.
    let got = exchange(&mut r, &mut w, c2s::SELL, &client::sell(2, 0, 4)).await;
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu, 520);
    assert_eq!(bag_at(&got, 0).unwrap().qty, 11);
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(2, shop, 1, 1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Cửa hàng không có món này")
    );
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(2, shop, 6, 2)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Số lượng không chính xác!"),
        "trang bị mua từng cái"
    );
    walk(&mut r, &mut w, 580, 400).await;
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(4, shop, 1, 30)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Không đủ Xu để thực hiện"),
        "30 bình × 20 Xu"
    );
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(4, shop, 1, 1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Bạn vừa mua thành công! 1 Bình máu nhỏ")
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
        skills[2].usable,
        "Đại Lực Công (tăng tấn công) dùng được trong trận"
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

/// Bước tỷ thí: nói chuyện với NPC thì server mở trận với quái của NPC (BattleStart mã spawn 0, không có trên bản
/// đồ); thắng là xong bước, nhiệm vụ sang bước sau.
#[tokio::test]
async fn a_duel_step_fights_the_npcs_own_mob() {
    use game_server::world::{QuestDef, Requires, Reward, Step};
    let mut cat = arena(30);
    cat.quests = vec![QuestDef {
        id: 50,
        name: "Kiếm Thử".into(),
        description: String::new(),
        giver: 3,
        requires: Requires::default(),
        steps: vec![
            Step::Duel {
                npc: 3,
                mob: 1,
                text: "Tỷ thí với Người Đốn Củi".into(),
                say: Some("Khá lắm!".into()),
            },
            Step::Talk {
                npc: 3,
                text: "Báo cáo với Người Đốn Củi".into(),
                say: None,
            },
        ],
        reward: Reward::default(),
    }];
    let addr = start_arena_with(Arc::new(MemoryStore::default()), cat).await;
    let (mut r, mut w) = arena_player(addr, "vo_si_01", "Võ Sĩ Một").await;
    // Người Đốn Củi ở (500, 400) của đấu trường.
    walk(&mut r, &mut w, 520, 400).await;
    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(3)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert_eq!((start.spawn, start.name.as_str()), (0, "Lợn Rừng"));
    let got = fight_to_the_end(&mut r, &mut w, start.board).await;
    assert_eq!(
        client::battle_end(find(&got, s2c::BATTLE_END)).unwrap().0,
        1
    );
    let quests = client::quests(find(&got, s2c::QUESTS)).unwrap();
    assert_eq!(
        (quests[0].id, quests[0].step),
        (50, 1),
        "thắng thì sang bước báo cáo"
    );
    // Đánh xong không có quái nào bị giữ trên bản đồ.
    let mobs = client::mobs(find(&got, s2c::MOBS)).unwrap();
    assert!(mobs.iter().all(|m| m.state == 0));
}

/// Đọc tới khi gặp gói `opcode` (bỏ các gói khác), tối đa 5 giây.
async fn wait_for(r: &mut OwnedReadHalf, opcode: u16) -> Frame {
    let read = async {
        loop {
            let f = read_frame(r).await.unwrap();
            if f.opcode == opcode {
                return f;
            }
        }
    };
    tokio::time::timeout(std::time::Duration::from_secs(5), read)
        .await
        .unwrap_or_else(|_| panic!("không nhận được gói {opcode}"))
}

/// Thế giới mẫu, cổng không cần cấp (nhân vật mới qua được Rừng Tre). Trả cả `Presence` để gửi tin của server.
async fn start_multi() -> (std::net::SocketAddr, Arc<Presence>) {
    let mut cat = Catalog::sample();
    for p in cat.portals.iter_mut() {
        p.min_level = 1;
    }
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let shared = Shared::with_today(Arc::new(MemoryStore::default()), || Date {
        year: 2026,
        month: 11,
        day: 29,
    })
    .with_walk_speed(u32::MAX)
    .with_catalog(cat)
    .with_seed(7);
    let presence = shared.presence.clone();
    tokio::spawn(serve(listener, shared));
    (addr, presence)
}

/// Đăng ký, tạo nhân vật, vào game. Trả kết nối, nhân vật, và những người đang ở bản đồ lúc vào.
async fn new_player(
    addr: std::net::SocketAddr,
    user: &str,
    name: &str,
) -> (OwnedReadHalf, OwnedWriteHalf, client::Info, Vec<PlayerInfo>) {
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
        &client::create(name, [1, 2, 3, 4, 5, 2]),
    )
    .await;
    let (info, _, _, players) = enter_seeing(&mut r, &mut w).await;
    (r, w, info, players)
}

/// Vào game lại (đăng nhập ở kết nối mới) với tài khoản đã có nhân vật.
async fn login_and_enter(
    addr: std::net::SocketAddr,
    user: &str,
) -> (OwnedReadHalf, OwnedWriteHalf, client::Info, Vec<PlayerInfo>) {
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(user, "secret1")).await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    let (info, _, _, players) = enter_seeing(&mut r, &mut w).await;
    (r, w, info, players)
}

/// Người khác thấy mình như thế này (mã nhân vật lấy từ gói Players/PlayerEnter của người khác).
fn seen_as(id: i64, info: &client::Info, x: u16, y: u16, battle: bool) -> PlayerInfo {
    let c = &info.character;
    PlayerInfo {
        id,
        name: c.name.clone(),
        level: c.level,
        element: c.element,
        appearance: c.appearance,
        map: 0,
        x,
        y,
        battle,
        state: 0,
        facing: 1,
    }
}

#[tokio::test]
async fn players_see_each_other_walk_fight_and_leave() {
    let (addr, presence) = start_multi().await;
    let (mut ra, mut wa, a, seen) = new_player(addr, "nhieu_01", "Người Chơi An").await;
    assert!(seen.is_empty(), "bản đồ chưa có ai");
    let (mut rb, mut wb, b, seen) = new_player(addr, "nhieu_02", "Người Chơi Bình").await;

    // B vào thấy A; A thấy B tới (đủ tên, cấp, hệ, ngoại hình, chỗ đứng).
    assert_eq!(seen.len(), 1);
    let a_id = seen[0].id;
    assert_eq!(seen[0], seen_as(a_id, &a, 200, 400, false));
    let f = wait_for(&mut ra, s2c::PLAYER_ENTER).await;
    let b_seen = client::player_enter(&f.payload).unwrap();
    let b_id = b_seen.id;
    assert_ne!(a_id, b_id);
    assert_eq!(b_seen, seen_as(b_id, &b, 200, 400, false));
    assert_eq!(b_seen.appearance, [1, 2, 3, 4, 5, 2]);
    assert_eq!(presence.on_map(1).len(), 2);

    // B đi: A thấy B đi. Đi liền nhiều bước thì gói di chuyển gộp lại, bước cuối luôn tới.
    walk(&mut rb, &mut wb, 260, 400).await;
    let f = wait_for(&mut ra, s2c::PLAYER_MOVE).await;
    assert_eq!(client::player_move(&f.payload), Some((b_id, 260, 400)));
    for x in [270, 280, 290, 300] {
        walk(&mut rb, &mut wb, x, 400).await;
    }
    let mut moves = 0;
    loop {
        let f = wait_for(&mut ra, s2c::PLAYER_MOVE).await;
        moves += 1;
        if client::player_move(&f.payload) == Some((b_id, 300, 400)) {
            break;
        }
    }
    assert!(moves <= 4, "{moves} gói cho 4 bước");

    // B qua cổng sang Rừng Tre: biến mất khỏi Làng Khởi Đầu. Rừng Tre chưa có ai.
    walk(&mut rb, &mut wb, 1560, 400).await;
    let got = exchange(&mut rb, &mut wb, c2s::USE_PORTAL, &client::portal(1)).await;
    assert_eq!(client::players(find(&got, s2c::PLAYERS)), Some(vec![]));
    let f = wait_for(&mut ra, s2c::PLAYER_LEAVE).await;
    assert_eq!(client::player_leave(&f.payload), Some(b_id));

    // A theo sang: thấy B ở chỗ cổng đến; B thấy A tới.
    walk(&mut ra, &mut wa, 1560, 400).await;
    let got = exchange(&mut ra, &mut wa, c2s::USE_PORTAL, &client::portal(1)).await;
    assert_eq!(
        client::players(find(&got, s2c::PLAYERS)),
        Some(vec![seen_as(b_id, &b, 96, 400, false)])
    );
    let f = wait_for(&mut rb, s2c::PLAYER_ENTER).await;
    assert_eq!(
        client::player_enter(&f.payload),
        Some(seen_as(a_id, &a, 96, 400, false))
    );

    // B đánh Lợn Rừng (spawn 1, ở 800, 400): A thấy B vào trận; B bỏ chạy: A thấy B ra trận.
    walk(&mut rb, &mut wb, 790, 400).await;
    let got = exchange(&mut rb, &mut wb, c2s::CHALLENGE, &client::challenge(1)).await;
    assert!(got.iter().any(|f| f.opcode == s2c::BATTLE_START));
    let f = wait_for(&mut ra, s2c::PLAYER_UPDATE).await;
    assert_eq!(client::player_update(&f.payload), Some((b_id, 1, true)));
    exchange(&mut rb, &mut wb, c2s::FLEE, &[]).await;
    let f = wait_for(&mut ra, s2c::PLAYER_UPDATE).await;
    assert_eq!(client::player_update(&f.payload), Some((b_id, 1, false)));

    // B thoát: A thấy B rời đi.
    drop((rb, wb));
    let f = wait_for(&mut ra, s2c::PLAYER_LEAVE).await;
    assert_eq!(client::player_leave(&f.payload), Some(b_id));
    assert_eq!(presence.online(), 1);
}

#[tokio::test]
async fn chat_reaches_the_right_people() {
    let (addr, presence) = start_multi().await;
    let (mut ra, mut wa, _, _) = new_player(addr, "tro_chuyen_1", "Người Nói").await;
    let (mut rb, _wb, _, seen) = new_player(addr, "tro_chuyen_2", "Người Nghe").await;
    let a_id = seen[0].id;
    let (mut rc, mut wc, _, _) = new_player(addr, "tro_chuyen_3", "Người Xa").await;
    // C sang Rừng Tre.
    walk(&mut rc, &mut wc, 1560, 400).await;
    exchange(&mut rc, &mut wc, c2s::USE_PORTAL, &client::portal(1)).await;

    // Chat bản đồ: khoảng trắng thừa bị bỏ; A (người gửi) và B nhận, C ở bản đồ khác thì không.
    let got = exchange_all(
        &mut ra,
        &mut wa,
        c2s::CHAT,
        &client::chat(0, "  xin \n  chào\t mọi người  "),
    )
    .await;
    let want = (
        0,
        a_id,
        "Người Nói".to_string(),
        "xin chào mọi người".to_string(),
    );
    assert_eq!(
        client::chat_message(find(&got, s2c::CHAT)),
        Some(want.clone())
    );
    let f = wait_for(&mut rb, s2c::CHAT).await;
    assert_eq!(client::chat_message(&f.payload), Some(want));

    // Chat thế giới: cả C nhận. Gói chat đầu tiên C nhận là tin này (tin bản đồ ở trên không tới C).
    let got = exchange_all(
        &mut ra,
        &mut wa,
        c2s::CHAT,
        &client::chat(1, "Ai đi Rừng Tre?"),
    )
    .await;
    let want = (
        1,
        a_id,
        "Người Nói".to_string(),
        "Ai đi Rừng Tre?".to_string(),
    );
    assert_eq!(
        client::chat_message(find(&got, s2c::CHAT)),
        Some(want.clone())
    );
    for r in [&mut rb, &mut rc] {
        let f = wait_for(r, s2c::CHAT).await;
        assert_eq!(client::chat_message(&f.payload), Some(want.clone()));
    }

    // Chat thế giới quá nhanh, tin trống, tin dài quá: chỉ bị báo, không ai nhận.
    for (channel, text, why) in [
        (1, "lần nữa".to_string(), "Bạn chat quá nhanh"),
        (0, " \n\t ".to_string(), "Chưa nhập nội dung chat."),
        (0, "a".repeat(121), "Tin nhắn dài quá, tối đa 120 ký tự"),
    ] {
        let got = exchange_all(&mut ra, &mut wa, c2s::CHAT, &client::chat(channel, &text)).await;
        assert_eq!(opcodes(&got), [s2c::NOTICE]);
        assert_eq!(client::notice(&got[0].payload).as_deref(), Some(why));
    }
    // Chat bản đồ: liền 3 tin được (tin đầu đã dùng một lượt), tin thứ tư thì quá nhanh.
    for text in ["hai", "ba"] {
        let got = exchange_all(&mut ra, &mut wa, c2s::CHAT, &client::chat(0, text)).await;
        assert_eq!(opcodes(&got), [s2c::CHAT]);
    }
    let got = exchange_all(&mut ra, &mut wa, c2s::CHAT, &client::chat(0, "bốn")).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Bạn chat quá nhanh")
    );

    // Tin của server tới mọi người đang trong game.
    assert_eq!(presence.announce("Bảo trì lúc 22 giờ"), 3);
    let want = (2, 0, String::new(), "Bảo trì lúc 22 giờ".to_string());
    for r in [&mut ra, &mut rb, &mut rc] {
        // B còn hai tin bản đồ "hai", "ba" của A chưa đọc: bỏ qua tới tin của server.
        let got = loop {
            let f = wait_for(r, s2c::CHAT).await;
            let m = client::chat_message(&f.payload).unwrap();
            if m.0 == 2 {
                break m;
            }
        };
        assert_eq!(got, want);
    }

    // Kênh lạ là sai giao thức: đóng kết nối.
    let f = call(&mut rc, &mut wc, c2s::CHAT, &client::chat(9, "x")).await;
    assert_eq!(f.opcode, s2c::ERROR);
    assert!(read_frame(&mut rc).await.is_err());
}

#[tokio::test]
async fn entering_again_kicks_the_first_connection() {
    let (addr, presence) = start_multi().await;
    let (mut r1, mut w1, _, _) = new_player(addr, "hai_may_01", "Người Hai Máy").await;
    let (mut ro, _wo, _, seen) = new_player(addr, "nguoi_xem_1", "Người Đứng Xem").await;
    let id = seen[0].id;
    // Máy một đi tới (300, 400): chưa lưu vào database.
    walk(&mut r1, &mut w1, 300, 400).await;
    wait_for(&mut ro, s2c::PLAYER_MOVE).await;

    // Máy hai vào game cùng nhân vật: máy một nhận Kicked rồi bị đóng; máy hai vào ở chỗ máy một vừa đứng.
    let (mut r2, mut w2, info, seen) = login_and_enter(addr, "hai_may_01").await;
    assert_eq!((info.character.x, info.character.y), (300, 400));
    assert_eq!(seen.len(), 1, "máy hai thấy người đứng xem");
    let f = wait_for(&mut r1, s2c::KICKED).await;
    assert_eq!(
        client::kicked(&f.payload).as_deref(),
        Some("Nhân vật đã vào game ở nơi khác")
    );
    assert!(read_frame(&mut r1).await.is_err(), "máy một bị đóng");

    // Người đứng xem thấy nhân vật rời đi rồi vào lại, vẫn một người.
    let f = wait_for(&mut ro, s2c::PLAYER_LEAVE).await;
    assert_eq!(client::player_leave(&f.payload), Some(id));
    let f = wait_for(&mut ro, s2c::PLAYER_ENTER).await;
    assert_eq!(
        client::player_enter(&f.payload).map(|p| (p.id, p.x)),
        Some((id, 300))
    );
    assert_eq!(presence.online(), 2);

    // Máy hai chơi tiếp bình thường; người xem vẫn thấy.
    walk(&mut r2, &mut w2, 320, 400).await;
    let f = wait_for(&mut ro, s2c::PLAYER_MOVE).await;
    assert_eq!(client::player_move(&f.payload), Some((id, 320, 400)));

    // Bị đẩy ra giữa trận: trận tính là bỏ chạy, quái được thả cho máy mới đánh.
    walk(&mut r2, &mut w2, 1560, 400).await;
    exchange(&mut r2, &mut w2, c2s::USE_PORTAL, &client::portal(1)).await;
    walk(&mut r2, &mut w2, 790, 400).await;
    let got = exchange(&mut r2, &mut w2, c2s::CHALLENGE, &client::challenge(1)).await;
    assert!(got.iter().any(|f| f.opcode == s2c::BATTLE_START));
    let (mut r3, mut w3, info, _) = login_and_enter(addr, "hai_may_01").await;
    assert_eq!((info.character.map, info.character.x), (2, 790));
    wait_for(&mut r2, s2c::KICKED).await;
    let got = exchange(&mut r3, &mut w3, c2s::CHALLENGE, &client::challenge(1)).await;
    assert!(got.iter().any(|f| f.opcode == s2c::BATTLE_START));
}

/// Vật phẩm, trang bị: x2 EXP (Tăng Kinh Nghiệm), độ bền hao sau trận, sửa bằng búa, vứt bỏ, sắp xếp túi; x2 EXP và
/// độ bền còn nguyên khi vào game lại.
#[tokio::test]
async fn exp_x2_durability_repair_drop_and_sort() {
    let mut cat = arena(30);
    cat.mobs.iter_mut().find(|m| m.id == 1).unwrap().exp = Some(100);
    // Túi khởi đầu: 0 bình máu, 1 bình nội lực, 2 kiếm gỗ, 3 áo vải, 4 Tăng Kinh Nghiệm, 5 Búa Sửa Chữa.
    cat.start_items.extend([(7, 1), (10002, 1)]);
    let addr = start_arena_with(Arc::new(MemoryStore::default()), cat).await;
    let (mut r, mut w) = arena_player(addr, "tho_ren_01", "Thợ Rèn Một").await;

    let got = exchange(&mut r, &mut w, c2s::EQUIP, &[2]).await;
    assert_eq!(
        client::durability(find(&got, s2c::DURABILITY)),
        Some(vec![(0, 0, 60, 60), (1, 3, 60, 60)]),
        "kiếm gỗ đang mặc, áo vải trong túi: đầy độ bền"
    );
    let got = exchange(&mut r, &mut w, c2s::REPAIR, &client::repair(0, 0)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Kiếm gỗ còn nguyên độ bền (60/60)")
    );

    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &client::use_item(4)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Đã dùng Tăng Kinh Nghiệm: x2 EXP còn 24 giờ 00 phút")
    );
    let fx = client::effects(find(&got, s2c::EFFECTS)).unwrap();
    assert_eq!((fx.len(), fx[0].0, fx[0].1), (1, 1, 200));
    assert!((86_390_000..=86_400_000).contains(&fx[0].2), "{fx:?}");

    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    let got = exchange(&mut r, &mut w, c2s::SORT_BAG, &[]).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Đang trong trận")
    );
    let got = fight_to_the_end(&mut r, &mut w, start.board).await;
    let (result, exp, _, _) = client::battle_end(find(&got, s2c::BATTLE_END)).unwrap();
    assert_eq!(result, 1);
    assert!(
        exp >= 200 && exp % 2 == 0,
        "x2 EXP: 2 × (100 EXP gốc + sao, giọt nước), được {exp}"
    );
    // Không dùng kỹ năng: vũ khí mất đúng 1. Áo vải trong túi không mòn.
    assert_eq!(
        client::durability(find(&got, s2c::DURABILITY)),
        Some(vec![(0, 0, 59, 60), (1, 3, 60, 60)])
    );

    let got = exchange(&mut r, &mut w, c2s::REPAIR, &client::repair(0, 0)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Đã sửa Kiếm gỗ (60/60)")
    );
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    assert!(
        slots
            .iter()
            .all(|(_, b)| b.as_ref().is_none_or(|b| b.item_id != 10002)),
        "búa đã dùng"
    );
    assert_eq!(
        client::durability(find(&got, s2c::DURABILITY)),
        Some(vec![(0, 0, 60, 60), (1, 3, 60, 60)])
    );
    let got = exchange(&mut r, &mut w, c2s::REPAIR, &client::repair(1, 3)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Áo vải còn nguyên độ bền (60/60)")
    );

    let got = exchange(&mut r, &mut w, c2s::DROP_ITEM, &client::drop_item(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Đã vứt bỏ Bình nội lực nhỏ ×10")
    );
    assert_eq!(
        client::bag_slots(find(&got, s2c::BAG_SLOTS)),
        Some(vec![(1, None)]),
        "chỉ ô 1 trống đi: còn bình máu (ô 0) và áo vải (ô 3)"
    );
    let got = exchange(&mut r, &mut w, c2s::SORT_BAG, &[]).await;
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    assert_eq!(
        slots
            .iter()
            .map(|(s, b)| (*s, b.as_ref().map(|b| b.name.as_str())))
            .collect::<Vec<_>>(),
        [(1, Some("Áo vải")), (3, None)]
    );
    assert_eq!(
        client::durability(find(&got, s2c::DURABILITY)),
        Some(vec![(0, 0, 60, 60), (1, 1, 60, 60)])
    );

    // Vào game lại: x2 EXP vẫn còn (giờ trôi theo đồng hồ, lưu trong database).
    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(client::enter_result(&f.payload), Some(true));
    let mut frames = Vec::new();
    loop {
        let f = read_frame(&mut r).await.unwrap();
        let last = f.opcode == s2c::DURABILITY;
        frames.push(f);
        if last {
            break;
        }
    }
    let fx = client::effects(find(&frames, s2c::EFFECTS)).unwrap();
    assert_eq!((fx.len(), fx[0].1), (1, 200));
    assert_eq!(
        client::durability(find(&frames, s2c::DURABILITY)),
        Some(vec![(0, 0, 60, 60), (1, 1, 60, 60)])
    );
}

/// Thế giới thật (`data/world.toml`, lưới `data/maps`): server kiểm đi lại theo lưới như vật lý của client, và người cùng
/// bản đồ thấy cả trạng thái (chạy, nhảy, rơi) và hướng nhìn.
#[tokio::test]
async fn movement_follows_the_map_grid_and_others_see_the_pose() {
    use game_server::layout::Layouts;
    use game_server::movement::{self, state};
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let shared = Shared::with_today(Arc::new(MemoryStore::default()), || Date {
        year: 2026,
        month: 11,
        day: 30,
    })
    .with_walk_speed(u32::MAX)
    .with_catalog(Catalog::builtin())
    .with_seed(7);
    tokio::spawn(serve(listener, shared));

    // Chỗ xuất hiện (1, 90, 640) lơ lửng trên nền M1: server đặt chân xuống mặt đất như client.
    let ground = movement::drop_to_ground(Layouts::builtin().get(1).unwrap(), 90, 640);
    assert_eq!(ground, 672, "nền M1 ở hàng 21");
    let (mut ra, mut wa, a, _) = new_player(addr, "di_lai_01", "Người Chạy").await;
    assert_eq!(
        (a.character.map, a.character.x, a.character.y),
        (1, 90, ground)
    );
    let (mut rb, _wb, _, seen) = new_player(addr, "di_lai_02", "Người Xem").await;
    assert_eq!(
        (seen[0].y, seen[0].state, seen[0].facing),
        (ground, state::STAND, 1)
    );

    let rejected = |got: &[Frame]| got.iter().any(|f| f.opcode == s2c::POSITION);
    let go = |x: u16, y: u16, st: u8, facing: u8| client::move_as(x, y, st, facing);

    // Chạy trên nền: được, người xem thấy tư thế chạy, quay trái.
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(70, ground, state::RUN, 0)).await;
    assert!(!rejected(&got), "{:?}", opcodes(&got));
    let a_id = seen[0].id;
    let f = wait_for(&mut rb, s2c::PLAYER_MOVE).await;
    assert_eq!(
        client::player_move_state(&f.payload),
        Some((a_id, 70, ground, state::RUN, 0))
    );

    // Đứng giữa không trung: bị trả về chỗ cũ.
    let got = exchange(
        &mut ra,
        &mut wa,
        c2s::MOVE,
        &go(70, ground - 60, state::STAND, 0),
    )
    .await;
    assert!(rejected(&got));
    // Nhảy lên 60: được; rơi xuyên qua nền xuống dưới: không.
    let got = exchange(
        &mut ra,
        &mut wa,
        c2s::MOVE,
        &go(70, ground - 60, state::JUMP, 0),
    )
    .await;
    assert!(!rejected(&got));
    let got = exchange(
        &mut ra,
        &mut wa,
        c2s::MOVE,
        &go(70, ground + 40, state::FALL, 0),
    )
    .await;
    assert!(rejected(&got), "rơi xuyên nền");
    assert_eq!(
        client::position(find(&got, s2c::POSITION)),
        Some((70, ground - 60))
    );
    // Chạm đất: được. Nhảy cao hơn lực nhảy (136 + 32 lệch): không.
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(70, ground, state::LAND, 0)).await;
    assert!(!rejected(&got));
    let got = exchange(
        &mut ra,
        &mut wa,
        c2s::MOVE,
        &go(70, ground - 180, state::JUMP, 0),
    )
    .await;
    assert!(rejected(&got), "nhảy quá cao");
    // Người xem thấy tư thế cuối cùng: chạm đất ở (70, nền).
    let last = loop {
        let f = wait_for(&mut rb, s2c::PLAYER_MOVE).await;
        let m = client::player_move_state(&f.payload).unwrap();
        if m.3 == state::LAND {
            break m;
        }
    };
    assert_eq!(last, (a_id, 70, ground, state::LAND, 0));
    // Đáy bản đồ: nền cột 37 ở hàng 22 (y 704); cột 39 không có gì bên dưới hàng 21, rơi tới đáy (y 736 = cao bản
    // đồ, client đứng ở đó). Server nhận, đổi thành 735, và đứng, chạy tiếp ở đáy được.
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(1200, 704, state::RUN, 1)).await;
    assert!(!rejected(&got), "{:?}", opcodes(&got));
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(1260, 736, state::FALL, 1)).await;
    assert!(!rejected(&got));
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(1260, 736, state::LAND, 1)).await;
    assert!(!rejected(&got), "đứng ở đáy bản đồ");
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(1270, 736, state::RUN, 1)).await;
    assert!(!rejected(&got));
    // Trạng thái lạ là sai giao thức.
    let f = call(&mut ra, &mut wa, c2s::MOVE, &go(70, ground, 4, 0)).await;
    assert_eq!(f.opcode, s2c::ERROR);
}
