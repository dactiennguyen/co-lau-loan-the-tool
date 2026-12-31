//! Phần lịch sử của `PgStore` (`crate::history`): trận và đồ (migration 0026); đập, mở, đăng nhập, nhật ký nhân vật
//! (migration 0044).

use std::collections::BTreeMap;

use sqlx::postgres::PgRow;
use sqlx::{Postgres, Row, Transaction};

use game_core::history::{
    Action, ActionItem, ActionKind, ActionResult, JournalKind, LoginChannel, LoginResult,
    SessionEnd, Spent,
};
use game_core::model::{Gems, Term};

use super::{backend, big, PgStore};
use crate::history::*;
use crate::like_folded;
use crate::{BoxFuture, StoreError};
use game_core::device::Platform;

const BATTLE_COLUMNS: &str =
    "id, at, character_id, mob_id, spawn, map, level, mob_level, result, turns, ms, exp, \
     xu, drops::text AS drops, rolled, drop_percent, xu_percent, auto, actions, react_min_ms, \
     react_med_ms, react_sd_ms, early, early_gap_ms";
const ITEM_COLUMNS: &str =
    "id, at, character_id, item_id, qty, source, roll, quality, plus, element, locked, term, balance_after, \
     item_gems";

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
        xu_percent: n(r, "xu_percent"),
        auto: r.get("auto"),
        pace: pace_of(r),
    }
}

/// Nhịp tay của dòng trận (migration 0047, `early*` 0065); `None` khi không có lần đo nào.
fn pace_of(r: &PgRow) -> Option<game_core::alerts::Pace> {
    let col = |c: &str| r.get::<Option<i32>, _>(c).map(|v| v.max(0) as u32);
    Some(game_core::alerts::Pace {
        actions: col("actions").filter(|&n| n > 0)?,
        min_ms: col("react_min_ms")?,
        median_ms: col("react_med_ms")?,
        sd_ms: col("react_sd_ms")?,
        early: col("early").unwrap_or(0),
        early_gap_ms: col("early_gap_ms").unwrap_or(0),
    })
}

/// Một cột nhịp tay của lô trận (NULL khi trận không đo được).
fn pace_col(
    battles: &[BattleRow],
    f: impl Fn(&game_core::alerts::Pace) -> u32,
) -> Vec<Option<i32>> {
    battles
        .iter()
        .map(|b| b.pace.as_ref().map(|p| int(f(p))))
        .collect()
}

fn item_row(r: &PgRow) -> ItemRow {
    ItemRow {
        id: u(r, "id"),
        at: u(r, "at"),
        character_id: r.get("character_id"),
        item_id: n(r, "item_id"),
        qty: r.get("qty"),
        source: r.get("source"),
        roll: u(r, "roll"),
        quality: r.get::<i16, _>("quality").max(0) as u8,
        plus: r.get::<i16, _>("plus").max(0) as u8,
        element: r
            .get::<Option<i16>, _>("element")
            .map(|v| v.clamp(0, u8::MAX as i16) as u8),
        locked: r.get("locked"),
        term: Term::from_code(r.get("term")),
        gems: Gems::from_i64(r.get("item_gems")),
        balance_after: r.get("balance_after"),
    }
}

fn int(v: u32) -> i32 {
    v.min(i32::MAX as u32) as i32
}

const ACTION_COLUMNS: &str =
    "a.id, a.at, a.character_id, coalesce(c.name, '') AS name, a.kind, a.result, a.item_id, a.slot, a.quality, \
     a.element_before, a.element_after, a.plus_before, a.plus_after, a.rate, a.roll, a.xu, a.kim, \
     a.materials::text AS materials, a.received::text AS received, a.recipe, a.item_roll, a.item_locked, a.item_term, \
     a.item_gems";
const LOGIN_COLUMNS: &str =
    "id, at, username, channel, result, ip, protocol, session, character_id, character_name, entered_at, \
     ended_at, end_reason, end_note, platform, device_model, device_os, device_id";
const JOURNAL_COLUMNS: &str = "id, at, character_id, kind, source, detail::text AS detail";

fn s8(r: &PgRow, col: &str) -> u8 {
    r.get::<i16, _>(col).clamp(0, u8::MAX as i16) as u8
}

fn opt_u64(r: &PgRow, col: &str) -> Option<u64> {
    r.get::<Option<i64>, _>(col).map(|v| v.max(0) as u64)
}

fn json_list(r: &PgRow, col: &str) -> Vec<ActionItem> {
    let text: String = r.get(col);
    serde_json::from_str(&text).unwrap_or_default()
}

