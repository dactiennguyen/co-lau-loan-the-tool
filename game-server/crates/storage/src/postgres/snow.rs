//! Sự kiện Noel của `PgStore` (migration 0078): `snow_event > 0` trong mọi câu để khớp index một phần.

use sqlx::Row;

use super::PgStore;
use game_core::ranking::{Mine, Row as RankRow};

use crate::{BoxFuture, SnowNeeds, SnowStats, SnowStore, StoreError};

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn small(v: u32) -> i32 {
    v.min(i32::MAX as u32) as i32
}

fn columns(needs: &[(u32, u32, u32)]) -> (Vec<i32>, Vec<i32>, Vec<i32>) {
    let (mut ids, mut need, mut item) = (Vec::new(), Vec::new(), Vec::new());
    for &(a, b, c) in needs {
        ids.push(small(a));
        need.push(small(b));
        item.push(small(c));
    }
    (ids, need, item)
}

/// Số hộp mà mốc `m` đếm: mọi hộp khi `m.item` 0, không thì số hộp đó trong `snow_opened_*`.
const BOX_DONE: &str = "CASE WHEN m.item = 0 THEN w.snow_boxes ELSE coalesce((
        SELECT o.n FROM unnest(w.snow_opened_items, w.snow_opened_counts) AS o(item, n) WHERE o.item = m.item LIMIT 1), 0) END";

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
            let (box_ids, box_need, box_item) = columns(&needs.boxes);
            let (build_ids, build_need, _) = columns(&needs.build);
            sqlx::query_scalar(&format!(
                "SELECT w.character_id FROM character_welfare w
                 WHERE w.snow_event > 0 AND w.snow_event = $1
                   AND (EXISTS (SELECT 1 FROM unnest($2::int[], $3::int[], $6::int[]) AS m(id, need, item)
                                WHERE m.need <= {BOX_DONE} AND m.id <> ALL(w.snow_box_claimed))
                     OR EXISTS (SELECT 1 FROM unnest($4::int[], $5::int[]) AS m(id, need)
                                WHERE m.need <= w.snow_built AND m.id <> ALL(w.snow_build_claimed)))
                 ORDER BY w.character_id",
            ))
            .bind(big(event))
            .bind(box_ids)
            .bind(box_need)
            .bind(build_ids)
            .bind(build_need)
            .bind(box_item)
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
            for (needs, done, claimed) in [
                (&needs.boxes, BOX_DONE, "w.snow_box_claimed"),
                (&needs.build, "w.snow_built", "w.snow_build_claimed"),
            ] {
                let (ids, need, item) = columns(needs);
                let sql = format!(
                    "SELECT count(w.character_id) FILTER (WHERE {done} >= m.need) AS reached,
                            count(w.character_id) FILTER (WHERE m.id = ANY({claimed})) AS claimed
                     FROM unnest($2::int[], $3::int[], $4::int[]) WITH ORDINALITY AS m(id, need, item, o)
                     LEFT JOIN character_welfare w ON w.snow_event > 0 AND w.snow_event = $1
                     GROUP BY m.o ORDER BY m.o"
                );
                let rows = sqlx::query(&sql)
                    .bind(big(event))
                    .bind(ids)
                    .bind(need)
                    .bind(item)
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

    fn snow_top(
        &self,
        event: u64,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<RankRow>, StoreError>> {
        Box::pin(async move {
            // Theo index character_welfare_snow_rank (migration 0079).
            let rows = sqlx::query(
                "SELECT w.character_id, c.name, w.snow_built, w.snow_built_at
                 FROM character_welfare w JOIN characters c ON c.id = w.character_id
                 WHERE w.snow_event = $1 AND w.snow_event > 0 AND w.snow_built > 0
                 ORDER BY w.snow_built DESC, w.snow_built_at, w.character_id LIMIT $2",
            )
            .bind(big(event))
            .bind(limit.min(i64::MAX as usize) as i64)
            .fetch_all(&self.pool)
            .await
            .map_err(db)?;
            Ok(rows
                .into_iter()
                .enumerate()
                .map(|(i, r)| RankRow {
                    rank: i as u32 + 1,
                    id: r.get("character_id"),
                    name: r.get("name"),
                    value: r.get::<i32, _>("snow_built").max(0) as u32,
                    at: r.get::<i64, _>("snow_built_at").max(0) as u64,
                })
                .collect())
        })
    }

    fn snow_mine(&self, event: u64, character_id: i64) -> BoxFuture<'_, Result<Mine, StoreError>> {
        Box::pin(async move {
            let me = sqlx::query(
                "SELECT snow_built, snow_built_at FROM character_welfare
                 WHERE character_id = $2 AND snow_event = $1 AND snow_event > 0 AND snow_built > 0",
            )
            .bind(big(event))
            .bind(character_id)
            .fetch_optional(&self.pool)
            .await
            .map_err(db)?;
            let Some(me) = me else {
                return Ok(Mine::default());
            };
            let (v, t): (i32, i64) = (me.get("snow_built"), me.get("snow_built_at"));
            // Nhiều khối hơn, rồi cùng số khối mà (lúc đắp, mã) nhỏ hơn.
            let ahead: i64 = sqlx::query_scalar(
                "SELECT count(*) FROM character_welfare
                 WHERE snow_event = $1 AND snow_event > 0 AND snow_built > 0
                   AND (snow_built > $3 OR (snow_built = $3 AND (snow_built_at, character_id) < ($4, $2)))",
            )
            .bind(big(event))
            .bind(character_id)
            .bind(v)
            .bind(t)
            .fetch_one(&self.pool)
            .await
            .map_err(db)?;
            Ok(Mine {
                rank: (ahead + 1).clamp(0, u32::MAX as i64) as u32,
                value: v.max(0) as u32,
                at: t.max(0) as u64,
            })
        })
    }
}
