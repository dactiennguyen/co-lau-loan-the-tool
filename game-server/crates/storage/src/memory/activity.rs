//! Điểm năng động của `MemoryStore`: đếm suất đã dùng từ Phúc lợi của các nhân vật.

use game_core::common::Date;

use super::MemoryStore;
use crate::{ActivityStore, BoxFuture, StoreError};

impl ActivityStore for MemoryStore {
    fn activity_items_used(&self, week: Date, item: u32) -> BoxFuture<'_, Result<u32, StoreError>> {
        let n: u64 = self
            .inner
            .lock()
            .unwrap()
            .welfare
            .values()
            .filter(|w| w.activity.week == Some(week))
            .flat_map(|w| w.activity.items.iter())
            .filter(|&&(i, _)| i == item)
            .map(|&(_, n)| n as u64)
            .sum();
        Box::pin(async move { Ok(n.min(u32::MAX as u64) as u32) })
    }
}
