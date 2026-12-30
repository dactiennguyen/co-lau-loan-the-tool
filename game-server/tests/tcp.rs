//! Chạy server thật trên một cổng ngẫu nhiên của 127.0.0.1 và nói chuyện qua TCP.

use std::sync::Arc;

use game_core::common::Date;
use game_core::data::{Catalog, Start};
use game_core::items::Look;
use game_core::match3::{self, Board};
use game_core::model::Player;
use game_core::rules::RegisterForm;
use game_protocol::{c2s, s2c, write_frame as raw_write, Frame, Reader};
use game_server::client::{self, read_frame, write_frame};
use game_server::{serve, Hp, PlayerInfo, Presence, Shared, MAX_LOGIN_FAILS};
use game_storage::PgStore;
use game_storage::{MemoryStore, Store, Update};
use tokio::io::AsyncWriteExt;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::net::{TcpListener, TcpStream};

async fn start() -> std::net::SocketAddr {
    start_with(Arc::new(MemoryStore::default())).await
}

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

/// Gửi một gói, đọc gói trả lời đầu tiên. Vé đăng nhập (LoginTicket, tới ngay trước RegisterResult / LoginResult khi mật
/// khẩu đúng: docs/rules/register-guard.md#vé-đăng-nhập-chỉ-trong-game) được bỏ qua như bản game cũ.
async fn call(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, opcode: u16, body: &[u8]) -> Frame {
    write_frame(w, opcode, body).await.unwrap();
    loop {
        let f = read_frame(r).await.unwrap();
        if f.opcode != s2c::LOGIN_TICKET {
            return f;
        }
    }
}

fn form(user: &str) -> RegisterForm {
    RegisterForm {
        username: user.into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        // Mỗi nick một Gmail (docs/rules/verify.md).
        email: format!("{}@gmail.com", user.to_lowercase().replace('_', "x")),
    }
}

#[tokio::test]
async fn hello_register_login_ping() {
    let addr = start().await;
    let (mut r, mut w) = connect(addr).await;

    let f = call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    assert_eq!(f.opcode, s2c::WELCOME);
    assert_eq!(
        Reader::new(&f.payload).u16(),
        Some(game_protocol::PROTOCOL_VERSION)
    );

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

fn from_others(opcode: u16) -> bool {
    matches!(
        opcode,
        s2c::PLAYER_ENTER
            | s2c::PLAYER_LEAVE
            | s2c::PLAYER_MOVE
            | s2c::PLAYER_UPDATE
            | s2c::PLAYER_LOOK
            | s2c::PLAYER_HP
            | s2c::CHAT
    )
}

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

/// Các gói đang chờ tới (gói người khác đẩy sang): gửi một Ping, đọc tới Pong.
async fn pushed(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<Frame> {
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

async fn walk(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, x: u16, y: u16) {
    let got = exchange(r, w, c2s::MOVE, &client::move_to(x, y)).await;
    assert!(got.is_empty(), "Move bị từ chối: {:?}", opcodes(&got));
}

async fn enter_with_character(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
) -> (client::Info, Vec<client::BagRow>, Vec<client::QuestRow>) {
    let (info, bag, quests, _, _) = enter_seeing(r, w).await;
    (info, bag, quests)
}

type QuestGoals = Vec<(u32, Vec<client::StepGoal>)>;

async fn enter_seeing(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
) -> (
    client::Info,
    Vec<client::BagRow>,
    Vec<client::QuestRow>,
    Vec<PlayerInfo>,
    QuestGoals,
) {
    let f = call(r, w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(f.opcode, s2c::ENTER_RESULT);
    assert_eq!(client::enter_result(&f.payload), Some(true));
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::CHARACTER_INFO);
    let info = client::character_info(&f.payload).unwrap();
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::SELF_ID);
    let code = client::self_id(&f.payload).unwrap();
    assert!(
        game_core::characters::id_from_code(code).is_some(),
        "ID {code}"
    );
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::STATS_HIDDEN);
    assert_eq!(client::stats_hidden(&f.payload).map(|v| v.1), Some(false));
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::MAP);
    let map = client::map(&f.payload).unwrap();
    assert_eq!(
        (map.id, map.x, map.y),
        (info.character.map, info.character.x, info.character.y)
    );
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::ZONE);
    assert_eq!(client::zones::zone(&f.payload), Some((map.id, 0, 100)));
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::MOB_BOSSES);
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::MOBS);
    client::mobs(&f.payload).unwrap();
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::PLAYERS);
    let players = client::players(&f.payload).unwrap();
    let mut f = read_frame(r).await.unwrap();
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
    // QuestGoals ngay sau Quests, cùng thứ tự nhiệm vụ và cùng số bước (Quests giữ bố cục cũ cho client cũ).
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::QUEST_GOALS);
    let goals = client::quest_goals(&f.payload).unwrap();
    assert_eq!(
        goals
            .iter()
            .map(|(id, s)| (*id, s.len()))
            .collect::<Vec<_>>(),
        quests
            .iter()
            .map(|q| (q.id, q.steps.len()))
            .collect::<Vec<_>>()
    );
    // QuestMaps ngay sau QuestGoals (bản đồ có đích của từng bước, như sqpo.h), rồi đồ thị cổng MapGraph (như s2c/1274).
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::QUEST_MAPS);
    let maps = client::quest_maps(&f.payload).unwrap();
    assert_eq!(
        maps.iter()
            .map(|(id, s)| (*id, s.len()))
            .collect::<Vec<_>>(),
        quests
            .iter()
            .map(|q| (q.id, q.steps.len()))
            .collect::<Vec<_>>()
    );
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::MAP_GRAPH);
    client::map_graph(&f.payload).unwrap();
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::EFFECTS);
    client::effects(&f.payload).unwrap();
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::DURABILITY);
    client::durability(&f.payload).unwrap();
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::GEM_RULES);
    let rules = client::read_gem_rules(&f.payload).unwrap();
    assert_eq!(
        (rules.max_level, rules.max_holes, rules.max_stars),
        (6, 6, 10)
    );
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::GEM_STARS, "% mỗi sao ngay sau GemRules");
    assert_eq!(client::read_gem_stars(&f.payload), Some(vec![1; 10]));
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::SMITH_FEATURES, "cờ Tự chọn đá sau GemStars");
    assert_eq!(client::read_smith_features(&f.payload), Some(15));
    let f = read_frame(r).await.unwrap();
    assert_eq!(
        f.opcode,
        s2c::DEVICE_CHECK,
        "mời kiểm thiết bị sau Durability"
    );
    assert_eq!(
        client::device::device_check(&f.payload),
        Some((true, game_core::device::RECHECK_SECS))
    );
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::PIN_LOCK, "trạng thái khoá đồ");
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::SECURITY, "Gmail cho mục Bảo mật");
    let f = read_frame(r).await.unwrap();
    assert_eq!(f.opcode, s2c::CLAN, "Config của Sứ quân sau Security");
    (info, rows, quests, players, goals)
}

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
    assert_eq!(opts[4].1.len(), 15);
    assert_eq!(opts[4].1[1].1, vec![0xFFD1F9FF]);

    let f = call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create("Hung", [0; 6]),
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
        &client::create(name, [1, 2, 2, 4, 5, 2]),
    )
    .await;
    assert_eq!(f.opcode, s2c::CREATE_RESULT);
    let c = client::create_result(&f.payload).unwrap().unwrap();
    assert_eq!((c.name.as_str(), c.element, c.level), (name, 4, 1));
    assert_eq!(c.appearance, [1, 2, 2, 4, 5, 2]);
    let f = call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create("TenKhacNua", [0; 6]),
    )
    .await;
    assert_eq!(
        client::create_result(&f.payload),
        Some(Err("Tài khoản đã có nhân vật".into()))
    );

    let (info, bag, quests, _, goals) = enter_seeing(&mut r, &mut w).await;
    assert_eq!(
        quests.iter().map(|q| (q.id, q.step)).collect::<Vec<_>>(),
        [(1, 0)]
    );
    assert_eq!(quests[0].steps[0], ("Nói chuyện với Trưởng Làng".into(), 1));
    // Bước nói chuyện mang mã NPC (Trưởng Làng = 1) để client vẽ dấu hỏi và tìm đường.
    assert_eq!(
        goals[0].1[0],
        client::StepGoal {
            place: Some(1),
            kind: 1,
            target: 1
        }
    );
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
    assert_eq!(c.appearance, [1, 2, 2, 4, 5, 2]);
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
    character_flow(addr, "tester_02", "LyCongUan").await;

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
        &client::create("lyconguan", [0; 6]),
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

