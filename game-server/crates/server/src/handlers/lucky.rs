//! Lật hình may mắn (`docs/rules/lucky.md`): trừ vé, bốc lưới, nhận quà, đếm lượt trong ngày và trong đợt, gửi thư
//! thưởng mốc trong transaction của nhân vật; trả LuckyResult, LuckyMilestones rồi các gói đổi (CharacterInfo,
//! BagSlots, Durability, Notice, MailUnread khi có thư mốc).

use game_core::lucky::{self, LuckyError};
use game_core::rng::Rng;

use crate::packets::lucky::{milestones_body, refused_body, result_body};
use crate::packets::mail::unread_body;
use crate::prelude::*;

fn milestones_of(shared: &Shared, p: &Player) -> Vec<u8> {
    let cat = &shared.cat();
    let view = lucky::event_view(&cat.lucky_flip, &p.welfare, (shared.clock)());
    milestones_body(cat, &view)
}

/// Lúc vào game: LuckyMilestones chỉ khi có đợt (tắt thì client đã mặc định không hiện gì).
pub(crate) async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    p: &Player,
) -> SessionResult {
    if !shared.cat().lucky_flip.events_on() {
        return Ok(());
    }
    send(w, s2c::LUCKY_MILESTONES, &milestones_of(shared, p)).await
}

/// LuckyMilestones (c2s, rỗng): client hỏi khi mở cửa sổ. Chỉ đọc, dùng được trong trận.
pub(crate) async fn milestones<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    if !payload.is_empty() {
        return bad_layout(w, "LuckyMilestones").await;
    }
    // `act` để đọc nhân vật trong transaction như Titles.
    if let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? {
        send(w, s2c::LUCKY_MILESTONES, &milestones_of(shared, &p)).await?;
    }
    Ok(())
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let (Some(mode), Some(cell)) = (rd.u8(), rd.u8()) else {
        return bad_layout(w, "LuckyFlip").await;
    };
    if !rd.done() {
        return bad_layout(w, "LuckyFlip").await;
    }
    // Mọi lần bấm đều có LuckyResult để client hết chờ (cả khi từ chối trước khi lật).
    if conn.in_battle() {
        let text = crate::text::tr(&CommonError::InBattle);
        notice(w, &text).await?;
        return send(w, s2c::LUCKY_RESULT, &refused_body(mode, cell, &text)).await;
    }
    // Một số của bộ sinh của kết nối cho mỗi lần bấm; mọi lượt của lần đó bốc từ bộ sinh con này.
    let seed = super::conn_rng(shared, conn).next_u64();
    let now = (shared.clock)();
    let mut done = None;
    let mut refused = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        let mut rng = Rng::new(seed);
        match lucky::flip(
            cat,
            p,
            mode,
            cell,
            now,
            &mut rng,
            crate::text::translate(),
            out,
        ) {
            Ok(f) => {
                done = Some(f);
                Ok(())
            }
            Err(e) => {
                refused = Some(e.clone());
                Err(e)
            }
        }
    })
    .await?;
    let cat = &shared.cat();
    match (r, done) {
        (Some((p, out)), Some(f)) => {
            super::log_action(shared, conn, f.action(cat));
            send(w, s2c::LUCKY_RESULT, &result_body(cat, &f)).await?;
            send(w, s2c::LUCKY_MILESTONES, &milestones_of(shared, &p)).await?;
            send_outcome(w, (shared.clock)(), cat, &p, &out, true).await?;
            // Thư mốc đã vào hòm thư cùng transaction: bật chấm đỏ Hòm thư (mã thư không có ở đây nên không gửi MailNew).
            if !p.outbox.is_empty() {
                send(w, s2c::MAIL_UNREAD, &unread_body(true)).await?;
            }
        }
        _ => {
            let e = refused.unwrap_or_else(|| LuckyError::Failed.into());
            let text = crate::text::tr(&e);
            send(w, s2c::LUCKY_RESULT, &refused_body(mode, cell, &text)).await?;
        }
    }
    Ok(())
}
