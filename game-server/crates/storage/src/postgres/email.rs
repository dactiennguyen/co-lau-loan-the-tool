//! Cấu hình gửi email của `PgStore` (`crate::email`, bảng `email_settings`, `email_providers`, `email_sends`) và xác minh Gmail (`email_verify_settings`).

use game_core::recover::MailProvider;
use sqlx::Row as _;

use super::{add_account, backend, big, PgStore};
use crate::{
    BoxFuture, EmailSettingsRow, EmailStore, ProviderRow, StoreError, VerifiedGmail, VerifyCounts,
    VerifySaved, VerifySettingsRow,
};

impl EmailStore for PgStore {
    fn email_settings(&self) -> BoxFuture<'_, Result<Option<EmailSettingsRow>, StoreError>> {
        Box::pin(async move {
            let Some(r) = sqlx::query(
                "SELECT enabled, sender, updated_at, updated_by FROM email_settings WHERE id = 1",
            )
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?
            else {
                return Ok(None);
            };
            let mut row = EmailSettingsRow {
                enabled: r.try_get("enabled").map_err(backend)?,
                sender: r.try_get("sender").map_err(backend)?,
                updated_at: r.try_get::<i64, _>("updated_at").map_err(backend)?.max(0) as u64,
                updated_by: r.try_get("updated_by").map_err(backend)?,
                ..EmailSettingsRow::default()
            };
            let providers = sqlx::query(
                "SELECT provider, enabled, api_key, priority, day_limit, month_limit FROM email_providers",
            )
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            for r in providers {
                let code: String = r.try_get("provider").map_err(backend)?;
                let Some(p) = MailProvider::from_code(&code) else {
                    continue;
                };
                *row.provider_mut(p) = ProviderRow {
                    enabled: r.try_get("enabled").map_err(backend)?,
                    api_key: r.try_get("api_key").map_err(backend)?,
                    priority: r
                        .try_get::<i16, _>("priority")
                        .map_err(backend)?
                        .clamp(1, 255) as u8,
                    day_limit: r.try_get::<i32, _>("day_limit").map_err(backend)?.max(0) as u32,
                    month_limit: r.try_get::<i32, _>("month_limit").map_err(backend)?.max(0) as u32,
                };
            }
            Ok(Some(row))
        })
    }

    fn email_settings_set(&self, row: EmailSettingsRow) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            sqlx::query(
                "INSERT INTO email_settings (id, enabled, sender, updated_at, updated_by)
                 VALUES (1, $1, $2, $3, $4)
                 ON CONFLICT (id) DO UPDATE SET enabled = EXCLUDED.enabled, sender = EXCLUDED.sender,
                     updated_at = EXCLUDED.updated_at, updated_by = EXCLUDED.updated_by",
            )
            .bind(row.enabled)
            .bind(&row.sender)
            .bind(big(row.updated_at))
            .bind(&row.updated_by)
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            for p in MailProvider::ALL {
                let r = row.provider(p);
                sqlx::query(
                    "INSERT INTO email_providers (provider, enabled, api_key, priority, day_limit, month_limit)
                     VALUES ($1, $2, $3, $4, $5, $6)
                     ON CONFLICT (provider) DO UPDATE SET enabled = EXCLUDED.enabled, api_key = EXCLUDED.api_key,
                         priority = EXCLUDED.priority, day_limit = EXCLUDED.day_limit,
                         month_limit = EXCLUDED.month_limit",
                )
                .bind(p.code())
                .bind(r.enabled)
                .bind(&r.api_key)
                .bind(i16::from(r.priority))
                .bind(i32::try_from(r.day_limit).unwrap_or(i32::MAX))
                .bind(i32::try_from(r.month_limit).unwrap_or(i32::MAX))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            tx.commit().await.map_err(backend)?;
            Ok(())
        })
    }

    fn email_sent(
        &self,
        provider: MailProvider,
        day: i64,
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            sqlx::query(
                "INSERT INTO email_sends (provider, day, sent) VALUES ($1, DATE '1970-01-01' + $2::integer, 1)
                 ON CONFLICT (provider, day) DO UPDATE SET sent = email_sends.sent + 1",
            )
            .bind(provider.code())
            .bind(i32::try_from(day).unwrap_or(0))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(())
        })
    }

    fn email_sends_since(
        &self,
        from: i64,
    ) -> BoxFuture<'_, Result<Vec<crate::DaySends>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT provider, (day - DATE '1970-01-01')::integer AS d, sent FROM email_sends
                 WHERE day >= DATE '1970-01-01' + $1::integer",
            )
            .bind(i32::try_from(from).unwrap_or(0))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let mut out = Vec::with_capacity(rows.len());
            for r in rows {
                let code: String = r.try_get("provider").map_err(backend)?;
                let Some(p) = MailProvider::from_code(&code) else {
                    continue;
                };
                let day: i32 = r.try_get("d").map_err(backend)?;
                let sent: i32 = r.try_get("sent").map_err(backend)?;
                out.push((p, i64::from(day), sent.max(0) as u32));
            }
            Ok(out)
        })
    }

    fn verify_settings(&self) -> BoxFuture<'_, Result<Option<VerifySettingsRow>, StoreError>> {
        Box::pin(async move {
            let Some(r) = sqlx::query(
                "SELECT rules, updated_at, updated_by FROM email_verify_settings WHERE id = 1",
            )
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?
            else {
                return Ok(None);
            };
            let rules: serde_json::Value = r.try_get("rules").map_err(backend)?;
            Ok(Some(VerifySettingsRow {
                rules: serde_json::from_value(rules)
                    .map_err(|e| StoreError::Backend(e.to_string()))?,
                updated_at: r.try_get::<i64, _>("updated_at").map_err(backend)?.max(0) as u64,
                updated_by: r.try_get("updated_by").map_err(backend)?,
            }))
        })
    }

    fn verify_settings_set(&self, row: VerifySettingsRow) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let rules =
                serde_json::to_value(&row.rules).map_err(|e| StoreError::Backend(e.to_string()))?;
            sqlx::query(
                "INSERT INTO email_verify_settings (id, rules, updated_at, updated_by)
                 VALUES (1, $1, $2, $3)
                 ON CONFLICT (id) DO UPDATE SET rules = EXCLUDED.rules, updated_at = EXCLUDED.updated_at,
                     updated_by = EXCLUDED.updated_by",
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

    fn set_verified<'a>(
        &'a self,
        username: &'a str,
        gmail: VerifiedGmail<'a>,
    ) -> BoxFuture<'a, Result<VerifySaved, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            if let (Some(key), true) = (gmail.key, gmail.per_key > 0) {
                // Một hòm Gmail, một lượt: đếm rồi ghi không xen với tài khoản khác cùng hòm.
                lock_key(&mut tx, key).await?;
                let used: i64 = sqlx::query_scalar(
                    "SELECT count(*) FROM accounts WHERE email_key = $1 AND username <> $2",
                )
                .bind(key)
                .bind(username)
                .fetch_one(&mut *tx)
                .await
                .map_err(backend)?;
                if used >= i64::from(gmail.per_key) {
                    return Ok(VerifySaved::KeyFull);
                }
            }
            let r = sqlx::query(
                "UPDATE accounts SET email_key = $3, email_verified_at = $4 WHERE username = $1 AND email = $2",
            )
            .bind(username)
            .bind(gmail.email)
            .bind(gmail.key)
            .bind(big(gmail.at))
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            tx.commit().await.map_err(backend)?;
            Ok(if r.rows_affected() > 0 {
                VerifySaved::Done
            } else {
                VerifySaved::NoAccount
            })
        })
    }

    fn clear_verified<'a>(&'a self, username: &'a str) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE accounts SET email_key = NULL, email_verified_at = NULL WHERE username = $1",
            )
            .bind(username)
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn verified_with<'a>(
        &'a self,
        key: &'a str,
        except: &'a str,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        Box::pin(async move {
            let n: i64 = sqlx::query_scalar(
                "SELECT count(*) FROM accounts WHERE email_key = $1 AND username <> $2",
            )
            .bind(key)
            .bind(except)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(n.max(0) as u64)
        })
    }

    fn registered_with<'a>(
        &'a self,
        key: &'a str,
        except: &'a str,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        Box::pin(async move { registered(self.pool(), key, except).await })
    }

    fn register_account<'a>(
        &'a self,
        account: game_core::model::Account,
        key: &'a str,
        max: u32,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            lock_key(&mut tx, key).await?;
            if registered(&mut *tx, key, "").await? >= u64::from(max) {
                return Ok(false);
            }
            add_account(&mut *tx, &account).await?;
            tx.commit().await.map_err(backend)?;
            Ok(true)
        })
    }

    fn set_email<'a>(
        &'a self,
        username: &'a str,
        email: &'a str,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE accounts SET email = $2, email_key = NULL, email_verified_at = NULL WHERE username = $1",
            )
            .bind(username)
            .bind(email)
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn verify_counts(&self, per_key: u32) -> BoxFuture<'_, Result<VerifyCounts, StoreError>> {
        Box::pin(async move {
            let (verified, total, stuck): (i64, i64, i64) = sqlx::query_as(
                "SELECT coalesce(sum(v), 0)::BIGINT, coalesce(sum(v + u), 0)::BIGINT,
                        coalesce(sum(CASE WHEN key IS NULL THEN u
                                          WHEN $1::BIGINT = 0 THEN 0
                                          ELSE greatest(u - greatest($1::BIGINT - v, 0), 0) END), 0)::BIGINT
                 FROM (SELECT gmail_key(email) AS key, count(email_verified_at) AS v,
                              count(*) - count(email_verified_at) AS u
                       FROM accounts GROUP BY 1) k",
            )
            .bind(i64::from(per_key))
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let n = |v: i64| v.max(0) as u64;
            Ok(VerifyCounts {
                verified: n(verified),
                total: n(total),
                stuck: n(stuck),
            })
        })
    }
}

/// Khoá hòm Gmail `key` tới hết transaction: đếm rồi ghi không xen với tài khoản khác cùng hòm.
async fn lock_key(tx: &mut sqlx::PgConnection, key: &str) -> Result<(), StoreError> {
    sqlx::query("SELECT pg_advisory_xact_lock(hashtextextended($1, 70))")
        .bind(key)
        .execute(tx)
        .await
        .map_err(backend)?;
    Ok(())
}

async fn registered<'c>(
    db: impl sqlx::PgExecutor<'c>,
    key: &str,
    except: &str,
) -> Result<u64, StoreError> {
    let n: i64 = sqlx::query_scalar(
        "SELECT count(*) FROM accounts WHERE gmail_key(email) = $1 AND username <> $2",
    )
    .bind(key)
    .bind(except)
    .fetch_one(db)
    .await
    .map_err(backend)?;
    Ok(n.max(0) as u64)
}