#[tokio::test]
async fn the_same_flow_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    let user = format!("pg_{tag}");
    let name = format!("Thu{tag}");
    let addr = start_with(pg.clone()).await;
    character_flow(addr, &user, &name).await;

    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    let (info, bag, _) = enter_with_character(&mut r, &mut w).await;
    assert_eq!(info.character.name, name);
    assert_eq!(bag.len(), 4);
    quest_flow(&mut r, &mut w).await;

    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    let (info, bag, quests) = enter_with_character(&mut r, &mut w).await;
    assert_eq!((info.character.level, info.character.xu), (2, 500));
    assert_eq!((info.character.x, info.character.y), (300, 400));
    assert_eq!(bag[0].qty, 15);
    assert_eq!(
        quests.iter().map(|q| (q.id, q.step)).collect::<Vec<_>>(),
        [(2, 1)]
    );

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
    // Xu thưởng nhiệm vụ vào Xu; 18 Xu là hai lần cộng tay ở trên.
    assert_eq!((info.character.level, info.character.xu), (3, 1318));
    assert_eq!(quests[0].id, 3);
}

async fn quest_flow(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) {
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

    let got = exchange(r, w, c2s::TALK_NPC, &client::talk(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy lại gần Trưởng Làng để nói chuyện")
    );
    walk(r, w, 300, 400).await;
    let got = exchange(r, w, c2s::TALK_NPC, &client::talk(1)).await;
    assert_eq!(
        opcodes(&got),
        [
            s2c::NPC_SAY,
            s2c::QUESTS,
            s2c::QUEST_GOALS,
            s2c::QUEST_MAPS,
            s2c::MAP_GRAPH
        ]
    );
    let (npc, npc_name, text, rows) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!((npc, npc_name.as_str()), (1, "Trưởng Làng"));
    assert!(text.contains("Thợ Rèn"));
    assert_eq!(rows, [(0, "OK".to_string())], "lời nhiệm vụ: một nút OK");
    assert_eq!(client::quests(find(&got, s2c::QUESTS)).unwrap()[0].step, 1);
    // Bấm OK: server chỉ trả NpcClose để client tắt hộp chờ.
    let got = exchange(r, w, c2s::NPC_CHOOSE, &client::choose(1, 0)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_CLOSE]);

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
            s2c::QUEST_GOALS,
            s2c::QUEST_MAPS,
            s2c::MAP_GRAPH,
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
    let quests = client::quests(find(&got, s2c::QUESTS)).unwrap();
    assert_eq!(
        quests.iter().map(|q| (q.id, q.step)).collect::<Vec<_>>(),
        [(2, 1)]
    );
}

#[tokio::test]
async fn quests_by_talking_to_npcs() {
    let addr = start().await;
    character_flow(addr, "tester_04", "TranThuDo").await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("tester_04", "secret1"),
    )
    .await;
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
    character_flow(addr, "tester_05", "NgoQuyen").await;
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

    walk(&mut r, &mut w, 1560, 400).await;
    let got = exchange(&mut r, &mut w, c2s::USE_PORTAL, &client::portal(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Bạn phải đạt cấp 3 mới vào được Rừng Tre")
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
            s2c::ZONE,
            s2c::MOB_BOSSES,
            s2c::MOBS,
            s2c::PLAYERS,
            s2c::CHARACTER_INFO,
            s2c::QUESTS,
            s2c::QUEST_GOALS,
            s2c::QUEST_MAPS,
            s2c::MAP_GRAPH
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
    // Gói Map mang chỗ chân (giữa đáy ô): ô (500, 400) của world.toml thành (516, 432).
    assert_eq!(map.npcs, [(3, "Người Đốn Củi".to_string(), 516, 432)]);
    assert_eq!(map.portals, [(2, "Đường về Làng".to_string(), 48, 432)]);
    let quests = client::quests(find(&got, s2c::QUESTS)).unwrap();
    assert_eq!(
        quests.iter().map(|q| (q.id, q.step)).collect::<Vec<_>>(),
        [(3, 2)]
    );
    let got = exchange(&mut r, &mut w, c2s::USE_PORTAL, &client::portal(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy lại gần Đường ra Rừng Tre để đi qua")
    );
}

#[tokio::test]
async fn movement_is_checked_by_the_server() {
    let addr = start_at_speed(Arc::new(MemoryStore::default()), 160).await;
    character_flow(addr, "tester_06", "LeHoanThu").await;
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
    let got = exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(200, 900)).await;
    assert_eq!(
        client::position(find(&got, s2c::POSITION)),
        Some((200, 400))
    );

    // Trưởng Làng ở ô (320, 400), chân (336, 432): từ (256, 400) cách khoảng 86, trong 3 ô. Đi 56 đơn vị ở tốc độ 160
    // cần hơn 0,35 s.
    tokio::time::sleep(std::time::Duration::from_millis(500)).await;
    walk(&mut r, &mut w, 256, 400).await;
    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(1)).await;
    assert!(
        got.iter().any(|f| f.opcode == s2c::NPC_SAY),
        "{:?}",
        opcodes(&got)
    );
}

