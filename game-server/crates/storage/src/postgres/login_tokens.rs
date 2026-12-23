//! Mã ghi nhớ máy của `PgStore` (`crate::login_tokens`, migration 0088).

use sqlx::Row as _;

use super::{backend, big, PgStore};
use crate::{BoxFuture, LoginTokenStore, LoginTokenUse, NewLoginToken, StoreError};

/// Xoá mọi mã ghi nhớ của tài khoản, trong transaction đang đổi mật khẩu hay khoá tài khoản (đã giữ khoá dòng `accounts`).
pub(super) async fn forget_devices(
    tx: &mut sqlx::Transaction<'_, sqlx::Postgres>,
    username: &str,
) -> Result<(), StoreError> {
    sqlx::query("DELETE FROM login_tokens WHERE username = $1")
        .bind(username)
        .execute(&mut **tx)
        .await
        .map_err(backend)?;
    Ok(())
}

impl LoginTokenStore for PgStore {
    fn login_token_add<'a>(
        &'a self,
        t: NewLoginToken<'a>,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            // Khoá dòng tài khoản: lần đổi mật khẩu hay lệnh khoá tài khoản chạy cùng lúc hoặc xong trước (băm khác hay đang
            // khoá: không cấp), hoặc chờ tới khi mã này đã ghi rồi xoá nó.
            let row = sqlx::query(
                "SELECT hash, COALESCE(locked_until, 0) > $2 AS locked FROM accounts
                 WHERE username = $1 FOR UPDATE",
            )
            .bind(t.username)
            .bind(big(t.now))
            .fetch_optional(&mut *tx)
            .await
            .map_err(backend)?;
            let known = match row {
                Some(r) => {
                    r.try_get::<Vec<u8>, _>("hash").map_err(backend)? == t.password
                        && !r.try_get::<bool, _>("locked").map_err(backend)?
                }
                None => false,
            };
            if !known {
                return Ok(false);
            }
            sqlx::query(
                "DELETE FROM login_tokens
                 WHERE username = $1 AND (expires_at <= $2 OR ($3 <> '' AND device_id = $3))",
            )
            .bind(t.username)
            .bind(big(t.now))
            .bind(t.device_id)
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            sqlx::query(
                "INSERT INTO login_tokens (token_hash, username, device_id, created_at, last_used_at, expires_at)
                 VALUES ($1, $2, $3, $4, $4, $5)",
            )
            .bind(&t.token[..])
            .bind(t.username)
            .bind(t.device_id)
            .bind(big(t.now))
            .bind(big(t.expires_at))
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            // Thừa thì bỏ mã lâu không dùng nhất (không bao giờ là mã vừa thêm).
            sqlx::query(
                "DELETE FROM login_tokens WHERE token_hash IN (
                     SELECT token_hash FROM login_tokens WHERE username = $1 AND token_hash <> $2
                     ORDER BY last_used_at DESC, created_at DESC, token_hash DESC OFFSET $3)",
            )
            .bind(t.username)
            .bind(&t.token[..])
            .bind(big(t.keep.saturating_sub(1) as u64))
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            tx.commit().await.map_err(backend)?;
            Ok(true)
        })
    }

    fn login_token_use<'a>(
        &'a self,
        u: LoginTokenUse<'a>,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE login_tokens SET last_used_at = $3, expires_at = $4
                 WHERE token_hash = $1 AND username = $2 AND expires_at > $3",
            )
            .bind(&u.token[..])
            .bind(u.username)
            .bind(big(u.now))
            .bind(big(u.expires_at))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn login_token_remove<'a>(
        &'a self,
        username: &'a str,
        token: [u8; 32],
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query("DELETE FROM login_tokens WHERE token_hash = $1 AND username = $2")
                .bind(&token[..])
                .bind(username)
                .execute(self.pool())
                .await
                .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn login_token_count<'a>(
        &'a self,
        username: &'a str,
        now: u64,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        Box::pin(async move {
            let n: i64 = sqlx::query_scalar(
                "SELECT count(*) FROM login_tokens WHERE username = $1 AND expires_at > $2",
            )
            .bind(username)
            .bind(big(now))
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(n.max(0) as u64)
        })
    }
}
