//! Server TCP: mỗi kết nối một task, đọc gói theo `protocol`, trả lời từng gói. Bảng gói ở README.md.
//!
//! Luồng: Hello trước (sai phiên bản thì bị đóng), rồi Register/Login/Ping; sau khi đăng nhập thì thêm
//! EnterGame, CharacterOptions, CreateCharacter; sau khi vào game thì thêm TalkNpc, Move, UsePortal. Chỉ có một
//! máy chủ (README.md). Không có gói nào trong `IDLE` thì đóng kết nối (client nên Ping mỗi ~20 s). Sai mật khẩu
//! `MAX_LOGIN_FAILS` lần trong một kết nối thì đóng kết nối.
//!
//! Server giữ vị trí nhân vật (`Conn::pos`): nhận Move khi hợp lệ (`movement`), nói chuyện với NPC, qua cổng và
//! thách đấu quái đều tính theo vị trí này, không có báo cáo từ xa. Vị trí được lưu khi nói chuyện, qua cổng, hết
//! trận, và khi thoát.
//!
//! Trận đấu (`fight`): Challenge, BattleMove, Flee. Mỗi kết nối có một task đọc gói riêng; vòng chính chờ cả gói
//! tin lẫn đồng hồ lượt, nên hết giờ lượt thì xử lý được mà không cắt ngang gói đang đọc dở.
//!
//! Nhiều người chơi (`presence`): vòng chính còn chờ gói của người khác (vào, ra, di chuyển, chat) và lệnh đẩy ra
//! khi nhân vật vào game ở kết nối khác.

mod boss;
mod fight;
mod ground;
mod mail;
mod market;
mod presence;
mod smith;

pub use presence::{PlayerInfo, Presence};

use std::net::SocketAddr;
use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::{Duration, Instant};

use tokio::io::AsyncWrite;
use tokio::net::TcpListener;
use tokio::sync::{mpsc, Semaphore};

use crate::accounts::{self, AuthResult, SERVER_ERROR};
use crate::battle::Battle;
use crate::characters;
use crate::daily;
use crate::inventory;
use crate::items::{self, BAG_CAPACITY};
use crate::layout::{Layouts, MapLayout};
use crate::limits::{Bucket, Guard, Limits};
use crate::mobs::Mobs;
use crate::movement;
use crate::protocol::{
    self, c2s, read_frame, s2c, write_frame, FrameError, Reader, Writer, PROTOCOL_VERSION,
};
use crate::quests::{self, Outcome};
use crate::rules::{Date, RegisterForm};
use crate::stats;
use crate::store::{Account, Appearance, BagItem, Character, Player, Store};
use crate::world::{near, Catalog, PORTAL_RANGE};

pub const IDLE: Duration = Duration::from_secs(60);
pub const MAX_LOGIN_FAILS: u32 = 5;
pub const SERVER_NAME: &str = "game-server";
/// Ghi một gói lâu hơn thế này (client không đọc) thì đóng kết nối.
pub const WRITE_TIMEOUT: Duration = Duration::from_secs(10);

#[derive(Clone)]
pub struct Shared {
    pub store: Arc<dyn Store>,
    /// Hôm nay, để kiểm ngày sinh (test đặt ngày cố định).
    pub today: fn() -> Date,
    /// Số lần băm mật khẩu chạy cùng lúc, tối đa bằng số nhân CPU: mỗi lần băm tốn vài chục ms,
    /// nên nhiều kết nối gửi Login liên tục chỉ phải xếp hàng chứ không chiếm hết CPU.
    pub hashing: Arc<Semaphore>,
    /// Dữ liệu thế giới (`data/world.toml`).
    pub catalog: Arc<Catalog>,
    /// Lưới ô của bản đồ (`data/maps`), gửi kèm gói Map.
    pub layouts: Arc<Layouts>,
    /// Tốc độ đi tối đa (`movement::WALK_SPEED`; test đặt nhanh hơn để khỏi phải chờ).
    pub walk_speed: u32,
    /// Trạng thái quái trên bản đồ, chung cho mọi kết nối.
    pub mobs: Arc<Mobs>,
    /// Số thứ tự kết nối (để biết ai đang đánh con quái nào).
    pub next_conn: Arc<AtomicU64>,
    /// Seed cố định cho trận đấu (test); `None` là lấy từ hệ điều hành.
    pub seed: Option<u64>,
    /// Ai đang trong game, ở đâu; gửi chéo giữa các kết nối (`presence`).
    pub presence: Arc<Presence>,
    /// Giới hạn kết nối, đăng ký theo IP và tần suất gói (`limits.rs`).
    pub limits: Arc<Guard>,
    /// Boss thế giới có máu chung (`crate::boss`, `boss.rs`), dựng theo `catalog`.
    pub bosses: Arc<crate::boss::Bosses>,
    /// Đồ rơi trên đất của mọi bản đồ (`crate::ground`, `ground.rs`), luật theo `catalog.ground`.
    pub ground: Arc<crate::ground::Ground>,
}

impl Shared {
    /// Server thật: hôm nay theo giờ Việt Nam, giới hạn mặc định (`Limits::default`).
    pub fn new(store: Arc<dyn Store>) -> Self {
        Self::with_today(store, Date::today_vn).with_limits(Limits::default())
    }

    pub fn with_today(store: Arc<dyn Store>, today: fn() -> Date) -> Self {
        let cpus = std::thread::available_parallelism().map_or(2, |n| n.get());
        let catalog = Catalog::builtin();
        Self {
            bosses: Arc::new(crate::boss::Bosses::new(&catalog, inventory::now_ms())),
            ground: Arc::new(crate::ground::Ground::new(catalog.ground.clone())),
            store,
            today,
            hashing: Arc::new(Semaphore::new(cpus)),
            catalog: Arc::new(catalog),
            layouts: Arc::new(Layouts::builtin()),
            walk_speed: movement::WALK_SPEED,
            mobs: Arc::new(Mobs::default()),
            next_conn: Arc::new(AtomicU64::new(1)),
            seed: None,
            presence: Arc::new(Presence::default()),
            // Test dựng Shared bằng hàm này: không giới hạn, trừ khi tự đặt bằng `with_limits`.
            limits: Arc::new(Guard::new(Limits::none())),
        }
    }

    pub fn with_limits(mut self, limits: Limits) -> Self {
        self.limits = Arc::new(Guard::new(limits));
        self
    }

    pub fn with_seed(mut self, seed: u64) -> Self {
        self.seed = Some(seed);
        self
    }

    pub fn with_walk_speed(mut self, speed: u32) -> Self {
        self.walk_speed = speed;
        self
    }

    pub fn with_layouts(mut self, layouts: Layouts) -> Self {
        self.layouts = Arc::new(layouts);
        self
    }

    pub fn with_catalog(mut self, catalog: Catalog) -> Self {
        self.bosses = Arc::new(crate::boss::Bosses::new(&catalog, inventory::now_ms()));
        self.ground = Arc::new(crate::ground::Ground::new(catalog.ground.clone()));
        self.catalog = Arc::new(catalog);
        self
    }
}

/// Nhận kết nối mãi mãi trên `listener`.
pub async fn serve(listener: TcpListener, shared: Shared) -> std::io::Result<()> {
    // Đồng hồ của boss thế giới: xuất hiện, tẩu thoát, phát máu chung, trả quà.
    tokio::spawn(boss::run(shared.clone()));
    // Dọn đồ trên đất hết hạn.
    tokio::spawn(ground::run(shared.clone()));
    // Chợ trời: món quá 24 giờ về hòm thư người bán.
    tokio::spawn(market::run(shared.clone()));
    loop {
        let (stream, peer) = listener.accept().await?;
        let _ = stream.set_nodelay(true);
        let shared = shared.clone();
        tokio::spawn(async move {
            let (mut r, mut w) = stream.into_split();
            // Giữ chỗ của IP tới khi kết nối đóng; IP đã đủ số kết nối thì báo Error rồi đóng ngay.
            let Some(_slot) = shared.limits.connect(peer.ip()) else {
                eprintln!("[{peer}] đóng: quá nhiều kết nối từ một IP");
                let _ = fail(&mut w, "Quá nhiều kết nối từ địa chỉ này").await;
                return;
            };
            // Task đọc gói: đọc trọn từng gói rồi chuyển sang vòng chính qua kênh.
            let (tx, rx) = mpsc::channel(32);
            let reader = tokio::spawn(async move {
                loop {
                    let f = read_frame(&mut r).await;
                    let stop = f.is_err();
                    if tx.send(f).await.is_err() || stop {
                        break;
                    }
                }
            });
            if let Err(reason) = handle(rx, &mut w, &shared, peer).await {
                eprintln!("[{peer}] đóng: {reason}");
            }
            reader.abort();
        });
    }
}

/// Gói đọc được (hoặc lỗi đọc), từ task đọc gói.
pub type Incoming = mpsc::Receiver<Result<protocol::Frame, FrameError>>;

/// Trạng thái của một kết nối.
#[derive(Default)]
struct Conn {
    /// Số thứ tự kết nối.
    id: u64,
    hello: bool,
    /// Tài khoản đã đăng nhập (hoặc vừa đăng ký) trên kết nối này.
    user: Option<String>,
    /// Nhân vật đã vào game trên kết nối này.
    character_id: Option<i64>,
    /// Vị trí server giữ cho nhân vật đó.
    pos: Option<Pos>,
    /// Trận đang đánh.
    fight: Option<Fight>,
    login_fails: u32,
    /// Phiên trong game (`presence`): có từ lúc EnterGame giữ được nhân vật tới lúc rời game.
    session: Option<presence::Session>,
    /// Phiên boss thế giới đã vào đánh: chờ phiên hết để kết thúc trận, nhận quà (`boss`).
    boss: Option<boss::Link>,
    /// Bộ sinh số cho may rủi ở Pháp sư (`smith`), tạo lúc cần.
    rng: Option<crate::rng::Rng>,
}

struct Fight {
    battle: Battle,
    /// Hết giờ lượt của người chơi (chỉ có khi tới lượt người chơi).
    deadline: Option<Instant>,
    /// Phiên boss thế giới (máu chung) của trận này; `None` với quái thường.
    boss: Option<u32>,
}

#[derive(Clone, Copy)]
struct Pos {
    map: u16,
    x: u16,
    y: u16,
    /// Lúc nhận Move gần nhất (để tính tốc độ).
    at: Instant,
    /// Đã đi mà chưa lưu vào database.
    dirty: bool,
    /// Trạng thái di chuyển (`movement::state`) và hướng nhìn (0 trái, 1 phải) client gửi gần nhất.
    state: u8,
    facing: u8,
    /// Chân lúc đứng hay ở thang gần nhất (giới hạn độ cao nhảy).
    ground_y: u16,
    /// Quãng còn được đi (tốc độ).
    budget: movement::Budget,
    /// Lúc bắt đầu nhảy (giới hạn thời gian ở trạng thái nhảy lên).
    jump_at: Option<Instant>,
}

