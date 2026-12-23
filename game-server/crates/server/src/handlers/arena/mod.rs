//! Đấu Trường (`docs/rules/arena.md`): dòng NPC vào, ra, Luật, Thưởng; Khiêu chiến tự do giữa hai người chơi.
//!
//! Lời mời và trận đang đánh nằm ở `Shared::duels` (cả server). Một trận khiêu chiến là một `Duel` hai kết nối cùng giữ
//! (`Conn::duel`): kết nối nào nhận nước, kỹ năng, Flee hay hết giờ lượt của mình thì khoá trận, chạy luật
//! `game_core::battle` (trận `Battle::pvp`: người mời là bên `Player`, người được mời là bên `Mob`) rồi gửi gói trận cho
//! cả hai qua `presence` (người được mời nhận bản `Battle::mirrored`, nên client nào cũng thấy mình là bên 0). Người được
//! mời đồng ý thì trận gắn ngay vào kết nối của họ; kết nối của người mời nhận trận ở `adopt` (đầu vòng của `router`,
//! sau khi gói DuelStart tới đánh thức vòng). Hết trận thì `done` báo cả hai bỏ trận (`ended`).
//!
//! Trận có "Cho xem" hiện ở cửa sổ "Trận đang diễn ra" và người khác ở Đấu Trường xem được (`spectate.rs`): người xem nằm ở
//! `Live::watchers`, nhận cùng gói trận với người mời. Thứ tự khoá: `Duels::state` → `Ranked::state` → `presence` (mỗi bước
//! có thể bỏ qua: `start` kiểm `wants` dưới `Duels::state` rồi hỏi `presence`); `Duel::live` → `presence`. Không giữ
//! `Duels::state` hay `Ranked::state` khi khoá `live` hay ngược lại, không `.await` dưới khoá nào.
//!
//! Khiêu chiến có phần thưởng (`prize.rs`): giữ tiền hai bên trước khi mở trận, trả hay hoàn lúc trận hết.
//!
//! Đấu Trường xếp hạng (`ranked.rs`): hàng chờ, phiên, ghép; trận xếp hạng là một `Duel` có `ranked` (cả hai bên nhận trận
//! ở `adopt`), luật lỡ lượt riêng (`timeout`) và điểm tuần sau trận (`ranked::settle`).

use std::collections::{HashMap, HashSet};
use std::sync::Mutex;

use tokio::sync::watch;

use game_core::arena::ranked as rk;
use game_core::arena::{self, ArenaError, ArenaText, Flags, Invites, PrizeEnd, Who};
use game_core::battle::rewards::Rewards;
use game_core::battle::{BattleError, BattleResult, Cast, Side, SkillUse, Turn};
use game_core::clan::war::WarEnd;
use game_core::match3::Move;
use game_core::npc_menu::{self, Action, Open};
use game_core::rng::Rng;
use game_core::wallet::Currency;

use crate::packets::arena::{
    battle_chat_body, battle_chat_refused_body, invited_body, match_found_body, prize_invited_body,
    refused_body, start_body,
};

pub(crate) mod prize;
pub(crate) mod ranked;
mod spectate;

use crate::packets::battle::{cast_body, end_body, skip_body, turn_body};
use crate::packets::character::info_body;
use crate::packets::quests::npc_say_body;
use crate::prelude::*;
use crate::presence::PlayerInfo;
pub(crate) use spectate::{open_list, packet as watch_packet, viewer_ended, Viewing};

#[derive(Default)]
pub(crate) struct Duels {
    state: Mutex<State>,
    next: AtomicU64,
    /// Đấu Trường xếp hạng: hàng chờ, phiên (`ranked.rs`).
    pub(crate) ranked: ranked::Ranked,
    /// Tiền phần thưởng đã trừ, trả ngoài `act` và đã ghi lịch sử (`prize.rs`).
    ledger: prize::Ledger,
}

#[derive(Default)]
struct State {
    invites: Invites,
    /// Trận người mời chưa nhận vào kết nối của mình (`adopt`).
    joining: HashMap<i64, Link>,
    /// Nhân vật đang trong một trận khiêu chiến (kể cả người mời chưa `adopt`).
    fighting: HashSet<i64>,
    /// Nhân vật đang rời game: từ `abandon` tới khi phiên đã bỏ (`left`). `start` không mở trận cho người ở đây, nên một
    /// trận không thể gắn vào `joining` của kết nối đã đi.
    leaving: HashSet<i64>,
    /// Trận đang đánh theo mã: danh sách xem trận, WatchStart. Thêm ở `start`, bỏ ở `finish`.
    running: HashMap<u64, Arc<Duel>>,
    /// Người đang xem: mã trận. Người ở đây không mở được trận mới, không được mời (`start`, `invite`).
    watching: HashMap<i64, u64>,
    /// Người đang mở cửa sổ "Trận đang diễn ra": nhận WatchMatch khi danh sách đổi.
    listeners: HashSet<i64>,
}

impl Duels {
    fn state(&self) -> std::sync::MutexGuard<'_, State> {
        self.state.lock().unwrap_or_else(|e| e.into_inner())
    }
}

struct Seat {
    id: i64,
    name: String,
    level: u16,
}

pub(crate) struct Duel {
    id: u64,
    /// 0: người mời (bên `Player` của trận), 1: người được mời (bên `Mob`). Trận xếp hạng: 0 là người chờ lâu hơn.
    seats: [Seat; 2],
    flags: Flags,
    /// Trận xếp hạng (`None`: khiêu chiến tự do).
    ranked: Option<ranked::RankedMatch>,
    /// Phần thưởng đang giữ (`None`: không có).
    prize: Option<prize::Held>,
    /// Trận Tàn Sát của Tranh Bá (`None`: không phải; docs/rules/clan.md#tranh-bá-sứ-quân).
    war: Option<WarDuel>,
    live: Mutex<Live>,
    done: watch::Sender<bool>,
}

impl Duel {
    fn live(&self) -> std::sync::MutexGuard<'_, Live> {
        self.live.lock().unwrap_or_else(|e| e.into_inner())
    }

    fn seat(&self, side: Side) -> &Seat {
        &self.seats[seat_index(side)]
    }
}

struct Live {
    battle: Battle,
    /// Số thứ tự gói trận như `Fight::seq`; hai client nhận cùng dãy gói nên dùng chung một số.
    seq: u32,
    /// Hết giờ lượt của bên đang đi (mỗi lượt `[battle] turn_secs`, hết giờ chỉ mất lượt: DT2).
    deadline: Option<Instant>,
    /// Giây mỗi lượt của trận này (`[battle] turn_secs` lúc mở trận, như `Fight::turn`): đổi giữa trận không làm
    /// bên đang đi mất lượt sớm hơn đồng hồ hai client đã nhận.
    turn_secs: u8,
    over: bool,
    /// Lúc mở trận: giây đã đánh của danh sách xem trận.
    started: Instant,
    /// Người đang xem (mã nhân vật): nhận gói trận của người mời. `finish` lấy hết lúc đặt `over`.
    watchers: Vec<i64>,
    /// Trận xếp hạng, Tàn Sát: số lượt đã lỡ của bên 0, bên 1; bên lỡ đủ `miss_limit` lượt thì thua (`forfeit`).
    missed: [u8; 2],
    forfeit: Option<Side>,
    /// Số nước, kỹ năng đã đi của bên 0, bên 1 (không tính lượt lỡ): Tàn Sát bỏ trận trước `[clan_war]
    /// min_turns_for_points` lượt thì không tính điểm.
    moves: [u16; 2],
}

