//! Chặn chat và báo cáo của `PgStore` (migration 0043).

use sqlx::{Postgres, Row as _, Transaction};

use game_core::common::time::now_ms;
use game_core::social::{BlockResult, Blocked, Report, ReportResult};

use super::PgStore;
use crate::{BoxFuture, SocialStore, StoreError};

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn now() -> i64 {
    now_ms().min(i64::MAX as u64) as i64
}

/// Khoá dòng nhân vật của người chặn (hai lần chặn cùng lúc không vượt `max`), rồi thêm `target` nếu chưa có.
/// `target` phải là nhân vật có thật (người gọi đã kiểm).
async fn add(
    tx: &mut Transaction<'_, Postgres>,
    owner: i64,
    target: i64,
    max: usize,
) -> Result<BlockResult, StoreError> {
    sqlx::query("SELECT id FROM characters WHERE id = $1 FOR NO KEY UPDATE")
        .bind(owner)
        .fetch_optional(&mut **tx)
        .await
        .map_err(db)?;
    let have: Option<i64> = sqlx::query_scalar(
        "SELECT blocked_id FROM chat_blocks WHERE owner_id = $1 AND blocked_id = $2",
    )
    .bind(owner)
    .bind(target)
    .fetch_optional(&mut **tx)
    .await
    .map_err(db)?;
    if have.is_some() {
        return Ok(BlockResult::Done);
    }
    let n: i64 = sqlx::query_scalar("SELECT count(*) FROM chat_blocks WHERE owner_id = $1")
        .bind(owner)
        .fetch_one(&mut **tx)
        .await
        .map_err(db)?;
    if n as usize >= max {
        return Ok(BlockResult::Full);
    }
    sqlx::query("INSERT INTO chat_blocks (owner_id, blocked_id, created_at) VALUES ($1, $2, $3)")
        .bind(owner)
        .bind(target)
        .bind(now())
        .execute(&mut **tx)
        .await
        .map_err(db)?;
    Ok(BlockResult::Done)
}

async fn exists(tx: &mut Transaction<'_, Postgres>, id: i64) -> Result<bool, StoreError> {
    let found: Option<i64> = sqlx::query_scalar("SELECT id FROM characters WHERE id = $1")
        .bind(id)
        .fetch_optional(&mut **tx)
        .await
        .map_err(db)?;
    Ok(found.is_some())
}

impl SocialStore for PgStore {
    fn blocks(&self, owner: i64) -> BoxFuture<'_, Result<Vec<Blocked>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT c.id, c.name FROM chat_blocks b JOIN characters c ON c.id = b.blocked_id
                 WHERE b.owner_id = $1",
            )
            .bind(owner)
            .fetch_all(&self.pool)
            .await
            .map_err(db)?;
            Ok(rows
                .iter()
                .map(|r| Blocked {
                    id: r.get("id"),
                    name: r.get("name"),
                })
                .collect())
        })
    }

    fn block(
        &self,
        owner: i64,
        target: i64,
        max: usize,
    ) -> BoxFuture<'_, Result<BlockResult, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(db)?;
            if !exists(&mut tx, target).await? {
                return Ok(BlockResult::NoSuchCharacter);
            }
            let r = add(&mut tx, owner, target, max).await?;
            tx.commit().await.map_err(db)?;
            Ok(r)
        })
    }

    fn unblock(&self, owner: i64, target: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let done =
                sqlx::query("DELETE FROM chat_blocks WHERE owner_id = $1 AND blocked_id = $2")
                    .bind(owner)
                    .bind(target)
                    .execute(&self.pool)
                    .await
                    .map_err(db)?;
            Ok(done.rows_affected() > 0)
        })
    }

    fn report(
        &self,
        reporter: i64,
        target: i64,
        reason: u8,
        max_blocks: usize,
    ) -> BoxFuture<'_, Result<ReportResult, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(db)?;
            if !exists(&mut tx, target).await? {
                return Ok(ReportResult::NoSuchCharacter);
            }
            let at = now();
            sqlx::query(
                "INSERT INTO reports (reporter_id, target_id, reason, times, created_at, updated_at)
                 VALUES ($1, $2, $3, 1, $4, $4)
                 ON CONFLICT (reporter_id, target_id) DO UPDATE
                 SET reason = EXCLUDED.reason, times = reports.times + 1, updated_at = EXCLUDED.updated_at",
            )
            .bind(reporter)
            .bind(target)
            .bind(reason as i16)
            .bind(at)
            .execute(&mut *tx)
            .await
            .map_err(db)?;
            let blocked = add(&mut tx, reporter, target, max_blocks).await? == BlockResult::Done;
            tx.commit().await.map_err(db)?;
            Ok(ReportResult::Done { blocked })
        })
    }

    fn reports(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<(Vec<Report>, u64), StoreError>> {
        Box::pin(async move {
            let total: i64 = sqlx::query_scalar("SELECT count(*) FROM reports")
                .fetch_one(&self.pool)
                .await
                .map_err(db)?;
            let rows = sqlx::query(
                "SELECT r.reporter_id, a.name AS reporter, r.target_id, b.name AS target, r.reason, r.times,
                        r.updated_at
                 FROM reports r JOIN characters a ON a.id = r.reporter_id JOIN characters b ON b.id = r.target_id
                 ORDER BY r.updated_at DESC, r.reporter_id DESC LIMIT $1 OFFSET $2",
            )
            .bind(limit.min(i64::MAX as usize) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(&self.pool)
            .await
            .map_err(db)?;
            let list = rows
                .iter()
                .map(|r| Report {
                    reporter_id: r.get("reporter_id"),
                    reporter: r.get("reporter"),
                    target_id: r.get("target_id"),
                    target: r.get("target"),
                    reason: r.get::<i16, _>("reason").clamp(0, u8::MAX as i16) as u8,
                    count: r.get::<i32, _>("times").max(0) as u32,
                    at: r.get::<i64, _>("updated_at").max(0) as u64,
                })
                .collect();
            Ok((list, total.max(0) as u64))
        })
    }
}
