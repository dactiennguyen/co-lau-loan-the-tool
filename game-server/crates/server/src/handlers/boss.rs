//! Boss thế giới trên kết nối (`docs/rules/boss.md`); khoá boss không giữ qua `.await`.

use tokio::sync::watch;

use game_core::boss::{BossError, Pool, Snapshot, HISTORY_PAGE};

use crate::packets::boss::{board_body, history_body, hp_body, session_body};
use crate::prelude::*;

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
        c2s::BOSS_BOARD => {
            let Some(spawn) = rd.u32().filter(|_| rd.done()) else {
                return bad_layout(w, "BossBoard").await;
            };
            // 0: boss thế giới đầu tiên (nút Bạch Hổ trên màn chơi, client chưa biết mã spawn).
            let spawn = match spawn {
                0 => shared.bosses.spawns().first().copied().unwrap_or(0),
                s => s,
            };
            board(w, shared, conn, spawn).await?;
        }
        c2s::BOSS_HISTORY => {
            let (Some(spawn), Some(page)) = (rd.u32(), rd.u16()) else {
                return bad_layout(w, "BossHistory").await;
            };
            if !rd.done() {
                return bad_layout(w, "BossHistory").await;
            }
            let spawn = match spawn {
                0 => shared.bosses.spawns().first().copied().unwrap_or(0),
                s => s,
            };
            history(w, shared, peer, spawn, page.max(1)).await?;
        }
        c2s::BOSS_SESSION => {
            let Some(id) = rd.u64().filter(|_| rd.done()) else {
                return bad_layout(w, "BossSession").await;
            };
            let viewer = conn.character_id.unwrap_or(0);
            let r = match shared.store.boss_session(id).await {
                Ok(r) => r,
                Err(e) => {
                    tracing::error!("[{peer}] lỗi database (lịch sử boss): {e:?}");
                    return fail_with(w, &CommonError::ServerError).await;
                }
            };
            let Some(r) = r else {
                return notice_with(w, &BossError::NoSuchSession { id }).await;
            };
            send(
                w,
                s2c::BOSS_SESSION,
                &session_body(r.id, r.ended, &r.board(viewer)),
            )
            .await?;
        }
        other => return unknown_opcode(w, other).await,
    }
    Ok(())
}

pub(crate) struct Link {
    pub spawn: u32,
    pub session: u32,
    rx: watch::Receiver<u32>,
}

pub(crate) fn link(shared: &Shared, spawn: u32, session: u32) -> Option<Link> {
    let rx = shared.bosses.subscribe(spawn)?;
    Some(Link { spawn, session, rx })
}

/// Xong khi phiên của `link` đã hết; không có phiên nào thì chờ mãi.
pub(crate) async fn ended(link: &mut Option<Link>) {
    let Some(l) = link.as_mut() else {
        return std::future::pending().await;
    };
    loop {
        if *l.rx.borrow_and_update() >= l.session {
            return;
        }
        if l.rx.changed().await.is_err() {
            return std::future::pending().await;
        }
    }
}

/// `(tên boss, mã bản đồ, tên bản đồ)` của spawn.
pub fn names(cat: &Catalog, spawn: u32) -> (String, u16, String) {
    let sp = cat.spawn(spawn);
    let boss = sp
        .and_then(|s| cat.mob(s.mob))
        .map_or_else(|| format!("Boss {spawn}"), |m| m.name.clone());
    let map = sp.map_or(0, |s| s.map);
    (boss, map, cat.map_name(map))
}

/// Gọi khi đang giữ khoá của boss (máu đi đúng thứ tự).
pub(crate) fn push_hp(shared: &Shared, pool: &Pool, spawn: u32, s: &Snapshot) {
    shared
        .presence
        .send_to(&pool.recipients(), s2c::BOSS_HP, &hp_body(spawn, s));
}

pub(crate) async fn board<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    spawn: u32,
) -> SessionResult {
    let id = conn.character_id.unwrap_or(0);
    let body = {
        let Some(mut pool) = shared.bosses.get(spawn) else {
            return notice_with(w, &BossError::NoSuchBoss { spawn }).await;
        };
        pool.advance(common::time::now_ms());
        board_body(&pool.board(spawn, id))
    };
    send(w, s2c::BOSS_BOARD, &body).await
}

/// Một trang lịch sử phiên của boss `spawn` (spawn không phải boss thế giới: Notice như BossBoard).
async fn history<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    spawn: u32,
    page: u16,
) -> SessionResult {
    if !shared.bosses.is_boss(spawn) {
        return notice_with(w, &BossError::NoSuchBoss { spawn }).await;
    }
    let offset = (page as usize - 1) * HISTORY_PAGE;
    let p = match shared
        .store
        .boss_sessions(Some(spawn), HISTORY_PAGE, offset)
        .await
    {
        Ok(p) => p,
        Err(e) => {
            tracing::error!("[{peer}] lỗi database (lịch sử boss): {e:?}");
            return fail_with(w, &CommonError::ServerError).await;
        }
    };
    let pages = p.total.div_ceil(HISTORY_PAGE as u64).min(u16::MAX as u64) as u16;
    let total = p.total.min(u32::MAX as u64) as u32;
    send(
        w,
        s2c::BOSS_HISTORY,
        &history_body(spawn, page, pages, total, &p.rows),
    )
    .await
}

/// "21:00" (giờ Việt Nam) của mốc `ms` Unix.
pub(crate) fn clock_vn(ms: u64) -> String {
    let m = (ms / 60_000 + 7 * 60) % (24 * 60);
    format!("{:02}:{:02}", m / 60, m % 60)
}
