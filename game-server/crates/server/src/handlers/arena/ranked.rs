//! Đấu Trường xếp hạng (docs/rules/arena.md#đấu-trường-xếp-hạng): bốn dòng của Lôi Đài Quan (Báo danh, Rời hàng chờ, Điểm
//! của tôi, Bảng xếp hạng), gói ArenaStatus / ArenaLeaveQueue, việc chạy nền (`run`: mở, đóng phiên, tự vào lại hàng, ghép)
//! và điểm sau trận (`settle`). Luật thuần ở `game_core::arena::ranked`.
//!
//! Hàng chờ, người chờ vào lại, người muốn được ghép (`wants`) và phiên đang mở nằm ở `Ranked::state` (cả server, một hàng mỗi
//! bậc). Thứ tự khoá: `Duels::state` rồi khoá này (`arena::start` kiểm `wants` dưới cả hai), rồi `presence`; không giữ khoá này
//! cùng `Duel::live`. Điểm tuần đọc rồi ghi dưới `Ranked::results` (một
//! trận ghi xong mới tới trận sau), không ghi đè lên nhau. Giờ của phiên, hàng chờ, thư là `Shared::clock` (test thay được);
//! giờ lượt trong trận là `Instant` như khiêu chiến tự do.

use std::collections::{HashMap, HashSet};
use std::sync::Mutex;

use game_core::arena::ranked::{
    self as rk, Bracket, Ending, RankedError, RankedNotice, Standing, Status, Waiting, Window,
};
use game_core::arena::Flags;
use game_core::battle::Side;
use game_core::common::time::SECOND_MS;
use game_core::npc_menu::{self, Open};
use game_storage::StoreError;

use super::{Clash, Duel};
use crate::packets::arena::status_body;
use crate::packets::quests::npc_say_body;
use crate::packets::ranking::{arena_tabs_body, list_body};
use crate::prelude::*;

/// Nhịp của việc chạy nền: mở, đóng phiên, tự vào lại hàng, ghép.
pub(crate) const TICK: Duration = Duration::from_millis(250);

#[derive(Default)]
pub(crate) struct Ranked {
    state: Mutex<RankedState>,
    /// Ghi điểm tuần của một trận (đọc hai dòng, ghi hai dòng) xong mới tới trận khác; thư thưởng ngày của một phiên
    /// (`pay_session`) cũng đọc điểm dưới khoá này, nên trận hết sát lúc đóng không lọt giữa hai bên.
    pub(super) results: tokio::sync::Mutex<()>,
    /// BXH Đấu Trường đã đọc theo (tuần, bậc), giữ như BXH chung (`ranking::CACHE_TTL`); `settle` bỏ dòng của bậc vừa đánh.
    boards: Mutex<Boards>,
}

#[derive(Default)]
struct Boards {
    /// Tăng mỗi lần bỏ một dòng: bản đọc từ trước lúc bỏ thì không cất lại.
    generation: u64,
    rows: HashMap<(i64, Bracket), (Instant, Board)>,
}

/// Dòng BXH của một (tuần, bậc), dùng chung giữa các lần đọc.
type Board = Arc<Vec<rk::Entry>>;

#[derive(Default)]
pub(super) struct RankedState {
    /// Người muốn được ghép, với số của lần báo danh (`wish`): báo danh thêm vào; rời hàng, rời Đấu Trường, rời game, bỏ trận,
    /// đóng phiên bỏ ra (`drop_wish`: cùng lúc bỏ khỏi hàng chờ và `requeue`). Mọi đường đưa một người vào hàng hay mở trận cho họ
    /// (`back`, `requeue_due`, `settle`, `arena::start`) kiểm tập này ngay lúc làm, dưới cùng khoá. Hàng chờ và `requeue` luôn là
    /// tập con.
    wants: HashMap<i64, u64>,
    /// Số của lần báo danh gần nhất (tăng mỗi lần): báo danh lại sau lúc trận hết là mong muốn mới, `settle` không bỏ.
    wishes: u64,
    pub(super) queue: rk::Queue,
    /// Người chờ tự vào lại hàng: vừa hết trận, hay thử lại sau lỗi database.
    pub(super) requeue: Vec<Rejoin>,
    /// Phiên đang mở (đồng hồ `run` đã thấy).
    pub(super) session: Option<Window>,
    /// Đã đưa các phiên đóng lúc server không chạy vào `unpaid` (nhịp đầu tiên có xếp hạng bật).
    caught_up: bool,
    /// Phiên còn thư thưởng ngày chưa trả xong (lỗi database lúc đóng hay lúc trả bù), cũ trước: nhịp sau thử lại, mỗi phiên
    /// `RETRY_MS` một lần, tới khi trả xong hay phiên đã đóng quá `rk::CATCH_UP_DAYS` ngày.
    pub(super) unpaid: Vec<Unpaid>,
    /// Tuần còn thư thưởng tuần chưa trả: thêm lúc phiên cuối tuần theo lịch đóng (`rk::last_of_week`), lúc tuần hết (00:00
    /// thứ Hai: lịch sửa giữa tuần làm phiên cuối đổi) và lúc trả bù. Trả khi tuần không còn phiên mở, trận đang đánh hay đang
    /// ghi điểm (`pay_week`); chưa được thì thử lại sau `RETRY_MS`, bỏ khi tuần đã hết quá `rk::CATCH_UP_DAYS` ngày.
    pub(super) unpaid_weeks: Vec<UnpaidWeek>,
    /// Tuần của nhịp trước (`tick`): đổi tuần thì tuần trước vào `unpaid_weeks`.
    week_seen: Option<i64>,
    /// Trận xếp hạng đã ra khỏi `running` mà chưa ghi xong điểm, theo tuần (`Settling`): thưởng tuần chờ các trận này.
    settling: HashMap<i64, u32>,
}

/// Tuần còn thư thưởng tuần phải trả, thử lại lúc `at` (ms `Shared::clock`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(super) struct UnpaidWeek {
    pub(super) week: i64,
    pub(super) at: u64,
}

/// Một trận xếp hạng đang ghi điểm: tạo trước khi trận ra khỏi `running` (`finish`, trước `release`), bỏ sau khi `settle` xong.
/// `pay_week` coi trận như còn đánh tới lúc đó, nên không trả thưởng tuần thiếu trận cuối.
pub(crate) struct Settling<'a> {
    shared: &'a Shared,
    week: i64,
}

impl<'a> Settling<'a> {
    pub(crate) fn start(shared: &'a Shared, m: RankedMatch) -> Self {
        let week = rk::week_of(m.session.open);
        *shared
            .duels
            .ranked
            .state()
            .settling
            .entry(week)
            .or_default() += 1;
        Settling { shared, week }
    }
}

impl Drop for Settling<'_> {
    fn drop(&mut self) {
        let mut st = self.shared.duels.ranked.state();
        if let Some(n) = st.settling.get_mut(&self.week) {
            *n -= 1;
            if *n == 0 {
                st.settling.remove(&self.week);
            }
        }
    }
}

/// Phiên còn thư thưởng ngày phải trả, thử lại lúc `at` (ms `Shared::clock`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(super) struct Unpaid {
    pub(super) session: Window,
    pub(super) at: u64,
}

