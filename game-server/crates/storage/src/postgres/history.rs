//! Phần lịch sử trận và đồ của `PgStore` (`crate::history`, migration 0026).

use std::collections::BTreeMap;

use sqlx::postgres::PgRow;
use sqlx::Row;

use super::{backend, big, PgStore};
use crate::history::*;
use crate::{BoxFuture, StoreError};

const BATTLE_COLUMNS: &str =
    "id, at, character_id, mob_id, spawn, map, level, mob_level, result, turns, ms, exp, \
     xu, drops::text AS drops, rolled, drop_percent, xu_khoa_percent";
const ITEM_COLUMNS: &str =
    "id, at, character_id, item_id, qty, source, roll, quality, plus, balance_after";

fn u(r: &PgRow, col: &str) -> u64 {
    r.get::<i64, _>(col).max(0) as u64
}

fn n(r: &PgRow, col: &str) -> u32 {
    r.get::<i32, _>(col).max(0) as u32
}

fn battle_row(r: &PgRow) -> BattleRow {
    let drops: String = r.get("drops");
    BattleRow {
        id: u(r, "id"),
        at: u(r, "at"),
        character_id: r.get("character_id"),
        mob_id: n(r, "mob_id"),
        spawn: n(r, "spawn"),
        map: n(r, "map") as u16,
        level: n(r, "level") as u16,
        mob_level: n(r, "mob_level") as u16,
        result: r.get::<i16, _>("result").max(0) as u8,
        turns: n(r, "turns"),
        ms: u(r, "ms"),
        exp: r.get("exp"),
        xu: u(r, "xu"),
        drops: serde_json::from_str(&drops).unwrap_or_default(),
        rolled: r.get("rolled"),
        drop_percent: n(r, "drop_percent"),
        xu_khoa_percent: n(r, "xu_khoa_percent"),
    }
}

fn item_row(r: &PgRow) -> ItemRow {
    ItemRow {
        id: u(r, "id"),
        at: u(r, "at"),
        character_id: r.get("character_id"),
        item_id: n(r, "item_id"),
        qty: r.get("qty"),
        source: r.get("source"),
        roll: u(r, "roll") as u32,
        quality: r.get::<i16, _>("quality").max(0) as u8,
        plus: r.get::<i16, _>("plus").max(0) as u8,
        balance_after: r.get("balance_after"),
    }
}

fn int(v: u32) -> i32 {
    v.min(i32::MAX as u32) as i32
}

