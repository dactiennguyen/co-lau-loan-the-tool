//! Khu của bản đồ (`docs/rules/zones.md`): xem số người từng khu, đổi khu trong cùng bản đồ.

use game_core::zones::{self, Room, ZonesError};

use crate::packets::zones::{zone_body, zones_body};
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let Some(pos) = conn.pos else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::ZONE_LIST => {
            if !rd.done() {
                return bad_layout(w, "ZoneList").await;
            }
            let body = zones_body(&shared.presence.zone_counts(pos.map));
            send(w, s2c::ZONES, &body).await
        }
        c2s::ZONE_SWITCH => {
            let Some(zone) = rd.u8().filter(|_| rd.done()) else {
                return bad_layout(w, "ZoneSwitch").await;
            };
            // Chiến trường Tranh Bá: khu do server chia (docs/rules/clan.md#tranh-bá-sứ-quân).
            let cat = shared.cat();
            if cat.clan_camp.fixed(pos.map) || cat.clan_war.is_map(pos.map) {
                return notice_with(w, &ZonesError::Fixed).await;
            }
            // Khu Công thành: ra bằng dòng "Rời Công thành" của NPC châu (câu của game gốc, `sqc`).
            if zones::is_siege_zone(presence::zone(conn)) {
                return notice_with(w, &game_core::clan::ClanError::SiegeNoZoneSwitch).await;
            }
            if zone == presence::zone(conn) {
                return notice_with(w, &ZonesError::Same).await;
            }
            if conn
                .zone_switched
                .is_some_and(|t| t.elapsed() < zones::SWITCH_GAP)
            {
                return notice_with(w, &ZonesError::TooFast).await;
            }
            if rejoin(w, shared, conn, peer, presence::Pick::Zone(zone)).await? {
                conn.zone_switched = Some(std::time::Instant::now());
            }
            Ok(())
        }
        other => unknown_opcode(w, other).await,
    }
}

/// Vào lại bản đồ đang đứng ở khu theo `pick` (đổi khu; vào, ra khu Công thành): PlayerLeave / PlayerEnter cho hai khu,
/// rồi Zone, Mobs, Players, thẻ sứ quân, đồ trên đất của khu mới. Không vào được (khu đầy…) thì Notice, trả `false`.
pub(crate) async fn rejoin<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    pick: presence::Pick,
) -> SessionResult<bool> {
    let Some(pos) = conn.pos else {
        fail_with(w, &CommonError::NotInGame).await?;
        return Ok(false);
    };
    let Some(user) = conn.user.clone() else {
        fail_with(w, &ZonesError::NotLoggedIn).await?;
        return Ok(false);
    };
    let mut c = match shared.store.character(&user).await {
        Ok(Some(c)) => c,
        Ok(None) => {
            fail_with(w, &ZonesError::NoCharacter).await?;
            return Ok(false);
        }
        Err(e) => {
            tracing::error!("[{peer}] lỗi database: {e:?}");
            fail_with(w, &CommonError::ServerError).await?;
            return Ok(false);
        }
    };
    // Vị trí đang đứng là của kết nối (database có thể chưa lưu bước mới nhất).
    (c.map, c.x, c.y) = (pos.map, pos.x, pos.y);
    let others = match presence::join(shared, conn, &c, None, None, pick) {
        Ok(o) => o,
        Err(e) => {
            notice_with(w, &e).await?;
            return Ok(false);
        }
    };
    // Khu thật sự vào (do `show` chọn), không phải khu client xin.
    let room = (pos.map, presence::zone(conn));
    send_zone(w, room).await?;
    super::fight::send_mobs(w, shared, room).await?;
    presence::send_players(w, &others).await?;
    super::clan::arrived(w, shared, c.id, &others).await?;
    super::ground::send_list(w, shared, room).await?;
    Ok(true)
}

pub(crate) async fn send_zone<W: AsyncWrite + Unpin>(w: &mut W, room: Room) -> SessionResult {
    send(w, s2c::ZONE, &zone_body(room)).await
}
