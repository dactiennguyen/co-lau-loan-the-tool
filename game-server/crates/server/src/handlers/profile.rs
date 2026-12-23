//! Đổi tên, Ngoại hình ở nhóm "Nhân vật" của menu ba gạch (`docs/rules/profile.md`); luật ở `game_core::profile`.
//!
//! Đổi tên trừ tiền (Kim, Xu hay Xu khóa, `[profile]`) và ghi tên trong cùng một transaction của `act`: tên trùng người
//! khác thì database từ chối lúc ghi (chỉ mục `characters_name`), `act` bỏ cả transaction và báo "Tên nhân vật đã có người
//! dùng", không mất tiền.

use game_core::history as journal;
use game_core::profile::{self, Action};
use game_core::wallet::Currency;

use crate::packets::profile::{done_body, info_body, read, Request};
use crate::prelude::*;

/// Profile (c2s 340): việc 0 hỏi giá, 1 đổi tên, 2 đổi ngoại hình.
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let Some(req) = read(payload) else {
        return bad_layout(w, "Profile").await;
    };
    if req == Request::Info {
        return send(w, s2c::PROFILE_INFO, &info_body(&shared.cat().profile)).await;
    }
    if conn.in_battle() {
        return notice_with(w, &CommonError::InBattle).await;
    }
    let mut done: Option<(Character, (Currency, u64))> = None;
    let action = match req {
        Request::Rename(_) => Action::Rename,
        _ => Action::Look,
    };
    let Some((p, out)) = act(w, shared, conn, peer, |cat, p, out| {
        let before = p.character.clone();
        let paid = match &req {
            Request::Rename(name) => profile::rename(cat, p, name, out)?,
            Request::Look(look) => profile::change_look(cat, p, *look, out)?,
            Request::Info => (Currency::Kim, 0),
        };
        done = Some((before, paid));
        Ok(())
    })
    .await?
    else {
        return Ok(());
    };
    let Some((before, paid)) = done else {
        return Ok(());
    };
    let now = (shared.clock)();
    let c = &p.character;
    // Việc trong bộ nhớ và Nhật ký làm trước khi gửi: database đã ghi xong, rớt mạng giữa lúc gửi không được làm mất chúng.
    presence::reshow(shared, conn, &c.name, c.appearance);
    let entry = match action {
        Action::Rename => {
            renamed(shared, c).await;
            tracing::info!(
                "[{peer}] đổi tên {} thành {} ({} {:?})",
                before.name,
                c.name,
                paid.1,
                paid.0
            );
            journal::renamed(&before.name, &c.name, paid)
        }
        _ => {
            tracing::info!(
                "[{peer}] {} đổi ngoại hình ({} {:?})",
                c.name,
                paid.1,
                paid.0
            );
            journal::look_changed(&before.appearance, &c.appearance, paid)
        }
    };
    shared
        .history
        .journal(c.id, crate::history::PROFILE, now, vec![entry]);
    send_outcome(w, now, &shared.cat(), &p, &out, true).await?;
    send(
        w,
        s2c::PROFILE_DONE,
        &done_body(action, &c.name, &c.appearance),
    )
    .await?;
    Ok(())
}

/// Tên mới vào mọi bản server giữ trong bộ nhớ: sổ sứ quân, sổ Tranh Bá, bảng công trạng boss thế giới, Bảng xếp hạng và BXH Đấu Trường (đọc
/// lại database). Người cùng khu, chat, chat riêng theo bản ghi của `presence` (`presence::reshow`). Tên chụp lúc đó (người bán ở
/// Chợ trời, người nhận của thư đã gửi, lịch sử) giữ nguyên.
async fn renamed(shared: &Shared, c: &Character) {
    super::clan::renamed(shared, c).await;
    shared.bosses.rename(c.id, &c.name);
    shared.ranking.clear();
    shared.duels.ranked.forget_boards();
}
