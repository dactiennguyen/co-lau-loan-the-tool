//! Đập trứng, mở rương (`docs/rules/open.md`): bảng phí, đập một món ở một ô, mở nhiều món một lần.

use game_core::open;

use crate::packets::open::{batch_body, fees_body, result_body};
use crate::prelude::*;

/// Ba số cho `open::open`.
fn dice(shared: &Shared, conn: &mut Conn) -> open::Dice {
    let rng = super::conn_rng(shared, conn);
    (rng.next_u64(), rng.next_u64(), rng.next_u64())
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
    if opcode == c2s::OPEN_FEES {
        if !rd.done() {
            return bad_layout(w, "OpenFees").await;
        }
        return send(w, s2c::OPEN_FEES, &fees_body(&shared.cat())).await;
    }
    let Some(slot) = rd.u8() else {
        return bad_layout(w, "OpenItem").await;
    };
    if rd.done() {
        return open_slot(w, shared, conn, peer, slot).await;
    }
    // Client mới thêm `u16 số món`; client cũ chỉ gửi ô và nhận OpenResult như trước.
    match rd.u16().filter(|&n| n > 0 && rd.done()) {
        Some(count) => open_batch(w, shared, conn, peer, slot, count).await,
        None => bad_layout(w, "OpenItem").await,
    }
}

/// Mở tới `count` món cùng loại với món ở ô `slot` (cắt theo `open::MAX_BATCH`).
async fn open_batch<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    slot: u8,
    count: u16,
) -> SessionResult {
    let dice: Vec<open::Dice> = (0..count.min(open::MAX_BATCH))
        .map(|_| dice(shared, conn))
        .collect();
    let mut done = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        done = Some(open::open_many(cat, p, slot, &dice, out)?);
        Ok(())
    })
    .await?;
    if let (Some((p, out)), Some(b)) = (r, done) {
        super::log_action(shared, conn, b.action());
        send(w, s2c::OPEN_BATCH, &batch_body(&b)).await?;
        send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
    }
    Ok(())
}

/// Đập món ở ô `slot` (OpenItem; UseItem đi đường riêng ở `handlers/items.rs`).
async fn open_slot<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    slot: u8,
) -> SessionResult {
    let dice = dice(shared, conn);
    let mut done = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        done = Some(open::open(cat, p, slot, dice, out)?);
        Ok(())
    })
    .await?;
    if let (Some((p, out)), Some(d)) = (r, done) {
        super::log_action(shared, conn, d.action());
        send(w, s2c::OPEN_RESULT, &result_body(&d)).await?;
        send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
    }
    Ok(())
}
