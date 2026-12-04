//! Tự động đánh quái (`docs/rules/auto.md`): mở cửa sổ, bắt đầu, dừng; đếm giờ khi đang chạy, chốt giờ đã dùng vào
//! database lúc dừng, rời game, qua 0:00, hết giờ.
//! Kết nối giữ lúc bắt đầu đoạn chạy chưa chốt (`Run::since`); router gọi `watch` trước mỗi lần chờ và thức dậy ở `due`.

use game_core::auto::{self, AutoError, Status};
use game_core::model::AutoTime;

use crate::packets::auto::status_body;
use crate::prelude::*;

/// Đoạn đang chạy của kết nối.
#[derive(Debug, Clone, Copy)]
pub(crate) struct Run {
    /// ms (`Shared::clock`) đầu đoạn chưa chốt.
    since: u64,
    /// Bản đồ lúc bắt đầu: rời bản đồ thì server tự dừng.
    map: u16,
    /// Giờ của nhân vật đọc lần cuối, để tính lúc hết giờ không cần database.
    seen: AutoTime,
}

/// Lúc cần chốt đoạn đang chạy; None khi không tính giờ (`[auto].unlimited`).
fn check_at(cat: &Catalog, run: &Run, now: u64) -> Option<u64> {
    auto::next_check(&cat.auto, &run.seen, run.since, now)
}

/// Lúc router cần thức dậy để chốt (hết giờ, 0:00); không tính giờ thì không cần thức.
pub(crate) fn due(shared: &Shared, conn: &Conn) -> Option<Instant> {
    let run = conn.auto.as_ref()?;
    let now = (shared.clock)();
    let at = check_at(&shared.cat(), run, now)?;
    Some(Instant::now() + Duration::from_millis(at.saturating_sub(now)))
}

async fn reply<W: AsyncWrite + Unpin>(
    w: &mut W,
    kind: u8,
    code: u8,
    text: &str,
    st: &Status,
) -> SessionResult {
    send(w, s2c::AUTO_STATUS, &status_body(kind, code, text, st)).await
}

/// Chốt đoạn đang chạy (nếu có) vào database, bỏ đoạn đó; trả giờ của nhân vật sau khi chốt.
async fn settle<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult<Option<AutoTime>> {
    let run = conn.auto.take();
    let now = (shared.clock)();
    let r = act(w, shared, conn, peer, |cat, p, _| {
        if let Some(run) = run {
            auto::charge(&cat.auto, &mut p.welfare.auto, run.since, now);
        }
        Ok(())
    })
    .await?;
    Ok(r.map(|(p, _)| p.welfare.auto))
}

/// Trước mỗi lần chờ: rời bản đồ thì dừng (không lời: client tự báo); tới lúc chốt thì chốt, còn giờ (qua 0:00) thì
/// chạy tiếp, hết giờ thì dừng và báo.
pub(crate) async fn watch<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some(run) = conn.auto else {
        return Ok(());
    };
    let now = (shared.clock)();
    let cat = shared.cat();
    let left_map = conn.pos.is_none_or(|p| p.map != run.map);
    if cat.auto.unlimited {
        // Không tính giờ: dời đầu đoạn tới bây giờ, để khi quản trị tắt `[auto].unlimited` lúc đang chạy thì chỉ tính
        // giờ từ lúc tắt, không trừ lại những giờ đã chạy miễn phí.
        if let Some(r) = conn.auto.as_mut() {
            r.since = now;
        }
    }
    let Some(run) = conn.auto else {
        return Ok(());
    };
    if !left_map && check_at(&cat, &run, now).is_none_or(|at| now < at) {
        return Ok(());
    }
    let Some(a) = settle(w, shared, conn, peer).await? else {
        return Ok(());
    };
    let more = auto::left(&cat.auto, &a, now) > 0;
    if !left_map && more {
        conn.auto = Some(Run {
            since: now,
            seen: a,
            ..run
        });
        let st = auto::status(&cat.auto, &a, Some(now), now);
        return reply(w, auto::PUSH, auto::OK, "", &st).await;
    }
    let st = auto::status(&cat.auto, &a, None, now);
    let text = if left_map {
        String::new()
    } else {
        crate::text::tr(&AutoError::OutOfTime)
    };
    reply(w, auto::PUSH, auto::OK, &text, &st).await
}