impl Live {
    /// Bên `side` vừa đi một nước hay một kỹ năng.
    fn moved(&mut self, side: Side) {
        let n = &mut self.moves[seat_index(side)];
        *n = n.saturating_add(1);
    }

    /// Số lượt cả hai bên cùng đã đi.
    fn full_turns(&self) -> u16 {
        self.moves[0].min(self.moves[1])
    }
}

/// Trận Tàn Sát: hai người cùng máy (thắng không tính điểm khi `[clan_war] same_device_points = false`).
#[derive(Debug, Clone, Copy)]
struct WarDuel {
    same_device: bool,
}

/// Vì sao `open_war` không mở trận.
pub(crate) enum WarClash {
    /// Người bấm đã vào một trận khác.
    MeBusy,
    /// Người bị đánh đã vào một trận khác.
    FoeBusy,
    /// Một trong hai đã rời game hay rời chiến trường.
    Gone,
}

/// Nhân vật đang trong một trận khiêu chiến (kể cả trận chưa `adopt`) hay đang xem trận.
pub(crate) fn busy(shared: &Shared, id: i64) -> bool {
    let st = shared.duels.state();
    st.fighting.contains(&id) || st.watching.contains_key(&id)
}

/// Trận Tàn Sát của Tranh Bá (`handlers::clan::war::challenge`): mở ngay, không hộp mời; `a` là người bấm (bên 0, đi trước
/// theo `[clan_war] first`). Không cho xem, dùng kỹ năng. Cả hai nhận trận ở `adopt`.
pub(crate) fn open_war(
    shared: &Shared,
    cat: &Catalog,
    a: (&Player, &PlayerInfo),
    b: (&Player, &PlayerInfo),
    same_device: bool,
) -> Result<(), WarClash> {
    let war = Some(WarDuel { same_device });
    match open(shared, None, cat, a, b, Flags::default(), None, None, war) {
        Ok(()) => Ok(()),
        Err(Clash::InviterBusy) => Err(WarClash::MeBusy),
        Err(Clash::InviteeBusy) => Err(WarClash::FoeBusy),
        Err(Clash::InviterGone | Clash::InviteeGone) => Err(WarClash::Gone),
    }
}

fn seat_index(side: Side) -> usize {
    match side {
        Side::Player => 0,
        Side::Mob => 1,
    }
}

/// Trận khiêu chiến của một kết nối: bên của mình trong trận.
pub(crate) struct Link {
    duel: Arc<Duel>,
    side: Side,
    rx: watch::Receiver<bool>,
}

/// Một bước của trận gửi cho cả hai.
enum Step<'a> {
    Turn(&'a Turn),
    Cast {
        side: Side,
        k: &'a SkillUse,
        name: &'a str,
        level: u8,
        c: &'a Cast,
    },
    Skip(Side),
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::DUEL_INVITE => {
            let (Some(name), Some(watch), Some(no_skills)) = (rd.str(), rd.flag(), rd.flag())
            else {
                return bad_layout(w, "DuelInvite").await;
            };
            // Phần thưởng: có đủ cả hai trường hay không có byte nào.
            let prize = if rd.done() {
                None
            } else {
                let (Some(currency), Some(stake)) = (rd.u8(), rd.u64()) else {
                    return bad_layout(w, "DuelInvite").await;
                };
                Some((Currency::from_u8(currency), stake))
            };
            if !rd.done() {
                return bad_layout(w, "DuelInvite").await;
            }
            let flags = Flags { watch, no_skills };
            invite(w, shared, conn, peer, &name, flags, prize).await
        }
        c2s::DUEL_ANSWER => {
            let (Some(id), Some(accept)) = (rd.u64(), rd.flag()) else {
                return bad_layout(w, "DuelAnswer").await;
            };
            if !rd.done() {
                return bad_layout(w, "DuelAnswer").await;
            }
            answer(w, shared, conn, peer, id, accept).await
        }
        other => unknown_opcode(w, other).await,
    }
}

impl Duels {
    /// Trước khi so đồ của nhân vật (`act`, `gold_bar::settle`): bỏ phần tiền phần thưởng đã ghi lịch sử riêng.
    pub(crate) fn recount(&self, id: i64, held: Option<&mut game_core::history::Holdings>) {
        self.ledger.recount(id, held);
    }
}

fn who(p: &PlayerInfo) -> Who {
    Who {
        id: p.id,
        level: p.level,
        map: p.map,
        zone: p.zone,
    }
}

/// DuelInvite: kiểm như `arena::check`, chờ mời lại (`Invites::invite`), rồi gửi DuelInvited cho người được mời. Người
/// mời không nhận gì khi được (client gốc tự báo "Đã gửi lời mời khiêu chiến tới …").
async fn invite<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    name: &str,
    flags: Flags,
    wanted: Option<(Option<Currency>, u64)>,
) -> SessionResult {
    let cat = shared.cat();
    let r = &cat.arena;
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    let c = &p.character;
    // Chiến trường Tranh Bá: Khiêu chiến là đánh ngay (docs/rules/clan.md#tranh-bá-sứ-quân).
    if cat.clan_war.is_map(c.map) {
        return super::clan::war::challenge(w, shared, conn, peer, &p, name).await;
    }
    let me = Who {
        id: c.id,
        level: c.level,
        map: c.map,
        zone: presence::zone(conn),
    };
    let Some(target) = shared.presence.find_by_name(name) else {
        let e = arena::check_me(r, me)
            .err()
            .unwrap_or(ArenaError::TargetGone);
        return refuse_with(w, conn, &e).await;
    };
    if let Err(e) = arena::check(r, me, who(&target)) {
        return refuse_with(w, conn, &e).await;
    }
    let busy = {
        let st = shared.duels.state();
        st.fighting.contains(&target.id) || st.watching.contains_key(&target.id)
    };
    if target.battle || busy {
        return refuse_with(w, conn, &ArenaError::Busy { name: target.name }).await;
    }
    let now = (shared.clock)();
    let prize = match wanted {
        None => None,
        Some((currency, stake)) => match prize::offer(shared, c, currency, stake, now).await {
            Ok(Ok(v)) => Some(v),
            Ok(Err(e)) => return refuse_with(w, conn, &e).await,
            Err(e) => {
                tracing::error!("[{peer}] lỗi database: {e:?}");
                return fail_with(w, &CommonError::ServerError).await;
            }
        },
    };
    let made = shared
        .duels
        .state()
        .invites
        .invite_with(r, c.id, target.id, flags, prize, now);
    let inv = match made {
        Ok(i) => i,
        Err(e) => return refuse_with(w, conn, &e).await,
    };
    let secs = r.invite_secs.min(u16::MAX as u32) as u16;
    let body = invited_body(
        inv.id,
        c.id,
        &c.name,
        c.level,
        c.duel_wins,
        c.duel_losses,
        flags,
        secs,
    );
    let (op, body) = match &prize {
        Some(v) => (s2c::DUEL_PRIZE_INVITED, prize_invited_body(body, v)),
        None => (s2c::DUEL_INVITED, body),
    };
    shared.presence.send_to(&[target.id], op, &body);
    tracing::info!(
        "[{peer}] {} mời {} khiêu chiến{}",
        c.name,
        target.name,
        prize::log(prize.as_ref())
    );
    Ok(())
}

