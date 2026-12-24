//! Mốc nạp của `PgStore` (migration 0002): tổng tiền nạp từ `donations`, mốc đã nhận ở `character_welfare.topup_events`,
//! `topup_ids` (hai mảng cùng độ dài, mỗi chỗ một cặp đợt, mốc).

use game_core::donate::DonationStatus;

use super::PgStore;
use crate::{BoxFuture, SpendNeed, StoreError, TopupStore};

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn big(v: u64) -> i64 {
    v.min(i64::MAX as u64) as i64
}

impl TopupStore for PgStore {
    fn topup_owed<'a>(
        &'a self,
        event: u64,
        from: u64,
        to: u64,
        needs: &'a [SpendNeed],
    ) -> BoxFuture<'a, Result<Vec<(i64, u64)>, StoreError>> {
        Box::pin(async move {
            let (ids, need): (Vec<i32>, Vec<i64>) = needs
                .iter()
                .map(|&(id, need)| (id.min(i32::MAX as u32) as i32, big(need)))
                .unzip();
            let rows: Vec<(i64, i64)> = sqlx::query_as(
                "SELECT c.id, d.total FROM (
                     SELECT username, sum(amount)::bigint AS total FROM donations
                     WHERE incoming AND status = $1 AND username IS NOT NULL
                       AND created_at >= $2 AND created_at < $3
                     GROUP BY username) d
                 JOIN characters c ON c.username = d.username
                 LEFT JOIN character_welfare w ON w.character_id = c.id
                 WHERE EXISTS (
                     SELECT 1 FROM unnest($5::int[], $6::bigint[]) AS m(id, need)
                     WHERE m.need <= d.total
                       AND NOT EXISTS (
                           SELECT 1 FROM unnest(coalesce(w.topup_events, '{}'), coalesce(w.topup_ids, '{}')) AS t(e, i)
                           WHERE t.e = $4 AND t.i = m.id))
                 ORDER BY c.id",
            )
            .bind(DonationStatus::Credited.code())
            .bind(big(from))
            .bind(big(to))
            .bind(big(event))
            .bind(ids)
            .bind(need)
            .fetch_all(&self.pool)
            .await
            .map_err(db)?;
            Ok(rows
                .into_iter()
                .map(|(id, total)| (id, total.max(0) as u64))
                .collect())
        })
    }
}
