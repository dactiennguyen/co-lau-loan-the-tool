//! Phúc lợi: mở bảng, điểm danh, nhận mốc, chấm đỏ, đếm phút online (`docs/rules/welfare.md`).
//! Phút online: kết nối giữ lúc bắt đầu phần chưa cộng (`Watch::since`); phần đó cộng vào database trong transaction
//! của mỗi gói Phúc lợi và lúc rời game (`leave`), nên cộng dồn qua nhiều lần đăng nhập mà không cần việc chạy nền.

use game_core::model::Welfare;
use game_core::welfare as wf;

use crate::packets::welfare::{dots_body, info_body, result_body};
use crate::prelude::*;

#[derive(Default)]
pub(crate) struct Watch {
    /// ms (`Shared::clock`) đầu phần online chưa cộng; có khi đã vào game và Phúc lợi bật.
    since: Option<u64>,
    /// Cấp và Phúc lợi đọc lần cuối (lúc vào game, sau mỗi `act`): đủ để tính chấm đỏ không cần database.
    seen: Option<(u16, Welfare)>,
    /// Chấm đỏ đã gửi.
    sent: Option<u8>,
}

pub(crate) fn seen(shared: &Shared, conn: &mut Conn, p: &Player) {
    if conn.welfare.since.is_some() && shared.catalog.welfare.enabled() {
        conn.welfare.seen = Some((p.character.level, p.welfare.clone()));
    }
}

/// Sau mọi gói vào game: chấm đỏ chỉ gửi khi có (như MailUnread).
pub(crate) async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    p: &Player,
) -> Result<(), String> {
    conn.welfare = Watch::default();
    let cat = &shared.catalog;
    if !cat.welfare.enabled() {
        return Ok(());
    }
    let now = (shared.clock)();
    let mask = wf::dots(cat, p.character.level, &p.welfare, Some(now), now);
    conn.welfare = Watch {
        since: Some(now),
        seen: Some((p.character.level, p.welfare.clone())),
        sent: Some(mask),
    };
    if mask != 0 {
        send(w, s2c::WELFARE_DOTS, &dots_body(mask)).await?;
    }
    Ok(())
}

/// Gửi lại chấm đỏ khi đổi (lên cấp, đủ phút online, sang ngày, sau khi nhận). Router gọi trước mỗi lần chờ.
pub(crate) async fn watch<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
) -> Result<(), String> {
    let Some((level, welfare)) = conn.welfare.seen.as_ref() else {
        return Ok(());
    };
    let now = (shared.clock)();
    let mask = wf::dots(&shared.catalog, *level, welfare, conn.welfare.since, now);
    if conn.welfare.sent == Some(mask) {
        return Ok(());
    }
    conn.welfare.sent = Some(mask);
    send(w, s2c::WELFARE_DOTS, &dots_body(mask)).await
}

/// Lúc chấm đỏ có thể tự đổi (00:00, đủ phút của mốc online kế tiếp), để router thức dậy gửi.
pub(crate) fn due(shared: &Shared, conn: &Conn) -> Option<Instant> {
    let (_, welfare) = conn.welfare.seen.as_ref()?;
    let now = (shared.clock)();
    let at = wf::next_change(&shared.catalog, welfare, conn.welfare.since, now)?;
    Some(Instant::now() + Duration::from_millis(at.saturating_sub(now)))
}

/// Cộng phần online còn lại trước khi bỏ phiên (`leave_game`).
pub(crate) async fn leave(shared: &Shared, conn: &mut Conn, peer: SocketAddr) {
    let watch = std::mem::take(&mut conn.welfare);
    let (Some(id), Some(since)) = (conn.character_id, watch.since) else {
        return;
    };
    if shared.catalog.welfare.online.is_empty() {
        return;
    }
    let now = (shared.clock)();
    let r = shared
        .store
        .update_player(
            id,
            Box::new(move |p| {
                wf::credit(&mut p.welfare, since, now);
            }),
        )
        .await;
    if let Err(e) = r {
        eprintln!("[{peer}] không lưu được phút online: {e:?}");
    }
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    let claim = match opcode {
        c2s::WELFARE_OPEN | c2s::WELFARE_CHECK_IN => None,
        c2s::WELFARE_CLAIM => {
            let (Some(part), Some(id)) = (rd.u8(), rd.u32()) else {
                return fail(w, "Gói WelfareClaim sai bố cục").await;
            };
            Some((part, id))
        }
        other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
    };
    if !rd.done() {
        return fail(w, &format!("Gói Phúc lợi {opcode} sai bố cục")).await;
    }
    let now = (shared.clock)();
    let since = conn.welfare.since;
    let seed = shared.seed.unwrap_or(0);
    let mut credited = None;
    let mut done = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        let s = since.map(|s| wf::credit(&mut p.welfare, s, now));
        credited = s;
        done = match (opcode, claim) {
            (c2s::WELFARE_CHECK_IN, _) => Some(wf::check_in(cat, p, now, seed, out)?),
            (_, Some((part, id))) => Some(wf::claim(cat, p, part, id, s, now, out)?),
            _ => None,
        };
        Ok(())
    })
    .await?;
    let Some((p, out)) = r else {
        return Ok(());
    };
    if credited.is_some() {
        conn.welfare.since = credited;
    }
    let cat = &shared.catalog;
    send_outcome(w, cat, &p, &out, true).await?;
    if let Some(d) = &done {
        send(w, s2c::WELFARE_RESULT, &result_body(d)).await?;
    }
    let v = wf::view(cat, &p, conn.welfare.since, now);
    send(w, s2c::WELFARE_INFO, &info_body(cat, &v)).await
}
