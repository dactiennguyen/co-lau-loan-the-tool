//! Ghi lịch sử (`crate::history`: trận, đồ, đập mở, đăng nhập, nhật ký): gom tối đa `BATCH` dòng hay `FLUSH_EVERY` rồi
//! ghi một lần; mỗi ngày xoá dòng cũ hơn `GAME_LOG_DAYS` ngày (mặc định 60).

use crate::history::Entry;
use crate::prelude::*;

pub const BATCH: usize = 200;
pub const FLUSH_EVERY: Duration = Duration::from_secs(1);
pub const PRUNE_EVERY: Duration = Duration::from_secs(24 * 3600);
pub const DEFAULT_DAYS: u64 = 60;

/// `GAME_LOG_DAYS` (≥ 1), không đặt hay sai thì 60.
pub fn days() -> u64 {
    std::env::var("GAME_LOG_DAYS")
        .ok()
        .and_then(|v| v.trim().parse::<u64>().ok())
        .filter(|&d| d >= 1)
        .unwrap_or(DEFAULT_DAYS)
}

pub(crate) async fn run(shared: Shared) {
    let Some(mut rx) = shared.history.take_receiver() else {
        return;
    };
    let keep_ms = days() * 24 * 3_600_000;
    let mut prune = tokio::time::interval(PRUNE_EVERY);
    prune.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        tokio::select! {
            got = rx.recv() => {
                let Some(first) = got else { return };
                let mut batch = vec![first];
                let mut rows = batch[0].rows();
                let until = tokio::time::Instant::now() + FLUSH_EVERY;
                while rows < BATCH {
                    match tokio::time::timeout_at(until, rx.recv()).await {
                        Ok(Some(e)) => {
                            rows += e.rows();
                            batch.push(e);
                        }
                        Ok(None) | Err(_) => break,
                    }
                }
                write(&shared, batch).await;
            }
            _ = prune.tick() => {
                let before = (shared.clock)().saturating_sub(keep_ms);
                match shared.store.history_prune(before).await {
                    Ok(n) if n.total() == 0 => {}
                    Ok(n) => tracing::info!(
                        "lịch sử: xoá {} trận, {} dòng đồ, {} đập mở, {} đăng nhập, {} nhật ký cũ hơn {} ngày",
                        n.battles, n.items, n.actions, n.logins, n.journal, keep_ms / 86_400_000
                    ),
                    Err(e) => tracing::error!("lịch sử: không dọn được: {e:?}"),
                }
            }
        }
    }
}

async fn write(shared: &Shared, batch: Vec<Entry>) {
    let mut b = game_storage::HistoryBatch::default();
    for e in batch {
        match e {
            Entry::Battle(r) => b.battles.push(r),
            Entry::Items(v) => b.items.extend(v),
            Entry::Action(r) => b.actions.push(r),
            Entry::Login(r) => b.logins.push(r),
            Entry::LoginUpdate(u) => b.login_updates.push(u),
            Entry::Journal(v) => b.journal.extend(v),
        }
    }
    let n = b.rows() as u64;
    match shared.store.history_write(b).await {
        Ok(()) => shared.history.wrote(n),
        Err(e) => {
            shared.history.lost(n);
            tracing::error!("lịch sử: không ghi được {n} dòng: {e:?}");
        }
    }
}