/// DuelAnswer: từ chối thì người mời nhận DuelRefused; đồng ý thì mở trận (`start`).
async fn answer<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    id: u64,
    accept: bool,
) -> SessionResult {
    let cat = shared.cat();
    let Some(my_id) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let now = (shared.clock)();
    let answered = shared
        .duels
        .state()
        .invites
        .answer(&cat.arena, id, my_id, accept, now);
    let inv = match answered {
        Ok(i) => i,
        Err(e) => return refuse_with(w, conn, &e).await,
    };
    let Some((me, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    if !accept {
        let body = refused_body(&me.character.name);
        shared
            .presence
            .send_to(&[inv.from], s2c::DUEL_REFUSED, &body);
        return Ok(());
    }
    let (Some(from), Some(mine)) = (shared.presence.info(inv.from), shared.presence.info(my_id))
    else {
        return refuse_with(w, conn, &ArenaError::TargetGone).await;
    };
    if inv.prize.is_some() && super::pin_lock::refused(w, shared, conn).await? {
        let body = refused_body(&me.character.name);
        shared
            .presence
            .send_to(&[inv.from], s2c::DUEL_REFUSED, &body);
        return Ok(());
    }
    // Lúc mời đã kiểm; người mời có thể đã đi, lên trận khác.
    if arena::check(&cat.arena, who(&from), who(&mine)).is_err() {
        return refuse_with(w, conn, &ArenaError::TargetGone).await;
    }
    if from.battle || shared.duels.state().fighting.contains(&from.id) {
        return refuse_with(w, conn, &ArenaError::Busy { name: from.name }).await;
    }
    let inviter = match shared.store.player(inv.from).await {
        Ok(Some((_, p))) => p,
        Ok(None) => return refuse_with(w, conn, &ArenaError::TargetGone).await,
        Err(e) => {
            tracing::error!("[{peer}] lỗi database: {e:?}");
            return fail_with(w, &CommonError::ServerError).await;
        }
    };
    // Giữ tiền trước, mở trận sau: trận không mở được thì hoàn ngay. Người mời đã khoá đồ sau khi mời thì không giữ được.
    let held = match inv.prize {
        None => None,
        Some(v) => match prize::hold(shared, &cat, inv.from, my_id, v, now).await {
            Ok(Ok(h)) => Some(h),
            Ok(Err(e)) => {
                // Người mời biết lời mời không thành; lý do chỉ người đồng ý thấy.
                let body = refused_body(&me.character.name);
                shared
                    .presence
                    .send_to(&[inv.from], s2c::DUEL_REFUSED, &body);
                return refuse_with(w, conn, &e).await;
            }
            Err(e) => {
                tracing::error!("[{peer}] lỗi database: {e:?}");
                return fail_with(w, &CommonError::ServerError).await;
            }
        },
    };
    let started = open(
        shared,
        Some(conn),
        &cat,
        (&inviter, &from),
        (&me, &mine),
        inv.flags,
        None,
        held,
        None,
    );
    if let (Err(_), Some(h)) = (&started, held) {
        prize::close(shared, &h, PrizeEnd::Refund).await;
        shared.presence.refresh(&[inv.from, my_id]);
    }
    match started {
        Ok(()) => {}
        Err(Clash::InviterBusy) => {
            return refuse_with(w, conn, &ArenaError::Busy { name: from.name }).await;
        }
        Err(Clash::InviterGone | Clash::InviteeGone) => {
            return refuse_with(w, conn, &ArenaError::TargetGone).await
        }
        Err(Clash::InviteeBusy) => {
            // Mình vừa được nhận vào trận khác (lời mời của mình được đồng ý cùng lúc): lời mời này coi như từ chối.
            let body = refused_body(&me.character.name);
            shared
                .presence
                .send_to(&[inv.from], s2c::DUEL_REFUSED, &body);
            return refuse_with(w, conn, &CommonError::InBattle).await;
        }
    }
    tracing::info!(
        "[{peer}] {} nhận lời khiêu chiến của {}{}",
        me.character.name,
        from.name,
        prize::log(inv.prize.as_ref())
    );
    Ok(())
}

/// Vì sao `start` không mở trận (kiểm lại dưới khoá, sau các `.await` của `answer`).
enum Clash {
    /// Người mời đã vào một trận khiêu chiến khác.
    InviterBusy,
    /// Người mời đang rời game hay đã đi.
    InviterGone,
    /// Người đồng ý đã vào một trận khiêu chiến khác (lời mời của chính họ vừa được đồng ý).
    InviteeBusy,
    /// Trận xếp hạng: bên 1 đang rời game hay đã đi.
    InviteeGone,
}

/// Mở trận: cả hai vào trận với máu đầy [Đo DT2], ai đi trước theo `[arena.first]` (`arena::first`: mặc định bốc theo tỉ lệ
/// Thân Pháp, chủ game chọn 12/12), gửi DuelStart cho cả hai, báo khắp nơi nếu "Cho xem". Kiểm hai bên và ghi họ vào `fighting`, `joining` trong cùng một lần khoá
/// `Duels::state`, nên hai lời mời chéo nhau hay hai người cùng đồng ý một người mời chỉ mở được một trận.
///
/// `conn` là kết nối của người đồng ý (bên 1); trận xếp hạng (`ranked`, việc chạy nền ghép) không có kết nối: cả hai nhận
/// trận ở `adopt`, mỗi người nhận ArenaMatchFound ngay trước DuelStart; ai đi trước theo `first.ranked` [game gốc: Đo DT5,
/// cấp 124 đi trước cấp 147 ở trận 1 nhưng đi sau cấp 146 ở trận 4, không theo cấp].
#[allow(clippy::too_many_arguments)]
fn open(
    shared: &Shared,
    conn: Option<&mut Conn>,
    cat: &Catalog,
    (a, a_info): (&Player, &PlayerInfo),
    (b, b_info): (&Player, &PlayerInfo),
    flags: Flags,
    ranked: Option<ranked::RankedMatch>,
    prize: Option<prize::Held>,
    war: Option<WarDuel>,
) -> Result<(), Clash> {
    let fa = super::fight::fighter_of(cat, a, true);
    let fb = super::fight::fighter_of(cat, b, true);
    let id = shared.duels.next.fetch_add(1, Ordering::Relaxed) + 1;
    let conn_id = conn.as_ref().map_or(0, |c| c.id);
    let mut rng = match shared.seed {
        Some(s) => Rng::new(s ^ id ^ conn_id),
        None => Rng::from_os(),
    };
    let contender = |p: &Player| arena::Contender {
        level: p.character.level,
        agility: stats::of(cat, p).potentials[1],
    };
    let roll = rng.next_f64();
    let first = if war.is_some() {
        // Tranh Bá: theo `[clan_war] first` (mặc định người bấm khiêu chiến đi trước).
        let (ca, cb) = (contender(a), contender(b));
        if roll < arena::first_chance(cat.clan_war.first, cat.arena.first.cap, ca, cb) {
            Side::Player
        } else {
            Side::Mob
        }
    } else {
        arena::first(
            &cat.arena.first,
            ranked.is_some(),
            contender(a),
            contender(b),
            roll,
        )
    };
    let battle = Battle::pvp(fa, fb, first, rng);
    let secs = cat.battle.turn_secs;
    let (tx, rx) = watch::channel(false);
    let seat = |p: &Player| Seat {
        id: p.character.id,
        name: p.character.name.clone(),
        level: p.character.level,
    };
    let a_view = start_body(id, b_info, flags, &battle, secs);
    let b_view = start_body(id, a_info, flags, &battle.mirrored(), secs);
    let duel = Arc::new(Duel {
        id,
        seats: [seat(a), seat(b)],
        flags,
        ranked,
        prize,
        war,
        live: Mutex::new(Live {
            battle,
            seq: 0,
            deadline: Some(Instant::now() + Duration::from_secs(secs as u64)),
            turn_secs: secs,
            over: false,
            started: Instant::now(),
            watchers: Vec::new(),
            missed: [0, 0],
            forfeit: None,
            moves: [0, 0],
        }),
        done: tx,
    });
    let mut b_link = Some(Link {
        duel: duel.clone(),
        side: Side::Mob,
        rx: rx.clone(),
    });
    {
        let mut st = shared.duels.state();
        let (ai, bi) = (a.character.id, b.character.id);
        if st.fighting.contains(&ai) || st.watching.contains_key(&ai) {
            return Err(Clash::InviterBusy);
        }
        if st.fighting.contains(&bi) || st.watching.contains_key(&bi) {
            return Err(Clash::InviteeBusy);
        }
        // Người mời rời game sau khi `answer` đã lấy lời mời: `abandon` đã ghi `leaving` (hay phiên đã bỏ khỏi
        // `presence`) dưới khoá này, nên trận không thể nằm lại ở `joining` mà không ai nhận.
        if st.leaving.contains(&ai) || shared.presence.info(ai).is_none() {
            return Err(Clash::InviterGone);
        }
        if conn.is_none() && (st.leaving.contains(&bi) || shared.presence.info(bi).is_none()) {
            return Err(Clash::InviteeGone);
        }
        // Trận xếp hạng: kiểm lại ngay trước khi gửi gì, dưới khoá này và khoá hàng chờ (từ lúc ghép tới đây có thể đã rời
        // hàng, rời Đấu Trường hay vào trận quái). Không còn muốn được ghép hay không còn ở Đấu Trường: như đã rời; bận: không
        // mở. `start_match` đưa ai còn muốn được ghép về hàng.
        // Tàn Sát: hai bên vẫn ở chiến trường, không đang đánh quái (kiểm lại dưới khoá này).
        if war.is_some() {
            let gone = |id| {
                shared
                    .presence
                    .info(id)
                    .is_none_or(|p| !cat.clan_war.is_map(p.map))
            };
            if gone(ai) || gone(bi) {
                return Err(Clash::InviteeGone);
            }
            let busy = |id| shared.presence.info(id).is_some_and(|p| p.battle);
            if busy(ai) {
                return Err(Clash::InviterBusy);
            }
            if busy(bi) {
                return Err(Clash::InviteeBusy);
            }
        }
        if ranked.is_some() {
            let wishes = shared.duels.ranked.state();
            let gone = |id| {
                !wishes.wants(id)
                    || shared
                        .presence
                        .info(id)
                        .is_none_or(|p| p.map != cat.arena.map)
            };
            if gone(ai) {
                return Err(Clash::InviterGone);
            }
            if gone(bi) {
                return Err(Clash::InviteeGone);
            }
            let busy = |id| shared.presence.info(id).is_some_and(|p| p.battle);
            if busy(ai) {
                return Err(Clash::InviterBusy);
            }
            if busy(bi) {
                return Err(Clash::InviteeBusy);
            }
        }
        st.invites.drop_all(a.character.id);
        st.invites.drop_all(b.character.id);
        st.fighting.insert(a.character.id);
        st.fighting.insert(b.character.id);
        st.running.insert(id, duel.clone());
        if war.is_some() {
            shared.clan_war.duels.fetch_add(1, Ordering::Relaxed);
        }
        st.joining.insert(
            a.character.id,
            Link {
                duel: duel.clone(),
                side: Side::Player,
                rx,
            },
        );
        // Không có kết nối (trận xếp hạng): bên 1 cũng nhận ở `adopt`, ghi dưới cùng khoá như bên 0.
        if conn.is_none() {
            if let Some(l) = b_link.take() {
                st.joining.insert(bi, l);
            }
        }
    }
    if let (Some(conn), Some(l)) = (conn, b_link) {
        conn.duel = Some(l);
        presence::update(shared, conn, None, None, None);
    }
    if let Some(r) = &duel.ranked {
        let (ia, ib) = (a.character.id, b.character.id);
        let [pa, pb] = r.points;
        let found = |foe, fp, mp| match_found_body(r.bracket.id(), foe, fp, mp);
        let pr = &shared.presence;
        pr.send_to(&[ia], s2c::ARENA_MATCH_FOUND, &found(b_info, pb, pa));
        pr.send_to(&[ib], s2c::ARENA_MATCH_FOUND, &found(a_info, pa, pb));
    }
    shared
        .presence
        .send_to(&[a.character.id], s2c::DUEL_START, &a_view);
    shared
        .presence
        .send_to(&[b.character.id], s2c::DUEL_START, &b_view);
    if duel.flags.watch {
        let text = crate::text::tr(&ArenaText::Watch {
            a: a.character.name.clone(),
            a_level: a.character.level,
            b: b.character.name.clone(),
            b_level: b.character.level,
        });
        shared.presence.announce(&text);
        spectate::listed(shared, &duel);
    }
    Ok(())
}

/// `open` không có phần thưởng (trận xếp hạng, khiêu chiến thường).
#[allow(clippy::too_many_arguments)]
fn start(
    shared: &Shared,
    conn: Option<&mut Conn>,
    cat: &Catalog,
    a: (&Player, &PlayerInfo),
    b: (&Player, &PlayerInfo),
    flags: Flags,
    ranked: Option<ranked::RankedMatch>,
) -> Result<(), Clash> {
    open(shared, conn, cat, a, b, flags, ranked, None, None)
}

/// Đầu vòng của `router`: người mời nhận trận người kia vừa đồng ý. Đang đánh quái (đồng ý chen giữa) thì tính như
/// người mời đầu hàng.
pub(crate) async fn adopt(shared: &Shared, conn: &mut Conn) {
    let Some(id) = conn.character_id.filter(|_| conn.duel.is_none()) else {
        return;
    };
    let Some(link) = shared.duels.state().joining.remove(&id) else {
        return;
    };
    if conn.fight.is_some() {
        if link.duel.ranked.is_some() || link.duel.prize.is_some() || link.duel.war.is_some() {
            // Trận xếp hạng do server ghép: người vừa vào trận quái không bị trừ điểm; trận huỷ [Suy luận, project đặt]. Trận có
            // phần thưởng cũng huỷ và hoàn tiền: chưa ai đánh nước nào.
            cancel(shared, &link.duel, link.side).await;
        } else {
            finish(shared, &link.duel, Some(link.side)).await;
        }
        return;
    }
    conn.duel = Some(link);
}

/// Huỷ trận xếp hạng chưa đánh: bên `busy` đang đánh quái lúc nhận trận (`adopt`; server không gửi DuelStart cho bên này khi
/// biết trước: `start`). Không điểm, không thắng thua, không tính trận. Bên kia (và người xem) nhận BattleEnd thắng không thưởng
/// để thoát màn trận, bên kia thêm Notice "Đối thủ không vào trận, trận không tính điểm" rồi về lại hàng với lúc vào hàng cũ
/// nếu còn đủ điều kiện (`ranked::cancelled`); bên `busy` không bị trừ và ra khỏi hàng (`ranked::forget`) [Suy luận, project
/// đặt]. Bỏ chạy (Flee) ở bất kỳ lượt nào là bỏ trận (`finish`), không đi đường này.
async fn cancel(shared: &Shared, duel: &Arc<Duel>, busy: Side) {
    let watchers = {
        let mut live = duel.live();
        if live.over {
            return;
        }
        live.over = true;
        live.deadline = None;
        std::mem::take(&mut live.watchers)
    };
    let cat = shared.cat();
    let other = busy.other();
    let id = duel.seat(other).id;
    let body = end_body(&cat, BattleResult::Won, &Rewards::default(), &[]);
    shared.presence.send_to(&[id], s2c::BATTLE_END, &body);
    if !watchers.is_empty() {
        shared.presence.send_to(&watchers, s2c::BATTLE_END, &body);
    }
    if duel.ranked.is_some() {
        let text = crate::text::tr(&rk::RankedNotice::Cancelled);
        shared.presence.send_to(
            &[id],
            s2c::NOTICE,
            &crate::packets::quests::notice_body(&text),
        );
    }
    if let Some(h) = &duel.prize {
        prize::close(shared, h, PrizeEnd::Refund).await;
        shared.presence.refresh(&[id, duel.seat(busy).id]);
    }
    release(shared, duel, &watchers);
    tracing::info!(
        "{} {}: huỷ, {} đang đánh quái",
        kind(duel),
        duel.id,
        duel.seat(busy).name
    );
    if let Some(m) = duel.ranked {
        let side = if other == Side::Player { 0 } else { 1 };
        ranked::cancelled(shared, m, id, side).await;
        let busy_id = duel.seat(busy).id;
        ranked::forget(shared, busy_id);
        ranked::push_status(shared, busy_id).await;
    }
}

fn kind(duel: &Duel) -> &'static str {
    if duel.ranked.is_some() {
        "xếp hạng"
    } else if duel.war.is_some() {
        "Tranh Bá"
    } else {
        "khiêu chiến"
    }
}

/// Trận hết (hay huỷ): bỏ hai người khỏi `fighting`/`joining`, bỏ trận, bỏ người xem, báo các kết nối, bỏ khỏi Danh sách trận.
fn release(shared: &Shared, duel: &Arc<Duel>, watchers: &[i64]) {
    {
        let mut st = shared.duels.state();
        for s in &duel.seats {
            st.fighting.remove(&s.id);
            if st.joining.get(&s.id).is_some_and(|l| l.duel.id == duel.id) {
                st.joining.remove(&s.id);
            }
        }
        if st.running.remove(&duel.id).is_some() && duel.war.is_some() {
            shared.clan_war.duels.fetch_sub(1, Ordering::Relaxed);
        }
        for v in watchers {
            if st.watching.get(v) == Some(&duel.id) {
                st.watching.remove(v);
            }
        }
    }
    let _ = duel.done.send(true);
    if duel.flags.watch {
        spectate::unlisted(shared, duel.id);
    }
}

/// Hết giờ lượt của trận khiêu chiến đang đánh (nếu có).
pub(crate) fn deadline(conn: &Conn) -> Option<Instant> {
    let l = conn.duel.as_ref()?;
    let live = l.duel.live();
    live.deadline.filter(|_| !live.over)
}

/// Xong khi trận của `link` đã hết; không có trận thì chờ mãi.
pub(crate) async fn ended(link: &mut Option<Link>) {
    let Some(l) = link.as_mut() else {
        return std::future::pending().await;
    };
    loop {
        if *l.rx.borrow_and_update() {
            return;
        }
        if l.rx.changed().await.is_err() {
            return std::future::pending().await;
        }
    }
}

/// Gói của một bước cho bên `viewer`: bên 0 là mình.
fn step_body(step: &Step, view: &Battle, viewer: Side, seq: u32) -> Vec<u8> {
    let rel = |s: Side| if viewer == Side::Player { s } else { s.other() };
    match step {
        Step::Turn(t) => {
            let t = Turn {
                side: rel(t.side),
                ..(*t).clone()
            };
            turn_body(&t, view, seq)
        }
        Step::Cast {
            side,
            k,
            name,
            level,
            c,
        } => cast_body(rel(*side), k, name, *level, c, view, seq),
        Step::Skip(side) => skip_body(rel(*side), seq),
    }
}

/// Gửi một bước cho cả hai, mỗi người theo phía của mình; người xem nhận bản của người mời.
fn broadcast(shared: &Shared, duel: &Duel, live: &Live, step: Step) {
    let opcode = match step {
        Step::Turn(_) => s2c::BATTLE_TURN,
        Step::Cast { .. } => s2c::BATTLE_CAST,
        Step::Skip(_) => s2c::BATTLE_SKIP,
    };
    let mirrored = live.battle.mirrored();
    for (viewer, view) in [(Side::Player, &live.battle), (Side::Mob, &mirrored)] {
        let body = step_body(&step, view, viewer, live.seq);
        let mut ids = vec![duel.seat(viewer).id];
        if viewer == Side::Player {
            ids.extend_from_slice(&live.watchers);
        }
        shared.presence.send_to(&ids, opcode, &body);
    }
}

/// Nước, kỹ năng, Flee của người đang trong trận khiêu chiến (`router` chuyển tới đây thay cho `fight`). Dùng bình bị
/// chặn ở `items` (`ArenaError::NoPotion`).
pub(crate) async fn battle<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::BATTLE_MOVE => {
            let cells = (rd.u8(), rd.u8(), rd.u8(), rd.u8(), rd.u32());
            let (Some(r1), Some(c1), Some(r2), Some(c2), Some(seq)) = cells else {
                return bad_layout(w, "BattleMove").await;
            };
            if !rd.done() {
                return bad_layout(w, "BattleMove").await;
            }
            let mv = Move::new(r1 as usize, c1 as usize, r2 as usize, c2 as usize);
            play(w, shared, conn, mv, seq).await
        }
        c2s::BATTLE_SKILL => {
            let (Some(skill), Some(seq)) = (rd.u32(), rd.u32()) else {
                return bad_layout(w, "BattleSkill").await;
            };
            if !rd.done() {
                return bad_layout(w, "BattleSkill").await;
            }
            cast(w, shared, conn, peer, skill, seq).await
        }
        c2s::FLEE => {
            if !rd.done() {
                return bad_layout(w, "Flee").await;
            }
            let Some(l) = conn.duel.take() else {
                return refuse_with(w, conn, &BattleError::NotInBattle).await;
            };
            // Trận xếp hạng: bỏ chạy ở bất kỳ lượt nào là bỏ trận (bị trừ Elo, không tính trận); client giữ DuelStart xếp hạng
            // tới lúc vào được màn trận chứ không tự bỏ [project đặt].
            finish(shared, &l.duel, Some(l.side)).await;
            presence::update(shared, conn, None, None, None);
            Ok(())
        }
        other => unknown_opcode(w, other).await,
    }
}

