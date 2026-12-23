//! Một trận dài thật qua TCP, ghi lại từng gói của trận vào `tests/vectors/battle-replay.txt` cho client Unity chạy lại
//! (`BattleReplayTests`): nước mình, nước quái, kỹ năng quái đủ ba kiểu bàn (phá ô, kiếm lửa, không đụng bàn) và các lần
//! hết nước được xếp lại bàn trong cả ba kiểu kết quả. Đổi gói hay luật bàn có chủ ý: `WRITE_VECTORS=1 cargo test -p
//! game-tests --test battle_replay_tcp` rồi chạy lại test C#.

mod common;

use std::fmt::Write as _;
use std::path::PathBuf;
use std::sync::Arc;

use common::*;
use game_core::data::{Catalog, PerLevel, Start};
use game_core::match3::{self, Board};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, read_frame, write_frame};
use game_storage::MemoryStore;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

/// Mầm của server cho trận ghi lại: trận ngắn nhất (trong 300 mầm) đủ các loại xếp lại bàn với `starving_move`.
const SEED: u64 = 43;

/// Kỹ năng của quái: phá vùng 2×2, kiếm lửa, tăng tấn công (không đụng bàn), phá ngẫu nhiên, phá hàng, phá cột.
const MOB_SKILLS: [u32; 6] = [1000, 1001, 1002, 2000, 2006, 1008];

/// Quái không chết, không gây sát thương (kỹ năng cũng 0) để trận đủ dài cho nhiều lần xếp lại bàn.
fn arena() -> Catalog {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    // Trận ghi lại theo độ khôn bậc tới cấp 29 như lúc ghi (bậc 1–9 thêm 09/12 đổi nước quái cấp thấp): giữ file chung với
    // client Unity, độ khôn không phải thứ test này kiểm.
    let ai = cat
        .ai_tiers
        .iter()
        .find(|t| t.max_level == 29)
        .unwrap()
        .ai
        .clone();
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    m.ai = Some(ai);
    m.hp = 1_000_000;
    m.attack = 0;
    m.skills = Some(MOB_SKILLS.to_vec());
    for k in cat.skills.iter_mut().filter(|k| MOB_SKILLS.contains(&k.id)) {
        k.damage = PerLevel::One(0);
        k.mp = PerLevel::One(25);
    }
    cat
}

struct Capture {
    lines: Vec<String>,
}

impl Capture {
    fn push(&mut self, dir: &str, opcode: u16, payload: &[u8]) {
        let hex: String = payload.iter().map(|b| format!("{b:02x}")).collect();
        self.lines.push(format!(
            "{dir} {opcode} {}",
            if hex.is_empty() { "-".into() } else { hex }
        ));
    }

    async fn send(
        &mut self,
        r: &mut OwnedReadHalf,
        w: &mut OwnedWriteHalf,
        opcode: u16,
        body: &[u8],
    ) -> Vec<Frame> {
        self.push("c2s", opcode, body);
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
            self.push("s2c", f.opcode, &f.payload);
            got.push(f);
        }
    }
}

#[derive(Default, Debug)]
struct Seen {
    turns: [u32; 2],
    casts: [u32; 3],
    shuffled_moves: [u32; 2],
    shuffled_casts: u32,
}

impl Seen {
    fn done(&self) -> bool {
        self.shuffled_moves.iter().all(|&n| n >= 3)
            && self.shuffled_casts >= 1
            && self.casts.iter().all(|&n| n >= 2)
    }
}

/// Nước để lại ít nước đi nhất trên phần bàn còn lại sau chuỗi (chưa tính viên mới rơi): bàn hết nước sớm hơn.
fn starving_move(b: &Board) -> match3::Move {
    match3::legal_moves(b)
        .into_iter()
        .min_by_key(|m| {
            let mut t = b.clone();
            t.swap(m);
            match3::settle(&mut t, None);
            match3::legal_moves(&t).len()
        })
        .unwrap()
}