/// Nhân vật hệ Hỏa cấp 1: 60 HP, Tấn công 20; Lợn Rừng 20 HP, không gây sát thương.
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

fn seq_after(got: &[Frame], seq: u32) -> u32 {
    got.iter()
        .rev()
        .find_map(|f| client::battle_seq(f.opcode, &f.payload))
        .unwrap_or(seq)
}

async fn fight_to_the_end(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    board: Board,
) -> Vec<Frame> {
    fight_on(r, w, board, 0).await
}

async fn fight_on(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    mut board: Board,
    mut seq: u32,
) -> Vec<Frame> {
    for _ in 0..500 {
        let got = exchange(
            r,
            w,
            c2s::BATTLE_MOVE,
            &client::battle_move(&best_sword_move(&board), seq),
        )
        .await;
        replay_all(&mut board, &got);
        seq = seq_after(&got, seq);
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

async fn battle_flow(addr: std::net::SocketAddr, user: &str, name: &str) {
    let (mut r, mut w) = arena_player(addr, user, name).await;

    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(4)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy lại gần Sói Xám để thách đấu")
    );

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
    assert_eq!(start.kind, 0, "quái thường: kiểu trận 0");
    assert_eq!((start.turn_secs, start.first), (30, 0));
    assert!(start.board.is_full() && !match3::has_run(&start.board));

    let got = exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(790, 400)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Đang trong trận")
    );
    let bad = match3::Move::new(0, 0, 7, 7);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::BATTLE_MOVE,
        &client::battle_move(&bad, 0),
    )
    .await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Nước đi không hợp lệ")
    );

    let mut board = start.board;
    let got = exchange(
        &mut r,
        &mut w,
        c2s::USE_ITEM,
        &client::battle_use_item(0, 0),
    )
    .await;
    let (side, item, name, hp, mp, me, seq) =
        client::battle_item(find(&got, s2c::BATTLE_ITEM)).unwrap();
    assert_eq!(seq, 1, "gói trận đầu sau BattleStart");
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
    let seq = seq_after(&got, seq);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::USE_ITEM,
        &client::battle_use_item(0, seq),
    )
    .await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("HP đã đầy")
    );

    let got = fight_on(&mut r, &mut w, board, seq).await;
    let (result, exp, xu, items) = client::battle_end(find(&got, s2c::BATTLE_END)).unwrap();
    assert_eq!(result, 1, "thắng");
    assert!(
        exp >= 1,
        "EXP {exp} (Lợn Rừng cấp 1 cho 1 EXP gốc, cộng sao và giọt nước ăn trong trận)"
    );
    assert_eq!(items, [(1, "Bình máu nhỏ".to_string(), 1)]);
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu, xu);
    assert_eq!(info.max_hp, 80 + 6 * (info.character.level as u32 - 1));
    let mobs = client::mobs(find(&got, s2c::MOBS)).unwrap();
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
    assert_eq!(mobs[0].state, 0, "quái thường thắng xong vẫn đứng đó");
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    assert!(
        got.iter().all(|f| f.opcode != s2c::NOTICE),
        "đánh lại được ngay"
    );
}

#[tokio::test]
async fn winning_a_battle_against_a_mob() {
    let addr = start_arena(Arc::new(MemoryStore::default()), 30).await;
    battle_flow(addr, "dau_si_01", "DauSiMot").await;
}

#[tokio::test]
async fn each_player_fights_their_own_copy_of_a_small_mob() {
    let addr = start_arena(Arc::new(MemoryStore::default()), 30).await;
    let (mut r, mut w) = arena_player(addr, "dau_si_05", "DauSiNam").await;
    let (mut r2, mut w2) = arena_player(addr, "dau_si_06", "DauSiSau").await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    assert!(got.iter().any(|f| f.opcode == s2c::BATTLE_START));
    let got = exchange(&mut r2, &mut w2, c2s::CHALLENGE, &client::challenge(1)).await;
    assert!(
        got.iter().any(|f| f.opcode == s2c::BATTLE_START),
        "quái nhỏ: người khác đang đánh thì mình vẫn đánh bản riêng"
    );
    assert!(
        got.iter().all(|f| f.opcode != s2c::MOBS),
        "không báo cả khu"
    );
    let got = exchange(&mut r, &mut w, c2s::FLEE, &[]).await;
    assert_eq!(client::mobs(find(&got, s2c::MOBS)).unwrap()[0].state, 0);
    let got = exchange(&mut r2, &mut w2, c2s::FLEE, &[]).await;
    assert_eq!(
        client::battle_end(find(&got, s2c::BATTLE_END)),
        Some((2, 0, 0, vec![]))
    );
    let said = client::notice(find(&got, s2c::NOTICE)).unwrap();
    assert!(said.starts_with("Rời trận, mất "), "{said}");
}

