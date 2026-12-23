//! Hòm thư: xem, mở được trong trận; nhận, xoá thì không (`docs/rules/mail.md`).

use game_core::action::Notice;
use game_core::mail::{self, Mail, MailError, MailNotice, Pick};

use crate::packets::mail::{content_body, list_body, new_body, result_body, unread_body};
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let id = match opcode {
        c2s::MAIL_OPEN | c2s::MAIL_CLAIM | c2s::MAIL_DELETE => rd.u64(),
        _ => Some(0),
    };
    let Some(mail_id) = id.filter(|_| rd.done()) else {
        return bad_layout(w, "hòm thư").await;
    };
    let me = conn.character_id.unwrap_or(0);
    let store = shared.store.as_ref();
    let now = common::time::now_ms();
    let changes = matches!(
        opcode,
        c2s::MAIL_CLAIM | c2s::MAIL_CLAIM_ALL | c2s::MAIL_DELETE | c2s::MAIL_DELETE_SPENT
    );
    if changes && conn.in_battle() {
        return notice_with(w, &CommonError::InBattle).await;
    }
    match opcode {
        c2s::MAIL_LIST => send_list(w, shared, me, peer).await,
        c2s::MAIL_OPEN => {
            match db(w, peer, store.open_mail(me, mail_id).await).await? {
                Some(m) => {
                    let body = content_body(&shared.cat(), &m, now);
                    send(w, s2c::MAIL_CONTENT, &body).await?;
                }
                None => notice_with(w, &MailError::NotFound).await?,
            }
            send_unread(w, shared, me, peer, true).await
        }
        c2s::MAIL_CLAIM => claim(w, shared, conn, peer, Pick::One(mail_id)).await,
        c2s::MAIL_CLAIM_ALL => claim(w, shared, conn, peer, Pick::All).await,
        c2s::MAIL_DELETE => {
            let r = db(w, peer, store.delete_mail(me, mail_id, now).await).await?;
            let ok = r == mail::Delete::Deleted;
            send(w, s2c::MAIL_DELETED, &result_body(mail_id, ok)).await?;
            send_unread(w, shared, me, peer, true).await?;
            if r == mail::Delete::HasGift {
                notice_with(w, &MailError::HasGift).await?;
            }
            Ok(())
        }
        c2s::MAIL_DELETE_SPENT => {
            let n = db(w, peer, store.delete_spent_mails(me, now).await).await?;
            send_list(w, shared, me, peer).await?;
            send_unread(w, shared, me, peer, true).await?;
            // "Đã xoá N thư" như game gốc; câu khi không xoá được thư nào là [Đoán].
            let msg = match n {
                0 => MailNotice::NoneDeleted,
                count => MailNotice::Deleted { count },
            };
            notice_with(w, &msg).await
        }
        other => unknown_opcode(w, other).await,
    }
}

pub(crate) async fn db<W: AsyncWrite + Unpin, T>(
    w: &mut W,
    peer: SocketAddr,
    r: Result<T, game_storage::StoreError>,
) -> SessionResult<T> {
    match r {
        Ok(v) => Ok(v),
        Err(e) => {
            tracing::error!("[{peer}] lỗi database (hòm thư, Chợ trời): {e:?}");
            fail_with(w, &CommonError::ServerError)
                .await
                .and(Err(SessionError::Refused(crate::text::tr(
                    &CommonError::ServerError,
                ))))
        }
    }
}

async fn send_list<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    peer: SocketAddr,
) -> SessionResult {
    let mails = db(w, peer, shared.store.mails(me, mail::LIST_MAX).await).await?;
    let body = list_body(&mails, common::time::now_ms());
    send(w, s2c::MAIL_LIST, &body).await
}

/// `always = false` (lúc vào game): chỉ gửi khi còn thư chưa đọc.
pub(crate) async fn send_unread<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    peer: SocketAddr,
    always: bool,
) -> SessionResult {
    let any = db(w, peer, shared.store.has_unread(me).await).await?;
    if any || always {
        send(w, s2c::MAIL_UNREAD, &unread_body(any)).await?;
    }
    Ok(())
}

