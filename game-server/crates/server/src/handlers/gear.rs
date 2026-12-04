//! Chỉ số một món đang mặc hay trong túi (`docs/rules/items.md#chỉ-số-riêng-từng-món`). Chỉ đọc, dùng được trong trận.

use game_core::gear;

use crate::packets::character::{bag_body, durability_body, equipment_body, info_body};
use crate::packets::gear::{bonus_body, detail_body};
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let (Some(place), Some(slot)) = (rd.u8(), rd.u8()) else {
        return bad_layout(w, "ItemDetail").await;
    };
    if !rd.done() || place > gear::BAG {
        return bad_layout(w, "ItemDetail").await;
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

/// Bản `[gear]` đổi lúc chạy (khoá `gear`, `presence::Event::Refresh`): đọc lại nhân vật trong vòng của phiên (không lẫn
/// với gói đang xử lý), gửi CharacterInfo, Equipment, Bag, Durability tính theo bản mới. Chưa vào game thì bỏ qua.
pub(crate) async fn refresh<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    if conn.character_id.is_none() || conn.pos.is_none() {
        return Ok(());
    }
    // Đang trong trận (quái hay khiêu chiến): trận giữ chỉ số lúc vào trận, gửi CharacterInfo giữa trận dễ làm client vẽ
    // sai máu. Trận xong vòng phiên (`router`) gọi lại.
    if conn.in_battle() {
        conn.gear_stale = true;
        return Ok(());
    }
    conn.gear_stale = false;
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    let cat = shared.cat();
    send(w, s2c::CHARACTER_INFO, &info_body(&cat, &p)).await?;
    send(w, s2c::EQUIPMENT, &equipment_body(&cat, &p)).await?;
    let cap = game_core::items::capacity(&p.character);
    send(w, s2c::BAG, &bag_body(&cat, cap, &p.bag)).await?;
    send(w, s2c::DURABILITY, &durability_body(&cat, &p)).await
}
