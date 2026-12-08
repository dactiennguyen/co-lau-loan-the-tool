//! Lịch sử phiên boss thế giới của `PgStore` (`crate::boss`, migration 0056).

use std::collections::HashMap;

use sqlx::postgres::PgRow;
use sqlx::Row as _;

use game_core::boss::{End, HistoryPage, Killer, Leader, Record, Row, Summary, TierBoard};

use super::{backend, big, PgStore};
use crate::{BossStore, BoxFuture, StoreError, BOSS_PAGE_MAX};

const COLUMNS: &str =
    "id, spawn, session, started_at, ended_at, outcome, hp, max_hp, participants, killer_id, \
     killer_name, killer_tier, killer_damage";

fn u(v: i64) -> u64 {
    v.max(0) as u64
}

fn u32_of(v: i64) -> u32 {
    v.clamp(0, u32::MAX as i64) as u32
}

fn u16_of(v: i32) -> u16 {
    v.clamp(0, u16::MAX as i32) as u16
}

/// Dòng `boss_sessions` (chưa có bậc).
fn session(r: &PgRow) -> Record {
    let killer = r.get::<Option<i64>, _>("killer_id").map(|id| Killer {
        id,
        name: r
            .get::<Option<String>, _>("killer_name")
            .unwrap_or_default(),
        tier: r
            .get::<Option<i16>, _>("killer_tier")
            .unwrap_or(0)
            .clamp(0, 255) as u8,
        damage: u(r.get::<Option<i64>, _>("killer_damage").unwrap_or(0)),
    });
    Record {
        id: u(r.get("id")),
        spawn: u32_of(r.get::<i32, _>("spawn") as i64),
        session: u32_of(r.get::<i32, _>("session") as i64),
        started: u(r.get("started_at")),
        ended: u(r.get("ended_at")),
        // Bảng có CHECK 1–2 nên luôn đọc được.
        end: End::from_id(r.get::<i16, _>("outcome").clamp(0, 255) as u8).unwrap_or(End::Escaped),
        hp: u32_of(r.get("hp")),
        max_hp: u32_of(r.get("max_hp")),
        participants: u32_of(r.get::<i32, _>("participants") as i64),
        killer,
        tiers: Vec::new(),
    }
}

fn tier(r: &PgRow) -> (u64, TierBoard) {
    (
        u(r.get("session_id")),
        TierBoard {
            tier: r.get::<i16, _>("tier").clamp(0, 255) as u8,
            min_level: u16_of(r.get("min_level")),
            max_level: u16_of(r.get("max_level")),
            threshold: u(r.get("threshold")),
            count: u32_of(r.get::<i32, _>("count") as i64),
            rows: Vec::new(),
        },
    )
}

fn row(r: &PgRow) -> (u64, u8, Row) {
    (
        u(r.get("session_id")),
        r.get::<i16, _>("tier").clamp(0, 255) as u8,
        Row {
            rank: u32_of(r.get::<i32, _>("rank") as i64),
            id: r.get("character_id"),
            name: r.get("name"),
            level: u16_of(r.get("level")),
            damage: u(r.get("damage")),
        },
    )
}

