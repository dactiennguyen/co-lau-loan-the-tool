//! Nhiều người chơi: ai đang trong game, ở bản đồ nào, chỗ nào; gửi chéo giữa các kết nối (vào, ra, di chuyển,
//! đổi cấp hay vào trận, chat); mỗi nhân vật chỉ một kết nối. Bảng gói ở README.md, mục "Nhiều người chơi".
//!
//! Mỗi nhân vật đang trong game có một mục trong `Presence` (một `Mutex` chung cho cả server). Kết nối giữ
//! `Session` của nhân vật: kênh nhận gói của người khác (`mpsc`, tối đa `QUEUE` gói) và kênh nhận lệnh đẩy ra
//! (`oneshot`). Vòng chính của kết nối (`run`) chờ cả gói từ client lẫn hai kênh này và là nơi duy nhất ghi ra
//! socket, nên gói không chen nhau. Dưới khoá không có gì phải chờ (`try_send`); kênh của ai đầy (client không đọc
//! kịp) thì người đó bị đẩy ra.
//!
//! Mỗi lần nhân vật hiện lên một bản đồ (vào game, qua cổng) thì `epoch` của nó tăng; gói theo bản đồ mang `epoch`
//! của người nhận lúc gửi, và kết nối bỏ các gói của bản đồ cũ còn nằm trong kênh, để người ở bản đồ cũ không hiện
//! lên bản đồ mới.
//!
//! Mỗi nhân vật một kết nối: `claim` lúc EnterGame. Kết nối khác đang giữ nhân vật thì được báo đẩy ra; kết nối mới
//! chờ kết nối cũ rời game xong (bỏ chạy nếu đang trong trận, lưu HP và vị trí, rồi bỏ `Session`) mới đọc nhân vật,
//! nên vị trí lưu theo đúng thứ tự.

use std::collections::HashMap;
use std::sync::{Mutex, MutexGuard};

use tokio::sync::mpsc::error::TrySendError;
use tokio::sync::{oneshot, watch};

use super::*;
use crate::chat::{self, Channel, RateLimit};

/// Gói di chuyển của một người phát đi tối đa một lần mỗi khoảng này; các bước ở giữa gộp thành vị trí mới nhất.
/// Game gốc gửi c2s/1169 khoảng 100–145 ms một gói khi đi (docs/app/events/06-map-mobs.md#đi-lại).
pub const MOVE_EVERY: Duration = Duration::from_millis(100);
/// Số gói chờ ghi tối đa của một kết nối. Đầy thì kết nối đó bị đẩy ra (`KICK_SLOW`).
pub const QUEUE: usize = 256;
/// Thời gian chờ kết nối cũ của cùng nhân vật rời game.
pub const KICK_WAIT: Duration = Duration::from_secs(15);
/// Số người tối đa trong một gói Players (để gói nằm gọn trong 64 KB); còn lại gửi bằng PlayerEnter.
pub const PLAYERS_PER_PACKET: usize = 400;

pub const KICK_OTHER: &str = "Nhân vật đã vào game ở nơi khác";
pub const KICK_SLOW: &str = "Kết nối quá chậm, server đã ngắt";
pub const BUSY: &str = "Nhân vật đang thoát ở nơi khác, hãy thử lại";

/// Một người chơi như người khác thấy.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct PlayerInfo {
    pub id: i64,
    pub name: String,
    pub level: u16,
    pub element: u8,
    pub appearance: Appearance,
    pub map: u16,
    pub x: u16,
    pub y: u16,
    /// Đang trong trận.
    pub battle: bool,
    /// Trạng thái di chuyển (`movement::state`: 0 đứng, 1 chạy, 2 thang, 5 nhảy, 6 rơi, 7 chạm đất…) và hướng nhìn
    /// (0 trái, 1 phải), để client vẽ đúng tư thế.
    pub state: u8,
    pub facing: u8,
}

impl PlayerInfo {
    pub fn of(c: &Character, battle: bool) -> Self {
        Self {
            id: c.id,
            name: c.name.clone(),
            level: c.level,
            element: c.element,
            appearance: c.appearance,
            map: c.map,
            x: c.x,
            y: c.y,
            battle,
            state: crate::movement::state::STAND,
            facing: 1,
        }
    }