/// Một người chờ tự vào lại hàng lúc `at` (ms `Shared::clock`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(super) struct Rejoin {
    pub(super) id: i64,
    pub(super) at: u64,
    /// Lúc vào hàng cũ khi thử lại sau lỗi database (giữ chỗ); `None` sau trận (đếm lại từ lúc vào lại) [Đo DT5].
    pub(super) since: Option<u64>,
}

/// Lỗi database lúc đưa một người vào hàng hay mở trận: thử lại sau chừng này, không thử lại mỗi nhịp.
pub(super) const RETRY_MS: u64 = 5 * SECOND_MS;

impl RankedState {
    /// Báo danh: mong muốn mới (số mới), bỏ chỗ chờ tự vào lại cũ. Trả số của lần báo danh này.
    pub(super) fn wish(&mut self, id: i64) -> u64 {
        self.wishes += 1;
        self.wants.insert(id, self.wishes);
        self.requeue.retain(|r| r.id != id);
        self.wishes
    }

    /// `id` đang muốn được ghép.
    pub(super) fn wants(&self, id: i64) -> bool {
        self.wants.contains_key(&id)
    }

    /// Không ai muốn được ghép.
    #[cfg(test)]
    pub(super) fn nobody_wants(&self) -> bool {
        self.wants.is_empty()
    }

    /// Số của lần báo danh đang có của `id` (`None`: không muốn được ghép).
    pub(super) fn wish_of(&self, id: i64) -> Option<u64> {
        self.wants.get(&id).copied()
    }

    /// Thôi muốn được ghép: bỏ khỏi `wants`, hàng chờ và danh sách tự vào lại cùng lúc. `true` khi có ở một trong ba.
    pub(super) fn drop_wish(&mut self, id: i64) -> bool {
        let before = self.requeue.len();
        self.requeue.retain(|r| r.id != id);
        let wanted = self.wants.remove(&id).is_some();
        self.queue.leave(id) || self.requeue.len() != before || wanted
    }

    /// Như `drop_wish`, chỉ khi lần báo danh vẫn là `wish` (số lúc trận hết): báo danh lại sau đó thì giữ. `true` khi đã bỏ.
    fn drop_wish_if(&mut self, id: i64, wish: Option<u64>) -> bool {
        if self.wish_of(id) != wish {
            return false;
        }
        self.drop_wish(id);
        true
    }

    /// Hết phiên: không ai muốn được ghép nữa. Trả người đang đứng trong hàng chờ.
    fn drop_all(&mut self) -> Vec<i64> {
        self.requeue.clear();
        self.wants.clear();
        self.queue.clear()
    }

    /// Đưa phiên chưa trả xong thư vào danh sách thử lại (lần thử kế: `at`), không trùng.
    fn owe(&mut self, session: Window, at: u64) {
        if !self.unpaid.iter().any(|u| u.session == session) {
            self.unpaid.push(Unpaid { session, at });
            self.unpaid.sort_by_key(|u| u.session.open);
        }
    }

    /// Đưa tuần `week` vào danh sách trả thưởng tuần (lần thử kế: `at`), không trùng.
    pub(super) fn owe_week(&mut self, week: i64, at: u64) {
        match self.unpaid_weeks.iter_mut().find(|u| u.week == week) {
            Some(u) => u.at = u.at.min(at),
            None => {
                self.unpaid_weeks.push(UnpaidWeek { week, at });
                self.unpaid_weeks.sort_by_key(|u| u.week);
            }
        }
    }

    /// Thử lại sau `RETRY_MS` cho người còn muốn được ghép, giữ lúc vào hàng.
    fn retry(&mut self, ws: &[Waiting], now: u64) {
        for w in ws {
            if self.wants(w.id) && !self.queue.contains(w.id) {
                self.requeue.retain(|r| r.id != w.id);
                self.requeue.push(Rejoin {
                    id: w.id,
                    at: now + RETRY_MS,
                    since: Some(w.since),
                });
            }
        }
    }

    /// Đưa `w` vào hàng nếu họ vẫn muốn được ghép và chưa đứng trong hàng; `true` khi vừa vào.
    fn rejoin(&mut self, w: Waiting) -> bool {
        if !self.wants(w.id) || self.queue.contains(w.id) {
            return false;
        }
        self.queue.join(w);
        true
    }
}

impl Ranked {
    pub(super) fn state(&self) -> std::sync::MutexGuard<'_, RankedState> {
        self.state.lock().unwrap_or_else(|e| e.into_inner())
    }

    fn boards(&self) -> std::sync::MutexGuard<'_, Boards> {
        self.boards.lock().unwrap_or_else(|e| e.into_inner())
    }

    /// Bỏ mọi BXH đã đọc: một nhân vật vừa đổi tên, lần hỏi sau đọc lại database.
    pub(crate) fn forget_boards(&self) {
        let mut b = self.boards();
        b.generation += 1;
        b.rows.clear();
    }
}

/// Dòng BXH của (tuần, bậc): bản đã đọc trong `ranking::CACHE_TTL`, không thì đọc database.
async fn entries(
    shared: &Shared,
    week: i64,
    bracket: Bracket,
) -> Result<Arc<Vec<rk::Entry>>, StoreError> {
    let ttl = shared.ranking.ttl();
    let generation = {
        let b = shared.duels.ranked.boards();
        if let Some((at, rows)) = b.rows.get(&(week, bracket)) {
            if at.elapsed() < ttl {
                return Ok(rows.clone());
            }
        }
        b.generation
    };
    let rows = Arc::new(shared.store.arena_entries(week, bracket).await?);
    let mut b = shared.duels.ranked.boards();
    if !ttl.is_zero() && b.generation == generation {
        // Chỉ giữ BXH của tuần đang đọc: tuần cũ không ai hỏi lại, không để bản cũ nằm mãi.
        b.rows.retain(|(w, _), _| *w == week);
        b.rows
            .insert((week, bracket), (Instant::now(), rows.clone()));
    }
    Ok(rows)
}

/// Bỏ BXH đã đọc của (tuần, bậc): trận vừa ghi điểm thì hạng, điểm hiện ngay.
fn forget_board(shared: &Shared, week: i64, bracket: Bracket) {
    let mut b = shared.duels.ranked.boards();
    b.generation += 1;
    b.rows.remove(&(week, bracket));
}

/// Phần xếp hạng của một trận: bậc, phiên (điểm, thưởng ngày tính theo ngày của phiên kể cả khi trận hết sau lúc đóng),
/// điểm hai bên lúc ghép (thẻ VS), lúc mỗi bên vào hàng (trận huỷ thì người còn lại về hàng giữ chỗ cũ).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(crate) struct RankedMatch {
    pub(crate) bracket: Bracket,
    pub(crate) session: Window,
    pub(crate) points: [u32; 2],
    pub(crate) since: [u64; 2],
}

/// Đấu Trường và xếp hạng đều bật (cấu hình).
pub(crate) fn ranked_on(cat: &Catalog) -> bool {
    cat.arena.enabled() && cat.arena.ranked.enabled()
}

