//! Mốc nạp của `MemoryStore`: tổng từ các giao dịch, mốc đã nhận từ Phúc lợi của các nhân vật.

use std::collections::BTreeMap;

use super::MemoryStore;
use crate::{BoxFuture, SpendNeed, StoreError, TopupStore};

impl TopupStore for MemoryStore {
    fn topup_owed<'a>(
        &'a self,
        event: u64,
        from: u64,
        to: u64,
        needs: &'a [SpendNeed],
    ) -> BoxFuture<'a, Result<Vec<(i64, u64)>, StoreError>> {
        let mut sums: BTreeMap<String, u64> = BTreeMap::new();
        for d in self
            .credited_between(from, to)
            .iter()
            .filter(|d| d.incoming)
        {
            if let Some(u) = &d.username {
                *sums.entry(u.clone()).or_default() += d.amount;
            }
        }
        let m = self.inner.lock().unwrap();
        let mut out: Vec<(i64, u64)> = m
            .characters
            .iter()
            .filter_map(|c| Some((c.id, *sums.get(&c.username)?)))
            .filter(|&(id, total)| {
                let claimed = m
                    .welfare
                    .get(&id)
                    .map(|w| &w.topup.claimed[..])
                    .unwrap_or(&[]);
                needs
                    .iter()
                    .any(|&(n, need)| need <= total && !claimed.contains(&(event, n)))
            })
            .collect();
        out.sort_unstable();
        Box::pin(async move { Ok(out) })
    }
}