    /// Khối người chơi: `u64 mã nhân vật, str tên, u16 cấp, u8 hệ, u8×6 ngoại hình, u16 x, u16 y, u8 đang trong
    /// trận, u8 trạng thái, u8 hướng`.
    fn write(&self, w: Writer) -> Writer {
        let w = w
            .u64(self.id as u64)
            .str(&self.name)
            .u16(self.level)
            .u8(self.element);
        self.appearance
            .iter()
            .fold(w, |w, &v| w.u8(v))
            .u16(self.x)
            .u16(self.y)
            .u8(self.battle as u8)
            .u8(self.state)
            .u8(self.facing)
    }
}

/// Một gói chờ ghi ra kết nối. `epoch` có thì chỉ ghi khi người nhận vẫn ở bản đồ lúc gửi.
pub(super) struct Push {
    epoch: Option<u64>,
    opcode: u16,
    body: Arc<[u8]>,
}

/// Việc kết nối phải làm, từ người khác.
pub(super) enum Event {
    Push(Push),
    /// Bị đẩy ra, kèm lý do.
    Kick(String),
}

struct Shown {
    me: PlayerInfo,
    /// Vị trí, trạng thái, hướng đã phát đi gần nhất, và lúc phát.
    sent: (u16, u16, u8, u8),
    sent_at: Instant,
}

struct Entry {
    /// Phiên nào giữ mục này (một kết nối vào game nhiều lần thì mỗi lần một phiên).
    token: u64,
    tx: mpsc::Sender<Push>,
    /// Lấy ra khi đẩy kết nối này ra (mỗi phiên chỉ đẩy một lần).
    kick: Option<oneshot::Sender<String>>,
    /// Đóng khi phiên kết thúc (`Session` bị bỏ): người chờ đẩy ra biết lúc nào xong.
    alive: watch::Receiver<()>,
    epoch: u64,
    /// `None` khi đã giữ chỗ nhưng chưa hiện lên bản đồ nào (đang vào game).
    shown: Option<Shown>,
}

/// Danh sách người chơi đang trong game, chung cho mọi kết nối (`Shared::presence`).
#[derive(Default)]
pub struct Presence {
    players: Mutex<HashMap<i64, Entry>>,
    next_token: AtomicU64,
}

/// Phiên trong game của một kết nối. Bỏ đi (`Drop`) là rời game: người cùng bản đồ nhận PlayerLeave, kết nối đang
/// chờ đẩy ra được đi tiếp.
pub(super) struct Session {
    presence: Arc<Presence>,
    char_id: i64,
    token: u64,
    rx: Option<mpsc::Receiver<Push>>,
    kick: Option<oneshot::Receiver<String>>,
    _alive: watch::Sender<()>,
    epoch: u64,
    /// Lúc phải phát vị trí đang giữ lại (đã đi trong lúc chờ `MOVE_EVERY`).
    move_due: Option<Instant>,
    /// Cấp và trạng thái trận người khác đang thấy.
    level: u16,
    battle: bool,
    map_chat: RateLimit,
    world_chat: RateLimit,
}

impl Drop for Session {
    fn drop(&mut self) {
        self.presence.remove(self.char_id, self.token);
    }
}

fn body(w: Writer) -> Arc<[u8]> {
    w.into_bytes().into()
}

fn leave_body(id: i64) -> Arc<[u8]> {
    body(Writer::new().u64(id as u64))
}

fn chat_body(channel: Channel, from: i64, name: &str, text: &str) -> Arc<[u8]> {
    body(
        Writer::new()
            .u8(channel.code())
            .u64(from as u64)
            .str(name)
            .str(text),
    )
}

/// Đưa gói vào kênh của một người; kênh đầy thì đẩy người đó ra.
fn push(e: &mut Entry, epoch: Option<u64>, opcode: u16, body: &Arc<[u8]>) {
    let p = Push {
        epoch,
        opcode,
        body: body.clone(),
    };
    if let Err(TrySendError::Full(_)) = e.tx.try_send(p) {
        if let Some(k) = e.kick.take() {
            let _ = k.send(KICK_SLOW.into());
        }
    }
}

/// Gửi cho mọi người đang hiện trên bản đồ `map`, trừ `except`.
fn send_map(
    players: &mut HashMap<i64, Entry>,
    map: u16,
    except: Option<i64>,
    opcode: u16,
    body: &Arc<[u8]>,
) {
    for (&id, e) in players.iter_mut() {
        if Some(id) == except || e.shown.as_ref().is_none_or(|s| s.me.map != map) {
            continue;
        }
        let epoch = e.epoch;
        push(e, Some(epoch), opcode, body);
    }
}

