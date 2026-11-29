//! Server TCP: mỗi kết nối một task, đọc gói theo `protocol`, trả lời từng gói. Bảng gói ở README.md.
//!
//! Luồng: Hello trước (sai phiên bản thì bị đóng), rồi Register/Login/Ping; sau khi đăng nhập thì thêm
//! EnterGame, CharacterOptions, CreateCharacter; sau khi vào game thì thêm TalkNpc, Move, UsePortal. Chỉ có một
//! máy chủ (README.md). Không có gói nào trong `IDLE` thì đóng kết nối (client nên Ping mỗi ~20 s). Sai mật khẩu
//! `MAX_LOGIN_FAILS` lần trong một kết nối thì đóng kết nối.
//!
//! Server giữ vị trí nhân vật (`Conn::pos`): nhận Move khi hợp lệ (`movement`), nói chuyện với NPC và qua cổng
//! đều tính theo vị trí này, không có báo cáo từ xa. Vị trí được lưu khi nói chuyện, qua cổng, và khi thoát.

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::{Duration, Instant};

use tokio::io::{AsyncRead, AsyncWrite};
use tokio::net::TcpListener;
use tokio::sync::Semaphore;
use tokio::time::timeout;

use crate::accounts::{self, AuthResult, SERVER_ERROR};
use crate::characters;
use crate::items::{self, BAG_CAPACITY};
use crate::movement;
use crate::protocol::{
    self, c2s, read_frame, s2c, write_frame, FrameError, Reader, Writer, PROTOCOL_VERSION,
};
use crate::quests::{self, Outcome};
use crate::rules::{Date, RegisterForm};
use crate::store::{Account, Appearance, BagItem, Character, Player, Store};
use crate::world::{near, Catalog, PORTAL_RANGE};

pub const IDLE: Duration = Duration::from_secs(60);
pub const MAX_LOGIN_FAILS: u32 = 5;
pub const SERVER_NAME: &str = "game-server";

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
    /// Tốc độ đi tối đa (`movement::WALK_SPEED`; test đặt nhanh hơn để khỏi phải chờ).
    pub walk_speed: u32,
}

impl Shared {
    pub fn new(store: Arc<dyn Store>) -> Self {
        Self::with_today(store, Date::today_vn)
    }

    pub fn with_today(store: Arc<dyn Store>, today: fn() -> Date) -> Self {
        let cpus = std::thread::available_parallelism().map_or(2, |n| n.get());
        Self {
            store,
            today,
            hashing: Arc::new(Semaphore::new(cpus)),
            catalog: Arc::new(Catalog::builtin()),
            walk_speed: movement::WALK_SPEED,
        }
    }

    pub fn with_walk_speed(mut self, speed: u32) -> Self {
        self.walk_speed = speed;
        self
    }

    pub fn with_catalog(mut self, catalog: Catalog) -> Self {
        self.catalog = Arc::new(catalog);
        self
    }
}

/// Nhận kết nối mãi mãi trên `listener`.
pub async fn serve(listener: TcpListener, shared: Shared) -> std::io::Result<()> {
    loop {
        let (stream, peer) = listener.accept().await?;
        let _ = stream.set_nodelay(true);
        let shared = shared.clone();
        tokio::spawn(async move {
            let (mut r, mut w) = stream.into_split();
            if let Err(reason) = handle(&mut r, &mut w, &shared, peer).await {
                eprintln!("[{peer}] đóng: {reason}");
            }
        });
    }
}

/// Trạng thái của một kết nối.
#[derive(Default)]
struct Conn {
    hello: bool,
    /// Tài khoản đã đăng nhập (hoặc vừa đăng ký) trên kết nối này.
    user: Option<String>,
    /// Nhân vật đã vào game trên kết nối này.
    character_id: Option<i64>,
    /// Vị trí server giữ cho nhân vật đó.
    pos: Option<Pos>,
    login_fails: u32,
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
}

/// Xử lý một kết nối tới khi client đóng, hết giờ chờ, hoặc gửi sai giao thức. Trả lý do đóng (để ghi log).
pub async fn handle<R, W>(
    r: &mut R,
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
) -> Result<(), String>
where
    R: AsyncRead + Unpin,
    W: AsyncWrite + Unpin,
{
    let mut conn = Conn::default();
    let r = run(r, w, shared, peer, &mut conn).await;
    leave_game(shared, &mut conn, peer).await;
    r
}

