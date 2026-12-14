//! Thống kê của `PgStore` (`crate::stats`): gom trong database theo ngày Việt Nam, đọc bằng chỉ mục `at` của
//! `item_log`, `battle_log` và chỉ mục `market_sold_at` (migration 0045).

use game_core::wallet::Currency;
use sqlx::postgres::PgRow;
use sqlx::Row;

use super::{backend, big, PgStore};
use crate::stats::*;
use crate::{BoxFuture, StoreError};

/// Ngày Việt Nam (UTC+7) của cột `at` (ms Unix), như `crate::vn_day`.
const VN_DAY: &str = "((at + 25200000) / 86400000)";

fn u(r: &PgRow, col: &str) -> u64 {
    r.get::<Option<i64>, _>(col).unwrap_or(0).max(0) as u64
}

fn holder(r: &PgRow) -> MoneyHolder {
    MoneyHolder {
        character_id: r.get("character_id"),
        name: r.get::<Option<String>, _>("name").unwrap_or_default(),
        created: u(r, "created"),
        destroyed: u(r, "destroyed"),
    }
}

impl StatsStore for PgStore {
    fn economy(
        &self,
        item_id: u32,
        since: u64,
        top: usize,
    ) -> BoxFuture<'_, Result<Economy, StoreError>> {
        Box::pin(async move {
            let item = item_id.min(i32::MAX as u32) as i32;
            let flows = sqlx::query(&format!(
                "SELECT {VN_DAY} AS day, source,
                        sum(qty) FILTER (WHERE qty > 0)::bigint AS created,
                        (-sum(qty) FILTER (WHERE qty < 0))::bigint AS destroyed
                 FROM item_log WHERE at >= $1 AND item_id = $2
                 GROUP BY 1, 2 ORDER BY 1, 2"
            ))
            .bind(big(since))
            .bind(item)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            // Người lãi, lỗ nhiều nhất: gom theo nhân vật một lần, lấy hai đầu.
            let top_sql = |order: &str, having: &str| {
                format!(
                    "WITH t AS (
                         SELECT character_id,
                                sum(qty) FILTER (WHERE qty > 0)::bigint AS created,
                                (-sum(qty) FILTER (WHERE qty < 0))::bigint AS destroyed,
                                sum(qty)::bigint AS net
                         FROM item_log WHERE at >= $1 AND item_id = $2 GROUP BY 1 HAVING sum(qty) {having} 0)
                     SELECT t.character_id, t.created, t.destroyed, c.name
                     FROM t LEFT JOIN characters c ON c.id = t.character_id
                     ORDER BY t.net {order}, t.character_id LIMIT $3"
                )
            };
            let mut ends = Vec::new();
            for (order, having) in [("DESC", ">"), ("ASC", "<")] {
                let rows = sqlx::query(&top_sql(order, having))
                    .bind(big(since))
                    .bind(item)
                    .bind(top.min(1000) as i64)
                    .fetch_all(self.pool())
                    .await
                    .map_err(backend)?;
                ends.push(rows.iter().map(holder).collect::<Vec<_>>());
            }
            let losers = ends.pop().unwrap_or_default();
            let gainers = ends.pop().unwrap_or_default();
            let battle_xu = sqlx::query(&format!(
                "SELECT {VN_DAY} AS day, sum(xu)::bigint AS xu FROM battle_log
                 WHERE at >= $1 AND xu > 0 GROUP BY 1 ORDER BY 1"
            ))
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(Economy {
                flows: flows
                    .iter()
                    .map(|r| MoneyFlow {
                        day: r.get("day"),
                        source: r.get("source"),
                        created: u(r, "created"),
                        destroyed: u(r, "destroyed"),
                    })
                    .collect(),
                gainers,
                losers,
                battle_xu: battle_xu
                    .iter()
                    .map(|r| (r.get::<i64, _>("day"), u(r, "xu")))
                    .collect(),
            })
        })
    }

    fn player_flows(
        &self,
        character_id: i64,
        from: u64,
        to: u64,
        bucket_ms: u64,
    ) -> BoxFuture<'_, Result<PlayerFlows, StoreError>> {
        Box::pin(async move {
            // Ô thời gian như `crate::vn_bucket`; đọc bằng chỉ mục `(character_id, at DESC)`.
            let bucket = big(bucket_ms.max(1));
            let flows = sqlx::query(
                "SELECT (at + 25200000) / $4 AS bucket, item_id, source,
                        sum(qty) FILTER (WHERE qty > 0)::bigint AS created,
                        (-sum(qty) FILTER (WHERE qty < 0))::bigint AS destroyed
                 FROM item_log WHERE character_id = $1 AND at >= $2 AND at < $3
                 GROUP BY 1, 2, 3 ORDER BY 1, 2, 3",
            )
            .bind(character_id)
            .bind(big(from))
            .bind(big(to))
            .bind(bucket)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let battles = sqlx::query(
                "SELECT (at + 25200000) / $4 AS bucket, count(*) AS battles,
                        count(*) FILTER (WHERE result = 1) AS won,
                        sum(exp) FILTER (WHERE exp > 0)::bigint AS exp_gained,
                        (-sum(exp) FILTER (WHERE exp < 0))::bigint AS exp_lost
                 FROM battle_log WHERE character_id = $1 AND at >= $2 AND at < $3
                 GROUP BY 1 ORDER BY 1",
            )
            .bind(character_id)
            .bind(big(from))
            .bind(big(to))
            .bind(bucket)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(PlayerFlows {
                flows: flows
                    .iter()
                    .map(|r| PlayerFlow {
                        bucket: r.get("bucket"),
                        item_id: r.get::<i32, _>("item_id").max(0) as u32,
                        source: r.get("source"),
                        created: u(r, "created"),
                        destroyed: u(r, "destroyed"),
                    })
                    .collect(),
                battles: battles
                    .iter()
                    .map(|r| PlayerBattles {
                        bucket: r.get("bucket"),
                        battles: u(r, "battles"),
                        won: u(r, "won"),
                        exp_gained: u(r, "exp_gained"),
                        exp_lost: u(r, "exp_lost"),
                    })
                    .collect(),
            })
        })
    }

    fn market_sales(
        &self,
        since: u64,
        item: Option<u32>,
        currency: Currency,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Sale>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT l.id, l.item_id, l.qty, l.price, l.plus, l.quality, l.element, l.seller_id,
                        l.seller_name, l.buyer_id, b.name AS buyer, l.listed_at, l.closed_at
                 FROM market_listings l LEFT JOIN characters b ON b.id = l.buyer_id
                 WHERE l.status = 1 AND l.closed_at >= $1 AND ($2::int IS NULL OR l.item_id = $2)
                     AND l.currency = $4
                 ORDER BY l.closed_at DESC, l.id DESC LIMIT $3",
            )
            .bind(big(since))
            .bind(item.map(|i| i.min(i32::MAX as u32) as i32))
            .bind(limit.min(SALES_MAX) as i64)
            .bind(currency as i16)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| Sale {
                    id: u(r, "id"),
                    item_id: r.get::<i32, _>("item_id").max(0) as u32,
                    qty: r.get::<i32, _>("qty").max(0) as u32,
                    price: u(r, "price"),
                    plus: r.get::<i16, _>("plus").max(0) as u8,
                    quality: r.get::<i16, _>("quality").max(0) as u8,
                    element: r.get::<i16, _>("element").max(0) as u8,
                    seller_id: r.get("seller_id"),
                    seller: r.get("seller_name"),
                    buyer_id: r.get("buyer_id"),
                    buyer: r.get("buyer"),
                    listed_at: u(r, "listed_at"),
                    sold_at: u(r, "closed_at"),
                })
                .collect())
        })
    }

    fn market_listed(
        &self,
        since: u64,
        item: Option<u32>,
        currency: Currency,
    ) -> BoxFuture<'_, Result<Vec<ListedDay>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT ((listed_at + 25200000) / 86400000) AS day, item_id, count(*) AS n
                 FROM market_listings WHERE listed_at >= $1 AND ($2::int IS NULL OR item_id = $2)
                     AND currency = $3
                 GROUP BY 1, 2 ORDER BY 1, 2",
            )
            .bind(big(since))
            .bind(item.map(|i| i.min(i32::MAX as u32) as i32))
            .bind(currency as i16)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| ListedDay {
                    day: r.get("day"),
                    item_id: r.get::<i32, _>("item_id").max(0) as u32,
                    listings: u(r, "n"),
                })
                .collect())
        })
    }
}
