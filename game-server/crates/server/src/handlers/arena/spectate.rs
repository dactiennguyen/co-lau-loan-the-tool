//! Xem trận khiêu chiến của người khác (docs/rules/arena.md#xem-trận): cửa sổ "Trận đang diễn ra" (WatchList, WatchMatch),
//! bắt đầu xem (WatchStart), thôi xem (WatchLeave).
//!
//! Người xem là một mục của `Live::watchers` (dưới khoá của trận) và của `State::watching` (dưới khoá `Duels::state`). Vào xem:
//! ghi `watching` dưới khoá `state` (kiểm người xem không đánh, không xem trận khác), rồi khoá `live`: trận đã hết thì bỏ dấu
//! và báo "Trận đấu đã kết thúc"; còn thì thêm vào `watchers` và gửi WatchStart ngay dưới khoá đó, nên mọi gói trận sau đều
//! tới sau ảnh chụp và không gói nào lọt giữa. `finish` lấy hết `watchers` lúc đặt `over` rồi bỏ dấu `watching`.

use tokio::sync::watch;

use game_core::arena::{self, Viewer};

use super::{Duel, Live};
use crate::packets::arena::{
    watch_list_body, watch_remove_body, watch_start_body, watch_upsert_body, MatchRow,
};
use crate::prelude::*;

/// Trận người này đang xem (`Conn::watch`).
pub(crate) struct Viewing {
    duel: Arc<Duel>,
    rx: watch::Receiver<bool>,
}

/// Lệnh của WatchList: làm mới, đóng cửa sổ.
const REFRESH: u8 = 0;
const CLOSE: u8 = 1;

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
        c2s::WATCH_LIST => {
            let Some(cmd) = rd.u8().filter(|c| *c <= CLOSE && rd.done()) else {
                return bad_layout(w, "WatchList").await;
            };
            let Some(me) = conn.character_id else {
                return fail_with(w, &CommonError::NotInGame).await;
            };
            if cmd == REFRESH {
                // Làm mới (và đăng ký nhận WatchMatch) chỉ khi đứng ở Đấu Trường, như dòng "Danh sách trận đấu".
                if conn.pos.map_or(0, |p| p.map) != shared.cat().arena.map {
                    return notice_with(w, &arena::ArenaError::WatchNotHere).await;
                }
                return send_list(w, shared, me, false).await;
            }
            shared.duels.state().listeners.remove(&me);
            Ok(())
        }
        c2s::WATCH_START => {
            let Some(id) = rd.u64().filter(|_| rd.done()) else {
                return bad_layout(w, "WatchStart").await;
            };
            start(w, shared, conn, peer, id).await
        }
        c2s::WATCH_LEAVE => {
            if !rd.done() {
                return bad_layout(w, "WatchLeave").await;
            }
            leave(shared, conn);
            Ok(())
        }
        other => unknown_opcode(w, other).await,
    }
}

/// Dòng "Danh sách trận đấu" của Lôi Đài Quan: mở cửa sổ, nhận WatchMatch tới khi đóng (WatchList 1) hay rời game.
pub(crate) async fn open_list<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
) -> SessionResult {
    let Some(me) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    send_list(w, shared, me, true).await
}

async fn send_list<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    open: bool,
) -> SessionResult {
    let duels: Vec<Arc<Duel>> = {
        let mut st = shared.duels.state();
        st.listeners.insert(me);
        st.running
            .values()
            .filter(|d| d.flags.watch)
            .cloned()
            .collect()
    };
    let mut rows: Vec<MatchRow> = duels
        .iter()
        .filter_map(|d| {
            let live = d.live();
            (!live.over).then(|| row(d, &live))
        })
        .collect();
    rows.sort_by_key(|r| r.id);
    send(w, s2c::WATCH_LIST, &watch_list_body(open, &rows)).await
}

fn row(d: &Duel, live: &Live) -> MatchRow {
    let [a, b] = &d.seats;
    MatchRow {
        id: d.id,
        a_id: a.id,
        a_name: a.name.clone(),
        a_level: a.level,
        b_id: b.id,
        b_name: b.name.clone(),
        b_level: b.level,
        secs: live.started.elapsed().as_secs().min(u32::MAX as u64) as u32,
        viewers: live.watchers.len().min(u16::MAX as usize) as u16,
        no_skills: d.flags.no_skills,
        ranked: d.ranked.is_some(),
        bracket: d.ranked.map_or(0, |r| r.bracket.id()),
    }
}

/// Người đang mở cửa sổ và còn đứng ở Đấu Trường (đọc dưới khoá `state` rồi nhả); người đã rời Đấu Trường thôi nhận.
fn listeners_here(shared: &Shared) -> Vec<i64> {
    let map = shared.cat().arena.map;
    let ids: Vec<i64> = shared.duels.state().listeners.iter().copied().collect();
    let (here, gone): (Vec<i64>, Vec<i64>) = ids
        .into_iter()
        .partition(|id| shared.presence.info(*id).is_some_and(|p| p.map == map));
    if !gone.is_empty() {
        let mut st = shared.duels.state();
        for id in &gone {
            st.listeners.remove(id);
        }
    }
    here
}

