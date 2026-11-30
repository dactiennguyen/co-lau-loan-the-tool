//! Chat của người chơi (`docs/rules/chat.md`).

use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    _peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::CHAT => {
            let (Some(channel), Some(text)) = (rd.u8(), rd.str()) else {
                return fail(w, "Gói Chat sai bố cục").await;
            };
            if !rd.done() {
                return fail(w, "Gói Chat sai bố cục").await;
            }
            presence::chat(w, shared, conn, channel, &text).await?;
        }
        other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
    }
    Ok(())
}