impl Pos {
    /// Vừa tới `(map, x, y)` (vào game, qua cổng): đứng, quay phải.
    fn arrive(map: u16, x: u16, y: u16) -> Self {
        Self {
            map,
            x,
            y,
            at: Instant::now(),
            dirty: false,
            state: movement::state::STAND,
            facing: 1,
            ground_y: y,
            budget: movement::Budget::default(),
            jump_at: None,
        }
    }
}

/// Lưới để kiểm đi lại trên bản đồ `map`: chỉ khi cỡ lưới khớp cỡ bản đồ trong `world.toml` (bộ mẫu cho test có bản đồ
/// 1 khác cỡ M1 thì chỉ kiểm biên và tốc độ).
fn physics<'a>(cat: &Catalog, layouts: &'a Layouts, map: u16) -> Option<&'a MapLayout> {
    let m = cat.map(map)?;
    layouts
        .get(map)
        .filter(|l| l.size() == (m.width as u32, m.height as u32))
}

/// Đặt chân nhân vật xuống mặt đứng đầu tiên dưới chỗ đang đứng, như client lúc vào bản đồ.
fn land(cat: &Catalog, layouts: &Layouts, c: &mut Character) {
    if let Some(l) = physics(cat, layouts, c.map) {
        c.y = movement::drop_to_ground(l, c.x, c.y);
    }
}

/// Xử lý một kết nối tới khi client đóng, hết giờ chờ, hoặc gửi sai giao thức. Trả lý do đóng (để ghi log).
pub async fn handle<W>(
    mut rx: Incoming,
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
) -> Result<(), String>
where
    W: AsyncWrite + Unpin,
{
    let mut conn = Conn {
        id: shared.next_conn.fetch_add(1, Ordering::Relaxed),
        ..Conn::default()
    };
    let r = run(&mut rx, w, shared, peer, &mut conn).await;
    leave_game(shared, &mut conn, peer).await;
    r
}

/// Rời game: đang trong trận thì tính là bỏ chạy; lưu vị trí (nếu đã đi mà chưa lưu).
async fn leave_game(shared: &Shared, conn: &mut Conn, peer: SocketAddr) {
    fight::abandon(shared, conn, peer).await;
    if let (Some(id), Some(pos)) = (conn.character_id, conn.pos) {
        if pos.dirty {
            let r = shared
                .store
                .update_player(
                    id,
                    Box::new(move |p| {
                        let c = &mut p.character;
                        (c.map, c.x, c.y) = (pos.map, pos.x, pos.y);
                    }),
                )
                .await;
            if let Err(e) = r {
                eprintln!("[{peer}] không lưu được vị trí: {e:?}");
            }
        }
    }
    conn.character_id = None;
    conn.pos = None;
    // Bỏ phiên sau khi đã lưu: người cùng bản đồ thấy mình rời đi, kết nối đang chờ đẩy mình ra được đi tiếp.
    conn.session = None;
}

