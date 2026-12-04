//! Phần cấu hình của `PgStore` (`crate::config`, migration 0019, `base_hash` 0041).

use sqlx::postgres::PgRow;
use sqlx::Row;

use super::{backend, big, PgStore};
use crate::config::*;
use crate::{BoxFuture, StoreError};

const COLUMNS: &str = "id, key, value::text AS value, at, actor, note, base_hash";

fn row(r: &PgRow) -> ConfigVersion {
    ConfigVersion {
        id: r.get::<i64, _>("id") as u64,
        key: r.get("key"),
        value: r.get("value"),
        at: r.get::<i64, _>("at").max(0) as u64,
        actor: r.get("actor"),
        note: r.get("note"),
        base_hash: r.get("base_hash"),
    }
}

impl ConfigStore for PgStore {
    fn config_save(&self, v: ConfigVersion) -> BoxFuture<'_, Result<u64, StoreError>> {
        Box::pin(async move {
            let id = sqlx::query_scalar::<_, i64>(
                "INSERT INTO config_versions (key, value, at, actor, note, base_hash)
                 VALUES ($1, $2::jsonb, $3, $4, $5, $6) RETURNING id",
            )
            .bind(&v.key)
            .bind(&v.value)
            .bind(big(v.at))
            .bind(&v.actor)
            .bind(&v.note)
            .bind(&v.base_hash)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(id as u64)
        })
    }

    fn config_latest(&self) -> BoxFuture<'_, Result<Vec<ConfigVersion>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(&format!(
                "SELECT DISTINCT ON (key) {COLUMNS} FROM config_versions ORDER BY key, id DESC"
            ))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows.iter().map(row).collect())
        })
    }

    fn config_history<'a>(
        &'a self,
        key: &'a str,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<ConfigPage, StoreError>> {
        Box::pin(async move {
            let total =
                sqlx::query_scalar::<_, i64>("SELECT count(*) FROM config_versions WHERE key = $1")
                    .bind(key)
                    .fetch_one(self.pool())
                    .await
                    .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM config_versions WHERE key = $1 ORDER BY id DESC LIMIT $2 OFFSET $3"
            ))
            .bind(key)
            .bind(limit.min(CONFIG_HISTORY_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(ConfigPage {
                rows: rows.iter().map(row).collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn config_get(&self, id: u64) -> BoxFuture<'_, Result<Option<ConfigVersion>, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM config_versions WHERE id = $1"
            ))
            .bind(big(id))
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.as_ref().map(row))
        })
    }
}