/// ArenaStatus (c2s): trả trạng thái. ArenaLeaveQueue: như dòng Rời hàng chờ. ArenaSignup: như dòng Báo danh, không cần
/// đứng cạnh Lôi Đài Quan (game gốc báo danh thẳng từ tab "Đấu"), chỉ cần đứng ở Đấu Trường.
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    if !payload.is_empty() {
        let name = match opcode {
            c2s::ARENA_STATUS => "ArenaStatus",
            c2s::ARENA_SIGNUP => "ArenaSignup",
            _ => "ArenaLeaveQueue",
        };
        return bad_layout(w, name).await;
    }
    match opcode {
        c2s::ARENA_STATUS => {
            let Some((id, level)) = me(conn) else {
                return fail_with(w, &CommonError::NotInGame).await;
            };
            let s = db(w, peer, status(shared, id, level, (shared.clock)()).await).await?;
            send(w, s2c::ARENA_STATUS, &status_body(&s)).await
        }
        c2s::ARENA_LEAVE_QUEUE => leave_queue(w, shared, conn, peer).await,
        c2s::ARENA_SIGNUP => {
            // Đấu Trường hay xếp hạng tắt: "chưa mở" trước cả điều kiện chỗ đứng (dòng NPC cũng không còn) [project đặt].
            let cat = shared.cat();
            if !ranked_on(&cat) {
                let label = &cat.arena.ranked.signup_label;
                return notice_with(w, &npc_menu::unavailable_notice(label)).await;
            }
            // Dòng Báo danh chỉ có ở Lôi Đài Quan trong M29; gói riêng giữ điều kiện đứng ở Đấu Trường [Suy luận].
            if conn.pos.map_or(0, |p| p.map) != cat.arena.map {
                return notice_with(w, &RankedError::NotHere).await;
            }
            // Hộp thoại NPC đang mở (nếu có) vẫn mở: gói này không đi qua menu.
            let open = conn.npc_menu.clone();
            let r = signup(w, shared, conn, peer).await;
            conn.npc_menu = open;
            r
        }
        other => unknown_opcode(w, other).await,
    }
}

/// Mã và cấp của người đang chơi (cấp như người khác thấy).
fn me(conn: &Conn) -> Option<(i64, u16)> {
    Some((conn.character_id?, conn.session.as_ref()?.level()))
}

async fn db<W: AsyncWrite + Unpin, T>(
    w: &mut W,
    peer: SocketAddr,
    r: Result<T, StoreError>,
) -> SessionResult<T> {
    match r {
        Ok(v) => Ok(v),
        Err(e) => {
            tracing::error!("[{peer}] lỗi database (Đấu Trường xếp hạng): {e:?}");
            fail_with(w, &CommonError::ServerError)
                .await
                .and(Err(SessionError::Refused(crate::text::tr(
                    &CommonError::ServerError,
                ))))
        }
    }
}

/// Điểm tuần hiện tại của `id` ở bậc `bracket` (tuần của `now`; trong phiên là tuần của lúc mở phiên: `rk::week_at`).
async fn standing(
    shared: &Shared,
    r: &rk::RankedRules,
    id: i64,
    bracket: Bracket,
    now: u64,
) -> Result<Standing, StoreError> {
    let saved = shared.store.arena_standing(id).await?;
    Ok(Standing::current(saved, r, rk::week_at(r, now), bracket))
}

/// Trạng thái của một người lúc `now` (tab "Đấu", như `s2c/1269 0x69`).
async fn status(shared: &Shared, id: i64, level: u16, now: u64) -> Result<Status, StoreError> {
    let cat = shared.cat();
    let r = &cat.arena.ranked;
    let on = ranked_on(&cat);
    let window = on.then(|| rk::status_window(r, now)).flatten();
    let current = on.then(|| rk::window_at(r, now)).flatten();
    // Đang chờ tự vào lại hàng sau trận (`requeue_secs`) cũng là trong hàng (giây chờ 0): tab hiện Rời hàng, bấm thì
    // `forget` bỏ cả chỗ chờ này [project đặt].
    let (since, rejoining) = {
        let st = shared.duels.ranked.state();
        let rejoining = st.wants(id) && st.requeue.iter().any(|r| r.id == id);
        (st.queue.since(id), rejoining)
    };
    let mut s = Status {
        in_queue: since.is_some() || rejoining,
        queued_secs: since.map_or(0, |t| {
            (now.saturating_sub(t) / SECOND_MS).min(u32::MAX as u64) as u32
        }),
        daily: r.daily_matches,
        weekly: r.week_matches,
        open: window.map_or(0, |w| w.open),
        close: window.map_or(0, |w| w.close),
        open_now: current.is_some(),
        ..Status::default()
    };
    let Some(bracket) = rk::bracket(level) else {
        return Ok(s);
    };
    let st = standing(shared, r, id, bracket, now).await?;
    let week = rk::week_at(r, now);
    // Hạng đếm thẳng trong database (người hơn mình), không đọc cả bậc; BXH đọc sẵn chỉ dùng cho RankingList.
    let rank = if st.ranked() {
        shared.store.arena_rank(week, bracket, id).await?
    } else {
        0
    };
    let day = rk::day_at(r, now);
    s.bracket = Some(bracket);
    s.points = st.points;
    s.rank = rank;
    s.today = st.today(day);
    s.week = st.matches_week;
    Ok(s)
}

/// Gửi trạng thái cho người đang online (việc chạy nền, sau trận); lỗi database chỉ ghi log.
pub(crate) async fn push_status(shared: &Shared, id: i64) {
    let Some(info) = shared.presence.info(id) else {
        return;
    };
    match status(shared, id, info.level, (shared.clock)()).await {
        Ok(s) => {
            shared
                .presence
                .send_to(&[id], s2c::ARENA_STATUS, &status_body(&s));
        }
        Err(e) => tracing::error!("không đọc được trạng thái Đấu Trường của {id}: {e:?}"),
    }
}

/// Không muốn được ghép nữa (rời hàng, rời Đấu Trường, rời game, trận huỷ vì đang đánh quái): bỏ khỏi `wants`, hàng chờ và
/// danh sách tự vào lại, ở bất kỳ lúc nào (đang chờ, vừa được ghép, đang đánh): cặp chưa mở được thì `arena::start` không mở,
/// trận đang đánh hết thì không tự vào lại hàng. `true` khi đã muốn được ghép hay còn đứng trong hàng.
pub(crate) fn forget(shared: &Shared, id: i64) -> bool {
    shared.duels.ranked.state().drop_wish(id)
}

