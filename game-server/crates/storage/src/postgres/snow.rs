//! Sự kiện Noel của `PgStore` (migration 0078): `snow_event > 0` trong mọi câu để khớp index một phần.

use sqlx::Row;

use super::PgStore;
use crate::{BoxFuture, SnowNeeds, SnowStats, SnowStore, StoreError};

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn small(v: u32) -> i32 {
    v.min(i32::MAX as u32) as i32
}

fn columns(needs: &[(u32, u32)]) -> (Vec<i32>, Vec<i32>) {
    needs
        .iter()
        .map(|&(id, need)| (small(id), small(need)))
        .unzip()
}

fn big(v: u64) -> i64 {
    v.min(i64::MAX as u64) as i64
}

impl SnowStore for PgStore {
    fn snow_owed<'a>(
        &'a self,
        event: u64,
        needs: &'a SnowNeeds,
    ) -> BoxFuture<'a, Result<Vec<i64>, StoreError>> {
        Box::pin(async move {
            let (box_ids, box_need) = columns(&needs.boxes);
            let (build_ids, build_need) = columns(&needs.build);
            sqlx::query_scalar(
                "SELECT w.character_id FROM character_welfare w
                 WHERE w.snow_event > 0 AND w.snow_event = $1
                   AND (EXISTS (SELECT 1 FROM unnest($2::int[], $3::int[]) AS m(id, need)
                                WHERE m.need <= w.snow_boxes AND m.id <> ALL(w.snow_box_claimed))
                     OR EXISTS (SELECT 1 FROM unnest($4::int[], $5::int[]) AS m(id, need)
                                WHERE m.need <= w.snow_built AND m.id <> ALL(w.snow_build_claimed)))
                 ORDER BY w.character_id",
            )
            .bind(big(event))
            .bind(box_ids)
            .bind(box_need)
            .bind(build_ids)
            .bind(build_need)
            .fetch_all(&self.pool)
            .await
            .map_err(db)
        })
    }

    fn snow_stats<'a>(
        &'a self,
        event: u64,
        needs: &'a SnowNeeds,
        top: u32,
    ) -> BoxFuture<'a, Result<SnowStats, StoreError>> {
        Box::pin(async move {
            let n = |r: &sqlx::postgres::PgRow, c: &str| r.get::<i64, _>(c).max(0) as u64;
            let all = sqlx::query(
                "SELECT count(*) AS n, coalesce(sum(snow_boxes), 0)::bigint AS boxes,
                        coalesce(sum(snow_built), 0)::bigint AS built
                 FROM character_welfare WHERE snow_event > 0 AND snow_event = $1",
            )
            .bind(big(event))
            .fetch_one(&self.pool)
            .await
            .map_err(db)?;
            let mut tables = Vec::with_capacity(2);
            for (needs, sql) in [
                (
                    &needs.boxes,
                    "SELECT count(w.character_id) FILTER (WHERE w.snow_boxes >= m.need) AS reached,
                            count(w.character_id) FILTER (WHERE m.id = ANY(w.snow_box_claimed)) AS claimed
                     FROM unnest($2::int[], $3::int[]) WITH ORDINALITY AS m(id, need, o)
                     LEFT JOIN character_welfare w ON w.snow_event > 0 AND w.snow_event = $1
                     GROUP BY m.o ORDER BY m.o",
                ),
                (
                    &needs.build,
                    "SELECT count(w.character_id) FILTER (WHERE w.snow_built >= m.need) AS reached,
                            count(w.character_id) FILTER (WHERE m.id = ANY(w.snow_build_claimed)) AS claimed
                     FROM unnest($2::int[], $3::int[]) WITH ORDINALITY AS m(id, need, o)
                     LEFT JOIN character_welfare w ON w.snow_event > 0 AND w.snow_event = $1
                     GROUP BY m.o ORDER BY m.o",
                ),
            ] {
                let (ids, need) = columns(needs);
                let rows = sqlx::query(sql)
                    .bind(big(event))
                    .bind(ids)
                    .bind(need)
                    .fetch_all(&self.pool)
                    .await
                    .map_err(db)?;
                tables.push(
                    rows.iter()
                        .map(|r| (n(r, "reached"), n(r, "claimed")))
                        .collect::<Vec<_>>(),
                );
            }
            let list = sqlx::query(
                "SELECT w.character_id, c.name, w.snow_boxes, w.snow_built
                 FROM character_welfare w JOIN characters c ON c.id = w.character_id
                 WHERE w.snow_event > 0 AND w.snow_event = $1
                 ORDER BY w.snow_boxes DESC, w.character_id LIMIT $2",
            )
            .bind(big(event))
            .bind(top as i64)
            .fetch_all(&self.pool)
            .await
            .map_err(db)?;
            let build_milestones = tables.pop().unwrap_or_default();
            Ok(SnowStats {
                players: n(&all, "n"),
                boxes: n(&all, "boxes"),
                built: n(&all, "built"),
                box_milestones: tables.pop().unwrap_or_default(),
                build_milestones,
                top: list
                    .iter()
                    .map(|r| {
                        (
                            r.get("character_id"),
                            r.get("name"),
                            r.get::<i32, _>("snow_boxes").max(0) as u32,
                            r.get::<i32, _>("snow_built").max(0) as u32,
                        )
                    })
                    .collect(),
            })
        })
    }
}