async fn run<W>(
    rx: &mut Incoming,
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    conn: &mut Conn,
) -> Result<(), String>
where
    W: AsyncWrite + Unpin,
{
    let mut idle_at = Instant::now() + IDLE;
    let mut bucket = Bucket::new(&shared.limits.limits, Instant::now());
    loop {
        // Vào trận, hết trận: báo người cùng bản đồ.
        presence::update(shared, conn, None);
        let turn_at = conn.fight.as_ref().and_then(|f| f.deadline);
        let wake = [turn_at, presence::due(conn)]
            .into_iter()
            .flatten()
            .fold(idle_at, Instant::min);
        let got = tokio::select! {
            // Gói của người khác trước gói mới của client: ghi ra trước khi xử lý tiếp.
            biased;
            ev = presence::next(&mut conn.session) => {
                presence::deliver(w, ev).await?;
                continue;
            }
            // Phiên boss thế giới vừa hết: trận đang đánh với boss kết thúc, nhận quà.
            _ = boss::ended(&mut conn.boss) => {
                fight::boss_over(w, shared, conn, peer).await?;
                continue;
            }
            got = rx.recv() => got,
            _ = tokio::time::sleep_until(wake.into()) => {
                let now = Instant::now();
                if now >= idle_at {
                    return Err("hết giờ chờ".into());
                }
                presence::flush(shared, conn, now);
                if turn_at.is_some_and(|t| now >= t) {
                    fight::turn_timeout(w, shared, conn, peer).await?;
                }
                continue;
            }
        };
        let frame = match got {
            None | Some(Err(FrameError::Closed)) => return Ok(()),
            Some(Err(FrameError::BadLength(n))) => {
                return fail(w, &format!("Độ dài gói sai: {n}")).await
            }
            Some(Err(FrameError::Io(e))) => return Err(e.to_string()),
            Some(Ok(f)) => f,
        };
        idle_at = Instant::now() + IDLE;
        if !bucket.take(Instant::now()) {
            return fail(w, "Gửi gói quá nhanh").await;
        }
        if !conn.hello && frame.opcode != c2s::HELLO {
            return fail(w, "Phải gửi Hello trước").await;
        }
        let in_game = matches!(
            frame.opcode,
            c2s::TALK_NPC
                | c2s::MOVE
                | c2s::USE_PORTAL
                | c2s::CHALLENGE
                | c2s::BATTLE_MOVE
                | c2s::FLEE
                | c2s::USE_ITEM
                | c2s::EQUIP
                | c2s::UNEQUIP
                | c2s::ADD_POINTS
                | c2s::OPEN_SHOP
                | c2s::BUY
                | c2s::SELL
                | c2s::LEARN_SKILL
                | c2s::BATTLE_SKILL
                | c2s::REPAIR
                | c2s::DROP_ITEM
                | c2s::SORT_BAG
                | c2s::CHAT
                | c2s::DAILY_MENU
                | c2s::DAILY_ACTION
                | c2s::BOSS_BOARD
                | c2s::PICK_UP
                | c2s::SMITH_UPGRADE..=c2s::LUONG_EXCHANGE
        ) || (c2s::MAIL_LIST..=c2s::MARKET_EXTEND).contains(&frame.opcode);
        let needs_login = in_game
            || matches!(
                frame.opcode,
                c2s::ENTER_GAME | c2s::CHARACTER_OPTIONS | c2s::CREATE_CHARACTER
            );
        if needs_login && conn.user.is_none() {
            return fail(w, "Chưa đăng nhập").await;
        }
        if in_game && conn.pos.is_none() {
            return fail(w, "Chưa vào game").await;
        }
        // Đang trong trận thì không đi lại, nói chuyện, qua cổng, vào game lại hay thách đấu con khác.
        let blocked_in_battle = matches!(
            frame.opcode,
            c2s::TALK_NPC
                | c2s::MOVE
                | c2s::USE_PORTAL
                | c2s::CHALLENGE
                | c2s::ENTER_GAME
                | c2s::EQUIP
                | c2s::UNEQUIP
                | c2s::ADD_POINTS
                | c2s::OPEN_SHOP
                | c2s::BUY
                | c2s::SELL
                | c2s::LEARN_SKILL
                | c2s::REPAIR
                | c2s::DROP_ITEM
                | c2s::SORT_BAG
                | c2s::DAILY_MENU
                | c2s::DAILY_ACTION
                | c2s::PICK_UP
                | c2s::SMITH_UPGRADE..=c2s::LUONG_EXCHANGE
        );
        if blocked_in_battle && conn.fight.is_some() {
            notice(w, "Đang trong trận").await?;
            continue;
        }
        let mut rd = Reader::new(&frame.payload);
        match frame.opcode {
            c2s::HELLO => {
                if rd.u16().filter(|_| rd.done()) != Some(PROTOCOL_VERSION) {
                    return fail(
                        w,
                        &format!(
                            "Phiên bản giao thức không hỗ trợ (server dùng {PROTOCOL_VERSION})"
                        ),
                    )
                    .await;
                }
                conn.hello = true;
                send(
                    w,
                    s2c::WELCOME,
                    &Writer::new()
                        .u16(PROTOCOL_VERSION)
                        .str(SERVER_NAME)
                        .into_bytes(),
                )
                .await?;
            }
            c2s::REGISTER => {
                let Some(form) = parse_register(&mut rd) else {
                    return fail(w, "Gói Register sai bố cục").await;
                };
                // Mỗi IP chỉ đăng ký được `registers_per_ip` tài khoản mỗi khoảng: báo như lỗi đăng ký, không đóng.
                let Some(ticket) = shared.limits.reserve_register(peer.ip(), Instant::now()) else {
                    let msg = "Địa chỉ này đã đăng ký quá nhiều tài khoản, hãy thử lại sau";
                    send(w, s2c::REGISTER_RESULT, &auth_body(&Err(msg.into()))).await?;
                    continue;
                };
                let result = accounts::register(
                    shared.store.as_ref(),
                    &shared.hashing,
                    form,
                    (shared.today)(),
                )
                .await;
                match &result {
                    Ok(_) => drop(ticket),
                    Err(_) => shared.limits.release_register(ticket),
                }
                if let Ok(a) = &result {
                    leave_game(shared, conn, peer).await;
                    conn.user = Some(a.username.clone());
                    eprintln!("[{peer}] đăng ký {}", a.username);
                }
                send(w, s2c::REGISTER_RESULT, &auth_body(&result)).await?;
            }
            c2s::LOGIN => {
                let (Some(user), Some(pass)) = (rd.str(), rd.str()) else {
                    return fail(w, "Gói Login sai bố cục").await;
                };
                if !rd.done() {
                    return fail(w, "Gói Login sai bố cục").await;
                }
                let result =
                    accounts::login(shared.store.as_ref(), &shared.hashing, &user, &pass).await;
                match &result {
                    Ok(a) => {
                        leave_game(shared, conn, peer).await;
                        conn.user = Some(a.username.clone());
                        eprintln!("[{peer}] đăng nhập {}", a.username);
                    }
                    Err(_) => conn.login_fails += 1,
                }
                send(w, s2c::LOGIN_RESULT, &auth_body(&result)).await?;
                if conn.login_fails >= MAX_LOGIN_FAILS {
                    return fail(w, "Sai mật khẩu quá nhiều lần").await;
                }
            }
            c2s::PING => {
                let Some(token) = rd.u32().filter(|_| rd.done()) else {
                    return fail(w, "Gói Ping sai bố cục").await;
                };
                send(w, s2c::PONG, &Writer::new().u32(token).into_bytes()).await?;
            }
            c2s::ENTER_GAME => {
                if !rd.done() {
                    return fail(w, "Gói EnterGame sai bố cục").await;
                }
                leave_game(shared, conn, peer).await;
                let user = conn.user.clone().unwrap_or_default();
                let found = match shared.store.character(&user).await {
                    Ok(found) => found,
                    Err(e) => {
                        eprintln!("[{peer}] lỗi database: {e:?}");
                        return fail(w, SERVER_ERROR).await;
                    }
                };
                let Some(c) = found else {
                    send(w, s2c::ENTER_RESULT, &[0]).await?;
                    continue;
                };
                // Mỗi nhân vật một kết nối: kết nối khác đang trong game với nhân vật này thì bị đẩy ra; chờ nó lưu
                // xong rồi mới đọc nhân vật bên dưới.
                if !presence::claim(shared, conn, c.id).await {
                    return fail(w, presence::BUSY).await;
                }
                // Vào game: nhận các nhiệm vụ đủ điều kiện, rồi gửi đủ nhân vật, túi, nhiệm vụ.
                let cat = shared.catalog.as_ref();
                let layouts = shared.layouts.as_ref();
                let mut out = Outcome::default();
                let mut snap = None;
                let r = shared
                    .store
                    .update_player(
                        c.id,
                        Box::new(|p| {
                            // Độ bền theo dữ liệu hiện tại (món có từ trước migration 0008 thì đầy).
                            items::normalize(cat, p);
                            // Bản đồ bị xoá khỏi dữ liệu, hoặc nhỏ lại: đưa về chỗ xuất hiện.
                            let c = &mut p.character;
                            if !cat.inside(c.map, c.x, c.y) {
                                let s = cat.start;
                                (c.map, c.x, c.y) = (s.map, s.x, s.y);
                            }
                            land(cat, layouts, c);
                            // Công thức chỉ số, bảng EXP hay đồ đổi: lên cấp nếu EXP đã đủ, HP không vượt mức
                            // tối đa mới.
                            if characters::gain_exp(c, 0, cat) > 0 {
                                stats::refill(cat, p);
                            }
                            stats::clamp(cat, p);
                            quests::refresh(cat, p, &mut out);
                            snap = Some(p.clone());
                        }),
                    )
                    .await;
                let Some(p) = snap.filter(|_| r.is_ok()) else {
                    eprintln!("[{peer}] lỗi database: {r:?}");
                    return fail(w, SERVER_ERROR).await;
                };
                conn.character_id = Some(c.id);
                let c = &p.character;
                conn.pos = Some(Pos::arrive(c.map, c.x, c.y));
                send(w, s2c::ENTER_RESULT, &[1]).await?;
                send(w, s2c::CHARACTER_INFO, &info_body(cat, &p)).await?;
                send(w, s2c::MAP, &map_body(cat, &shared.layouts, &p.character)).await?;
                fight::send_mobs(w, shared, p.character.map).await?;
                presence::enter_map(w, shared, conn, &p).await?;
                ground::send_list(w, shared, p.character.map).await?;
                send(w, s2c::BAG, &bag_body(cat, &p.bag)).await?;
                send(w, s2c::EQUIPMENT, &equipment_body(cat, &p)).await?;
                send(w, s2c::SKILLS, &skills_body(cat, &p)).await?;
                send(w, s2c::QUESTS, &quests_body(cat, &p)).await?;
                send(
                    w,
                    s2c::EFFECTS,
                    &effects_body(&p.character, inventory::now_ms()),
                )
                .await?;
                send(w, s2c::DURABILITY, &durability_body(cat, &p)).await?;
                // Nhiệm vụ ngày đang giữ (không giữ thì không gửi gì).
                if let Some(q) = p.daily.quest {
                    let body = daily::news_body(cat, &daily::News::Quest(q));
                    send(w, s2c::DAILY_QUEST, &body).await?;
                }
                send_outcome(w, cat, &p, &out, false).await?;
                // Còn thư chưa đọc thì MailUnread (chấm đỏ của nút Thư); không có thì không gửi gì.
                mail::send_unread(w, shared, c.id, peer, false).await?;
                eprintln!("[{peer}] {user} vào game với {}", c.name);
            }
            c2s::TALK_NPC => {
                let Some(npc) = rd.u32().filter(|_| rd.done()) else {
                    return fail(w, "Gói TalkNpc sai bố cục").await;
                };
                if let Some((p, out)) = act(w, shared, conn, peer, |cat, p, out| {
                    quests::talk(cat, p, npc, out)
                })
                .await?
                {
                    send_outcome(w, &shared.catalog, &p, &out, true).await?;
                    if let Some((_, mob)) = out.duel {
                        fight::duel(w, shared, conn, peer, &p, mob).await?;
                    }
                }
            }
            c2s::MOVE => {
                let (Some(x), Some(y)) = (rd.u16(), rd.u16()) else {
                    return fail(w, "Gói Move sai bố cục").await;
                };
                // Bản mới: `u8 trạng thái, u8 hướng`. Bản cũ chỉ có x, y: đi ngang là chạy, không thì đứng.
                let (state, facing) = match (rd.u8(), rd.u8()) {
                    (Some(st), Some(f)) if movement::state::valid(st) && f <= 1 => (st, Some(f)),
                    (None, None) => (movement::state::RUN, None),
                    _ => return fail(w, "Gói Move sai bố cục").await,
                };
                if !rd.done() {
                    return fail(w, "Gói Move sai bố cục").await;
                }
                let Some(pos) = conn.pos.as_mut() else {
                    return fail(w, "Chưa vào game").await;
                };
                let state = if facing.is_none() && x == pos.x {
                    movement::state::STAND
                } else {
                    state
                };
                let facing = facing.unwrap_or(match x.cmp(&pos.x) {
                    std::cmp::Ordering::Less => 0,
                    std::cmp::Ordering::Greater => 1,
                    std::cmp::Ordering::Equal => pos.facing,
                });
                let now = Instant::now();
                let layout = physics(&shared.catalog, &shared.layouts, pos.map);
                // Client đứng ở đáy bản đồ là y = cao; toạ độ hợp lệ là 0..cao.
                let y = match (layout, shared.catalog.map(pos.map)) {
                    (Some(_), Some(m)) if y == m.height => y - 1,
                    _ => y,
                };
                let from = movement::Spot {
                    x: pos.x,
                    y: pos.y,
                    state: pos.state,
                };
                let to = movement::Spot { x, y, state };
                // Nhảy lên kéo dài tối đa 16 tick (0,64 s); rơi rồi nhảy là đã chạm đất ở giữa hai gói.
                let jump_at = match state {
                    movement::state::JUMP if pos.state == movement::state::JUMP => pos.jump_at,
                    movement::state::JUMP => Some(now),
                    _ => None,
                };
                // Thời gian từ gói trước đổ vào thùng quãng đi, nhận hay không cũng vậy.
                pos.budget.fill(now - pos.at, shared.walk_speed);
                pos.at = now;
                let ok = shared.catalog.inside(pos.map, x, y)
                    && jump_at.is_none_or(|t| now - t <= movement::JUMP_TIME)
                    && layout.is_none_or(|l| movement::check(l, from, pos.ground_y, to).is_ok())
                    && pos.budget.spend((pos.x, pos.y), (x, y));
                if ok {
                    (pos.x, pos.y, pos.dirty) = (x, y, true);
                    (pos.state, pos.facing, pos.jump_at) = (state, facing, jump_at);
                    if movement::state::grounded(state)
                        || movement::state::ladder(state)
                        || layout.is_some_and(|l| movement::standing(l, x, y))
                    {
                        pos.ground_y = y;
                    }
                    presence::moved(shared, conn, x, y, state, facing, now);
                } else {
                    // Giữ vị trí cũ và báo client quay về đó.
                    send(
                        w,
                        s2c::POSITION,
                        &Writer::new().u16(pos.x).u16(pos.y).into_bytes(),
                    )
                    .await?;
                }
            }
            c2s::USE_PORTAL => {
                let Some(id) = rd.u32().filter(|_| rd.done()) else {
                    return fail(w, "Gói UsePortal sai bố cục").await;
                };
                if let Some((p, out)) = act(w, shared, conn, peer, |cat, p, out| {
                    use_portal(cat, p, id, out)
                })
                .await?
                {
                    send(
                        w,
                        s2c::MAP,
                        &map_body(&shared.catalog, &shared.layouts, &p.character),
                    )
                    .await?;
                    fight::send_mobs(w, shared, p.character.map).await?;
                    presence::enter_map(w, shared, conn, &p).await?;
                    ground::send_list(w, shared, p.character.map).await?;
                    send_outcome(w, &shared.catalog, &p, &out, true).await?;
                }
            }
            c2s::CHALLENGE => {
                let Some(spawn) = rd.u32().filter(|_| rd.done()) else {
                    return fail(w, "Gói Challenge sai bố cục").await;
                };
                fight::challenge(w, shared, conn, peer, spawn).await?;
            }
            c2s::BATTLE_MOVE => {
                let cells = (rd.u8(), rd.u8(), rd.u8(), rd.u8());
                let (Some(r1), Some(c1), Some(r2), Some(c2)) = cells else {
                    return fail(w, "Gói BattleMove sai bố cục").await;
                };
                if !rd.done() {
                    return fail(w, "Gói BattleMove sai bố cục").await;
                }
                let mv =
                    crate::match3::Move::new(r1 as usize, c1 as usize, r2 as usize, c2 as usize);
                fight::player_move(w, shared, conn, peer, mv).await?;
            }
            c2s::FLEE => {
                if !rd.done() {
                    return fail(w, "Gói Flee sai bố cục").await;
                }
                fight::flee(w, shared, conn, peer).await?;
            }
            c2s::USE_ITEM => {
                let Some(slot) = rd.u8().filter(|_| rd.done()) else {
                    return fail(w, "Gói UseItem sai bố cục").await;
                };
                if conn.fight.is_some() {
                    fight::use_item(w, shared, conn, peer, slot).await?;
                } else {
                    plain(w, shared, conn, peer, |cat, p, out| {
                        inventory::use_item(cat, p, slot, out)
                    })
                    .await?;
                }
            }
            c2s::EQUIP | c2s::UNEQUIP => {
                let Some(slot) = rd.u8().filter(|_| rd.done()) else {
                    return fail(w, "Gói Equip/Unequip sai bố cục").await;
                };
                let on = frame.opcode == c2s::EQUIP;
                plain(w, shared, conn, peer, |cat, p, out| {
                    if on {
                        inventory::equip(cat, p, slot, out)
                    } else {
                        inventory::unequip(cat, p, slot, out)
                    }
                })
                .await?;
            }
            c2s::ADD_POINTS => {
                let (Some(stat), Some(count)) = (rd.u8(), rd.u16()) else {
                    return fail(w, "Gói AddPoints sai bố cục").await;
                };
                if !rd.done() {
                    return fail(w, "Gói AddPoints sai bố cục").await;
                }
                plain(w, shared, conn, peer, |cat, p, out| {
                    inventory::add_points(p, stat, count, out)?;
                    quests::added_points(cat, p, out);
                    Ok(())
                })
                .await?;
            }
            c2s::OPEN_SHOP | c2s::BUY => {
                smith::shop(w, shared, conn, peer, frame.opcode, &frame.payload).await?;
            }
            c2s::SMITH_UPGRADE..=c2s::LUONG_EXCHANGE => {
                smith::handle(w, shared, conn, peer, frame.opcode, &frame.payload).await?;
            }
            c2s::SELL => {
                let (Some(npc), Some(slot), Some(qty)) = (rd.u32(), rd.u8(), rd.u16()) else {
                    return fail(w, "Gói Sell sai bố cục").await;
                };
                if !rd.done() {
                    return fail(w, "Gói Sell sai bố cục").await;
                }
                plain(w, shared, conn, peer, |cat, p, out| {
                    inventory::sell(cat, p, npc, slot, qty, out)
                })
                .await?;
            }
            c2s::LEARN_SKILL => {
                let Some(skill) = rd.u32().filter(|_| rd.done()) else {
                    return fail(w, "Gói LearnSkill sai bố cục").await;
                };
                plain(w, shared, conn, peer, |cat, p, out| {
                    inventory::learn_skill(cat, p, skill, out)?;
                    quests::learned_skill(cat, p, out);
                    Ok(())
                })
                .await?;
            }
            c2s::BATTLE_SKILL => {
                let Some(skill) = rd.u32().filter(|_| rd.done()) else {
                    return fail(w, "Gói BattleSkill sai bố cục").await;
                };
                fight::cast(w, shared, conn, peer, skill).await?;
            }
            c2s::CHAT => {
                let (Some(channel), Some(text)) = (rd.u8(), rd.str()) else {
                    return fail(w, "Gói Chat sai bố cục").await;
                };
                if !rd.done() {
                    return fail(w, "Gói Chat sai bố cục").await;
                }
                presence::chat(w, shared, conn, channel, &text).await?;
            }
            c2s::DAILY_MENU => {
                let Some(npc) = rd.u32().filter(|_| rd.done()) else {
                    return fail(w, "Gói DailyMenu sai bố cục").await;
                };
                let today = (shared.today)();
                let mut menu = None;
                act(w, shared, conn, peer, |cat, p, _| {
                    menu = Some(daily::menu(cat, p, npc, today)?);
                    Ok(())
                })
                .await?;
                if let Some(m) = menu {
                    let body = daily::menu_body(&shared.catalog, &m);
                    send(w, s2c::DAILY_MENU, &body).await?;
                }
            }
            c2s::DAILY_ACTION => {
                let (Some(npc), Some(action)) = (rd.u32(), rd.u8()) else {
                    return fail(w, "Gói DailyAction sai bố cục").await;
                };
                if !rd.done() {
                    return fail(w, "Gói DailyAction sai bố cục").await;
                }
                let today = (shared.today)();
                plain(w, shared, conn, peer, |cat, p, out| {
                    daily::act(cat, p, npc, action, today, out)
                })
                .await?;
            }
            c2s::REPAIR => {
                let (Some(place), Some(slot)) = (rd.u8(), rd.u8()) else {
                    return fail(w, "Gói Repair sai bố cục").await;
                };
                if !rd.done() {
                    return fail(w, "Gói Repair sai bố cục").await;
                }
                plain(w, shared, conn, peer, |cat, p, out| {
                    inventory::repair(cat, p, place, slot, out)
                })
                .await?;
            }
            c2s::DROP_ITEM => {
                let Some(slot) = rd.u8().filter(|_| rd.done()) else {
                    return fail(w, "Gói DropItem sai bố cục").await;
                };
                plain(w, shared, conn, peer, |cat, p, out| {
                    inventory::drop_item(cat, p, slot, out)
                })
                .await?;
            }
            c2s::SORT_BAG => {
                if !rd.done() {
                    return fail(w, "Gói SortBag sai bố cục").await;
                }
                plain(w, shared, conn, peer, |_, p, out| {
                    inventory::sort_bag(p, out)
                })
                .await?;
            }
            c2s::BOSS_BOARD => {
                let Some(spawn) = rd.u32().filter(|_| rd.done()) else {
                    return fail(w, "Gói BossBoard sai bố cục").await;
                };
                boss::board(w, shared, conn, spawn).await?;
            }
            // Hòm thư (80–89) và Chợ trời (90–99): `server/mail.rs`, `server/market.rs`.
            c2s::MAIL_LIST..=c2s::MAIL_DELETE_SPENT => {
                mail::packet(w, shared, conn, peer, frame.opcode, &frame.payload).await?;
            }
            c2s::MARKET_OPEN..=c2s::MARKET_EXTEND => {
                market::packet(w, shared, conn, peer, frame.opcode, &frame.payload).await?;
            }
            c2s::PICK_UP => {
                let Some(id) = rd.u64().filter(|_| rd.done()) else {
                    return fail(w, "Gói PickUp sai bố cục").await;
                };
                ground::pick_up(w, shared, conn, peer, id).await?;
            }
            c2s::CHARACTER_OPTIONS => {
                if !rd.done() {
                    return fail(w, "Gói CharacterOptions sai bố cục").await;
                }
                send(w, s2c::CHARACTER_OPTIONS, &options_body()).await?;
            }
            c2s::CREATE_CHARACTER => {
                let Some((name, appearance)) = parse_create(&mut rd) else {
                    return fail(w, "Gói CreateCharacter sai bố cục").await;
                };
                let user = conn.user.clone().unwrap_or_default();
                let result = characters::create(
                    shared.store.as_ref(),
                    &shared.catalog,
                    &user,
                    &name,
                    appearance,
                )
                .await;
                if let Ok(c) = &result {
                    eprintln!("[{peer}] {user} tạo nhân vật {}", c.name);
                }
                let body = match &result {
                    Ok(c) => character(Writer::new().u8(1), c).into_bytes(),
                    Err(e) => Writer::new().u8(0).str(e).into_bytes(),
                };
                send(w, s2c::CREATE_RESULT, &body).await?;
            }
            other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
        }
    }
}