/// Chat trong trận khiêu chiến (c2s BattleChat, `docs/rules/arena.md#chat-trong-trận`): chữ đã làm sạch tới đối thủ (bên 1
/// của họ) và người xem (nhìn từ phía người mời). Người nói không nhận lại: client đã hiện bong bóng của mình. Câu bị từ chối
/// (trống, quá dài, quá nhanh) thì người nói nhận BattleChat mã 0 với lời từ chối.
pub(crate) async fn chat<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let Some(text) = rd.str() else {
        return bad_layout(w, "BattleChat").await;
    };
    if !rd.done() {
        return bad_layout(w, "BattleChat").await;
    }
    let Some(l) = conn.duel.as_ref() else {
        return refuse_with(w, conn, &BattleError::NotInBattle).await;
    };
    let (duel, side) = (l.duel.clone(), l.side);
    let (me, text) = match presence::battle_chat(conn, &text) {
        Ok(v) => v,
        Err(why) => return send(w, s2c::BATTLE_CHAT, &battle_chat_refused_body(&why)).await,
    };
    let live = duel.live();
    if live.over {
        return Ok(());
    }
    let foe = duel.seat(side.other()).id;
    shared.presence.send_to(
        &[foe],
        s2c::BATTLE_CHAT,
        &battle_chat_body(me, Side::Mob, &text),
    );
    if !live.watchers.is_empty() {
        shared.presence.send_to(
            &live.watchers,
            s2c::BATTLE_CHAT,
            &battle_chat_body(me, side, &text),
        );
    }
    Ok(())
}