#[tokio::test]
async fn a_big_mob_is_shared_and_fleeing_or_disconnecting_frees_it() {
    let mut cat = arena(30);
    cat.mobs.iter_mut().find(|m| m.id == 1).unwrap().boss = true;
    let addr = start_arena_with(Arc::new(MemoryStore::default()), cat).await;
    let (mut r, mut w) = arena_player(addr, "dau_si_02", "DauSiHai").await;
    let (mut r2, mut w2) = arena_player(addr, "dau_si_03", "DauSiBa").await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    assert!(
        got.iter().all(|f| f.opcode != s2c::MOBS),
        "người đánh không nhận Mobs lúc vào trận"
    );
    let f = wait_for(&mut r2, s2c::MOBS).await;
    assert_eq!(
        client::mobs(&f.payload).unwrap()[0].state,
        1,
        "cả khu thấy quái to đang bị đánh"
    );

    let got = exchange(&mut r2, &mut w2, c2s::CHALLENGE, &client::challenge(1)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Quái đang bị người khác đánh")
    );

    let got = exchange(&mut r, &mut w, c2s::FLEE, &[]).await;
    assert_eq!(
        client::battle_end(find(&got, s2c::BATTLE_END)),
        Some((2, 0, 0, vec![]))
    );
    assert_eq!(client::mobs(find(&got, s2c::MOBS)).unwrap()[0].state, 0);
    let f = wait_for(&mut r2, s2c::MOBS).await;
    assert_eq!(
        client::mobs(&f.payload).unwrap()[0].state,
        0,
        "cả khu thấy quái to được thả"
    );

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
async fn the_zone_sees_a_big_mob_die_and_respawn() {
    let mut cat = arena(30);
    cat.mobs.iter_mut().find(|m| m.id == 1).unwrap().boss = true;
    cat.spawns
        .iter_mut()
        .find(|s| s.id == 1)
        .unwrap()
        .respawn_secs = 1;
    let addr = start_arena_with(Arc::new(MemoryStore::default()), cat).await;
    let (mut r, mut w) = arena_player(addr, "dau_si_07", "DauSiBay").await;
    let (mut r2, _w2) = arena_player(addr, "dau_si_08", "DauSiTam").await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    let got = fight_on(&mut r, &mut w, start.board, 0).await;
    assert_eq!(
        client::battle_end(find(&got, s2c::BATTLE_END)).unwrap().0,
        1,
        "thắng"
    );
    let states: Vec<u8> = {
        let mut v = Vec::new();
        for _ in 0..3 {
            let f = wait_for(&mut r2, s2c::MOBS).await;
            v.push(client::mobs(&f.payload).unwrap()[0].state);
        }
        v
    };
    assert_eq!(
        states,
        vec![1, 2, 0],
        "đang bị đánh, chết, hồi sinh sau respawn_secs"
    );
}

#[tokio::test]
async fn running_out_of_time_loses_the_turn() {
    let addr = start_arena(Arc::new(MemoryStore::default()), 1).await;
    let (mut r, mut w) = arena_player(addr, "dau_si_04", "DauSiBon").await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    let mut board = start.board;
    let f = tokio::time::timeout(std::time::Duration::from_secs(3), read_frame(&mut r))
        .await
        .expect("server phải báo hết giờ")
        .unwrap();
    assert_eq!(
        (f.opcode, f.payload.as_slice()),
        (s2c::BATTLE_SKIP, &[0u8, 0, 0, 0, 1][..])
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
    battle_flow(addr, &user, &format!("Dau{tag}")).await;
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
    character_flow(addr, "tester_07", "TranQuangKhai").await;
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

    let got = exchange(&mut r, &mut w, c2s::OPEN_SHOP, &2u32.to_be_bytes()).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Hãy lại gần Thợ Rèn để mua bán")
    );
    walk(&mut r, &mut w, 880, 400).await;
    let got = exchange(&mut r, &mut w, c2s::OPEN_SHOP, &2u32.to_be_bytes()).await;
    let list = client::shop(find(&got, s2c::SHOP)).unwrap();
    assert_eq!((list.npc, list.name.as_str()), (2, "Thợ Rèn"));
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

    let got = exchange(&mut r, &mut w, c2s::SELL, &client::sell(2, 0, 4)).await;
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(
        info.character.xu, 520,
        "500 Xu thưởng nhiệm vụ cộng 20 Xu bán đồ"
    );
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
        "30 bình × 20 Xu, có 520"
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

    // Lên cấp không hồi máu (docs/rules/characters.md): HP 50/55 sau nhiệm vụ 1, bình hồi nốt 5, bình sau báo đầy.
    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &client::use_item(0)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Dùng Bình máu nhỏ: +5 HP")
    );
    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &client::use_item(0)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("HP đã đầy")
    );

    // Thủy cấp 2: HP 5 × 11 → 5 × 14.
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
    let mut cat = arena(30);
    cat.mobs.iter_mut().find(|m| m.id == 1).unwrap().exp = Some(100);
    let addr = start_arena_with(Arc::new(MemoryStore::default()), cat).await;
    let (mut r, mut w) = arena_player(addr, "phap_su_01", "PhapSuMot").await; // hệ Hỏa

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

    walk(&mut r, &mut w, 1080, 400).await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(2)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    let mut board = start.board;
    assert_eq!(start.player.mp, 0);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::BATTLE_SKILL,
        &client::battle_skill(1003, 0),
    )
    .await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Chưa học Liệt Hỏa Chi Kiếm")
    );
    let got = exchange(
        &mut r,
        &mut w,
        c2s::BATTLE_SKILL,
        &client::battle_skill(1000, 0),
    )
    .await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Không đủ nội lực: cần 25, có 0")
    );
    // Hỏa Cầu Thuật: W × (3 + kiếm) + 11 ≥ 20 + 11, Lợn Rừng chỉ còn 20 HP nên hết trận.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::USE_ITEM,
        &client::battle_use_item(1, 0),
    )
    .await;
    let (_, item, _, _, mp, me, _) = client::battle_item(find(&got, s2c::BATTLE_ITEM)).unwrap();
    assert_eq!((item, mp, me.mp), (2, 25, 25));
    replay_all(&mut board, &got);
    let seq = seq_after(&got, 0);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::BATTLE_SKILL,
        &client::battle_skill(1000, seq),
    )
    .await;
    let c = client::battle_cast(find(&got, s2c::BATTLE_CAST)).unwrap();
    assert_eq!(
        (
            c.side,
            c.name.as_str(),
            c.level,
            c.mp,
            c.mode,
            c.foe.hp,
            c.next
        ),
        (0, "Hỏa Cầu Thuật", 1, 25, 1, 0, 255)
    );
    // Số nổi là cả đòn (≥ 20 + 11), không chặn bằng 20 HP còn lại: docs/rules/battle.md#số-sát-thương-hiện.
    assert!(c.damage >= 31, "{}", c.damage);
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

