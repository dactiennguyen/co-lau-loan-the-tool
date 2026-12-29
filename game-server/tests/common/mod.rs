//! Hàm dùng chung cho các test TCP: dựng server, gửi, đọc gói, đánh tới hết trận.
#![allow(dead_code)]

use std::sync::Arc;

use game_core::common::Date;
use game_core::data::Catalog;
use game_core::match3::{self, Board};
use game_core::rules::RegisterForm;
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

/// Gửi một gói, đọc gói trả lời đầu tiên. Vé đăng nhập (LoginTicket, tới ngay trước RegisterResult / LoginResult khi
/// mật khẩu đúng: docs/rules/register-guard.md#vé-đăng-nhập-chỉ-trong-game) được bỏ qua như bản game cũ; test về vé
/// dùng `exchange`.
pub async fn call(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    opcode: u16,
    body: &[u8],
) -> Frame {
    write_frame(w, opcode, body).await.unwrap();
    read_reply(r).await
}

/// Gói kế tiếp, bỏ qua vé đăng nhập (LoginTicket) như `call`.
pub async fn read_reply(r: &mut OwnedReadHalf) -> Frame {
    loop {
        let f = read_frame(r).await.unwrap();
        if f.opcode != s2c::LOGIN_TICKET {
            return f;
        }
    }
}

/// Gmail riêng của mỗi nick test: mỗi Gmail chỉ lập được một nick (docs/rules/verify.md).
pub fn gmail(user: &str) -> String {
    let name = user.to_lowercase().replace('_', "x");
    format!("{}@gmail.com", &name[name.len().saturating_sub(30)..])
}

pub fn form(user: &str) -> RegisterForm {
    RegisterForm {
        username: user.into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        email: gmail(user),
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

/// Việc sứ quân sau một trận thắng (Thanh thế, ải Tiễu phỉ, điểm Công thành) xếp hàng ở server rồi mới vào sổ, không
/// chặn gói kết quả trận (docs/rules/clan.md#vào-game-và-hết-trận-không-chờ-khoá-sổ). Hàm này gửi lệnh Mine của sứ quân
/// (lệnh sứ quân nào cũng chờ hàng việc làm xong rồi mới trả lời) và trả mọi gói tới trước Pong: gói Mine và các gói những
/// việc đó gửi (dòng kênh, Raid, Notice điểm).
pub async fn clan_settled(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<Frame> {
    exchange(r, w, c2s::CLAN, &[0]).await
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
        s2c::SELF_ID,
        s2c::STATS_HIDDEN,
        s2c::MAP,
        s2c::ZONE,
        s2c::MOB_BOSSES,
        s2c::MOBS,
        s2c::PLAYERS,
        s2c::BAG,
        s2c::EQUIPMENT,
        s2c::SKILLS,
        s2c::QUESTS,
        s2c::QUEST_GOALS,
        s2c::QUEST_MAPS,
        s2c::MAP_GRAPH,
        s2c::EFFECTS,
        s2c::DURABILITY,
        // Luật Bảo thạch (giao thức 21).
        s2c::GEM_RULES,
        s2c::GEM_STARS,
        // Việc Pháp sư làm thêm (Tự chọn đá).
        s2c::SMITH_FEATURES,
        // Mời kiểm thiết bị (docs/rules/device.md).
        s2c::DEVICE_CHECK,
        // Trạng thái khoá đồ (docs/rules/pin-lock.md).
        s2c::PIN_LOCK,
        // Gmail của tài khoản cho mục Bảo mật (docs/rules/security.md).
        s2c::SECURITY,
        // Config của Sứ quân (giao thức 9).
        s2c::CLAN,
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

/// Số thứ tự gói trận mới nhất trong `got` (BattleTurn, BattleCast, BattleItem, BattleSkip); không có thì `seq`.
pub fn seq_after(got: &[Frame], seq: u32) -> u32 {
    got.iter()
        .rev()
        .find_map(|f| client::battle_seq(f.opcode, &f.payload))
        .unwrap_or(seq)
}

/// Đánh tới hết trận vừa mở (chưa có gói trận nào sau BattleStart).
pub async fn fight_to_the_end(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    board: Board,
) -> Vec<Frame> {
    fight_on(r, w, board, 0).await
}

/// Đánh tới hết trận từ bàn `board` và số thứ tự gói trận `seq` hiện tại.
pub async fn fight_on(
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
        if got.iter().any(|f| f.opcode == s2c::BATTLE_END) {
            return got;
        }
    }
    panic!("trận không kết thúc");
}

/// Mật khẩu của tài khoản quản trị test (`admin_api`).
pub const ADMIN_PASSWORD: &str = "mat-khau-test-123";

/// Khoá ký access token của cổng admin trong test (`Admin::with_jwt_secret`).
pub const ADMIN_JWT_SECRET: &[u8] = b"khoa-ky-access-token-cua-test-tich-hop";

/// Cổng admin và tài khoản quản trị test dùng để gọi nó (Bearer).
#[derive(Debug, Clone, Copy)]
pub struct AdminApi {
    pub addr: std::net::SocketAddr,
    pub user: &'static str,
    pub id: u64,
    /// `password_changed_at` của tài khoản (access token mang theo).
    pub pwd: u64,
}

impl AdminApi {
    /// `Authorization: Bearer …` của tài khoản test (ký bằng `ADMIN_JWT_SECRET`, sống 15 phút).
    pub fn auth(&self) -> String {
        let now = game_core::common::time::now_ms() / 1000;
        let token = game_admin::jwt::Keys::new(ADMIN_JWT_SECRET).sign(&game_admin::jwt::Claims {
            iss: game_admin::jwt::ISSUER.into(),
            sub: self.id.to_string(),
            name: self.user.into(),
            sid: "test".into(),
            pwd: self.pwd,
            ep: 0,
            iat: now,
            exp: now + 900,
        });
        format!("Bearer {token}")
    }
}

/// Tạo tài khoản quản trị `test_<tag>` (băm ít vòng cho nhanh). Dọn trước tài khoản `test_` cũ hơn 10 phút (test chết
/// giữa chừng trên database dùng chung); cuối test gọi `drop_admin`. Trả tên, mã, `password_changed_at`.
pub async fn test_admin(store: &dyn Store, tag: &str) -> (&'static str, u64, u64) {
    let now = game_core::common::time::now_ms();
    for a in store.admin_accounts().await.unwrap() {
        if a.username.starts_with("test_") && a.created_at + 600_000 < now {
            store.admin_account_delete(a.id).await.unwrap();
        }
    }
    let user: &'static str = Box::leak(format!("test_{tag}").to_lowercase().into_boxed_str());
    if let Some(old) = store.admin_account(user).await.unwrap() {
        store.admin_account_delete(old.id).await.unwrap();
    }
    let id = store
        .admin_account_create(game_storage::AdminAccount {
            id: 0,
            username: user.into(),
            password_hash: game_admin::hash_password(ADMIN_PASSWORD, 1_000),
            locked: false,
            created_at: now,
            last_login_at: None,
            password_changed_at: now,
            token_epoch: 0,
            role: game_core::admin::perms::Role::Super,
            perms: Vec::new(),
        })
        .await
        .unwrap()
        .expect("tên test chưa có");
    (user, id, now)
}

/// Xoá tài khoản quản trị test (database dùng chung không giữ tài khoản có mật khẩu nằm trong repo).
pub async fn drop_admin(store: &dyn Store, api: AdminApi) {
    store.admin_account_delete(api.id).await.unwrap();
}