/// Dòng "Báo danh": ngoài phiên báo giờ phiên kế [Đo DT5]; dưới cấp 30 không được [project đặt]; trong phiên vào hàng chờ của
/// bậc mình, rồi ArenaStatus (trong hàng) và "Đã báo danh, đang tìm đối thủ" [Đo DT5].
pub(crate) async fn signup<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    conn.npc_menu = None;
    let Some((id, level)) = me(conn) else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let cat = shared.cat();
    let r = &cat.arena.ranked;
    // Đấu Trường hay xếp hạng đang tắt (cấu hình): gói ArenaSignup vẫn tới được dù NPC không còn dòng này [project đặt].
    if !ranked_on(&cat) {
        return notice_with(w, &npc_menu::unavailable_notice(&r.signup_label)).await;
    }
    let Some(bracket) = rk::bracket(level) else {
        return notice_with(
            w,
            &RankedError::TooLow {
                level: Bracket::From30.min_level(),
            },
        )
        .await;
    };
    let now = (shared.clock)();
    if rk::window_at(r, now).is_none() {
        let Some(next) = rk::next_window(r, now) else {
            return notice_with(w, &npc_menu::unavailable_notice(&r.signup_label)).await;
        };
        let (time, date) = rk::clock_date(next.open);
        return notice_with(w, &RankedError::OpensAt { time, date }).await;
    }
    let st = db(w, peer, standing(shared, r, id, bracket, now).await).await?;
    {
        let mut q = shared.duels.ranked.state();
        q.wish(id);
        q.queue.join(Waiting {
            id,
            bracket,
            points: st.points,
            since: now,
        });
    }
    let s = db(w, peer, status(shared, id, level, now).await).await?;
    send(w, s2c::ARENA_STATUS, &status_body(&s)).await?;
    tracing::info!("[{peer}] {id} báo danh Đấu Trường bậc {}", bracket.id());
    notice_with(w, &RankedNotice::SignedUp).await
}

/// Dòng "Rời hàng chờ" và ArenaLeaveQueue: ArenaStatus rồi "Đã rời hàng chờ Đấu trường", kể cả khi không đứng trong hàng
/// [Đo DT5].
pub(crate) async fn leave_queue<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    conn.npc_menu = None;
    let Some((id, level)) = me(conn) else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    forget(shared, id);
    let s = db(w, peer, status(shared, id, level, (shared.clock)()).await).await?;
    send(w, s2c::ARENA_STATUS, &status_body(&s)).await?;
    notice_with(w, &RankedNotice::LeftQueue).await
}

/// Dòng "Điểm của tôi": lời của Lôi Đài Quan với một nút OK (game gốc: `s2c/0`) [Đo DT1, DT5].
pub(crate) async fn points<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    npc: u32,
    name: &str,
) -> SessionResult {
    conn.npc_menu = None;
    let Some((id, level)) = me(conn) else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    if rk::bracket(level).is_none() {
        return notice_with(
            w,
            &RankedError::TooLow {
                level: Bracket::From30.min_level(),
            },
        )
        .await;
    }
    let s = db(w, peer, status(shared, id, level, (shared.clock)()).await).await?;
    let cat = shared.cat();
    let text = crate::text::tr(&rk::points_text(&cat.arena.ranked, &s));
    let text = npc_menu::wrap(&text, npc_menu::LINE_MAX);
    send(
        w,
        s2c::NPC_SAY,
        &npc_say_body(npc, name, &text, &npc_menu::ok()),
    )
    .await?;
    conn.npc_menu = Some(Open::at(npc, None));
    Ok(())
}

/// Dòng "Bảng xếp hạng": RankingTabs của bốn tab Đấu Trường (7–10), rồi RankingList của bậc mình (dưới cấp 30: bậc 1) [Đo
/// DT5]. BXH chung (RankingOpen) vẫn chỉ có tab 0–6.
pub(crate) async fn open_board<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    conn.npc_menu = None;
    let Some((id, level)) = me(conn) else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    send(w, s2c::RANKING_TABS, &arena_tabs_body()).await?;
    board_list(
        w,
        shared,
        id,
        rk::bracket(level).unwrap_or(Bracket::From30),
        peer,
    )
    .await
}

/// RankingList của tab Đấu Trường của bậc: điểm cao nhất tuần này, "đạt lúc"; dòng của mình là hạng, điểm hiện tại (DT5).
pub(crate) async fn board_list<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    bracket: Bracket,
    peer: SocketAddr,
) -> SessionResult {
    let week = rk::week_at(&shared.cat().arena.ranked, (shared.clock)());
    let entries = db(w, peer, entries(shared, week, bracket).await).await?;
    let rows = rk::board(&entries, week, bracket, game_core::ranking::TOP);
    let mine = rk::mine(&entries, week, bracket, me);
    send(
        w,
        s2c::RANKING_LIST,
        &list_body(rk::board_tab(bracket), &rows, &mine),
    )
    .await
}

/// Trận xếp hạng hết thế nào, chốt một lần dưới khoá `Duel::live` trong `finish` (không đọc lại `Live::forfeit` sau đó: trận
/// thắng thường mà lượt lỡ thứ 3 tới cùng lúc vẫn là thắng thường).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(crate) enum Outcome {
    /// Hết bình thường: bên thắng.
    Won(Side),
    /// Bên này đầu hàng (Flee) hay rớt mạng.
    Quit(Side),
    /// Bên này lỡ đủ `miss_limit` lượt.
    Missed(Side),
}

impl Outcome {
    /// Bên bỏ trận (ra khỏi hàng, bị trừ, không tính trận).
    pub(crate) fn leaver(self) -> Option<Side> {
        match self {
            Outcome::Won(_) => None,
            Outcome::Quit(s) | Outcome::Missed(s) => Some(s),
        }
    }

    pub(crate) fn winner(self) -> Side {
        match self {
            Outcome::Won(w) => w,
            Outcome::Quit(s) | Outcome::Missed(s) => s.other(),
        }
    }
}

/// Hết một trận xếp hạng (`finish` đã gửi BattleEnd): điểm Elo hai bên (kết thúc sớm: bên ở lại 0 điểm, bên bỏ bị trừ),
/// số trận, đối thủ; ArenaStatus cho cả hai; ai không đầu hàng, không lỡ đủ lượt thì `requeue_secs` sau tự vào lại hàng
/// [Đo DT5; "Không sẵn sàng hoặc treo máy là thua và ra khỏi hàng": Luật]. Trận hết sau lúc đóng phiên vẫn tính và xét
/// thưởng ngày ngay [project đặt]. `wish`: lần báo danh của bên bỏ lúc trận hết (`RankedState::wish_of`); bên bỏ chỉ ra khỏi
/// hàng nếu vẫn là lần đó (báo danh lại trong lúc ghi điểm là mong muốn mới, giữ).
pub(super) async fn settle(
    shared: &Shared,
    duel: &Duel,
    m: RankedMatch,
    outcome: Outcome,
    wish: Option<u64>,
) {
    let cat = shared.cat();
    let r = &cat.arena.ranked;
    let now = (shared.clock)();
    let ids = [duel.seats[0].id, duel.seats[1].id];
    // Lỡ đủ lượt tính như bỏ trận: bên lỡ bị trừ, không tính trận; bên kia tính trận, 0 điểm [project đặt].
    let leaver = outcome.leaver();
    let end = match outcome {
        Outcome::Won(w) => Ending::Normal {
            a_won: w == Side::Player,
        },
        Outcome::Quit(q) | Outcome::Missed(q) => Ending::Quit {
            a_quit: q == Side::Player,
        },
    };
    let saved = record(shared, r, duel, m, end, now).await;
    // Lỗi database cũng phải trả trạng thái và cho người ở lại vào lại hàng: trận đã hết dù điểm không ghi được.
    {
        let at = now + r.requeue_secs as u64 * SECOND_MS;
        let mut st = shared.duels.ranked.state();
        for side in [Side::Player, Side::Mob] {
            let id = duel.seat(side).id;
            if Some(side) == leaver {
                // Bỏ trận, lỡ đủ lượt: ra khỏi hàng (cả hàng chờ, chỗ chờ tự vào lại).
                st.drop_wish_if(id, wish);
            } else if st.wants(id) {
                // Rời hàng giữa trận (hay giữa lúc trận hết và đây) thì không còn trong `wants`: không tự vào lại.
                st.requeue.push(Rejoin {
                    id,
                    at,
                    since: None,
                });
            }
        }
    }
    // Sau khi đã vào danh sách tự vào lại: ArenaStatus đầu tiên sau trận đã báo trong hàng, không nháy "chưa báo danh".
    for id in ids {
        push_status(shared, id).await;
    }
    if let Some((saved, true)) = saved {
        for (id, s) in ids.into_iter().zip(&saved) {
            if let Some(s) = s.as_ref().filter(|s| rk::daily_due(r, s, m.session.day())) {
                if pay_daily(shared, &cat, id, s.bracket, m.session)
                    .await
                    .is_err()
                {
                    owe(shared, m.session, now);
                }
            }
        }
    }
}