/// Lưu vị trí của nhân vật đang chơi (nếu đã đi mà chưa lưu) rồi coi như rời game.
async fn leave_game(shared: &Shared, conn: &mut Conn, peer: SocketAddr) {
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
}

async fn run<R, W>(
    r: &mut R,
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    conn: &mut Conn,
) -> Result<(), String>
where
    R: AsyncRead + Unpin,
    W: AsyncWrite + Unpin,
{
    loop {
        let frame = match timeout(IDLE, read_frame(r)).await {
            Err(_) => return Err("hết giờ chờ".into()),
            Ok(Err(FrameError::Closed)) => return Ok(()),
            Ok(Err(FrameError::BadLength(n))) => {
                return fail(w, &format!("Độ dài gói sai: {n}")).await
            }
            Ok(Err(FrameError::Io(e))) => return Err(e.to_string()),
            Ok(Ok(f)) => f,
        };
        if !conn.hello && frame.opcode != c2s::HELLO {
            return fail(w, "Phải gửi Hello trước").await;
        }
        let in_game = matches!(frame.opcode, c2s::TALK_NPC | c2s::MOVE | c2s::USE_PORTAL);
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
                let result = accounts::register(
                    shared.store.as_ref(),
                    &shared.hashing,
                    form,
                    (shared.today)(),
                )
                .await;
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
                // Vào game: nhận các nhiệm vụ đủ điều kiện, rồi gửi đủ nhân vật, túi, nhiệm vụ.
                let cat = shared.catalog.as_ref();
                let mut out = Outcome::default();
                let mut snap = None;
                let r = shared
                    .store
                    .update_player(
                        c.id,
                        Box::new(|p| {
                            // Bản đồ bị xoá khỏi dữ liệu, hoặc nhỏ lại: đưa về chỗ xuất hiện.
                            let c = &mut p.character;
                            if !cat.inside(c.map, c.x, c.y) {
                                let s = cat.start;
                                (c.map, c.x, c.y) = (s.map, s.x, s.y);
                            }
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
                conn.pos = Some(Pos {
                    map: p.character.map,
                    x: p.character.x,
                    y: p.character.y,
                    at: Instant::now(),
                    dirty: false,
                });
                send(w, s2c::ENTER_RESULT, &[1]).await?;
                send(w, s2c::CHARACTER_INFO, &info_body(&p.character)).await?;
                send(w, s2c::MAP, &map_body(cat, &p.character)).await?;
                send(w, s2c::BAG, &bag_body(&p.bag)).await?;
                send(w, s2c::QUESTS, &quests_body(cat, &p)).await?;
                send_outcome(w, cat, &p, &out, false).await?;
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
                }
            }
            c2s::MOVE => {
                let (Some(x), Some(y)) = (rd.u16(), rd.u16()) else {
                    return fail(w, "Gói Move sai bố cục").await;
                };
                if !rd.done() {
                    return fail(w, "Gói Move sai bố cục").await;
                }
                let Some(pos) = conn.pos.as_mut() else {
                    return fail(w, "Chưa vào game").await;
                };
                let now = Instant::now();
                let ok = shared.catalog.inside(pos.map, x, y)
                    && movement::step_ok((pos.x, pos.y), (x, y), now - pos.at, shared.walk_speed);
                if ok {
                    (pos.x, pos.y, pos.at, pos.dirty) = (x, y, now, true);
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
                    send(w, s2c::MAP, &map_body(&shared.catalog, &p.character)).await?;
                    send_outcome(w, &shared.catalog, &p, &out, true).await?;
                }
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
                    shared.catalog.start,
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
/// `f`, lưu (cả vị trí). `f` từ chối thì gửi Notice với câu từ chối và trả `None`.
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
                if let Err(e) = f(cat, p, &mut out) {
                    refused = Some(e);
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
    conn.pos = Some(Pos {
        map: c.map,
        x: c.x,
        y: c.y,
        at: if moved { Instant::now() } else { pos.at },
        dirty: false,
    });
    if let Some(e) = refused {
        send(w, s2c::NOTICE, &Writer::new().str(&e).into_bytes()).await?;
        return Ok(None);
    }
    Ok(Some((p, out)))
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
fn map_body(cat: &Catalog, c: &Character) -> Vec<u8> {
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
    w.into_bytes()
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

/// CharacterInfo: khối nhân vật, rồi `u64 exp, u64 exp lên cấp, u32 hp, u32 hp tối đa, u32 nội lực,
/// u32 nội lực tối đa, u64 xu, u16 bản đồ, u16 x, u16 y`.
fn info_body(c: &Character) -> Vec<u8> {
    character(Writer::new(), c)
        .u64(c.exp)
        .u64(characters::exp_to_next(c.level))
        .u32(c.hp)
        .u32(characters::max_hp(c.level))
        .u32(c.mp)
        .u32(characters::max_mp(c.level))
        .u64(c.xu)
        .u16(c.map)
        .u16(c.x)
        .u16(c.y)
        .into_bytes()
}

/// Bag: `u8 sức chứa, u8 số ô có đồ`, mỗi ô: `u8 ô, u32 mã vật phẩm, str tên, u16 số lượng`.
fn bag_body(bag: &[BagItem]) -> Vec<u8> {
    let w = Writer::new().u8(BAG_CAPACITY).u8(bag.len() as u8);
    bag.iter()
        .fold(w, |w, it| {
            w.u8(it.slot)
                .u32(it.item_id)
                .str(&items::name(it.item_id))
                .u16(it.qty)
        })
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
    if resend {
        if out.character_changed {
            send(w, s2c::CHARACTER_INFO, &info_body(&p.character)).await?;
        }
        if out.bag_changed {
            send(w, s2c::BAG, &bag_body(&p.bag)).await?;
        }
        if out.quests_changed {
            send(w, s2c::QUESTS, &quests_body(cat, p)).await?;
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
    write_frame(w, opcode, body)
        .await
        .map_err(|e| e.to_string())
}

/// Gửi gói Error rồi đóng kết nối.
async fn fail<W: AsyncWrite + Unpin>(w: &mut W, message: &str) -> Result<(), String> {
    let _ = write_frame(w, s2c::ERROR, &Writer::new().str(message).into_bytes()).await;
    Err(message.to_string())
}

/// Gói client dựng sẵn và hàm đọc gói server, dùng cho test và client thử.
pub mod client {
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
            id: 0,
            username: String::new(),
            name,
            element,
            level,
            exp: 0,
            hp: 0,
            mp: 0,
            xu: 0,
            map: 0,
            x: 0,
            y: 0,
            appearance,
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
        pub character: Character,
        pub exp_to_next: u64,
        pub max_hp: u32,
        pub max_mp: u32,
    }

    pub fn character_info(payload: &[u8]) -> Option<Info> {
        let mut rd = Reader::new(payload);
        let mut c = read_character(&mut rd)?;
        c.exp = rd.u64()?;
        let exp_to_next = rd.u64()?;
        c.hp = rd.u32()?;
        let max_hp = rd.u32()?;
        c.mp = rd.u32()?;
        let max_mp = rd.u32()?;
        c.xu = rd.u64()?;
        c.map = rd.u16()?;
        c.x = rd.u16()?;
        c.y = rd.u16()?;
        rd.done().then_some(Info {
            character: c,
            exp_to_next,
            max_hp,
            max_mp,
        })
    }

    /// Một ô của Bag.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct BagRow {
        pub slot: u8,
        pub item_id: u32,
        pub name: String,
        pub qty: u16,
    }

    /// Đọc Bag: sức chứa và các ô có đồ.
    pub fn bag(payload: &[u8]) -> Option<(u8, Vec<BagRow>)> {
        let mut rd = Reader::new(payload);
        let capacity = rd.u8()?;
        let rows = (0..rd.u8()?)
            .map(|_| {
                Some(BagRow {
                    slot: rd.u8()?,
                    item_id: rd.u32()?,
                    name: rd.str()?,
                    qty: rd.u16()?,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((capacity, rows))
    }

    pub fn talk(npc: u32) -> Vec<u8> {
        npc.to_be_bytes().to_vec()
    }

    pub fn move_to(x: u16, y: u16) -> Vec<u8> {
        Writer::new().u16(x).u16(y).into_bytes()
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
        rd.done().then_some(MapInfo {
            id,
            name,
            width,
            height,
            x,
            y,
            npcs,
            portals,
        })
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

    pub use protocol::{read_frame, write_frame};
}
