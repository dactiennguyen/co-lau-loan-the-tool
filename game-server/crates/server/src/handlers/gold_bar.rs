//! Thanh vàng: đổi thưởng khi thanh đầy sau trận thắng quái (`docs/rules/gold-bar.md`).

use game_core::gold_bar;
use game_core::history::{self, Holdings};

use crate::prelude::*;

/// Gọi sau `act` của trận thắng, kể cả trận không cộng điểm nào (thanh còn đầy vì lần đổi trước lỗi, ví đầy hay admin
/// vừa hạ giới hạn): thanh đã đủ điểm thì đổi trong một transaction riêng (khoá dòng nhân vật rồi khoá trạng
/// thái của tài khoản, `GoldBarStore::gold_bar_exchange`), sửa `p` và thêm lời báo vào `out`. Lỗi database thì chỉ ghi
/// log: điểm còn nguyên trong thanh, trận thắng sau đổi tiếp.
pub(crate) async fn settle(
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    p: &mut Player,
    out: &mut Outcome,
) {
    let cat = shared.cat();
    if !gold_bar::due(&cat.gold_bar, &p.character) {
        return;
    }
    let id = p.character.id;
    let at = (shared.clock)();
    let today = game_core::welfare::day_of(at);
    let held = conn.held.take();
    let rules = &cat.gold_bar;
    let mut step = Outcome::default();
    let mut snap: Option<Player> = None;
    // Phần đã đổi ngoài `act` từ trận vừa xong (nguồn của gói đang xử lý), và phần của lần đổi này.
    let (mut outside, mut gained) = (Vec::new(), Vec::new());
    let mut now_held = None;
    let r = shared
        .store
        .gold_bar_exchange(
            id,
            at,
            Box::new(|p, first_day| {
                let start = Holdings::of_player(p);
                if let Some(h) = &held {
                    outside = history::diff(h, &start);
                }
                let done = gold_bar::settle(rules, &mut p.character, first_day, today, &mut step);
                let end = Holdings::of_player(p);
                gained = history::diff(&start, &end);
                now_held = Some(end);
                snap = Some(p.clone());
                done
            }),
        )
        .await;
    let Some(after) = snap.filter(|_| r.is_ok()) else {
        tracing::error!("[{peer}] thanh vàng: không đổi được thưởng: {r:?}");
        conn.held = held;
        return;
    };
    conn.held = now_held;
    shared
        .history
        .items(id, crate::history::source(conn.op), at, outside);
    shared
        .history
        .items(id, crate::history::GOLD_BAR, at, gained);
    tracing::info!(
        "[{peer}] {} thanh vàng: {} → {}",
        after.character.name,
        p.character.gold_bar,
        after.character.gold_bar
    );
    *p = after;
    out.character_changed |= step.character_changed;
    out.notices.extend(step.notices.iter().cloned());
}