/// Chạy một thao tác của người chơi trong `Store::update_player`: đặt vị trí server đang giữ vào nhân vật, chạy
/// `f`, lưu (cả vị trí). `f` từ chối thì bỏ thay đổi của nó, gửi Notice với câu từ chối và trả `None`.
async fn act<W, F>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    f: F,
) -> Result<Option<(Player, Outcome)>, String>
where
    W: AsyncWrite + Unpin,
    F: FnOnce(&Catalog, &mut Player, &mut Outcome) -> Result<(), String> + Send,
{
    let (Some(id), Some(pos)) = (conn.character_id, conn.pos) else {
        return fail(w, "Chưa vào game").await.map(|()| None);
    };
    let cat = shared.catalog.as_ref();
    let layouts = shared.layouts.as_ref();
    let mut out = Outcome::default();
    let mut snap: Option<Player> = None;
    let mut refused = None;
    let r = shared
        .store
        .update_player(
            id,
            Box::new(|p| {
                let c = &mut p.character;
                (c.map, c.x, c.y) = (pos.map, pos.x, pos.y);
                // Từ chối thì bỏ mọi thay đổi `f` đã làm, chỉ lưu vị trí.
                let before = p.clone();
                if let Err(e) = f(cat, p, &mut out) {
                    *p = before;
                    out = Outcome::default();
                    refused = Some(e);
                } else if out.bag_changed {
                    out.bag_before = Some(before.bag);
                }
                // Qua cổng (đổi bản đồ hay chỗ đứng): chân xuống mặt đứng như client.
                let c = &mut p.character;
                if (c.map, c.x, c.y) != (pos.map, pos.x, pos.y) {
                    land(cat, layouts, c);
                }
                snap = Some(p.clone());
            }),
        )
        .await;
    let Some(p) = snap.filter(|_| r.is_ok()) else {
        eprintln!("[{peer}] lỗi database: {r:?}");
        return fail(w, SERVER_ERROR).await.map(|()| None);
    };
    let c = &p.character;
    let moved = (c.map, c.x, c.y) != (pos.map, pos.x, pos.y);
    conn.pos = Some(if moved {
        Pos::arrive(c.map, c.x, c.y)
    } else {
        Pos {
            dirty: false,
            ..pos
        }
    });
    // Lên cấp (sau trận, nhiệm vụ): báo người cùng bản đồ.
    presence::update(shared, conn, Some(c.level));
    if let Some(e) = refused {
        notice(w, &e).await?;
        return Ok(None);
    }
    Ok(Some((p, out)))
}

/// Thao tác thường (không cần gói riêng): chạy trong `act`, xong thì gửi các gói đổi.
async fn plain<W, F>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    f: F,
) -> Result<(), String>
where
    W: AsyncWrite + Unpin,
    F: FnOnce(&Catalog, &mut Player, &mut Outcome) -> Result<(), String> + Send,
{
    if let Some((p, out)) = act(w, shared, conn, peer, f).await? {
        send_outcome(w, &shared.catalog, &p, &out, true).await?;
    }
    Ok(())
}

async fn notice<W: AsyncWrite + Unpin>(w: &mut W, text: &str) -> Result<(), String> {
    send(w, s2c::NOTICE, &Writer::new().str(text).into_bytes()).await
}

/// Qua cổng `id`: phải đứng gần cổng (`PORTAL_RANGE`) và đủ cấp.
fn use_portal(cat: &Catalog, p: &mut Player, id: u32, out: &mut Outcome) -> Result<(), String> {
    let portal = cat
        .portal(id)
        .ok_or_else(|| format!("Không có cổng {id}"))?;
    let c = &p.character;
    if portal.map != c.map || !near(c.x, c.y, portal.x, portal.y, PORTAL_RANGE) {
        return Err(format!("Hãy lại gần {} để đi qua", portal.name));
    }
    if c.level < portal.min_level {
        return Err(format!(
            "Cần đạt cấp {} để đi qua {}",
            portal.min_level, portal.name
        ));
    }
    quests::entered_map(cat, p, portal.to_map, portal.to_x, portal.to_y, out);
    Ok(())
}

