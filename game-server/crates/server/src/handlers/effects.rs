//! Hiệu ứng có hạn giờ (x2 EXP, khoá EXP của Ẩn Binh Phù) hết giữa phiên: gửi lại gói Effects đã bỏ mục hết giờ (danh
//! sách rỗng khi không còn gì), để ngôi sao dưới khung nhân vật tắt mà không cần vào game lại
//! (`docs/rules/items.md#hết-giờ-giữa-phiên`). Server giữ lúc hết hạn mà client đang đếm (mọi lần đổi `exp_x2_until`,
//! `exp_lock_until` đều đi qua `act` và có gói Effects đi kèm), router thức dậy đúng lúc đó như chấm đỏ Phúc lợi.

use crate::packets::character::timed_effects_body;
use crate::prelude::*;

#[derive(Default)]
pub(crate) struct Watch {
    /// ms Unix lúc x2 EXP, khoá EXP của nhân vật hết hạn; có khi client đang giữ danh sách có mục đó (đã gửi lúc vào game
    /// hay dùng món).
    x2: Option<u64>,
    lock: Option<u64>,
}

impl Watch {
    fn next(&self) -> Option<u64> {
        self.x2.into_iter().chain(self.lock).min()
    }
}

/// Lúc vào game và sau mỗi `act`: nhớ hạn đang có (gói Effects của lần đổi đã đi cùng `send_outcome`).
pub(crate) fn seen(conn: &mut Conn, c: &Character, now: u64) {
    let running = |until: u64| (until > now).then_some(until);
    conn.effects.x2 = running(c.exp_x2_until);
    conn.effects.lock = running(c.exp_lock_until);
}

/// Lúc hiệu ứng gần nhất hết hạn, để router thức dậy gửi.
pub(crate) fn due(conn: &Conn, now: u64) -> Option<Instant> {
    let until = conn.effects.next()?;
    Some(Instant::now() + Duration::from_millis(until.saturating_sub(now)))
}

/// Router gọi trước mỗi lần chờ: có hiệu ứng tới hạn thì gửi Effects mới (đã bỏ mục đó) một lần.
pub(crate) async fn watch<W: AsyncWrite + Unpin>(
    w: &mut W,
    conn: &mut Conn,
    now: u64,
) -> SessionResult {
    if conn.effects.next().is_none_or(|until| now < until) {
        return Ok(());
    }
    let e = &mut conn.effects;
    e.x2 = e.x2.filter(|&u| u > now);
    e.lock = e.lock.filter(|&u| u > now);
    let left = |until: Option<u64>| until.map_or(0, |u| u - now);
    send(
        w,
        s2c::EFFECTS,
        &timed_effects_body(left(e.x2), left(e.lock)),
    )
    .await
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
        assert_eq!(conn.effects.x2, Some(5_000));
        seen(&mut conn, &char_until(5_000), 5_000);
        assert_eq!(conn.effects.x2, None, "hết đúng lúc: không còn gì để đếm");
        seen(&mut conn, &char_until(0), 1_000);
        assert_eq!(conn.effects.x2, None);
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

    /// x2 và khoá EXP cùng chạy: mục hết trước bỏ trước, mục còn lại gửi kèm giờ còn lại của nó.
    #[tokio::test]
    async fn each_effect_leaves_the_list_at_its_own_expiry() {
        let mut conn = Conn::default();
        let c = Character {
            exp_x2_until: 5_000,
            exp_lock_until: 9_000,
            ..Default::default()
        };
        seen(&mut conn, &c, 1_000);
        let mut out = Vec::new();
        watch(&mut out, &mut conn, 5_000).await.unwrap();
        let f = game_protocol::read_frame(&mut &out[..]).await.unwrap();
        assert_eq!(f.payload, timed_effects_body(0, 4_000));
        out.clear();
        watch(&mut out, &mut conn, 8_999).await.unwrap();
        assert!(out.is_empty(), "khoá EXP chưa tới hạn");
        watch(&mut out, &mut conn, 9_000).await.unwrap();
        let f = game_protocol::read_frame(&mut &out[..]).await.unwrap();
        assert_eq!(f.payload, vec![0]);
        assert!(due(&conn, 9_000).is_none());
    }
}
