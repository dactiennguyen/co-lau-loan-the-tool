//! Chế tạo ở Pháp sư (`docs/rules/craft.md`): bảng công thức, chế một hay nhiều lần.

use game_core::craft;

use crate::packets::craft::{list_body, result_body};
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
    if opcode == c2s::CRAFT_LIST {
        if !rd.done() {
            return bad_layout(w, "CraftList").await;
        }
        let mut ok = false;
        act(w, shared, conn, peer, |cat, p, _| {
            craft::list(cat, p)?;
            ok = true;
            Ok(())
        })
        .await?;
        if ok {
            let cat = &shared.cat();
            send(w, s2c::CRAFT_LIST, &list_body(cat, &cat.crafts)).await?;
        }
        return Ok(());
    }
    let (Some(id), Some(times)) = (rd.u16(), rd.u16()) else {
        return bad_layout(w, "Craft").await;
    };
    if !rd.done() {
        return bad_layout(w, "Craft").await;
    }
    // Chỉ lấy số ngẫu nhiên khi công thức cần (tỉ lệ dưới 100%, trang bị ngẫu nhiên), như cửa hàng.
    let seed = if craft::def(&shared.cat(), id).is_some_and(craft::random) {
        super::conn_rng(shared, conn).next_u64()
    } else {
        0
    };
    let mut done = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        done = Some(craft::craft(cat, p, id, times, seed, out)?);
        Ok(())
    })
    .await?;
    if let (Some((p, out)), Some(d)) = (r, done) {
        super::log_action(shared, conn, d.log.clone());
        send(w, s2c::CRAFT_RESULT, &result_body(&d)).await?;
        send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
    }
    Ok(())
}
