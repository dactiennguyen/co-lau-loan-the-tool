//! Mốc tiêu Kim của `MemoryStore`: đọc từ Phúc lợi của các nhân vật.

use super::MemoryStore;
use crate::{BoxFuture, SpendNeed, SpendStats, SpendStore, StoreError};

impl SpendStore for MemoryStore {
    fn spend_owed<'a>(
        &'a self,
        event: u64,
        needs: &'a [SpendNeed],
    ) -> BoxFuture<'a, Result<Vec<i64>, StoreError>> {
        let m = self.inner.lock().unwrap();
        let mut ids: Vec<i64> = m
            .welfare
            .iter()
            .map(|(id, w)| (*id, &w.spend))
            .filter(|(_, s)| event > 0 && s.event == event)
            .filter(|(_, s)| {
                needs
                    .iter()
                    .any(|(id, need)| *need <= s.total && !s.claimed.contains(id))
            })
            .map(|(id, _)| id)
            .collect();
        ids.sort_unstable();
        Box::pin(async move { Ok(ids) })
    }

    fn spend_stats<'a>(
        &'a self,
        event: u64,
        needs: &'a [SpendNeed],
        top: u32,
    ) -> BoxFuture<'a, Result<SpendStats, StoreError>> {
        let m = self.inner.lock().unwrap();
        let rows: Vec<_> = m
            .welfare
            .iter()
            .filter(|(_, w)| event > 0 && w.spend.event == event)
            .map(|(id, w)| (*id, &w.spend))
            .collect();
        let name = |id: i64| {
            m.characters
                .iter()
                .find(|c| c.id == id)
                .map_or_else(String::new, |c| c.name.clone())
        };
        let mut list: Vec<(i64, String, u64, u32)> = rows
            .iter()
            .map(|(id, s)| (*id, name(*id), s.total, s.claimed.len() as u32))
            .collect();
        list.sort_by_key(|r| (std::cmp::Reverse(r.2), r.0));
        list.truncate(top as usize);
        let out = SpendStats {
            players: rows.len() as u64,
            total: rows.iter().map(|(_, s)| s.total).sum(),
            milestones: needs
                .iter()
                .map(|(id, need)| {
                    (
                        rows.iter().filter(|(_, s)| s.total >= *need).count() as u64,
                        rows.iter().filter(|(_, s)| s.claimed.contains(id)).count() as u64,
                    )
                })
                .collect(),
            top: list,
        };
        Box::pin(async move { Ok(out) })
    }
}
