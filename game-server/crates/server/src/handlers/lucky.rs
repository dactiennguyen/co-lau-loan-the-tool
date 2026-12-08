//! Lật hình may mắn (`docs/rules/lucky.md`): trừ vé, bốc lưới, nhận quà và đếm lượt trong ngày trong transaction của
//! nhân vật; trả LuckyResult rồi các gói đổi (CharacterInfo, BagSlots, Durability, Notice).

use game_core::lucky::{self, LuckyError};
use game_core::rng::Rng;

use crate::packets::lucky::{refused_body, result_body};
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let (Some(mode), Some(cell)) = (rd.u8(), rd.u8()) else {
        return bad_layout(w, "LuckyFlip").await;
    };
    if !rd.done() {
        return bad_layout(w, "LuckyFlip").await;
    }
    // Mọi lần bấm đều có LuckyResult để client hết chờ (cả khi từ chối trước khi lật).
    if conn.in_battle() {
        let text = crate::text::tr(&CommonError::InBattle);
        notice(w, &text).await?;
        return send(w, s2c::LUCKY_RESULT, &refused_body(mode, cell, &text)).await;
    }
    // Một số của bộ sinh của kết nối cho mỗi lần bấm; mọi lượt của lần đó bốc từ bộ sinh con này.
    let seed = super::conn_rng(shared, conn).next_u64();
    let now = (shared.clock)();
    let mut done = None;
    let mut refused = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        let mut rng = Rng::new(seed);
        match lucky::flip(cat, p, mode, cell, now, &mut rng, out) {
            Ok(f) => {
                done = Some(f);
                Ok(())
            }
            Err(e) => {
                refused = Some(e.clone());
                Err(e)
            }
        }
    })
    .await?;
    let cat = &shared.cat();
    match (r, done) {
        (Some((p, out)), Some(f)) => {
            super::log_action(shared, conn, f.action(cat));
            send(w, s2c::LUCKY_RESULT, &result_body(cat, &f)).await?;
            send_outcome(w, (shared.clock)(), cat, &p, &out, true).await?;
        }
        _ => {
            let e = refused.unwrap_or_else(|| LuckyError::Failed.into());
            let text = crate::text::tr(&e);
            send(w, s2c::LUCKY_RESULT, &refused_body(mode, cell, &text)).await?;
        }
    }
    Ok(())
}
