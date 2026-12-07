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
            if shared.cat().clan_camp.fixed(pos.map) {
                return notice_with(w, &ZonesError::Fixed).await;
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
            let Some(user) = conn.user.clone() else {
                return fail_with(w, &ZonesError::NotLoggedIn).await;
            };
            let mut c = match shared.store.character(&user).await {
                Ok(Some(c)) => c,
                Ok(None) => return fail_with(w, &ZonesError::NoCharacter).await,
                Err(e) => {
                    tracing::error!("[{peer}] lỗi database: {e:?}");
                    return fail_with(w, &CommonError::ServerError).await;
                }
            };
            // Vị trí đang đứng là của kết nối (database có thể chưa lưu bước mới nhất).
            (c.map, c.x, c.y) = (pos.map, pos.x, pos.y);
            let others = match presence::join(shared, conn, &c, None, presence::Pick::Zone(zone)) {
                Ok(o) => o,
                Err(e) => return notice_with(w, &e).await,
            };
            conn.zone_switched = Some(std::time::Instant::now());
            // Khu thật sự vào (do `show` chọn), không phải khu client xin.
            let room = (pos.map, presence::zone(conn));
            send_zone(w, room).await?;
            super::fight::send_mobs(w, shared, room).await?;
            presence::send_players(w, &others).await?;
            super::clan::arrived(w, shared, c.id, &others).await?;
            super::ground::send_list(w, shared, room).await
        }
        other => unknown_opcode(w, other).await,
    }
}

pub(crate) async fn send_zone<W: AsyncWrite + Unpin>(w: &mut W, room: Room) -> SessionResult {
    send(w, s2c::ZONE, &zone_body(room)).await
}
