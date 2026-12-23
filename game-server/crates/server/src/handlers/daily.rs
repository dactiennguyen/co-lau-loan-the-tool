//! Nhiệm vụ hằng ngày: menu, nhận, trả, hủy (`docs/rules/daily.md`).

use game_core::action::Outcome;
use game_core::common::Date;
use game_core::data::Catalog;

use crate::prelude::*;

/// `daily::act`, trả xong nhiệm vụ thì thêm quà của sự kiện đang mở (Hoa Tuyết, docs/rules/snow.md#hoa-tuyết).
pub(crate) fn act_with_events(
    cat: &Catalog,
    p: &mut Player,
    npc: u32,
    action: u8,
    today: Date,
    now: u64,
    out: &mut Outcome,
) -> Result<(), GameError> {
    daily::act(cat, p, npc, action, today, out)?;
    if action == daily::COMPLETE {
        game_core::snow::quest_rewarded(cat, p, now, crate::text::translate(), out);
    }
    Ok(())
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
    match opcode {
        c2s::DAILY_MENU => {
            let Some(npc) = rd.u32().filter(|_| rd.done()) else {
                return bad_layout(w, "DailyMenu").await;
            };
            let today = (shared.today)();
            let mut menu = None;
            act(w, shared, conn, peer, |cat, p, _| {
                menu = Some(daily::menu(cat, p, npc, today)?);
                Ok(())
            })
            .await?;
            if let Some(m) = menu {
                let body = crate::packets::daily::menu_body(&shared.cat(), &m);
                send(w, s2c::DAILY_MENU, &body).await?;
            }
        }
        c2s::DAILY_ACTION => {
            let (Some(npc), Some(action)) = (rd.u32(), rd.u8()) else {
                return bad_layout(w, "DailyAction").await;
            };
            if !rd.done() {
                return bad_layout(w, "DailyAction").await;
            }
            let (today, now) = ((shared.today)(), (shared.clock)());
            plain(w, shared, conn, peer, |cat, p, out| {
                act_with_events(cat, p, npc, action, today, now, out)
            })
            .await?;
        }
        other => return unknown_opcode(w, other).await,
    }
    Ok(())
}
