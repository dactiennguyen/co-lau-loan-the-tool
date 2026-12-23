//! Tranh Bá Sứ Quân của `PgStore` (`crate::clan_war`, migration 0086).

use std::collections::BTreeMap;

use sqlx::postgres::PgRow;
use sqlx::Row;

use game_core::clan::war::{Board, BoardRow, WarClan, WarMail, WarPerson, WarResult};

use super::{backend, big, PgStore};
use crate::{BoxFuture, ClanWarStore, StoreError, WarMailRow};

fn u(r: &PgRow, k: &str) -> u64 {
    r.get::<i64, _>(k).max(0) as u64
}

fn small(r: &PgRow, k: &str) -> u32 {
    r.get::<i32, _>(k).max(0) as u32
}

/// Cột JSONB `column` của tuần `week`. Không đọc được (dữ liệu hỏng, bố cục không còn khớp) là lỗi, không coi như rỗng:
/// danh sách thư quà rỗng sẽ làm tuần đó bị ghi "đã gửi xong" mà chưa gửi thư nào (docs/rules/clan.md#tranh-bá-sứ-quân).
fn json<T: serde::de::DeserializeOwned>(
    r: &PgRow,
    table: &str,
    column: &str,
    week: i64,
) -> Result<T, StoreError> {
    let bad = |e: String| {
        StoreError::Backend(format!(
            "{table}: cột {column} của tuần {week} không đọc được: {e}"
        ))
    };
    let v = r
        .try_get::<serde_json::Value, _>(column)
        .map_err(|e| bad(e.to_string()))?;
    serde_json::from_value(v).map_err(|e| bad(e.to_string()))
}

fn person(r: &PgRow, week: i64) -> Result<WarPerson, StoreError> {
    Ok(WarPerson {
        character: r.get("character_id"),
        clan: u(r, "clan_id").min(u32::MAX as u64) as u32,
        name: r.get("name"),
        points: u(r, "points").min(u32::MAX as u64) as u32,
        damage: u(r, "damage"),
        streak: small(r, "streak").min(u16::MAX as u32) as u16,
        best_streak: small(r, "best_streak").min(u16::MAX as u32) as u16,
        wins: small(r, "wins"),
        losses: small(r, "losses"),
        beaten: json::<BTreeMap<i64, u32>>(r, "clan_war_people", "beaten", week)?,
        zone: r
            .get::<Option<i16>, _>("zone")
            .map(|z| z.clamp(0, u8::MAX as i16) as u8),
    })
}

fn clan(r: &PgRow, week: i64) -> Result<WarClan, StoreError> {
    Ok(WarClan {
        clan: u(r, "clan_id").min(u32::MAX as u64) as u32,
        name: r.get("name"),
        flag: r.get::<i16, _>("flag").clamp(0, u8::MAX as i16) as u8,
        damage: u(r, "damage"),
        damage_at: u(r, "damage_at"),
        points: u(r, "points").min(u32::MAX as u64) as u32,
        points_at: u(r, "points_at"),
        eligible: json::<Vec<(i64, String)>>(r, "clan_war_clans", "eligible", week)?,
    })
}

fn result(r: &PgRow) -> Result<WarResult, StoreError> {
    const TABLE: &str = "clan_war_results";
    let week: i64 = r.get("week");
    Ok(WarResult {
        week,
        settled_at: u(r, "settled_at"),
        boss: json::<Vec<BoardRow>>(r, TABLE, "boss", week)?,
        pk: json::<Vec<BoardRow>>(r, TABLE, "pk", week)?,
        mailed: r.get("mailed"),
        pending: json::<Vec<WarMail>>(r, TABLE, "pending", week)?,
    })
}

