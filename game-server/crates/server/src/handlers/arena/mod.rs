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
//! `Live::watchers`, nhận cùng gói trận với người mời. Thứ tự khoá: `Duels::state` rồi `presence`, `Duel::live` rồi
//! `presence`; không giữ `state` khi khoá `live` hay ngược lại, không `.await` dưới khoá nào.

use std::collections::{HashMap, HashSet};
use std::sync::Mutex;

use tokio::sync::watch;

use game_core::arena::{self, ArenaError, ArenaText, Flags, Invites, Who};
use game_core::battle::rewards::Rewards;
use game_core::battle::{BattleError, BattleResult, Cast, Side, SkillUse, Turn};
use game_core::match3::Move;
use game_core::npc_menu::{self, Action, Open};
use game_core::rng::Rng;

use crate::packets::arena::{invited_body, refused_body, start_body};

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
    /// 0: người mời (bên `Player` của trận), 1: người được mời (bên `Mob`).
    seats: [Seat; 2],
    flags: Flags,
    live: Mutex<Live>,
    done: watch::Sender<bool>,
}

impl Duel {
    fn live(&self) -> std::sync::MutexGuard<'_, Live> {
        self.live.lock().unwrap_or_else(|e| e.into_inner())
    }

    fn seat(&self, side: Side) -> &Seat {
        &self.seats[match side {
            Side::Player => 0,
            Side::Mob => 1,
        }]
    }
}

struct Live {
    battle: Battle,
    /// Số thứ tự gói trận như `Fight::seq`; hai client nhận cùng dãy gói nên dùng chung một số.
    seq: u32,
    /// Hết giờ lượt của bên đang đi (mỗi lượt `[battle] turn_secs`, hết giờ chỉ mất lượt: DT2).
    deadline: Option<Instant>,
    over: bool,
    /// Lúc mở trận: giây đã đánh của danh sách xem trận.
    started: Instant,
    /// Người đang xem (mã nhân vật): nhận gói trận của người mời. `finish` lấy hết lúc đặt `over`.
    watchers: Vec<i64>,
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
            if !rd.done() {
                return bad_layout(w, "DuelInvite").await;
            }
            invite(w, shared, conn, peer, &name, Flags { watch, no_skills }).await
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
) -> SessionResult {
    let cat = shared.cat();
    let r = &cat.arena;
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    let c = &p.character;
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
        return notice_with(w, &e).await;
    };
    if let Err(e) = arena::check(r, me, who(&target)) {
        return notice_with(w, &e).await;
    }
    let busy = {
        let st = shared.duels.state();
        st.fighting.contains(&target.id) || st.watching.contains_key(&target.id)
    };
    if target.battle || busy {
        return notice_with(w, &ArenaError::Busy { name: target.name }).await;
    }
    let now = (shared.clock)();
    let made = shared
        .duels
        .state()
        .invites
        .invite(r, c.id, target.id, flags, now);
    let inv = match made {
        Ok(i) => i,
        Err(e) => return notice_with(w, &e).await,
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
    shared
        .presence
        .send_to(&[target.id], s2c::DUEL_INVITED, &body);
    tracing::info!("[{peer}] {} mời {} khiêu chiến", c.name, target.name);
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
        Err(e) => return notice_with(w, &e).await,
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
        return notice_with(w, &ArenaError::TargetGone).await;
    };
    // Lúc mời đã kiểm; người mời có thể đã đi, lên trận khác.
    if arena::check(&cat.arena, who(&from), who(&mine)).is_err() {
        return notice_with(w, &ArenaError::TargetGone).await;
    }
    if from.battle || shared.duels.state().fighting.contains(&from.id) {
        return notice_with(w, &ArenaError::Busy { name: from.name }).await;
    }
    let inviter = match shared.store.player(inv.from).await {
        Ok(Some((_, p))) => p,
        Ok(None) => return notice_with(w, &ArenaError::TargetGone).await,
        Err(e) => {
            tracing::error!("[{peer}] lỗi database: {e:?}");
            return fail_with(w, &CommonError::ServerError).await;
        }
    };
    let started = start(
        shared,
        conn,
        &cat,
        (&inviter, &from),
        (&me, &mine),
        inv.flags,
    );
    match started {
        Ok(()) => {}
        Err(Clash::InviterBusy) => {
            return notice_with(w, &ArenaError::Busy { name: from.name }).await;
        }
        Err(Clash::InviterGone) => return notice_with(w, &ArenaError::TargetGone).await,
        Err(Clash::InviteeBusy) => {
            // Mình vừa được nhận vào trận khác (lời mời của mình được đồng ý cùng lúc): lời mời này coi như từ chối.
            let body = refused_body(&me.character.name);
            shared
                .presence
                .send_to(&[inv.from], s2c::DUEL_REFUSED, &body);
            return notice_with(w, &CommonError::InBattle).await;
        }
    }
    tracing::info!(
        "[{peer}] {} nhận lời khiêu chiến của {}",
        me.character.name,
        from.name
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
}