/// Dòng có mã loại hay kết quả lạ (bản server mới hơn đã ghi) thì bỏ.
fn action_row(r: &PgRow) -> Option<ActionRow> {
    let kind = ActionKind::from_code(r.get::<&str, _>("kind"))?;
    let result = ActionResult::from_code(r.get::<&str, _>("result"))?;
    let small = |col: &str| r.get::<Option<i16>, _>(col).map(|v| v.max(0) as u32);
    Some(ActionRow {
        id: u(r, "id"),
        at: u(r, "at"),
        character_id: r.get("character_id"),
        name: r.get("name"),
        action: Action {
            kind,
            result,
            item: n(r, "item_id"),
            slot: small("slot").map(|v| v.min(u8::MAX as u32) as u8),
            quality: s8(r, "quality"),
            item_roll: u(r, "item_roll"),
            item_locked: r.get("item_locked"),
            item_term: Term::from_code(r.get("item_term")),
            item_gems: Gems::from_i64(r.get("item_gems")),
            element_before: s8(r, "element_before"),
            element_after: s8(r, "element_after"),
            plus_before: s8(r, "plus_before"),
            plus_after: s8(r, "plus_after"),
            rate: small("rate"),
            roll: small("roll"),
            spent: Spent {
                xu: u(r, "xu"),
                kim: u(r, "kim"),
            },
            materials: json_list(r, "materials"),
            received: json_list(r, "received"),
            recipe: r
                .get::<Option<i32>, _>("recipe")
                .map(|v| v.clamp(0, u16::MAX as i32) as u16),
        },
    })
}

fn login_row(r: &PgRow) -> Option<LoginRow> {
    Some(LoginRow {
        id: u(r, "id"),
        at: u(r, "at"),
        username: r.get("username"),
        channel: LoginChannel::from_code(r.get::<&str, _>("channel"))?,
        result: LoginResult::from_code(r.get::<&str, _>("result"))?,
        ip: r.get("ip"),
        protocol: r.get::<Option<i16>, _>("protocol").map(|v| v.max(0) as u16),
        session: r.get("session"),
        character_id: r.get("character_id"),
        character_name: r.get("character_name"),
        entered_at: opt_u64(r, "entered_at"),
        ended_at: opt_u64(r, "ended_at"),
        end_reason: r
            .get::<Option<&str>, _>("end_reason")
            .and_then(SessionEnd::from_code),
        end_note: r.get("end_note"),
        device: r
            .get::<Option<String>, _>("device_model")
            .map(|model| LoginDevice {
                platform: Platform::from_id(
                    r.get::<Option<i16>, _>("platform")
                        .unwrap_or(0)
                        .clamp(0, 255) as u8,
                ),
                model,
                os: r.get::<Option<String>, _>("device_os").unwrap_or_default(),
                id: r.get::<Option<String>, _>("device_id").unwrap_or_default(),
            }),
    })
}

fn journal_row(r: &PgRow) -> Option<JournalRow> {
    let detail: String = r.get("detail");
    Some(JournalRow {
        id: u(r, "id"),
        at: u(r, "at"),
        character_id: r.get("character_id"),
        kind: JournalKind::from_code(r.get::<&str, _>("kind"))?,
        source: r.get("source"),
        detail: serde_json::from_str(&detail).unwrap_or_default(),
    })
}

fn opt_small(v: Option<u32>) -> Option<i16> {
    v.map(|v| v.min(i16::MAX as u32) as i16)
}

fn to_json<T: serde::Serialize>(v: &T) -> String {
    serde_json::to_string(v).unwrap_or_else(|_| "[]".into())
}

