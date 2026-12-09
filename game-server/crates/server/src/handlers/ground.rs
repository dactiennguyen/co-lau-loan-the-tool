//! Đồ rơi trên kết nối; người khác cùng bản đồ nhận qua kênh của `presence` (`docs/rules/drops.md`).

use game_core::ground::{self, Drop, GroundError, GroundItem, EXPIRED, PER_PACKET, PICKED};

use crate::packets::ground::{items_body, remove_body};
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
        c2s::PICK_UP => {
            let Some(id) = rd.u64().filter(|_| rd.done()) else {
                return bad_layout(w, "PickUp").await;
            };
            pick_up(w, shared, conn, peer, id).await?;
        }
        other => return unknown_opcode(w, other).await,
    }
    Ok(())
}

/// Không có món thì không gửi; phần quá `PER_PACKET` bằng GroundAdd.
pub(crate) async fn send_list<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    room: game_core::zones::Room,
) -> SessionResult {
    let items = shared.ground.list(room);
    let cat = &shared.cat();
    for (i, chunk) in items.chunks(PER_PACKET).enumerate() {
        let op = if i == 0 {
            s2c::GROUND_LIST
        } else {
            s2c::GROUND_ADD
        };
        send(w, op, &items_body(cat, &shared.ground, room.0, chunk)).await?;
    }
    Ok(())
}

pub(crate) async fn dropped<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    drops: &[Drop],
) -> SessionResult {
    let (Some(id), Some(pos)) = (conn.character_id, conn.pos) else {
        return Ok(());
    };
    if drops.is_empty() {
        return Ok(());
    }
    let cat = &shared.cat();
    let max_x = cat
        .map(pos.map)
        .map_or(u16::MAX, |m| m.width.saturating_sub(1));
    let room = (pos.map, presence::zone(conn));
    let placed = shared.ground.place(room, id, (pos.x, pos.y), max_x, drops);
    let mut bodies = Vec::new();
    for &(gone, reason) in &placed.removed {
        bodies.push((s2c::GROUND_REMOVE, remove_body(pos.map, gone, reason)));
    }
    for chunk in placed.added.chunks(PER_PACKET) {
        let body = items_body(cat, &shared.ground, pos.map, chunk);
        bodies.push((s2c::GROUND_ADD, body));
    }
    for (op, body) in &bodies {
        shared.presence.send_in_room_except(room, id, *op, body);
    }
    for (op, body) in &bodies {
        send(w, *op, body).await?;
    }
    Ok(())
}

async fn picked<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    who: i64,
    room: game_core::zones::Room,
    it: &GroundItem,
    reason: u8,
) -> SessionResult {
    let body = remove_body(room.0, it.id, reason);
    shared
        .presence
        .send_in_room_except(room, who, s2c::GROUND_REMOVE, &body);
    send(w, s2c::GROUND_REMOVE, &body).await
}

/// Món ra khỏi đất dưới khoá trước khi cộng: hai người cùng nhặt thì chỉ một người được.
pub(crate) async fn pick_up<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    id: u64,
) -> SessionResult {
    let (Some(who), Some(pos)) = (conn.character_id, conn.pos) else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let map = (pos.map, presence::zone(conn));
    let it = match shared.ground.take(map, id, who) {
        Ok(it) => it,
        // Món không còn ở khu này mà client vẫn vẽ (lỡ gói, danh sách cũ): bảo riêng người nhặt bỏ đi, kẻo hòm nằm mãi.
        Err(e @ GroundError::Gone) => {
            send(w, s2c::GROUND_REMOVE, &remove_body(map.0, id, EXPIRED)).await?;
            return notice_with(w, &e).await;
        }
        Err(e) => return notice_with(w, &e).await,
    };
    // Lương thảo của sứ quân: +% Xu khóa nhặt trên bản đồ (docs/rules/clan.md#binh-pháp); món về đất vẫn là số cũ,
    // nhiệm vụ ngày "nhặt Xu khóa" chỉ tính số gốc.
    let mut extra = 0;
    if game_core::wallet::Currency::of_item(it.item_id) == Some(game_core::wallet::Currency::XuKhoa)
    {
        let bonus = super::clan::bonus(shared, who, game_core::clan::TacticEffect::MapXuKhoa);
        // Giữ châu: +% Xu khóa nhặt được (docs/rules/clan.md#12-châu), cộng với Lương thảo.
        let bonus = bonus.saturating_add(super::clan::siege::perks(shared, who).xu_khoa_percent);
        extra = game_core::clan::camp::ration_extra(it.qty, bonus);
    }
    let done = act(w, shared, conn, peer, |cat, p, out| {
        ground::grant_with(cat, p, &it, extra, out)
    })
    .await;
    match done {
        Ok(Some((p, out))) => {
            picked(w, shared, who, map, &it, PICKED).await?;
            send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await
        }
        // Từ chối (đã báo): món về chỗ cũ; vừa hết hạn thì báo mất.
        Ok(None) => {
            if !shared.ground.put_back(map, it) {
                picked(w, shared, who, map, &it, EXPIRED).await?;
            }
            Ok(())
        }
        // Lỗi database: commit có thể đã xong mà vẫn báo lỗi, nên không trả món về đất, kẻo thành hai món.
        Err(e) => {
            picked(w, shared, who, map, &it, PICKED).await.ok();
            Err(e)
        }
    }
}
