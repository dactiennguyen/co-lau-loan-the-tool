//! Mốc tiêu Kim của `PgStore` (migration 0071): `spend_event > 0` trong mọi câu để khớp index một phần.

use sqlx::Row;

use super::PgStore;
use crate::{BoxFuture, SpendNeed, SpendStats, SpendStore, StoreError};

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn columns(needs: &[SpendNeed]) -> (Vec<i32>, Vec<i64>) {
    needs
        .iter()
        .map(|&(id, need)| {
            (
                id.min(i32::MAX as u32) as i32,
                need.min(i64::MAX as u64) as i64,
            )
        })
        .unzip()
}

fn big(v: u64) -> i64 {
    v.min(i64::MAX as u64) as i64
}

impl SpendStore for PgStore {
    fn spend_owed<'a>(
        &'a self,
        event: u64,
        needs: &'a [SpendNeed],
    ) -> BoxFuture<'a, Result<Vec<i64>, StoreError>> {
        Box::pin(async move {
            let (ids, need) = columns(needs);
            sqlx::query_scalar(
                "SELECT w.character_id FROM character_welfare w
                 WHERE w.spend_event > 0 AND w.spend_event = $1
                   AND EXISTS (SELECT 1 FROM unnest($2::int[], $3::bigint[]) AS m(id, need)
                               WHERE m.need <= w.spend_total AND m.id <> ALL(w.spend_claimed))
                 ORDER BY w.character_id",
            )
            .bind(big(event))
            .bind(ids)
            .bind(need)
            .fetch_all(&self.pool)
            .await
            .map_err(db)
        })
    }

    fn spend_stats<'a>(
        &'a self,
        event: u64,
        needs: &'a [SpendNeed],
        top: u32,
    ) -> BoxFuture<'a, Result<SpendStats, StoreError>> {
        Box::pin(async move {
            let all = sqlx::query(
                "SELECT count(*) AS n, coalesce(sum(spend_total), 0)::bigint AS total
                 FROM character_welfare WHERE spend_event > 0 AND spend_event = $1",
            )
            .bind(big(event))
            .fetch_one(&self.pool)
            .await
            .map_err(db)?;
            let (ids, need) = columns(needs);
            let rows = sqlx::query(
                "SELECT count(w.character_id) FILTER (WHERE w.spend_total >= m.need) AS reached,
                        count(w.character_id) FILTER (WHERE m.id = ANY(w.spend_claimed)) AS claimed
                 FROM unnest($2::int[], $3::bigint[]) WITH ORDINALITY AS m(id, need, o)
                 LEFT JOIN character_welfare w ON w.spend_event > 0 AND w.spend_event = $1
                 GROUP BY m.o ORDER BY m.o",
            )
            .bind(big(event))
            .bind(ids)
            .bind(need)
            .fetch_all(&self.pool)
            .await
            .map_err(db)?;
            let list = sqlx::query(
                "SELECT w.character_id, c.name, w.spend_total,
                        cardinality(w.spend_claimed) AS claimed
                 FROM character_welfare w JOIN characters c ON c.id = w.character_id
                 WHERE w.spend_event > 0 AND w.spend_event = $1
                 ORDER BY w.spend_total DESC, w.character_id LIMIT $2",
            )
            .bind(big(event))
            .bind(top as i64)
            .fetch_all(&self.pool)
            .await
            .map_err(db)?;
            let n = |r: &sqlx::postgres::PgRow, c: &str| r.get::<i64, _>(c).max(0) as u64;
            Ok(SpendStats {
                players: n(&all, "n"),
                total: n(&all, "total"),
                milestones: rows
                    .iter()
                    .map(|r| (n(r, "reached"), n(r, "claimed")))
                    .collect(),
                top: list
                    .iter()
                    .map(|r| {
                        (
                            r.get("character_id"),
                            r.get("name"),
                            n(r, "spend_total"),
                            r.get::<i32, _>("claimed").max(0) as u32,
                        )
                    })
                    .collect(),
            })
        })
    }
}
