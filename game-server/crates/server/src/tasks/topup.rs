//! Mốc nạp: đợt đã hết thì gửi quà đã đạt mà chưa nhận vào hòm thư (`docs/rules/topup.md#hết-đợt`). Quét lại mỗi lần, nên
//! giao dịch của đợt đã hết được gửi Kim muộn (gán tay, gửi lại) vẫn được trả quà ở lần quét sau.

use game_core::topup;

use crate::prelude::*;
use crate::tasks::spend::notify;

pub const SETTLE_EVERY: Duration = Duration::from_secs(30);

pub(crate) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(SETTLE_EVERY);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        settle(&shared, (shared.clock)()).await;
    }
}

/// Mỗi nhân vật một transaction: đọc lại mốc đã nhận và cấu hình dưới khoá rồi mới gửi thư, nên chạy lại không gửi hai lần,
/// đợt vừa được kéo dài giữa lần quét thì không gửi sớm. Lỗi database thì để lần quét sau. Trả số thư đã gửi.
pub async fn settle(shared: &Shared, now: u64) -> usize {
    let cat = shared.cat();
    let mut sent = 0;
    for o in cat.topup_event.over(now) {
        let needs: Vec<(u32, u64)> = o.milestones.iter().map(|m| (m.id, m.need as u64)).collect();
        let owed = match shared
            .store
            .topup_owed(o.event, o.start, o.end, &needs)
            .await
        {
            Ok(ids) => ids,
            Err(e) => {
                tracing::error!(
                    "mốc nạp: không đọc được người còn quà của đợt {}: {e:?}",
                    o.event
                );
                continue;
            }
        };
        for (id, total) in owed {
            let mut keys = Vec::new();
            let r = shared
                .store
                .update_player(
                    id,
                    Box::new(|p| {
                        let cat = shared.cat();
                        // Cấu hình đọc lại dưới khoá: đợt vừa được kéo dài hay vừa bị bỏ khỏi danh sách thì không gửi.
                        if let Some(o) = cat
                            .topup_event
                            .over(now)
                            .iter()
                            .find(|x| x.event == o.event)
                        {
                            topup::settle(&cat, p, o, total, now, crate::text::translate());
                        }
                        keys = p.outbox.iter().filter_map(|q| q.mail.key.clone()).collect();
                    }),
                )
                .await;
            if let Err(e) = r {
                tracing::error!("mốc nạp: không gửi được quà cho nhân vật {id}: {e:?}");
                continue;
            }
            sent += keys.len();
            notify(shared, id, &keys).await;
        }
    }
    if sent > 0 {
        tracing::info!("mốc nạp: đã gửi {sent} thư quà chưa nhận của đợt đã hết");
    }
    sent
}
