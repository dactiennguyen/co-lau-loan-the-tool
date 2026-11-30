//! Phần quản trị của `PgStore` (`crate::admin`, migration 0018).

use sqlx::Row;

use game_core::data::Catalog;
use game_core::model::{Account, Player};

use super::market::{close, listing_row, LISTING_COLUMNS};
use super::{account_row, backend, big, load_player, mail, PgStore, ACCOUNT_COLUMNS};
use crate::admin::*;
use crate::{BoxFuture, StoreError};

/// Trạng thái tin Chợ trời khi quản trị viên gỡ (migration 0018).
const REMOVED: i16 = 4;

fn until_db(t: u64) -> i64 {
    t.min(i64::MAX as u64) as i64
}

impl AdminStore for PgStore {
    fn audit(&self, e: AuditEntry) -> BoxFuture<'_, Result<u64, StoreError>> {
        Box::pin(async move {
            let id = sqlx::query_scalar::<_, i64>(
                "INSERT INTO admin_audit (at, actor, action, target, request, result, ok)
                 VALUES ($1, $2, $3, $4, $5::jsonb, $6::jsonb, $7) RETURNING id",
            )
            .bind(big(e.at))
            .bind(&e.actor)
            .bind(&e.action)
            .bind(&e.target)
            .bind(&e.request)
            .bind(&e.result)
            .bind(e.ok)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(id as u64)
        })
    }

    fn audit_list(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<AuditPage, StoreError>> {
        Box::pin(async move {
            let total = sqlx::query_scalar::<_, i64>("SELECT count(*) FROM admin_audit")
                .fetch_one(self.pool())
                .await
                .map_err(backend)?;
            let rows = sqlx::query(
                "SELECT id, at, actor, action, target, request::text AS request, result::text AS result, ok
                 FROM admin_audit ORDER BY id DESC LIMIT $1 OFFSET $2",
            )
            .bind(limit.min(AUDIT_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let rows = rows
                .iter()
                .map(|r| AuditEntry {
                    id: r.get::<i64, _>("id") as u64,
                    at: r.get::<i64, _>("at").max(0) as u64,
                    actor: r.get("actor"),
                    action: r.get("action"),
                    target: r.get("target"),
                    request: r.get("request"),
                    result: r.get("result"),
                    ok: r.get("ok"),
                })
                .collect();
            Ok(AuditPage {
                rows,
                total: total.max(0) as u64,
            })
        })
    }

    fn search<'a>(
        &'a self,
        query: &'a str,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<SearchPage, StoreError>> {
        Box::pin(async move {
            let like = like_prefix(query.trim());
            let filter = "lower(username) LIKE $1 OR lower(name) LIKE $1";
            let total = sqlx::query_scalar::<_, i64>(&format!(
                "SELECT count(*) FROM characters WHERE {filter}"
            ))
            .bind(&like)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT id, name, level, map_id, username FROM characters WHERE {filter}
                 ORDER BY id LIMIT $2 OFFSET $3"
            ))
            .bind(&like)
            .bind(limit.min(LIST_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(SearchPage {
                rows: rows
                    .iter()
                    .map(|r| SearchRow {
                        character_id: r.get("id"),
                        name: r.get("name"),
                        level: r.get::<i32, _>("level") as u16,
                        map: r.get::<i32, _>("map_id") as u16,
                        username: r.get("username"),
                    })
                    .collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn player(&self, id: i64) -> BoxFuture<'_, Result<Option<(Account, Player)>, StoreError>> {
        Box::pin(async move {
            let mut db = self.pool().acquire().await.map_err(backend)?;
            let Some(p) = load_player(&mut db, id, false).await? else {
                return Ok(None);
            };
            let row = sqlx::query(&format!(
                "SELECT {ACCOUNT_COLUMNS} FROM accounts WHERE username = $1"
            ))
            .bind(&p.character.username)
            .fetch_optional(&mut *db)
            .await
            .map_err(backend)?;
            match row {
                Some(r) => Ok(Some((account_row(&r)?, p))),
                None => Ok(None),
            }
        })
    }

    fn lock<'a>(
        &'a self,
        username: &'a str,
        until: u64,
        reason: &'a str,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE accounts SET locked_until = $2, lock_reason = $3 WHERE username = $1",
            )
            .bind(username)
            .bind(until_db(until))
            .bind(reason)
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn unlock<'a>(&'a self, username: &'a str) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE accounts SET locked_until = NULL, lock_reason = NULL WHERE username = $1",
            )
            .bind(username)
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn quest_steps(&self) -> BoxFuture<'_, Result<Vec<QuestStep>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT quest_id, step, count(*) AS n FROM character_quests WHERE NOT done
                 GROUP BY quest_id, step ORDER BY n DESC, quest_id, step",
            )
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| QuestStep {
                    quest_id: r.get::<i32, _>("quest_id") as u32,
                    step: r.get::<i16, _>("step") as u8,
                    players: r.get::<i64, _>("n") as u32,
                })
                .collect())
        })
    }

    fn market_all(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<ListingPage, StoreError>> {
        Box::pin(async move {
            let total = sqlx::query_scalar::<_, i64>(
                "SELECT count(*) FROM market_listings WHERE status = 0",
            )
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {LISTING_COLUMNS} FROM market_listings WHERE status = 0
                 ORDER BY id DESC LIMIT $1 OFFSET $2"
            ))
            .bind(limit.min(LIST_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(ListingPage {
                rows: rows.iter().map(listing_row).collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn market_remove<'a>(
        &'a self,
        cat: &'a Catalog,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Option<Removed>, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            let row = sqlx::query(&format!(
                "SELECT {LISTING_COLUMNS} FROM market_listings WHERE id = $1 AND status = 0 FOR UPDATE"
            ))
            .bind(big(id))
            .fetch_optional(&mut *tx)
            .await
            .map_err(backend)?;
            let Some(l) = row.as_ref().map(listing_row) else {
                return Ok(None);
            };
            close(&mut tx, l.id, REMOVED, None, now).await?;
            let m = mail::insert_mail(&mut tx, l.seller_id, removed_mail(cat, &l), now).await?;
            tx.commit().await.map_err(backend)?;
            Ok(Some((l, m)))
        })
    }
}