/// Gửi cho mọi người đang trong game (đã hiện trên bản đồ), bản đồ nào cũng được.
fn send_all(players: &mut HashMap<i64, Entry>, opcode: u16, body: &Arc<[u8]>) -> usize {
    let mut n = 0;
    for e in players.values_mut().filter(|e| e.shown.is_some()) {
        push(e, None, opcode, body);
        n += 1;
    }
    n
}

impl Presence {
    fn lock(&self) -> MutexGuard<'_, HashMap<i64, Entry>> {
        self.players.lock().unwrap_or_else(|e| e.into_inner())
    }

    /// Số nhân vật đang trong game (cả những người đang vào).
    pub fn online(&self) -> usize {
        self.lock().len()
    }

    /// Những người đang hiện trên bản đồ `map`, theo mã nhân vật.
    pub fn on_map(&self, map: u16) -> Vec<PlayerInfo> {
        let mut v: Vec<_> = self
            .lock()
            .values()
            .filter_map(|e| e.shown.as_ref())
            .filter(|s| s.me.map == map)
            .map(|s| s.me.clone())
            .collect();
        v.sort_by_key(|p| p.id);
        v
    }

    /// Tin của server (kênh 2) tới mọi người đang trong game. Trả số người nhận.
    pub fn announce(&self, text: &str) -> usize {
        // Làm sạch và cắt như chat của người chơi (dài quá thì cắt, không bỏ), để gói không vượt cỡ tối đa.
        let text: String = crate::chat::clean_lossy(text);
        if text.is_empty() {
            return 0;
        }
        send_all(
            &mut self.lock(),
            s2c::CHAT,
            &chat_body(Channel::Server, 0, "", &text),
        )
    }

    /// Có đang trong game không (kể cả đang vào).
    pub fn is_online(&self, char_id: i64) -> bool {
        self.lock().contains_key(&char_id)
    }

    /// Gửi một gói cho các nhân vật `ids` đang trong game (bản đồ nào cũng được; boss thế giới). Trả số người nhận.
    pub(super) fn send_to(&self, ids: &[i64], opcode: u16, body: &[u8]) -> usize {
        let b: Arc<[u8]> = body.into();
        let mut players = self.lock();
        let mut n = 0;
        for id in ids {
            if let Some(e) = players.get_mut(id).filter(|e| e.shown.is_some()) {
                push(e, None, opcode, &b);
                n += 1;
            }
        }
        n
    }

    /// Gửi một gói cho mọi người đang hiện trên bản đồ `map` (gói Mobs khi boss thế giới xuất hiện, chết).
    pub(super) fn send_on_map(&self, map: u16, opcode: u16, body: &[u8]) {
        send_map(&mut self.lock(), map, None, opcode, &body.into());
    }

    /// Như `send_on_map` nhưng trừ nhân vật `except` (người đó nhận thẳng trong lượt trả lời của mình: đồ rơi).
    pub(super) fn send_on_map_except(&self, map: u16, except: i64, opcode: u16, body: &[u8]) {
        send_map(&mut self.lock(), map, Some(except), opcode, &body.into());
    }

    /// Giữ nhân vật `char_id` cho kết nối đang gọi. Kết nối khác đang giữ thì đẩy nó ra và chờ nó rời game xong
    /// (tối đa `KICK_WAIT`). Hết giờ chờ thì trả `None`.
    pub(super) async fn claim(self: &Arc<Self>, char_id: i64) -> Option<Session> {
        let until = tokio::time::Instant::now() + KICK_WAIT;
        loop {
            let mut alive = {
                let mut players = self.lock();
                match players.get_mut(&char_id) {
                    Some(e) if e.alive.has_changed().is_ok() => {
                        if let Some(k) = e.kick.take() {
                            let _ = k.send(KICK_OTHER.into());
                        }
                        e.alive.clone()
                    }
                    _ => {
                        // Không ai giữ, hoặc mục của một phiên đã chết mà không dọn được (task bị huỷ giữa chừng).
                        if let Some(old) = players.remove(&char_id) {
                            if let Some(s) = old.shown {
                                send_map(
                                    &mut players,
                                    s.me.map,
                                    None,
                                    s2c::PLAYER_LEAVE,
                                    &leave_body(char_id),
                                );
                            }
                        }
                        let (session, entry) = self.open(char_id);
                        players.insert(char_id, entry);
                        return Some(session);
                    }
                }
            };
            if tokio::time::timeout_at(until, alive.changed())
                .await
                .is_err()
            {
                return None;
            }
        }
    }

    fn open(self: &Arc<Self>, char_id: i64) -> (Session, Entry) {
        let token = self.next_token.fetch_add(1, Ordering::Relaxed);
        let (tx, rx) = mpsc::channel(QUEUE);
        let (kick_tx, kick_rx) = oneshot::channel();
        let (alive_tx, alive_rx) = watch::channel(());
        let session = Session {
            presence: self.clone(),
            char_id,
            token,
            rx: Some(rx),
            kick: Some(kick_rx),
            _alive: alive_tx,
            epoch: 0,
            move_due: None,
            level: 0,
            battle: false,
            map_chat: RateLimit::map(),
            world_chat: RateLimit::world(),
        };
        let entry = Entry {
            token,
            tx,
            kick: Some(kick_tx),
            alive: alive_rx,
            epoch: 0,
            shown: None,
        };
        (session, entry)
    }

    /// Bỏ mục của phiên `token` (nếu mục vẫn là của phiên đó) và báo người cùng bản đồ.
    fn remove(&self, char_id: i64, token: u64) {
        let mut players = self.lock();
        if players.get(&char_id).is_none_or(|e| e.token != token) {
            return;
        }
        if let Some(Shown { me, .. }) = players.remove(&char_id).and_then(|e| e.shown) {
            send_map(
                &mut players,
                me.map,
                None,
                s2c::PLAYER_LEAVE,
                &leave_body(char_id),
            );
        }
    }

    /// Hiện nhân vật lên bản đồ `me.map` (vào game, qua cổng): báo PlayerLeave cho bản đồ cũ nếu có, PlayerEnter cho
    /// người ở bản đồ mới. Trả những người đang ở bản đồ mới (không có mình), theo mã nhân vật.
    fn show(&self, s: &mut Session, me: PlayerInfo, now: Instant) -> Vec<PlayerInfo> {
        let id = s.char_id;
        let mut players = self.lock();
        let Some(e) = players.get_mut(&id).filter(|e| e.token == s.token) else {
            return Vec::new();
        };
        e.epoch += 1;
        s.epoch = e.epoch;
        let shown = Shown {
            me: me.clone(),
            sent: (me.x, me.y, me.state, me.facing),
            sent_at: now,
        };
        if let Some(old) = e.shown.replace(shown) {
            send_map(
                &mut players,
                old.me.map,
                Some(id),
                s2c::PLAYER_LEAVE,
                &leave_body(id),
            );
        }
        let mut others: Vec<_> = players
            .iter()
            .filter(|&(&k, _)| k != id)
            .filter_map(|(_, e)| e.shown.as_ref())
            .filter(|o| o.me.map == me.map)
            .map(|o| o.me.clone())
            .collect();
        others.sort_by_key(|p| p.id);
        send_map(
            &mut players,
            me.map,
            Some(id),
            s2c::PLAYER_ENTER,
            &body(me.write(Writer::new())),
        );
        others
    }

    /// Đổi vị trí, trạng thái, hướng (nếu có `pos`) và phát PlayerMove khi đã qua `MOVE_EVERY` từ lần phát trước.
    /// Chưa tới lúc thì trả lúc phải phát lại.
    fn step(&self, s: &Session, pos: Option<(u16, u16, u8, u8)>, now: Instant) -> Option<Instant> {
        let id = s.char_id;
        let mut players = self.lock();
        let e = players.get_mut(&id).filter(|e| e.token == s.token)?;
        let sh = e.shown.as_mut()?;
        if let Some((x, y, state, facing)) = pos {
            (sh.me.x, sh.me.y, sh.me.state, sh.me.facing) = (x, y, state, facing);
        }
        let at = (sh.me.x, sh.me.y, sh.me.state, sh.me.facing);
        if at == sh.sent {
            return None;
        }
        let due = sh.sent_at + MOVE_EVERY;
        if now < due {
            return Some(due);
        }
        (sh.sent, sh.sent_at) = (at, now);
        let map = sh.me.map;
        let b = body(
            Writer::new()
                .u64(id as u64)
                .u16(at.0)
                .u16(at.1)
                .u8(at.2)
                .u8(at.3),
        );
        send_map(&mut players, map, Some(id), s2c::PLAYER_MOVE, &b);
        None
    }

    /// Cấp hay trạng thái trận đổi: báo người cùng bản đồ (PlayerUpdate).
    fn update(&self, s: &Session, level: u16, battle: bool) {
        let id = s.char_id;
        let mut players = self.lock();
        let Some(sh) = players
            .get_mut(&id)
            .filter(|e| e.token == s.token)
            .and_then(|e| e.shown.as_mut())
        else {
            return;
        };
        (sh.me.level, sh.me.battle) = (level, battle);
        let map = sh.me.map;
        let b = body(Writer::new().u64(id as u64).u16(level).u8(battle as u8));
        send_map(&mut players, map, Some(id), s2c::PLAYER_UPDATE, &b);
    }

    /// Chat của người chơi (chữ đã làm sạch): kênh bản đồ tới người cùng bản đồ, kênh thế giới tới mọi người; cả
    /// người gửi cũng nhận (client hiện đúng chữ server đã làm sạch).
    fn say(&self, s: &Session, channel: Channel, text: &str) {
        let id = s.char_id;
        let mut players = self.lock();
        let Some(me) = players
            .get(&id)
            .filter(|e| e.token == s.token)
            .and_then(|e| e.shown.as_ref())
            .map(|sh| (sh.me.name.clone(), sh.me.map))
        else {
            return;
        };
        let b = chat_body(channel, id, &me.0, text);
        match channel {
            Channel::Map => send_map(&mut players, me.1, None, s2c::CHAT, &b),
            Channel::World | Channel::Server => {
                send_all(&mut players, s2c::CHAT, &b);
            }
        }
    }
}

