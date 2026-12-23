//! Sổ danh hiệu: xin sổ, Đeo / Tháo, và báo ngay khi một danh hiệu hết hạn giữa phiên (`docs/rules/arena.md#danh-hiệu`). Cải
//! trang hết hạn (`docs/rules/items.md#hạn-cải-trang`) dùng chung đồng hồ này.
//!
//! Hết hạn: kết nối nhớ hạn sớm nhất trong sổ của nhân vật (`Watch::next`, đặt lại sau mỗi `act` và lúc vào game, nên dùng
//! thẻ, Đeo, Tháo tự đặt lại; quản trị viên chỉ sửa được khi nhân vật offline). Router thức dậy đúng lúc đó (`due`) và gọi
//! `watch`: một `act` bỏ các dòng hết hạn (`titles::expire_now`), gửi Notice + CharacterInfo khi danh hiệu đang đeo vừa hết,
//! Titles khi sổ đổi; `act` tự gửi PlayerLook cho cả khu đang đứng. Không có việc chạy nền quét mọi người chơi.

use game_core::titles;

use crate::packets::titles::titles_body;
use crate::prelude::*;

#[derive(Default)]
pub(crate) struct Watch {
    /// ms Unix (`Shared::clock`): hạn sớm nhất trong sổ, đeo hay không, và của các cải trang đang đếm ngày; `None` khi không
    /// có hạn nào hay chưa vào game.
    next: Option<u64>,
    /// Hạn của danh hiệu đang đeo mà người cùng khu còn thấy; `None` khi không đeo hay đã bỏ khỏi dáng.
    worn: Option<u64>,
}

/// Lúc vào game và sau mỗi `act`: nhớ lại các hạn theo bản nhân vật vừa đọc trong transaction.
pub(crate) fn seen(conn: &mut Conn, p: &Player) {
    let c = &p.character;
    conn.titles = Watch {
        next: [titles::next_expiry(p), game_core::costume::next_expiry(p)]
            .into_iter()
            .flatten()
            .min(),
        worn: (c.title != 0).then_some(c.title_until),
    };
}

/// Lúc router cần thức dậy vì danh hiệu. Đang trong trận thì chỉ còn việc bỏ danh hiệu đang đeo khỏi dáng (một lần); phần
/// còn lại chờ hết trận, nên hạn đã qua không làm vòng phiên quay liên tục.
pub(crate) fn due(shared: &Shared, conn: &Conn) -> Option<Instant> {
    let at = if conn.in_battle() {
        conn.titles.worn?
    } else {
        conn.titles.next?
    };
    let now = (shared.clock)();
    Some(Instant::now() + Duration::from_millis(at.saturating_sub(now)))
}

/// Router gọi trước mỗi lần chờ: tới hạn sớm nhất thì bỏ các danh hiệu hết hạn và báo, mỗi hạn một lần.
pub(crate) async fn watch<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let now = (shared.clock)();
    if conn.titles.next.is_none_or(|u| now < u) {
        return Ok(());
    }
    if conn.character_id.is_none() || conn.pos.is_none() {
        conn.titles = Watch::default();
        return Ok(());
    }
    // Đang trong trận (quái, khiêu chiến, xem trận): CharacterInfo giữa trận dễ làm client vẽ sai máu (như
    // `handlers::gear::refresh`), nên chỉ bỏ danh hiệu khỏi dáng cho người cùng khu; Notice, CharacterInfo, Titles và
    // việc ghi database chờ vòng phiên đầu tiên sau trận.
    if conn.in_battle() {
        if conn.titles.worn.is_some_and(|u| now >= u) {
            conn.titles.worn = None;
            presence::drop_title(shared, conn);
        }
        return Ok(());
    }
    let done = act_with(w, shared, conn, peer, false, |cat, p, out| {
        titles::expire_now(cat, p, now, out);
        game_core::costume::expire_now(cat, p, now, out);
        Ok(())
    })
    .await?;
    if let Some((p, out)) = done {
        send_outcome(w, now, &shared.cat(), &p, &out, true).await?;
    }
    Ok(())
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let now = (shared.clock)();
    match opcode {
        c2s::TITLES => {
            if !rd.done() {
                return bad_layout(w, "Titles").await;
            }
            // Chỉ đọc (dùng được trong trận): `act` để đọc nhân vật trong transaction như ItemDetail.
            if let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? {
                send(w, s2c::TITLES, &titles_body(&p, now)).await?;
            }
        }
        c2s::TITLE_WEAR => {
            let Some(title) = rd.u16().filter(|_| rd.done()) else {
                return bad_layout(w, "TitleWear").await;
            };
            plain(w, shared, conn, peer, |cat, p, out| {
                if title == 0 {
                    titles::unwear(cat, p, now, out)
                } else {
                    titles::wear(cat, p, title.into(), now, out)
                }
            })
            .await?;
        }
        other => return unknown_opcode(w, other).await,
    }
    Ok(())
}

