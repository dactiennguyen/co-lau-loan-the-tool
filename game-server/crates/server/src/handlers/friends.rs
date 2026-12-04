//! Bạn bè và chat riêng (`docs/rules/friends.md`).

use game_core::friends::{self, FriendsError, FriendsNotice, FRIENDS_MAX};

use crate::packets::friends::friends_body;
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let Some(me) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::FRIEND_LIST => {
            if !rd.done() {
                return bad_layout(w, "FriendList").await;
            }
        }
        c2s::FRIEND_ADD | c2s::FRIEND_REMOVE => {
            let Some(id) = rd.u64().filter(|_| rd.done()) else {
                return bad_layout(w, "bạn bè").await;
            };
            let id = id.min(i64::MAX as u64) as i64;
            if opcode == c2s::FRIEND_REMOVE {
                match shared.store.remove_friend(me, id).await {
                    Ok(Some(name)) => notice_with(w, &FriendsNotice::Removed { name }).await?,
                    Ok(None) => notice_with(w, &FriendsError::NotAFriend).await?,
                    Err(e) => return db_error(w, peer, e).await,
                }
            } else if id == me {
                notice_with(w, &FriendsError::AddSelf).await?;
            } else {
                match shared.store.add_friend(me, id, FRIENDS_MAX).await {
                    Ok(r) => match friends::added_notice(&r) {
                        Ok(n) => notice_with(w, &n).await?,
                        // Không thêm được: không gửi lại danh sách.
                        Err(e) => return notice_with(w, &e).await,
                    },
                    Err(e) => return db_error(w, peer, e).await,
                }
            }
        }
        c2s::WHISPER => {
            let (Some(to), Some(text)) = (rd.u64(), rd.str()) else {
                return bad_layout(w, "Whisper").await;
            };
            if !rd.done() {
                return bad_layout(w, "Whisper").await;
            }
            return presence::whisper(w, shared, conn, to.min(i64::MAX as u64) as i64, &text).await;
        }
        other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
    }
    send_list(w, shared, peer, me).await
}

/// Danh sách bạn: người online trước, rồi theo tên.
async fn send_list<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    me: i64,
) -> Result<(), String> {
    let mut list = match shared.store.friends(me).await {
        Ok(l) => l,
        Err(e) => return db_error(w, peer, e).await,
    };
    let online = |id| shared.presence.is_online(id);
    friends::order(&mut list, online);
    send(w, s2c::FRIENDS, &friends_body(&list, online)).await
}

async fn db_error<W: AsyncWrite + Unpin>(
    w: &mut W,
    peer: SocketAddr,
    e: game_storage::StoreError,
) -> Result<(), String> {
    eprintln!("[{peer}] lỗi database: {e:?}");
    fail(w, SERVER_ERROR).await
}