#[tokio::test]
async fn a_duel_step_fights_the_npcs_own_mob() {
    use game_core::data::{QuestDef, Requires, Reward, Step};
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
                count: 1,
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
    let (mut r, mut w) = arena_player(addr, "vo_si_01", "VoSiMot").await;
    walk(&mut r, &mut w, 520, 400).await;
    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(3)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert_eq!(
        (start.spawn, start.name.as_str(), start.kind),
        (0, "Lợn Rừng", 0)
    );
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
    let mobs = client::mobs(find(&got, s2c::MOBS)).unwrap();
    assert!(mobs.iter().all(|m| m.state == 0));
}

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

async fn start_multi() -> (std::net::SocketAddr, Arc<Presence>) {
    let (addr, presence, _) = start_multi_store().await;
    (addr, presence)
}

/// Như `start_multi`, kèm store để test sửa thẳng nhân vật.
async fn start_multi_store() -> (std::net::SocketAddr, Arc<Presence>, Arc<MemoryStore>) {
    let mut cat = Catalog::sample();
    for p in cat.portals.iter_mut() {
        p.min_level = 1;
    }
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let store = Arc::new(MemoryStore::default());
    let shared = Shared::with_today(store.clone(), || Date {
        year: 2026,
        month: 11,
        day: 29,
    })
    .with_walk_speed(u32::MAX)
    .with_catalog(cat)
    .with_seed(7);
    let presence = shared.presence.clone();
    tokio::spawn(serve(listener, shared));
    (addr, presence, store)
}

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
        &client::create(name, [1, 2, 2, 4, 5, 2]),
    )
    .await;
    let (info, _, _, players, _) = enter_seeing(&mut r, &mut w).await;
    (r, w, info, players)
}

async fn login_and_enter(
    addr: std::net::SocketAddr,
    user: &str,
) -> (OwnedReadHalf, OwnedWriteHalf, client::Info, Vec<PlayerInfo>) {
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(user, "secret1")).await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    let (info, _, _, players, _) = enter_seeing(&mut r, &mut w).await;
    (r, w, info, players)
}

fn seen_as(id: i64, info: &client::Info, x: u16, y: u16, battle: bool) -> PlayerInfo {
    let c = &info.character;
    PlayerInfo {
        id,
        name: c.name.clone(),
        level: c.level,
        element: c.element,
        appearance: c.appearance,
        map: 0,
        zone: 0,
        x,
        y,
        battle,
        state: 0,
        facing: 1,
        hp: Hp {
            now: c.hp.min(info.max_hp),
            max: info.max_hp,
        },
        look: Look::NONE,
        camp: 0,
    }
}

#[tokio::test]
async fn players_see_each_other_walk_fight_and_leave() {
    let (addr, presence) = start_multi().await;
    let (mut ra, mut wa, a, seen) = new_player(addr, "nhieu_01", "NguoiChoiAn").await;
    assert!(seen.is_empty(), "bản đồ chưa có ai");
    let (mut rb, mut wb, b, seen) = new_player(addr, "nhieu_02", "NguoiChoiBinh").await;

    assert_eq!(seen.len(), 1);
    let a_id = seen[0].id;
    assert_eq!(seen[0], seen_as(a_id, &a, 200, 400, false));
    let f = wait_for(&mut ra, s2c::PLAYER_ENTER).await;
    let b_seen = client::player_enter(&f.payload).unwrap();
    let b_id = b_seen.id;
    assert_ne!(a_id, b_id);
    assert_eq!(b_seen, seen_as(b_id, &b, 200, 400, false));
    assert_eq!(b_seen.appearance, [1, 2, 2, 4, 5, 2]);
    assert_eq!(presence.on_map(1).len(), 2);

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

    walk(&mut rb, &mut wb, 1560, 400).await;
    let got = exchange(&mut rb, &mut wb, c2s::USE_PORTAL, &client::portal(1)).await;
    assert_eq!(client::players(find(&got, s2c::PLAYERS)), Some(vec![]));
    let f = wait_for(&mut ra, s2c::PLAYER_LEAVE).await;
    assert_eq!(client::player_leave(&f.payload), Some(b_id));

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

    walk(&mut rb, &mut wb, 790, 400).await;
    let got = exchange(&mut rb, &mut wb, c2s::CHALLENGE, &client::challenge(1)).await;
    assert!(got.iter().any(|f| f.opcode == s2c::BATTLE_START));
    let f = wait_for(&mut ra, s2c::PLAYER_UPDATE).await;
    assert_eq!(client::player_update(&f.payload), Some((b_id, 1, true)));
    exchange(&mut rb, &mut wb, c2s::FLEE, &[]).await;
    let f = wait_for(&mut ra, s2c::PLAYER_UPDATE).await;
    assert_eq!(client::player_update(&f.payload), Some((b_id, 1, false)));

    exchange(&mut rb, &mut wb, c2s::EQUIP, &[2]).await;
    let f = wait_for(&mut ra, s2c::PLAYER_LOOK).await;
    let (id, look) = client::player_look(&f.payload).unwrap();
    assert_eq!((id, look.weapon, look.weapon_plus), (b_id, 0, 0));
    assert!(look.weapon_element >= 0, "cầm vũ khí: hệ của vũ khí");
    exchange(&mut rb, &mut wb, c2s::UNEQUIP, &[0]).await;
    let f = wait_for(&mut ra, s2c::PLAYER_LOOK).await;
    assert_eq!(client::player_look(&f.payload), Some((b_id, Look::NONE)));

    let got = exchange(&mut rb, &mut wb, c2s::HIDE_HAT, &client::hide_hat(true)).await;
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert!(
        info.character.hide_hat,
        "CharacterInfo báo Ẩn Nón cho chính mình"
    );
    let f = wait_for(&mut ra, s2c::PLAYER_LOOK).await;
    let hidden = Look {
        hide_hat: true,
        ..Look::NONE
    };
    assert_eq!(client::player_look(&f.payload), Some((b_id, hidden)));

    drop((rb, wb));
    let f = wait_for(&mut ra, s2c::PLAYER_LEAVE).await;
    assert_eq!(client::player_leave(&f.payload), Some(b_id));
    assert_eq!(presence.online(), 1);
}

