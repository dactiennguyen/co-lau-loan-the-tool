//! Mã quà tặng (`docs/rules/giftcode.md`): như `c2s/1223` của game gốc, quà vào hòm thư.

use game_core::giftcode::{self as gc, Outcome};

use crate::packets::giftcode::result_body;
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    let Some(raw) = rd.str().filter(|_| rd.done()) else {
        return fail(w, "Gói GiftCode sai bố cục").await;
    };
    let (Some(id), Some(level)) = (conn.character_id, conn.session.as_ref().map(|s| s.level()))
    else {
        return fail(w, "Chưa vào game").await;
    };
    let code = gc::normalize(&raw);
    if code.is_empty() {
        return result(w, Err(gc::EMPTY)).await;
    }
    let now = Instant::now();
    if let Err(e) = conn.gift.check(now) {
        return result(w, Err(e)).await;
    }
    let cat = shared.catalog.clone();
    let Some(g) = gc::find(&cat, &code).filter(|_| code.chars().count() <= gc::CODE_MAX) else {
        conn.gift.record(Outcome::Unknown, now);
        return result(w, Err(gc::UNKNOWN)).await;
    };
    conn.gift.record(Outcome::Known, now);
    let mail = match gc::redeem(&cat, g, level, (shared.today)()) {
        Ok(m) => m,
        Err(e) => return result(w, Err(e)).await,
    };
    match shared.store.send_mail(id, mail, inventory::now_ms()).await {
        Ok(Some(m)) => {
            eprintln!("[{peer}] nhập mã {code}: thư {}", m.id);
            result(w, Ok(())).await?;
            crate::handlers::mail::push(shared, id, &m);
            Ok(())
        }
        // Đã có thư cùng khoá: nhân vật này đã nhận mã này.
        Ok(None) => result(w, Err(gc::USED)).await,
        Err(e) => {
            eprintln!("[{peer}] lỗi database: {e:?}");
            fail(w, SERVER_ERROR).await
        }
    }
}

/// GiftCodeResult; lỗi thì thêm Notice cùng lời (như `s2c/1223` rồi `s2c/1256` của game gốc).
async fn result<W: AsyncWrite + Unpin>(w: &mut W, r: Result<(), &str>) -> Result<(), String> {
    let (ok, text) = match r {
        Ok(()) => (true, gc::OK),
        Err(e) => (false, e),
    };
    send(w, s2c::GIFT_CODE_RESULT, &result_body(ok, text)).await?;
    if !ok {
        notice(w, text).await?;
    }
    Ok(())
}
