//! Tab Mã giới thiệu của Phúc lợi (`docs/rules/referral.md`): xem mã của mình, nhập mã của người khác.

use game_core::referral::ReferralText;

use crate::packets::referral::info_body;
use crate::prelude::*;

/// Referral (c2s): việc 0 hỏi lại, 1 nhập mã; luôn trả ReferralInfo.
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let code = match rd.u8() {
        Some(0) => None,
        Some(1) => match rd.str() {
            Some(c) => Some(c),
            None => return bad_layout(w, "Referral").await,
        },
        _ => return bad_layout(w, "Referral").await,
    };
    if !rd.done() {
        return bad_layout(w, "Referral").await;
    }
    let Some(id) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    if let Some(code) = code {
        match crate::referral::enter(shared, id, &code).await {
            Ok(Ok(name)) => notice_with(w, &ReferralText::Entered { name }).await?,
            Ok(Err(e)) => notice_with(w, &e).await?,
            Err(e) => {
                tracing::error!("[{peer}] lỗi database: {e:?}");
                return fail_with(w, &CommonError::ServerError).await;
            }
        }
    }
    match crate::referral::view(shared, id).await {
        Ok(v) => send(w, s2c::REFERRAL_INFO, &info_body(&v)).await,
        Err(e) => {
            tracing::error!("[{peer}] lỗi database: {e:?}");
            fail_with(w, &CommonError::ServerError).await
        }
    }
}
