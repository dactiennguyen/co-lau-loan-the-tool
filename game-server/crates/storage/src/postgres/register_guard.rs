//! Chống lập nick của `PgStore` (`crate::register_guard`, migration 0087).

use sqlx::Row as _;

use game_core::register_guard::SignupCounts;

use super::{backend, big, PgStore};
use crate::register_guard::SIGNUP_KEEP_MS;
use crate::{BoxFuture, GuardSettingsRow, GuardStore, Signup, StoreError};

impl GuardStore for PgStore {
    fn guard_settings(&self) -> BoxFuture<'_, Result<Option<GuardSettingsRow>, StoreError>> {
        Box::pin(async move {
            let Some(r) = sqlx::query(
                "SELECT rules, updated_at, updated_by FROM register_guard_settings WHERE id = 1",
            )
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?
            else {
                return Ok(None);
            };
            let rules: serde_json::Value = r.try_get("rules").map_err(backend)?;
            Ok(Some(GuardSettingsRow {
                rules: serde_json::from_value(rules)
                    .map_err(|e| StoreError::Backend(e.to_string()))?,
                updated_at: r.try_get::<i64, _>("updated_at").map_err(backend)?.max(0) as u64,
                updated_by: r.try_get("updated_by").map_err(backend)?,
            }))
        })
    }

    fn guard_settings_set(&self, row: GuardSettingsRow) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let rules =
                serde_json::to_value(&row.rules).map_err(|e| StoreError::Backend(e.to_string()))?;
            sqlx::query(
                "INSERT INTO register_guard_settings (id, rules, updated_at, updated_by)
                 VALUES (1, $1, $2, $3)
                 ON CONFLICT (id) DO UPDATE SET rules = EXCLUDED.rules,
                     updated_at = EXCLUDED.updated_at, updated_by = EXCLUDED.updated_by",
            )
            .bind(rules)
            .bind(big(row.updated_at))
            .bind(&row.updated_by)
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(())
        })
    }

    fn signup_add<'a>(&'a self, s: Signup<'a>) -> BoxFuture<'a, Result<(), StoreError>> {
        Box::pin(async move {
            sqlx::query("DELETE FROM signup_log WHERE at < $1")
                .bind(big(s.at.saturating_sub(SIGNUP_KEEP_MS)))
                .execute(self.pool())
                .await
                .map_err(backend)?;
            sqlx::query("INSERT INTO signup_log (at, ip, subnet) VALUES ($1, $2, $3)")
                .bind(big(s.at))
                .bind(s.ip)
                .bind(s.subnet)
                .execute(self.pool())
                .await
                .map_err(backend)?;
            Ok(())
        })
    }

    fn signup_counts<'a>(
        &'a self,
        ip: &'a str,
        subnet: &'a str,
        since: u64,
    ) -> BoxFuture<'a, Result<SignupCounts, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "SELECT count(*) FILTER (WHERE ip = $1) AS ip, count(*) FILTER (WHERE subnet = $2) AS subnet,
                     count(*) AS total
                 FROM signup_log WHERE at >= $3",
            )
            .bind(ip)
            .bind(subnet)
            .bind(big(since))
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let n = |k: &str| -> Result<u64, StoreError> {
                Ok(r.try_get::<i64, _>(k).map_err(backend)?.max(0) as u64)
            };
            Ok(SignupCounts {
                ip: n("ip")?,
                subnet: n("subnet")?,
                total: n("total")?,
            })
        })
    }
}