async fn write_actions(
    tx: &mut Transaction<'_, Postgres>,
    rows: &[ActionRow],
) -> Result<(), StoreError> {
    if rows.is_empty() {
        return Ok(());
    }
    let mut nums: [Vec<i64>; 4] = Default::default();
    let mut texts: [Vec<String>; 4] = Default::default();
    let mut smalls: [Vec<i16>; 5] = Default::default();
    let mut opts: [Vec<Option<i16>>; 3] = Default::default();
    let mut item = Vec::with_capacity(rows.len());
    let mut recipe = Vec::with_capacity(rows.len());
    let mut item_roll = Vec::with_capacity(rows.len());
    let mut item_locked = Vec::with_capacity(rows.len());
    let mut item_term = Vec::with_capacity(rows.len());
    let mut item_gems = Vec::with_capacity(rows.len());
    for r in rows {
        let a = &r.action;
        for (c, v) in
            nums.iter_mut()
                .zip([big(r.at), r.character_id, big(a.spent.xu), big(a.spent.kim)])
        {
            c.push(v);
        }
        for (c, v) in texts.iter_mut().zip([
            a.kind.code().to_string(),
            a.result.code().to_string(),
            to_json(&a.materials),
            to_json(&a.received),
        ]) {
            c.push(v);
        }
        for (c, v) in smalls.iter_mut().zip([
            a.quality,
            a.element_before,
            a.element_after,
            a.plus_before,
            a.plus_after,
        ]) {
            c.push(v as i16);
        }
        for (c, v) in opts.iter_mut().zip([a.slot.map(u32::from), a.rate, a.roll]) {
            c.push(opt_small(v));
        }
        item.push(int(a.item));
        recipe.push(a.recipe.map(i32::from));
        item_roll.push(a.item_roll as i64);
        item_locked.push(a.item_locked);
        item_term.push(a.item_term.code());
        item_gems.push(a.item_gems.to_i64());
    }
    sqlx::query(
        "INSERT INTO action_log (at, character_id, xu, kim, kind, result, materials, received, quality,
             element_before, element_after, plus_before, plus_after, slot, rate, roll, item_id, recipe, item_roll,
             item_locked, item_term, item_gems)
         SELECT at, character_id, xu, kim, kind, result, materials::jsonb, received::jsonb, quality,
             element_before, element_after, plus_before, plus_after, slot, rate, roll, item_id, recipe, item_roll,
             item_locked, item_term, item_gems
         FROM UNNEST($1::bigint[], $2::bigint[], $3::bigint[], $4::bigint[], $5::text[], $6::text[],
             $7::text[], $8::text[], $9::smallint[], $10::smallint[], $11::smallint[], $12::smallint[],
             $13::smallint[], $14::smallint[], $15::smallint[], $16::smallint[], $17::int[], $18::int[],
             $19::bigint[], $20::bool[], $21::bigint[], $22::bigint[])
           AS t(at, character_id, xu, kim, kind, result, materials, received, quality, element_before,
             element_after, plus_before, plus_after, slot, rate, roll, item_id, recipe, item_roll, item_locked,
             item_term, item_gems)",
    )
    .bind(&nums[0])
    .bind(&nums[1])
    .bind(&nums[2])
    .bind(&nums[3])
    .bind(&texts[0])
    .bind(&texts[1])
    .bind(&texts[2])
    .bind(&texts[3])
    .bind(&smalls[0])
    .bind(&smalls[1])
    .bind(&smalls[2])
    .bind(&smalls[3])
    .bind(&smalls[4])
    .bind(&opts[0])
    .bind(&opts[1])
    .bind(&opts[2])
    .bind(&item)
    .bind(&recipe)
    .bind(&item_roll)
    .bind(&item_locked)
    .bind(&item_term)
    .bind(&item_gems)
    .execute(&mut **tx)
    .await
    .map_err(backend)?;
    Ok(())
}

async fn write_logins(
    tx: &mut Transaction<'_, Postgres>,
    rows: &[LoginRow],
) -> Result<(), StoreError> {
    if rows.is_empty() {
        return Ok(());
    }
    let at: Vec<i64> = rows.iter().map(|r| big(r.at)).collect();
    let user: Vec<&str> = rows.iter().map(|r| r.username.as_str()).collect();
    let channel: Vec<&str> = rows.iter().map(|r| r.channel.code()).collect();
    let result: Vec<&str> = rows.iter().map(|r| r.result.code()).collect();
    let ip: Vec<&str> = rows.iter().map(|r| r.ip.as_str()).collect();
    let protocol: Vec<Option<i16>> = rows
        .iter()
        .map(|r| r.protocol.map(|v| v.min(i16::MAX as u16) as i16))
        .collect();
    let session: Vec<Option<i64>> = rows.iter().map(|r| r.session).collect();
    let cid: Vec<Option<i64>> = rows.iter().map(|r| r.character_id).collect();
    let cname: Vec<Option<&str>> = rows.iter().map(|r| r.character_name.as_deref()).collect();
    let entered: Vec<Option<i64>> = rows.iter().map(|r| r.entered_at.map(big)).collect();
    let ended: Vec<Option<i64>> = rows.iter().map(|r| r.ended_at.map(big)).collect();
    let reason: Vec<Option<&str>> = rows
        .iter()
        .map(|r| r.end_reason.map(|e| e.code()))
        .collect();
    let note: Vec<Option<&str>> = rows.iter().map(|r| r.end_note.as_deref()).collect();
    // Máy client báo trong Hello (dòng của bản game cũ, của web: NULL). Mã máy rỗng lưu NULL như `update_logins`.
    let dplat: Vec<Option<i16>> = rows
        .iter()
        .map(|r| r.device.as_ref().map(|d| d.platform.id() as i16))
        .collect();
    let dmodel: Vec<Option<&str>> = rows
        .iter()
        .map(|r| r.device.as_ref().map(|d| d.model.as_str()))
        .collect();
    let dos: Vec<Option<&str>> = rows
        .iter()
        .map(|r| r.device.as_ref().map(|d| d.os.as_str()))
        .collect();
    let did: Vec<Option<&str>> = rows
        .iter()
        .map(|r| {
            r.device
                .as_ref()
                .filter(|d| !d.id.is_empty())
                .map(|d| d.id.as_str())
        })
        .collect();
    sqlx::query(
        "INSERT INTO login_log (at, username, channel, result, ip, protocol, session, character_id, character_name,
             entered_at, ended_at, end_reason, end_note, platform, device_model, device_os, device_id)
         SELECT * FROM UNNEST($1::bigint[], $2::text[], $3::text[], $4::text[], $5::text[], $6::smallint[],
             $7::bigint[], $8::bigint[], $9::text[], $10::bigint[], $11::bigint[], $12::text[], $13::text[],
             $14::smallint[], $15::text[], $16::text[], $17::text[])",
    )
    .bind(&at)
    .bind(&user)
    .bind(&channel)
    .bind(&result)
    .bind(&ip)
    .bind(&protocol)
    .bind(&session)
    .bind(&cid)
    .bind(&cname)
    .bind(&entered)
    .bind(&ended)
    .bind(&reason)
    .bind(&note)
    .bind(&dplat)
    .bind(&dmodel)
    .bind(&dos)
    .bind(&did)
    .execute(&mut **tx)
    .await
    .map_err(backend)?;
    Ok(())
}