/// Map: `u16 mã, str tên, u16 rộng, u16 cao, u16 x, u16 y` (vị trí nhân vật), `u16 số NPC`, mỗi NPC:
/// `u32 mã, str tên, u16 x, u16 y`, rồi `u16 số cổng`, mỗi cổng: `u32 mã, str tên, u16 x, u16 y`.
/// Gói Map: bản đồ, chỗ đứng, NPC, cổng, rồi `u8` có lưới hay không và lưới (`MapLayout::write`): client vẽ bản đồ
/// hoàn toàn từ gói này, chỉ giữ ảnh tileset và ảnh nền.
fn map_body(cat: &Catalog, layouts: &Layouts, c: &Character) -> Vec<u8> {
    let (name, width, height) = cat.map(c.map).map_or((String::new(), 0, 0), |m| {
        (m.name.clone(), m.width, m.height)
    });
    let npcs: Vec<_> = cat.npcs.iter().filter(|n| n.map == c.map).collect();
    let portals: Vec<_> = cat.portals.iter().filter(|p| p.map == c.map).collect();
    let mut w = Writer::new()
        .u16(c.map)
        .str(&name)
        .u16(width)
        .u16(height)
        .u16(c.x)
        .u16(c.y)
        .u16(npcs.len() as u16);
    for n in npcs {
        w = w.u32(n.id).str(&n.name).u16(n.x).u16(n.y);
    }
    w = w.u16(portals.len() as u16);
    for p in portals {
        w = w.u32(p.id).str(&p.name).u16(p.x).u16(p.y);
    }
    match layouts.get(c.map) {
        Some(layout) => layout.write(w.u8(1)).into_bytes(),
        None => w.u8(0).into_bytes(),
    }
}

fn parse_register(rd: &mut Reader) -> Option<RegisterForm> {
    let form = RegisterForm {
        username: rd.str()?,
        password: rd.str()?,
        confirm: rd.str()?,
        full_name: rd.str()?,
        birth_date: rd.str()?,
        phone: rd.str()?,
    };
    rd.done().then_some(form)
}

fn parse_create(rd: &mut Reader) -> Option<(String, Appearance)> {
    let name = rd.str()?;
    let mut a = [0u8; 6];
    for v in a.iter_mut() {
        *v = rd.u8()?;
    }
    rd.done().then_some((name, a))
}

/// `u8 1, str tên tài khoản, str họ tên` khi thành công; `u8 0, str câu báo lỗi` khi không.
fn auth_body(r: &AuthResult) -> Vec<u8> {
    match r {
        Ok(Account {
            username,
            full_name,
            ..
        }) => Writer::new()
            .u8(1)
            .str(username)
            .str(full_name)
            .into_bytes(),
        Err(e) => Writer::new().u8(0).str(e).into_bytes(),
    }
}

/// Khối nhân vật: `str tên, u8 mã hệ, u16 cấp, u8×6 lựa chọn`.
fn character(w: Writer, c: &Character) -> Writer {
    let w = w.str(&c.name).u8(c.element).u16(c.level);
    c.appearance.iter().fold(w, |w, &v| w.u8(v))
}

/// CharacterInfo: khối nhân vật, rồi `u64 exp, u64 exp lên cấp, u32 hp, u32 hp tối đa, u64 xu, u16 bản đồ, u16 x,
/// u16 y, u32 điểm tiềm năng còn, u16 × 4 điểm đã cộng, u32 điểm kỹ năng, u32 × 4 tiềm năng (đã gồm khởi đầu của
/// hệ, cấp và đồ), u32 tấn công, u32 P.Thủ, u32 chính xác, u32 né tránh, u32 chí mạng (%)`. Tiềm năng theo thứ tự
/// Cường Lực, Thân Pháp, Nội Lực, Thể Lực.
fn info_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let c = &p.character;
    let st = stats::of(cat, p);
    let w = character(Writer::new(), c)
        .u64(c.exp)
        .u64(cat.exp_to_next(c.level))
        .u32(c.hp)
        .u32(st.max_hp)
        .u64(c.xu)
        .u16(c.map)
        .u16(c.x)
        .u16(c.y)
        .u32(c.points);
    let w = c.alloc.iter().fold(w, |w, &v| w.u16(v)).u32(c.skill_points);
    st.potentials
        .iter()
        .fold(w, |w, &v| w.u32(v))
        .u32(st.attack)
        .u32(st.defense)
        .u32(st.accuracy)
        .u32(st.evasion)
        .u32(st.crit)
        .u64(c.xu_khoa)
        .u64(c.luong)
        .into_bytes()
}

/// Thuộc tính riêng của một món, cuối bản ghi món trong Bag, BagSlots, Equipment: `u8 khoá (1 khoá giao dịch),
/// u8 cấp cường hoá, u8 hệ (1 Hỏa, 2 Lôi, 4 Thủy, 0 không), u8 phẩm chất (0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi)`.
fn traits(w: Writer, locked: bool, plus: u8, element: u8, quality: u8) -> Writer {
    w.u8(locked as u8).u8(plus).u8(element).u8(quality)
}

/// Equipment: `u8 n`; mỗi món: `u8 ô (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền), u32 mã, str tên`, rồi
/// thuộc tính riêng (`traits`).
fn equipment_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    p.equipment
        .iter()
        .fold(Writer::new().u8(p.equipment.len() as u8), |w, e| {
            let w = w.u8(e.slot).u32(e.item_id).str(&cat.item_name(e.item_id));
            traits(w, e.locked, e.plus, e.element, e.quality)
        })
        .into_bytes()
}

/// Skills: cây kỹ năng của hệ nhân vật. `u16 n`; mỗi kỹ năng: `u32 mã, str tên, u32 kỹ năng phải học trước (0 không
/// cần), u8 cấp đã học (0 là chưa), u8 cấp tối đa, u16 cấp nhân vật cần cho cấp sau, u8 điểm kỹ năng cho cấp sau (hai
/// số 0 khi đã tối đa), u32 nội lực tốn, u32 sát thương K, u8 dùng được trong trận, str mô tả, str mô tả cấp sau
/// (rỗng khi đã tối đa)`. Nội lực, K, mô tả ở cấp đã học; chưa học thì ở cấp 1. Mô tả đúng chữ game gốc.
fn skills_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let mine: Vec<_> = cat
        .skills
        .iter()
        .filter(|k| k.fits(p.character.element))
        .collect();
    let mut w = Writer::new().u16(mine.len() as u16);
    for k in mine {
        let lv = p
            .skills
            .iter()
            .find(|s| s.skill_id == k.id)
            .map_or(0, |s| s.level);
        let at = lv.max(1);
        let next = (lv < k.max_level).then_some(lv + 1);
        w = w
            .u32(k.id)
            .str(&k.name)
            .u32(k.requires.unwrap_or(0))
            .u8(lv)
            .u8(k.max_level)
            .u16(next.map_or(0, |n| k.level.at(n)))
            .u8(next.map_or(0, |n| k.points.at(n).min(u8::MAX as u32) as u8))
            .u32(k.mp.at(at))
            .u32(k.damage.at(at))
            .u8(k.usable() as u8)
            .str(&k.describe(at))
            .str(&next.map_or(String::new(), |n| k.describe(n)));
    }
    w.into_bytes()
}

/// Bag: `u8 sức chứa, u8 số ô có đồ`, mỗi ô: `u8 ô, u32 mã vật phẩm, str tên, u16 số lượng`.
fn bag_body(cat: &Catalog, bag: &[BagItem]) -> Vec<u8> {
    let w = Writer::new().u8(BAG_CAPACITY).u8(bag.len() as u8);
    bag.iter()
        .fold(w, |w, it| bag_item(cat, w.u8(it.slot), it))
        .into_bytes()
}

/// Phần sau số ô của một món trong túi: `u32 mã, str tên, u16 số lượng`, rồi thuộc tính riêng (`traits`).
fn bag_item(cat: &Catalog, w: Writer, it: &BagItem) -> Writer {
    let w = w
        .u32(it.item_id)
        .str(&cat.item_name(it.item_id))
        .u16(it.qty);
    traits(w, it.locked, it.plus, it.element, it.quality)
}

/// Đổi tới bấy nhiêu ô thì gửi BagSlots, nhiều hơn thì gửi lại cả túi.
const BAG_SLOTS_MAX: usize = 8;

/// BagSlots: `u8 n`; mỗi ô: `u8 ô, u8 có đồ`, có đồ thì tiếp như một món của Bag (`bag_item`). Ô không có đồ là ô
/// vừa trống.
fn bag_slots_body(cat: &Catalog, slots: &[(u8, Option<BagItem>)]) -> Vec<u8> {
    slots
        .iter()
        .fold(Writer::new().u8(slots.len() as u8), |w, (slot, it)| {
            let w = w.u8(*slot);
            match it {
                Some(it) => bag_item(cat, w.u8(1), it),
                None => w.u8(0),
            }
        })
        .into_bytes()
}

/// Gửi túi sau một lần đổi: chỉ các ô đổi (BagSlots) khi biết túi trước và đổi ít ô, không thì cả túi (Bag).
async fn send_bag<W: AsyncWrite + Unpin>(
    w: &mut W,
    cat: &Catalog,
    before: Option<&[BagItem]>,
    bag: &[BagItem],
) -> Result<(), String> {
    if let Some(old) = before {
        let slots = items::changed_slots(old, bag);
        if slots.len() <= BAG_SLOTS_MAX {
            if !slots.is_empty() {
                send(w, s2c::BAG_SLOTS, &bag_slots_body(cat, &slots)).await?;
            }
            return Ok(());
        }
    }
    send(w, s2c::BAG, &bag_body(cat, bag)).await
}

/// Effects: hiệu ứng có hạn giờ đang có. `u8 n`; mỗi hiệu ứng: `u8 loại (1 x2 EXP), u16 phần trăm (200 là ×2),
/// u64 ms còn lại` (như `"ef7"`, tỉ lệ 200000 trong đuôi `s2c/9` của game gốc). Giờ trôi cả lúc offline.
fn effects_body(c: &Character, now: u64) -> Vec<u8> {
    let left = inventory::exp_x2_left(c, now);
    if left == 0 {
        return vec![0];
    }
    Writer::new()
        .u8(1)
        .u8(1)
        .u16((inventory::EXP_X2 * 100) as u16)
        .u64(left)
        .into_bytes()
}

/// Durability: độ bền mọi món có độ bền, đang mặc trước rồi trong túi. `u8 n`; mỗi món: `u8 nơi (0 đang mặc, 1 túi),
/// u8 ô, u32 độ bền, u32 độ bền tối đa` (như `s2c/36` của game gốc, thêm tối đa). Độ bền 0 là hỏng.
fn durability_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let rows: Vec<(u8, u8, u32, u32)> = p
        .equipment
        .iter()
        .map(|e| (0, e.slot, e.item_id, e.durability))
        .chain(p.bag.iter().map(|b| (1, b.slot, b.item_id, b.durability)))
        .filter_map(|(place, slot, item, d)| {
            let max = cat.max_durability(item);
            (max > 0).then_some((place, slot, d, max))
        })
        .collect();
    rows.iter()
        .fold(
            Writer::new().u8(rows.len() as u8),
            |w, &(place, slot, d, max)| w.u8(place).u8(slot).u32(d).u32(max),
        )
        .into_bytes()
}

