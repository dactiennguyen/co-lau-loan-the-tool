//! Thống kê của `MemoryStore` (`crate::stats`): cùng kết quả với PostgreSQL. Mỗi khoá giữ riêng, không lồng nhau.

use std::collections::BTreeMap;

use game_core::wallet::Currency;

use super::market::SOLD;
use super::MemoryStore;
use crate::stats::*;
use crate::{vn_bucket, vn_day, BoxFuture, StoreError};

impl StatsStore for MemoryStore {
    fn economy(
        &self,
        item_id: u32,
        since: u64,
        top: usize,
    ) -> BoxFuture<'_, Result<Economy, StoreError>> {
        let (flows, holders, battle_xu) = {
            let h = self.history.lock().unwrap();
            let mut flows: BTreeMap<(i64, String), (u64, u64)> = BTreeMap::new();
            let mut holders: BTreeMap<i64, (u64, u64)> = BTreeMap::new();
            for r in h
                .items
                .iter()
                .filter(|r| r.at >= since && r.item_id == item_id)
            {
                let (plus, minus) = if r.qty >= 0 {
                    (r.qty as u64, 0)
                } else {
                    (0, r.qty.unsigned_abs())
                };
                let f = flows.entry((vn_day(r.at), r.source.clone())).or_default();
                (f.0, f.1) = (f.0 + plus, f.1 + minus);
                let p = holders.entry(r.character_id).or_default();
                (p.0, p.1) = (p.0 + plus, p.1 + minus);
            }
            let mut battle_xu: BTreeMap<i64, u64> = BTreeMap::new();
            // Mọi trận có Xu (như PostgreSQL: cộng cột `xu` của mọi dòng), không chỉ trận thắng.
            for b in h.battles.iter().filter(|b| b.at >= since && b.xu > 0) {
                *battle_xu.entry(vn_day(b.at)).or_default() += b.xu;
            }
            (flows, holders, battle_xu)
        };
        let names = self.names();
        let mut all: Vec<MoneyHolder> = holders
            .into_iter()
            .map(|(id, (created, destroyed))| MoneyHolder {
                character_id: id,
                name: names.get(&id).cloned().unwrap_or_default(),
                created,
                destroyed,
            })
            .collect();
        all.sort_by_key(|h| (std::cmp::Reverse(h.net()), h.character_id));
        let gainers = all
            .iter()
            .filter(|h| h.net() > 0)
            .take(top)
            .cloned()
            .collect();
        all.sort_by_key(|h| (h.net(), h.character_id));
        let losers = all
            .iter()
            .filter(|h| h.net() < 0)
            .take(top)
            .cloned()
            .collect();
        let e = Economy {
            flows: flows
                .into_iter()
                .map(|((day, source), (created, destroyed))| MoneyFlow {
                    day,
                    source,
                    created,
                    destroyed,
                })
                .collect(),
            gainers,
            losers,
            battle_xu: battle_xu.into_iter().collect(),
        };
        Box::pin(async move { Ok(e) })
    }

    fn player_flows(
        &self,
        character_id: i64,
        from: u64,
        to: u64,
        bucket_ms: u64,
    ) -> BoxFuture<'_, Result<PlayerFlows, StoreError>> {
        let h = self.history.lock().unwrap();
        let mine = |id: i64, at: u64| id == character_id && at >= from && at < to;
        let mut flows: BTreeMap<(i64, u32, String), (u64, u64)> = BTreeMap::new();
        for r in h.items.iter().filter(|r| mine(r.character_id, r.at)) {
            let f = flows
                .entry((vn_bucket(r.at, bucket_ms), r.item_id, r.source.clone()))
                .or_default();
            if r.qty >= 0 {
                f.0 += r.qty as u64;
            } else {
                f.1 += r.qty.unsigned_abs();
            }
        }
        let mut battles: BTreeMap<i64, PlayerBattles> = BTreeMap::new();
        for b in h.battles.iter().filter(|b| mine(b.character_id, b.at)) {
            let bucket = vn_bucket(b.at, bucket_ms);
            let s = battles.entry(bucket).or_insert_with(|| PlayerBattles {
                bucket,
                ..Default::default()
            });
            s.battles += 1;
            s.won += u64::from(b.result == crate::RESULT_WON);
            if b.exp >= 0 {
                s.exp_gained += b.exp as u64;
            } else {
                s.exp_lost += b.exp.unsigned_abs();
            }
        }
        let out = PlayerFlows {
            flows: flows
                .into_iter()
                .map(
                    |((bucket, item_id, source), (created, destroyed))| PlayerFlow {
                        bucket,
                        item_id,
                        source,
                        created,
                        destroyed,
                    },
                )
                .collect(),
            battles: battles.into_values().collect(),
        };
        Box::pin(async move { Ok(out) })
    }

    fn market_sales(
        &self,
        since: u64,
        item: Option<u32>,
        currency: Currency,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Sale>, StoreError>> {
        let mut sales: Vec<Sale> = {
            let m = self.market.lock().unwrap();
            m.closed
                .iter()
                .filter(|c| c.status == SOLD && c.at >= since)
                .filter(|c| item.is_none_or(|i| c.listing.item.item_id == i))
                .filter(|c| c.listing.currency == currency)
                .map(|c| {
                    let l = &c.listing;
                    Sale {
                        id: l.id,
                        item_id: l.item.item_id,
                        qty: l.item.qty.into(),
                        price: l.price,
                        plus: l.item.plus,
                        quality: l.item.quality,
                        element: l.item.element,
                        seller_id: l.seller_id,
                        seller: l.seller.clone(),
                        buyer_id: c.buyer,
                        buyer: None,
                        listed_at: l.listed_at,
                        sold_at: c.at,
                    }
                })
                .collect()
        };
        let names = self.names();
        for s in &mut sales {
            s.buyer = s.buyer_id.and_then(|id| names.get(&id).cloned());
        }
        sales.sort_by_key(|s| std::cmp::Reverse((s.sold_at, s.id)));
        sales.truncate(limit.min(SALES_MAX));
        Box::pin(async move { Ok(sales) })
    }

    fn market_listed(
        &self,
        since: u64,
        item: Option<u32>,
        currency: Currency,
    ) -> BoxFuture<'_, Result<Vec<ListedDay>, StoreError>> {
        let m = self.market.lock().unwrap();
        let mut days: BTreeMap<(i64, u32), u64> = BTreeMap::new();
        for l in m.open.iter().chain(m.closed.iter().map(|c| &c.listing)) {
            if l.listed_at >= since
                && item.is_none_or(|i| l.item.item_id == i)
                && l.currency == currency
            {
                *days
                    .entry((vn_day(l.listed_at), l.item.item_id))
                    .or_default() += 1;
            }
        }
        let out = days
            .into_iter()
            .map(|((day, item_id), listings)| ListedDay {
                day,
                item_id,
                listings,
            })
            .collect();
        Box::pin(async move { Ok(out) })
    }
}