#[tokio::test]
async fn players_see_each_others_hp_and_when_it_changes() {
    let (addr, _presence, store) = start_multi_store().await;
    let (mut ra, mut wa, a, _) = new_player(addr, "mau_nguoi_1", "NguoiMauA").await;
    let (mut rb, mut wb, _, seen) = new_player(addr, "mau_nguoi_2", "NguoiMauB").await;
    let a_id = seen[0].id;
    let max = a.max_hp;
    assert!(max > 20);
    assert_eq!(
        seen[0].hp,
        Hp {
            now: a.character.hp.min(max),
            max
        },
        "vào bản đồ thấy máu của người đã ở đó"
    );
    assert!(seen[0].hp.now > 0);

    // A còn 7 HP (sửa thẳng database như sau một trận thua): thao tác kế của A (Ẩn Nón) báo máu mới cho B.
    store
        .update_player(a_id, Box::new(|p| p.character.hp = 7))
        .await
        .unwrap();
    exchange(&mut ra, &mut wa, c2s::HIDE_HAT, &client::hide_hat(true)).await;
    let hps = |got: &[Frame]| -> Vec<_> {
        got.iter()
            .filter(|f| f.opcode == s2c::PLAYER_HP)
            .map(|f| client::player_hp(&f.payload))
            .collect()
    };
    let got = pushed(&mut rb, &mut wb).await;
    assert_eq!(hps(&got), [Some((a_id, Hp { now: 7, max }))]);

    // Uống Bình máu nhỏ ngoài trận: B nhận PlayerHp một lần, đúng số của CharacterInfo của A.
    let got = exchange(&mut ra, &mut wa, c2s::USE_ITEM, &client::use_item(0)).await;
    let healed = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    let now = healed.character.hp;
    assert!(now > 7 && now <= max, "{now}/{max}");
    assert_eq!(healed.max_hp, max);
    let got = pushed(&mut rb, &mut wb).await;
    assert_eq!(hps(&got), [Some((a_id, Hp { now, max }))]);

    // Thao tác không đổi máu: không gửi lại.
    exchange(&mut ra, &mut wa, c2s::HIDE_HAT, &client::hide_hat(false)).await;
    let got = pushed(&mut rb, &mut wb).await;
    assert!(got.iter().any(|f| f.opcode == s2c::PLAYER_LOOK));
    assert!(
        !got.iter().any(|f| f.opcode == s2c::PLAYER_HP),
        "máu không đổi: {:?}",
        opcodes(&got)
    );

    // Người tới sau thấy máu mới trong Players.
    let (_rc, _wc, _, seen) = new_player(addr, "mau_nguoi_3", "NguoiMauC").await;
    let a_seen = seen.iter().find(|o| o.id == a_id).unwrap();
    assert_eq!(a_seen.hp, Hp { now, max });
}

#[tokio::test]
async fn chat_reaches_the_right_people() {
    let (addr, presence) = start_multi().await;
    let (mut ra, mut wa, _, _) = new_player(addr, "tro_chuyen_1", "NguoiNoi").await;
    let (mut rb, _wb, _, seen) = new_player(addr, "tro_chuyen_2", "NguoiNghe").await;
    let a_id = seen[0].id;
    let (mut rc, mut wc, _, _) = new_player(addr, "tro_chuyen_3", "NguoiXa").await;
    walk(&mut rc, &mut wc, 1560, 400).await;
    exchange(&mut rc, &mut wc, c2s::USE_PORTAL, &client::portal(1)).await;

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
        "NguoiNoi".to_string(),
        "xin chào mọi người".to_string(),
    );
    assert_eq!(
        client::chat_message(find(&got, s2c::CHAT)),
        Some(want.clone())
    );
    let f = wait_for(&mut rb, s2c::CHAT).await;
    assert_eq!(client::chat_message(&f.payload), Some(want));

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
        "NguoiNoi".to_string(),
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

    for (channel, text, why) in [
        (1, "lần nữa".to_string(), "Bạn chat quá nhanh"),
        (0, " \n\t ".to_string(), "Chưa nhập nội dung chat."),
        (0, "a".repeat(121), "Tin nhắn dài quá, tối đa 120 ký tự"),
    ] {
        let got = exchange_all(&mut ra, &mut wa, c2s::CHAT, &client::chat(channel, &text)).await;
        assert_eq!(opcodes(&got), [s2c::NOTICE]);
        assert_eq!(client::notice(&got[0].payload).as_deref(), Some(why));
    }
    for text in ["hai", "ba"] {
        let got = exchange_all(&mut ra, &mut wa, c2s::CHAT, &client::chat(0, text)).await;
        assert_eq!(opcodes(&got), [s2c::CHAT]);
    }
    let got = exchange_all(&mut ra, &mut wa, c2s::CHAT, &client::chat(0, "bốn")).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Bạn chat quá nhanh")
    );

    assert_eq!(presence.announce("Bảo trì lúc 22 giờ"), 3);
    let want = (2, 0, String::new(), "Bảo trì lúc 22 giờ".to_string());
    for r in [&mut ra, &mut rb, &mut rc] {
        let got = loop {
            let f = wait_for(r, s2c::CHAT).await;
            let m = client::chat_message(&f.payload).unwrap();
            if m.0 == 2 {
                break m;
            }
        };
        assert_eq!(got, want);
    }

    let f = call(&mut rc, &mut wc, c2s::CHAT, &client::chat(9, "x")).await;
    assert_eq!(f.opcode, s2c::ERROR);
    assert!(read_frame(&mut rc).await.is_err());
}