impl BossStore for PgStore {
    fn boss_session_insert<'a>(&'a self, r: &'a Record) -> BoxFuture<'a, Result<u64, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(backend)?;
            let k = r.killer.as_ref();
            let inserted: Option<i64> = sqlx::query_scalar(
                "INSERT INTO boss_sessions (spawn, session, started_at, ended_at, outcome, hp, max_hp, participants,
                     killer_id, killer_name, killer_tier, killer_damage)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12)
                 ON CONFLICT (spawn, started_at) DO NOTHING
                 RETURNING id",
            )
            .bind(r.spawn.min(i32::MAX as u32) as i32)
            .bind(r.session.min(i32::MAX as u32) as i32)
            .bind(big(r.started))
            .bind(big(r.ended))
            .bind(r.end.id() as i16)
            .bind(r.hp as i64)
            .bind(r.max_hp as i64)
            .bind(r.participants.min(i32::MAX as u32) as i32)
            .bind(k.map(|k| k.id))
            .bind(k.map(|k| k.name.clone()))
            .bind(k.map(|k| k.tier as i16))
            .bind(k.map(|k| big(k.damage)))
            .fetch_optional(&mut *tx)
            .await
            .map_err(backend)?;
            let Some(id) = inserted else {
                // Đã ghi (lần thử trước): không ghi bảng lần nữa.
                let id: i64 = sqlx::query_scalar(
                    "SELECT id FROM boss_sessions WHERE spawn = $1 AND started_at = $2",
                )
                .bind(r.spawn.min(i32::MAX as u32) as i32)
                .bind(big(r.started))
                .fetch_one(&mut *tx)
                .await
                .map_err(backend)?;
                tx.commit().await.map_err(backend)?;
                return Ok(u(id));
            };
            for t in &r.tiers {
                sqlx::query(
                    "INSERT INTO boss_session_tiers (session_id, tier, min_level, max_level, threshold, count)
                     VALUES ($1, $2, $3, $4, $5, $6)",
                )
                .bind(id)
                .bind(t.tier as i16)
                .bind(t.min_level as i32)
                .bind(t.max_level as i32)
                .bind(big(t.threshold))
                .bind(t.count.min(i32::MAX as u32) as i32)
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
                if t.rows.is_empty() {
                    continue;
                }
                let ranks: Vec<i32> = t
                    .rows
                    .iter()
                    .map(|x| x.rank.min(i32::MAX as u32) as i32)
                    .collect();
                let ids: Vec<i64> = t.rows.iter().map(|x| x.id).collect();
                let names: Vec<String> = t.rows.iter().map(|x| x.name.clone()).collect();
                let levels: Vec<i32> = t.rows.iter().map(|x| x.level as i32).collect();
                let damages: Vec<i64> = t.rows.iter().map(|x| big(x.damage)).collect();
                let reached: Vec<bool> = t.rows.iter().map(|x| t.reached(x)).collect();
                sqlx::query(
                    "INSERT INTO boss_session_rows (session_id, tier, rank, character_id, name, level, damage, reached)
                     SELECT $1, $2, * FROM UNNEST($3::INT[], $4::BIGINT[], $5::TEXT[], $6::INT[], $7::BIGINT[],
                         $8::BOOLEAN[])",
                )
                .bind(id)
                .bind(t.tier as i16)
                .bind(&ranks)
                .bind(&ids)
                .bind(&names)
                .bind(&levels)
                .bind(&damages)
                .bind(&reached)
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            tx.commit().await.map_err(backend)?;
            Ok(u(id))
        })
    }

    fn boss_sessions(
        &self,
        spawn: Option<u32>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage, StoreError>> {
        Box::pin(async move {
            let spawn = spawn.map(|s| s.min(i32::MAX as u32) as i32);
            let total: i64 = sqlx::query_scalar(
                "SELECT COUNT(*) FROM boss_sessions WHERE $1::INT IS NULL OR spawn = $1",
            )
            .bind(spawn)
            .fetch_one(&self.pool)
            .await
            .map_err(backend)?;
            let sessions = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM boss_sessions WHERE $1::INT IS NULL OR spawn = $1
                 ORDER BY started_at DESC, id DESC LIMIT $2 OFFSET $3"
            ))
            .bind(spawn)
            .bind(limit.min(BOSS_PAGE_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            let mut records: Vec<Record> = sessions.iter().map(session).collect();
            let ids: Vec<i64> = records.iter().map(|r| big(r.id)).collect();
            // Bậc có dòng hạng 1 (người đứng đầu).
            let leaders = sqlx::query(
                "SELECT t.session_id, t.tier, t.min_level, t.max_level, t.threshold, t.count, r.rank, r.character_id,
                     r.name, r.level, r.damage
                 FROM boss_session_tiers t
                 JOIN boss_session_rows r ON r.session_id = t.session_id AND r.tier = t.tier AND r.rank = 1
                 WHERE t.session_id = ANY($1)
                 ORDER BY t.session_id, t.tier",
            )
            .bind(&ids)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            let mut by_id: HashMap<u64, Vec<Leader>> = HashMap::new();
            for r in &leaders {
                let (sid, t) = tier(r);
                let (_, _, top) = row(r);
                by_id.entry(sid).or_default().push(Leader {
                    tier: t.tier,
                    min_level: t.min_level,
                    max_level: t.max_level,
                    row: top,
                });
            }
            let rows = records
                .iter_mut()
                .map(|r| {
                    let mut s: Summary = r.summary();
                    s.leaders = by_id.remove(&r.id).unwrap_or_default();
                    s
                })
                .collect();
            Ok(HistoryPage {
                rows,
                total: u(total),
            })
        })
    }

    fn boss_session(&self, id: u64) -> BoxFuture<'_, Result<Option<Record>, StoreError>> {
        Box::pin(async move {
            let Some(r) = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM boss_sessions WHERE id = $1"
            ))
            .bind(big(id))
            .fetch_optional(&self.pool)
            .await
            .map_err(backend)?
            else {
                return Ok(None);
            };
            let mut rec = session(&r);
            let tiers = sqlx::query(
                "SELECT session_id, tier, min_level, max_level, threshold, count FROM boss_session_tiers
                 WHERE session_id = $1 ORDER BY tier",
            )
            .bind(big(id))
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            rec.tiers = tiers.iter().map(|r| tier(r).1).collect();
            let rows = sqlx::query(
                "SELECT session_id, tier, rank, character_id, name, level, damage FROM boss_session_rows
                 WHERE session_id = $1 ORDER BY tier, rank",
            )
            .bind(big(id))
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            for r in &rows {
                let (_, t, x) = row(r);
                if let Some(tb) = rec.tiers.iter_mut().find(|b| b.tier == t) {
                    tb.rows.push(x);
                }
            }
            Ok(Some(rec))
        })
    }
}
