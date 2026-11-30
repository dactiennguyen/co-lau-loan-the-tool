//! Ai đang trong game (`docs/rules/multiplayer.md`); dưới khoá `Presence` không chờ (`try_send`), không lấy khoá boss.

use std::collections::HashMap;
use std::sync::{Mutex, MutexGuard};

use tokio::sync::mpsc::error::TrySendError;
use tokio::sync::{mpsc, oneshot, watch};

use game_core::chat::{self, Channel, RateLimit};
use game_core::friends;

use crate::packets::friends::whisper_body;
use crate::packets::players::{body, chat_body, leave_body, move_body, players_body, update_body};
use crate::prelude::*;

/// Tối đa một PlayerMove mỗi người mỗi khoảng này; các bước ở giữa gộp lại.
pub const MOVE_EVERY: Duration = Duration::from_millis(100);

/// Số gói chờ ghi tối đa của một kết nối. Đầy thì kết nối đó bị đẩy ra (`KICK_SLOW`).
pub const QUEUE: usize = 256;

pub const KICK_WAIT: Duration = Duration::from_secs(15);

/// Số người tối đa trong một gói Players (gọn trong `MAX_FRAME`); còn lại gửi bằng PlayerEnter.
pub const PLAYERS_PER_PACKET: usize = 400;

pub const KICK_OTHER: &str = "Nhân vật đã vào game ở nơi khác";

pub const KICK_SLOW: &str = "Kết nối quá chậm, server đã ngắt";

pub const BUSY: &str = "Nhân vật đang thoát ở nơi khác, hãy thử lại";

pub const KICK_ADMIN: &str = "Bị quản trị viên đẩy ra khỏi game";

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
    pub battle: bool,
    /// Trạng thái di chuyển (`movement::state`) và hướng nhìn (0 trái, 1 phải).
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
            state: game_core::movement::state::STAND,
            facing: 1,
        }
    }
}

/// Một gói chờ ghi ra kết nối. `epoch` có thì chỉ ghi khi người nhận vẫn ở bản đồ lúc gửi.
pub(crate) struct Push {
    epoch: Option<u64>,
    opcode: u16,
    body: Arc<[u8]>,
}

pub(crate) enum Event {
    Push(Push),
    Kick(String),
}

struct Shown {
    me: PlayerInfo,
    sent: (u16, u16, u8, u8),
    sent_at: Instant,
}

struct Entry {
    /// Phiên nào giữ mục này (một kết nối vào game nhiều lần thì mỗi lần một phiên).
    token: u64,
    tx: mpsc::Sender<Push>,
    kick: Option<oneshot::Sender<String>>,
    /// Đóng khi phiên kết thúc (`Session` bị bỏ): người chờ đẩy ra biết lúc nào xong.
    alive: watch::Receiver<()>,
    epoch: u64,
    /// `None` khi đã giữ chỗ nhưng chưa hiện lên bản đồ nào (đang vào game).
    shown: Option<Shown>,
}

#[derive(Default)]
pub struct Presence {
    players: Mutex<HashMap<i64, Entry>>,
    next_token: AtomicU64,
}

/// Bỏ đi (`Drop`) là rời game: người cùng bản đồ nhận PlayerLeave, kết nối đang chờ đẩy ra được đi tiếp.
pub struct Session {
    presence: Arc<Presence>,
    char_id: i64,
    token: u64,
    rx: Option<mpsc::Receiver<Push>>,
    kick: Option<oneshot::Receiver<String>>,
    _alive: watch::Sender<()>,
    epoch: u64,
    move_due: Option<Instant>,
    level: u16,
    battle: bool,
    map_chat: RateLimit,
    world_chat: RateLimit,
    whisper_chat: RateLimit,
}

impl Session {
    /// Cấp gần nhất đã báo cho người khác (PlayerUpdate).
    pub(crate) fn level(&self) -> u16 {
        self.level
    }
}

impl Drop for Session {
    fn drop(&mut self) {
        self.presence.remove(self.char_id, self.token);
    }
}

