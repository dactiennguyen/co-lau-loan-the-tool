//! Gói Hòm thư (c2s/s2c 80–89, luật ở `crate::mail`). Mọi gói cần đã vào game; xem và mở thư được cả trong trận,
//! nhận quà và xoá thì không (như mọi việc đổi túi). Thư mới đến người đang online qua kênh của `presence`.

use super::*;
use crate::mail::{self, Mail, Pick};

/// Một gói hòm thư.
pub(super) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    // Gói có mã thư: `u64`; gói khác: rỗng.
    let id = match opcode {
        c2s::MAIL_OPEN | c2s::MAIL_CLAIM | c2s::MAIL_DELETE => rd.u64(),
        _ => Some(0),
    };
    let Some(mail_id) = id.filter(|_| rd.done()) else {
        return fail(w, "Gói hòm thư sai bố cục").await;
    };
    let me = conn.character_id.unwrap_or(0);
    let store = shared.store.as_ref();
    let now = inventory::now_ms();
    let changes = matches!(
        opcode,
        c2s::MAIL_CLAIM | c2s::MAIL_CLAIM_ALL | c2s::MAIL_DELETE | c2s::MAIL_DELETE_SPENT
    );
    if changes && conn.fight.is_some() {
        return notice(w, "Đang trong trận").await;
    }
    match opcode {
        c2s::MAIL_LIST => send_list(w, shared, me, peer).await,
        c2s::MAIL_OPEN => {
            match db(w, peer, store.open_mail(me, mail_id).await).await? {
                Some(m) => {
                    let body = mail::content_body(&shared.catalog, &m, now);
                    send(w, s2c::MAIL_CONTENT, &body).await?;
                }
                None => notice(w, "Thư không tồn tại").await?,
            }
            send_unread(w, shared, me, peer, true).await
        }
        c2s::MAIL_CLAIM => claim(w, shared, conn, peer, Pick::One(mail_id)).await,
        c2s::MAIL_CLAIM_ALL => claim(w, shared, conn, peer, Pick::All).await,
        c2s::MAIL_DELETE => {
            let ok = db(w, peer, store.delete_mail(me, mail_id).await).await?;
            send(w, s2c::MAIL_DELETED, &mail::result_body(mail_id, ok)).await?;
            send_unread(w, shared, me, peer, true).await
        }
        c2s::MAIL_DELETE_SPENT => {
            let n = db(w, peer, store.delete_spent_mails(me, now).await).await?;
            send_list(w, shared, me, peer).await?;
            send_unread(w, shared, me, peer, true).await?;
            // Game gốc: "Đã xoá 4 thư". Không có thư nào để xoá thì [Đoán] câu dưới.
            let text = match n {
                0 => "Không có thư nào để xoá (thư còn quà không bị xoá)".to_string(),
                n => format!("Đã xoá {n} thư"),
            };
            notice(w, &text).await
        }
        other => fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
    }
}

/// Lỗi database: ghi log, báo lỗi server và đóng kết nối, như `act`.
pub(super) async fn db<W: AsyncWrite + Unpin, T>(
    w: &mut W,
    peer: SocketAddr,
    r: Result<T, crate::store::StoreError>,
) -> Result<T, String> {
    match r {
        Ok(v) => Ok(v),
        Err(e) => {
            eprintln!("[{peer}] lỗi database (hòm thư, Chợ trời): {e:?}");
            // `fail` gửi Error và luôn trả `Err`.
            fail(w, SERVER_ERROR).await.and(Err(SERVER_ERROR.into()))
        }
    }
}

async fn send_list<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    peer: SocketAddr,
) -> Result<(), String> {
    let mails = db(w, peer, shared.store.mails(me, mail::LIST_MAX).await).await?;
    let body = mail::list_body(&mails, inventory::now_ms());
    send(w, s2c::MAIL_LIST, &body).await
}

/// MailUnread (chấm đỏ của nút Thư, như `s2c/1220`). `always = false`: chỉ gửi khi còn thư chưa đọc (lúc vào game,
/// để client không có thư không nhận thêm gói nào).
pub(super) async fn send_unread<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    peer: SocketAddr,
    always: bool,
) -> Result<(), String> {
    let any = db(w, peer, shared.store.has_unread(me).await).await?;
    if any || always {
        send(w, s2c::MAIL_UNREAD, &mail::unread_body(any)).await?;
    }
    Ok(())
}

/// Nhận một thư hay nhận hết. Như game gốc: tiền và túi đổi trước (CharacterInfo, BagSlots/Bag), rồi kết quả
/// (MailClaimed với một thư; Notice tổng kết và MailList mới với Nhận hết), rồi MailUnread.
async fn claim<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    pick: Pick,
) -> Result<(), String> {
    let me = conn.character_id.unwrap_or(0);
    let cat = shared.catalog.clone();
    let now = inventory::now_ms();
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
            done.notice.clone(),
        )
        .await?;
    } else if let Some(n) = &done.notice {
        notice(w, n).await?;
    }
    match pick {
        Pick::One(id) => {
            let body = mail::result_body(id, !done.claimed.is_empty());
            send(w, s2c::MAIL_CLAIMED, &body).await?;
        }
        Pick::All => send_list(w, shared, me, peer).await?,
    }
    send_unread(w, shared, me, peer, true).await
}

/// Sau một việc đổi tiền, túi ngoài `act` (hòm thư, Chợ trời): đọc lại nhân vật (qua `act`, cũng lưu vị trí) rồi gửi
/// Notice `note`, CharacterInfo, các ô túi đổi (BagSlots; cả túi nếu túi đã đổi thêm ở chỗ khác), Durability.
pub(super) async fn refresh<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    bag_before: &[BagItem],
    bag: &[BagItem],
    note: Option<String>,
) -> Result<(), String> {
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
    send_outcome(w, &shared.catalog, &p, &out, true).await
}

/// Thư `m` vừa tới nhân vật `to`: đang online thì gửi MailNew và MailUnread qua kênh của người đó.
pub(super) fn push(shared: &Shared, to: i64, m: &Mail) {
    let pr = &shared.presence;
    pr.send_to(
        &[to],
        s2c::MAIL_NEW,
        &mail::new_body(m, inventory::now_ms()),
    );
    pr.send_to(&[to], s2c::MAIL_UNREAD, &mail::unread_body(true));
}
