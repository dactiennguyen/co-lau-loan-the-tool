//! Hiệu ứng có hạn giờ (x2 EXP) hết giữa phiên: gửi lại gói Effects đã bỏ mục hết giờ (danh sách rỗng khi không còn
//! gì), để ngôi sao dưới khung nhân vật tắt mà không cần vào game lại (`docs/rules/items.md#hết-giờ-giữa-phiên`).
//! Server giữ lúc hết hạn mà client đang đếm (mọi lần đổi `exp_x2_until` đều đi qua `act` và có gói Effects đi kèm),
//! router thức dậy đúng lúc đó như chấm đỏ Phúc lợi.

use crate::packets::character::x2_effects_body;
use crate::prelude::*;

#[derive(Default)]
pub(crate) struct Watch {
    /// ms Unix lúc x2 EXP của nhân vật hết hạn; có khi client đang giữ danh sách có x2 (đã gửi lúc vào game hay dùng món).
    until: Option<u64>,
}

/// Lúc vào game và sau mỗi `act`: nhớ hạn x2 EXP đang có (gói Effects của lần đổi đã đi cùng `send_outcome`).
pub(crate) fn seen(conn: &mut Conn, c: &Character, now: u64) {
    conn.effects.until = (c.exp_x2_until > now).then_some(c.exp_x2_until);
}

/// Lúc x2 EXP hết hạn, để router thức dậy gửi.
pub(crate) fn due(conn: &Conn, now: u64) -> Option<Instant> {
    let until = conn.effects.until?;
    Some(Instant::now() + Duration::from_millis(until.saturating_sub(now)))
}

/// Router gọi trước mỗi lần chờ: đã tới hạn thì gửi Effects mới (mục x2 đã bỏ) một lần.
pub(crate) async fn watch<W: AsyncWrite + Unpin>(
    w: &mut W,
    conn: &mut Conn,
    now: u64,
) -> Result<(), String> {
    let Some(until) = conn.effects.until.filter(|&u| now >= u) else {
        return Ok(());
    };
    conn.effects.until = None;
    send(w, s2c::EFFECTS, &x2_effects_body(until.saturating_sub(now))).await
}

#[cfg(test)]
mod tests {
    use super::*;

    fn char_until(until: u64) -> Character {
        Character {
            exp_x2_until: until,
            ..Default::default()
        }
    }

    #[test]
    fn remembers_only_a_running_x2() {
        let mut conn = Conn::default();
        seen(&mut conn, &char_until(5_000), 1_000);
        assert_eq!(conn.effects.until, Some(5_000));
        seen(&mut conn, &char_until(5_000), 5_000);
        assert_eq!(
            conn.effects.until, None,
            "hết đúng lúc: không còn gì để đếm"
        );
        seen(&mut conn, &char_until(0), 1_000);
        assert_eq!(conn.effects.until, None);
        assert!(due(&conn, 1_000).is_none());
    }

    #[test]
    fn wakes_at_the_expiry() {
        let mut conn = Conn::default();
        seen(&mut conn, &char_until(61_000), 1_000);
        let at = due(&conn, 1_000).unwrap();
        let wait = at.saturating_duration_since(Instant::now());
        assert!(
            (Duration::from_secs(59)..=Duration::from_secs(60)).contains(&wait),
            "{wait:?}"
        );
        assert!(
            due(&conn, 90_000).unwrap() <= Instant::now(),
            "đã quá hạn: thức ngay"
        );
    }

    #[tokio::test]
    async fn sends_an_empty_list_once_at_the_expiry() {
        let mut conn = Conn::default();
        seen(&mut conn, &char_until(5_000), 1_000);
        let mut out = Vec::new();
        watch(&mut out, &mut conn, 4_999).await.unwrap();
        assert!(out.is_empty(), "chưa tới hạn");
        watch(&mut out, &mut conn, 5_000).await.unwrap();
        let sent = out.len();
        let f = game_protocol::read_frame(&mut &out[..]).await.unwrap();
        assert_eq!((f.opcode, f.payload), (s2c::EFFECTS, vec![0]));
        watch(&mut out, &mut conn, 9_000).await.unwrap();
        assert_eq!(out.len(), sent, "chỉ gửi một lần");
        assert!(due(&conn, 9_000).is_none());
    }
}
