//! Số liệu vận hành của `PgStore` (migration 0038): bảng `player_days`, `online_samples`.

use game_core::common::Date;
use sqlx::Row;

use super::{backend, big, PgStore};
use crate::metrics::{Cohort, DayCount, MetricsStore, ONLINE_KEEP_MS};
use crate::{BoxFuture, StoreError};

/// `yyyy-mm-dd` của ngày số `day`, để so với cột `DATE` (`$1::date`).
fn date(day: i64) -> String {
    let d = Date::from_days(day);
    format!("{:04}-{:02}-{:02}", d.year, d.month, d.day)
}

fn count(r: &sqlx::postgres::PgRow, col: &str) -> u32 {
    r.get::<i64, _>(col).clamp(0, u32::MAX as i64) as u32
}

/// Số ngày của cột `day` (`DATE`) tính từ 01/01/1970.
const DAY: &str = "(day - DATE '1970-01-01')::bigint";

impl MetricsStore for PgStore {
    fn mark_signup<'a>(
        &'a self,
        username: &'a str,
        day: i64,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        Box::pin(async move {
            sqlx::query(
                "INSERT INTO player_days (day, username, signup) VALUES ($1::date, $2, TRUE)
                 ON CONFLICT (day, username) DO UPDATE SET signup = TRUE WHERE NOT player_days.signup",
            )
            .bind(date(day))
            .bind(username)
            .execute(&self.pool)
            .await
            .map_err(backend)?;
            Ok(())
        })
    }

    fn mark_active<'a>(
        &'a self,
        username: &'a str,
        day: i64,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        Box::pin(async move {
            sqlx::query(
                "INSERT INTO player_days (day, username, active) VALUES ($1::date, $2, TRUE)
                 ON CONFLICT (day, username) DO UPDATE SET active = TRUE WHERE NOT player_days.active",
            )
            .bind(date(day))
            .bind(username)
            .execute(&self.pool)
            .await
            .map_err(backend)?;
            Ok(())
        })
    }

    fn sample_online(&self, at: u64, online: u32) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(backend)?;
            sqlx::query(
                "INSERT INTO online_samples (at, online) VALUES ($1, $2)
                 ON CONFLICT (at) DO UPDATE SET online = EXCLUDED.online",
            )
            .bind(big(at))
            .bind(online.min(i32::MAX as u32) as i32)
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            sqlx::query("DELETE FROM online_samples WHERE at < $1")
                .bind(big(at.saturating_sub(ONLINE_KEEP_MS)))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            tx.commit().await.map_err(backend)?;
            Ok(())
        })
    }

    fn online_samples(
        &self,
        from: u64,
        to: u64,
    ) -> BoxFuture<'_, Result<Vec<(u64, u32)>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT at, online FROM online_samples WHERE at BETWEEN $1 AND $2 ORDER BY at",
            )
            .bind(big(from))
            .bind(big(to))
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| {
                    (
                        r.get::<i64, _>("at").max(0) as u64,
                        r.get::<i32, _>("online").max(0) as u32,
                    )
                })
                .collect())
        })
    }

    fn day_counts(&self, from: i64, to: i64) -> BoxFuture<'_, Result<Vec<DayCount>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(&format!(
                "SELECT {DAY} AS d, count(*) FILTER (WHERE active) AS active,
                        count(*) FILTER (WHERE signup) AS signups
                 FROM player_days WHERE day BETWEEN $1::date AND $2::date
                 GROUP BY day ORDER BY day"
            ))
            .bind(date(from))
            .bind(date(to))
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| DayCount {
                    day: r.get("d"),
                    active: count(r, "active"),
                    signups: count(r, "signups"),
                })
                .collect())
        })
    }

    fn cohorts(&self, from: i64, to: i64) -> BoxFuture<'_, Result<Vec<Cohort>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT (c.day - DATE '1970-01-01')::bigint AS d, count(*) AS size,
                        count(a1.username) AS d1, count(a7.username) AS d7, count(a30.username) AS d30
                 FROM player_days c
                 LEFT JOIN player_days a1 ON a1.day = c.day + 1 AND a1.username = c.username AND a1.active
                 LEFT JOIN player_days a7 ON a7.day = c.day + 7 AND a7.username = c.username AND a7.active
                 LEFT JOIN player_days a30 ON a30.day = c.day + 30 AND a30.username = c.username AND a30.active
                 WHERE c.signup AND c.day BETWEEN $1::date AND $2::date
                 GROUP BY c.day ORDER BY c.day",
            )
            .bind(date(from))
            .bind(date(to))
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| Cohort {
                    day: r.get("d"),
                    size: count(r, "size"),
                    d1: count(r, "d1"),
                    d7: count(r, "d7"),
                    d30: count(r, "d30"),
                })
                .collect())
        })
    }
}
