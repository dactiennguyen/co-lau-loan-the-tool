//! Chỉ số một món đang mặc hay trong túi (`docs/rules/items.md#chỉ-số-riêng-từng-món`). Chỉ đọc, dùng được trong trận.

use game_core::gear;

use crate::packets::gear::{bonus_body, detail_body};
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    let (Some(place), Some(slot)) = (rd.u8(), rd.u8()) else {
        return fail(w, "Gói ItemDetail sai bố cục").await;
    };
    if !rd.done() || place > gear::BAG {
        return fail(w, "Gói ItemDetail sai bố cục").await;
    }
    let mut found = None;
    act(w, shared, conn, peer, |cat, p, _| {
        let d = gear::detail(cat, p, place, slot)?;
        let b = gear::bonus(cat, p, &d);
        found = Some((d, b));
        Ok(())
    })
    .await?;
    if let Some((d, b)) = found {
        send(w, s2c::ITEM_DETAIL, &detail_body(&shared.cat(), &d)).await?;
        send(w, s2c::GEAR_BONUS, &bonus_body(&b)).await?;
    }
    Ok(())
}
