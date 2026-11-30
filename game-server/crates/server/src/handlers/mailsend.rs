//! Gửi thư cho người chơi khác và Thư đã gửi (`docs/rules/mail.md#gửi-thư`). Gửi bị chặn trong trận ở router.

use game_core::mail::send::{self, Attach, Draft};

use super::mail::{db, push, refresh};
use crate::packets::mailsend::{result_body, sent_list_body};
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let me = conn.character_id.unwrap_or(0);
    match opcode {
        c2s::MAIL_SENT_LIST => {
            if !payload.is_empty() {
                return fail(w, "Gói Thư đã gửi sai bố cục").await;
            }
            let list = shared.store.sent_mails(me, send::SENT_LIST_MAX).await;
            let list = db(w, peer, list).await?;
            send(
                w,
                s2c::MAIL_SENT_LIST,
                &sent_list_body(&shared.catalog, &list),
            )
            .await
        }
        c2s::MAIL_SEND => {
            let Some(draft) = read(payload) else {
                return fail(w, "Gói gửi thư sai bố cục").await;
            };
            let draft = match draft.checked() {
                Ok(d) => d,
                Err(e) => return result(w, false, &e).await,
            };
            let cat = shared.catalog.clone();
            let now = inventory::now_ms();
            let r = shared.store.send_player_mail(&cat, me, draft, now).await;
            let p = match db(w, peer, r).await? {
                Ok(p) => p,
                Err(e) => return result(w, false, &e).await,
            };
            // Như game gốc: tiền và túi trước, rồi kết quả; người nhận đang online có thư ngay.
            refresh(w, shared, conn, peer, &p.bag_before, &p.bag, None).await?;
            result(w, true, &send::sent_text(&p.to_name)).await?;
            push(shared, p.to, &p.mail);
            Ok(())
        }
        other => fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
    }
}

fn read(payload: &[u8]) -> Option<Draft> {
    let mut rd = Reader::new(payload);
    let (to, title, body) = (rd.str()?, rd.str()?, rd.str()?);
    let items = (0..rd.u8()?)
        .map(|_| {
            Some(Attach {
                slot: rd.u8()?,
                qty: rd.u16()?,
            })
        })
        .collect::<Option<Vec<_>>>()?;
    rd.done().then_some(Draft {
        to,
        title,
        body,
        items,
    })
}

/// MailSendResult; không gửi được thì thêm Notice cùng lời (như Mã quà tặng).
async fn result<W: AsyncWrite + Unpin>(w: &mut W, sent: bool, text: &str) -> Result<(), String> {
    send(w, s2c::MAIL_SEND_RESULT, &result_body(sent, text)).await?;
    if !sent {
        notice(w, text).await?;
    }
    Ok(())
}