/// Kênh đầy thì đẩy người đó ra.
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

    pub fn online(&self) -> usize {
        self.lock().len()
    }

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

    pub fn announce(&self, text: &str) -> usize {
        // Dài quá thì cắt chứ không bỏ, để gói không vượt cỡ tối đa.
        let text: String = game_core::chat::clean_lossy(text);
        if text.is_empty() {
            return 0;
        }
        send_all(
            &mut self.lock(),
            s2c::CHAT,
            &chat_body(Channel::Server, 0, "", &text),
        )
    }

    pub fn is_online(&self, char_id: i64) -> bool {
        self.lock().contains_key(&char_id)
    }

    pub(crate) fn send_to(&self, ids: &[i64], opcode: u16, body: &[u8]) -> usize {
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

    pub(crate) fn send_on_map(&self, map: u16, opcode: u16, body: &[u8]) {
        send_map(&mut self.lock(), map, None, opcode, &body.into());
    }

    pub(crate) fn send_on_map_except(&self, map: u16, except: i64, opcode: u16, body: &[u8]) {
        send_map(&mut self.lock(), map, Some(except), opcode, &body.into());
    }

    /// Kết nối khác đang giữ thì đẩy ra và chờ nó rời game (tối đa `KICK_WAIT`); hết giờ thì `None`.
    pub async fn claim(self: &Arc<Self>, char_id: i64) -> Option<Session> {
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

    /// Đẩy một người ra với câu `reason` và chờ kết nối đó rời game xong (đã lưu, tối đa `KICK_WAIT`).
    /// `None` khi người đó không online; `Some(false)` khi hết giờ chờ.
    pub async fn kick(&self, char_id: i64, reason: &str) -> Option<bool> {
        let mut alive = {
            let mut players = self.lock();
            let e = players.get_mut(&char_id)?;
            if let Some(k) = e.kick.take() {
                let _ = k.send(reason.to_string());
            }
            e.alive.clone()
        };
        let gone = async { while alive.changed().await.is_ok() {} };
        Some(tokio::time::timeout(KICK_WAIT, gone).await.is_ok())
    }

    /// Mọi người đã hiện trên bản đồ, theo mã nhân vật.
    pub fn everyone(&self) -> Vec<PlayerInfo> {
        let mut v: Vec<_> = self
            .lock()
            .values()
            .filter_map(|e| e.shown.as_ref())
            .map(|s| s.me.clone())
            .collect();
        v.sort_by_key(|p| p.id);
        v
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
            whisper_chat: RateLimit::map(),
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

    /// Chỉ bỏ khi mục vẫn là của phiên `token`.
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

    /// Báo PlayerLeave cho bản đồ cũ, PlayerEnter cho bản đồ mới; trả người ở bản đồ mới, trừ mình.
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

    /// Phát PlayerMove khi đã qua `MOVE_EVERY`; chưa tới lúc thì trả lúc phải phát lại.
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
        let b = move_body(id, at);
        send_map(&mut players, map, Some(id), s2c::PLAYER_MOVE, &b);
        None
    }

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
        let b = update_body(id, level, battle);
        send_map(&mut players, map, Some(id), s2c::PLAYER_UPDATE, &b);
    }

    /// Chat riêng: người nhận và người gửi cùng nhận gói Whisper. `Err` khi người nhận không trong game.
    fn whisper(&self, s: &Session, to: i64, text: &str) -> Result<(), &'static str> {
        let mut players = self.lock();
        let name = |e: Option<&Entry>| {
            e.and_then(|e| e.shown.as_ref())
                .map(|sh| sh.me.name.clone())
        };
        let Some(me) = name(players.get(&s.char_id).filter(|e| e.token == s.token)) else {
            return Err("Chưa vào game");
        };
        let Some(them) = name(players.get(&to)) else {
            return Err(friends::NOT_ONLINE);
        };
        let b = whisper_body(s.char_id, &me, to, &them, text);
        for id in [to, s.char_id] {
            if let Some(e) = players.get_mut(&id) {
                push(e, None, s2c::WHISPER, &b);
            }
        }
        Ok(())
    }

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

/// Bỏ gói của bản đồ đã rời; chưa vào game thì chờ mãi.
pub(crate) async fn next(session: &mut Option<Session>) -> Event {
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

pub(crate) async fn deliver<W: AsyncWrite + Unpin>(w: &mut W, ev: Event) -> Result<(), String> {
    match ev {
        Event::Push(p) => send(w, p.opcode, &p.body).await,
        Event::Kick(reason) => {
            let _ = send(w, s2c::KICKED, &Writer::new().str(&reason).into_bytes()).await;
            Err(format!("bị đẩy ra: {reason}"))
        }
    }
}

/// `false` khi kết nối cũ không rời game kịp.
pub(crate) async fn claim(shared: &Shared, conn: &mut Conn, char_id: i64) -> bool {
    conn.session = None;
    conn.session = shared.presence.claim(char_id).await;
    conn.session.is_some()
}

pub(crate) async fn enter_map<W: AsyncWrite + Unpin>(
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
    send(w, s2c::PLAYERS, &players_body(&others[..first])).await?;
    for o in &others[first..] {
        send(w, s2c::PLAYER_ENTER, &o.write(Writer::new()).into_bytes()).await?;
    }
    Ok(())
}

pub(crate) fn moved(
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

pub(crate) fn due(conn: &Conn) -> Option<Instant> {
    conn.session.as_ref().and_then(|s| s.move_due)
}

pub(crate) fn flush(shared: &Shared, conn: &mut Conn, now: Instant) {
    if let Some(s) = conn.session.as_mut() {
        if s.move_due.is_some_and(|t| now >= t) {
            s.move_due = shared.presence.step(s, None, now);
        }
    }
}

pub(crate) fn update(shared: &Shared, conn: &mut Conn, level: Option<u16>) {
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

pub(crate) async fn chat<W: AsyncWrite + Unpin>(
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

/// Chat riêng (`docs/rules/friends.md`): làm sạch như chat, giới hạn tần suất như kênh bản đồ.
pub(crate) async fn whisper<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    to: i64,
    text: &str,
) -> Result<(), String> {
    let Some(s) = conn.session.as_mut() else {
        return fail(w, "Chưa vào game").await;
    };
    if to == s.char_id {
        return notice(w, friends::WHISPER_SELF).await;
    }
    let text = match chat::clean(text) {
        Ok(t) => t,
        Err(e) => return notice(w, &e).await,
    };
    if !s.whisper_chat.allow(Instant::now()) {
        return notice(w, chat::TOO_FAST).await;
    }
    match shared.presence.whisper(s, to, &text) {
        Ok(()) => Ok(()),
        Err(e) => notice(w, e).await,
    }
}

#[cfg(test)]
mod tests;