/// Bậc hiện tại của `id` theo cấp (người online: `presence`; không thì database). Không đọc được thì `None`.
async fn bracket_now(shared: &Shared, id: i64) -> Option<Bracket> {
    if let Some(p) = shared.presence.info(id) {
        return rk::bracket(p.level);
    }
    match shared.store.player(id).await {
        Ok(Some((_, p))) => rk::bracket(p.character.level),
        Ok(None) => None,
        Err(e) => {
            tracing::error!("không đọc được cấp của {id} (Đấu Trường): {e:?}");
            None
        }
    }
}

/// Đọc, ghi điểm tuần của hai bên một trận dưới khoá `results`; trả điểm đã lưu của từng bên và "phiên đã đóng" (xét sau khi lưu:
/// đã qua lúc đóng của phiên đang mở cùng ngày, hay `run` không còn phiên đó vì xếp hạng tắt / đổi lịch hẳn giữa phiên. `pay_session` của lúc đóng hoặc đã đọc điểm
/// vừa lưu, hoặc chạy sau khoá này và ở đây đã thấy phiên đóng, trận tự trả thư; khoá thư chống trùng). Lỗi đọc: không ghi gì.
/// Hai dòng ghi chung một lần (`arena_save_pair`: một giao dịch), không có lúc một bên được điểm mà bên kia không bị trừ. Bên đã
/// lên bậc khác từ lúc ghép (`bracket_now`) thì không ghi dòng của bên đó: không bao giờ ghi điểm vào bậc không phải bậc hiện tại
/// (dòng bậc thật của họ giữ nguyên). Lỗi thì `None`, chỉ ghi log.
async fn record(
    shared: &Shared,
    r: &game_core::arena::ranked::RankedRules,
    duel: &Duel,
    m: RankedMatch,
    end: Ending,
    now: u64,
) -> Option<([Option<Standing>; 2], bool)> {
    let week = rk::week_of(m.session.open);
    let ids = [duel.seats[0].id, duel.seats[1].id];
    // Không biết cấp (lỗi đọc): coi như vẫn ở bậc của trận.
    let mut fits = [true; 2];
    for (fit, id) in fits.iter_mut().zip(ids) {
        if let Some(b) = bracket_now(shared, id).await {
            *fit = b == m.bracket;
        }
    }
    let _one = shared.duels.ranked.results.lock().await;
    let read = |id| async move {
        let s = shared.store.arena_standing(id).await?;
        Ok::<_, StoreError>(Standing::current(s, r, week, m.bracket))
    };
    let (mut a, mut b) = match (read(ids[0]).await, read(ids[1]).await) {
        (Ok(a), Ok(b)) => (a, b),
        (Err(e), _) | (_, Err(e)) => {
            tracing::error!("không đọc được điểm Đấu Trường trận {}: {e:?}", duel.id);
            return None;
        }
    };
    let (da, db) = rk::apply(r.k, &mut a, &mut b, ids, end, m.session.day(), now);
    let store = &shared.store;
    let saved = match fits {
        [true, true] => {
            store
                .arena_save_pair((ids[0], a.clone()), (ids[1], b.clone()))
                .await
        }
        [true, false] => store.arena_save(ids[0], a.clone()).await,
        [false, true] => store.arena_save(ids[1], b.clone()).await,
        [false, false] => Ok(()),
    };
    for (fit, id) in fits.iter().zip(ids) {
        if !fit {
            tracing::warn!(
                "xếp hạng {}: {id} đã sang bậc khác bậc {} của trận, không ghi điểm",
                duel.id,
                m.bracket.id()
            );
        }
    }
    forget_board(shared, week, m.bracket);
    if let Err(e) = saved {
        tracing::error!("không lưu được điểm Đấu Trường trận {}: {e:?}", duel.id);
        return None;
    }
    tracing::info!(
        "xếp hạng {}: {} {:+} → {}, {} {:+} → {}",
        duel.id,
        duel.seats[0].name,
        da,
        a.points,
        duel.seats[1].name,
        db,
        b.points
    );
    // Phiên đang mở (`run`) cùng ngày với phiên của trận (kể cả phiên sửa lịch được nhận thay): đóng khi qua giờ đóng của nó. Không
    // còn phiên đó (đóng sớm vì tắt, đổi lịch hẳn sang giờ khác, hay đã sang phiên ngày khác): đã đóng.
    let closed = match shared.duels.ranked.state().session {
        Some(s) if s.day() == m.session.day() => (shared.clock)() >= s.close,
        _ => true,
    };
    Some(([fits[0].then_some(a), fits[1].then_some(b)], closed))
}

/// Thư thưởng ngày (một thư mỗi người mỗi ngày phiên: khoá `arena:daily:<ngày của phiên>`, nên phiên bị sửa lịch giữa chừng hay
/// trả bù cũng không gửi hai lần); người online nhận MailNew, MailUnread.
/// `Ok(true)` khi vừa gửi, `Ok(false)` khi đã gửi rồi (trùng khoá) hay không có quà; lỗi database: `Err` (đã ghi log).
async fn pay_daily(
    shared: &Shared,
    cat: &Catalog,
    id: i64,
    bracket: Bracket,
    session: Window,
) -> Result<bool, StoreError> {
    let Some(m) = rk::daily_mail(cat, bracket, session.day(), crate::text::translate()) else {
        return Ok(false);
    };
    match shared.store.send_mail(id, m, (shared.clock)()).await {
        Ok(Some(m)) => {
            crate::handlers::mail::push(shared, id, &m);
            grant_fame(shared, cat, id, rk::daily_fame(&cat.arena.ranked)).await;
            Ok(true)
        }
        Ok(None) => Ok(false),
        Err(e) => {
            tracing::error!("không gửi được thư thưởng Đấu Trường cho {id}: {e:?}");
            Err(e)
        }
    }
}

