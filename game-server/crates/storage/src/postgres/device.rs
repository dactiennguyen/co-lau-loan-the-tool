//! Kiểm tra thiết bị của `PgStore` (`crate::device`, migration 0063): một dòng `device_reports` mỗi nhân vật.

use sqlx::postgres::PgRow;
use sqlx::Row as _;

use game_core::device::{DeviceRecord, DeviceReport, Platform};

use super::{backend, big, PgStore};
use crate::{BoxFuture, DeviceStore, StoreError};

const COLUMNS: &str =
    "character_id, platform, flags, checked, app_version, model, os, device_id, evidence, first_at, at, reports";

fn row(r: &PgRow) -> DeviceRecord {
    DeviceRecord {
        character_id: r.get("character_id"),
        report: DeviceReport {
            platform: Platform::from_id(r.get::<i16, _>("platform").clamp(0, 255) as u8),
            flags: r.get::<i32, _>("flags") as u32,
            checked: r.get::<i32, _>("checked") as u32,
            app_version: r.get("app_version"),
            model: r.get("model"),
            os: r.get("os"),
            device_id: r.get("device_id"),
            evidence: r.get("evidence"),
        },
        first_at: r.get::<i64, _>("first_at").max(0) as u64,
        at: r.get::<i64, _>("at").max(0) as u64,
        reports: r.get::<i32, _>("reports").max(0) as u32,
    }
}

impl DeviceStore for PgStore {
    fn device_save<'a>(
        &'a self,
        character_id: i64,
        report: &'a DeviceReport,
        now: u64,
    ) -> BoxFuture<'a, Result<DeviceRecord, StoreError>> {
        Box::pin(async move {
            let sql = format!(
                "INSERT INTO device_reports (character_id, platform, flags, checked, app_version, model, evidence,
                     first_at, at, reports, os, device_id)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $8, 1, $9, $10)
                 ON CONFLICT (character_id) DO UPDATE SET platform = $2, flags = $3, checked = $4,
                     app_version = $5, model = $6, evidence = $7, at = $8, os = $9, device_id = $10,
                     reports = LEAST(device_reports.reports::bigint + 1, 2147483647)::int
                 RETURNING {COLUMNS}"
            );
            let r = sqlx::query(&sql)
                .bind(character_id)
                .bind(report.platform.id() as i16)
                .bind(report.flags as i32)
                .bind(report.checked as i32)
                .bind(&report.app_version)
                .bind(&report.model)
                .bind(&report.evidence)
                .bind(big(now))
                .bind(&report.os)
                .bind(&report.device_id)
                .fetch_one(self.pool())
                .await
                .map_err(backend)?;
            Ok(row(&r))
        })
    }

    fn device_report(
        &self,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Option<DeviceRecord>, StoreError>> {
        Box::pin(async move {
            let sql = format!("SELECT {COLUMNS} FROM device_reports WHERE character_id = $1");
            let r = sqlx::query(&sql)
                .bind(character_id)
                .fetch_optional(self.pool())
                .await
                .map_err(backend)?;
            Ok(r.as_ref().map(row))
        })
    }
}
