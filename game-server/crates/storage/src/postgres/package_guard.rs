//! App nguy hiểm của `PgStore` (`crate::package_guard`, migration 0006): một dòng `package_hits` mỗi máy.

use sqlx::postgres::PgRow;
use sqlx::Row as _;

use game_core::device::Platform;
use game_core::package_guard::{HitGroup, PackageHit};

use super::{backend, big, PgStore};
use crate::{BoxFuture, PackageHitFilter, PackageHitStore, StoreError};

const COLUMNS: &str =
    "device_key, platform, model, os, device_id, ip, username, groups::text AS groups, blocked,
     first_at, at, hits";

fn row(r: &PgRow) -> PackageHit {
    let groups: String = r.get("groups");
    PackageHit {
        device_key: r.get("device_key"),
        platform: Platform::from_id(r.get::<i16, _>("platform").clamp(0, 255) as u8),
        model: r.get("model"),
        os: r.get("os"),
        device_id: r.get("device_id"),
        ip: r.get("ip"),
        username: r.get("username"),
        groups: serde_json::from_str::<Vec<HitGroup>>(&groups).unwrap_or_default(),
        blocked: r.get("blocked"),
        first_at: r.get::<i64, _>("first_at").max(0) as u64,
        at: r.get::<i64, _>("at").max(0) as u64,
        hits: r.get::<i32, _>("hits").max(0) as u32,
    }
}

/// Điều kiện lọc (`$1` chặn hay NULL, `$2` chuỗi tìm đã viết thường hay rỗng), như `package_guard::matches` của bộ nhớ.
const WHERE: &str = "($1::boolean IS NULL OR blocked = $1)
     AND ($2 = '' OR strpos(lower(username), $2) > 0 OR strpos(lower(model), $2) > 0
          OR strpos(lower(device_key), $2) > 0 OR strpos(lower(ip), $2) > 0
          OR EXISTS (SELECT 1 FROM jsonb_array_elements(groups) g
                     WHERE strpos(lower(g->>'name'), $2) > 0
                        OR EXISTS (SELECT 1 FROM jsonb_array_elements_text(g->'packages') p
                                   WHERE strpos(lower(p), $2) > 0)))";

impl PackageHitStore for PgStore {
    fn package_hit_save<'a>(
        &'a self,
        hit: &'a PackageHit,
        bump: bool,
        now: u64,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        Box::pin(async move {
            let groups = serde_json::to_string(&hit.groups).unwrap_or_else(|_| "[]".into());
            sqlx::query(
                "INSERT INTO package_hits (device_key, platform, model, os, device_id, ip, username, groups, blocked,
                     first_at, at, hits)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8::jsonb, $9, $10, $10, $11)
                 ON CONFLICT (device_key) DO UPDATE SET platform = $2, model = $3, os = $4, device_id = $5, ip = $6,
                     username = CASE WHEN $7 = '' THEN package_hits.username ELSE $7 END,
                     groups = $8::jsonb, blocked = $9, at = $10,
                     hits = LEAST(package_hits.hits::bigint + $11, 2147483647)::int",
            )
            .bind(&hit.device_key)
            .bind(hit.platform.id() as i16)
            .bind(&hit.model)
            .bind(&hit.os)
            .bind(&hit.device_id)
            .bind(&hit.ip)
            .bind(&hit.username)
            .bind(groups)
            .bind(hit.blocked)
            .bind(big(now))
            .bind(bump as i32)
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(())
        })
    }

    fn package_hits<'a>(
        &'a self,
        filter: &'a PackageHitFilter,
    ) -> BoxFuture<'a, Result<(Vec<PackageHit>, u64), StoreError>> {
        Box::pin(async move {
            let query = filter.query.trim().to_lowercase();
            let limit = filter.limit.min(crate::PACKAGE_HITS_PAGE_MAX) as i64;
            let sql = format!(
                "SELECT {COLUMNS} FROM package_hits WHERE {WHERE}
                 ORDER BY at DESC, device_key LIMIT $3 OFFSET $4"
            );
            let rows = sqlx::query(&sql)
                .bind(filter.blocked)
                .bind(&query)
                .bind(limit)
                .bind(filter.offset as i64)
                .fetch_all(self.pool())
                .await
                .map_err(backend)?;
            let total: i64 =
                sqlx::query_scalar(&format!("SELECT count(*) FROM package_hits WHERE {WHERE}"))
                    .bind(filter.blocked)
                    .bind(&query)
                    .fetch_one(self.pool())
                    .await
                    .map_err(backend)?;
            Ok((rows.iter().map(row).collect(), total.max(0) as u64))
        })
    }
}