/// Trận ghi lại tới khi đủ các loại xếp lại bàn.
async fn record(seed: u64, limit: usize) -> (String, Seen) {
    let addr = start(
        Arc::new(MemoryStore::default()),
        arena(),
        fixed_day,
        move |s| s.with_seed(seed),
    )
    .await;
    let (mut r, mut w) = new_player(addr, "xep_lai_01", "XepLai").await;
    let mut cap = Capture { lines: Vec::new() };
    let got = cap
        .send(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1))
        .await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    let mut board: Board = start.board;
    let mut seen = Seen::default();
    let mut seq = 0;
    for _ in 0..limit {
        if seen.done() {
            break;
        }
        let mv = starving_move(&board);
        let got = cap
            .send(
                &mut r,
                &mut w,
                c2s::BATTLE_MOVE,
                &client::battle_move(&mv, seq),
            )
            .await;
        assert!(!got.is_empty(), "server không trả lời nước {mv:?}");
        seq = seq_after(&got, seq);
        for f in &got {
            match f.opcode {
                s2c::BATTLE_TURN => {
                    let t = client::battle_turn(&f.payload).unwrap();
                    seen.turns[t.side as usize] += 1;
                    if t.reshuffled.is_some() {
                        seen.shuffled_moves[t.side as usize] += 1;
                    }
                    assert!(client::replay(&mut board, &t), "CRC lệch sau lượt {t:?}");
                }
                s2c::BATTLE_CAST => {
                    let c = client::battle_cast(&f.payload).unwrap();
                    seen.casts[c.mode as usize] += 1;
                    if c.reshuffled.is_some() {
                        seen.shuffled_casts += 1;
                    }
                    assert!(
                        client::replay_cast(&mut board, &c),
                        "CRC lệch sau kỹ năng {c:?}"
                    );
                }
                s2c::BATTLE_END => panic!("trận không được hết"),
                _ => {}
            }
        }
    }
    let got = cap.send(&mut r, &mut w, c2s::FLEE, &[]).await;
    assert_eq!(
        client::battle_end(find(&got, s2c::BATTLE_END)).unwrap().0,
        2
    );
    let mut out = String::new();
    writeln!(
        out,
        "# Một trận thật qua TCP, sinh bởi game-server/tests/battle_replay_tcp.rs; đừng sửa tay."
    )
    .unwrap();
    writeln!(
        out,
        "# Mỗi dòng: hướng (c2s, s2c) | opcode | dữ liệu hex (- là rỗng), đúng thứ tự trên dây (bỏ Ping/Pong)."
    )
    .unwrap();
    for l in &cap.lines {
        writeln!(out, "{l}").unwrap();
    }
    (out, seen)
}

#[tokio::test]
async fn a_long_battle_with_reshuffles_matches_the_shared_capture() {
    if let Some(n) = std::env::var_os("SEARCH_SEEDS") {
        let n: u64 = n.to_str().unwrap().parse().unwrap();
        for seed in 1..=n {
            let (text, seen) = record(seed, 400).await;
            eprintln!("seed {seed}: {} dòng, {seen:?}", text.lines().count());
        }
        return;
    }
    let (text, seen) = record(SEED, 3000).await;
    assert!(seen.done(), "trận ghi lại thiếu loại xếp lại bàn: {seen:?}");
    let path = PathBuf::from(env!("CARGO_MANIFEST_DIR")).join("vectors/battle-replay.txt");
    if std::env::var_os("WRITE_VECTORS").is_some() {
        std::fs::write(&path, &text).unwrap();
        eprintln!("{seen:?}");
        return;
    }
    let old = std::fs::read_to_string(&path).unwrap_or_default();
    assert!(
        old == text,
        "{} khác trận vừa đánh: WRITE_VECTORS=1 cargo test -p game-tests --test battle_replay_tcp",
        path.display()
    );
}

async fn read_for(r: &mut OwnedReadHalf, ms: u64) -> Vec<Frame> {
    let mut got = Vec::new();
    let wait = std::time::Duration::from_millis(ms);
    while let Ok(f) = tokio::time::timeout(wait, read_frame(r)).await {
        got.push(f.unwrap());
    }
    got
}

/// Hết giờ lượt (BattleSkip) tới client cùng lúc client gửi nước trên bàn cũ: server đã cho quái đi rồi trả lượt lại. Nước mang số
/// thứ tự gói cũ: server bỏ, không trả lời (bàn server không đổi); nước mang số của gói mới nhất (client đã nhận BattleSkip và lượt
/// quái) thì nhận ngay. docs/app/battle-screen.md#số-thứ-tự-gói-trận
#[tokio::test]
async fn a_move_sent_before_the_timeout_reached_the_client_is_dropped() {
    let mut cat = arena();
    cat.battle.turn_secs = 1;
    let addr = start(Arc::new(MemoryStore::default()), cat, fixed_day, |s| {
        s.with_seed(SEED)
    })
    .await;
    let (mut r, mut w) = new_player(addr, "dua_gio_01", "DuaGio").await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let old = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;
    tokio::time::sleep(std::time::Duration::from_millis(1050)).await;
    let late = read_for(&mut r, 100).await;
    assert_eq!(client::battle_skip(&late[0].payload), Some((0, 1)));
    let mut board = old.clone();
    replay_all(&mut board, &late);
    let seq = seq_after(&late, 0);
    assert!(seq > 1, "lượt quái sau BattleSkip");
    let both: Vec<_> = match3::legal_moves(&old)
        .into_iter()
        .filter(|m| match3::is_legal(&board, m))
        .collect();
    assert!(
        !both.is_empty(),
        "cần một nước hợp lệ trên cả bàn cũ lẫn bàn mới"
    );
    let got = exchange(
        &mut r,
        &mut w,
        c2s::BATTLE_MOVE,
        &client::battle_move(&both[0], 0),
    )
    .await;
    assert!(
        got.is_empty(),
        "nước theo gói cũ: không trả lời, {:?}",
        opcodes(&got)
    );
    let got = exchange(
        &mut r,
        &mut w,
        c2s::BATTLE_MOVE,
        &client::battle_move(&both[0], seq),
    )
    .await;
    let t = client::battle_turn(find(&got, s2c::BATTLE_TURN)).unwrap();
    assert_eq!((t.side, t.seq), (0, seq + 1));
    replay_all(&mut board, &got);
}
