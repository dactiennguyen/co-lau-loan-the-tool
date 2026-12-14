//! Điểm năng động của `PgStore` (migration 0031, 0067): đếm suất đã dùng của một tuần.

use game_core::common::Date;

use super::PgStore;
use crate::{ActivityStore, BoxFuture, StoreError};

fn day(week: Date) -> String {
    format!("{:04}-{:02}-{:02}", week.year, week.month, week.day)
}

impl ActivityStore for PgStore {
    fn activity_exchanged(&self, week: Date) -> BoxFuture<'_, Result<u32, StoreError>> {
        Box::pin(async move {
            let n: i64 = sqlx::query_scalar(
                "SELECT count(*) FROM character_welfare
                 WHERE activity_exchanged AND activity_week = $1::date",
            )
            .bind(day(week))
            .fetch_one(&self.pool)
            .await
            .map_err(|e| StoreError::Backend(e.to_string()))?;
            Ok(n.clamp(0, u32::MAX as i64) as u32)
        })
    }

    fn activity_items_used(&self, week: Date, item: u32) -> BoxFuture<'_, Result<u32, StoreError>> {
        Box::pin(async move {
            // `cardinality(...) > 0` khớp index một phần của migration 0067.
            let n: i64 = sqlx::query_scalar(
                "SELECT coalesce(sum(t.n), 0)::bigint
                 FROM character_welfare w,
                      unnest(w.activity_items, w.activity_item_counts) AS t(item, n)
                 WHERE cardinality(w.activity_items) > 0 AND w.activity_week = $1::date AND t.item = $2",
            )
            .bind(day(week))
            .bind(item.min(i32::MAX as u32) as i32)
            .fetch_one(&self.pool)
            .await
            .map_err(|e| StoreError::Backend(e.to_string()))?;
            Ok(n.clamp(0, u32::MAX as i64) as u32)
        })
    }
}