async fn update_logins(
    tx: &mut Transaction<'_, Postgres>,
    rows: &[LoginUpdate],
) -> Result<(), StoreError> {
    let (mut es, mut eat, mut eid, mut ename) = (Vec::new(), Vec::new(), Vec::new(), Vec::new());
    let (mut xs, mut xat, mut xreason, mut xnote) =
        (Vec::new(), Vec::new(), Vec::new(), Vec::new());
    let (mut ds, mut dplat, mut dmodel, mut dos, mut did) =
        (Vec::new(), Vec::new(), Vec::new(), Vec::new(), Vec::new());
    for u in rows {
        match u {
            LoginUpdate::Enter {
                session,
                at,
                character_id,
                character_name,
            } => {
                es.push(*session);
                eat.push(big(*at));
                eid.push(*character_id);
                ename.push(character_name.as_str());
            }
            LoginUpdate::End {
                session,
                at,
                reason,
                note,
            } => {
                xs.push(*session);
                xat.push(big(*at));
                xreason.push(reason.code());
                xnote.push(note.as_deref());
            }
            LoginUpdate::Device { session, device } => {
                ds.push(*session);
                dplat.push(device.platform.id() as i16);
                dmodel.push(device.model.as_str());
                dos.push(device.os.as_str());
                did.push((!device.id.is_empty()).then_some(device.id.as_str()));
            }
        }
    }
    if !es.is_empty() {
        sqlx::query(
            "UPDATE login_log l SET entered_at = t.at, character_id = t.cid, character_name = t.name
             FROM UNNEST($1::bigint[], $2::bigint[], $3::bigint[], $4::text[]) AS t(session, at, cid, name)
             WHERE l.session = t.session",
        )
        .bind(&es)
        .bind(&eat)
        .bind(&eid)
        .bind(&ename)
        .execute(&mut **tx)
        .await
        .map_err(backend)?;
    }
    if !xs.is_empty() {
        sqlx::query(
            "UPDATE login_log l SET ended_at = t.at, end_reason = t.reason, end_note = t.note
             FROM UNNEST($1::bigint[], $2::bigint[], $3::text[], $4::text[]) AS t(session, at, reason, note)
             WHERE l.session = t.session",
        )
        .bind(&xs)
        .bind(&xat)
        .bind(&xreason)
        .bind(&xnote)
        .execute(&mut **tx)
        .await
        .map_err(backend)?;
    }
    if !ds.is_empty() {
        sqlx::query(
            "UPDATE login_log l SET platform = t.platform, device_model = t.model, device_os = t.os,
                 device_id = COALESCE(t.id, l.device_id)
             FROM UNNEST($1::bigint[], $2::smallint[], $3::text[], $4::text[], $5::text[])
                 AS t(session, platform, model, os, id)
             WHERE l.session = t.session",
        )
        .bind(&ds)
        .bind(&dplat)
        .bind(&dmodel)
        .bind(&dos)
        .bind(&did)
        .execute(&mut **tx)
        .await
        .map_err(backend)?;
    }
    Ok(())
}

async fn write_journal(
    tx: &mut Transaction<'_, Postgres>,
    rows: &[JournalRow],
) -> Result<(), StoreError> {
    if rows.is_empty() {
        return Ok(());
    }
    let at: Vec<i64> = rows.iter().map(|r| big(r.at)).collect();
    let cid: Vec<i64> = rows.iter().map(|r| r.character_id).collect();
    let kind: Vec<&str> = rows.iter().map(|r| r.kind.code()).collect();
    let source: Vec<&str> = rows.iter().map(|r| r.source.as_str()).collect();
    let detail: Vec<String> = rows.iter().map(|r| r.detail.to_string()).collect();
    sqlx::query(
        "INSERT INTO journal_log (at, character_id, kind, source, detail)
         SELECT at, character_id, kind, source, detail::jsonb
         FROM UNNEST($1::bigint[], $2::bigint[], $3::text[], $4::text[], $5::text[])
           AS t(at, character_id, kind, source, detail)",
    )
    .bind(&at)
    .bind(&cid)
    .bind(&kind)
    .bind(&source)
    .bind(&detail)
    .execute(&mut **tx)
    .await
    .map_err(backend)?;
    Ok(())
}

