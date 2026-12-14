//! Cấu hình gửi email của `PgStore` (`crate::email`, migration 0066): một dòng `email_settings`.

use sqlx::Row as _;

use super::{backend, big, PgStore};
use crate::{BoxFuture, EmailSettingsRow, EmailStore, StoreError};

impl EmailStore for PgStore {
    fn email_settings(&self) -> BoxFuture<'_, Result<Option<EmailSettingsRow>, StoreError>> {
        Box::pin(async move {
            let Some(r) = sqlx::query(
                "SELECT enabled, api_key, sender, updated_at, updated_by FROM email_settings WHERE id = 1",
            )
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?
            else {
                return Ok(None);
            };
            Ok(Some(EmailSettingsRow {
                enabled: r.try_get("enabled").map_err(backend)?,
                api_key: r.try_get("api_key").map_err(backend)?,
                sender: r.try_get("sender").map_err(backend)?,
                updated_at: r.try_get::<i64, _>("updated_at").map_err(backend)?.max(0) as u64,
                updated_by: r.try_get("updated_by").map_err(backend)?,
            }))
        })
    }

    fn email_settings_set(&self, row: EmailSettingsRow) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            sqlx::query(
                "INSERT INTO email_settings (id, enabled, api_key, sender, updated_at, updated_by)
                 VALUES (1, $1, $2, $3, $4, $5)
                 ON CONFLICT (id) DO UPDATE SET enabled = EXCLUDED.enabled, api_key = EXCLUDED.api_key,
                     sender = EXCLUDED.sender, updated_at = EXCLUDED.updated_at,
                     updated_by = EXCLUDED.updated_by",
            )
            .bind(row.enabled)
            .bind(&row.api_key)
            .bind(&row.sender)
            .bind(big(row.updated_at))
            .bind(&row.updated_by)
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(())
        })
    }
}