impl HistoryStore for PgStore {
    fn history_write(
        &self,
        battles: Vec<BattleRow>,
        items: Vec<ItemRow>,
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            if !battles.is_empty() {
                // Mỗi cột một mảng, một câu INSERT cho cả lô.
                let mut cols: [Vec<i64>; 11] = Default::default();
                let mut drops = Vec::with_capacity(battles.len());
                let mut result = Vec::with_capacity(battles.len());
                for b in &battles {
                    for (c, v) in cols.iter_mut().zip([
                        big(b.at),
                        b.character_id,
                        b.mob_id as i64,
                        b.spawn as i64,
                        b.map as i64,
                        b.level as i64,
                        b.mob_level as i64,
                        b.turns as i64,
                        big(b.ms),
                        b.exp,
                        big(b.xu),
                    ]) {
                        c.push(v);
                    }
                    result.push(b.result as i16);
                    drops.push(serde_json::to_string(&b.drops).unwrap_or_else(|_| "[]".into()));
                }
                let pct: (Vec<i32>, Vec<i32>) = battles
                    .iter()
                    .map(|b| (int(b.drop_percent), int(b.xu_khoa_percent)))
                    .unzip();
                sqlx::query(
                    "INSERT INTO battle_log (at, character_id, mob_id, spawn, map, level, mob_level, turns, ms, exp,
                         xu, result, drops, rolled, drop_percent, xu_khoa_percent)
                     SELECT at, character_id, mob_id, spawn, map, level, mob_level, turns, ms, exp, xu, result,
                         drops::jsonb, rolled, drop_percent, xu_khoa_percent
                     FROM UNNEST($1::bigint[], $2::bigint[], $3::bigint[], $4::bigint[], $5::bigint[], $6::bigint[],
                         $7::bigint[], $8::bigint[], $9::bigint[], $10::bigint[], $11::bigint[], $12::smallint[],
                         $13::text[], $14::bool[], $15::int[], $16::int[])
                       AS t(at, character_id, mob_id, spawn, map, level, mob_level, turns, ms, exp, xu, result,
                         drops, rolled, drop_percent, xu_khoa_percent)",
                )
                .bind(&cols[0])
                .bind(&cols[1])
                .bind(&cols[2])
                .bind(&cols[3])
                .bind(&cols[4])
                .bind(&cols[5])
                .bind(&cols[6])
                .bind(&cols[7])
                .bind(&cols[8])
                .bind(&cols[9])
                .bind(&cols[10])
                .bind(&result)
                .bind(&drops)
                .bind(battles.iter().map(|b| b.rolled).collect::<Vec<_>>())
                .bind(&pct.0)
                .bind(&pct.1)
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            if !items.is_empty() {
                let mut nums: [Vec<i64>; 6] = Default::default();
                let mut small: [Vec<i16>; 2] = Default::default();
                let mut source = Vec::with_capacity(items.len());
                for i in &items {
                    for (c, v) in nums.iter_mut().zip([
                        big(i.at),
                        i.character_id,
                        i.item_id as i64,
                        i.qty,
                        i.roll as i64,
                        i.balance_after,
                    ]) {
                        c.push(v);
                    }
                    small[0].push(i.quality as i16);
                    small[1].push(i.plus as i16);
                    source.push(i.source.clone());
                }
                sqlx::query(
                    "INSERT INTO item_log (at, character_id, item_id, qty, roll, balance_after, quality, plus, source)
                     SELECT * FROM UNNEST($1::bigint[], $2::bigint[], $3::bigint[], $4::bigint[], $5::bigint[],
                         $6::bigint[], $7::smallint[], $8::smallint[], $9::text[])",
                )
                .bind(&nums[0])
                .bind(&nums[1])
                .bind(&nums[2])
                .bind(&nums[3])
                .bind(&nums[4])
                .bind(&nums[5])
                .bind(&small[0])
                .bind(&small[1])
                .bind(&source)
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            tx.commit().await.map_err(backend)
        })
    }

    fn battle_log(
        &self,
        character_id: i64,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage<BattleRow>, StoreError>> {
        Box::pin(async move {
            let total = sqlx::query_scalar::<_, i64>(
                "SELECT count(*) FROM battle_log WHERE character_id = $1",
            )
            .bind(character_id)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {BATTLE_COLUMNS} FROM battle_log WHERE character_id = $1
                 ORDER BY at DESC, id DESC LIMIT $2 OFFSET $3"
            ))
            .bind(character_id)
            .bind(limit.min(HISTORY_PAGE_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(HistoryPage {
                rows: rows.iter().map(battle_row).collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn item_log<'a>(
        &'a self,
        character_id: i64,
        source: Option<&'a str>,
        item: Option<u32>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ItemRow>, StoreError>> {
        Box::pin(async move {
            const WHERE: &str = "character_id = $1 AND ($2::text IS NULL OR source = $2)
                 AND ($3::int IS NULL OR item_id = $3)";
            let item = item.map(int);
            let total = sqlx::query_scalar::<_, i64>(&format!(
                "SELECT count(*) FROM item_log WHERE {WHERE}"
            ))
            .bind(character_id)
            .bind(source)
            .bind(item)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {ITEM_COLUMNS} FROM item_log WHERE {WHERE} ORDER BY at DESC, id DESC LIMIT $4 OFFSET $5"
            ))
            .bind(character_id)
            .bind(source)
            .bind(item)
            .bind(limit.min(HISTORY_PAGE_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(HistoryPage {
                rows: rows.iter().map(item_row).collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn drop_stats(&self, since: u64) -> BoxFuture<'_, Result<Vec<DropStat>, StoreError>> {
        Box::pin(async move {
            let groups = sqlx::query(
                "SELECT mob_id, drop_percent, xu_khoa_percent, count(*) AS battles FROM battle_log
                 WHERE at >= $1 AND result = 1 AND rolled GROUP BY 1, 2, 3 ORDER BY 1, 2, 3",
            )
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            // Gom theo trận trước (một trận có thể thả cùng món nhiều lần), rồi theo nhóm.
            let items = sqlx::query(
                "WITH per AS (
                     SELECT b.id, b.mob_id, b.drop_percent, b.xu_khoa_percent, (e->>'item')::int AS item,
                            sum((e->>'qty')::bigint) AS q
                     FROM battle_log b, jsonb_array_elements(b.drops) e
                     WHERE b.at >= $1 AND b.result = 1 AND b.rolled
                     GROUP BY 1, 2, 3, 4, 5)
                 SELECT mob_id, drop_percent, xu_khoa_percent, item, sum(q)::bigint AS s,
                        sum(q * q)::bigint AS s2, count(*) AS hits
                 FROM per GROUP BY 1, 2, 3, 4 ORDER BY 1, 2, 3, 4",
            )
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let mut out: BTreeMap<(u32, u32, u32), DropStat> = BTreeMap::new();
            for r in &groups {
                let k = (
                    n(r, "mob_id"),
                    n(r, "drop_percent"),
                    n(r, "xu_khoa_percent"),
                );
                out.insert(
                    k,
                    DropStat {
                        mob_id: k.0,
                        drop_percent: k.1,
                        xu_khoa_percent: k.2,
                        battles: u(r, "battles"),
                        items: Vec::new(),
                    },
                );
            }
            for r in &items {
                let k = (
                    n(r, "mob_id"),
                    n(r, "drop_percent"),
                    n(r, "xu_khoa_percent"),
                );
                if let Some(g) = out.get_mut(&k) {
                    g.items.push(ItemStat {
                        item_id: n(r, "item"),
                        sum: u(r, "s"),
                        sum_sq: u(r, "s2"),
                        hits: u(r, "hits"),
                    });
                }
            }
            Ok(out.into_values().collect())
        })
    }

    fn history_prune(&self, before: u64) -> BoxFuture<'_, Result<(u64, u64), StoreError>> {
        Box::pin(async move {
            let b = sqlx::query("DELETE FROM battle_log WHERE at < $1")
                .bind(big(before))
                .execute(self.pool())
                .await
                .map_err(backend)?
                .rows_affected();
            let i = sqlx::query("DELETE FROM item_log WHERE at < $1")
                .bind(big(before))
                .execute(self.pool())
                .await
                .map_err(backend)?
                .rows_affected();
            Ok((b, i))
        })
    }
}