/// Trận cho xem vừa mở hay vừa đổi số người xem. Dựng và gửi WatchMatch ngay dưới khoá `live` (thứ tự `live` → presence):
/// `finish` đặt `over` dưới cùng khoá rồi mới gửi WatchMatch bỏ, nên một dòng cũ không thể tới sau dòng bỏ và số người xem
/// tới đúng thứ tự.
pub(super) fn listed(shared: &Shared, duel: &Duel) {
    let here = listeners_here(shared);
    if here.is_empty() {
        return;
    }
    let live = duel.live();
    if live.over {
        return;
    }
    shared.presence.send_to(
        &here,
        s2c::WATCH_MATCH,
        &watch_upsert_body(&row(duel, &live)),
    );
}

/// Trận cho xem vừa hết.
pub(super) fn unlisted(shared: &Shared, id: u64) {
    let here = listeners_here(shared);
    shared
        .presence
        .send_to(&here, s2c::WATCH_MATCH, &watch_remove_body(id));
}

/// WatchStart: kiểm (`arena::watch_check`), ghi dấu đang xem, rồi gửi ảnh chụp trận lúc này nhìn từ phía người mời.
async fn start<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    id: u64,
) -> SessionResult {
    let Some(me) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let cat = shared.cat();
    let map = conn.pos.map_or(0, |p| p.map);
    let in_battle = conn.in_battle();
    let checked = {
        let mut st = shared.duels.state();
        let busy = in_battle
            || st.fighting.contains(&me)
            || st.joining.contains_key(&me)
            || st.watching.contains_key(&me)
            || st.leaving.contains(&me);
        let duel = st.running.get(&id).cloned();
        let r = arena::watch_check(
            &cat.arena,
            Viewer { map, busy },
            duel.as_ref().map(|d| d.flags),
        );
        match (r, duel) {
            (Ok(()), Some(d)) => {
                st.watching.insert(me, id);
                Ok(d)
            }
            (Err(e), _) => Err(e),
            (Ok(()), None) => Err(arena::ArenaError::MatchGone.into()),
        }
    };
    let duel = match checked {
        Ok(d) => d,
        Err(e) => return notice_with(w, &e).await,
    };
    let seats = (
        shared.presence.info(duel.seats[0].id),
        shared.presence.info(duel.seats[1].id),
    );
    let joined = {
        let mut live = duel.live();
        match seats {
            (Some(a), Some(b)) if !live.over => {
                live.watchers.push(me);
                let now = Instant::now();
                let turn_left = live.deadline.map_or(0, |t| {
                    t.saturating_duration_since(now)
                        .as_millis()
                        .div_ceil(1000)
                        .min(u8::MAX as u128) as u8
                });
                let body = watch_start_body(
                    duel.id,
                    &a,
                    &b,
                    duel.flags.no_skills,
                    live.started.elapsed().as_secs().min(u32::MAX as u64) as u32,
                    turn_left,
                    &live.battle,
                    live.turn_secs,
                );
                shared.presence.send_to(&[me], s2c::WATCH_START, &body);
                Some(duel.done.subscribe())
            }
            _ => None,
        }
    };
    let Some(rx) = joined else {
        unmark(shared, me, duel.id);
        return notice_with(w, &arena::ArenaError::MatchGone).await;
    };
    // Đã vào xem thì không đồng ý được lời mời nào: bỏ lời mời của mình như khi vào trận (chỉ khi vào được, để trận vừa hết
    // không làm mất lời mời).
    shared.duels.state().invites.drop_all(me);
    conn.watch = Some(Viewing {
        duel: duel.clone(),
        rx,
    });
    presence::update(shared, conn, None, None, None);
    listed(shared, &duel);
    tracing::info!(
        "[{peer}] xem trận {}: {} gặp {}",
        duel.id,
        duel.seats[0].name,
        duel.seats[1].name
    );
    Ok(())
}

/// WatchLeave (hay Flee lúc đang xem): thôi xem, không trả gì (client đã rời màn trận, như `c2s/49 (tên, 0)` của game gốc).
pub(crate) fn leave(shared: &Shared, conn: &mut Conn) {
    let (Some(me), Some(v)) = (conn.character_id, conn.watch.take()) else {
        return;
    };
    stop(shared, me, &v);
    presence::update(shared, conn, None, None, None);
}

/// Bỏ người xem khỏi trận (thôi xem, rời game); trận còn đánh thì báo danh sách số người xem mới.
pub(super) fn stop(shared: &Shared, me: i64, v: &Viewing) {
    let was = {
        let mut live = v.duel.live();
        let before = live.watchers.len();
        live.watchers.retain(|id| *id != me);
        !live.over && live.watchers.len() != before
    };
    unmark(shared, me, v.duel.id);
    if was {
        listed(shared, &v.duel);
    }
}

fn unmark(shared: &Shared, me: i64, id: u64) {
    let mut st = shared.duels.state();
    if st.watching.get(&me) == Some(&id) {
        st.watching.remove(&me);
    }
}

/// Xong khi trận đang xem đã hết (`finish` đã gửi BattleEnd và bỏ dấu); không xem thì chờ mãi.
pub(crate) async fn viewer_ended(v: &mut Option<Viewing>) {
    let Some(v) = v.as_mut() else {
        return std::future::pending().await;
    };
    loop {
        if *v.rx.borrow_and_update() {
            return;
        }
        if v.rx.changed().await.is_err() {
            return std::future::pending().await;
        }
    }
}