/// Quests: các nhiệm vụ đang làm. `u16 số nhiệm vụ`; mỗi nhiệm vụ: `u32 mã, str tên, str mô tả, u8 bước đang làm,
/// u32 tiến độ, u8 số bước`, mỗi bước: `str nội dung, u32 cần`. Bước đang làm bằng số bước là chờ nhận thưởng.
fn quests_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let active: Vec<_> = p
        .quests
        .iter()
        .filter(|q| !q.done)
        .filter_map(|q| Some((q, cat.quest(q.quest_id)?)))
        .collect();
    let mut w = Writer::new().u16(active.len() as u16);
    for (q, def) in active {
        w = w
            .u32(def.id)
            .str(&def.name)
            .str(&def.description)
            .u8(q.step)
            .u32(q.progress)
            .u8(def.steps.len() as u8);
        w = def
            .steps
            .iter()
            .fold(w, |w, s| w.str(s.text()).u32(s.need()));
    }
    w.into_bytes()
}

/// Gửi các gói cho việc đã xảy ra: lời NPC (`u32 mã NPC, str tên NPC, str lời`), nhiệm vụ xong
/// (`u32 mã, str tên, u8 n, n × str phần thưởng`), thông báo (`str`), rồi CharacterInfo, Bag, Quests nếu đổi.
/// Lúc vào game (`resend = false`) ba gói sau đã gửi rồi nên không gửi lại.
async fn send_outcome<W: AsyncWrite + Unpin>(
    w: &mut W,
    cat: &Catalog,
    p: &Player,
    out: &Outcome,
    resend: bool,
) -> Result<(), String> {
    for (npc, text) in &out.says {
        let name = cat.npc(*npc).map_or("", |n| n.name.as_str());
        let body = Writer::new().u32(*npc).str(name).str(text).into_bytes();
        send(w, s2c::NPC_SAY, &body).await?;
    }
    for (id, lines) in &out.completed {
        let name = cat.quest(*id).map_or("", |q| q.name.as_str());
        let body = lines
            .iter()
            .fold(
                Writer::new().u32(*id).str(name).u8(lines.len() as u8),
                |w, l| w.str(l),
            )
            .into_bytes();
        send(w, s2c::QUEST_DONE, &body).await?;
    }
    for n in &out.notices {
        send(w, s2c::NOTICE, &Writer::new().str(n).into_bytes()).await?;
    }
    for d in &out.daily {
        send(w, s2c::DAILY_QUEST, &daily::news_body(cat, d)).await?;
    }
    if resend {
        if out.character_changed {
            send(w, s2c::CHARACTER_INFO, &info_body(cat, p)).await?;
        }
        if out.bag_changed {
            send_bag(w, cat, out.bag_before.as_deref(), &p.bag).await?;
        }
        if out.equipment_changed {
            send(w, s2c::EQUIPMENT, &equipment_body(cat, p)).await?;
        }
        if out.skills_changed {
            send(w, s2c::SKILLS, &skills_body(cat, p)).await?;
        }
        if out.quests_changed {
            send(w, s2c::QUESTS, &quests_body(cat, p)).await?;
        }
        if out.bag_changed || out.equipment_changed || out.durability_changed {
            send(w, s2c::DURABILITY, &durability_body(cat, p)).await?;
        }
        if out.effects_changed {
            let body = effects_body(&p.character, inventory::now_ms());
            send(w, s2c::EFFECTS, &body).await?;
        }
    }
    Ok(())
}

/// `u8 số hàng`, mỗi hàng: `str tiêu đề, u8 số lựa chọn`, mỗi lựa chọn: `str tên, u8 số màu, u32×n màu ARGB`.
fn options_body() -> Vec<u8> {
    let opts = characters::options();
    let mut w = Writer::new().u8(characters::ROWS as u8);
    for (row, choices) in opts.iter().enumerate() {
        w = w.str(characters::TITLES[row]).u8(choices.len() as u8);
        for c in choices {
            w = w.str(&c.name).u8(c.palette.len() as u8);
            w = c.palette.iter().fold(w, |w, &argb| w.u32(argb));
        }
    }
    w.into_bytes()
}

async fn send<W: AsyncWrite + Unpin>(w: &mut W, opcode: u16, body: &[u8]) -> Result<(), String> {
    match tokio::time::timeout(WRITE_TIMEOUT, write_frame(w, opcode, body)).await {
        Ok(r) => r.map_err(|e| e.to_string()),
        Err(_) => Err("ghi gói quá lâu (client không đọc)".into()),
    }
}

/// Gửi gói Error rồi đóng kết nối.
async fn fail<W: AsyncWrite + Unpin>(w: &mut W, message: &str) -> Result<(), String> {
    // Có hạn giờ như mọi gói khác: client không đọc nữa thì không treo kết nối (và phiên trong game) mãi.
    let _ = send(w, s2c::ERROR, &Writer::new().str(message).into_bytes()).await;
    Err(message.to_string())
}

/// Gói client dựng sẵn và hàm đọc gói server, dùng cho test và client thử.
pub mod client {
    pub use super::smith::client::*;
    use super::*;

    pub fn hello() -> Vec<u8> {
        Writer::new().u16(PROTOCOL_VERSION).into_bytes()
    }

    pub fn register(f: &RegisterForm) -> Vec<u8> {
        Writer::new()
            .str(&f.username)
            .str(&f.password)
            .str(&f.confirm)
            .str(&f.full_name)
            .str(&f.birth_date)
            .str(&f.phone)
            .into_bytes()
    }

    pub fn login(user: &str, pass: &str) -> Vec<u8> {
        Writer::new().str(user).str(pass).into_bytes()
    }

    pub fn create(name: &str, appearance: Appearance) -> Vec<u8> {
        appearance
            .iter()
            .fold(Writer::new().str(name), |w, &v| w.u8(v))
            .into_bytes()
    }

    /// Đọc RegisterResult/LoginResult: `Ok((tên, họ tên))` hoặc `Err(câu báo)`.
    pub fn result(payload: &[u8]) -> Option<Result<(String, String), String>> {
        let mut rd = Reader::new(payload);
        match rd.u8()? {
            1 => Some(Ok((rd.str()?, rd.str()?))),
            0 => Some(Err(rd.str()?)),
            _ => None,
        }
    }

    /// Đọc khối nhân vật; các trường không có trong khối để 0 hoặc trống.
    fn read_character(rd: &mut Reader) -> Option<Character> {
        let name = rd.str()?;
        let element = rd.u8()?;
        let level = rd.u16()?;
        let mut appearance = [0u8; 6];
        for v in appearance.iter_mut() {
            *v = rd.u8()?;
        }
        Some(Character {
            name,
            element,
            level,
            appearance,
            ..Default::default()
        })
    }

    /// Đọc CreateResult: nhân vật vừa tạo hoặc câu báo lỗi.
    pub fn create_result(payload: &[u8]) -> Option<Result<Character, String>> {
        let mut rd = Reader::new(payload);
        match rd.u8()? {
            1 => Some(Ok(read_character(&mut rd)?)),
            0 => Some(Err(rd.str()?)),
            _ => None,
        }
    }

    /// Đọc EnterResult: có nhân vật hay chưa.
    pub fn enter_result(payload: &[u8]) -> Option<bool> {
        match payload {
            [0] => Some(false),
            [1] => Some(true),
            _ => None,
        }
    }