/// Chờ việc tiếp theo cho kết nối: bị đẩy ra, hoặc một gói của người khác (bỏ gói của bản đồ đã rời). Chưa vào game
/// thì chờ mãi.
pub(super) async fn next(session: &mut Option<Session>) -> Event {
    let Some(s) = session.as_mut() else {
        return std::future::pending().await;
    };
    let Session {
        rx, kick, epoch, ..
    } = s;
    loop {
        tokio::select! {
            biased;
            r = async { kick.as_mut().expect("có kênh").await }, if kick.is_some() => {
                *kick = None;
                if let Ok(reason) = r {
                    return Event::Kick(reason);
                }
            }
            p = async { rx.as_mut().expect("có kênh").recv().await }, if rx.is_some() => match p {
                Some(p) if p.epoch.is_none_or(|e| e == *epoch) => return Event::Push(p),
                Some(_) => {}
                None => *rx = None,
            },
            else => return std::future::pending().await,
        }
    }
}

/// Làm việc `next` trả: ghi gói ra socket; bị đẩy ra thì gửi Kicked (`str lý do`) rồi trả lỗi để đóng kết nối.
pub(super) async fn deliver<W: AsyncWrite + Unpin>(w: &mut W, ev: Event) -> Result<(), String> {
    match ev {
        Event::Push(p) => send(w, p.opcode, &p.body).await,
        Event::Kick(reason) => {
            let _ = send(w, s2c::KICKED, &Writer::new().str(&reason).into_bytes()).await;
            Err(format!("bị đẩy ra: {reason}"))
        }
    }
}

