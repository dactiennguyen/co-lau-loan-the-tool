//! Xem thông tin, Chặn chat, Báo cáo người chơi khác (`docs/rules/social.md`).

use game_core::social::{
    self, BlockOp, InfoFrom, ReportReason, ReportResult, SocialError, BLOCKS_MAX,
};

use crate::packets::character::stats_hidden_body;
use crate::packets::social::{blocks_body, info_body, info_missing_body, report_body};
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let Some(me) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::PLAYER_INFO => {
            let (Some(id), Some(from)) = (rd.u64(), rd.u8().and_then(InfoFrom::from_code)) else {
                return bad_layout(w, "PlayerInfo").await;
            };
            if !rd.done() {
                return bad_layout(w, "PlayerInfo").await;
            }
            player_info(w, shared, peer, id.min(i64::MAX as u64) as i64, from).await
        }
        c2s::CHAT_BLOCK => {
            let Some(op) = rd.u8().and_then(BlockOp::from_code) else {
                return bad_layout(w, "ChatBlock").await;
            };
            let target = match op {
                BlockOp::List => Some(0),
                BlockOp::Block | BlockOp::Unblock => {
                    rd.u64().map(|v| v.min(i64::MAX as u64) as i64)
                }
            };
            let Some(target) = target.filter(|_| rd.done()) else {
                return bad_layout(w, "ChatBlock").await;
            };
            chat_block(w, shared, peer, me, op, target).await
        }
        c2s::REPORT => {
            let (Some(id), Some(reason)) = (rd.u64(), rd.u8().and_then(ReportReason::from_code))
            else {
                return bad_layout(w, "Report").await;
            };
            if !rd.done() {
                return bad_layout(w, "Report").await;
            }
            report(w, shared, peer, me, id.min(i64::MAX as u64) as i64, reason).await
        }
        other => unknown_opcode(w, other).await,
    }
}

/// Từ menu trên bản đồ chỉ người đang trong game; từ Bảng xếp hạng cả người không trong game (như `c2s/1255` của game
/// gốc). Không có thì `u8 0` và client hiện lời "Chưa lấy được thông tin. Hãy thử lại sau." của game gốc.
async fn player_info<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    id: i64,
    from: InfoFrom,
) -> SessionResult {
    if !from.allows_offline() && !shared.presence.is_online(id) {
        return send(w, s2c::PLAYER_INFO, &info_missing_body(id)).await;
    }
    match shared.store.player(id).await {
        Ok(Some((_, p))) => {
            if p.character.hide_stats {
                send(w, s2c::STATS_HIDDEN, &stats_hidden_body(id, true)).await?;
            }
            send(
                w,
                s2c::PLAYER_INFO,
                &info_body(&shared.cat(), &p, (shared.clock)()),
            )
            .await
        }
        Ok(None) => send(w, s2c::PLAYER_INFO, &info_missing_body(id)).await,
        Err(e) => db_error(w, peer, e).await,
    }
}

async fn chat_block<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    me: i64,
    op: BlockOp,
    target: i64,
) -> SessionResult {
    let refused = match op {
        BlockOp::List => None,
        BlockOp::Block => match social::check_block(me, op, target) {
            Err(e) => Some(e),
            Ok(()) => match shared.store.block(me, target, BLOCKS_MAX).await {
                Ok(r) => social::block_error(&r),
                Err(e) => return db_error(w, peer, e).await,
            },
        },
        BlockOp::Unblock => match shared.store.unblock(me, target).await {
            // Bỏ chặn người chưa chặn: không lỗi, gửi lại danh sách như thường.
            Ok(_) => None,
            Err(e) => return db_error(w, peer, e).await,
        },
    };
    let mut list = match shared.store.blocks(me).await {
        Ok(l) => l,
        Err(e) => return db_error(w, peer, e).await,
    };
    social::order(&mut list);
    let text = refused.as_ref().map_or(String::new(), crate::text::tr);
    send(
        w,
        s2c::CHAT_BLOCKS,
        &blocks_body(op, refused.is_none(), &text, &list),
    )
    .await
}

async fn report<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    me: i64,
    target: i64,
    reason: ReportReason,
) -> SessionResult {
    let refused = match social::check_report(me, target) {
        Err(e) => Some(e),
        Ok(()) => match shared
            .store
            .report(me, target, reason.code(), BLOCKS_MAX)
            .await
        {
            Ok(ReportResult::Done { .. }) => None,
            Ok(ReportResult::NoSuchCharacter) => Some(SocialError::NotFound.into()),
            Err(e) => return db_error(w, peer, e).await,
        },
    };
    let text = refused.as_ref().map_or(String::new(), crate::text::tr);
    send(
        w,
        s2c::REPORT_RESULT,
        &report_body(refused.is_none(), &text),
    )
    .await
}

async fn db_error<W: AsyncWrite + Unpin>(
    w: &mut W,
    peer: SocketAddr,
    e: game_storage::StoreError,
) -> SessionResult {
    tracing::error!("[{peer}] lỗi database: {e:?}");
    fail_with(w, &CommonError::ServerError).await
}
