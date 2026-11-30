//! Boss thế giới trên kết nối (`docs/rules/boss.md`); khoá boss không giữ qua `.await`.

use tokio::sync::watch;

use game_core::boss::{Pool, Snapshot};

use crate::packets::boss::{board_body, hp_body};
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    _peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::BOSS_BOARD => {
            let Some(spawn) = rd.u32().filter(|_| rd.done()) else {
                return fail(w, "Gói BossBoard sai bố cục").await;
            };
            board(w, shared, conn, spawn).await?;
        }
        other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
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
pub(crate) fn names(cat: &Catalog, spawn: u32) -> (String, u16, String) {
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
) -> Result<(), String> {
    let id = conn.character_id.unwrap_or(0);
    let body = {
        let Some(mut pool) = shared.bosses.get(spawn) else {
            return notice(w, &format!("Không có boss thế giới {spawn}")).await;
        };
        pool.advance(inventory::now_ms());
        board_body(&pool.board(spawn, id))
    };
    send(w, s2c::BOSS_BOARD, &body).await
}

/// "21:00" (giờ Việt Nam) của mốc `ms` Unix.
pub(crate) fn clock_vn(ms: u64) -> String {
    let m = (ms / 60_000 + 7 * 60) % (24 * 60);
    format!("{:02}:{:02}", m / 60, m % 60)
}