fn turn_time(live: &Live) -> Duration {
    Duration::from_secs(live.turn_secs as u64)
}

async fn play<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    mv: Move,
    seq: u32,
) -> SessionResult {
    let Some(l) = conn.duel.as_ref() else {
        return refuse_with(w, conn, &BattleError::NotInBattle).await;
    };
    let (duel, side) = (l.duel.clone(), l.side);
    let rules = shared.cat().battle.clone();
    let done = {
        let mut live = duel.live();
        if live.over || live.seq != seq {
            // Gói cũ (đối thủ vừa đi, lượt vừa hết giờ): bỏ như trận quái.
            return Ok(());
        }
        match live.battle.play(side, mv, &rules) {
            Err(e) => Err(e),
            Ok(t) => {
                live.moved(side);
                live.seq += 1;
                live.deadline = Some(Instant::now() + turn_time(&live));
                broadcast(shared, &duel, &live, Step::Turn(&t));
                Ok(live.battle.result.is_some())
            }
        }
    };
    match done {
        Err(e) => refuse_with(w, conn, &e).await,
        Ok(true) => {
            finish(shared, &duel, None).await;
            Ok(())
        }
        Ok(false) => Ok(()),
    }
}

async fn cast<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    skill_id: u32,
    seq: u32,
) -> SessionResult {
    let Some(l) = conn.duel.as_ref() else {
        return refuse_with(w, conn, &BattleError::NotInBattle).await;
    };
    if l.duel.live().seq != seq {
        return Ok(());
    }
    if l.duel.flags.no_skills {
        return refuse_with(w, conn, &ArenaError::NoSkills).await;
    }
    let mut learned = 0u8;
    if act(w, shared, conn, peer, |_, p, _| {
        learned = p
            .skills
            .iter()
            .find(|s| s.skill_id == skill_id)
            .map_or(0, |s| s.level);
        Ok(())
    })
    .await?
    .is_none()
    {
        return Ok(());
    }
    let cat = shared.cat();
    let Some(k) = cat.skill(skill_id) else {
        let unknown = inventory::InventoryError::NoSuchSkill { skill: skill_id };
        return refuse_with(w, conn, &unknown).await;
    };
    if learned == 0 {
        let skill = k.name.clone();
        return refuse_with(w, conn, &BattleError::NotLearned { skill }).await;
    }
    if !k.usable() {
        let skill = k.name.clone();
        return refuse_with(w, conn, &BattleError::NoBattleEffect { skill }).await;
    }
    let Some(l) = conn.duel.as_ref() else {
        return Ok(());
    };
    let (duel, side) = (l.duel.clone(), l.side);
    let skill = SkillUse::of(k, learned);
    let done = {
        let mut live = duel.live();
        if live.over || live.seq != seq {
            return Ok(());
        }
        match live.battle.cast(side, &skill, &cat.battle) {
            Err(e) => Err(e),
            Ok(c) => {
                live.moved(side);
                live.seq += 1;
                live.deadline = Some(Instant::now() + turn_time(&live));
                let step = Step::Cast {
                    side,
                    k: &skill,
                    name: &k.name,
                    level: learned,
                    c: &c,
                };
                broadcast(shared, &duel, &live, step);
                Ok(live.battle.result.is_some())
            }
        }
    };
    match done {
        Err(e) => refuse_with(w, conn, &e).await,
        Ok(true) => {
            finish(shared, &duel, None).await;
            Ok(())
        }
        Ok(false) => Ok(()),
    }
}

