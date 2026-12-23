//! Hoàn đồ của `PgStore` (`crate::restore`, migration 0046).

use sqlx::postgres::PgRow;
use sqlx::Row;

use game_core::admin::restore::RestoreSource;
use game_core::mail::{Mail, NewMail};

use super::mail::insert_mail;
use super::{backend, big, PgStore};
use crate::restore::*;
use crate::{BoxFuture, StoreError};

const COLUMNS: &str =
    "source, row_id, character_id, at, actor, reason, mail_id, sent::text AS sent";

fn row(r: &PgRow) -> Option<RestoreRecord> {
    let sent: String = r.get("sent");
    Some(RestoreRecord {
        source: RestoreSource::from_code(r.get::<&str, _>("source"))?,
        row_id: r.get::<i64, _>("row_id").max(0) as u64,
        character_id: r.get("character_id"),
        at: r.get::<i64, _>("at").max(0) as u64,
        actor: r.get("actor"),
        reason: r.get("reason"),
        mail_id: r.get::<Option<i64>, _>("mail_id").map(|v| v.max(0) as u64),
        sent: serde_json::from_str(&sent).unwrap_or_default(),
    })
}

impl RestoreStore for PgStore {
    fn restore_send(
        &self,
        mut rec: RestoreRecord,
        mail: NewMail,
    ) -> BoxFuture<'_, Result<Option<(RestoreRecord, Mail)>, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            let fresh = sqlx::query(
                "INSERT INTO restores (source, row_id, character_id, at, actor, reason, sent)
                 VALUES ($1, $2, $3, $4, $5, $6, $7::jsonb) ON CONFLICT DO NOTHING",
            )
            .bind(rec.source.code())
            .bind(big(rec.row_id))
            .bind(rec.character_id)
            .bind(big(rec.at))
            .bind(&rec.actor)
            .bind(&rec.reason)
            .bind(rec.sent.to_string())
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            if fresh.rows_affected() == 0 {
                return Ok(None);
            }
            // Khoá thư đã dùng (dòng `restores` bị xoá tay): bỏ cả lần này.
            let Some(m) = insert_mail(&mut tx, rec.character_id, mail, rec.at).await? else {
                return Ok(None);
            };
            sqlx::query("UPDATE restores SET mail_id = $3 WHERE source = $1 AND row_id = $2")
                .bind(rec.source.code())
                .bind(big(rec.row_id))
                .bind(big(m.id))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            tx.commit().await.map_err(backend)?;
            rec.mail_id = Some(m.id);
            Ok(Some((rec, m)))
        })
    }

    fn restores_of<'a>(
        &'a self,
        source: RestoreSource,
        ids: &'a [u64],
    ) -> BoxFuture<'a, Result<Vec<RestoreRecord>, StoreError>> {
        Box::pin(async move {
            if ids.is_empty() {
                return Ok(Vec::new());
            }
            let ids: Vec<i64> = ids.iter().map(|&i| big(i)).collect();
            let rows = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM restores WHERE source = $1 AND row_id = ANY($2)"
            ))
            .bind(source.code())
            .bind(&ids)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows.iter().filter_map(row).collect())
        })
    }
}
