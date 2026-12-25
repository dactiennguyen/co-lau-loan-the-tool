//! Mã quà tặng (`docs/rules/giftcode.md`): như `c2s/1223` của game gốc, quà vào hòm thư.

use game_core::giftcode::{self as gc, GiftCodeError, GiftCodeNotice, Outcome};
use game_storage::{Claimed, GiftClaim};

use crate::packets::giftcode::result_body;
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let Some(raw) = rd.str().filter(|_| rd.done()) else {
        return bad_layout(w, "GiftCode").await;
    };
    let (Some(id), Some(level)) = (conn.character_id, conn.session.as_ref().map(|s| s.level()))
    else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let code = gc::normalize(&raw);
    if code.is_empty() {
        return result(w, Err(GiftCodeError::Empty.into())).await;
    }
    let now = Instant::now();
    if let Err(e) = conn.gift.check(now) {
        return result(w, Err(e)).await;
    }
    if code.chars().count() > gc::CODE_MAX {
        conn.gift.record(Outcome::Unknown, now);
        return result(w, Err(GiftCodeError::Unknown.into())).await;
    }
    let cat = shared.cat();
    let at = common::time::now_ms();
    // Dấu clone đọc lại mỗi lần (quản trị đánh dấu có hiệu lực ngay), chỉ khi mã chặn clone.
    let clone_of = async |g: &gc::GiftCode| -> Result<bool, game_storage::StoreError> {
        match (&conn.user, g.no_clone) {
            (Some(user), true) => Ok(shared
                .store
                .find_account(user)
                .await?
                .is_some_and(|a| a.clone)),
            _ => Ok(false),
        }
    };
    // Mã dùng chung (world.toml / cấu hình) trước, rồi mã của lô (database).
    let claim = if let Some(g) = gc::find(&cat, &code) {
        conn.gift.record(Outcome::Known, now);
        let clone = match clone_of(g).await {
            Ok(c) => c,
            Err(e) => {
                tracing::error!("[{peer}] lỗi database: {e:?}");
                return fail_with(w, &CommonError::ServerError).await;
            }
        };
        if let Err(e) = gc::clone_check(g, clone) {
            return result(w, Err(e)).await;
        }
        match gc::redeem(&cat, g, id, level, at, crate::text::translate()) {
            Ok(mail) => GiftClaim {
                to: id,
                mail,
                max_uses: g.max_uses,
                batch_code: None,
            },
            Err(e) => return result(w, Err(e)).await,
        }
    } else {
        let found = match shared.store.gift_batch_of_code(&code).await {
            Ok(f) => f,
            Err(e) => {
                tracing::error!("[{peer}] lỗi database: {e:?}");
                return fail_with(w, &CommonError::ServerError).await;
            }
        };
        let Some((batch, row)) = found else {
            conn.gift.record(Outcome::Unknown, now);
            return result(w, Err(GiftCodeError::Unknown.into())).await;
        };
        conn.gift.record(Outcome::Known, now);
        if batch.disabled {
            return result(w, Err(GiftCodeError::Disabled.into())).await;
        }
        if row.used_at.is_some() {
            return result(w, Err(GiftCodeError::Taken.into())).await;
        }
        let clone = match clone_of(&batch.template).await {
            Ok(c) => c,
            Err(e) => {
                tracing::error!("[{peer}] lỗi database: {e:?}");
                return fail_with(w, &CommonError::ServerError).await;
            }
        };
        if let Err(e) = gc::clone_check(&batch.template, clone) {
            return result(w, Err(e)).await;
        }
        match gc::redeem(
            &cat,
            &batch.template,
            id,
            level,
            at,
            crate::text::translate(),
        ) {
            Ok(mail) => GiftClaim {
                to: id,
                mail: mail.with_key(gc::batch_key(batch.id, batch.per_character, &code)),
                max_uses: 0,
                batch_code: Some(code.clone()),
            },
            Err(e) => return result(w, Err(e)).await,
        }
    };
    match shared.store.claim_gift(claim, at).await {
        Ok(Claimed::Sent(m)) => {
            tracing::info!("[{peer}] nhập mã {code}: thư {}", m.id);
            result(w, Ok(())).await?;
            crate::handlers::mail::push(shared, id, &m);
            Ok(())
        }
        // Đã có thư cùng khoá: nhân vật này đã nhận mã này (hay một mã khác của cùng lô).
        Ok(Claimed::Used) => result(w, Err(GiftCodeError::Used.into())).await,
        Ok(Claimed::SoldOut) => result(w, Err(GiftCodeError::SoldOut.into())).await,
        Ok(Claimed::Taken) => result(w, Err(GiftCodeError::Taken.into())).await,
        Err(e) => {
            tracing::error!("[{peer}] lỗi database: {e:?}");
            fail_with(w, &CommonError::ServerError).await
        }
    }
}

/// GiftCodeResult; lỗi thì thêm Notice cùng lời (như `s2c/1223` rồi `s2c/1256` của game gốc).
async fn result<W: AsyncWrite + Unpin>(w: &mut W, r: Result<(), GameError>) -> SessionResult {
    let (ok, text) = match r {
        Ok(()) => (true, crate::text::tr(&GiftCodeNotice::Redeemed)),
        Err(e) => (false, crate::text::tr(&e)),
    };
    send(w, s2c::GIFT_CODE_RESULT, &result_body(ok, &text)).await?;
    if !ok {
        notice(w, &text).await?;
    }
    Ok(())
}