/// Hết giờ lượt: bên đang đi mất lượt (BattleSkip cho cả hai), khiêu chiến tự do không xử thua [Đo DT2]. Kết nối nào thức
/// trước làm. Trận xếp hạng đếm lượt lỡ của từng bên (`ranked::miss`): còn một lượt thì báo người lỡ, đủ `miss_limit` thì
/// người lỡ thua [Đo DT5].
pub(crate) async fn timeout(shared: &Shared, conn: &Conn) {
    let Some(l) = conn.duel.as_ref() else {
        return;
    };
    let duel = l.duel.clone();
    let forfeit = {
        let mut live = duel.live();
        let now = Instant::now();
        if live.over || live.deadline.is_none_or(|t| now < t) {
            return;
        }
        // Trận vừa có kết quả (nước cuối của `play`), `finish` chưa kịp chạy: không bỏ lượt, không đếm lượt lỡ.
        if live.battle.result.is_some() {
            return;
        }
        let side = live.battle.skip();
        live.seq += 1;
        live.deadline = Some(now + turn_time(&live));
        broadcast(shared, &duel, &live, Step::Skip(side));
        // Xếp hạng và Tàn Sát của Tranh Bá (không ai bỏ trận được thì trận Tàn Sát treo quá giờ chốt): lỡ đủ lượt thì xử thua,
        // cùng luật lỡ lượt của xếp hạng.
        match duel.ranked.is_some() || duel.war.is_some() {
            true => {
                let missed = &mut live.missed[seat_index(side)];
                *missed = missed.saturating_add(1);
                let missed = *missed;
                let cat = shared.cat();
                let r = &cat.arena.ranked;
                match rk::miss(r, missed) {
                    rk::Miss::Nothing => false,
                    rk::Miss::Warn => {
                        let limit = r.miss_limit;
                        let text = crate::text::tr(&rk::RankedNotice::MissedWarn { missed, limit });
                        shared.presence.send_to(
                            &[duel.seat(side).id],
                            s2c::NOTICE,
                            &crate::packets::quests::notice_body(&text),
                        );
                        false
                    }
                    rk::Miss::Forfeit => {
                        live.forfeit = Some(side);
                        true
                    }
                }
            }
            false => false,
        }
    };
    if forfeit {
        finish(shared, &duel, None).await;
    }
}