#[cfg(test)]
mod tests {
    use super::*;
    use game_core::model::OwnedTitle;

    fn player(rows: &[(u32, u64)], worn: u32) -> Player {
        let mut p = Player {
            titles: rows
                .iter()
                .map(|&(title, until)| OwnedTitle { title, until })
                .collect(),
            ..Default::default()
        };
        if let Some(r) = rows.iter().find(|r| r.0 == worn) {
            (p.character.title, p.character.title_until) = *r;
        }
        p
    }

    fn fixed() -> u64 {
        1_000
    }

    fn shared() -> Shared {
        Shared::new(Arc::new(game_storage::MemoryStore::default())).with_clock(fixed)
    }

    #[test]
    fn remembers_the_earliest_expiry_and_the_worn_one() {
        let mut conn = Conn::default();
        seen(&mut conn, &player(&[(723, 9_000), (726, 5_000)], 723));
        assert_eq!(
            (conn.titles.next, conn.titles.worn),
            (Some(5_000), Some(9_000))
        );
        seen(&mut conn, &player(&[(726, 5_000)], 0));
        assert_eq!((conn.titles.next, conn.titles.worn), (Some(5_000), None));
        seen(&mut conn, &player(&[], 0));
        assert_eq!((conn.titles.next, conn.titles.worn), (None, None));
        assert!(due(&shared(), &conn).is_none(), "sổ rỗng: không thức dậy");
    }

    #[test]
    fn wakes_at_the_earliest_expiry() {
        let sh = shared();
        let mut conn = Conn::default();
        seen(&mut conn, &player(&[(723, 61_000), (726, 31_000)], 723));
        let wait = due(&sh, &conn)
            .unwrap()
            .saturating_duration_since(Instant::now());
        assert!(
            (Duration::from_secs(29)..=Duration::from_secs(30)).contains(&wait),
            "{wait:?}"
        );
        seen(&mut conn, &player(&[(726, 500)], 726));
        assert!(
            due(&sh, &conn).unwrap() <= Instant::now(),
            "đã quá hạn: thức ngay"
        );
    }

    #[tokio::test]
    async fn nothing_is_sent_before_the_expiry_or_out_of_the_game() {
        let sh = shared();
        let peer: SocketAddr = "127.0.0.1:1".parse().unwrap();
        let mut conn = Conn::default();
        let mut out = Vec::new();
        seen(&mut conn, &player(&[(726, 1_001)], 726));
        watch(&mut out, &sh, &mut conn, peer).await.unwrap();
        assert!(out.is_empty(), "chưa tới hạn");
        // Tới hạn mà chưa vào game (không có nhân vật): bỏ hạn, không gửi gì, không đóng kết nối.
        seen(&mut conn, &player(&[(726, 1_000)], 726));
        watch(&mut out, &sh, &mut conn, peer).await.unwrap();
        assert!(out.is_empty());
        assert!(due(&sh, &conn).is_none());
    }
}