impl HistoryStore for PgStore {
    fn history_write(&self, batch: HistoryBatch) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let HistoryBatch {
                battles,
                items,
                actions,
                logins,
                login_updates,
                journal,
            } = batch;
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
                    .map(|b| (int(b.drop_percent), int(b.xu_percent)))
                    .unzip();
                sqlx::query(
                    "INSERT INTO battle_log (at, character_id, mob_id, spawn, map, level, mob_level, turns, ms, exp,
                         xu, result, drops, rolled, drop_percent, xu_percent, auto, actions, react_min_ms,
                         react_med_ms, react_sd_ms, early, early_gap_ms)
                     SELECT at, character_id, mob_id, spawn, map, level, mob_level, turns, ms, exp, xu, result,
                         drops::jsonb, rolled, drop_percent, xu_percent, auto, actions, react_min_ms,
                         react_med_ms, react_sd_ms, early, early_gap_ms
                     FROM UNNEST($1::bigint[], $2::bigint[], $3::bigint[], $4::bigint[], $5::bigint[], $6::bigint[],
                         $7::bigint[], $8::bigint[], $9::bigint[], $10::bigint[], $11::bigint[], $12::smallint[],
                         $13::text[], $14::bool[], $15::int[], $16::int[], $17::bool[], $18::int[], $19::int[],
                         $20::int[], $21::int[], $22::int[], $23::int[])
                       AS t(at, character_id, mob_id, spawn, map, level, mob_level, turns, ms, exp, xu, result,
                         drops, rolled, drop_percent, xu_percent, auto, actions, react_min_ms, react_med_ms,
                         react_sd_ms, early, early_gap_ms)",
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
                .bind(battles.iter().map(|b| b.auto).collect::<Vec<_>>())
                .bind(pace_col(&battles, |p| p.actions))
                .bind(pace_col(&battles, |p| p.min_ms))
                .bind(pace_col(&battles, |p| p.median_ms))
                .bind(pace_col(&battles, |p| p.sd_ms))
                .bind(pace_col(&battles, |p| p.early))
                .bind(pace_col(&battles, |p| p.early_gap_ms))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            if !items.is_empty() {
                let mut nums: [Vec<i64>; 6] = Default::default();
                let mut small: [Vec<i16>; 3] = Default::default();
                let mut locked = Vec::with_capacity(items.len());
                let mut term = Vec::with_capacity(items.len());
                let mut gems = Vec::with_capacity(items.len());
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
                    small[2].push(i.element.map_or(-1, |e| e as i16));
                    locked.push(i.locked);
                    term.push(i.term.code());
                    gems.push(i.gems.to_i64());
                    source.push(i.source.clone());
                }
                sqlx::query(
                    "INSERT INTO item_log (at, character_id, item_id, qty, roll, balance_after, quality, plus, source,
                         element, locked, term, item_gems)
                     SELECT at, character_id, item_id, qty, roll, balance_after, quality, plus, source,
                         NULLIF(element, -1), locked, term, item_gems
                     FROM UNNEST($1::bigint[], $2::bigint[], $3::bigint[], $4::bigint[], $5::bigint[],
                         $6::bigint[], $7::smallint[], $8::smallint[], $9::text[], $10::smallint[], $11::bool[],
                         $12::bigint[], $13::bigint[])
                       AS t(at, character_id, item_id, qty, roll, balance_after, quality, plus, source, element,
                         locked, term, item_gems)",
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
                .bind(&small[2])
                .bind(&locked)
                .bind(&term)
                .bind(&gems)
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            write_actions(&mut tx, &actions).await?;
            // Dòng mới trước, rồi mới ghi thêm (vào game, ra) vào dòng có thể vừa thêm trong cùng lô.
            write_logins(&mut tx, &logins).await?;
            update_logins(&mut tx, &login_updates).await?;
            write_journal(&mut tx, &journal).await?;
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
                "SELECT mob_id, drop_percent, xu_percent, count(*) AS battles FROM battle_log
                 WHERE at >= $1 AND result = 1 AND rolled GROUP BY 1, 2, 3 ORDER BY 1, 2, 3",
            )
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            // Gom theo trận trước (một trận có thể thả cùng món nhiều lần), rồi theo nhóm.
            let items = sqlx::query(
                "WITH per AS (
                     SELECT b.id, b.mob_id, b.drop_percent, b.xu_percent, (e->>'item')::int AS item,
                            sum((e->>'qty')::bigint) AS q
                     FROM battle_log b, jsonb_array_elements(b.drops) e
                     WHERE b.at >= $1 AND b.result = 1 AND b.rolled
                     GROUP BY 1, 2, 3, 4, 5)
                 SELECT mob_id, drop_percent, xu_percent, item, sum(q)::bigint AS s,
                        sum(q * q)::bigint AS s2, count(*) AS hits
                 FROM per GROUP BY 1, 2, 3, 4 ORDER BY 1, 2, 3, 4",
            )
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let mut out: BTreeMap<(u32, u32, u32), DropStat> = BTreeMap::new();
            for r in &groups {
                let k = (n(r, "mob_id"), n(r, "drop_percent"), n(r, "xu_percent"));
                out.insert(
                    k,
                    DropStat {
                        mob_id: k.0,
                        drop_percent: k.1,
                        xu_percent: k.2,
                        battles: u(r, "battles"),
                        items: Vec::new(),
                    },
                );
            }
            for r in &items {
                let k = (n(r, "mob_id"), n(r, "drop_percent"), n(r, "xu_percent"));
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

    fn history_prune(&self, before: u64) -> BoxFuture<'_, Result<Pruned, StoreError>> {
        Box::pin(async move {
            let mut n = [0u64; 5];
            for (i, table) in [
                "battle_log",
                "item_log",
                "action_log",
                "login_log",
                "journal_log",
            ]
            .into_iter()
            .enumerate()
            {
                n[i] = sqlx::query(&format!("DELETE FROM {table} WHERE at < $1"))
                    .bind(big(before))
                    .execute(self.pool())
                    .await
                    .map_err(backend)?
                    .rows_affected();
            }
            Ok(Pruned {
                battles: n[0],
                items: n[1],
                actions: n[2],
                logins: n[3],
                journal: n[4],
            })
        })
    }

    fn action_log<'a>(
        &'a self,
        f: &'a ActionFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ActionRow>, StoreError>> {
        Box::pin(async move {
            const FROM: &str = "action_log a LEFT JOIN characters c ON c.id = a.character_id
                 WHERE ($1::bigint IS NULL OR a.character_id = $1) AND ($2::text IS NULL OR admin_fold(c.name) LIKE $2)
                 AND ($3::text IS NULL OR a.kind = $3) AND ($4::text IS NULL OR a.result = $4)
                 AND ($5::int IS NULL OR a.item_id = $5) AND ($6::int IS NULL OR a.plus_after >= $6)
                 AND ($7::bigint IS NULL OR a.at >= $7) AND ($8::bigint IS NULL OR a.at < $8)";
            let name = f.name.as_deref().map(like_folded);
            let kind = f.kind.map(|k| k.code());
            let result = f.result.map(|k| k.code());
            let item = f.item.map(int);
            let plus = f.min_plus.map(i32::from);
            let (from, to) = (f.from.map(big), f.to.map(big));
            let total = sqlx::query_scalar::<_, i64>(&format!("SELECT count(*) FROM {FROM}"))
                .bind(f.character_id)
                .bind(&name)
                .bind(kind)
                .bind(result)
                .bind(item)
                .bind(plus)
                .bind(from)
                .bind(to)
                .fetch_one(self.pool())
                .await
                .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {ACTION_COLUMNS} FROM {FROM} ORDER BY a.at DESC, a.id DESC LIMIT $9 OFFSET $10"
            ))
            .bind(f.character_id)
            .bind(&name)
            .bind(kind)
            .bind(result)
            .bind(item)
            .bind(plus)
            .bind(from)
            .bind(to)
            .bind(limit.min(HISTORY_PAGE_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(HistoryPage {
                rows: rows.iter().filter_map(action_row).collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn item_log_row(&self, id: u64) -> BoxFuture<'_, Result<Option<ItemRow>, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!(
                "SELECT {ITEM_COLUMNS} FROM item_log WHERE id = $1"
            ))
            .bind(big(id))
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.as_ref().map(item_row))
        })
    }

    fn action_log_row(&self, id: u64) -> BoxFuture<'_, Result<Option<ActionRow>, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!(
                "SELECT {ACTION_COLUMNS} FROM action_log a LEFT JOIN characters c ON c.id = a.character_id
                 WHERE a.id = $1"
            ))
            .bind(big(id))
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.as_ref().and_then(action_row))
        })
    }

    fn action_stats(&self, since: u64) -> BoxFuture<'_, Result<Vec<ActionStat>, StoreError>> {
        Box::pin(async move {
            let by_plus: Vec<&str> = ActionKind::all()
                .filter(|k| k.by_plus())
                .map(|k| k.code())
                .collect();
            let rows = sqlx::query(
                "SELECT kind, CASE WHEN kind = ANY($2) THEN plus_before + 1 ELSE 0 END AS plus, count(*) AS n,
                     count(*) FILTER (WHERE result = $3) AS ok, count(*) FILTER (WHERE result = $4) AS down,
                     count(rate) AS rated, coalesce(sum(least(rate, 100)::bigint), 0)::bigint AS rs,
                     coalesce(sum(least(rate, 100)::bigint * least(rate, 100)::bigint), 0)::bigint AS rs2,
                     count(*) FILTER (WHERE rate IS NOT NULL AND result = $3) AS rok,
                     coalesce(sum(xu), 0)::bigint AS xu, coalesce(sum(kim), 0)::bigint AS kim
                 FROM action_log WHERE at >= $1 GROUP BY 1, 2",
            )
            .bind(big(since))
            .bind(&by_plus)
            .bind(ActionResult::Success.code())
            .bind(ActionResult::Downgraded.code())
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let mut out: Vec<ActionStat> = rows
                .iter()
                .filter_map(|r| {
                    Some(ActionStat {
                        kind: ActionKind::from_code(r.get::<&str, _>("kind"))?,
                        plus: r.get::<i32, _>("plus").clamp(0, u8::MAX as i32) as u8,
                        count: u(r, "n"),
                        success: u(r, "ok"),
                        downgraded: u(r, "down"),
                        rated: u(r, "rated"),
                        rate_sum: u(r, "rs"),
                        rate_sq_sum: u(r, "rs2"),
                        rated_success: u(r, "rok"),
                        xu: u(r, "xu"),
                        kim: u(r, "kim"),
                    })
                })
                .collect();
            out.sort_by_key(|s| (s.kind, s.plus));
            Ok(out)
        })
    }

    fn login_log<'a>(
        &'a self,
        f: &'a LoginFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<LoginRow>, StoreError>> {
        Box::pin(async move {
            const WHERE: &str = "($1::text IS NULL OR username = $1)
                 AND ($2::text IS NULL OR admin_fold(username) LIKE $2 OR admin_fold(character_name) LIKE $2)
                 AND ($3::text IS NULL OR ip = $3) AND ($4::text IS NULL OR result = $4)
                 AND ($5::text IS NULL OR channel = $5)
                 AND ($6::bigint IS NULL OR at >= $6) AND ($7::bigint IS NULL OR at < $7)
                 AND ($8::text IS NULL OR device_id = $8)";
            let query = f.query.as_deref().map(like_folded);
            let result = f.result.map(|r| r.code());
            let channel = f.channel.map(|c| c.code());
            let (from, to) = (f.from.map(big), f.to.map(big));
            let total = sqlx::query_scalar::<_, i64>(&format!(
                "SELECT count(*) FROM login_log WHERE {WHERE}"
            ))
            .bind(&f.username)
            .bind(&query)
            .bind(&f.ip)
            .bind(result)
            .bind(channel)
            .bind(from)
            .bind(to)
            .bind(&f.device_id)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {LOGIN_COLUMNS} FROM login_log WHERE {WHERE}
                 ORDER BY at DESC, id DESC LIMIT $9 OFFSET $10"
            ))
            .bind(&f.username)
            .bind(&query)
            .bind(&f.ip)
            .bind(result)
            .bind(channel)
            .bind(from)
            .bind(to)
            .bind(&f.device_id)
            .bind(limit.min(HISTORY_PAGE_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(HistoryPage {
                rows: rows.iter().filter_map(login_row).collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn login_ips<'a>(
        &'a self,
        username: &'a str,
        since: u64,
    ) -> BoxFuture<'a, Result<Vec<IpAccount>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "WITH mine AS (SELECT DISTINCT ip FROM login_log WHERE username = $1 AND at >= $2)
                 SELECT l.ip, l.username, count(*) AS n, max(l.at) AS last_at
                 FROM login_log l JOIN mine ON mine.ip = l.ip
                 WHERE l.at >= $2 AND l.username <> ''
                 GROUP BY 1, 2 ORDER BY 1, 4 DESC, 2",
            )
            .bind(username)
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| IpAccount {
                    ip: r.get("ip"),
                    username: r.get("username"),
                    count: u(r, "n"),
                    last_at: u(r, "last_at"),
                })
                .collect())
        })
    }

    fn login_devices<'a>(
        &'a self,
        username: &'a str,
        since: u64,
    ) -> BoxFuture<'a, Result<Vec<DeviceAccount>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "WITH mine AS (SELECT DISTINCT device_id FROM login_log
                     WHERE username = $1 AND at >= $2 AND device_id IS NOT NULL)
                 SELECT l.device_id, l.username,
                     count(*) FILTER (WHERE l.result IN ('ok', 'token', 'register')) AS n,
                     count(*) FILTER (WHERE l.result NOT IN ('ok', 'token', 'register')) AS fails,
                     min(l.at) AS first_at, max(l.at) AS last_at,
                     (array_agg(l.platform ORDER BY l.at DESC) FILTER (WHERE l.device_model <> ''))[1] AS platform,
                     (array_agg(l.device_model ORDER BY l.at DESC) FILTER (WHERE l.device_model <> ''))[1] AS model,
                     (array_agg(l.device_os ORDER BY l.at DESC) FILTER (WHERE l.device_model <> ''))[1] AS os
                 FROM login_log l JOIN mine ON mine.device_id = l.device_id
                 WHERE l.at >= $2 AND l.username <> ''
                 GROUP BY 1, 2 ORDER BY 1, last_at DESC, 2",
            )
            .bind(username)
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| DeviceAccount {
                    device_id: r.get("device_id"),
                    username: r.get("username"),
                    count: u(r, "n"),
                    fails: u(r, "fails"),
                    first_at: u(r, "first_at"),
                    last_at: u(r, "last_at"),
                    platform: game_core::device::Platform::from_id(
                        r.get::<Option<i16>, _>("platform").unwrap_or(0) as u8,
                    ),
                    model: r.get::<Option<String>, _>("model").unwrap_or_default(),
                    os: r.get::<Option<String>, _>("os").unwrap_or_default(),
                })
                .collect())
        })
    }

    fn journal_log<'a>(
        &'a self,
        character_id: i64,
        kind: Option<JournalKind>,
        range: (Option<u64>, Option<u64>),
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<JournalRow>, StoreError>> {
        Box::pin(async move {
            const WHERE: &str = "character_id = $1 AND ($2::text IS NULL OR kind = $2)
                 AND ($3::bigint IS NULL OR at >= $3) AND ($4::bigint IS NULL OR at < $4)";
            let kind = kind.map(|k| k.code());
            let (from, to) = (range.0.map(big), range.1.map(big));
            let total = sqlx::query_scalar::<_, i64>(&format!(
                "SELECT count(*) FROM journal_log WHERE {WHERE}"
            ))
            .bind(character_id)
            .bind(kind)
            .bind(from)
            .bind(to)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {JOURNAL_COLUMNS} FROM journal_log WHERE {WHERE}
                 ORDER BY at DESC, id DESC LIMIT $5 OFFSET $6"
            ))
            .bind(character_id)
            .bind(kind)
            .bind(from)
            .bind(to)
            .bind(limit.min(HISTORY_PAGE_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(HistoryPage {
                rows: rows.iter().filter_map(journal_row).collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn trial_stats(&self, since: u64) -> BoxFuture<'_, Result<TrialStats, StoreError>> {
        Box::pin(async move {
            const FROM: &str = "journal_log WHERE kind = $1 AND at >= $2";
            let kind = JournalKind::Trial.code();
            let players: i64 =
                sqlx::query_scalar(&format!("SELECT count(DISTINCT character_id) FROM {FROM}"))
                    .bind(kind)
                    .bind(big(since))
                    .fetch_one(self.pool())
                    .await
                    .map_err(backend)?;
            let sums: Vec<String> = TRIAL_COUNTS
                .iter()
                .map(|k| format!("coalesce(sum((detail->>'{k}')::bigint), 0)::bigint"))
                .collect();
            let groups = sqlx::query(&format!(
                "SELECT coalesce((detail->>'level')::int, 0) AS level, coalesce((detail->>'cleared')::int, 0) AS cleared,
                        coalesce(detail->>'end', '') AS ended, count(*) AS runs, ARRAY[{}] AS counts
                 FROM {FROM} GROUP BY 1, 2, 3 ORDER BY 1, 2, 3",
                sums.join(", ")
            ))
            .bind(kind)
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let cards: Vec<(i32, i64)> = sqlx::query_as(
                "SELECT (c->>0)::int, count(*) FROM journal_log, jsonb_array_elements(detail->'cards') AS c
                 WHERE kind = $1 AND at >= $2 GROUP BY 1 ORDER BY 1",
            )
            .bind(kind)
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(TrialStats {
                players: players.max(0) as u64,
                groups: groups
                    .iter()
                    .map(|r| {
                        let counts: Vec<i64> = r.get("counts");
                        TrialGroup {
                            level: r.get::<i32, _>("level").clamp(0, u16::MAX as i32) as u16,
                            cleared: r.get::<i32, _>("cleared").max(0) as u32,
                            end: r.get("ended"),
                            runs: u(r, "runs"),
                            counts: std::array::from_fn(|i| {
                                counts.get(i).map_or(0, |&n| n.max(0) as u64)
                            }),
                        }
                    })
                    .collect(),
                cards: cards
                    .into_iter()
                    .map(|(c, n)| (c.clamp(0, u8::MAX as i32) as u8, n.max(0) as u64))
                    .collect(),
            })
        })
    }
}
