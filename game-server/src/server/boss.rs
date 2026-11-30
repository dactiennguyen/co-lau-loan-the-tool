//! Boss thế giới nhiều người trên server (luật ở `crate::boss`): đồng hồ của boss (xuất hiện, tẩu thoát, phát máu
//! chung theo nhịp, gửi thư quà), chờ phiên hết trên từng kết nối, bảng công trạng. Trận với boss
//! nối ở `fight.rs` (`boss_sync`, `boss_hit`, `boss_over`).
//!
//! Máu chung, bảng kết quả và quà đi qua kênh của `presence` (`Presence::send_to`), như gói của người khác: không ai
//! phải chờ ai. Khoá của boss có thể giữ khi đẩy gói vào kênh (để các lần phát máu đúng thứ tự), không bao giờ giữ
//! qua `.await`; `presence` không bao giờ lấy khoá của boss, nên không có vòng khoá.

use tokio::sync::watch;

use super::*;
use crate::boss::{self as wb, Award, End, Event, Pool, Snapshot};

/// Nhịp đồng hồ của boss thế giới.
pub const TICK: Duration = Duration::from_millis(100);

/// Kết nối đã vào đánh phiên `session` của boss `spawn`: chờ phiên đó hết (`ended`).
pub(super) struct Link {
    pub spawn: u32,
    pub session: u32,
    rx: watch::Receiver<u32>,
}

pub(super) fn link(shared: &Shared, spawn: u32, session: u32) -> Option<Link> {
    let rx = shared.bosses.get(spawn)?.subscribe();
    Some(Link { spawn, session, rx })
}

/// Xong khi phiên của `link` đã hết (boss chết, tẩu thoát). Không có phiên nào thì chờ mãi.
pub(super) async fn ended(link: &mut Option<Link>) {
    let Some(l) = link.as_mut() else {
        return std::future::pending().await;
    };
    loop {
        if *l.rx.borrow_and_update() >= l.session {
            return;
        }
        if l.rx.changed().await.is_err() {
            return std::future::pending().await;
        }
    }
}

/// Tên boss và bản đồ của spawn.
fn names(cat: &Catalog, spawn: u32) -> (String, u16, String) {
    let sp = cat.spawn(spawn);
    let boss = sp
        .and_then(|s| cat.mob(s.mob))
        .map_or_else(|| format!("Boss {spawn}"), |m| m.name.clone());
    let map = sp.map_or(0, |s| s.map);
    (boss, map, cat.map_name(map))
}

/// Phát máu chung cho mọi người đã vào đánh phiên (gọi khi đang giữ khoá của boss).
pub(super) fn push_hp(shared: &Shared, pool: &Pool, spawn: u32, s: &Snapshot) {
    shared
        .presence
        .send_to(&pool.recipients(), s2c::BOSS_HP, &wb::hp_body(spawn, s));
}

/// Đồng hồ của mọi boss thế giới, chạy suốt đời server (`serve`).
pub(super) async fn run(shared: Shared) {
    let spawns = shared.bosses.spawns();
    if spawns.is_empty() {
        return;
    }
    let mut every = tokio::time::interval(TICK);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        let now = inventory::now_ms();
        for &spawn in &spawns {
            let (events, due) = {
                let Some(mut pool) = shared.bosses.get(spawn) else {
                    continue;
                };
                let (events, snap) = pool.tick(now);
                if let Some(s) = snap {
                    push_hp(&shared, &pool, spawn, &s);
                }
                // Phiên vừa hết: mỗi người đã đánh nhận bảng kết quả của mình (như "Kết quả Bạch Hổ").
                if events.iter().any(|e| matches!(e, Event::Ended { .. })) {
                    for id in pool.recipients() {
                        let body = wb::board_body(&pool.board(spawn, id));
                        shared.presence.send_to(&[id], s2c::BOSS_BOARD, &body);
                    }
                }
                (events, pool.due_payouts(now))
            };
            for ev in events {
                announce(&shared, spawn, &ev);
            }
            for (session, id, award) in due {
                pay(&shared, spawn, session, id, award).await;
            }
        }
    }
}