/// Rời game: chốt đoạn đang chạy.
pub(crate) async fn leave(shared: &Shared, conn: &mut Conn, peer: SocketAddr) {
    let (Some(run), Some(id)) = (conn.auto.take(), conn.character_id) else {
        return;
    };
    let now = (shared.clock)();
    let rules = shared.cat().auto.clone();
    let r = shared
        .store
        .update_player(
            id,
            Box::new(move |p| auto::charge(&rules, &mut p.welfare.auto, run.since, now)),
        )
        .await;
    if let Err(e) = r {
        tracing::error!("[{peer}] không lưu được giờ tự động: {e:?}");
    }
}

/// Giờ của nhân vật vừa đổi ngoài gói Auto (dùng Bùa Tự Động): cập nhật đoạn đang chạy và gửi số mới.
pub(crate) async fn changed<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    a: &AutoTime,
) -> SessionResult {
    let now = (shared.clock)();
    let since = conn.auto.as_mut().map(|run| {
        run.seen = *a;
        run.since
    });
    let st = auto::status(&shared.cat().auto, a, since, now);
    reply(w, auto::PUSH, auto::OK, "", &st).await
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let Some(kind) = rd.u8() else {
        return bad_layout(w, "Auto").await;
    };
    let mut mobs = Vec::new();
    match kind {
        auto::OPEN => {}
        auto::START => {
            let Some(n) = rd.u16() else {
                return bad_layout(w, "Auto").await;
            };
            if n as usize > auto::MOBS_MAX {
                return bad_layout(w, "Auto").await;
            }
            for _ in 0..n {
                let Some(m) = rd.u32() else {
                    return bad_layout(w, "Auto").await;
                };
                mobs.push(m);
            }
            if rd.u8().is_none() {
                return bad_layout(w, "Auto").await;
            }
        }
        auto::STOP => {
            if rd.u8().is_none() {
                return bad_layout(w, "Auto").await;
            }
        }
        _ => return bad_layout(w, "Auto").await,
    }
    if !rd.done() {
        return bad_layout(w, "Auto").await;
    }
    watch(w, shared, conn, peer).await?;
    let now = (shared.clock)();
    let cat = shared.cat();
    match kind {
        auto::OPEN => {
            let since = conn.auto.map(|r| r.since);
            let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
                return Ok(());
            };
            let st = auto::status(&cat.auto, &p.welfare.auto, since, now);
            reply(w, auto::OPEN, auto::OK, "", &st).await
        }
        auto::START => {
            if conn.fight.is_some() {
                let Some(a) = settle(w, shared, conn, peer).await? else {
                    return Ok(());
                };
                let st = auto::status(&cat.auto, &a, None, now);
                let text = crate::text::tr(&CommonError::InBattle);
                return reply(w, auto::START, auto::IN_FIGHT, &text, &st).await;
            }
            let run = conn.auto.take();
            let map = conn.pos.map_or(0, |p| p.map);
            let mut refused = None;
            let r = act(w, shared, conn, peer, |cat, p, _| {
                if let Some(run) = run {
                    auto::charge(&cat.auto, &mut p.welfare.auto, run.since, now);
                }
                refused = auto::check_start(cat, p, map, &mobs, now).err();
                Ok(())
            })
            .await?;
            let Some((p, _)) = r else {
                return Ok(());
            };
            let a = p.welfare.auto;
            if let Some((code, text)) = refused {
                let st = auto::status(&cat.auto, &a, None, now);
                let text = crate::text::tr(&text);
                return reply(w, auto::START, code, &text, &st).await;
            }
            conn.auto = Some(Run {
                since: now,
                map,
                seen: a,
            });
            let st = auto::status(&cat.auto, &a, Some(now), now);
            reply(w, auto::START, auto::OK, "", &st).await
        }
        _ => {
            let Some(a) = settle(w, shared, conn, peer).await? else {
                return Ok(());
            };
            let st = auto::status(&cat.auto, &a, None, now);
            reply(w, auto::STOP, auto::OK, "", &st).await
        }
    }
}
