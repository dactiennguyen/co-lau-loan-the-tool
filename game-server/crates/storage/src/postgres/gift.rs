//! Mã quà tặng của `PgStore` (migration 0028).

use sqlx::postgres::PgRow;
use sqlx::Row as _;

use super::mail::insert_mail;
use super::{backend as db, big, PgStore};
use crate::{
    BatchCode, BoxFuture, Claimed, GiftBatch, GiftClaim, GiftKeyStat, GiftStats, GiftStore,
    StoreError,
};

const BATCH_COLUMNS: &str = "b.id, b.name, b.template::text AS template, b.per_character, b.disabled, b.created_by,
    b.created_at,
    (SELECT count(*) FROM gift_batch_codes c WHERE c.batch_id = b.id) AS total,
    (SELECT count(*) FROM gift_batch_codes c WHERE c.batch_id = b.id AND c.used_at IS NOT NULL) AS used";

fn batch_row(r: &PgRow) -> Result<GiftBatch, StoreError> {
    let template: String = r.get("template");
    Ok(GiftBatch {
        id: r.get("id"),
        name: r.get("name"),
        template: serde_json::from_str(&template)
            .map_err(|e| StoreError::Backend(format!("gift_batches.template: {e}")))?,
        per_character: r.get("per_character"),
        disabled: r.get("disabled"),
        created_by: r.get("created_by"),
        created_at: r.get::<i64, _>("created_at").max(0) as u64,
        total: r.get::<i64, _>("total").max(0) as u64,
        used: r.get::<i64, _>("used").max(0) as u64,
    })
}

fn code_row(r: &PgRow) -> BatchCode {
    BatchCode {
        code: r.get("code"),
        used_by: r.get("used_by"),
        used_name: r.get("used_name"),
        used_at: r.get::<Option<i64>, _>("used_at").map(|v| v.max(0) as u64),
    }
}

const CODE_COLUMNS: &str =
    "g.code, g.used_by, g.used_at, (SELECT name FROM characters c WHERE c.id = g.used_by) AS used_name";

