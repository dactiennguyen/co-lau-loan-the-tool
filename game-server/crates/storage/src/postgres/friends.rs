//! Bạn bè của `PgStore` (migration 0020).

use sqlx::Row as _;

use game_core::common::time::now_ms;
use game_core::friends::{Added, Friend};

use super::PgStore;
use crate::{BoxFuture, FriendStore, StoreError};

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

impl FriendStore for PgStore {
    fn friends(&self, owner: i64) -> BoxFuture<'_, Result<Vec<Friend>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT c.id, c.name, c.level FROM friends f JOIN characters c ON c.id = f.friend_id
                 WHERE f.owner_id = $1",
            )
            .bind(owner)
            .fetch_all(&self.pool)
            .await
            .map_err(db)?;
            Ok(rows
                .iter()
                .map(|r| Friend {
                    id: r.get("id"),
                    name: r.get("name"),
                    level: r.get::<i32, _>("level").clamp(0, u16::MAX as i32) as u16,
                })
                .collect())
        })
    }

    fn add_friend(
        &self,
        owner: i64,
        friend: i64,
        max: usize,
    ) -> BoxFuture<'_, Result<Added, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(db)?;
            // Khoá dòng nhân vật của người thêm: hai lần thêm cùng lúc không vượt `max`.
            sqlx::query("SELECT id FROM characters WHERE id = $1 FOR NO KEY UPDATE")
                .bind(owner)
                .fetch_optional(&mut *tx)
                .await
                .map_err(db)?;
            let Some(name) =
                sqlx::query_scalar::<_, String>("SELECT name FROM characters WHERE id = $1")
                    .bind(friend)
                    .fetch_optional(&mut *tx)
                    .await
                    .map_err(db)?
            else {
                return Ok(Added::NoSuchCharacter);
            };
            let have: Option<i64> = sqlx::query_scalar(
                "SELECT friend_id FROM friends WHERE owner_id = $1 AND friend_id = $2",
            )
            .bind(owner)
            .bind(friend)
            .fetch_optional(&mut *tx)
            .await
            .map_err(db)?;
            if have.is_some() {
                return Ok(Added::Already(name));
            }
            let n: i64 = sqlx::query_scalar("SELECT count(*) FROM friends WHERE owner_id = $1")
                .bind(owner)
                .fetch_one(&mut *tx)
                .await
                .map_err(db)?;
            if n as usize >= max {
                return Ok(Added::Full);
            }
            sqlx::query(
                "INSERT INTO friends (owner_id, friend_id, created_at) VALUES ($1, $2, $3)",
            )
            .bind(owner)
            .bind(friend)
            .bind(now_ms().min(i64::MAX as u64) as i64)
            .execute(&mut *tx)
            .await
            .map_err(db)?;
            tx.commit().await.map_err(db)?;
            Ok(Added::Added(name))
        })
    }

    fn remove_friend(
        &self,
        owner: i64,
        friend: i64,
    ) -> BoxFuture<'_, Result<Option<String>, StoreError>> {
        Box::pin(async move {
            sqlx::query_scalar(
                "WITH gone AS (DELETE FROM friends WHERE owner_id = $1 AND friend_id = $2 RETURNING friend_id)
                 SELECT c.name FROM gone JOIN characters c ON c.id = gone.friend_id",
            )
            .bind(owner)
            .bind(friend)
            .fetch_optional(&self.pool)
            .await
            .map_err(db)
        })
    }

    fn character_name(&self, id: i64) -> BoxFuture<'_, Result<Option<String>, StoreError>> {
        Box::pin(async move {
            sqlx::query_scalar("SELECT name FROM characters WHERE id = $1")
                .bind(id)
                .fetch_optional(&self.pool)
                .await
                .map_err(db)
        })
    }
}