/// Báo mọi người (tin của server) và gửi lại Mobs cho người ở bản đồ của boss. Chữ theo `s2c/45` của game gốc
/// (BH2); câu tẩu thoát là [Đoán].
fn announce(shared: &Shared, spawn: u32, ev: &Event) {
    let cat = &shared.catalog;
    let (boss, map, map_name) = names(cat, spawn);
    let text = match ev {
        Event::Opened { .. } => format!("{boss} đã phá vỡ Phong Ấn, đang ẩn náu tại {map_name}"),
        Event::Ended {
            end: End::Killed,
            killer,
            leaders,
            ..
        } => {
            let mut t = format!(
                "{boss} vừa bị tiêu diệt bởi @{}",
                killer.as_deref().unwrap_or("?")
            );
            if !leaders.is_empty() {
                let l: Vec<String> = leaders
                    .iter()
                    .map(|(name, tier)| format!("@{name} ({tier})"))
                    .collect();
                t.push_str(&format!(", công lớn thuộc về {}", l.join(" và ")));
            }
            t.push_str(". Xem kết quả ở bảng công trạng");
            t
        }
        Event::Ended {
            end: End::Escaped, ..
        } => format!("{boss} đã tẩu thoát khỏi {map_name}"),
    };
    shared.presence.announce(&text);
    shared
        .presence
        .send_on_map(map, s2c::MOBS, &fight::mobs_body(shared, map));
}

/// BossReward cho quà `award` đã trao.
pub(super) fn reward_body(cat: &Catalog, spawn: u32, award: &Award, lines: &[String]) -> Vec<u8> {
    wb::reward_body(spawn, &names(cat, spawn).0, &award.titles, lines)
}

/// Gửi quà `award` của nhân vật `id` bằng thư: mỗi phần quà (tham gia, top, kết liễu) một thư của Hệ Thống, dù
/// người đó đang online hay không. Mỗi thư có khoá chống trùng (boss, lúc mở phiên, loại quà): lỗi database thì trả
/// lại cả phần quà để thử lại sau `PAYOUT_RETRY_MS`, thư đã gửi được thì lần sau không gửi lại, nên không mất, không
/// đôi. Đang online thì nhận BossReward (tóm tắt), rồi mỗi thư mới một MailNew, MailUnread và Notice
/// "Quà tham gia … đã gửi vào hộp thư" (như `s2c/1222`, `s2c/1256` của game gốc).
async fn pay(shared: &Shared, spawn: u32, session: u32, id: i64, award: Award) {
    let cat = shared.catalog.clone();
    let boss = names(&cat, spawn).0;
    let now = inventory::now_ms();
    let mut sent = Vec::new();
    for g in &award.gifts {
        let m = g.mail(&cat, spawn, &boss, award.started);
        match shared.store.send_mail(id, m, now).await {
            Ok(Some(m)) => sent.push(m),
            Ok(None) => {}
            Err(e) => {
                eprintln!(
                    "không gửi được thư quà boss (spawn {spawn}, phiên {session}) cho {id}: {e:?}; thử lại sau"
                );
                if let Some(mut pool) = shared.bosses.get(spawn) {
                    let at = now + crate::boss::PAYOUT_RETRY_MS;
                    pool.retry_at(session, id, award.clone(), at);
                }
                // Thư đã gửi trong lần này vẫn báo cho người chơi.
                break;
            }
        }
    }
    let pr = &shared.presence;
    if sent.is_empty() || !pr.is_online(id) {
        return;
    }
    let lines = award.prize.lines(&cat);
    pr.send_to(
        &[id],
        s2c::BOSS_REWARD,
        &reward_body(&cat, spawn, &award, &lines),
    );
    for m in &sent {
        super::mail::push(shared, id, m);
        let text = format!("{} đã gửi vào hộp thư", m.title);
        pr.send_to(&[id], s2c::NOTICE, &Writer::new().str(&text).into_bytes());
    }
}

/// BossBoard: bảng công trạng của boss `spawn` như nhân vật này thấy.
pub(super) async fn board<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    spawn: u32,
) -> Result<(), String> {
    let id = conn.character_id.unwrap_or(0);
    let body = {
        let Some(mut pool) = shared.bosses.get(spawn) else {
            return notice(w, &format!("Không có boss thế giới {spawn}")).await;
        };
        pool.advance(inventory::now_ms());
        wb::board_body(&pool.board(spawn, id))
    };
    send(w, s2c::BOSS_BOARD, &body).await
}

/// "21:00" (giờ Việt Nam) của mốc `ms` Unix.
pub(super) fn clock_vn(ms: u64) -> String {
    let m = (ms / 60_000 + 7 * 60) % (24 * 60);
    format!("{:02}:{:02}", m / 60, m % 60)
}