/// Danh vọng của thư thưởng vừa gửi (docs/rules/arena.md#danh-vọng): cộng thẳng vào nhân vật (cùng một lần với thư, vì thư có khoá
/// chỉ gửi được một lần); người online nhận lại CharacterInfo. Lỗi database chỉ ghi log: thư đã gửi, danh vọng lần đó mất.
async fn grant_fame(shared: &Shared, cat: &Catalog, id: i64, fame: u32) {
    if fame == 0 {
        return;
    }
    let mut after = None;
    let r = shared
        .store
        .update_player(
            id,
            Box::new(|p| {
                game_core::titles::add_fame(&mut p.character, fame);
                after = Some(p.clone());
            }),
        )
        .await;
    match (r, after) {
        (Ok(()), Some(p)) => {
            let body = crate::packets::character::info_body(cat, &p, (shared.clock)());
            shared.presence.send_to(&[id], s2c::CHARACTER_INFO, &body);
        }
        (Err(e), _) => {
            tracing::error!("không cộng được {fame} danh vọng Đấu Trường cho {id}: {e:?}")
        }
        _ => {}
    }
}

/// Phiên còn thư chưa trả xong vì lỗi database lúc `now`: nhịp từ `now + RETRY_MS` thử lại (`tick`).
fn owe(shared: &Shared, session: Window, now: u64) {
    shared.duels.ranked.state().owe(session, now + RETRY_MS);
}

/// Việc chạy nền suốt đời server (`serve`).
pub(crate) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(TICK);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        tick(&shared, (shared.clock)()).await;
    }
}

/// Một nhịp: đóng phiên vừa hết, mở phiên mới, đưa người hết trận vào lại hàng, ghép.
pub(super) async fn tick(shared: &Shared, now: u64) {
    let cat = shared.cat();
    let r = &cat.arena.ranked;
    let window = ranked_on(&cat).then(|| rk::window_at(r, now)).flatten();
    let (closed, opened, adopted, queued, catch_up, retry, weeks) = {
        let mut st = shared.duels.ranked.state();
        // Trả bù chỉ chạy ở nhịp đầu tiên có xếp hạng bật: tắt lúc server lên thì chờ tới khi bật. Phiên trả chưa xong (lỗi
        // database) vào `unpaid`, thử lại ở nhịp sau.
        let on = ranked_on(&cat);
        let catch_up = on && !std::mem::replace(&mut st.caught_up, true);
        st.unpaid.retain(|u| rk::still_owed(u.session, now));
        st.unpaid_weeks.retain(|u| rk::week_still_owed(u.week, now));
        // Tuần vừa hết (và tuần trước lúc server lên): trả nếu chưa trả, kể cả khi lịch sửa giữa tuần làm phiên cuối không còn
        // đóng lần nào nữa [project đặt]. Dấu `arena_weeks_paid` và khoá thư chống trùng.
        let this_week = rk::week_of(now);
        if st.week_seen != Some(this_week) {
            st.week_seen = Some(this_week);
            st.owe_week(this_week - 1, now);
        }
        let retry: Vec<Window> = if on {
            let (due, wait): (Vec<_>, Vec<_>) = st.unpaid.iter().partition(|u| u.at <= now);
            st.unpaid = wait;
            due.into_iter().map(|u| u.session).collect()
        } else {
            Vec::new()
        };
        let weeks: Vec<i64> = if on {
            let (due, wait): (Vec<_>, Vec<_>) = st.unpaid_weeks.iter().partition(|u| u.at <= now);
            st.unpaid_weeks = wait;
            due.into_iter().map(|u| u.week).collect()
        } else {
            Vec::new()
        };
        // Lịch sửa giữa phiên mà phiên mới vẫn phủ lúc này, chồng lên phiên cũ và cùng ngày: nhận làm phiên hiện tại, không đóng
        // (không tin "đã đóng", không trả thư sớm), không mở lại [project đặt].
        let adopted = match (st.session, window) {
            (Some(old), Some(w)) => {
                old != w && w.open < old.close && old.open < w.close && old.day() == w.day()
            }
            _ => false,
        };
        if adopted {
            st.session = window;
        }
        let closed = st.session.filter(|s| Some(*s) != window);
        if closed.is_some() {
            st.session = None;
        }
        let opened = window.filter(|w| st.session != Some(*w));
        if opened.is_some() {
            st.session = opened;
        }
        let queued = if window.is_none() {
            st.drop_all()
        } else {
            Vec::new()
        };
        (closed, opened, adopted, queued, catch_up, retry, weeks)
    };
    if let Some(c) = closed {
        close(shared, &cat, c, queued, now).await;
        if rk::last_of_week(r, c) {
            // Thưởng tuần: nhịp kế (trận đang đánh của phiên này hết rồi mới trả).
            shared
                .duels
                .ranked
                .state()
                .owe_week(rk::week_of(c.open), now);
        }
    }
    let again = |s: &Window| !closed.is_some_and(|c| c == *s);
    let pending = if catch_up {
        rk::recent_closed(r, now)
    } else {
        Vec::new()
    };
    if catch_up {
        // Trả bù thưởng tuần của các tuần chốt lúc server không chạy (khoá thư chống trùng).
        let mut st = shared.duels.ranked.state();
        for w in pending.iter().filter(|w| rk::last_of_week(r, **w)) {
            st.owe_week(rk::week_of(w.open), now);
        }
    }
    for week in weeks {
        let (paid, done) = pay_week(shared, &cat, week).await;
        if paid > 0 {
            tracing::info!("Đấu Trường: {paid} thư thưởng tuần {week}");
        }
        if !done {
            // Tuần còn trận đang đánh / đang ghi điểm, hay lỗi database: thử lại [project đặt].
            shared.duels.ranked.state().owe_week(week, now + RETRY_MS);
        }
    }
    for session in pending.into_iter().chain(retry).filter(again) {
        let (paid, done) = pay_session(shared, &cat, session).await;
        if paid > 0 {
            tracing::info!(
                "Đấu Trường: trả bù {paid} thư thưởng ngày của phiên {}",
                session.open
            );
        }
        if !done {
            owe(shared, session, now);
        }
    }
    if opened.is_some() || adopted {
        // [project đặt] người đang ở Đấu Trường thấy ngay phiên đã mở (hay giờ mới của phiên).
        for p in shared.presence.on_map(cat.arena.map) {
            push_status(shared, p.id).await;
        }
    }
    let Some(session) = window else {
        return;
    };
    requeue_due(shared, &cat, now).await;
    matchmake(shared, &cat, session, now).await;
}

/// Đóng phiên: không ghép nữa (hàng chờ bỏ hết), tin chạy "Đấu trường đã đóng, hẹn gặp lại ở phiên sau", ArenaStatus mang giờ
/// phiên kế cho người đã chờ và người ở Đấu Trường, thư thưởng ngày cho người đủ trận của phiên [Đo DT5]. Trận đang đánh
/// đánh tiếp, hết thì vẫn tính (`settle`) [project đặt].
async fn close(shared: &Shared, cat: &Catalog, session: Window, queued: Vec<i64>, now: u64) {
    shared
        .presence
        .announce(&crate::text::tr(&RankedNotice::Closed));
    let mut ids = queued;
    ids.extend(shared.presence.on_map(cat.arena.map).iter().map(|p| p.id));
    let mut seen = HashSet::new();
    ids.retain(|id| seen.insert(*id));
    for id in ids {
        push_status(shared, id).await;
    }
    let (paid, done) = pay_session(shared, cat, session).await;
    tracing::info!(
        "Đấu Trường đóng phiên {}: {paid} thư thưởng ngày",
        session.open
    );
    if !done {
        owe(shared, session, now);
    }
}