/// Mỗi nhân vật một kết nối: giữ nhân vật `char_id` cho `conn`, đẩy kết nối cũ ra nếu có. `false` khi kết nối cũ
/// không rời game kịp.
pub(super) async fn claim(shared: &Shared, conn: &mut Conn, char_id: i64) -> bool {
    conn.session = None;
    conn.session = shared.presence.claim(char_id).await;
    conn.session.is_some()
}

/// Vừa vào bản đồ của `p` (vào game, qua cổng): hiện lên cho người cùng bản đồ, gửi Players (`u16 n`, n khối người
/// chơi) cho mình; quá `PLAYERS_PER_PACKET` người thì phần còn lại gửi bằng PlayerEnter.
pub(super) async fn enter_map<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    p: &Player,
) -> Result<(), String> {
    let battle = conn.fight.is_some();
    let Some(s) = conn.session.as_mut() else {
        return Ok(());
    };
    let me = PlayerInfo::of(&p.character, battle);
    (s.level, s.battle, s.move_due) = (me.level, battle, None);
    let others = shared.presence.show(s, me, Instant::now());
    let first = others.len().min(PLAYERS_PER_PACKET);
    let list = others[..first]
        .iter()
        .fold(Writer::new().u16(first as u16), |w, o| o.write(w));
    send(w, s2c::PLAYERS, &list.into_bytes()).await?;
    for o in &others[first..] {
        send(w, s2c::PLAYER_ENTER, &o.write(Writer::new()).into_bytes()).await?;
    }
    Ok(())
}

