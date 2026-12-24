//! Mốc nạp (`docs/rules/topup.md`): gửi TopupInfo lúc vào game và mỗi khi đổi, nhận quà mốc. Tổng tiền nạp đọc từ bảng giao
//! dịch lúc vào game, khi cấu hình hay trạng thái đợt đổi, khi nhận quà, và khi một giao dịch của tài khoản vừa gửi Kim
//! (`stale`, từ `donate.rs`).

use std::sync::{Arc, Weak};

use game_core::action::CommonError;
use game_core::data::Catalog;
use game_core::lucky::EventState;
use game_core::model::Topup;
use game_core::topup;
use game_storage::StoreError;

use crate::packets::topup::{info_body, off_body};
use crate::prelude::*;

#[derive(Default)]
pub(crate) struct Watch {
    /// Tài khoản và mốc đã nhận đọc lần cuối (lúc vào game, sau mỗi `act`); có khi đã vào game.
    seen: Option<(String, Topup)>,
    /// Tổng tiền nạp đã đọc cho bản cấu hình và trạng thái đợt này.
    total: Option<(Weak<Catalog>, u8, u64)>,
    /// Bản cấu hình, trạng thái đợt, mốc đã nhận và tổng của lần dựng gói gần nhất: không đổi thì khỏi dựng lại.
    built: Option<(Weak<Catalog>, u8, Topup, u64)>,
    /// TopupInfo đã gửi; không gửi gì thì như gói tắt.
    sent: Vec<u8>,
}

pub(crate) fn seen(conn: &mut Conn, p: &Player) {
    if let Some((_, t)) = conn.topup.seen.as_mut() {
        *t = p.welfare.topup.clone();
    }
}

/// Giao dịch của nhân vật `id` vừa gửi Kim: phiên của người đó (nếu online) đọc lại tổng và gửi lại TopupInfo.
pub(crate) fn stale(shared: &Shared, id: i64) {
    shared.topup_stale.lock().unwrap().insert(id);
    shared.presence.wake(&[id]);
}

/// Lúc vào game: có đợt thì gửi TopupInfo (không nhận là client ẩn tab).
pub(crate) async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    p: &Player,
) -> SessionResult {
    conn.topup = Watch {
        seen: Some((p.character.username.clone(), p.welfare.topup.clone())),
        total: None,
        built: None,
        sent: off_body(),
    };
    watch(w, shared, conn).await
}

/// Tổng tiền tài khoản `username` đã nạp trong đợt đang diễn ra; ngoài đợt là 0.
async fn read_total(
    shared: &Shared,
    cat: &Catalog,
    username: &str,
    now: u64,
) -> Result<u64, StoreError> {
    let r = &cat.topup_event;
    if r.event_state(now) != EventState::Running {
        return Ok(0);
    }
    let (from, to) = r.window();
    shared.store.donation_sum(username, from, to).await
}

/// Tổng tiền đã nạp, đọc lại khi cấu hình, trạng thái đợt đổi hay tài khoản vừa nạp. Lỗi database thì giữ số cũ (lần sau
/// đọc lại khi có đổi), không đọc lại mỗi vòng.
async fn total(shared: &Shared, conn: &mut Conn, cat: &Arc<Catalog>, state: u8, now: u64) -> u64 {
    let id = conn.character_id.unwrap_or_default();
    let stale = shared.topup_stale.lock().unwrap().remove(&id);
    let old = conn.topup.total.as_ref().map(|(c, st, n)| {
        (
            std::ptr::eq(c.as_ptr(), Arc::as_ptr(cat)) && *st == state,
            *n,
        )
    });
    if let Some((true, n)) = old {
        if !stale {
            return n;
        }
    }
    let Some((username, _)) = conn.topup.seen.as_ref() else {
        return 0;
    };
    let n = match read_total(shared, cat, username, now).await {
        Ok(n) => n,
        Err(e) => {
            tracing::warn!("[mốc nạp] không đọc được tiền nạp của {username}: {e:?}");
            old.map_or(0, |(_, n)| n)
        }
    };
    conn.topup.total = Some((Arc::downgrade(cat), state, n));
    n
}

/// Gửi lại TopupInfo khi đổi: vừa nạp, vừa nhận quà, đợt bắt đầu hay kết thúc, quản trị sửa cấu hình. Router gọi trước mỗi
/// lần chờ.
pub(crate) async fn watch<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
) -> SessionResult {
    if conn.topup.seen.is_none() {
        return Ok(());
    }
    let now = (shared.clock)();
    let cat: Arc<Catalog> = shared.cat();
    let state = cat.topup_event.event_state(now).id();
    let total = total(shared, conn, &cat, state, now).await;
    let Some((_, t)) = conn.topup.seen.as_ref() else {
        return Ok(());
    };
    let same = |(c, st, tp, n): &(Weak<Catalog>, u8, Topup, u64)| {
        std::ptr::eq(c.as_ptr(), Arc::as_ptr(&cat)) && *st == state && tp == t && *n == total
    };
    if conn.topup.built.as_ref().is_some_and(same) {
        return Ok(());
    }
    let body = info_body(&cat, &cat.topup_event, t, total, now);
    conn.topup.built = Some((Arc::downgrade(&cat), state, t.clone(), total));
    if body == conn.topup.sent {
        return Ok(());
    }
    send(w, s2c::TOPUP_INFO, &body).await?;
    conn.topup.sent = body;
    Ok(())
}

/// Lúc đợt bắt đầu hay kết thúc, để router thức dậy gửi.
pub(crate) fn due(shared: &Shared, conn: &Conn) -> Option<Instant> {
    conn.topup.seen.as_ref()?;
    let now = (shared.clock)();
    let at = topup::next_change(&shared.cat().topup_event, now)?;
    Some(Instant::now() + Duration::from_millis(at.saturating_sub(now)))
}

/// TopupClaim: `u32 mã mốc` (0 mọi mốc nhận được). Đọc lại tổng tiền nạp, trả các gói đổi, Notice, rồi luôn một TopupInfo để
/// client hết chờ.
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let Some(id) = rd.u32() else {
        return bad_layout(w, "TopupClaim").await;
    };
    if !rd.done() {
        return bad_layout(w, "TopupClaim").await;
    }
    let now = (shared.clock)();
    let cat = shared.cat();
    let username = conn.topup.seen.as_ref().map(|(u, _)| u.clone());
    let total = match username {
        Some(u) => read_total(shared, &cat, &u, now).await.map_err(|e| {
            tracing::warn!("[{peer}] mốc nạp: không đọc được tiền nạp của {u}: {e:?}");
        }),
        None => Ok(0),
    };
    if let Ok(n) = total {
        let state = cat.topup_event.event_state(now).id();
        conn.topup.total = Some((Arc::downgrade(&cat), state, n));
    }
    plain(w, shared, conn, peer, |cat, p, out| match total {
        Ok(n) => topup::claim(cat, p, id, n, now, out),
        Err(()) => Err(CommonError::ServerError.into()),
    })
    .await?;
    // Buộc gửi lại cả khi không có gì đổi.
    conn.topup.built = None;
    conn.topup.sent = Vec::new();
    watch(w, shared, conn).await
}