/// Hết trận: người thắng nhận BattleEnd thắng, người thua thua; người đầu hàng (Flee, rớt mạng: `quitter`) nhận kết quả
/// bỏ chạy và tính thua [Đo DT3]. Không EXP, Xu, không trừ gì (trừ trận có phần thưởng), máu ngoài trận giữ nguyên [Đo DT2]; chỉ cộng bộ đếm
/// thắng thua, rồi CharacterInfo cho cả hai.
async fn finish(shared: &Shared, duel: &Arc<Duel>, quitter: Option<Side>) {
    let (outcome, watchers, turns) = {
        let mut live = duel.live();
        if live.over {
            return;
        }
        // Kết quả của bàn cờ trước; rồi đầu hàng; rồi lỡ đủ lượt. Chốt ở đây một lần cho cả BattleEnd và điểm xếp hạng.
        let outcome = match live.battle.result {
            Some(BattleResult::Won) => Some(ranked::Outcome::Won(Side::Player)),
            Some(BattleResult::Lost) => Some(ranked::Outcome::Won(Side::Mob)),
            Some(BattleResult::Fled) => None,
            None => match (quitter, live.forfeit) {
                (Some(q), _) => Some(ranked::Outcome::Quit(q)),
                // Lỡ đủ lượt (xếp hạng, Tàn Sát): thua như thường, không phải bỏ chạy.
                (None, Some(f)) => Some(ranked::Outcome::Missed(f)),
                (None, None) => None,
            },
        };
        let Some(outcome) = outcome else {
            return;
        };
        if matches!(outcome, ranked::Outcome::Quit(_)) {
            live.battle.surrender();
        }
        live.over = true;
        live.deadline = None;
        (
            outcome,
            std::mem::take(&mut live.watchers),
            live.full_turns(),
        )
    };
    // Lần báo danh của bên bỏ lúc trận hết: `settle` chỉ bỏ đúng lần này (báo danh lại trong lúc lưu thắng thua, ghi điểm là
    // mong muốn mới).
    let wish = match (duel.ranked, outcome.leaver()) {
        (Some(_), Some(s)) => shared.duels.ranked.state().wish_of(duel.seat(s).id),
        _ => None,
    };
    let winner = outcome.winner();
    let quitter = match outcome {
        ranked::Outcome::Quit(q) => Some(q),
        _ => None,
    };
    let cat = shared.cat();
    for side in [Side::Player, Side::Mob] {
        let result = if side == winner {
            BattleResult::Won
        } else if Some(side) == quitter {
            BattleResult::Fled
        } else {
            BattleResult::Lost
        };
        let body = end_body(&cat, result, &Rewards::default(), &[]);
        shared
            .presence
            .send_to(&[duel.seat(side).id], s2c::BATTLE_END, &body);
    }
    // Người xem thấy kết quả của người mời: thắng khi người mời thắng, thua khi người mời thua hay đầu hàng [Chưa đo:
    // gói hết trận của người xem ở game gốc]. Không hộp thưởng (kiểu trận 9, docs/app/battle-ui.md#khi-nào-hộp-hiện).
    if !watchers.is_empty() {
        let result = if winner == Side::Player {
            BattleResult::Won
        } else {
            BattleResult::Lost
        };
        let body = end_body(&cat, result, &Rewards::default(), &[]);
        shared.presence.send_to(&watchers, s2c::BATTLE_END, &body);
    }
    // Trả phần thưởng trước khi gửi CharacterInfo, để gói đó mang số dư mới.
    if let Some(h) = &duel.prize {
        let end = PrizeEnd::Won(duel.seat(winner).id);
        prize::close(shared, h, end).await;
        prize::lost(shared, h, duel.seat(winner.other()).id);
    }
    // Trận Tàn Sát không cộng thắng thua khiêu chiến (điểm ở sổ Tranh Bá).
    let sides: &[Side] = if duel.war.is_some() {
        &[]
    } else {
        &[Side::Player, Side::Mob]
    };
    for &side in sides {
        let id = duel.seat(side).id;
        let won = side == winner;
        let mut after = None;
        let r = shared
            .store
            .update_player(
                id,
                Box::new(|p| {
                    let c = &mut p.character;
                    if won {
                        c.duel_wins = c.duel_wins.saturating_add(1);
                    } else {
                        c.duel_losses = c.duel_losses.saturating_add(1);
                    }
                    after = Some(p.clone());
                }),
            )
            .await;
        match (r, after) {
            (Ok(()), Some(p)) => {
                let body = info_body(&cat, &p, (shared.clock)());
                shared.presence.send_to(&[id], s2c::CHARACTER_INFO, &body);
            }
            (Err(e), _) => tracing::error!("không lưu được thắng thua khiêu chiến của {id}: {e:?}"),
            _ => {}
        }
    }
    // Thưởng tuần coi trận như còn đánh tới khi ghi xong điểm (`settle`), kể cả sau khi ra khỏi `running`.
    let _settling = duel.ranked.map(|m| ranked::Settling::start(shared, m));
    // Tranh Bá cũng vậy: tổng kết buổi chờ tới khi `duel_over` ghi xong trận thắng này.
    let _war_hold = duel.war.map(|_| super::clan::war::hold(shared));
    release(shared, duel, &watchers);
    let (w, l) = (duel.seat(winner), duel.seat(winner.other()));
    tracing::info!(
        "{} {}: {} (cấp {}) thắng {} (cấp {}){}",
        kind(duel),
        duel.id,
        w.name,
        w.level,
        l.name,
        l.level,
        if quitter.is_some() {
            ", đầu hàng"
        } else {
            ""
        }
    );
    if let Some(r) = duel.ranked {
        ranked::settle(shared, duel, r, outcome, wish).await;
    }
    if let Some(war) = duel.war {
        // Bỏ chạy, rớt mạng, lỡ đủ lượt: người thắng chỉ có điểm khi hai bên đã cùng đi đủ `min_turns_for_points` lượt.
        let end = match outcome {
            ranked::Outcome::Won(_) => WarEnd::Beaten,
            ranked::Outcome::Quit(_) | ranked::Outcome::Missed(_) => WarEnd::GaveUp { turns },
        };
        super::clan::war::duel_over(
            shared,
            (w.id, &w.name),
            (l.id, &l.name),
            war.same_device,
            end,
        )
        .await;
    }
}

