//! Điểm năng động của `PgStore` (migration 0031): đếm suất đã dùng của một tuần.

use game_core::common::Date;

use super::PgStore;
use crate::{ActivityStore, BoxFuture, StoreError};

impl ActivityStore for PgStore {
    fn activity_exchanged(&self, week: Date) -> BoxFuture<'_, Result<u32, StoreError>> {
        Box::pin(async move {
            let day = format!("{:04}-{:02}-{:02}", week.year, week.month, week.day);
            let n: i64 = sqlx::query_scalar(
                "SELECT count(*) FROM character_welfare
                 WHERE activity_exchanged AND activity_week = $1::date",
            )
            .bind(day)
            .fetch_one(&self.pool)
            .await
            .map_err(|e| StoreError::Backend(e.to_string()))?;
            Ok(n.clamp(0, u32::MAX as i64) as u32)
        })
    }
}