impl GiftStore for PgStore {
    fn gift_stats(&self, since: u64) -> BoxFuture<'_, Result<GiftStats, StoreError>> {
        Box::pin(async move {
            // Khoá từng mã của lô (`gift-batch:<lô>:<MÃ>`) gộp về lô.
            const STAT_KEY: &str = "CASE WHEN starts_with(k.dedup_key, 'gift-batch:')
                THEN 'gift-batch:' || split_part(k.dedup_key, ':', 2) ELSE k.dedup_key END";
            const GIFT_KEYS: &str =
                "(starts_with(k.dedup_key, 'gift:') OR starts_with(k.dedup_key, 'gift-batch:'))";
            let rows = sqlx::query(&format!(
                "SELECT {STAT_KEY} AS key, count(*) AS used, max(k.at) AS last_at,
                        count(*) FILTER (WHERE m.id IS NOT NULL AND NOT m.claimed) AS unclaimed
                 FROM mail_keys k
                 LEFT JOIN mails m ON m.character_id = k.character_id AND m.dedup_key = k.dedup_key
                 WHERE {GIFT_KEYS}
                 GROUP BY 1 ORDER BY 1"
            ))
            .fetch_all(self.pool())
            .await
            .map_err(db)?;
            let keys = rows
                .iter()
                .map(|r| GiftKeyStat {
                    key: r.get("key"),
                    used: r.get::<i64, _>("used").max(0) as u64,
                    unclaimed: r.get::<i64, _>("unclaimed").max(0) as u64,
                    last_at: r.get::<Option<i64>, _>("last_at").map(|v| v.max(0) as u64),
                })
                .collect();
            let rows = sqlx::query(&format!(
                "SELECT (k.at + 25200000) / 86400000 AS day,
                        starts_with(k.dedup_key, 'gift-batch:') AS batch, count(*) AS n
                 FROM mail_keys k
                 WHERE {GIFT_KEYS} AND k.at >= $1
                 GROUP BY 1, 2 ORDER BY 1, 2"
            ))
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(db)?;
            let daily = rows
                .iter()
                .map(|r| {
                    (
                        r.get::<i64, _>("day"),
                        r.get::<bool, _>("batch"),
                        r.get::<i64, _>("n").max(0) as u64,
                    )
                })
                .collect();
            Ok(GiftStats { keys, daily })
        })
    }

    fn claim_gift(&self, c: GiftClaim, now: u64) -> BoxFuture<'_, Result<Claimed, StoreError>> {
        Box::pin(async move {
            let Some(key) = c.mail.key.clone() else {
                return Err(StoreError::Backend("thư quà thiếu khoá".into()));
            };
            let mut tx = self.pool().begin().await.map_err(db)?;
            // Mọi lần nhận cùng khoá thư chạy lần lượt: đếm tổng lượt rồi thêm không bị chen giữa.
            sqlx::query("SELECT pg_advisory_xact_lock(hashtextextended($1, 28))")
                .bind(&key)
                .execute(&mut *tx)
                .await
                .map_err(db)?;
            let had: bool = sqlx::query_scalar(
                "SELECT EXISTS (SELECT 1 FROM mail_keys WHERE character_id = $1 AND dedup_key = $2)",
            )
            .bind(c.to)
            .bind(&key)
            .fetch_one(&mut *tx)
            .await
            .map_err(db)?;
            if had {
                return Ok(Claimed::Used);
            }
            if c.max_uses > 0 {
                let n: i64 =
                    sqlx::query_scalar("SELECT count(*) FROM mail_keys WHERE dedup_key = $1")
                        .bind(&key)
                        .fetch_one(&mut *tx)
                        .await
                        .map_err(db)?;
                if n >= c.max_uses as i64 {
                    return Ok(Claimed::SoldOut);
                }
            }
            if let Some(code) = &c.batch_code {
                let used: Option<Option<i64>> = sqlx::query_scalar(
                    "SELECT used_at FROM gift_batch_codes WHERE code = $1 FOR UPDATE",
                )
                .bind(code)
                .fetch_optional(&mut *tx)
                .await
                .map_err(db)?;
                if !matches!(used, Some(None)) {
                    return Ok(Claimed::Taken);
                }
            }
            let Some(sent) = insert_mail(&mut tx, c.to, c.mail, now).await? else {
                return Ok(Claimed::Used);
            };
            if let Some(code) = &c.batch_code {
                sqlx::query(
                    "UPDATE gift_batch_codes SET used_by = $2, used_at = $3 WHERE code = $1",
                )
                .bind(code)
                .bind(c.to)
                .bind(big(now))
                .execute(&mut *tx)
                .await
                .map_err(db)?;
            }
            tx.commit().await.map_err(db)?;
            Ok(Claimed::Sent(sent))
        })
    }

    fn gift_batch_insert(&self, b: GiftBatch) -> BoxFuture<'_, Result<GiftBatch, StoreError>> {
        Box::pin(async move {
            let template = serde_json::to_string(&b.template)
                .map_err(|e| StoreError::Backend(e.to_string()))?;
            let id: i64 = sqlx::query_scalar(
                "INSERT INTO gift_batches (name, template, per_character, disabled, created_by, created_at)
                 VALUES ($1, $2::jsonb, $3, $4, $5, $6) RETURNING id",
            )
            .bind(&b.name)
            .bind(template)
            .bind(b.per_character)
            .bind(b.disabled)
            .bind(&b.created_by)
            .bind(big(b.created_at))
            .fetch_one(self.pool())
            .await
            .map_err(db)?;
            Ok(GiftBatch {
                id,
                total: 0,
                used: 0,
                ..b
            })
        })
    }

    fn gift_batch_add_codes(
        &self,
        batch: i64,
        codes: Vec<String>,
    ) -> BoxFuture<'_, Result<Vec<String>, StoreError>> {
        Box::pin(async move {
            sqlx::query_scalar(
                "INSERT INTO gift_batch_codes (code, batch_id)
                 SELECT code, $2 FROM UNNEST($1::text[]) AS t(code)
                 ON CONFLICT (code) DO NOTHING RETURNING code",
            )
            .bind(&codes)
            .bind(batch)
            .fetch_all(self.pool())
            .await
            .map_err(db)
        })
    }

    fn gift_batches(&self) -> BoxFuture<'_, Result<Vec<GiftBatch>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(&format!(
                "SELECT {BATCH_COLUMNS} FROM gift_batches b ORDER BY b.id DESC"
            ))
            .fetch_all(self.pool())
            .await
            .map_err(db)?;
            rows.iter().map(batch_row).collect()
        })
    }

    fn gift_batch(&self, id: i64) -> BoxFuture<'_, Result<Option<GiftBatch>, StoreError>> {
        Box::pin(async move {
            let row = sqlx::query(&format!(
                "SELECT {BATCH_COLUMNS} FROM gift_batches b WHERE b.id = $1"
            ))
            .bind(id)
            .fetch_optional(self.pool())
            .await
            .map_err(db)?;
            row.as_ref().map(batch_row).transpose()
        })
    }

    fn gift_batch_of_code<'a>(
        &'a self,
        code: &'a str,
    ) -> BoxFuture<'a, Result<Option<(GiftBatch, BatchCode)>, StoreError>> {
        Box::pin(async move {
            let Some(row) = sqlx::query(&format!(
                "SELECT g.batch_id, {CODE_COLUMNS} FROM gift_batch_codes g WHERE g.code = $1"
            ))
            .bind(code)
            .fetch_optional(self.pool())
            .await
            .map_err(db)?
            else {
                return Ok(None);
            };
            let Some(b) = self.gift_batch(row.get("batch_id")).await? else {
                return Ok(None);
            };
            Ok(Some((b, code_row(&row))))
        })
    }

    fn gift_batch_codes(
        &self,
        batch: i64,
        used: Option<bool>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<(Vec<BatchCode>, u64), StoreError>> {
        Box::pin(async move {
            let filter =
                "g.batch_id = $1 AND ($2::boolean IS NULL OR (g.used_at IS NOT NULL) = $2)";
            let total: i64 = sqlx::query_scalar(&format!(
                "SELECT count(*) FROM gift_batch_codes g WHERE {filter}"
            ))
            .bind(batch)
            .bind(used)
            .fetch_one(self.pool())
            .await
            .map_err(db)?;
            let rows = sqlx::query(&format!(
                "SELECT {CODE_COLUMNS} FROM gift_batch_codes g WHERE {filter} ORDER BY g.code LIMIT $3 OFFSET $4"
            ))
            .bind(batch)
            .bind(used)
            .bind(limit as i64)
            .bind(offset as i64)
            .fetch_all(self.pool())
            .await
            .map_err(db)?;
            Ok((rows.iter().map(code_row).collect(), total.max(0) as u64))
        })
    }

    fn gift_batch_set_disabled(
        &self,
        id: i64,
        disabled: bool,
    ) -> BoxFuture<'_, Result<Option<GiftBatch>, StoreError>> {
        Box::pin(async move {
            let n = sqlx::query("UPDATE gift_batches SET disabled = $2 WHERE id = $1")
                .bind(id)
                .bind(disabled)
                .execute(self.pool())
                .await
                .map_err(db)?;
            if n.rows_affected() == 0 {
                return Ok(None);
            }
            self.gift_batch(id).await
        })
    }

    fn gift_batch_set_time(
        &self,
        id: i64,
        from: Option<String>,
        until: Option<String>,
    ) -> BoxFuture<'_, Result<Option<GiftBatch>, StoreError>> {
        Box::pin(async move {
            // Không đặt thì bỏ hẳn khoá, như `GiftCode` ghi ra JSON.
            let n = sqlx::query(
                "UPDATE gift_batches SET template = (template - 'from' - 'until')
                     || jsonb_strip_nulls(jsonb_build_object('from', $2::text, 'until', $3::text))
                 WHERE id = $1",
            )
            .bind(id)
            .bind(from)
            .bind(until)
            .execute(self.pool())
            .await
            .map_err(db)?;
            if n.rows_affected() == 0 {
                return Ok(None);
            }
            self.gift_batch(id).await
        })
    }
}
