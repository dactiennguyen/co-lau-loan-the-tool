//! Đập trứng, mở rương (`docs/rules/open.md`): bảng phí, đập một món ở một ô.

use game_core::open;
use game_core::rng::Rng;

use crate::packets::open::{fees_body, result_body};
use crate::prelude::*;

/// Hai số cho `open::open`; có seed (test) thì `Rng::new(seed ^ mã kết nối)` như Pháp sư.
fn dice(shared: &Shared, conn: &mut Conn) -> (u64, u64) {
    let (seed, id) = (shared.seed, conn.id);
    let rng = conn.rng.get_or_insert_with(|| match seed {
        Some(s) => Rng::new(s ^ id),
        None => Rng::from_os(),
    });
    (rng.next_u64(), rng.next_u64())
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    if opcode == c2s::OPEN_FEES {
        if !rd.done() {
            return fail(w, "Gói OpenFees sai bố cục").await;
        }
        return send(w, s2c::OPEN_FEES, &fees_body(&shared.catalog)).await;
    }
    let Some(slot) = rd.u8().filter(|_| rd.done()) else {
        return fail(w, "Gói OpenItem sai bố cục").await;
    };
    let dice = dice(shared, conn);
    let mut done = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        done = Some(open::open(cat, p, slot, dice, out)?);
        Ok(())
    })
    .await?;
    if let (Some((p, out)), Some(d)) = (r, done) {
        send(w, s2c::OPEN_RESULT, &result_body(&d)).await?;
        send_outcome(w, &shared.catalog, &p, &out, true).await?;
    }
    Ok(())
}
