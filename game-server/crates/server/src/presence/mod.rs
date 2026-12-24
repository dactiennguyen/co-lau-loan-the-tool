//! Ai đang trong game (`docs/rules/multiplayer.md`); dưới khoá `Presence` không chờ (`try_send`), không lấy khoá boss.

use std::collections::HashMap;
use std::sync::{Mutex, MutexGuard};

use tokio::sync::mpsc::error::TrySendError;
use tokio::sync::{mpsc, oneshot, watch};

use game_core::chat::{self, Channel, ChatError, RateLimit};
use game_core::friends::FriendsError;
use game_core::zones::{self, Room, ZonesError};

use crate::packets::friends::whisper_body;
use game_core::items::Look;

use crate::packets::players::{
    body, chat_body, leave_body, look_body, move_body, player_hp_body, players_body, update_body,
};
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
    /// Khu trong bản đồ (`docs/rules/zones.md`); chỉ người cùng bản đồ, cùng khu thấy nhau.
    pub zone: u8,
    /// Ở Doanh Trại: mã sứ quân chủ khu (mỗi sứ quân một khu, `Pick::Camp`); 0 ở nơi khác.
    pub camp: u32,
    pub x: u16,
    pub y: u16,
    pub battle: bool,
    /// Trạng thái di chuyển (`movement::state`) và hướng nhìn (0 trái, 1 phải).
    pub state: u8,
    pub facing: u8,
    /// Máu người khác thấy ở thẻ mục tiêu; đổi thì nhận PlayerHp.
    pub hp: Hp,
    /// Thú cưng và đồ đang mặc (`items::look`): người khác vẽ theo đây, đổi thì nhận PlayerLook.
    pub look: Look,
}

/// Máu của một người chơi cho người khác (thẻ mục tiêu "tên lv cấp: máu/máu tối đa", như `sqcc.t`/`sqcc.s` của bản ghi
/// `s2c/1167` game gốc): máu tối đa sau đồ và chỉ số, đúng số của CharacterInfo; máu hiện tại không vượt máu tối đa.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Hp {
    pub now: u32,
    pub max: u32,
}

impl Hp {
    pub fn of(cat: &Catalog, p: &Player) -> Self {
        let max = stats::of(cat, p).max_hp;
        Self {
            now: p.character.hp.min(max),
            max,
        }
    }
}

impl PlayerInfo {
    pub fn room(&self) -> Room {
        (self.map, self.zone)
    }

    pub fn of(c: &Character, battle: bool) -> Self {
        Self {
            id: c.id,
            name: c.name.clone(),
            level: c.level,
            element: c.element,
            appearance: c.appearance,
            map: c.map,
            zone: 0,
            camp: 0,
            x: c.x,
            y: c.y,
            battle,
            state: game_core::movement::state::STAND,
            facing: 1,
            hp: Hp::default(),
            look: Look::NONE,
        }
    }
}

/// Một gói chờ ghi ra kết nối. `epoch` có thì chỉ ghi khi người nhận vẫn ở bản đồ lúc gửi.
pub(crate) struct Push {
    epoch: Option<u64>,
    opcode: u16,
    body: Arc<[u8]>,
}

#[cfg(test)]
impl Push {
    /// Mã gói và thân (test).
    pub(crate) fn parts(&self) -> (u16, &[u8]) {
        (self.opcode, &self.body)
    }
}

pub(crate) enum Event {
    Push(Push),
    Kick(String),
    /// Bản `[gear]` vừa đổi (khoá `gear` của quản trị), hay Kim ủng hộ vừa được cộng thẳng (`donate.rs`): phiên đọc lại
    /// nhân vật, gửi lại gói nhân vật, túi, đồ mặc (`handlers::gear::refresh`).
    Refresh,
    /// Kiểm chỗ đứng theo sứ quân (`handlers::clan::raid::over`): lượt Tiễu phỉ đã kết thúc `return_secs` (người ở ải về
    /// Doanh Trại), hay sứ quân của người này đổi (rời, bị trục xuất, giải tán: người ở Doanh Trại, ải về chỗ rời trại).
    RaidOver,
    /// Chỉ đánh thức vòng chờ của phiên, để các `watch` đầu vòng thấy cấu hình vừa đổi (`handlers::spend::watch`), hay tiền
    /// nạp vừa vào (`handlers::topup::stale`).
    Wake,
}

