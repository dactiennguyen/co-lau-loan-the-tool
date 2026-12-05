//! Thông báo hẹn giờ của `PgStore` (`crate::announce`, migration 0045).

use sqlx::postgres::PgRow;
use sqlx::Row;

use game_core::announce::{Announcement, Repeat};

use super::{backend, big, PgStore};
use crate::{AnnounceStore, BoxFuture, StoreError};

const COLUMNS: &str =
    "id, text, start_at, end_at, repeat_kind, repeat_value, mail_title, enabled, last_slot, \
     sent_at, sent_count, mailed_at, created_by, created_at, updated_by, updated_at";

fn ms(v: Option<i64>) -> Option<u64> {
    v.map(|t| t.max(0) as u64)
}

fn row(r: &PgRow) -> Announcement {
    let kind = r.get::<i16, _>("repeat_kind").clamp(0, 255) as u8;
    let value = r.get::<i32, _>("repeat_value").max(0) as u32;
    Announcement {
        id: r.get::<i64, _>("id").max(0) as u64,
        text: r.get("text"),
        start_at: r.get::<i64, _>("start_at").max(0) as u64,
        end_at: ms(r.get("end_at")),
        // Bảng có CHECK 0–2 nên luôn đọc được.
        repeat: Repeat::from_parts(kind, value).unwrap_or(Repeat::Once),
        mail_title: r.get("mail_title"),
        enabled: r.get("enabled"),
        last_slot: ms(r.get("last_slot")),
        sent_at: ms(r.get("sent_at")),
        sent_count: r.get::<i32, _>("sent_count").max(0) as u32,
        mailed_at: ms(r.get("mailed_at")),
        created_by: r.get("created_by"),
        created_at: r.get::<i64, _>("created_at").max(0) as u64,
        updated_by: r.get("updated_by"),
        updated_at: r.get::<i64, _>("updated_at").max(0) as u64,
    }
}

impl AnnounceStore for PgStore {
    fn announcements(&self) -> BoxFuture<'_, Result<Vec<Announcement>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(&format!("SELECT {COLUMNS} FROM announcements ORDER BY id"))
                .fetch_all(self.pool())
                .await
                .map_err(backend)?;
            Ok(rows.iter().map(row).collect())
        })
    }

    fn announcement(&self, id: u64) -> BoxFuture<'_, Result<Option<Announcement>, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM announcements WHERE id = $1"
            ))
            .bind(big(id))
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.as_ref().map(row))
        })
    }

    fn announcement_insert(
        &self,
        a: Announcement,
    ) -> BoxFuture<'_, Result<Announcement, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!(
                "INSERT INTO announcements (text, start_at, end_at, repeat_kind, repeat_value, mail_title, enabled,
                     last_slot, sent_at, sent_count, mailed_at, created_by, created_at, updated_by, updated_at)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15)
                 RETURNING {COLUMNS}"
            ))
            .bind(&a.text)
            .bind(big(a.start_at))
            .bind(a.end_at.map(big))
            .bind(a.repeat.kind() as i16)
            .bind(a.repeat.value().min(i32::MAX as u32) as i32)
            .bind(&a.mail_title)
            .bind(a.enabled)
            .bind(a.last_slot.map(big))
            .bind(a.sent_at.map(big))
            .bind(a.sent_count.min(i32::MAX as u32) as i32)
            .bind(a.mailed_at.map(big))
            .bind(&a.created_by)
            .bind(big(a.created_at))
            .bind(&a.updated_by)
            .bind(big(a.updated_at))
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(row(&r))
        })
    }

    fn announcement_update<'a>(
        &'a self,
        a: &'a Announcement,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE announcements SET text = $2, start_at = $3, end_at = $4, repeat_kind = $5,
                     repeat_value = $6, mail_title = $7, enabled = $8, last_slot = $9, updated_by = $10,
                     updated_at = $11
                 WHERE id = $1",
            )
            .bind(big(a.id))
            .bind(&a.text)
            .bind(big(a.start_at))
            .bind(a.end_at.map(big))
            .bind(a.repeat.kind() as i16)
            .bind(a.repeat.value().min(i32::MAX as u32) as i32)
            .bind(&a.mail_title)
            .bind(a.enabled)
            .bind(a.last_slot.map(big))
            .bind(&a.updated_by)
            .bind(big(a.updated_at))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn announcement_delete(&self, id: u64) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query("DELETE FROM announcements WHERE id = $1")
                .bind(big(id))
                .execute(self.pool())
                .await
                .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn announcement_claim(
        &self,
        id: u64,
        slot: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE announcements SET last_slot = $2, sent_at = $3, sent_count = sent_count + 1
                 WHERE id = $1 AND enabled AND (last_slot IS NULL OR last_slot < $2)",
            )
            .bind(big(id))
            .bind(big(slot))
            .bind(big(now))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn announcement_sent(&self, id: u64, now: u64) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE announcements SET sent_at = $2, sent_count = sent_count + 1 WHERE id = $1",
            )
            .bind(big(id))
            .bind(big(now))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn announcement_mail_claim(
        &self,
        id: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE announcements SET mailed_at = $2 WHERE id = $1 AND mailed_at IS NULL",
            )
            .bind(big(id))
            .bind(big(now))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }
}
