//! Đấu Trường xếp hạng của `PgStore` (migration 0048).

use sqlx::postgres::PgRow;
use sqlx::Row as _;

use game_core::arena::ranked::{Bracket, Entry, Standing};

use super::{backend, big, PgStore};
use crate::{ArenaStore, BoxFuture, StoreError};

/// Dòng điểm tuần; `None` khi mã bậc trong database không phải bậc nào (dòng hỏng: bỏ qua như chưa có).
fn standing(r: &PgRow) -> Option<Standing> {
    let count = |c: &str| r.get::<i32, _>(c).clamp(0, u16::MAX as i32) as u16;
    let points = |c: &str| r.get::<i32, _>(c).max(0) as u32;
    let bracket = u8::try_from(r.get::<i16, _>("bracket"))
        .ok()
        .and_then(Bracket::from_id)?;
    Some(Standing {
        week: r.get("week"),
        bracket,
        points: points("points"),
        best: points("best"),
        best_at: r.get::<i64, _>("best_at").max(0) as u64,
        day: r.get("day"),
        matches_day: count("matches_day"),
        matches_week: count("matches_week"),
        opponents: r.get("opponents"),
    })
}

const COLUMNS: &str =
    "week, bracket, points, best, best_at, day, matches_day, matches_week, opponents";

/// Ghi đè dòng của nhân vật; nhân vật đã xoá thì không ghi gì (INSERT … SELECT từ characters).
async fn save<'e, E: sqlx::PgExecutor<'e>>(
    db: E,
    character_id: i64,
    s: &Standing,
) -> Result<(), StoreError> {
    let int = |v: u32| v.min(i32::MAX as u32) as i32;
    sqlx::query(&format!(
        "INSERT INTO arena_standings (character_id, {COLUMNS})
         SELECT id, $2, $3, $4, $5, $6, $7, $8, $9, $10 FROM characters WHERE id = $1
         ON CONFLICT (character_id) DO UPDATE SET
           week = EXCLUDED.week, bracket = EXCLUDED.bracket, points = EXCLUDED.points,
           best = EXCLUDED.best, best_at = EXCLUDED.best_at, day = EXCLUDED.day,
           matches_day = EXCLUDED.matches_day, matches_week = EXCLUDED.matches_week,
           opponents = EXCLUDED.opponents"
    ))
    .bind(character_id)
    .bind(s.week)
    .bind(s.bracket.id() as i16)
    .bind(int(s.points))
    .bind(int(s.best))
    .bind(big(s.best_at))
    .bind(s.day)
    .bind(s.matches_day as i32)
    .bind(s.matches_week as i32)
    .bind(&s.opponents)
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

impl ArenaStore for PgStore {
    fn arena_standing(
        &self,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Option<Standing>, StoreError>> {
        Box::pin(async move {
            let row = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM arena_standings WHERE character_id = $1"
            ))
            .bind(character_id)
            .fetch_optional(&self.pool)
            .await
            .map_err(backend)?;
            Ok(row.as_ref().and_then(standing))
        })
    }

    fn arena_save(&self, character_id: i64, s: Standing) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move { save(&self.pool, character_id, &s).await })
    }

    fn arena_save_pair(
        &self,
        a: (i64, Standing),
        b: (i64, Standing),
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(backend)?;
            save(&mut *tx, a.0, &a.1).await?;
            save(&mut *tx, b.0, &b.1).await?;
            tx.commit().await.map_err(backend)
        })
    }

    fn arena_rank(
        &self,
        week: i64,
        bracket: Bracket,
        character_id: i64,
    ) -> BoxFuture<'_, Result<u32, StoreError>> {
        Box::pin(async move {
            // Cùng thứ tự với `rk::rank_of`: best lớn trước, best_at nhỏ trước, mã nhỏ trước; chỉ dòng có trận tuần đó.
            let row = sqlx::query(
                "WITH me AS (
                   SELECT a.best, a.best_at FROM arena_standings a JOIN characters c ON c.id = a.character_id
                   WHERE a.character_id = $3 AND a.week = $1 AND a.bracket = $2 AND a.matches_week > 0)
                 SELECT (SELECT COUNT(*) FROM me) AS mine,
                        (SELECT COUNT(*) FROM arena_standings o JOIN characters c ON c.id = o.character_id, me
                         WHERE o.week = $1 AND o.bracket = $2 AND o.matches_week > 0
                           AND (o.best > me.best
                                OR (o.best = me.best AND (o.best_at < me.best_at
                                    OR (o.best_at = me.best_at AND o.character_id < $3))))) AS ahead",
            )
            .bind(week)
            .bind(bracket.id() as i16)
            .bind(character_id)
            .fetch_one(&self.pool)
            .await
            .map_err(backend)?;
            let (mine, ahead): (i64, i64) = (row.get("mine"), row.get("ahead"));
            Ok(if mine == 0 { 0 } else { ahead as u32 + 1 })
        })
    }

    fn arena_entries(
        &self,
        week: i64,
        bracket: Bracket,
    ) -> BoxFuture<'_, Result<Vec<Entry>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT a.character_id, c.name, a.week, a.bracket, a.points, a.best, a.best_at, a.day,
                        a.matches_day, a.matches_week, a.opponents
                 FROM arena_standings a JOIN characters c ON c.id = a.character_id
                 WHERE a.week = $1 AND a.bracket = $2
                 ORDER BY a.character_id",
            )
            .bind(week)
            .bind(bracket.id() as i16)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .filter_map(|r| {
                    Some(Entry {
                        id: r.get("character_id"),
                        name: r.get("name"),
                        standing: standing(r)?,
                    })
                })
                .collect())
        })
    }

    fn arena_week_paid(&self, week: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let row = sqlx::query("SELECT 1 FROM arena_weeks_paid WHERE week = $1")
                .bind(week)
                .fetch_optional(&self.pool)
                .await
                .map_err(backend)?;
            Ok(row.is_some())
        })
    }

    fn arena_set_week_paid(&self, week: i64, at: u64) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            sqlx::query(
                "INSERT INTO arena_weeks_paid (week, paid_at) VALUES ($1, $2) ON CONFLICT (week) DO NOTHING",
            )
            .bind(week)
            .bind(at.min(i64::MAX as u64) as i64)
            .execute(&self.pool)
            .await
            .map_err(backend)?;
            Ok(())
        })
    }
}