/// Move được nhận: đổi vị trí người khác thấy (phát đi theo `MOVE_EVERY`).
pub(super) fn moved(
    shared: &Shared,
    conn: &mut Conn,
    x: u16,
    y: u16,
    state: u8,
    facing: u8,
    now: Instant,
) {
    if let Some(s) = conn.session.as_mut() {
        s.move_due = shared.presence.step(s, Some((x, y, state, facing)), now);
    }
}

/// Lúc phải phát vị trí đang chờ, nếu có (vòng chính thức dậy lúc đó).
pub(super) fn due(conn: &Conn) -> Option<Instant> {
    conn.session.as_ref().and_then(|s| s.move_due)
}

/// Tới lúc thì phát vị trí đang chờ.
pub(super) fn flush(shared: &Shared, conn: &mut Conn, now: Instant) {
    if let Some(s) = conn.session.as_mut() {
        if s.move_due.is_some_and(|t| now >= t) {
            s.move_due = shared.presence.step(s, None, now);
        }
    }
}

/// Báo người cùng bản đồ nếu cấp (`level`, khi biết) hay trạng thái trận đổi.
pub(super) fn update(shared: &Shared, conn: &mut Conn, level: Option<u16>) {
    let battle = conn.fight.is_some();
    let Some(s) = conn.session.as_mut() else {
        return;
    };
    let level = level.unwrap_or(s.level);
    if (level, battle) == (s.level, s.battle) {
        return;
    }
    (s.level, s.battle) = (level, battle);
    shared.presence.update(s, level, battle);
}

/// Chat: `u8 kênh (0 bản đồ, 1 thế giới), str nội dung`. Kênh lạ thì đóng kết nối; tin trống, dài quá hay gửi
/// quá nhanh thì chỉ báo (Notice).
pub(super) async fn chat<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    code: u8,
    text: &str,
) -> Result<(), String> {
    let Some(channel) = Channel::from_client(code) else {
        return fail(w, &format!("Kênh chat không có: {code}")).await;
    };
    let Some(s) = conn.session.as_mut() else {
        return fail(w, "Chưa vào game").await;
    };
    let text = match chat::clean(text) {
        Ok(t) => t,
        Err(e) => return notice(w, &e).await,
    };
    let limit = match channel {
        Channel::Map => &mut s.map_chat,
        _ => &mut s.world_chat,
    };
    if !limit.allow(Instant::now()) {
        return notice(w, chat::TOO_FAST).await;
    }
    shared.presence.say(s, channel, &text);
    Ok(())
}

/// Gói nhiều người chơi cho test và client thử (`server::client`).
pub mod client {
    use super::*;

    /// Chat: `u8 kênh (0 bản đồ, 1 thế giới), str nội dung`.
    pub fn chat(channel: u8, text: &str) -> Vec<u8> {
        Writer::new().u8(channel).str(text).into_bytes()
    }

    /// Một người chơi khác như trong Players, PlayerEnter (`map` để 0: luôn là bản đồ đang đứng).
    pub fn read_player(rd: &mut Reader) -> Option<PlayerInfo> {
        let (id, name, level, element) = (rd.u64()? as i64, rd.str()?, rd.u16()?, rd.u8()?);
        let mut appearance = [0u8; 6];
        for v in appearance.iter_mut() {
            *v = rd.u8()?;
        }
        Some(PlayerInfo {
            id,
            name,
            level,
            element,
            appearance,
            map: 0,
            x: rd.u16()?,
            y: rd.u16()?,
            battle: rd.u8()? == 1,
            state: rd.u8()?,
            facing: rd.u8()?,
        })
    }

    /// Players: những người khác ở bản đồ vừa vào.
    pub fn players(payload: &[u8]) -> Option<Vec<PlayerInfo>> {
        let mut rd = Reader::new(payload);
        let v = (0..rd.u16()?)
            .map(|_| read_player(&mut rd))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(v)
    }

