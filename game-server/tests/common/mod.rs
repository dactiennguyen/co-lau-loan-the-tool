//! Hàm dùng chung cho các test TCP: dựng server, gửi, đọc gói, đánh tới hết trận.
#![allow(dead_code)]

use std::sync::Arc;

use game_core::data::Catalog;
use game_core::match3::{self, Board};
use game_core::rules::{Date, RegisterForm};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, read_frame, write_frame};
use game_server::{serve, Shared};
use game_storage::Store;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::net::{TcpListener, TcpStream};

pub async fn start(
    store: Arc<dyn Store>,
    cat: Catalog,
    today: fn() -> Date,
    tune: impl FnOnce(Shared) -> Shared,
) -> std::net::SocketAddr {
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let shared = Shared::with_today(store, today)
        .with_walk_speed(u32::MAX)
        .with_catalog(cat)
        .with_seed(42);
    tokio::spawn(serve(listener, tune(shared)));
    addr
}

pub fn fixed_day() -> Date {
    Date {
        year: 2026,
        month: 11,
        day: 29,
    }
}

pub async fn connect(addr: std::net::SocketAddr) -> (OwnedReadHalf, OwnedWriteHalf) {
    TcpStream::connect(addr).await.unwrap().into_split()
}

pub async fn call(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    opcode: u16,
    body: &[u8],
) -> Frame {
    write_frame(w, opcode, body).await.unwrap();
    read_frame(r).await.unwrap()
}

pub fn form(user: &str) -> RegisterForm {
    RegisterForm {
        username: user.into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        email: "nguyenvanan@gmail.com".into(),
    }
}

pub async fn exchange(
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

pub fn opcodes(frames: &[Frame]) -> Vec<u16> {
    frames.iter().map(|f| f.opcode).collect()
}

pub fn find(frames: &[Frame], opcode: u16) -> &[u8] {
    &frames
        .iter()
        .find(|f| f.opcode == opcode)
        .unwrap_or_else(|| panic!("không có gói {opcode} trong {:?}", opcodes(frames)))
        .payload
}

pub fn all(frames: &[Frame], opcode: u16) -> Vec<&[u8]> {
    frames
        .iter()
        .filter(|f| f.opcode == opcode)
        .map(|f| f.payload.as_slice())
        .collect()
}

pub async fn enter(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> client::Info {
    let f = call(r, w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(client::enter_result(&f.payload), Some(true));
    let mut info = None;
    for op in [
        s2c::CHARACTER_INFO,
        s2c::MAP,
        s2c::ZONE,
        s2c::MOBS,
        s2c::PLAYERS,
        s2c::BAG,
        s2c::EQUIPMENT,
        s2c::SKILLS,
        s2c::QUESTS,
        s2c::EFFECTS,
        s2c::DURABILITY,
    ] {
        let mut f = read_frame(r).await.unwrap();
        if f.opcode == s2c::GROUND_LIST && op == s2c::BAG {
            f = read_frame(r).await.unwrap();
        }
        assert_eq!(f.opcode, op);
        if op == s2c::CHARACTER_INFO {
            info = client::character_info(&f.payload);
        }
    }
    info.unwrap()
}

pub async fn new_player(
    addr: std::net::SocketAddr,
    user: &str,
    name: &str,
) -> (OwnedReadHalf, OwnedWriteHalf) {
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form(user)),
    )
    .await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create(name, [0; 6]),
    )
    .await;
    enter(&mut r, &mut w).await;
    (r, w)
}

pub async fn login(addr: std::net::SocketAddr, user: &str) -> (OwnedReadHalf, OwnedWriteHalf) {
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(user, "secret1")).await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    (r, w)
}

pub fn best_sword_move(b: &Board) -> match3::Move {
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

pub fn replay_all(board: &mut Board, got: &[Frame]) {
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

pub async fn fight_to_the_end(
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
        if got.iter().any(|f| f.opcode == s2c::BATTLE_END) {
            return got;
        }
    }
    panic!("trận không kết thúc");
}