/// Mã gói nội bộ trong hàng đợi (không ra mạng, không trùng mã gói nào): `Event::Refresh`, `Event::RaidOver`, `Event::Wake`.
const REFRESH: u16 = u16::MAX;
const RAID_OVER: u16 = u16::MAX - 1;
const WAKE: u16 = u16::MAX - 2;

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

/// Tên người gửi của tin server chỉ vào khung chat (không lên thanh tin chạy), xem [`Presence::announce_chat_only`].
pub const CHAT_ONLY: &str = "chat";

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
    look: Look,
    hp: Hp,
    map_chat: RateLimit,
    world_chat: RateLimit,
    whisper_chat: RateLimit,
    zone: u8,
}

impl Session {
    /// Cấp gần nhất đã báo cho người khác (PlayerUpdate).
    pub(crate) fn level(&self) -> u16 {
        self.level
    }

    /// Khu đang đứng (đặt khi vào bản đồ hay đổi khu).
    pub(crate) fn zone(&self) -> u8 {
        self.zone
    }
}

impl Drop for Session {
    fn drop(&mut self) {
        self.presence.remove(self.char_id, self.token);
    }
}

/// Chọn khu khi vào bản đồ.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(crate) enum Pick {
    /// Khu đầu còn chỗ (`zones::pick`).
    Auto,
    /// Đúng khu này (đổi khu); đầy thì từ chối.
    Zone(u8),
    /// Doanh Trại của sứ quân này: khu đang có người cùng sứ quân, không thì khu trống đầu tiên (docs/rules/clan.md#doanh-trại).
    Camp(u32),
    /// Khu Công thành của sứ quân này ở bản đồ của một châu (docs/rules/clan.md#12-châu): khu Công thành đang có người cùng
    /// sứ quân, không thì khu Công thành trống đầu tiên.
    Siege(u32),
    /// Chiến trường Tranh Bá (docs/rules/clan.md#tranh-bá-sứ-quân): khu theo `game_core::clan::war::pick_zone`.
    War(WarPick),
}

/// Chọn khu ở chiến trường Tranh Bá: luật của buổi, sứ quân mình, khu cũ, số bốc, chỗ đang giữ cho người vừa rời.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(crate) struct WarPick {
    pub(crate) clan: u32,
    pub(crate) prev: Option<u8>,
    pub(crate) roll: u64,
    pub(crate) zones: u8,
    pub(crate) zone_max: u8,
    pub(crate) clan_max: u8,
    /// Chỗ đang giữ cho người vừa rời chiến trường (không tính mình), theo khu: tổng, của sứ quân mình.
    pub(crate) held: [u16; WAR_ZONES],
    pub(crate) held_clan: [u16; WAR_ZONES],
    /// Bỏ giới hạn người: khu ít người nhất (lần kiểm trước khi đưa tới đã qua mà người khác vào trước).
    pub(crate) force: bool,
}

/// Số khu tối đa của chiến trường Tranh Bá.
pub(crate) const WAR_ZONES: usize = game_core::clan::war::ZONES_MAX as usize;

