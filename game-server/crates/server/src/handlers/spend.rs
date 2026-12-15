//! Mốc tiêu Ken (`docs/rules/spend.md`): gửi SpendInfo lúc vào game và mỗi khi đổi, nhận quà mốc. Ken đã tiêu được cộng
//! trong `session::act` (mọi thao tác trừ Ken đều đi qua đó).

use std::sync::{Arc, Weak};

use game_core::data::Catalog;
use game_core::model::Spend;
use game_core::spend;

use crate::packets::spend::{info_body, off_body};
use crate::prelude::*;

#[derive(Default)]
pub(crate) struct Watch {
    /// Số đã tiêu đọc lần cuối (lúc vào game, sau mỗi `act`); có khi đã vào game.
    seen: Option<Spend>,
    /// Bản cấu hình, trạng thái đợt và số đã tiêu của lần dựng gói gần nhất: không đổi thì khỏi dựng lại. `Weak` giữ chỗ
    /// của bản cũ, nên địa chỉ không bị bản mới dùng lại.
    built: Option<(Weak<Catalog>, u8, Spend)>,
    /// SpendInfo đã gửi; không gửi gì thì như gói tắt.
    sent: Vec<u8>,
}

pub(crate) fn seen(conn: &mut Conn, p: &Player) {
    if conn.spend.seen.is_some() {
        conn.spend.seen = Some(p.welfare.spend.clone());
    }
}

/// Lúc vào game: có đợt thì gửi SpendInfo (không nhận là client ẩn tab).
pub(crate) async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    p: &Player,
) -> SessionResult {
    conn.spend = Watch {
        seen: Some(p.welfare.spend.clone()),
        built: None,
        sent: off_body(),
    };
    watch(w, shared, conn).await
}

/// Gửi lại SpendInfo khi đổi: vừa tiêu Ken, đợt bắt đầu hay kết thúc, quản trị sửa cấu hình. Router gọi trước mỗi lần chờ.
pub(crate) async fn watch<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
) -> SessionResult {
    let Some(s) = conn.spend.seen.as_ref() else {
        return Ok(());
    };
    let now = (shared.clock)();
    let cat: Arc<Catalog> = shared.cat();
    let state = cat.spend_event.event_state(now).id();
    let same = |(c, st, sp): &(Weak<Catalog>, u8, Spend)| {
        std::ptr::eq(c.as_ptr(), Arc::as_ptr(&cat)) && *st == state && sp == s
    };
    if conn.spend.built.as_ref().is_some_and(same) {
        return Ok(());
    }
    let body = info_body(&cat, &cat.spend_event, s, now);
    conn.spend.built = Some((Arc::downgrade(&cat), state, s.clone()));
    if body == conn.spend.sent {
        return Ok(());
    }
    send(w, s2c::SPEND_INFO, &body).await?;
    conn.spend.sent = body;
    Ok(())
}

/// Lúc đợt bắt đầu hay kết thúc, để router thức dậy gửi.
pub(crate) fn due(shared: &Shared, conn: &Conn) -> Option<Instant> {
    conn.spend.seen.as_ref()?;
    let now = (shared.clock)();
    let at = spend::next_change(&shared.cat().spend_event, now)?;
    Some(Instant::now() + Duration::from_millis(at.saturating_sub(now)))
}

/// SpendClaim: `u32 mã mốc` (0 mọi mốc nhận được). Trả các gói đổi, Notice, rồi luôn một SpendInfo để client hết chờ.
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let Some(id) = rd.u32() else {
        return bad_layout(w, "SpendClaim").await;
    };
    if !rd.done() {
        return bad_layout(w, "SpendClaim").await;
    }
    let now = (shared.clock)();
    plain(w, shared, conn, peer, |cat, p, out| {
        spend::claim(cat, p, id, now, out)
    })
    .await?;
    // Buộc gửi lại cả khi không có gì đổi.
    conn.spend.built = None;
    conn.spend.sent = Vec::new();
    watch(w, shared, conn).await
}
