//! Sự kiện Noel: hết ngày thu dọn thì gửi quà mốc đã đạt mà chưa nhận vào hòm thư (`docs/rules/snow.md#hết-đợt`).

use std::collections::HashMap;

use game_core::lucky::Milestone;
use game_core::snow;
use game_storage::SnowNeeds;

use super::spend::{notify, SETTLE_EVERY};
use crate::prelude::*;

/// Đợt đã trả hết quà vẫn còn trong cấu hình rất lâu: sau chừng này lần quét liền không còn ai thì chỉ hỏi lại thưa.
const QUIET_AFTER: u32 = 10;
/// Cứ chừng này lần quét mới hỏi database một lần (một giờ).
const QUIET_EVERY: u32 = 120;

/// Số lần quét liền không còn ai để trả, theo mã đợt.
#[derive(Default)]
struct Quiet(HashMap<u64, u32>);

impl Quiet {
    /// Lần quét này có hỏi database về đợt `event` không.
    fn due(&mut self, event: u64) -> bool {
        let n = self.0.entry(event).or_default();
        let due = *n < QUIET_AFTER || n.is_multiple_of(QUIET_EVERY);
        if !due {
            *n += 1;
        }
        due
    }

    /// Kết quả của lần hỏi: còn ai (hay lỗi) thì quét đều trở lại.
    fn asked(&mut self, event: u64, empty: bool) {
        let n = self.0.entry(event).or_default();
        *n = if empty { n.wrapping_add(1) } else { 0 };
    }
}

pub(crate) async fn run(shared: Shared) {
    let mut quiet = Quiet::default();
    let mut every = tokio::time::interval(SETTLE_EVERY);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        sweep(&shared, (shared.clock)(), &mut quiet).await;
    }
}

/// Hai bảng mốc của một đợt để hỏi database.
pub fn needs([boxes, build]: snow::Tables<'_>) -> SnowNeeds {
    let list = |rows: &[Milestone]| rows.iter().map(|m| (m.id, m.need, m.item)).collect();
    SnowNeeds {
        boxes: list(boxes),
        build: list(build),
    }
}

/// Như `tasks::spend::settle`: mỗi nhân vật một transaction, đọc lại số đếm và cấu hình dưới khoá nên chạy lại không gửi hai
/// lần. Trả số thư đã gửi.
pub async fn settle(shared: &Shared, now: u64) -> usize {
    sweep(shared, now, &mut Quiet::default()).await
}

async fn sweep(shared: &Shared, now: u64, quiet: &mut Quiet) -> usize {
    let cat = shared.cat();
    let over = cat.snow_event.over(now);
    // Đợt được kéo dài hay mở lại thì quét đều từ đầu khi nó hết lần sau.
    quiet
        .0
        .retain(|event, _| over.iter().any(|(e, ..)| e == event));
    let mut sent = 0;
    for (event, _, tables) in over {
        if !quiet.due(event) {
            continue;
        }
        let owed = match shared.store.snow_owed(event, &needs(tables)).await {
            Ok(ids) => {
                quiet.asked(event, ids.is_empty());
                ids
            }
            Err(e) => {
                tracing::error!(
                    "sự kiện Noel: không đọc được người còn quà của đợt {event}: {e:?}"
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
                        snow::settle(&shared.cat(), p, now, crate::text::translate());
                        keys = p.outbox.iter().filter_map(|q| q.mail.key.clone()).collect();
                    }),
                )
                .await;
            if let Err(e) = r {
                tracing::error!("sự kiện Noel: không gửi được quà cho nhân vật {id}: {e:?}");
                continue;
            }
            sent += keys.len();
            notify(shared, id, &keys).await;
        }
    }
    if sent > 0 {
        tracing::info!("sự kiện Noel: đã gửi {sent} thư quà chưa nhận của đợt đã hết");
    }
    sent
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_paid_event_is_asked_about_once_an_hour() {
        let mut quiet = Quiet::default();
        let mut scan = |empty: bool| {
            let due = quiet.due(7);
            if due {
                quiet.asked(7, empty);
            }
            due
        };
        assert!((0..QUIET_AFTER).all(|_| scan(true)));
        let day = 24 * QUIET_EVERY;
        assert_eq!((0..day).filter(|_| scan(true)).count(), 24);
        while !scan(false) {}
        assert!(scan(true), "còn người để trả thì quét đều trở lại");
    }
}
