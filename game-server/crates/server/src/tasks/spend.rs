//! Mốc tiêu Kim: đợt đã hết thì gửi quà đã đạt mà chưa nhận vào hòm thư (`docs/rules/spend.md#hết-đợt`).

use game_core::spend;

use crate::handlers::mail::push;
use crate::prelude::*;

pub const SETTLE_EVERY: Duration = Duration::from_secs(30);

pub(crate) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(SETTLE_EVERY);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        settle(&shared, (shared.clock)()).await;
    }
}

/// Báo các thư quà vừa lưu cho người chơi đang online.
pub(crate) async fn notify(shared: &Shared, id: i64, keys: &[String]) {
    for key in keys {
        if let Ok(Some(m)) = shared.store.mail_by_key(id, key).await {
            push(shared, id, &m);
        }
    }
}

/// Mỗi nhân vật một transaction: đọc lại số đã tiêu và cấu hình dưới khoá rồi mới gửi thư, nên chạy lại không gửi hai lần,
/// đợt vừa được kéo dài giữa lần quét thì không gửi sớm. Lỗi database thì để lần quét sau. Trả số thư đã gửi.
pub async fn settle(shared: &Shared, now: u64) -> usize {
    let cat = shared.cat();
    let mut sent = 0;
    for (event, milestones) in cat.spend_event.over(now) {
        let needs: Vec<(u32, u64)> = milestones.iter().map(|m| (m.id, m.need as u64)).collect();
        let owed = match shared.store.spend_owed(event, &needs).await {
            Ok(ids) => ids,
            Err(e) => {
                tracing::error!(
                    "mốc tiêu Kim: không đọc được người còn quà của đợt {event}: {e:?}"
                );
                continue;
            }
        };
        for id in owed {
            let mut keys = Vec::new();
            let r = shared
                .store
                .update_player(
                    id,
                    Box::new(|p| {
                        spend::settle(&shared.cat(), p, now, crate::text::translate());
                        keys = p.outbox.iter().filter_map(|q| q.mail.key.clone()).collect();
                    }),
                )
                .await;
            if let Err(e) = r {
                tracing::error!("mốc tiêu Kim: không gửi được quà cho nhân vật {id}: {e:?}");
                continue;
            }
            sent += keys.len();
            notify(shared, id, &keys).await;
        }
    }
    if sent > 0 {
        tracing::info!("mốc tiêu Kim: đã gửi {sent} thư quà chưa nhận của đợt đã hết");
    }
    sent
}
