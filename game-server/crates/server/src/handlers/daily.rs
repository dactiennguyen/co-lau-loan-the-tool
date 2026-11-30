//! Nhiệm vụ hằng ngày: menu, nhận, trả, hủy (`docs/rules/daily.md`).

use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::DAILY_MENU => {
            let Some(npc) = rd.u32().filter(|_| rd.done()) else {
                return fail(w, "Gói DailyMenu sai bố cục").await;
            };
            let today = (shared.today)();
            let mut menu = None;
            act(w, shared, conn, peer, |cat, p, _| {
                menu = Some(daily::menu(cat, p, npc, today)?);
                Ok(())
            })
            .await?;
            if let Some(m) = menu {
                let body = crate::packets::daily::menu_body(&shared.catalog, &m);
                send(w, s2c::DAILY_MENU, &body).await?;
            }
        }
        c2s::DAILY_ACTION => {
            let (Some(npc), Some(action)) = (rd.u32(), rd.u8()) else {
                return fail(w, "Gói DailyAction sai bố cục").await;
            };
            if !rd.done() {
                return fail(w, "Gói DailyAction sai bố cục").await;
            }
            let today = (shared.today)();
            plain(w, shared, conn, peer, |cat, p, out| {
                daily::act(cat, p, npc, action, today, out)
            })
            .await?;
        }
        other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
    }
    Ok(())
}