/// Mở trận: cả hai vào trận với máu đầy [Đo DT2], bên cấp cao hơn đi trước (`arena::first`), gửi DuelStart cho cả
/// hai, báo khắp nơi nếu "Cho xem". Kiểm hai bên và ghi họ vào `fighting`, `joining` trong cùng một lần khoá
/// `Duels::state`, nên hai lời mời chéo nhau hay hai người cùng đồng ý một người mời chỉ mở được một trận.
fn start(
    shared: &Shared,
    conn: &mut Conn,
    cat: &Catalog,
    (a, a_info): (&Player, &PlayerInfo),
    (b, b_info): (&Player, &PlayerInfo),
    flags: Flags,
) -> Result<(), Clash> {
    let fa = super::fight::fighter_of(cat, a, true);
    let fb = super::fight::fighter_of(cat, b, true);
    let id = shared.duels.next.fetch_add(1, Ordering::Relaxed) + 1;
    let mut rng = match shared.seed {
        Some(s) => Rng::new(s ^ id ^ conn.id),
        None => Rng::from_os(),
    };
    let coin = rng.next_f64() < 0.5;
    let battle = Battle::pvp(fa, fb, arena::first(fa.level, fb.level, coin), rng);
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
        live: Mutex::new(Live {
            battle,
            seq: 0,
            deadline: Some(Instant::now() + Duration::from_secs(secs as u64)),
            over: false,
            started: Instant::now(),
            watchers: Vec::new(),
        }),
        done: tx,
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
        st.invites.drop_all(a.character.id);
        st.invites.drop_all(b.character.id);
        st.fighting.insert(a.character.id);
        st.fighting.insert(b.character.id);
        st.running.insert(id, duel.clone());
        st.joining.insert(
            a.character.id,
            Link {
                duel: duel.clone(),
                side: Side::Player,
                rx: rx.clone(),
            },
        );
    }
    conn.duel = Some(Link {
        duel: duel.clone(),
        side: Side::Mob,
        rx,
    });
    presence::update(shared, conn, None, None);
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
        finish(shared, &link.duel, Some(link.side)).await;
        return;
    }
    conn.duel = Some(link);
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
                return notice_with(w, &BattleError::NotInBattle).await;
            };
            finish(shared, &l.duel, Some(l.side)).await;
            presence::update(shared, conn, None, None);
            Ok(())
        }
        other => unknown_opcode(w, other).await,
    }
}

fn turn_secs(shared: &Shared) -> Duration {
    super::fight::turn_time(shared)
}

async fn play<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    mv: Move,
    seq: u32,
) -> SessionResult {
    let Some(l) = conn.duel.as_ref() else {
        return notice_with(w, &BattleError::NotInBattle).await;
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
                live.seq += 1;
                live.deadline = Some(Instant::now() + turn_secs(shared));
                broadcast(shared, &duel, &live, Step::Turn(&t));
                Ok(live.battle.result.is_some())
            }
        }
    };
    match done {
        Err(e) => notice_with(w, &e).await,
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
        return notice_with(w, &BattleError::NotInBattle).await;
    };
    if l.duel.live().seq != seq {
        return Ok(());
    }
    if l.duel.flags.no_skills {
        return notice_with(w, &ArenaError::NoSkills).await;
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
        return notice_with(w, &unknown).await;
    };
    if learned == 0 {
        let skill = k.name.clone();
        return notice_with(w, &BattleError::NotLearned { skill }).await;
    }
    if !k.usable() {
        let skill = k.name.clone();
        return notice_with(w, &BattleError::NoBattleEffect { skill }).await;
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
                live.seq += 1;
                live.deadline = Some(Instant::now() + turn_secs(shared));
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
        Err(e) => notice_with(w, &e).await,
        Ok(true) => {
            finish(shared, &duel, None).await;
            Ok(())
        }
        Ok(false) => Ok(()),
    }
}