#[tokio::test]
async fn entering_again_kicks_the_first_connection() {
    let (addr, presence) = start_multi().await;
    let (mut r1, mut w1, _, _) = new_player(addr, "hai_may_01", "NguoiHaiMay").await;
    let (mut ro, _wo, _, seen) = new_player(addr, "nguoi_xem_1", "NguoiDungXem").await;
    let id = seen[0].id;
    walk(&mut r1, &mut w1, 300, 400).await;
    wait_for(&mut ro, s2c::PLAYER_MOVE).await;

    let (mut r2, mut w2, info, seen) = login_and_enter(addr, "hai_may_01").await;
    assert_eq!((info.character.x, info.character.y), (300, 400));
    assert_eq!(seen.len(), 1, "máy hai thấy người đứng xem");
    let f = wait_for(&mut r1, s2c::KICKED).await;
    assert_eq!(
        client::kicked(&f.payload).as_deref(),
        Some("Nhân vật đã vào game ở nơi khác")
    );
    assert!(read_frame(&mut r1).await.is_err(), "máy một bị đóng");

    let f = wait_for(&mut ro, s2c::PLAYER_LEAVE).await;
    assert_eq!(client::player_leave(&f.payload), Some(id));
    let f = wait_for(&mut ro, s2c::PLAYER_ENTER).await;
    assert_eq!(
        client::player_enter(&f.payload).map(|p| (p.id, p.x)),
        Some((id, 300))
    );
    assert_eq!(presence.online(), 2);

    walk(&mut r2, &mut w2, 320, 400).await;
    let f = wait_for(&mut ro, s2c::PLAYER_MOVE).await;
    assert_eq!(client::player_move(&f.payload), Some((id, 320, 400)));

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

#[tokio::test]
async fn exp_x2_durability_repair_drop_and_sort() {
    let mut cat = arena(30);
    cat.mobs.iter_mut().find(|m| m.id == 1).unwrap().exp = Some(100);
    // Túi khởi đầu: 0 bình máu, 1 bình nội lực, 2 kiếm gỗ, 3 áo vải, 4 Tăng Kinh Nghiệm, 5 Búa Sửa Chữa.
    cat.start_items.extend([(7, 1), (10002, 1)]);
    let addr = start_arena_with(Arc::new(MemoryStore::default()), cat).await;
    let (mut r, mut w) = arena_player(addr, "tho_ren_01", "ThoRenMot").await;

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

    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(client::enter_result(&f.payload), Some(true));
    let mut frames = Vec::new();
    loop {
        let f = read_frame(&mut r).await.unwrap();
        // Config của Sứ quân (giao thức 9) là gói cuối của dãy cố định.
        let last = f.opcode == s2c::CLAN;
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

#[tokio::test]
async fn movement_follows_the_map_grid_and_others_see_the_pose() {
    use game_core::layout::Layouts;
    use game_core::movement::{self, state};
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

    let ground = movement::drop_to_ground(Layouts::builtin().get(1).unwrap(), 90, 640);
    assert_eq!(ground, 672, "nền M1 ở hàng 21");
    let (mut ra, mut wa, a, _) = new_player(addr, "di_lai_01", "NguoiChay").await;
    assert_eq!(
        (a.character.map, a.character.x, a.character.y),
        (1, 90, ground)
    );
    let (mut rb, _wb, _, seen) = new_player(addr, "di_lai_02", "NguoiXem").await;
    assert_eq!(
        (seen[0].y, seen[0].state, seen[0].facing),
        (ground, state::STAND, 1)
    );

    let rejected = |got: &[Frame]| got.iter().any(|f| f.opcode == s2c::POSITION);
    let go = |x: u16, y: u16, st: u8, facing: u8| client::move_as(x, y, st, facing);

    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(70, ground, state::RUN, 0)).await;
    assert!(!rejected(&got), "{:?}", opcodes(&got));
    let a_id = seen[0].id;
    let f = wait_for(&mut rb, s2c::PLAYER_MOVE).await;
    assert_eq!(
        client::player_move_state(&f.payload),
        Some((a_id, 70, ground, state::RUN, 0))
    );

    let got = exchange(
        &mut ra,
        &mut wa,
        c2s::MOVE,
        &go(70, ground - 60, state::STAND, 0),
    )
    .await;
    assert!(rejected(&got));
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
    // Nhảy cao hơn lực nhảy (136 + 32 lệch): không.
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
    let last = loop {
        let f = wait_for(&mut rb, s2c::PLAYER_MOVE).await;
        let m = client::player_move_state(&f.payload).unwrap();
        if m.3 == state::LAND {
            break m;
        }
    };
    assert_eq!(last, (a_id, 70, ground, state::LAND, 0));
    // Đáy bản đồ: cột 39 rơi tới y 736 (= cao bản đồ), server đổi thành 735.
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(1200, 704, state::RUN, 1)).await;
    assert!(!rejected(&got), "{:?}", opcodes(&got));
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(1260, 736, state::FALL, 1)).await;
    assert!(!rejected(&got));
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(1260, 736, state::LAND, 1)).await;
    assert!(!rejected(&got), "đứng ở đáy bản đồ");
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &go(1270, 736, state::RUN, 1)).await;
    assert!(!rejected(&got));
    let f = call(&mut ra, &mut wa, c2s::MOVE, &go(70, ground, 4, 0)).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

/// Ảnh kẹt 03/12: nhân vật đứng ở đáy M1 (y 736 = cao bản đồ), lún trong hàng đất dưới nền hàng 21. Server lưu chỗ đó
/// (735) và trước đây gửi lại nguyên chỗ lúc đăng nhập. Game gốc (gói bắt từ 21/11) giữ x, gửi y = 5 (góc trên-trái khung),
/// client rơi xuống mặt đứng đầu tiên của cột: server ở đây gửi chân 37 và nhận cú rơi tới đó.
#[tokio::test]
async fn logging_in_drops_from_the_top_of_the_map_like_the_original() {
    use game_core::layout::Layouts;
    use game_core::movement::{self, state, ENTER_FEET_Y};
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let store = Arc::new(MemoryStore::default());
    let shared = Shared::with_today(store.clone(), || Date {
        year: 2026,
        month: 12,
        day: 3,
    })
    .with_walk_speed(u32::MAX)
    .with_catalog(Catalog::builtin())
    .with_seed(7);
    tokio::spawn(serve(listener, shared));
    let layouts = Layouts::builtin();
    let m1 = layouts.get(1).unwrap();
    let go = |x: u16, y: u16, st: u8| client::move_as(x, y, st, 1);
    let rejected = |got: &[Frame]| got.iter().any(|f| f.opcode == s2c::POSITION);

    let (ra, wa, a, _) = new_player(addr, "roi_tu_tren", "NguoiRoi").await;
    assert_eq!(
        (a.character.x, a.character.y),
        (90, 672),
        "nhân vật mới: chỗ xuất hiện"
    );
    drop((ra, wa));
    let (ra, wa, a, _) = login_and_enter(addr, "roi_tu_tren").await;
    assert_eq!(
        (a.character.x, a.character.y),
        (90, 672),
        "chưa rời chỗ xuất hiện"
    );
    drop((ra, wa));

    // Chỗ lưu của ảnh: dưới nền hàng 21, ở đáy bản đồ.
    let id = store.character("roi_tu_tren").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| (p.character.x, p.character.y) = (190, 735)),
        )
        .await
        .unwrap();
    assert_eq!(
        movement::drop_to_ground(m1, 190, 735),
        735,
        "thả xuống vẫn ở đáy"
    );
    let (mut r, mut w, a, _) = login_and_enter(addr, "roi_tu_tren").await;
    assert_eq!((a.character.x, a.character.y), (190, ENTER_FEET_Y));

    // Client rơi từ mép trên (đỉnh khung 8 đơn vị client) xuống mặt đứng đầu tiên của cột 5.
    let land = movement::drop_to_ground(m1, 190, ENTER_FEET_Y);
    assert_eq!(land, 288, "bục hàng 9");
    let mut y = ENTER_FEET_Y;
    while y + 40 < land {
        y += 40;
        let got = exchange(&mut r, &mut w, c2s::MOVE, &go(190, y, state::FALL)).await;
        assert!(!rejected(&got), "rơi tới {y}: {:?}", opcodes(&got));
    }
    let got = exchange(&mut r, &mut w, c2s::MOVE, &go(190, land, state::LAND)).await;
    assert!(!rejected(&got), "chạm bục: {:?}", opcodes(&got));
    let got = exchange(&mut r, &mut w, c2s::MOVE, &go(190, land, state::STAND)).await;
    assert!(!rejected(&got));
}

