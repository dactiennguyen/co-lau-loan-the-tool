//! Đập trứng, mở rương (`docs/rules/open.md`): bảng phí, đập một món ở một ô.

use game_core::open;

use crate::packets::open::{fees_body, result_body};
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
    let Some(slot) = rd.u8().filter(|_| rd.done()) else {
        return bad_layout(w, "OpenItem").await;
    };
    open_slot(w, shared, conn, peer, slot).await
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
        send_outcome(w, &shared.cat(), &p, &out, true).await?;
    }
    Ok(())
}