fn mail_row(r: &PgRow) -> Option<WarMailRow> {
    Some(WarMailRow {
        mail: WarMail {
            week: r.get("week"),
            board: Board::from_id(r.get::<i16, _>("board").clamp(0, 255) as u8)?,
            rank: small(r, "rank").min(u16::MAX as u32) as u16,
            clan: u(r, "clan_id").min(u32::MAX as u64) as u32,
            clan_name: r.get("clan_name"),
            character: r.get("character_id"),
            name: r.get("name"),
        },
        sent_at: u(r, "sent_at"),
    })
}

fn to_json<T: serde::Serialize>(v: &T) -> serde_json::Value {
    serde_json::to_value(v).unwrap_or(serde_json::Value::Null)
}

const RESULT: &str = "week, settled_at, boss, pk, mailed, pending";

impl ClanWarStore for PgStore {
    fn clan_war_load(
        &self,
        week: i64,
    ) -> BoxFuture<'_, Result<crate::clan_war::WarRows, StoreError>> {
        Box::pin(async move {
            let people = sqlx::query(
                "SELECT character_id, clan_id, name, points, damage, streak, best_streak, wins, losses, beaten, zone
                 FROM clan_war_people WHERE week = $1 ORDER BY character_id",
            )
            .bind(week)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            let clans = sqlx::query(
                "SELECT clan_id, name, flag, damage, damage_at, points, points_at, eligible
                 FROM clan_war_clans WHERE week = $1 ORDER BY clan_id",
            )
            .bind(week)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok((
                people
                    .iter()
                    .map(|r| person(r, week))
                    .collect::<Result<_, _>>()?,
                clans
                    .iter()
                    .map(|r| clan(r, week))
                    .collect::<Result<_, _>>()?,
            ))
        })
    }

    fn clan_war_save<'a>(
        &'a self,
        week: i64,
        people: &'a [WarPerson],
        clans: &'a [WarClan],
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(backend)?;
            for p in people {
                sqlx::query(
                    "INSERT INTO clan_war_people
                       (week, character_id, clan_id, name, points, damage, streak, best_streak, wins, losses, beaten, zone)
                     VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12)
                     ON CONFLICT (week, character_id) DO UPDATE SET
                       clan_id = EXCLUDED.clan_id, name = EXCLUDED.name, points = EXCLUDED.points,
                       damage = EXCLUDED.damage, streak = EXCLUDED.streak, best_streak = EXCLUDED.best_streak,
                       wins = EXCLUDED.wins, losses = EXCLUDED.losses, beaten = EXCLUDED.beaten, zone = EXCLUDED.zone",
                )
                .bind(week)
                .bind(p.character)
                .bind(p.clan as i64)
                .bind(&p.name)
                .bind(p.points as i64)
                .bind(big(p.damage))
                .bind(p.streak as i32)
                .bind(p.best_streak as i32)
                .bind(p.wins.min(i32::MAX as u32) as i32)
                .bind(p.losses.min(i32::MAX as u32) as i32)
                .bind(to_json(&p.beaten))
                .bind(p.zone.map(|z| z as i16))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            for c in clans {
                sqlx::query(
                    "INSERT INTO clan_war_clans (week, clan_id, name, flag, damage, damage_at, points, points_at, eligible)
                     VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
                     ON CONFLICT (week, clan_id) DO UPDATE SET
                       name = EXCLUDED.name, flag = EXCLUDED.flag, damage = EXCLUDED.damage,
                       damage_at = EXCLUDED.damage_at, points = EXCLUDED.points, points_at = EXCLUDED.points_at,
                       eligible = EXCLUDED.eligible",
                )
                .bind(week)
                .bind(c.clan as i64)
                .bind(&c.name)
                .bind(c.flag as i16)
                .bind(big(c.damage))
                .bind(big(c.damage_at))
                .bind(c.points as i64)
                .bind(big(c.points_at))
                .bind(to_json(&c.eligible))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            tx.commit().await.map_err(backend)
        })
    }

    fn clan_war_settle<'a>(&'a self, r: &'a WarResult) -> BoxFuture<'a, Result<(), StoreError>> {
        Box::pin(async move {
            sqlx::query(
                "INSERT INTO clan_war_results (week, settled_at, boss, pk, mailed, pending)
                 VALUES ($1, $2, $3, $4, $5, $6)
                 ON CONFLICT (week) DO UPDATE SET
                   settled_at = EXCLUDED.settled_at, boss = EXCLUDED.boss, pk = EXCLUDED.pk, mailed = EXCLUDED.mailed,
                   pending = EXCLUDED.pending",
            )
            .bind(r.week)
            .bind(big(r.settled_at))
            .bind(to_json(&r.boss))
            .bind(to_json(&r.pk))
            .bind(r.mailed)
            .bind(to_json(&r.pending))
            .execute(&self.pool)
            .await
            .map_err(backend)?;
            Ok(())
        })
    }

    fn clan_war_result(
        &self,
        week: Option<i64>,
    ) -> BoxFuture<'_, Result<Option<WarResult>, StoreError>> {
        Box::pin(async move {
            let row = sqlx::query(&format!(
                "SELECT {RESULT} FROM clan_war_results WHERE ($1::bigint IS NULL OR week = $1)
                 ORDER BY week DESC LIMIT 1"
            ))
            .bind(week)
            .fetch_optional(&self.pool)
            .await
            .map_err(backend)?;
            row.as_ref().map(result).transpose()
        })
    }

    fn clan_war_results(&self, limit: usize) -> BoxFuture<'_, Result<Vec<WarResult>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(&format!(
                "SELECT {RESULT} FROM clan_war_results ORDER BY week DESC LIMIT $1"
            ))
            .bind(limit.min(1_000) as i64)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            rows.iter().map(result).collect()
        })
    }

    fn clan_war_unmailed_weeks(&self, limit: usize) -> BoxFuture<'_, Result<Vec<i64>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT week FROM clan_war_results WHERE NOT mailed ORDER BY week LIMIT $1",
            )
            .bind(limit.min(1_000) as i64)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(rows.iter().map(|r| r.get::<i64, _>("week")).collect())
        })
    }

    fn clan_war_open_weeks(&self) -> BoxFuture<'_, Result<Vec<i64>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT week FROM (SELECT week FROM clan_war_people UNION SELECT week FROM clan_war_clans) w
                 WHERE NOT EXISTS (SELECT 1 FROM clan_war_results r WHERE r.week = w.week) ORDER BY week",
            )
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(rows.iter().map(|r| r.get::<i64, _>("week")).collect())
        })
    }

    fn clan_war_mailed<'a>(
        &'a self,
        m: &'a WarMail,
        at: u64,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        Box::pin(async move {
            sqlx::query(
                "INSERT INTO clan_war_mails (week, board, character_id, rank, clan_id, clan_name, name, sent_at)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8) ON CONFLICT DO NOTHING",
            )
            .bind(m.week)
            .bind(m.board.id() as i16)
            .bind(m.character)
            .bind(m.rank as i32)
            .bind(m.clan as i64)
            .bind(&m.clan_name)
            .bind(&m.name)
            .bind(big(at))
            .execute(&self.pool)
            .await
            .map_err(backend)?;
            Ok(())
        })
    }

    fn clan_war_mails(&self, week: i64) -> BoxFuture<'_, Result<Vec<WarMailRow>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT week, board, character_id, rank, clan_id, clan_name, name, sent_at FROM clan_war_mails
                 WHERE week = $1 ORDER BY board, rank, name",
            )
            .bind(week)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(rows.iter().filter_map(mail_row).collect())
        })
    }

    fn clan_war_mail_counts<'a>(
        &'a self,
        weeks: &'a [i64],
    ) -> BoxFuture<'a, Result<Vec<(i64, u32)>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT week, COUNT(*) AS n FROM clan_war_mails WHERE week = ANY($1) GROUP BY week ORDER BY week",
            )
            .bind(weeks)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| {
                    (
                        r.get::<i64, _>("week"),
                        u(r, "n").min(u32::MAX as u64) as u32,
                    )
                })
                .collect())
        })
    }
}