    /// PlayerEnter: một người vừa tới bản đồ.
    pub fn player_enter(payload: &[u8]) -> Option<PlayerInfo> {
        let mut rd = Reader::new(payload);
        let v = read_player(&mut rd)?;
        rd.done().then_some(v)
    }

    /// PlayerLeave: mã nhân vật vừa rời bản đồ.
    pub fn player_leave(payload: &[u8]) -> Option<i64> {
        let mut rd = Reader::new(payload);
        let v = rd.u64()? as i64;
        rd.done().then_some(v)
    }

    /// PlayerMove: `(mã nhân vật, x, y)`; trạng thái và hướng đọc bằng `player_move_state`.
    pub fn player_move(payload: &[u8]) -> Option<(i64, u16, u16)> {
        player_move_state(payload).map(|(id, x, y, _, _)| (id, x, y))
    }

    /// PlayerMove đủ: `(mã nhân vật, x, y, trạng thái, hướng)`.
    pub fn player_move_state(payload: &[u8]) -> Option<(i64, u16, u16, u8, u8)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()? as i64, rd.u16()?, rd.u16()?, rd.u8()?, rd.u8()?);
        rd.done().then_some(v)
    }

    /// PlayerUpdate: `(mã nhân vật, cấp, đang trong trận)`.
    pub fn player_update(payload: &[u8]) -> Option<(i64, u16, bool)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()? as i64, rd.u16()?, rd.u8()? == 1);
        rd.done().then_some(v)
    }

    /// Chat server gửi: `(kênh 0 bản đồ / 1 thế giới / 2 server, mã người gửi (0 là server), tên, nội dung)`.
    pub fn chat_message(payload: &[u8]) -> Option<(u8, i64, String, String)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u8()?, rd.u64()? as i64, rd.str()?, rd.str()?);
        rd.done().then_some(v)
    }

    /// Kicked: lý do bị đẩy ra.
    pub fn kicked(payload: &[u8]) -> Option<String> {
        let mut rd = Reader::new(payload);
        let v = rd.str()?;
        rd.done().then_some(v)
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn character(id: i64, name: &str, map: u16, x: u16) -> Character {
        Character {
            id,
            name: name.into(),
            level: 5,
            element: 1,
            map,
            x,
            y: 400,
            appearance: [1, 2, 3, 4, 5, 1],
            ..Default::default()
        }
    }

    fn info(id: i64, name: &str, map: u16, x: u16) -> PlayerInfo {
        PlayerInfo::of(&character(id, name, map, x), false)
    }

    /// Lấy hết gói đang chờ của một phiên (bỏ gói của bản đồ cũ như `next`).
    fn drain(s: &mut Session) -> Vec<(u16, Vec<u8>)> {
        let mut v = Vec::new();
        while let Ok(p) = s.rx.as_mut().unwrap().try_recv() {
            if p.epoch.is_none_or(|e| e == s.epoch) {
                v.push((p.opcode, p.body.to_vec()));
            }
        }
        v
    }

    #[tokio::test]
    async fn players_on_a_map_see_each_other_come_and_go() {
        let p = Arc::new(Presence::default());
        let now = Instant::now();
        let mut a = p.claim(1).await.unwrap();
        assert!(p.show(&mut a, info(1, "An", 1, 100), now).is_empty());
        let mut b = p.claim(2).await.unwrap();
        let seen = p.show(&mut b, info(2, "Bình", 1, 200), now);
        assert_eq!(seen, [info(1, "An", 1, 100)]);
        let got = drain(&mut a);
        assert_eq!(got.len(), 1);
        assert_eq!(got[0].0, s2c::PLAYER_ENTER);
        assert_eq!(got[0].1, info(2, "Bình", 1, 200).write(Writer::new()).0);

        // Người ở bản đồ khác không thấy.
        let mut c = p.claim(3).await.unwrap();
        assert!(p.show(&mut c, info(3, "Cường", 2, 50), now).is_empty());
        assert!(drain(&mut a).is_empty());

        // B qua bản đồ 2: A thấy B rời, C thấy B tới.
        p.show(&mut b, info(2, "Bình", 2, 60), now);
        assert_eq!(
            drain(&mut a),
            [(s2c::PLAYER_LEAVE, 2u64.to_be_bytes().to_vec())]
        );
        assert_eq!(drain(&mut c)[0].0, s2c::PLAYER_ENTER);
        assert_eq!(p.on_map(2).len(), 2);

        // B thoát: C thấy B rời.
        drop(b);
        assert_eq!(
            drain(&mut c),
            [(s2c::PLAYER_LEAVE, 2u64.to_be_bytes().to_vec())]
        );
        assert_eq!(p.online(), 2);
    }

    #[tokio::test]
    async fn moves_are_sent_at_most_once_per_interval() {
        let p = Arc::new(Presence::default());
        let t0 = Instant::now();
        let mut a = p.claim(1).await.unwrap();
        p.show(&mut a, info(1, "An", 1, 100), t0);
        let mut b = p.claim(2).await.unwrap();
        p.show(&mut b, info(2, "Bình", 1, 200), t0);
        drain(&mut a);

        // Ngay sau khi hiện: chờ tới t0 + MOVE_EVERY.
        assert_eq!(
            p.step(&b, Some((210, 400, 1, 1)), t0),
            Some(t0 + MOVE_EVERY)
        );
        assert_eq!(
            p.step(&b, Some((220, 400, 1, 1)), t0 + MOVE_EVERY / 2),
            Some(t0 + MOVE_EVERY)
        );
        assert!(drain(&mut a).is_empty());
        // Tới lúc: phát vị trí mới nhất, một gói.
        assert_eq!(p.step(&b, None, t0 + MOVE_EVERY), None);
        let mut want = 2u64.to_be_bytes().to_vec();
        want.extend([0, 220, 1, 144, 1, 1]);
        assert_eq!(drain(&mut a), [(s2c::PLAYER_MOVE, want)]);
        // Đứng yên: không phát lại.
        assert_eq!(p.step(&b, None, t0 + MOVE_EVERY * 5), None);
        assert!(drain(&mut a).is_empty());
    }

    #[tokio::test]
    async fn old_map_packets_are_dropped_after_a_portal() {
        let p = Arc::new(Presence::default());
        let now = Instant::now();
        let mut a = p.claim(1).await.unwrap();
        p.show(&mut a, info(1, "An", 1, 100), now);
        let mut b = p.claim(2).await.unwrap();
        p.show(&mut b, info(2, "Bình", 1, 200), now);
        // A chưa kịp đọc PlayerEnter của B thì đã qua bản đồ 2.
        p.show(&mut a, info(1, "An", 2, 100), now);
        assert!(drain(&mut a).is_empty(), "gói của bản đồ 1 bị bỏ");
        // Chat thế giới vẫn tới.
        p.say(&b, Channel::World, "chào");
        let got = drain(&mut a);
        assert_eq!(got[0].0, s2c::CHAT);
    }

    #[tokio::test]
    async fn a_second_claim_kicks_the_first_and_waits_for_it() {
        let p = Arc::new(Presence::default());
        let mut a = p.claim(7).await.unwrap();
        p.show(&mut a, info(7, "An", 1, 100), Instant::now());
        let p2 = p.clone();
        let second = tokio::spawn(async move { p2.claim(7).await });
        // A nhận lệnh đẩy ra; B còn chờ tới khi A bỏ phiên.
        let mut slot = Some(a);
        match next(&mut slot).await {
            Event::Kick(reason) => assert_eq!(reason, KICK_OTHER),
            Event::Push(_) => panic!("phải là Kick"),
        }
        tokio::time::sleep(Duration::from_millis(20)).await;
        assert!(!second.is_finished());
        drop(slot);
        let b = second.await.unwrap();
        assert!(b.is_some());
        assert_eq!(p.online(), 1);
        drop(b);
        assert_eq!(p.online(), 0);
    }

    #[tokio::test]
    async fn a_full_queue_kicks_the_slow_reader() {
        let p = Arc::new(Presence::default());
        let mut a = p.claim(1).await.unwrap();
        p.show(&mut a, info(1, "An", 1, 100), Instant::now());
        let mut b = p.claim(2).await.unwrap();
        p.show(&mut b, info(2, "Bình", 1, 100), Instant::now());
        for _ in 0..QUEUE + 1 {
            p.announce("bảo trì lúc 22 giờ");
        }
        // B không đọc gì: bị đẩy ra.
        assert_eq!(
            b.kick.as_mut().unwrap().try_recv().as_deref(),
            Ok(KICK_SLOW)
        );
        drain(&mut a);
    }
}