/// Thư thưởng ngày của một phiên cho mọi người đủ trận (điểm tuần lưu ngày của trận cuối, nên chỉ phiên cuối cùng mỗi người
/// đã đánh); khoá thư `arena:daily:<ngày của phiên>` nên gọi lại không gửi hai lần. Trả số thư mới gửi và "trả xong" (không lỗi
/// database lúc đọc điểm hay gửi thư; lỗi thì gọi lại sau là đủ).
///
/// Đọc điểm và chọn người dưới khoá ghi điểm (trận đang lưu dở xong mới đọc; trận lưu sau đó tự thấy đã qua lúc đóng và tự
/// trả: `record`), gửi thư sau khi nhả khoá để trận khác không phải chờ thư.
pub(super) async fn pay_session(shared: &Shared, cat: &Catalog, session: Window) -> (usize, bool) {
    let r = &cat.arena.ranked;
    let (week, day) = (rk::week_of(session.open), session.day());
    let mut done = true;
    let due: Vec<(i64, Bracket)> = {
        let _one = shared.duels.ranked.results.lock().await;
        let mut due = Vec::new();
        for bracket in Bracket::ALL {
            match shared.store.arena_entries(week, bracket).await {
                Ok(entries) => due.extend(
                    entries
                        .iter()
                        .filter(|e| rk::daily_due(r, &e.standing, day))
                        .map(|e| (e.id, bracket)),
                ),
                Err(e) => {
                    tracing::error!("không đọc được điểm Đấu Trường bậc {}: {e:?}", bracket.id());
                    done = false;
                }
            }
        }
        due
    };
    let mut paid = 0;
    for (id, bracket) in due {
        match pay_daily(shared, cat, id, bracket, session).await {
            Ok(true) => paid += 1,
            Ok(false) => {}
            Err(_) => done = false,
        }
    }
    (paid, done)
}

/// Điểm tuần `week` còn có thể đổi: còn phiên của tuần đó đang mở, trận xếp hạng của tuần đó đang đánh hay đã hết mà chưa ghi
/// điểm (`Settling`). Đọc `running` trước `settling`: `finish` thêm vào `settling` trước khi bỏ khỏi `running`, nên trận nào
/// cũng thấy ở ít nhất một chỗ.
fn week_in_flight(shared: &Shared, week: i64) -> bool {
    let running = shared.duels.state().running.values().any(|d| {
        d.ranked
            .is_some_and(|m| rk::week_of(m.session.open) == week)
    });
    let st = shared.duels.ranked.state();
    running
        || st.settling.contains_key(&week)
        || st.session.is_some_and(|s| rk::week_of(s.open) == week)
}

/// Thư thưởng tuần của tuần `week`: mỗi bậc, top `weekly_top` người được xếp hạng (`rk::weekly_winners`), khoá thư
/// `arena:weekly:<tuần>` và dấu `arena_weeks_paid` nên gọi lại (trả bù, thử lại, tuần hết) không gửi hai lần. Dưới khoá
/// `results` (như `pay_session`): tuần còn trận chưa ghi xong điểm (`week_in_flight`) thì chưa trả, không thì đọc điểm.
/// Trả số thư mới gửi và "trả xong" (`false`: thử lại sau).
pub(super) async fn pay_week(shared: &Shared, cat: &Catalog, week: i64) -> (usize, bool) {
    let r = &cat.arena.ranked;
    match shared.store.arena_week_paid(week).await {
        Ok(true) => return (0, true),
        Ok(false) => {}
        Err(e) => {
            tracing::error!("không đọc được tuần {week} đã trả thưởng tuần chưa: {e:?}");
            return (0, false);
        }
    }
    let mut done = true;
    let due: Vec<(rk::Winner, Bracket)> = {
        let _one = shared.duels.ranked.results.lock().await;
        if week_in_flight(shared, week) {
            return (0, false);
        }
        let mut due = Vec::new();
        for bracket in Bracket::ALL {
            match shared.store.arena_entries(week, bracket).await {
                Ok(entries) => due.extend(
                    rk::weekly_winners(r, &entries, week, bracket)
                        .into_iter()
                        .map(|w| (w, bracket)),
                ),
                Err(e) => {
                    tracing::error!(
                        "không đọc được điểm tuần Đấu Trường bậc {}: {e:?}",
                        bracket.id()
                    );
                    done = false;
                }
            }
        }
        due
    };
    let mut paid = 0;
    for (w, bracket) in due {
        let Some(m) = rk::weekly_mail(cat, bracket, week, &w, crate::text::translate()) else {
            continue;
        };
        match shared.store.send_mail(w.id, m, (shared.clock)()).await {
            Ok(Some(m)) => {
                crate::handlers::mail::push(shared, w.id, &m);
                grant_fame(shared, cat, w.id, rk::weekly_fame(r, w.rank)).await;
                paid += 1;
            }
            Ok(None) => {}
            Err(e) => {
                tracing::error!(
                    "không gửi được thư thưởng tuần Đấu Trường cho {}: {e:?}",
                    w.id
                );
                done = false;
            }
        }
    }
    if done {
        // Trả bù sau đó không tính lại hạng trên dòng điểm đã đổi (người đã sang tuần mới).
        if let Err(e) = shared
            .store
            .arena_set_week_paid(week, (shared.clock)())
            .await
        {
            tracing::error!("không ghi được tuần {week} đã trả thưởng tuần: {e:?}");
            done = false;
        }
    }
    (paid, done)
}

/// Người hết trận đã đủ `requeue_secs`: còn online, còn ở Đấu Trường, đủ cấp và vẫn muốn được ghép (kiểm lại lúc vào hàng,
/// sau khi đọc điểm) thì vào lại hàng (ArenaStatus trong hàng). Không còn ở Đấu Trường thì thôi muốn.
async fn requeue_due(shared: &Shared, cat: &Catalog, now: u64) {
    let due: Vec<Rejoin> = {
        let mut st = shared.duels.ranked.state();
        let (due, wait): (Vec<_>, Vec<_>) = st.requeue.iter().partition(|r| r.at <= now);
        st.requeue = wait;
        due
    };
    for r in due {
        let id = r.id;
        let here = shared
            .presence
            .info(id)
            .filter(|p| p.map == cat.arena.map)
            .and_then(|p| rk::bracket(p.level));
        let Some(bracket) = here else {
            shared.duels.ranked.state().drop_wish(id);
            continue;
        };
        let since = r.since.unwrap_or(now);
        let points = match standing(shared, &cat.arena.ranked, id, bracket, now).await {
            Ok(s) => s.points,
            Err(e) => {
                tracing::error!("không đọc được điểm Đấu Trường của {id}, thử lại sau: {e:?}");
                let w = Waiting {
                    id,
                    bracket,
                    points: 0,
                    since,
                };
                shared.duels.ranked.state().retry(&[w], now);
                continue;
            }
        };
        let joined = shared.duels.ranked.state().rejoin(Waiting {
            id,
            bracket,
            points,
            since,
        });
        if joined {
            push_status(shared, id).await;
        }
    }
}