/// Như game gốc, gói tiền và túi đi trước kết quả.
async fn claim<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    pick: Pick,
) -> SessionResult {
    let me = conn.character_id.unwrap_or(0);
    let cat = shared.cat();
    let now = common::time::now_ms();
    let done = db(w, peer, shared.store.claim_mail(&cat, me, pick, now).await).await?;
    let changed = done.money_changed || done.bag != done.bag_before;
    if changed {
        refresh(
            w,
            shared,
            conn,
            peer,
            &done.bag_before,
            &done.bag,
            done.notice.clone().map(Notice::from),
        )
        .await?;
    } else if let Some(n) = &done.notice {
        notice_with(w, n).await?;
    }
    // Từ chối thì không có gì đổi (`mail::claim` không nhận thư nào).
    if let Some(e) = &done.refused {
        notice_with(w, e).await?;
    }
    match pick {
        Pick::One(id) => {
            let body = result_body(id, !done.claimed.is_empty());
            send(w, s2c::MAIL_CLAIMED, &body).await?;
        }
        Pick::All => send_list(w, shared, me, peer).await?,
    }
    send_unread(w, shared, me, peer, true).await
}

/// Túi đã đổi thêm ở chỗ khác thì gửi cả túi thay cho BagSlots.
pub(crate) async fn refresh<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    bag_before: &[BagItem],
    bag: &[BagItem],
    note: Option<Notice>,
) -> SessionResult {
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    let out = Outcome {
        notices: note.into_iter().collect(),
        character_changed: true,
        bag_changed: bag_before != bag,
        bag_before: (p.bag == bag).then(|| bag_before.to_vec()),
        ..Default::default()
    };
    send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await
}

/// Như [`refresh`] khi không biết túi trước (ghi biết được nhờ đọc lại database): gửi lại cả túi.
pub(crate) async fn refresh_all<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    note: Option<Notice>,
) -> SessionResult {
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    let out = Outcome {
        notices: note.into_iter().collect(),
        character_changed: true,
        bag_changed: true,
        ..Default::default()
    };
    send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await
}

/// Thư quà đạt cấp của các mốc vừa vượt khi lên từ `from` tới `to` (docs/rules/mail.md#thư-quà-đạt-cấp). Khoá
/// `level:<cấp>` giữ mỗi mốc một thư; lỗi database chỉ ghi log (thư mốc đó mất, như mọi lần lên cấp không gửi bù).
pub(crate) async fn level_up(shared: &Shared, peer: SocketAddr, id: i64, from: u16, to: u16) {
    if to <= from {
        return;
    }
    // Thư lưu câu đã dịch: dịch lúc gửi.
    let mails = mail::level::due(&shared.cat(), from, to, crate::text::tr);
    let now = common::time::now_ms();
    for m in mails {
        let title = m.title.clone();
        match shared.store.send_mail(id, m, now).await {
            Ok(Some(m)) => push(shared, id, &m),
            Ok(None) => {}
            Err(e) => tracing::error!("[{peer}] không gửi được thư {title} cho {id}: {e:?}"),
        }
    }
}

/// Thư vừa vào hòm thư cùng transaction của `p` (`Player::outbox`, thưởng mốc Lật hình): đọc lại từng thư theo khoá chống
/// trùng để có mã thư, gửi MailNew (Hòm thư đang mở tự thêm thư) rồi MailUnread. Thư có `sent_at` khác giờ gửi là thư cũ
/// cùng khoá (lần này không chèn) nên bỏ qua. Outbox rỗng thì không gửi gì.
pub(crate) async fn send_outbox<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
    p: &Player,
) -> SessionResult {
    if p.outbox.is_empty() {
        return Ok(());
    }
    let me = p.character.id;
    let now = (shared.clock)();
    for q in &p.outbox {
        let Some(key) = q.mail.key.as_deref() else {
            continue;
        };
        if let Some(m) = db(w, peer, shared.store.mail_by_key(me, key).await).await? {
            if m.sent_at == q.at {
                send(w, s2c::MAIL_NEW, &new_body(&m, now)).await?;
            }
        }
    }
    send(w, s2c::MAIL_UNREAD, &unread_body(true)).await
}

pub fn push(shared: &Shared, to: i64, m: &Mail) {
    let pr = &shared.presence;
    pr.send_to(&[to], s2c::MAIL_NEW, &new_body(m, common::time::now_ms()));
    pr.send_to(&[to], s2c::MAIL_UNREAD, &unread_body(true));
}
