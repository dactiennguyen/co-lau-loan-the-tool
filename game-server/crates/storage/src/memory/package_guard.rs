//! App nguy hiểm của `MemoryStore` (`crate::package_guard`); khoá riêng, không giữ cùng khoá khác.

use game_core::package_guard::PackageHit;

use super::MemoryStore;
use crate::package_guard::matches;
use crate::{BoxFuture, PackageHitFilter, PackageHitStore, StoreError};

impl PackageHitStore for MemoryStore {
    fn package_hit_save<'a>(
        &'a self,
        hit: &'a PackageHit,
        bump: bool,
        now: u64,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        let mut all = self.package_hits.lock().unwrap();
        let old = all.get(&hit.device_key);
        let rec = PackageHit {
            username: if hit.username.is_empty() {
                old.map(|o| o.username.clone()).unwrap_or_default()
            } else {
                hit.username.clone()
            },
            first_at: old.map_or(now, |o| o.first_at),
            at: now,
            hits: old.map_or(0, |o| o.hits).saturating_add(bump as u32),
            ..hit.clone()
        };
        all.insert(hit.device_key.clone(), rec);
        Box::pin(async { Ok(()) })
    }

    fn package_hits<'a>(
        &'a self,
        filter: &'a PackageHitFilter,
    ) -> BoxFuture<'a, Result<(Vec<PackageHit>, u64), StoreError>> {
        let query = filter.query.trim().to_lowercase();
        let mut rows: Vec<PackageHit> = self
            .package_hits
            .lock()
            .unwrap()
            .values()
            .filter(|h| filter.blocked.is_none_or(|b| h.blocked == b))
            .filter(|h| matches(h, &query))
            .cloned()
            .collect();
        rows.sort_by(|a, b| {
            b.at.cmp(&a.at)
                .then_with(|| a.device_key.cmp(&b.device_key))
        });
        let total = rows.len() as u64;
        let page = rows
            .into_iter()
            .skip(filter.offset as usize)
            .take(filter.limit.min(crate::PACKAGE_HITS_PAGE_MAX) as usize)
            .collect();
        Box::pin(async move { Ok((page, total)) })
    }
}