/// Rời game: bỏ lời mời của mình; đang trong trận khiêu chiến (kể cả trận người kia vừa đồng ý mà kết nối này chưa
/// `adopt`) thì tính là đầu hàng [Chưa đo: game gốc "treo máy là thua" chỉ nói Đấu Trường xếp hạng]; rời vì server đang
/// dừng thì trận huỷ, không ai thua (`void`). Từ đây tới `left`, `start` không mở trận mới cho nhân vật này.
pub(crate) async fn abandon(shared: &Shared, conn: &mut Conn, _peer: SocketAddr) {
    let Some(id) = conn.character_id else {
        return;
    };
    if let Some(v) = conn.watch.take() {
        spectate::stop(shared, id, &v);
    }
    ranked::forget(shared, id);
    let joining = {
        let mut st = shared.duels.state();
        st.leaving.insert(id);
        st.listeners.remove(&id);
        st.invites.drop_all(id);
        st.joining.remove(&id)
    };
    // Server đang dừng thì mọi kết nối cùng bị đẩy ra: không ai bỏ trận, trận dở dang huỷ thay vì xử thua bên rời trước.
    let stopping = shared.shutdown.stopping().is_some();
    for l in [conn.duel.take(), joining].into_iter().flatten() {
        if stopping {
            void(shared, &l.duel).await;
        } else {
            finish(shared, &l.duel, Some(l.side)).await;
        }
    }
    shared.duels.ledger.clear(id);
}

/// Server dừng giữa trận (`abandon` lúc `Shutdown::stopping`): trận chưa có kết quả thì huỷ, như khi server bị tắt ngang
/// trước đây. Không ai thắng thua: không cộng bộ đếm khiêu chiến, không ghi điểm xếp hạng (`ranked::settle`), không điểm
/// Tranh Bá (`war::duel_over`); phần thưởng đang giữ hoàn đủ cho cả hai ngay (`PrizeEnd::Refund`; không ghi được thì lần
/// khởi động sau hoàn bằng thư, `prize::refund_left`). Trận đã có kết quả trước lúc dừng (nước cuối đã đi, đã lỡ đủ lượt)
/// thì khép như thường. Hai kết nối của trận cùng gọi: khoá `live` cho đúng một bên làm.
async fn void(shared: &Shared, duel: &Arc<Duel>) {
    let watchers = {
        let mut live = duel.live();
        if live.over {
            return;
        }
        let decided = matches!(
            live.battle.result,
            Some(BattleResult::Won | BattleResult::Lost)
        ) || live.forfeit.is_some();
        if decided {
            None
        } else {
            live.over = true;
            live.deadline = None;
            Some(std::mem::take(&mut live.watchers))
        }
    };
    let Some(watchers) = watchers else {
        return finish(shared, duel, None).await;
    };
    if let Some(h) = &duel.prize {
        prize::close(shared, h, PrizeEnd::Refund).await;
    }
    release(shared, duel, &watchers);
    tracing::info!("{} {}: huỷ, server đang dừng", kind(duel), duel.id);
}

/// Sau khi phiên đã bỏ khỏi `presence` (`leave_game`): bỏ dấu `leaving` của `abandon`.
pub(crate) fn left(shared: &Shared, id: i64) {
    shared.duels.state().leaving.remove(&id);
}

/// Dòng NPC của Đấu Trường (`npc_menu::Action`): vào, ra, Luật, Thưởng, Đóng.
pub(crate) async fn npc<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    npc: u32,
    name: &str,
    action: Action,
) -> SessionResult {
    match action {
        Action::ArenaEnter | Action::ArenaLeave => {
            let enter = action == Action::ArenaEnter;
            let r = act(w, shared, conn, peer, |cat, p, out| {
                if enter {
                    arena::enter(cat, p, out)
                } else {
                    arena::leave(cat, p, out)
                }
            })
            .await?;
            if let Some((p, out)) = r {
                // Tắt hộp chờ của hộp thoại rồi sang bản đồ như qua cổng.
                send(w, s2c::NPC_CLOSE, &[]).await?;
                super::world::arrive(w, shared, conn, &p, &out).await?;
                if !enter && ranked::forget(shared, p.character.id) {
                    // Rời Đấu Trường lúc đang chờ: ra khỏi hàng [project đặt].
                    ranked::push_status(shared, p.character.id).await;
                }
            }
            Ok(())
        }
        Action::RankedSignup => ranked::signup(w, shared, conn, peer).await,
        Action::RankedLeave => ranked::leave_queue(w, shared, conn, peer).await,
        Action::RankedPoints => ranked::points(w, shared, conn, peer, npc, name).await,
        Action::RankedBoard => {
            send(w, s2c::NPC_CLOSE, &[]).await?;
            ranked::open_board(w, shared, conn, peer).await
        }
        Action::ArenaRules | Action::ArenaReward => {
            let r = &shared.cat().arena;
            let text = if action == Action::ArenaRules {
                &r.rules_text
            } else {
                &r.reward_text
            };
            let text = npc_menu::wrap(text, npc_menu::LINE_MAX);
            send(
                w,
                s2c::NPC_SAY,
                &npc_say_body(npc, name, &text, &npc_menu::ok()),
            )
            .await?;
            // Hộp chỉ có nút OK: bấm thì đóng (`npc_menu::pick`).
            conn.npc_menu = Some(Open::at(npc, None));
            Ok(())
        }
        Action::ArenaMatches => {
            send(w, s2c::NPC_CLOSE, &[]).await?;
            open_list(w, shared, conn).await
        }
        _ => send(w, s2c::NPC_CLOSE, &[]).await,
    }
}

#[cfg(test)]
mod tests;