/// Mặc cánh: client lơ lửng ở chân 37 lúc vào bản đồ rồi bay ở trạng thái đứng, chạy (docs/rules/movement.md#bay-bằng-cánh).
/// Trước đây server coi là "đứng trên không" và kéo về bằng Position: nhân vật đứng im.
#[tokio::test]
async fn winged_players_fly_in_the_air() {
    use game_core::data::EquipSlot;
    use game_core::model::Equipped;
    use game_core::movement::{state, ENTER_FEET_Y};
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let store = Arc::new(MemoryStore::default());
    let cat = Catalog::builtin();
    let wing = 393;
    assert_eq!(
        cat.item(wing)
            .and_then(|i| i.equip.as_ref())
            .map(|e| e.slot),
        Some(EquipSlot::Wing),
        "Cánh Tiên"
    );
    let shared = Shared::with_today(store.clone(), || Date {
        year: 2026,
        month: 12,
        day: 4,
    })
    .with_walk_speed(u32::MAX)
    .with_catalog(cat)
    .with_seed(7);
    tokio::spawn(serve(listener, shared));
    let go = |x: u16, y: u16, st: u8| client::move_as(x, y, st, 1);
    let rejected = |got: &[Frame]| got.iter().any(|f| f.opcode == s2c::POSITION);

    let (ra, wa, _, _) = new_player(addr, "bay_canh", "NguoiBay").await;
    drop((ra, wa));
    let id = store.character("bay_canh").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                (p.character.x, p.character.y) = (190, 288);
                p.equipment = vec![Equipped {
                    slot: EquipSlot::Wing.index(),
                    item_id: wing,
                    durability: 300,
                    ..Default::default()
                }];
            }),
        )
        .await
        .unwrap();
    let (mut r, mut w, a, _) = login_and_enter(addr, "bay_canh").await;
    assert_eq!((a.character.x, a.character.y), (190, ENTER_FEET_Y));
    for (x, y, st) in [
        (190, ENTER_FEET_Y, state::STAND),
        (200, ENTER_FEET_Y, state::RUN),
        (210, ENTER_FEET_Y - 9, state::RUN),
        (210, ENTER_FEET_Y + 40, state::RUN),
        (210, ENTER_FEET_Y + 40, state::STAND),
    ] {
        let got = exchange(&mut r, &mut w, c2s::MOVE, &go(x, y, st)).await;
        assert!(
            !rejected(&got),
            "bay tới ({x}, {y}) trạng thái {st}: {:?}",
            opcodes(&got)
        );
    }
    let got = exchange(&mut r, &mut w, c2s::MOVE, &go(210, 90, state::FALL)).await;
    assert!(!rejected(&got));
    let got = exchange(&mut r, &mut w, c2s::MOVE, &go(210, 60, state::FALL)).await;
    assert!(
        rejected(&got),
        "cánh không đổi Rơi: đang rơi mà đi lên vẫn bị kéo về"
    );
    drop((r, w));

    // Cởi cánh: đứng trên không lại bị kéo về.
    store
        .update_player(id, Box::new(|p| p.equipment.clear()))
        .await
        .unwrap();
    let (mut r, mut w, _, _) = login_and_enter(addr, "bay_canh").await;
    let got = exchange(
        &mut r,
        &mut w,
        c2s::MOVE,
        &go(200, ENTER_FEET_Y, state::RUN),
    )
    .await;
    assert!(rejected(&got), "không cánh: đứng trên không");
}

/// Quản trị viên dời chỗ lúc offline (`keep_spot`): lần đăng nhập kế tiếp đứng đúng chỗ đó (thả xuống chỗ đứng được),
/// không rơi từ mép trên; lần sau nữa lại rơi từ mép trên như thường.
#[tokio::test]
async fn admin_moved_spot_is_kept_for_the_next_login_only() {
    use game_core::layout::Layouts;
    use game_core::movement::{self, ENTER_FEET_Y};
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let store = Arc::new(MemoryStore::default());
    let shared = Shared::with_today(store.clone(), || Date {
        year: 2026,
        month: 12,
        day: 3,
    })
    .with_catalog(Catalog::builtin())
    .with_seed(7);
    tokio::spawn(serve(listener, shared));
    let m1 = Layouts::builtin();
    let m1 = m1.get(1).unwrap();
    let (ra, wa, _, _) = new_player(addr, "doi_cho", "NguoiDoi").await;
    drop((ra, wa));

    // Cạnh Pháp sư ở M1: chỗ đứng 544, rơi từ mép trên thì xuống bục 192.
    let land = movement::drop_to_ground(m1, 712, 512);
    assert_ne!(land, movement::drop_to_ground(m1, 712, ENTER_FEET_Y));
    let id = store.character("doi_cho").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                (p.character.x, p.character.y) = (712, land);
                p.character.keep_spot = true;
            }),
        )
        .await
        .unwrap();
    let (ra, wa, a, _) = login_and_enter(addr, "doi_cho").await;
    assert_eq!(
        (a.character.x, a.character.y),
        (712, land),
        "đứng đúng chỗ dời"
    );
    drop((ra, wa));
    let c = store.character("doi_cho").await.unwrap().unwrap();
    assert!(!c.keep_spot, "chỉ một lần");

    tokio::time::sleep(std::time::Duration::from_millis(100)).await;
    let (_r, _w, a, _) = login_and_enter(addr, "doi_cho").await;
    assert_eq!(
        (a.character.x, a.character.y),
        (712, ENTER_FEET_Y),
        "lần sau rơi từ mép trên"
    );
}