/// Ghép: bỏ người đã rời Đấu Trường hay rời game khỏi hàng, chuyển người vừa lên bậc mới sang hàng của bậc đó (giữ lúc vào hàng,
/// điểm của bậc mới), ghép người đang rảnh (`rk::Queue::pairs`), mở từng trận.
async fn matchmake(shared: &Shared, cat: &Catalog, session: Window, now: u64) {
    let busy: HashSet<i64> = {
        let st = shared.duels.state();
        st.fighting
            .iter()
            .chain(st.watching.keys())
            .chain(st.joining.keys())
            .chain(st.leaving.iter())
            .copied()
            .collect()
    };
    let map = cat.arena.map;
    let (pairs, gone, moved) = {
        let mut st = shared.duels.ranked.state();
        let gone: Vec<i64> = st
            .queue
            .waiting()
            .iter()
            .filter(|w| shared.presence.info(w.id).is_none_or(|p| p.map != map))
            .map(|w| w.id)
            .collect();
        for id in &gone {
            st.drop_wish(*id);
        }
        // Lên cấp sang bậc khác lúc đang chờ: ra khỏi hàng bậc cũ, vào hàng bậc mới sau khi đọc điểm bậc mới (dưới đây).
        let moved: Vec<(Waiting, Bracket)> = st
            .queue
            .waiting()
            .iter()
            .filter_map(|w| {
                let b = shared
                    .presence
                    .info(w.id)
                    .and_then(|p| rk::bracket(p.level))?;
                (b != w.bracket).then_some((*w, b))
            })
            .collect();
        for (w, _) in &moved {
            st.queue.leave(w.id);
        }
        let ready = |w: &Waiting| {
            !busy.contains(&w.id) && shared.presence.info(w.id).is_some_and(|p| !p.battle)
        };
        let pairs = st.queue.pairs(&cat.arena.ranked, now, ready);
        (pairs, gone, moved)
    };
    for id in gone {
        push_status(shared, id).await;
    }
    for (w, bracket) in moved {
        let w = Waiting { bracket, ..w };
        match standing(shared, &cat.arena.ranked, w.id, bracket, now).await {
            Ok(s) => {
                shared.duels.ranked.state().rejoin(Waiting {
                    points: s.points,
                    ..w
                });
                push_status(shared, w.id).await;
            }
            Err(e) => {
                tracing::error!(
                    "không đọc được điểm Đấu Trường bậc {} của {}, thử lại sau: {e:?}",
                    bracket.id(),
                    w.id
                );
                shared.duels.ranked.state().retry(&[w], now);
            }
        }
    }
    for (x, y) in pairs {
        start_match(shared, cat, session, x, y).await;
    }
}

/// Về lại hàng sau khi cặp không mở được trận (hay trận bị huỷ trước khi đánh), giữ lúc vào hàng cũ: chỉ người còn online, còn
/// ở Đấu Trường, vẫn muốn được ghép (`wants`, kiểm dưới cùng khoá) và chưa tự báo danh lại. Người không còn ở Đấu Trường thì thôi
/// muốn được ghép (`drop_wish`).
pub(super) fn back(shared: &Shared, cat: &Catalog, ws: &[Waiting]) {
    let mut st = shared.duels.ranked.state();
    for w in ws {
        let here = shared
            .presence
            .info(w.id)
            .is_some_and(|p| p.map == cat.arena.map);
        if here {
            st.rejoin(*w);
        } else {
            // Không còn ở Đấu Trường (hay rời game): thôi muốn được ghép, như `matchmake` với người rời Đấu Trường.
            st.drop_wish(w.id);
        }
    }
}

/// Trận xếp hạng huỷ trước khi đánh (`arena::cancel`): không điểm, không tính trận; người còn lại (`side`) về hàng như cặp không
/// mở được, giữ lúc vào hàng cũ (`RankedMatch::since`), rồi ArenaStatus [Suy luận, project đặt].
pub(super) async fn cancelled(shared: &Shared, m: RankedMatch, id: i64, side: usize) {
    let cat = shared.cat();
    let w = Waiting {
        id,
        bracket: m.bracket,
        points: m.points[side],
        since: m.since[side],
    };
    if rk::window_at(&cat.arena.ranked, (shared.clock)()).is_some() {
        back(shared, &cat, &[w]);
    }
    push_status(shared, id).await;
}

/// Mở trận xếp hạng của một cặp (chờ lâu hơn là bên 0). Không mở được (rời game, rời hàng hay rời Đấu Trường từ lúc ghép, vừa
/// vào trận khác: `arena::start` kiểm `wants` và bản đồ ngay trước khi mở; vừa lên bậc khác) thì ai còn muốn được ghép về lại
/// hàng, giữ lúc vào hàng (người lên bậc được `matchmake` chuyển hàng ở nhịp sau). Lỗi database: ghi log, cả hai thử lại sau
/// `RETRY_MS` (không ghép lại cặp đó mỗi nhịp). Nhân vật không còn: người đó thôi muốn được ghép, người kia về hàng.
pub(super) async fn start_match(
    shared: &Shared,
    cat: &Catalog,
    session: Window,
    x: Waiting,
    y: Waiting,
) {
    let requeue = |ws: &[Waiting]| back(shared, cat, ws);
    let players = (
        shared.store.player(x.id).await,
        shared.store.player(y.id).await,
    );
    let (pa, pb) = match players {
        (Ok(Some((_, pa))), Ok(Some((_, pb)))) => (pa, pb),
        (Err(e), _) | (_, Err(e)) => {
            tracing::error!(
                "không đọc được nhân vật cho trận xếp hạng {} gặp {}, thử lại sau: {e:?}",
                x.id,
                y.id
            );
            shared.duels.ranked.state().retry(&[x, y], (shared.clock)());
            return;
        }
        (a, b) => {
            for (w, there) in [
                (x, a.is_ok_and(|p| p.is_some())),
                (y, b.is_ok_and(|p| p.is_some())),
            ] {
                if there {
                    requeue(&[w]);
                } else {
                    shared.duels.ranked.state().drop_wish(w.id);
                }
            }
            return;
        }
    };
    let (Some(ia), Some(ib)) = (shared.presence.info(x.id), shared.presence.info(y.id)) else {
        requeue(&[x, y]);
        return;
    };
    let stale = |w: &Waiting, level| rk::bracket(level) != Some(w.bracket);
    if stale(&x, ia.level) || stale(&y, ib.level) {
        requeue(&[x, y]);
        return;
    }
    let m = RankedMatch {
        bracket: x.bracket,
        session,
        points: [x.points, y.points],
        since: [x.since, y.since],
    };
    // Trận xếp hạng luôn hiện ở "Danh sách trận đấu" và được báo khắp nơi; có dùng kỹ năng (DT5: cờ 0 ở mọi trận).
    let flags = Flags {
        watch: true,
        no_skills: false,
    };
    match super::start(shared, None, cat, (&pa, &ia), (&pb, &ib), flags, Some(m)) {
        Ok(()) => {
            tracing::info!(
                "xếp hạng bậc {}: {} ({}) gặp {} ({})",
                m.bracket.id(),
                ia.name,
                x.points,
                ib.name,
                y.points
            );
            push_status(shared, x.id).await;
            push_status(shared, y.id).await;
        }
        Err(Clash::InviterBusy | Clash::InviterGone | Clash::InviteeBusy | Clash::InviteeGone) => {
            requeue(&[x, y]);
        }
    }
}