/// Khu cho `pick` ở chiến trường `map` (người đang hiện, trừ `id`, cộng chỗ đang giữ).
fn war_zone(
    players: &HashMap<i64, Entry>,
    id: i64,
    map: u16,
    pick: &WarPick,
) -> Result<u8, ZonesError> {
    let mut loads = [game_core::clan::war::ZoneLoad::default(); WAR_ZONES];
    for (z, l) in loads.iter_mut().enumerate() {
        l.total = pick.held[z];
        l.clan = pick.held_clan[z];
    }
    for sh in players
        .iter()
        .filter(|(&k, _)| k != id)
        .filter_map(|(_, e)| e.shown.as_ref())
        .filter(|sh| sh.me.map == map)
    {
        if let Some(l) = loads.get_mut(sh.me.zone as usize) {
            l.total = l.total.saturating_add(1);
            if pick.clan != 0 && sh.me.camp == pick.clan {
                l.clan = l.clan.saturating_add(1);
            }
        }
    }
    let zones = (pick.zones as usize).clamp(1, WAR_ZONES);
    if pick.force {
        // Khu ít người nhất còn chỗ cho sứ quân mình; hết thì khu ít người nhất (người gọi đưa về chỗ rời, `war::evict`).
        let fits = |z: &usize| {
            loads[*z].total < pick.zone_max as u16 && loads[*z].clan < pick.clan_max as u16
        };
        let least = (0..zones)
            .filter(fits)
            .min_by_key(|&z| (loads[z].total, z))
            .or_else(|| (0..zones).min_by_key(|&z| (loads[z].total, z)))
            .unwrap_or(0);
        return Ok(least as u8);
    }
    let r = game_core::clan::WarRules {
        zones: pick.zones,
        zone_max: pick.zone_max,
        clan_zone_max: pick.clan_max,
        ..game_core::clan::WarRules::default()
    };
    game_core::clan::war::pick_zone(&r, &loads[..zones], pick.prev, pick.roll)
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
    room: Room,
    except: Option<i64>,
    opcode: u16,
    body: &Arc<[u8]>,
) {
    for (&id, e) in players.iter_mut() {
        if Some(id) == except || e.shown.as_ref().is_none_or(|s| s.me.room() != room) {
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

    /// Tin hệ thống cho cả server: dòng "Hệ thống" trong khung chat và thanh tin chạy của game.
    pub fn announce(&self, text: &str) -> usize {
        self.announce_as(text, "")
    }

    /// Tin hệ thống chỉ vào khung chat, không lên thanh tin chạy (tin boss bản đồ, chủ game chọn 05/12). Đánh dấu bằng tên
    /// người gửi [`CHAT_ONLY`]: tin server trước giờ để tên trống, game cũ bỏ qua tên khi người gửi là 0.
    pub fn announce_chat_only(&self, text: &str) -> usize {
        self.announce_as(text, CHAT_ONLY)
    }

    fn announce_as(&self, text: &str, name: &str) -> usize {
        // Dài quá thì cắt chứ không bỏ, để gói không vượt cỡ tối đa.
        let text: String = game_core::chat::clean_lossy(text);
        if text.is_empty() {
            return 0;
        }
        send_all(
            &mut self.lock(),
            s2c::CHAT,
            &chat_body(Channel::Server, 0, name, &text),
        )
    }

    pub fn is_online(&self, char_id: i64) -> bool {
        self.lock().contains_key(&char_id)
    }

    /// Mã các nhân vật đang online (như `is_online`), theo mã.
    pub fn online_ids(&self) -> Vec<i64> {
        let mut v: Vec<i64> = self.lock().keys().copied().collect();
        v.sort_unstable();
        v
    }

    /// Người đang hiện trên một bản đồ có mã `char_id`.
    pub(crate) fn info(&self, char_id: i64) -> Option<PlayerInfo> {
        self.lock()
            .get(&char_id)
            .and_then(|e| e.shown.as_ref())
            .map(|s| s.me.clone())
    }

    /// Người đang hiện trên một bản đồ có tên `name` (không phân biệt hoa thường, như tên nhân vật là duy nhất).
    pub(crate) fn find_by_name(&self, name: &str) -> Option<PlayerInfo> {
        let key = game_core::model::name_key(name);
        self.lock()
            .values()
            .filter_map(|e| e.shown.as_ref())
            .find(|s| game_core::model::name_key(&s.me.name) == key)
            .map(|s| s.me.clone())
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

    /// Mọi người đang hiện trên bản đồ nhận gói này; trả số người.
    pub(crate) fn send_everyone(&self, opcode: u16, body: &[u8]) -> usize {
        send_all(&mut self.lock(), opcode, &body.into())
    }

    /// Những người này (đang online) nhận `Event::Refresh`; trả số người.
    pub(crate) fn refresh(&self, ids: &[i64]) -> usize {
        self.send_to(ids, REFRESH, &[])
    }

    /// Mọi người đang hiện trên bản đồ nhận `Event::Refresh`; trả số người.
    pub(crate) fn refresh_all(&self) -> usize {
        send_all(&mut self.lock(), REFRESH, &Arc::from(&[][..]))
    }

    /// Những người này (đang online) nhận `Event::Wake`; trả số người.
    pub(crate) fn wake(&self, ids: &[i64]) -> usize {
        self.send_to(ids, WAKE, &[])
    }

    /// Mọi người đang hiện trên bản đồ nhận `Event::Wake`; trả số người.
    pub(crate) fn wake_all(&self) -> usize {
        send_all(&mut self.lock(), WAKE, &Arc::from(&[][..]))
    }

    /// Còn khu cho `id` ở bản đồ chia khu theo sứ quân `map` (Doanh Trại, ải Tiễu phỉ) của sứ quân `clan`: khu có người
    /// cùng sứ quân, hay một khu trống. Kiểm trước khi đưa người tới (hết khu thì `show` trả `ZonesError::CampFull`).
    pub(crate) fn camp_has_room(&self, id: i64, map: u16, clan: u32) -> bool {
        let players = self.lock();
        let counts = zone_counts(&players, id, map);
        camp_zone(&players, id, map, clan, &counts).is_some()
    }

    /// Khu `id` sẽ vào ở chiến trường Tranh Bá `map` theo `pick` (kiểm trước khi đưa tới; `show` chọn lại lúc vào).
    pub(crate) fn war_room(&self, id: i64, map: u16, pick: &WarPick) -> Result<u8, ZonesError> {
        war_zone(&self.lock(), id, map, pick)
    }

    /// Những người này (đang online) nhận `Event::RaidOver`; trả số người.
    pub(crate) fn raid_over(&self, ids: &[i64]) -> usize {
        self.send_to(ids, RAID_OVER, &[])
    }

    pub(crate) fn send_in_room(&self, room: Room, opcode: u16, body: &[u8]) {
        send_map(&mut self.lock(), room, None, opcode, &body.into());
    }

    pub(crate) fn send_in_room_except(&self, room: Room, except: i64, opcode: u16, body: &[u8]) {
        send_map(&mut self.lock(), room, Some(except), opcode, &body.into());
    }

    /// Số người đang hiện ở từng khu của bản đồ.
    pub fn zone_counts(&self, map: u16) -> Vec<u8> {
        let mut counts = vec![0u8; zones::ZONES as usize];
        for s in self.lock().values().filter_map(|e| e.shown.as_ref()) {
            if s.me.map == map {
                if let Some(c) = counts.get_mut(s.me.zone as usize) {
                    *c = c.saturating_add(1);
                }
            }
        }
        counts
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
                                    s.me.room(),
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
            look: Look::NONE,
            hp: Hp::default(),
            map_chat: RateLimit::map(),
            world_chat: RateLimit::world(),
            whisper_chat: RateLimit::map(),
            zone: 0,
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
                me.room(),
                None,
                s2c::PLAYER_LEAVE,
                &leave_body(char_id),
            );
        }
    }

    /// Vào một khu: `zone` có thì vào đúng khu đó (đầy thì `Err`), không thì khu đầu còn chỗ của bản đồ.
    /// Báo PlayerLeave cho khu cũ, PlayerEnter cho khu mới; trả khu và người ở khu mới, trừ mình.
    pub(crate) fn show(
        &self,
        s: &mut Session,
        mut me: PlayerInfo,
        zone: Pick,
        now: Instant,
    ) -> Result<(u8, Vec<PlayerInfo>), ZonesError> {
        let id = s.char_id;
        let mut players = self.lock();
        if players.get(&id).is_none_or(|e| e.token != s.token) {
            return Ok((0, Vec::new()));
        }
        let counts = zone_counts(&players, id, me.map);
        me.camp = match zone {
            Pick::Camp(clan) | Pick::Siege(clan) => clan,
            Pick::War(w) => w.clan,
            _ => 0,
        };
        me.zone = match zone {
            Pick::Zone(z) if z >= zones::ZONES => return Err(ZonesError::NoSuchZone),
            Pick::Zone(z) if counts[z as usize] >= zones::ZONE_MAX => return Err(ZonesError::Full),
            Pick::Zone(z) => z,
            Pick::Auto => zones::pick(&counts),
            Pick::Camp(clan) => match camp_zone(&players, id, me.map, clan, &counts) {
                Some(z) => z,
                None => return Err(ZonesError::CampFull),
            },
            Pick::Siege(clan) => match siege_zone(&players, id, me.map, clan) {
                Some(z) => z,
                None => return Err(ZonesError::CampFull),
            },
            Pick::War(w) => war_zone(&players, id, me.map, &w)?,
        };
        let Some(e) = players.get_mut(&id) else {
            return Ok((0, Vec::new()));
        };
        e.epoch += 1;
        s.epoch = e.epoch;
        s.zone = me.zone;
        let shown = Shown {
            me: me.clone(),
            sent: (me.x, me.y, me.state, me.facing),
            sent_at: now,
        };
        if let Some(old) = e.shown.replace(shown) {
            send_map(
                &mut players,
                old.me.room(),
                Some(id),
                s2c::PLAYER_LEAVE,
                &leave_body(id),
            );
        }
        let mut others: Vec<_> = players
            .iter()
            .filter(|&(&k, _)| k != id)
            .filter_map(|(_, e)| e.shown.as_ref())
            .filter(|o| o.me.room() == me.room())
            .map(|o| o.me.clone())
            .collect();
        others.sort_by_key(|p| p.id);
        send_map(
            &mut players,
            me.room(),
            Some(id),
            s2c::PLAYER_ENTER,
            &body(me.write(Writer::new())),
        );
        Ok((me.zone, others))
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
        let room = sh.me.room();
        let b = move_body(id, at);
        send_map(&mut players, room, Some(id), s2c::PLAYER_MOVE, &b);
        None
    }

    fn update(&self, s: &Session, level: u16, battle: bool) {
        self.tell(s, s2c::PLAYER_UPDATE, |me| {
            (me.level, me.battle) = (level, battle);
            update_body(me.id, level, battle)
        });
    }

    /// Máu hay máu tối đa đổi: cả khu nhận PlayerHp.
    fn tell_hp(&self, s: &Session, hp: Hp) {
        self.tell(s, s2c::PLAYER_HP, |me| {
            me.hp = hp;
            player_hp_body(me.id, hp)
        });
    }

    /// Đổi đồ hay thú cưng: cả khu nhận PlayerLook (như `s2c/1166` của game gốc).
    fn restyle(&self, s: &Session, look: Look) {
        self.tell(s, s2c::PLAYER_LOOK, |me| {
            me.look = look;
            look_body(me.id, &look)
        });
    }

    /// Tên hay khối lựa chọn đổi (Đổi tên, Ngoại hình: docs/rules/profile.md): sửa bản ghi đang hiện, người khác cùng khu nhận
    /// PlayerLeave rồi PlayerEnter với bản mới để vẽ lại cả tên lẫn hình. Chưa hiện thì thôi.
    fn reshow(&self, s: &Session, name: &str, appearance: Appearance) {
        let id = s.char_id;
        let mut players = self.lock();
        let Some(sh) = players
            .get_mut(&id)
            .filter(|e| e.token == s.token)
            .and_then(|e| e.shown.as_mut())
        else {
            return;
        };
        sh.me.name = name.to_string();
        sh.me.appearance = appearance;
        let room = sh.me.room();
        let enter = body(sh.me.write(Writer::new()));
        send_map(
            &mut players,
            room,
            Some(id),
            s2c::PLAYER_LEAVE,
            &leave_body(id),
        );
        send_map(&mut players, room, Some(id), s2c::PLAYER_ENTER, &enter);
    }

    /// Sửa bản ghi đang hiện của `s` rồi gửi gói `opcode` cho người khác cùng khu; chưa hiện thì thôi.
    fn tell(&self, s: &Session, opcode: u16, f: impl FnOnce(&mut PlayerInfo) -> Arc<[u8]>) {
        let id = s.char_id;
        let mut players = self.lock();
        let Some(sh) = players
            .get_mut(&id)
            .filter(|e| e.token == s.token)
            .and_then(|e| e.shown.as_mut())
        else {
            return;
        };
        let b = f(&mut sh.me);
        let room = sh.me.room();
        send_map(&mut players, room, Some(id), opcode, &b);
    }

    /// Chat riêng: người nhận và người gửi cùng nhận gói Whisper. `Err` khi người nhận không trong game.
    fn whisper(&self, s: &Session, to: i64, text: &str) -> Result<(), GameError> {
        let mut players = self.lock();
        let name = |e: Option<&Entry>| {
            e.and_then(|e| e.shown.as_ref())
                .map(|sh| sh.me.name.clone())
        };
        let Some(me) = name(players.get(&s.char_id).filter(|e| e.token == s.token)) else {
            return Err(CommonError::NotInGame.into());
        };
        let Some(them) = name(players.get(&to)) else {
            return Err(FriendsError::NotOnline.into());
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
            .map(|sh| (sh.me.name.clone(), sh.me.room()))
        else {
            return;
        };
        let b = chat_body(channel, id, &me.0, text);
        match channel {
            Channel::Map => send_map(&mut players, me.1, None, s2c::CHAT, &b),
            Channel::World | Channel::Server => {
                send_all(&mut players, s2c::CHAT, &b);
            }
            // `say_to` gửi kênh sứ quân.
            Channel::Clan => {}
        }
    }

    /// Chat của `s` chỉ tới `ids` (kênh sứ quân: thành viên cùng sứ quân, kể cả người gửi).
    fn say_to(&self, s: &Session, ids: &[i64], channel: Channel, text: &str) {
        let id = s.char_id;
        let mut players = self.lock();
        let Some(name) = players
            .get(&id)
            .filter(|e| e.token == s.token)
            .and_then(|e| e.shown.as_ref())
            .map(|sh| sh.me.name.clone())
        else {
            return;
        };
        let b = chat_body(channel, id, &name, text);
        for to in ids {
            if let Some(e) = players.get_mut(to).filter(|e| e.shown.is_some()) {
                push(e, None, s2c::CHAT, &b);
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
                Some(p) if p.opcode == REFRESH => return Event::Refresh,
                Some(p) if p.opcode == RAID_OVER => return Event::RaidOver,
                Some(p) if p.opcode == WAKE => return Event::Wake,
                Some(p) if p.epoch.is_none_or(|e| e == *epoch) => return Event::Push(p),
                Some(_) => {}
                None => *rx = None,
            },
            else => return std::future::pending().await,
        }
    }
}

pub(crate) async fn deliver<W: AsyncWrite + Unpin>(w: &mut W, ev: Event) -> SessionResult {
    match ev {
        Event::Push(p) => send(w, p.opcode, &p.body).await,
        // Vòng chính (`router::run`) tự xử lý; tới đây thì bỏ qua.
        Event::Refresh | Event::RaidOver | Event::Wake => Ok(()),
        Event::Kick(reason) => {
            let _ = send(w, s2c::KICKED, &crate::packets::auth::reason_body(&reason)).await;
            Err(SessionError::Kicked(reason.to_string()))
        }
    }
}

/// `false` khi kết nối cũ không rời game kịp.
pub(crate) async fn claim(shared: &Shared, conn: &mut Conn, char_id: i64) -> bool {
    conn.session = None;
    conn.session = shared.presence.claim(char_id).await;
    conn.session.is_some()
}

/// Số người (trừ `id`) đang hiện ở từng khu của bản đồ `map`.
fn zone_counts(players: &HashMap<i64, Entry>, id: i64, map: u16) -> Vec<u8> {
    let mut counts = vec![0u8; zones::ZONES as usize];
    for sh in players
        .iter()
        .filter(|(&k, _)| k != id)
        .filter_map(|(_, e)| e.shown.as_ref())
    {
        if sh.me.map == map {
            if let Some(c) = counts.get_mut(sh.me.zone as usize) {
                *c = c.saturating_add(1);
            }
        }
    }
    counts
}

/// Khu của sứ quân `clan` ở bản đồ chia khu theo sứ quân: khu có người cùng sứ quân, không có thì khu trống đầu tiên;
/// `None` khi hết khu.
fn camp_zone(
    players: &HashMap<i64, Entry>,
    id: i64,
    map: u16,
    clan: u32,
    counts: &[u8],
) -> Option<u8> {
    let mates = players
        .iter()
        .filter(|(&k, _)| k != id && clan != 0)
        .filter_map(|(_, e)| e.shown.as_ref())
        .find(|sh| sh.me.map == map && sh.me.camp == clan)
        .map(|sh| sh.me.zone);
    mates.or_else(|| (0..zones::ZONES).find(|&z| counts[z as usize] == 0))
}

/// Khu Công thành của sứ quân `clan` ở bản đồ `map`: khu Công thành có người cùng sứ quân, không thì khu Công thành
/// trống đầu tiên; `None` khi hết khu.
fn siege_zone(players: &HashMap<i64, Entry>, id: i64, map: u16, clan: u32) -> Option<u8> {
    let here: Vec<&PlayerInfo> = players
        .iter()
        .filter(|(&k, _)| k != id)
        .filter_map(|(_, e)| e.shown.as_ref())
        .map(|sh| &sh.me)
        .filter(|me| me.map == map && zones::is_siege_zone(me.zone))
        .collect();
    let mates = here
        .iter()
        .find(|me| clan != 0 && me.camp == clan)
        .map(|me| me.zone);
    mates.or_else(|| {
        (zones::SIEGE_ZONE_FIRST..=u8::MAX).find(|&z| here.iter().all(|me| me.zone != z))
    })
}

/// Vào bản đồ của `c` (sau khi đăng nhập, qua cổng, đổi khu): chọn khu, báo người khác. Gửi danh sách người bằng
/// `send_players` sau gói Mobs của khu đó. `look`, `hp` `None` là giữ giá trị đã báo (đổi khu).
pub(crate) fn join(
    shared: &Shared,
    conn: &mut Conn,
    c: &Character,
    look: Option<Look>,
    hp: Option<Hp>,
    zone: Pick,
) -> Result<Vec<PlayerInfo>, ZonesError> {
    let battle = conn.in_battle();
    let Some(s) = conn.session.as_mut() else {
        return Ok(Vec::new());
    };
    let look = look.unwrap_or(s.look);
    let hp = hp.unwrap_or(s.hp);
    let me = PlayerInfo {
        look,
        hp,
        ..PlayerInfo::of(c, battle)
    };
    let (level, prev) = (me.level, (s.level, s.battle, s.look, s.hp, s.move_due));
    (s.level, s.battle, s.look, s.hp, s.move_due) = (level, battle, look, hp, None);
    match shared.presence.show(s, me, zone, Instant::now()) {
        Ok((_, others)) => Ok(others),
        Err(e) => {
            (s.level, s.battle, s.look, s.hp, s.move_due) = prev;
            Err(e)
        }
    }
}

pub(crate) async fn send_players<W: AsyncWrite + Unpin>(
    w: &mut W,
    others: &[PlayerInfo],
) -> SessionResult {
    let first = others.len().min(PLAYERS_PER_PACKET);
    send(w, s2c::PLAYERS, &players_body(&others[..first])).await?;
    for o in &others[first..] {
        send(w, s2c::PLAYER_ENTER, &o.write(Writer::new()).into_bytes()).await?;
    }
    Ok(())
}

/// Khu đang đứng của kết nối (0 khi chưa vào game).
pub(crate) fn zone(conn: &Conn) -> u8 {
    conn.session.as_ref().map_or(0, Session::zone)
}

/// Đang mặc cánh (`Look::wing` của đồ đã báo, cập nhật sau mỗi lần đổi đồ): client bay được (docs/rules/movement.md#bay-bằng-cánh).
pub(crate) fn winged(conn: &Conn) -> bool {
    conn.session.as_ref().is_some_and(|s| s.look.wing > 0)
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

/// `level`, `look`, `hp` `None` là giữ giá trị đã báo. Cấp, trận đổi thì gửi PlayerUpdate; đồ, thú cưng đổi thì
/// PlayerLook; máu hay máu tối đa đổi thì PlayerHp (chỉ khi khác lần báo trước).
pub(crate) fn update(
    shared: &Shared,
    conn: &mut Conn,
    level: Option<u16>,
    look: Option<Look>,
    hp: Option<Hp>,
) {
    let battle = conn.in_battle();
    let Some(s) = conn.session.as_mut() else {
        return;
    };
    let level = level.unwrap_or(s.level);
    if (level, battle) != (s.level, s.battle) {
        (s.level, s.battle) = (level, battle);
        shared.presence.update(s, level, battle);
    }
    if let Some(look) = look.filter(|l| *l != s.look) {
        s.look = look;
        shared.presence.restyle(s, look);
    }
    if let Some(hp) = hp.filter(|h| *h != s.hp) {
        s.hp = hp;
        shared.presence.tell_hp(s, hp);
    }
}

/// Tên hay khối lựa chọn của nhân vật vừa đổi (`handlers::profile`): người khác cùng khu thấy bản mới ngay (chat, chat riêng,
/// tìm theo tên cũng dùng tên mới).
pub(crate) fn reshow(shared: &Shared, conn: &Conn, name: &str, appearance: Appearance) {
    if let Some(s) = conn.session.as_ref() {
        shared.presence.reshow(s, name, appearance);
    }
}

/// Danh hiệu đang đeo hết hạn lúc đang trong trận (`handlers::titles::watch`): bỏ khỏi dáng đang hiện, cả khu nhận PlayerLook;
/// đồ, thú cưng giữ nguyên như lần báo gần nhất.
pub(crate) fn drop_title(shared: &Shared, conn: &mut Conn) {
    let Some(look) = conn.session.as_ref().map(|s| Look { title: 0, ..s.look }) else {
        return;
    };
    update(shared, conn, None, Some(look), None);
}

pub(crate) async fn chat<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    code: u8,
    text: &str,
) -> SessionResult {
    let Some(channel) = Channel::from_client(code) else {
        return fail_with(w, &ChatError::NoSuchChannel { channel: code }).await;
    };
    let mates = match channel {
        Channel::Clan => match conn.character_id {
            Some(me) => crate::handlers::clan::mates(shared, me).await,
            None => Vec::new(),
        },
        _ => Vec::new(),
    };
    let Some(s) = conn.session.as_mut() else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    if channel == Channel::Clan && mates.is_empty() {
        return notice_with(w, &game_core::clan::ClanError::NotInClan).await;
    }
    let text = match chat::clean(text) {
        Ok(t) => t,
        Err(e) => return notice_with(w, &e).await,
    };
    let limit = match channel {
        Channel::Map => &mut s.map_chat,
        _ => &mut s.world_chat,
    };
    if !limit.allow(Instant::now()) {
        return notice_with(w, &ChatError::TooFast).await;
    }
    if channel == Channel::Clan {
        // Từ cấm thay bằng `*` từng ký tự (docs/rules/clan.md#lọc-từ-cấm): cả người gửi và lịch sử kênh thấy bản đã che.
        let text = shared.cat().clan_rules.mask_chat(&text);
        shared.presence.say_to(s, &mates, channel, &text);
        let me = s.char_id;
        crate::handlers::clan::said(shared, me, &text).await;
    } else {
        shared.presence.say(s, channel, &text);
    }
    Ok(())
}

/// Chat trong trận khiêu chiến (`handlers::arena::chat`, `docs/rules/arena.md#chat-trong-trận`): làm sạch như chat, chung
/// giới hạn tần suất với kênh bản đồ. Được thì mã người nói và chữ đã làm sạch; không được thì lời từ chối cho người nói (handler gửi
/// trong BattleChat mã 0, không phải Notice: Notice giữa trận là lời từ chối nước đi).
pub(crate) fn battle_chat(conn: &mut Conn, text: &str) -> Result<(i64, String), String> {
    let Some(s) = conn.session.as_mut() else {
        return Err(crate::text::tr(&CommonError::NotInGame));
    };
    let text = chat::clean(text).map_err(|e| crate::text::tr(&e))?;
    if !s.map_chat.allow(Instant::now()) {
        return Err(crate::text::tr(&ChatError::TooFast));
    }
    Ok((s.char_id, text))
}

/// Chat riêng (`docs/rules/friends.md`): làm sạch như chat, giới hạn tần suất như kênh bản đồ.
pub(crate) async fn whisper<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    to: i64,
    text: &str,
) -> SessionResult {
    let Some(s) = conn.session.as_mut() else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    if to == s.char_id {
        return notice_with(w, &FriendsError::WhisperSelf).await;
    }
    let text = match chat::clean(text) {
        Ok(t) => t,
        Err(e) => return notice_with(w, &e).await,
    };
    if !s.whisper_chat.allow(Instant::now()) {
        return notice_with(w, &ChatError::TooFast).await;
    }
    match shared.presence.whisper(s, to, &text) {
        Ok(()) => Ok(()),
        Err(e) => notice_with(w, &e).await,
    }
}

#[cfg(test)]
mod tests;
