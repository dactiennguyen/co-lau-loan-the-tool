//! Phần lịch sử trận và đồ của `MemoryStore` (`crate::history`).

use std::collections::BTreeMap;

use super::MemoryStore;
use crate::history::*;
use crate::{BoxFuture, StoreError};

#[derive(Default)]
pub(crate) struct MemoryHistory {
    battles: Vec<BattleRow>,
    items: Vec<ItemRow>,
}

fn page<T: Clone>(all: Vec<&T>, limit: usize, offset: usize) -> HistoryPage<T> {
    HistoryPage {
        total: all.len() as u64,
        rows: all
            .into_iter()
            .skip(offset)
            .take(limit.min(HISTORY_PAGE_MAX))
            .cloned()
            .collect(),
    }
}

impl HistoryStore for MemoryStore {
    fn history_write(
        &self,
        battles: Vec<BattleRow>,
        items: Vec<ItemRow>,
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut h = self.history.lock().unwrap();
        for mut b in battles {
            b.id = h.battles.len() as u64 + 1;
            h.battles.push(b);
        }
        for mut i in items {
            i.id = h.items.len() as u64 + 1;
            h.items.push(i);
        }
        Box::pin(async { Ok(()) })
    }

    fn battle_log(
        &self,
        character_id: i64,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage<BattleRow>, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut all: Vec<&BattleRow> = h
            .battles
            .iter()
            .filter(|b| b.character_id == character_id)
            .collect();
        // Như PostgreSQL: mới nhất trước theo `at`, rồi `id`.
        all.sort_by(|a, b| (b.at, b.id).cmp(&(a.at, a.id)));
        let p = page(all, limit, offset);
        Box::pin(async move { Ok(p) })
    }

    fn item_log<'a>(
        &'a self,
        character_id: i64,
        source: Option<&'a str>,
        item: Option<u32>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ItemRow>, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut all: Vec<&ItemRow> = h
            .items
            .iter()
            .filter(|i| i.character_id == character_id)
            .filter(|i| source.is_none_or(|s| i.source == s))
            .filter(|i| item.is_none_or(|id| i.item_id == id))
            .collect();
        all.sort_by(|a, b| (b.at, b.id).cmp(&(a.at, a.id)));
        let p = page(all, limit, offset);
        Box::pin(async move { Ok(p) })
    }

    fn drop_stats(&self, since: u64) -> BoxFuture<'_, Result<Vec<DropStat>, StoreError>> {
        let h = self.history.lock().unwrap();
        // (quái, % rơi, % Xu khóa) → (số trận, món → (tổng, tổng bình phương, số trận có)).
        type Items = BTreeMap<u32, (u64, u64, u64)>;
        let mut groups: BTreeMap<(u32, u32, u32), (u64, Items)> = BTreeMap::new();
        for b in h
            .battles
            .iter()
            .filter(|b| b.at >= since && b.result == RESULT_WON && b.rolled)
        {
            let g = groups
                .entry((b.mob_id, b.drop_percent, b.xu_khoa_percent))
                .or_default();
            g.0 += 1;
            let mut per: BTreeMap<u32, u64> = BTreeMap::new();
            for d in &b.drops {
                *per.entry(d.item).or_default() += d.qty as u64;
            }
            for (item, q) in per {
                let e = g.1.entry(item).or_default();
                e.0 += q;
                e.1 += q * q;
                e.2 += 1;
            }
        }
        let out = groups
            .into_iter()
            .map(
                |((mob_id, drop_percent, xu_khoa_percent), (battles, items))| DropStat {
                    mob_id,
                    drop_percent,
                    xu_khoa_percent,
                    battles,
                    items: items
                        .into_iter()
                        .map(|(item_id, (sum, sum_sq, hits))| ItemStat {
                            item_id,
                            sum,
                            sum_sq,
                            hits,
                        })
                        .collect(),
                },
            )
            .collect();
        Box::pin(async move { Ok(out) })
    }

    fn history_prune(&self, before: u64) -> BoxFuture<'_, Result<(u64, u64), StoreError>> {
        let mut h = self.history.lock().unwrap();
        let (b, i) = (h.battles.len(), h.items.len());
        h.battles.retain(|r| r.at >= before);
        h.items.retain(|r| r.at >= before);
        let n = ((b - h.battles.len()) as u64, (i - h.items.len()) as u64);
        Box::pin(async move { Ok(n) })
    }
}