/// Hết giờ lượt: bên đang đi mất lượt (BattleSkip cho cả hai), không xử thua [Đo DT2]. Kết nối nào thức trước làm.
pub(crate) fn timeout(shared: &Shared, conn: &Conn) {
    let Some(l) = conn.duel.as_ref() else {
        return;
    };
    let duel = l.duel.clone();
    let mut live = duel.live();
    let now = Instant::now();
    if live.over || live.deadline.is_none_or(|t| now < t) {
        return;
    }
    let side = live.battle.skip();
    live.seq += 1;
    live.deadline = Some(now + turn_secs(shared));
    broadcast(shared, &duel, &live, Step::Skip(side));
}

/// Hết trận: người thắng nhận BattleEnd thắng, người thua thua; người đầu hàng (Flee, rớt mạng: `quitter`) nhận kết quả
/// bỏ chạy và tính thua [Đo DT3]. Không EXP, Xu, không trừ gì, máu ngoài trận giữ nguyên [Đo DT2]; chỉ cộng bộ đếm
/// thắng thua, rồi CharacterInfo cho cả hai.
async fn finish(shared: &Shared, duel: &Arc<Duel>, quitter: Option<Side>) {
    let (winner, quitter, watchers) = {
        let mut live = duel.live();
        if live.over {
            return;
        }
        let ended = match live.battle.result {
            Some(BattleResult::Won) => Some((Side::Player, None)),
            Some(BattleResult::Lost) => Some((Side::Mob, None)),
            Some(BattleResult::Fled) => None,
            None => quitter.map(|q| (q.other(), Some(q))),
        };
        let Some(ended) = ended else {
            return;
        };
        if ended.1.is_some() {
            live.battle.surrender();
        }
        live.over = true;
        live.deadline = None;
        (ended.0, ended.1, std::mem::take(&mut live.watchers))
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
    for side in [Side::Player, Side::Mob] {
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
                let body = info_body(&cat, &p);
                shared.presence.send_to(&[id], s2c::CHARACTER_INFO, &body);
            }
            (Err(e), _) => tracing::error!("không lưu được thắng thua khiêu chiến của {id}: {e:?}"),
            _ => {}
        }
    }
    {
        let mut st = shared.duels.state();
        for s in &duel.seats {
            st.fighting.remove(&s.id);
            if st.joining.get(&s.id).is_some_and(|l| l.duel.id == duel.id) {
                st.joining.remove(&s.id);
            }
        }
        st.running.remove(&duel.id);
        for v in &watchers {
            if st.watching.get(v) == Some(&duel.id) {
                st.watching.remove(v);
            }
        }
    }
    let _ = duel.done.send(true);
    if duel.flags.watch {
        spectate::unlisted(shared, duel.id);
    }
    let (w, l) = (duel.seat(winner), duel.seat(winner.other()));
    tracing::info!(
        "khiêu chiến {}: {} (cấp {}) thắng {} (cấp {}){}",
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
}

/// Rời game: bỏ lời mời của mình; đang trong trận khiêu chiến (kể cả trận người kia vừa đồng ý mà kết nối này chưa
/// `adopt`) thì tính là đầu hàng [Chưa đo: game gốc "treo máy là thua" chỉ nói Đấu Trường xếp hạng]. Từ đây tới `left`,
/// `start` không mở trận mới cho nhân vật này.
pub(crate) async fn abandon(shared: &Shared, conn: &mut Conn, _peer: SocketAddr) {
    let Some(id) = conn.character_id else {
        return;
    };
    if let Some(v) = conn.watch.take() {
        spectate::stop(shared, id, &v);
    }
    let joining = {
        let mut st = shared.duels.state();
        st.leaving.insert(id);
        st.listeners.remove(&id);
        st.invites.drop_all(id);
        st.joining.remove(&id)
    };
    for l in [conn.duel.take(), joining].into_iter().flatten() {
        finish(shared, &l.duel, Some(l.side)).await;
    }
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
            }
            Ok(())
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
