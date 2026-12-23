//! Bảng xếp hạng của `PgStore` (migration 0016, 0058): đọc một bảng `characters`, thứ tự như
//! `game_core::ranking::order` (giá trị giảm dần, đạt lúc tăng dần, mã tăng dần), mỗi tab một index.

use sqlx::{PgConnection, Row as _};

use game_core::common::time::now_ms;
use game_core::model::Player;
use game_core::ranking::{self, Mine, Row, Source};

use super::PgStore;
use crate::{BoxFuture, RankingStore, StoreError};

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

/// `(cột giá trị, cột đạt lúc, điều kiện có tên trong tab)`; `$1` là hệ khi tab theo hệ.
fn columns(src: Source) -> Option<(&'static str, &'static str, &'static str)> {
    match src {
        Source::Level(None) => Some(("level", "level_reached_at", "true")),
        Source::Level(Some(_)) => Some(("level", "level_reached_at", "element = $1")),
        Source::Plus => Some(("equip_plus", "plus_reached_at", "equip_plus > 0")),
        Source::Fame => Some(("fame", "fame_reached_at", "fame > 0")),
        Source::Empty => None,
    }
}

fn element(src: Source) -> i16 {
    match src {
        Source::Level(Some(e)) => e as i16,
        _ => 0,
    }
}

/// Trong transaction của `update_player`, sau khi đã ghi nhân vật và đồ đang mặc.
pub(crate) async fn stamp(
    tx: &mut PgConnection,
    id: i64,
    before: &Player,
    after: &Player,
) -> Result<(), StoreError> {
    let now = now_ms().min(i64::MAX as u64) as i64;
    if after.character.level != before.character.level {
        sqlx::query("UPDATE characters SET level_reached_at = $2 WHERE id = $1")
            .bind(id)
            .bind(now)
            .execute(&mut *tx)
            .await
            .map_err(db)?;
    }
    // Mọi đường đổi danh vọng (thư thưởng Đấu Trường, admin sửa) đều qua `update_player`.
    if after.character.fame != before.character.fame {
        sqlx::query("UPDATE characters SET fame_reached_at = $2 WHERE id = $1")
            .bind(id)
            .bind(now)
            .execute(&mut *tx)
            .await
            .map_err(db)?;
    }
    let plus = ranking::total_plus(&after.equipment);
    if after.equipment != before.equipment && plus != ranking::total_plus(&before.equipment) {
        sqlx::query("UPDATE characters SET equip_plus = $2, plus_reached_at = $3 WHERE id = $1")
            .bind(id)
            .bind(plus.min(i32::MAX as u32) as i32)
            .bind(now)
            .execute(&mut *tx)
            .await
            .map_err(db)?;
    }
    Ok(())
}

impl RankingStore for PgStore {
    fn ranking_top(
        &self,
        src: Source,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Row>, StoreError>> {
        Box::pin(async move {
            let Some((value, at, filter)) = columns(src) else {
                return Ok(Vec::new());
            };
            // $1 có mặt cả khi không dùng, để mọi tab chung một cách bind.
            let rows = sqlx::query(&format!(
                "SELECT id, name, {value}::bigint AS value, {at} AS at FROM characters
                 WHERE {filter} AND $1::smallint IS NOT NULL
                 ORDER BY {value} DESC, {at}, id LIMIT $2"
            ))
            .bind(element(src))
            .bind(limit.min(i64::MAX as usize) as i64)
            .fetch_all(&self.pool)
            .await
            .map_err(db)?;
            Ok(rows
                .into_iter()
                .enumerate()
                .map(|(i, r)| Row {
                    rank: i as u32 + 1,
                    id: r.get("id"),
                    name: r.get("name"),
                    value: r.get::<i64, _>("value").clamp(0, u32::MAX as i64) as u32,
                    at: r.get::<i64, _>("at").max(0) as u64,
                })
                .collect())
        })
    }

    fn ranking_mine(
        &self,
        src: Source,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Mine, StoreError>> {
        Box::pin(async move {
            let Some((value, at, filter)) = columns(src) else {
                return Ok(Mine::default());
            };
            let me = sqlx::query(&format!(
                "SELECT {value}::bigint AS value, {at} AS at FROM characters
                 WHERE id = $2 AND {filter} AND $1::smallint IS NOT NULL"
            ))
            .bind(element(src))
            .bind(character_id)
            .fetch_optional(&self.pool)
            .await
            .map_err(db)?;
            let Some(me) = me else {
                return Ok(Mine::default());
            };
            let (v, t): (i64, i64) = (me.get("value"), me.get("at"));
            let ahead: i64 = sqlx::query_scalar(&format!(
                // Hai phép đếm theo index của tab: giá trị lớn hơn, rồi cùng giá trị mà (đạt lúc, mã) nhỏ hơn.
                "SELECT (SELECT count(*) FROM characters
                         WHERE {filter} AND $1::smallint IS NOT NULL AND {value} > $3)
                      + (SELECT count(*) FROM characters
                         WHERE {filter} AND $1::smallint IS NOT NULL AND {value} = $3
                           AND ({at}, id) < ($4, $2))"
            ))
            .bind(element(src))
            .bind(character_id)
            .bind(v)
            .bind(t)
            .fetch_one(&self.pool)
            .await
            .map_err(db)?;
            Ok(Mine {
                rank: (ahead + 1).clamp(0, u32::MAX as i64) as u32,
                value: v.clamp(0, u32::MAX as i64) as u32,
                at: t.max(0) as u64,
            })
        })
    }
}