    /// CharacterInfo đã đọc: nhân vật (không có `id`, `username`) và các chỉ số tối đa.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Info {
        /// Có cả điểm tiềm năng, điểm đã cộng, điểm kỹ năng.
        pub character: Character,
        pub exp_to_next: u64,
        pub max_hp: u32,
        /// Cường Lực, Thân Pháp, Nội Lực, Thể Lực.
        pub potentials: [u32; 4],
        pub attack: u32,
        pub defense: u32,
        pub accuracy: u32,
        pub evasion: u32,
        pub crit: u32,
    }

    pub fn character_info(payload: &[u8]) -> Option<Info> {
        let mut rd = Reader::new(payload);
        let mut c = read_character(&mut rd)?;
        c.exp = rd.u64()?;
        let exp_to_next = rd.u64()?;
        c.hp = rd.u32()?;
        let max_hp = rd.u32()?;
        c.xu = rd.u64()?;
        c.map = rd.u16()?;
        c.x = rd.u16()?;
        c.y = rd.u16()?;
        c.points = rd.u32()?;
        for v in c.alloc.iter_mut() {
            *v = rd.u16()?;
        }
        c.skill_points = rd.u32()?;
        let mut potentials = [0; 4];
        for v in potentials.iter_mut() {
            *v = rd.u32()?;
        }
        let mut info = Info {
            character: c,
            exp_to_next,
            max_hp,
            potentials,
            attack: rd.u32()?,
            defense: rd.u32()?,
            accuracy: rd.u32()?,
            evasion: rd.u32()?,
            crit: rd.u32()?,
        };
        info.character.xu_khoa = rd.u64()?;
        info.character.luong = rd.u64()?;
        rd.done().then_some(info)
    }

    /// Một ô của Bag.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct BagRow {
        pub slot: u8,
        pub item_id: u32,
        pub name: String,
        pub qty: u16,
        pub locked: bool,
        pub plus: u8,
        pub element: u8,
        pub quality: u8,
    }

    fn read_bag_item(rd: &mut Reader, slot: u8) -> Option<BagRow> {
        Some(BagRow {
            slot,
            item_id: rd.u32()?,
            name: rd.str()?,
            qty: rd.u16()?,
            locked: rd.u8()? != 0,
            plus: rd.u8()?,
            element: rd.u8()?,
            quality: rd.u8()?,
        })
    }

    /// Đọc BagSlots: mỗi ô vừa đổi, `None` là ô vừa trống.
    pub fn bag_slots(payload: &[u8]) -> Option<Vec<(u8, Option<BagRow>)>> {
        let mut rd = Reader::new(payload);
        let v = (0..rd.u8()?)
            .map(|_| {
                let slot = rd.u8()?;
                Some(match rd.u8()? {
                    0 => (slot, None),
                    _ => (slot, Some(read_bag_item(&mut rd, slot)?)),
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(v)
    }

    /// Đọc Bag: sức chứa và các ô có đồ.
    pub fn bag(payload: &[u8]) -> Option<(u8, Vec<BagRow>)> {
        let mut rd = Reader::new(payload);
        let capacity = rd.u8()?;
        let rows = (0..rd.u8()?)
            .map(|_| {
                let slot = rd.u8()?;
                read_bag_item(&mut rd, slot)
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((capacity, rows))
    }

    pub fn talk(npc: u32) -> Vec<u8> {
        npc.to_be_bytes().to_vec()
    }

    /// Move bản cũ: chỉ vị trí (server coi đi ngang là chạy, không thì đứng).
    pub fn move_to(x: u16, y: u16) -> Vec<u8> {
        Writer::new().u16(x).u16(y).into_bytes()
    }

    /// Move: vị trí chân, trạng thái (`movement::state`), hướng nhìn (0 trái, 1 phải).
    pub fn move_as(x: u16, y: u16, state: u8, facing: u8) -> Vec<u8> {
        Writer::new()
            .u16(x)
            .u16(y)
            .u8(state)
            .u8(facing)
            .into_bytes()
    }

    pub fn portal(id: u32) -> Vec<u8> {
        id.to_be_bytes().to_vec()
    }

    /// Một NPC hoặc cổng trong gói Map: `(mã, tên, x, y)`.
    pub type Spot = (u32, String, u16, u16);

    /// Gói Map đã đọc.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MapInfo {
        pub id: u16,
        pub name: String,
        pub width: u16,
        pub height: u16,
        pub x: u16,
        pub y: u16,
        pub npcs: Vec<Spot>,
        pub portals: Vec<Spot>,
        /// Lưới ô, nếu bản đồ có trong `data/maps/maps.toml`.
        pub layout: Option<crate::layout::MapLayout>,
    }

    pub fn map(payload: &[u8]) -> Option<MapInfo> {
        let mut rd = Reader::new(payload);
        let (id, name, width, height) = (rd.u16()?, rd.str()?, rd.u16()?, rd.u16()?);
        let (x, y) = (rd.u16()?, rd.u16()?);
        let mut spots = || -> Option<Vec<Spot>> {
            (0..rd.u16()?)
                .map(|_| Some((rd.u32()?, rd.str()?, rd.u16()?, rd.u16()?)))
                .collect()
        };
        let npcs = spots()?;
        let portals = spots()?;
        let layout = match rd.u8()? {
            0 => None,
            1 => {
                let (tileset, far, near, rows, cols) =
                    (rd.u16()?, rd.u16()?, rd.u16()?, rd.u16()?, rd.u16()?);
                let n = rows as usize * cols as usize;
                Some(crate::layout::MapLayout {
                    tileset,
                    far,
                    near,
                    rows,
                    cols,
                    tiles: rd.raw(n)?,
                    types: rd.raw(n)?,
                    extra: rd.raw(n)?,
                })
            }
            _ => return None,
        };
        rd.done().then_some(MapInfo {
            id,
            name,
            width,
            height,
            x,
            y,
            npcs,
            portals,
            layout,
        })
    }

    pub fn use_item(slot: u8) -> Vec<u8> {
        vec![slot]
    }

    /// Repair: `u8 nơi (0 đang mặc, 1 túi), u8 ô`.
    pub fn repair(place: u8, slot: u8) -> Vec<u8> {
        vec![place, slot]
    }

    /// DropItem: `u8 ô túi`.
    pub fn drop_item(slot: u8) -> Vec<u8> {
        vec![slot]
    }

    /// Effects: `[(loại, phần trăm, ms còn lại)]`.
    pub fn effects(payload: &[u8]) -> Option<Vec<(u8, u16, u64)>> {
        let mut rd = Reader::new(payload);
        let v = (0..rd.u8()?)
            .map(|_| Some((rd.u8()?, rd.u16()?, rd.u64()?)))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(v)
    }

    /// Durability: `[(nơi, ô, độ bền, tối đa)]`.
    pub fn durability(payload: &[u8]) -> Option<Vec<(u8, u8, u32, u32)>> {
        let mut rd = Reader::new(payload);
        let v = (0..rd.u8()?)
            .map(|_| Some((rd.u8()?, rd.u8()?, rd.u32()?, rd.u32()?)))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(v)
    }

    pub fn add_points(stat: u8, count: u16) -> Vec<u8> {
        Writer::new().u8(stat).u16(count).into_bytes()
    }

    pub fn sell(npc: u32, slot: u8, qty: u16) -> Vec<u8> {
        Writer::new().u32(npc).u8(slot).u16(qty).into_bytes()
    }

    /// Equipment: `[(ô, mã, tên)]`.
    /// Equipment rút gọn: `(ô, mã, tên)`.
    pub fn equipment(payload: &[u8]) -> Option<Vec<(u8, u32, String)>> {
        Some(
            equipment_rows(payload)?
                .into_iter()
                .map(|r| (r.slot, r.item_id, r.name))
                .collect(),
        )
    }

    /// Equipment đủ thuộc tính; `qty` luôn 1, `slot` là ô trang bị.
    pub fn equipment_rows(payload: &[u8]) -> Option<Vec<BagRow>> {
        let mut rd = Reader::new(payload);
        let v = (0..rd.u8()?)
            .map(|_| {
                let slot = rd.u8()?;
                let (item_id, name) = (rd.u32()?, rd.str()?);
                Some(BagRow {
                    slot,
                    item_id,
                    name,
                    qty: 1,
                    locked: rd.u8()? != 0,
                    plus: rd.u8()?,
                    element: rd.u8()?,
                    quality: rd.u8()?,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(v)
    }

    /// BattleItem: `(bên, mã vật phẩm, tên, HP hồi, nội lực hồi, chỉ số người chơi sau đó)`.
    pub type BattleItem = (u8, u32, String, u32, u32, FighterInfo);

    pub fn battle_item(payload: &[u8]) -> Option<BattleItem> {
        let mut rd = Reader::new(payload);
        let v = (
            rd.u8()?,
            rd.u32()?,
            rd.str()?,
            rd.u32()?,
            rd.u32()?,
            read_fighter(&mut rd)?,
        );
        rd.done().then_some(v)
    }

    pub fn skill_id(skill: u32) -> Vec<u8> {
        skill.to_be_bytes().to_vec()
    }

    /// Một kỹ năng trong gói Skills.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct SkillRow {
        pub id: u32,
        pub name: String,
        /// Kỹ năng phải học trước, 0 nếu không cần.
        pub requires: u32,
        pub level: u8,
        pub max_level: u8,
        /// Cấp nhân vật, điểm kỹ năng cần cho cấp sau (0 khi đã tối đa).
        pub next_level: u16,
        pub next_points: u8,
        pub mp: u32,
        pub damage: u32,
        pub usable: bool,
        pub text: String,
        pub next_text: String,
    }

    pub fn skills(payload: &[u8]) -> Option<Vec<SkillRow>> {
        let mut rd = Reader::new(payload);
        let v = (0..rd.u16()?)
            .map(|_| {
                Some(SkillRow {
                    id: rd.u32()?,
                    name: rd.str()?,
                    requires: rd.u32()?,
                    level: rd.u8()?,
                    max_level: rd.u8()?,
                    next_level: rd.u16()?,
                    next_points: rd.u8()?,
                    mp: rd.u32()?,
                    damage: rd.u32()?,
                    usable: rd.u8()? == 1,
                    text: rd.str()?,
                    next_text: rd.str()?,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(v)
    }

    /// BattleCast: kỹ năng đã dùng trong trận.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct CastInfo {
        pub side: u8,
        pub skill: u32,
        pub name: String,
        pub level: u8,
        pub mp: u32,
        /// 0 không đụng bàn, 1 phá ô, 2 biến thành kiếm lửa.
        pub mode: u8,
        pub cells: Vec<u8>,
        pub spawns: Vec<i16>,
        pub cleared: [u16; 7],
        pub damage: u32,
        pub missed: bool,
        pub crit: bool,
        pub doubled: bool,
        pub heal: u32,
        pub mana: u32,
        pub extra_turn: bool,
        /// HP hút được (đã cộng vào HP người dùng, không gồm trong `heal`).
        pub drained: u32,
        /// Nội lực đối phương bị trừ.
        pub sapped: u32,
        /// Đối phương bị giảm P.Thủ (hiệu ứng có trong khối chỉ số của bên đó).
        pub weakened: bool,
        pub player: FighterInfo,
        pub foe: FighterInfo,
        /// Lượt sau: 0 người chơi, 1 quái, 255 hết trận.
        pub next: u8,
        pub reshuffled: Option<crate::match3::Board>,
        pub crc: u32,
    }

    pub fn battle_cast(payload: &[u8]) -> Option<CastInfo> {
        let mut rd = Reader::new(payload);
        let (side, skill, name, level, mp, mode) = (
            rd.u8()?,
            rd.u32()?,
            rd.str()?,
            rd.u8()?,
            rd.u32()?,
            rd.u8()?,
        );
        let cells = (0..rd.u16()?)
            .map(|_| rd.u8())
            .collect::<Option<Vec<_>>>()?;
        let spawns = (0..rd.u16()?)
            .map(|_| rd.u8().map(|v| v as i8 as i16))
            .collect::<Option<Vec<_>>>()?;
        let mut cleared = [0u16; 7];
        for c in cleared.iter_mut() {
            *c = rd.u16()?;
        }
        let v = CastInfo {
            side,
            skill,
            name,
            level,
            mp,
            mode,
            cells,
            spawns,
            cleared,
            damage: rd.u32()?,
            missed: rd.u8()? == 1,
            crit: rd.u8()? == 1,
            doubled: rd.u8()? == 1,
            heal: rd.u32()?,
            mana: rd.u32()?,
            extra_turn: rd.u8()? == 1,
            drained: rd.u32()?,
            sapped: rd.u32()?,
            weakened: rd.u8()? == 1,
            player: read_fighter(&mut rd)?,
            foe: read_fighter(&mut rd)?,
            next: rd.u8()?,
            reshuffled: if rd.u8()? == 1 {
                Some(read_board(&mut rd)?)
            } else {
                None
            },
            crc: rd.u32()?,
        };
        rd.done().then_some(v)
    }

    /// Chạy lại một lần dùng kỹ năng trên bàn của client: phá các ô (`mode` 1) hay biến chúng thành kiếm lửa
    /// (`mode` 2), rồi rơi với viên mới server gửi, xếp lại nếu có. Trả `true` nếu CRC khớp với server.
    pub fn replay_cast(board: &mut crate::match3::Board, c: &CastInfo) -> bool {
        use crate::match3::{destroy, piece, settle, ListRefill};
        let mut refill = ListRefill {
            list: &c.spawns,
            used: 0,
        };
        let cells: Vec<usize> = c.cells.iter().map(|&i| i as usize).collect();
        match c.mode {
            1 => {
                destroy(board, &cells, Some(&mut refill));
            }
            2 => {
                for &i in &cells {
                    if i < board.cells.len() {
                        board.cells[i] = piece::FIRE_SWORD;
                    }
                }
                settle(board, Some(&mut refill));
            }
            _ => {}
        }
        if let Some(b) = &c.reshuffled {
            *board = b.clone();
        }
        board.crc32() == c.crc
    }

    pub fn challenge(spawn: u32) -> Vec<u8> {
        spawn.to_be_bytes().to_vec()
    }

    pub fn battle_move(m: &crate::match3::Move) -> Vec<u8> {
        vec![m.r1 as u8, m.c1 as u8, m.r2 as u8, m.c2 as u8]
    }

    /// Một con quái trong gói Mobs.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MobRow {
        pub spawn: u32,
        pub mob: u32,
        pub name: String,
        pub level: u16,
        pub element: u8,
        pub x: u16,
        pub y: u16,
        /// 0 sẵn sàng, 1 đang bị đánh, 2 chưa hồi sinh.
        pub state: u8,
    }

    pub fn mobs(payload: &[u8]) -> Option<Vec<MobRow>> {
        let mut rd = Reader::new(payload);
        let rows = (0..rd.u16()?)
            .map(|_| {
                Some(MobRow {
                    spawn: rd.u32()?,
                    mob: rd.u32()?,
                    name: rd.str()?,
                    level: rd.u16()?,
                    element: rd.u8()?,
                    x: rd.u16()?,
                    y: rd.u16()?,
                    state: rd.u8()?,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(rows)
    }

    /// Một hiệu ứng nhiều lượt đang có trên một bên.
    #[derive(Debug, Clone, Copy, PartialEq, Eq)]
    pub struct EffectInfo {
        /// Kỹ năng gây ra.
        pub skill: u32,
        /// 0 Tấn công, 1 P.Thủ, 2 Né tránh.
        pub stat: u8,
        /// Lượng: dương là tăng, âm là giảm.
        pub amount: i64,
        /// Số nước còn tác dụng, kể cả nước sắp tới (đếm nước của cả hai bên).
        pub left: u8,
    }

    /// Khối chỉ số trong trận.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct FighterInfo {
        pub hp: u32,
        pub max_hp: u32,
        pub mp: u32,
        pub max_mp: u32,
        pub rage: u32,
        pub effects: Vec<EffectInfo>,
    }

    fn read_fighter(rd: &mut Reader) -> Option<FighterInfo> {
        let (hp, max_hp, mp, max_mp, rage) =
            (rd.u32()?, rd.u32()?, rd.u32()?, rd.u32()?, rd.u32()?);
        let effects = (0..rd.u8()?)
            .map(|_| {
                let (skill, stat, down, amount, left) =
                    (rd.u32()?, rd.u8()?, rd.u8()?, rd.u32()?, rd.u8()?);
                let amount = amount as i64;
                Some(EffectInfo {
                    skill,
                    stat,
                    amount: if down == 1 { -amount } else { amount },
                    left,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        Some(FighterInfo {
            hp,
            max_hp,
            mp,
            max_mp,
            rage,
            effects,
        })
    }

    fn read_board(rd: &mut Reader) -> Option<crate::match3::Board> {
        let mut b = crate::match3::Board::empty();
        // Mã viên đều nhỏ hơn 128; 255 là ô trống (-1).
        for v in b.cells.iter_mut() {
            *v = rd.u8()? as i8 as i16;
        }
        Some(b)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct BattleStart {
        pub spawn: u32,
        pub mob: u32,
        pub name: String,
        pub level: u16,
        pub element: u8,
        pub player: FighterInfo,
        pub foe: FighterInfo,
        pub turn_secs: u8,
        /// 0 người chơi đi trước, 1 quái.
        pub first: u8,
        pub board: crate::match3::Board,
    }

    pub fn battle_start(payload: &[u8]) -> Option<BattleStart> {
        let mut rd = Reader::new(payload);
        let v = BattleStart {
            spawn: rd.u32()?,
            mob: rd.u32()?,
            name: rd.str()?,
            level: rd.u16()?,
            element: rd.u8()?,
            player: read_fighter(&mut rd)?,
            foe: read_fighter(&mut rd)?,
            turn_secs: rd.u8()?,
            first: rd.u8()?,
            board: read_board(&mut rd)?,
        };
        rd.done().then_some(v)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct TurnInfo {
        /// 0 người chơi, 1 quái.
        pub side: u8,
        pub mv: crate::match3::Move,
        pub spawns: Vec<i16>,
        pub cleared: [u16; 7],
        pub damage: u32,
        pub missed: bool,
        pub crit: bool,
        pub doubled: bool,
        pub heal: u32,
        pub mana: u32,
        pub extra_turn: bool,
        pub player: FighterInfo,
        pub foe: FighterInfo,
        /// Lượt sau: 0 người chơi, 1 quái, 255 hết trận.
        pub next: u8,
        pub reshuffled: Option<crate::match3::Board>,
        pub crc: u32,
    }

    pub fn battle_turn(payload: &[u8]) -> Option<TurnInfo> {
        let mut rd = Reader::new(payload);
        let side = rd.u8()?;
        let (r1, c1, r2, c2) = (rd.u8()?, rd.u8()?, rd.u8()?, rd.u8()?);
        let spawns = (0..rd.u16()?)
            .map(|_| rd.u8().map(|v| v as i8 as i16))
            .collect::<Option<Vec<_>>>()?;
        let mut cleared = [0u16; 7];
        for c in cleared.iter_mut() {
            *c = rd.u16()?;
        }
        let v = TurnInfo {
            side,
            mv: crate::match3::Move::new(r1 as usize, c1 as usize, r2 as usize, c2 as usize),
            spawns,
            cleared,
            damage: rd.u32()?,
            missed: rd.u8()? == 1,
            crit: rd.u8()? == 1,
            doubled: rd.u8()? == 1,
            heal: rd.u32()?,
            mana: rd.u32()?,
            extra_turn: rd.u8()? == 1,
            player: read_fighter(&mut rd)?,
            foe: read_fighter(&mut rd)?,
            next: rd.u8()?,
            reshuffled: if rd.u8()? == 1 {
                Some(read_board(&mut rd)?)
            } else {
                None
            },
            crc: rd.u32()?,
        };
        rd.done().then_some(v)
    }

    /// Chạy lại một lượt trên bàn của client (đổi chỗ, chuỗi với viên mới server gửi, xếp lại nếu có).
    /// Trả `true` nếu CRC khớp với server.
    pub fn replay(board: &mut crate::match3::Board, t: &TurnInfo) -> bool {
        use crate::match3::{settle, ListRefill};
        board.swap(&t.mv);
        let mut refill = ListRefill {
            list: &t.spawns,
            used: 0,
        };
        settle(board, Some(&mut refill));
        if let Some(b) = &t.reshuffled {
            *board = b.clone();
        }
        board.crc32() == t.crc
    }

    /// BattleEnd: `(kết quả 0 thua / 1 thắng / 2 bỏ chạy, EXP, Xu, [(mã, tên, số lượng)])`.
    pub type BattleEnd = (u8, u64, u64, Vec<(u32, String, u16)>);

    pub fn battle_end(payload: &[u8]) -> Option<BattleEnd> {
        let mut rd = Reader::new(payload);
        let (result, exp, xu) = (rd.u8()?, rd.u64()?, rd.u64()?);
        let items = (0..rd.u8()?)
            .map(|_| Some((rd.u32()?, rd.str()?, rd.u16()?)))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((result, exp, xu, items))
    }

    /// Position: vị trí server giữ, khi Move bị từ chối.
    pub fn position(payload: &[u8]) -> Option<(u16, u16)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u16()?, rd.u16()?);
        rd.done().then_some(v)
    }

    /// Một nhiệm vụ của gói Quests.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct QuestRow {
        pub id: u32,
        pub name: String,
        pub description: String,
        pub step: u8,
        pub progress: u32,
        /// `(nội dung, cần)` của từng bước.
        pub steps: Vec<(String, u32)>,
    }

    pub fn quests(payload: &[u8]) -> Option<Vec<QuestRow>> {
        let mut rd = Reader::new(payload);
        let rows = (0..rd.u16()?)
            .map(|_| {
                let (id, name, description) = (rd.u32()?, rd.str()?, rd.str()?);
                let (step, progress) = (rd.u8()?, rd.u32()?);
                let steps = (0..rd.u8()?)
                    .map(|_| Some((rd.str()?, rd.u32()?)))
                    .collect::<Option<Vec<_>>>()?;
                Some(QuestRow {
                    id,
                    name,
                    description,
                    step,
                    progress,
                    steps,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(rows)
    }

    /// NpcSay: `(mã NPC, tên NPC, lời)`.
    pub fn npc_say(payload: &[u8]) -> Option<(u32, String, String)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u32()?, rd.str()?, rd.str()?);
        rd.done().then_some(v)
    }

    /// QuestDone: `(mã, tên, các dòng phần thưởng)`.
    pub fn quest_done(payload: &[u8]) -> Option<(u32, String, Vec<String>)> {
        let mut rd = Reader::new(payload);
        let (id, name) = (rd.u32()?, rd.str()?);
        let lines = (0..rd.u8()?)
            .map(|_| rd.str())
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((id, name, lines))
    }

    pub fn notice(payload: &[u8]) -> Option<String> {
        let mut rd = Reader::new(payload);
        let s = rd.str()?;
        rd.done().then_some(s)
    }

    /// Một hàng của CharacterOptions: tiêu đề và các lựa chọn (tên, bảng màu ARGB).
    pub type OptionRow = (String, Vec<(String, Vec<u32>)>);

    pub fn options(payload: &[u8]) -> Option<Vec<OptionRow>> {
        let mut rd = Reader::new(payload);
        let rows = rd.u8()?;
        let mut out = Vec::new();
        for _ in 0..rows {
            let title = rd.str()?;
            let n = rd.u8()?;
            let mut choices = Vec::new();
            for _ in 0..n {
                let name = rd.str()?;
                let colors = (0..rd.u8()?)
                    .map(|_| rd.u32())
                    .collect::<Option<Vec<_>>>()?;
                choices.push((name, colors));
            }
            out.push((title, choices));
        }
        rd.done().then_some(out)
    }

    pub use super::ground::client::*;
    pub use super::presence::client::*;
    pub use crate::mail::client::*;
    pub use crate::market::client::*;
    pub use protocol::{read_frame, write_frame};
}

#[cfg(test)]
mod map_packet_tests {
    use super::*;

    #[test]
    fn map_packet_carries_the_layout_of_its_map() {
        let cat = Catalog::builtin();
        let layouts = Layouts::builtin();
        let c = Character {
            map: 1,
            x: 200,
            y: 400,
            ..Default::default()
        };
        let map = client::map(&map_body(&cat, &layouts, &c)).unwrap();
        assert_eq!((map.id, map.x, map.y), (1, 200, 400));
        let layout = map
            .layout
            .expect("bản đồ 1 dùng lưới M1 (data/maps/maps.toml)");
        assert_eq!(&layout, layouts.get(1).unwrap());
        assert_eq!(
            (
                layout.tileset,
                layout.far,
                layout.near,
                layout.rows,
                layout.cols
            ),
            (1, 10019, 10020, 23, 156)
        );
    }

    #[test]
    fn a_map_without_layout_says_so() {
        let cat = Catalog::builtin();
        let c = Character {
            map: 2,
            ..Default::default()
        };
        let body = map_body(&cat, &Layouts::default(), &c);
        assert_eq!(body.last(), Some(&0));
        assert_eq!(client::map(&body).unwrap().layout, None);
    }
}
