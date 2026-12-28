//! Cảnh báo bất thường của `PgStore` (`crate::alerts`, migration 0046). Mỗi câu đọc chỉ khoảng gần nhất theo chỉ mục
//! thời gian (`item_log_item_at`, `battle_log_at`, `journal_log_at`, `action_log_at`, `login_log_at`, `market_sold_at`,
//! `sent_mails_at`) và gom trong database (GROUP BY), không đọc từng dòng lên.

use sqlx::postgres::PgRow;
use sqlx::Row;

use game_core::alerts::{
    continues, status_after, Alert, AlertRule, AlertStatus, EarlySum, ExpGain, Found, GapStat,
    IpTrade, MoneyNet, NoDeviceSum, PaceGroup, PlayRun, RatedGroup, RejectSum, Severity, TradeVia,
};
use game_core::history::{ActionKind, JournalKind};
use game_core::wallet::{MONEY_KIM, MONEY_XU};

use super::{backend, big, PgStore};
use crate::alerts::*;
use crate::history::HistoryPage;
use crate::{BoxFuture, StoreError};

const COLUMNS: &str = "a.id, a.rule, a.character_id, coalesce(c.name, '') AS name, a.severity, a.status, \
     a.evidence::text AS evidence, a.first_seen, a.last_seen, a.hits, a.note, a.updated_by, a.updated_at";

fn u(r: &PgRow, col: &str) -> u64 {
    r.get::<i64, _>(col).max(0) as u64
}

/// Dòng có luật hay trạng thái lạ (bản server mới hơn đã ghi) thì bỏ.
fn alert_row(r: &PgRow) -> Option<Alert> {
    let evidence: String = r.get("evidence");
    Some(Alert {
        id: u(r, "id"),
        rule: AlertRule::from_code(r.get::<&str, _>("rule"))?,
        character_id: r.get("character_id"),
        name: r.get("name"),
        severity: Severity::from_level(r.get::<i16, _>("severity").clamp(0, 3) as u8),
        status: AlertStatus::from_code(r.get::<&str, _>("status"))?,
        evidence: serde_json::from_str(&evidence).unwrap_or_default(),
        first_seen: u(r, "first_seen"),
        last_seen: u(r, "last_seen"),
        hits: r.get::<i32, _>("hits").max(0) as u32,
        note: r.get("note"),
        updated_by: r.get("updated_by"),
        updated_at: r
            .get::<Option<i64>, _>("updated_at")
            .map(|v| v.max(0) as u64),
    })
}

impl AlertStore for PgStore {
    fn alert_money(
        &self,
        since_day: u64,
        since_hour: u64,
    ) -> BoxFuture<'_, Result<Vec<MoneyNet>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT character_id, item_id, source,
                     coalesce(sum(qty) FILTER (WHERE at >= $2), 0)::bigint AS hour, sum(qty)::bigint AS day
                 FROM item_log
                 WHERE item_id BETWEEN $3 AND $4 AND at >= $1 AND source <> 'admin'
                 GROUP BY character_id, item_id, source",
            )
            .bind(big(since_day))
            .bind(big(since_hour))
            .bind(MONEY_XU as i32)
            .bind(MONEY_KIM as i32)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| MoneyNet {
                    character_id: r.get("character_id"),
                    item_id: r.get::<i32, _>("item_id").max(0) as u32,
                    source: r.get("source"),
                    hour: r.get("hour"),
                    day: r.get("day"),
                })
                .collect())
        })
    }

    fn alert_exp(&self, since: u64) -> BoxFuture<'_, Result<Vec<ExpGain>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "WITH g AS (
                     SELECT character_id, exp FROM battle_log WHERE at >= $1 AND exp > 0
                     UNION ALL
                     SELECT character_id, (detail->>'exp')::bigint FROM journal_log
                     WHERE at >= $1 AND kind = 'exp' AND source NOT IN ('admin', 'use') AND (detail->>'exp')::bigint > 0
                 )
                 SELECT g.character_id, c.level, sum(g.exp)::bigint AS exp
                 FROM g JOIN characters c ON c.id = g.character_id
                 GROUP BY g.character_id, c.level",
            )
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| ExpGain {
                    character_id: r.get("character_id"),
                    level: r.get::<i32, _>("level").clamp(0, u16::MAX as i32) as u16,
                    exp: r.get("exp"),
                })
                .collect())
        })
    }

    fn alert_rated(&self, since: u64) -> BoxFuture<'_, Result<Vec<RatedGroup>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT character_id, kind, rate, count(*) AS n, count(*) FILTER (WHERE result = 'success') AS k
                 FROM action_log WHERE at >= $1 AND rate BETWEEN 1 AND 99
                 GROUP BY character_id, kind, rate",
            )
            .bind(big(since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .filter_map(|r| {
                    Some(RatedGroup {
                        character_id: r.get("character_id"),
                        kind: ActionKind::from_code(r.get::<&str, _>("kind"))?,
                        rate: r.get::<i16, _>("rate").max(0) as u32,
                        rows: u(r, "n"),
                        successes: u(r, "k"),
                    })
                })
                .collect())
        })
    }

    fn alert_trades<'a>(
        &'a self,
        since: u64,
        ignore: &'a [String],
    ) -> BoxFuture<'a, Result<Vec<IpTrade>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "WITH ips AS (
                     SELECT DISTINCT c.id AS cid, l.ip FROM login_log l JOIN characters c ON c.username = l.username
                     WHERE l.at >= $1 AND l.result IN ('ok', 'token', 'register') AND l.ip <> '' AND NOT (l.ip = ANY($2))
                 ), mi AS (
                     SELECT i.mail_id, sum(i.qty)::bigint AS q FROM sent_mail_items i
                     JOIN sent_mails s ON s.mail_id = i.mail_id WHERE s.created_at >= $1 GROUP BY i.mail_id
                 ), t AS (
                     SELECT seller_id AS a, buyer_id AS b, 'market' AS via, count(*) AS n,
                         coalesce(sum(price) FILTER (WHERE currency = 0), 0)::bigint AS xu,
                         0::bigint AS items, max(closed_at) AS last_at,
                         coalesce(sum(price) FILTER (WHERE currency = 2), 0)::bigint AS kim
                     FROM market_listings
                     WHERE status = 1 AND closed_at >= $1 AND buyer_id IS NOT NULL AND buyer_id <> seller_id
                     GROUP BY seller_id, buyer_id
                     UNION ALL
                     SELECT s.sender_id, s.recipient_id, 'mail', count(*), 0::bigint,
                         coalesce(sum(mi.q), 0)::bigint, max(s.created_at), 0::bigint
                     FROM sent_mails s LEFT JOIN mi ON mi.mail_id = s.mail_id
                     WHERE s.created_at >= $1 AND s.recipient_id IS NOT NULL AND s.recipient_id <> s.sender_id
                     GROUP BY s.sender_id, s.recipient_id
                 )
                 SELECT t.a, ca.name AS a_name, t.b, cb.name AS b_name, t.via, t.n, t.xu, t.kim, t.items, t.last_at,
                     ARRAY(SELECT x.ip FROM ips x JOIN ips y ON y.ip = x.ip AND y.cid = t.b
                           WHERE x.cid = t.a ORDER BY x.ip) AS shared
                 FROM t JOIN characters ca ON ca.id = t.a JOIN characters cb ON cb.id = t.b",
            )
            .bind(big(since))
            .bind(ignore)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .filter_map(|r| {
                    let ips: Vec<String> = r.get("shared");
                    (!ips.is_empty()).then(|| IpTrade {
                        from: r.get("a"),
                        from_name: r.get("a_name"),
                        to: r.get("b"),
                        to_name: r.get("b_name"),
                        via: if r.get::<&str, _>("via") == "market" {
                            TradeVia::Market
                        } else {
                            TradeVia::Mail
                        },
                        count: u(r, "n"),
                        xu: u(r, "xu"),
                        kim: u(r, "kim"),
                        items: u(r, "items"),
                        ips,
                        last_at: u(r, "last_at"),
                    })
                })
                .collect())
        })
    }

    fn alert_pace(
        &self,
        since: u64,
        min_actions: u32,
        fast_ms: u32,
        regular_sd_ms: u32,
        auto_min_actions: u32,
        auto_ms: u32,
    ) -> BoxFuture<'_, Result<Vec<PaceGroup>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "WITH b AS (
                     SELECT character_id, at, auto, react_min_ms, react_med_ms, react_sd_ms,
                         (actions >= $2) AS m,
                         (auto IS TRUE AND actions >= $5) AS am
                     FROM battle_log WHERE at >= $1 AND (actions >= $2 OR (auto IS TRUE AND actions >= $5))
                 ), f AS (
                     SELECT *,
                         (m AND $3 > 0 AND react_med_ms < $3) AS fast,
                         (m AND $4 > 0 AND auto = false AND react_sd_ms < $4) AS regular,
                         (am AND $6 > 0 AND react_med_ms < $6) AS afast
                     FROM b
                 )
                 SELECT character_id, count(*) FILTER (WHERE m) AS n, count(*) FILTER (WHERE fast) AS fast,
                     count(*) FILTER (WHERE regular) AS regular, count(*) FILTER (WHERE m AND auto) AS auto_n,
                     min(react_med_ms) FILTER (WHERE m) AS best,
                     round(avg(react_med_ms) FILTER (WHERE m))::int AS avg_med,
                     min(react_min_ms) FILTER (WHERE m) AS min_ms,
                     coalesce(max(at) FILTER (WHERE m), 0) AS last_at,
                     count(*) FILTER (WHERE am) AS a_n, count(*) FILTER (WHERE afast) AS a_fast,
                     min(react_med_ms) FILTER (WHERE am) AS a_best,
                     round(avg(react_med_ms) FILTER (WHERE am))::int AS a_avg,
                     min(react_min_ms) FILTER (WHERE am) AS a_min,
                     coalesce(max(at) FILTER (WHERE afast), 0) AS a_last
                 FROM f GROUP BY character_id HAVING bool_or(fast) OR bool_or(regular) OR bool_or(afast)",
            )
            .bind(big(since))
            .bind(min_actions.min(i32::MAX as u32) as i32)
            .bind(fast_ms.min(i32::MAX as u32) as i32)
            .bind(regular_sd_ms.min(i32::MAX as u32) as i32)
            .bind(auto_min_actions.min(i32::MAX as u32) as i32)
            .bind(auto_ms.min(i32::MAX as u32) as i32)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let ms = |r: &PgRow, c: &str| r.get::<Option<i32>, _>(c).unwrap_or(0).max(0) as u32;
            Ok(rows
                .iter()
                .map(|r| PaceGroup {
                    character_id: r.get("character_id"),
                    battles: u(r, "n"),
                    fast: u(r, "fast"),
                    regular: u(r, "regular"),
                    auto: u(r, "auto_n"),
                    best_median_ms: ms(r, "best"),
                    avg_median_ms: ms(r, "avg_med"),
                    min_ms: ms(r, "min_ms"),
                    last_at: u(r, "last_at"),
                    auto_battles: u(r, "a_n"),
                    auto_fast: u(r, "a_fast"),
                    auto_best_median_ms: ms(r, "a_best"),
                    auto_avg_median_ms: ms(r, "a_avg"),
                    auto_min_ms: ms(r, "a_min"),
                    auto_last_at: u(r, "a_last"),
                })
                .collect())
        })
    }

    fn alert_early(
        &self,
        since: u64,
        min_early: u32,
    ) -> BoxFuture<'_, Result<Vec<EarlySum>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT character_id, count(*) FILTER (WHERE early > 0) AS battles,
                     coalesce(sum(actions), 0)::bigint AS moves, coalesce(sum(early), 0)::bigint AS early,
                     coalesce(max(early_gap_ms), 0) AS gap, coalesce(max(at) FILTER (WHERE early > 0), 0) AS last_at
                 FROM battle_log WHERE at >= $1 AND actions > 0
                 GROUP BY character_id HAVING coalesce(sum(early), 0) >= $2",
            )
            .bind(big(since))
            .bind(min_early.max(1) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| EarlySum {
                    character_id: r.get("character_id"),
                    battles: u(r, "battles"),
                    moves: u(r, "moves"),
                    early: u(r, "early"),
                    max_gap_ms: r.get::<i32, _>("gap").max(0) as u32,
                    last_at: u(r, "last_at"),
                })
                .collect())
        })
    }

    fn alert_gaps(
        &self,
        since: u64,
        max_ms: u64,
        min_gaps: u32,
    ) -> BoxFuture<'_, Result<Vec<GapStat>, StoreError>> {
        Box::pin(async move {
            // Như `core::alerts::gap_stats`. Gom hết trong database, chỉ trả nhân vật đủ số lần nghỉ.
            let rows = sqlx::query(
                "WITH b AS (
                     SELECT character_id, at - ms AS s, at AS e FROM battle_log WHERE at >= $1 AND auto = false
                 ), g AS (
                     SELECT character_id, s - lag(e) OVER (PARTITION BY character_id ORDER BY s, e) AS gap,
                         max(e) OVER (PARTITION BY character_id) AS last_at
                     FROM b
                 )
                 SELECT character_id, count(*) AS n,
                     percentile_disc(0.5) WITHIN GROUP (ORDER BY gap) AS p50,
                     percentile_disc(0.9) WITHIN GROUP (ORDER BY gap) AS p90,
                     max(last_at) AS last_at
                 FROM g WHERE gap BETWEEN 0 AND $2
                 GROUP BY character_id HAVING count(*) >= $3",
            )
            .bind(big(since))
            .bind(big(max_ms))
            .bind(min_gaps.max(1) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let ms = |r: &PgRow, c: &str| r.get::<i64, _>(c).clamp(0, u32::MAX as i64) as u32;
            Ok(rows
                .iter()
                .map(|r| GapStat {
                    character_id: r.get("character_id"),
                    gaps: u(r, "n"),
                    p50_ms: ms(r, "p50"),
                    p90_ms: ms(r, "p90"),
                    last_at: u(r, "last_at"),
                })
                .collect())
        })
    }

    fn alert_no_device(
        &self,
        since: u64,
        min_battles: u32,
        report_since: u64,
    ) -> BoxFuture<'_, Result<Vec<NoDeviceSum>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT b.character_id, b.n, b.last_at, coalesce(d.at, 0) AS rep
                 FROM (SELECT character_id, count(*) AS n, max(at) AS last_at FROM battle_log
                       WHERE at >= $1 AND auto = false GROUP BY character_id HAVING count(*) >= $2) b
                 LEFT JOIN device_reports d ON d.character_id = b.character_id
                 WHERE d.character_id IS NULL OR d.at < $3",
            )
            .bind(big(since))
            .bind(min_battles.max(1) as i64)
            .bind(big(report_since))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| NoDeviceSum {
                    character_id: r.get("character_id"),
                    battles: u(r, "n"),
                    last_report_at: u(r, "rep"),
                    last_at: u(r, "last_at"),
                })
                .collect())
        })
    }

    fn alert_rejects(&self, since: u64) -> BoxFuture<'_, Result<Vec<RejectSum>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT character_id,
                     coalesce(sum((detail->>'count')::bigint), 0)::bigint AS n,
                     coalesce(sum((detail->>'outside')::bigint), 0)::bigint AS outside,
                     coalesce(sum((detail->>'jump')::bigint), 0)::bigint AS jump,
                     coalesce(sum((detail->>'physics')::bigint), 0)::bigint AS physics,
                     coalesce(sum((detail->>'speed')::bigint), 0)::bigint AS speed,
                     coalesce(sum((detail->>'lag')::bigint), 0)::bigint AS lag,
                     coalesce(sum((detail->>'clock')::bigint), 0)::bigint AS clock,
                     coalesce(max((detail->>'clockPercent')::bigint), 0)::bigint AS clock_percent,
                     array_agg(DISTINCT (detail->>'map')::int) AS maps, max(at) AS last_at
                 FROM journal_log WHERE kind = $2 AND at >= $1 GROUP BY character_id",
            )
            .bind(big(since))
            .bind(JournalKind::MoveReject.code())
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| RejectSum {
                    character_id: r.get("character_id"),
                    count: u(r, "n"),
                    outside: u(r, "outside"),
                    jump: u(r, "jump"),
                    physics: u(r, "physics"),
                    speed: u(r, "speed"),
                    lag: u(r, "lag"),
                    clock: u(r, "clock"),
                    clock_percent: u(r, "clock_percent"),
                    maps: r
                        .get::<Vec<Option<i32>>, _>("maps")
                        .into_iter()
                        .flatten()
                        .map(|m| m.clamp(0, u16::MAX as i32) as u16)
                        .collect(),
                    last_at: u(r, "last_at"),
                })
                .collect())
        })
    }

    fn alert_runs(
        &self,
        since: u64,
        gap_ms: u64,
        min_ms: u64,
    ) -> BoxFuture<'_, Result<Vec<PlayRun>, StoreError>> {
        Box::pin(async move {
            // Như `core::alerts::play_runs`: trận sau bắt đầu quá `gap_ms` sau lúc kết thúc muộn nhất của các trận trước
            // thì mở đoạn mới.
            let rows = sqlx::query(
                "WITH b AS (
                     SELECT character_id, at - ms AS s, at AS e FROM battle_log WHERE at >= $1 AND auto = false
                 ), m AS (
                     SELECT *, max(e) OVER (PARTITION BY character_id ORDER BY s, e
                         ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING) AS prev_e
                     FROM b
                 ), g AS (
                     SELECT *, sum(CASE WHEN prev_e IS NULL OR s > prev_e + $2 THEN 1 ELSE 0 END)
                         OVER (PARTITION BY character_id ORDER BY s, e ROWS UNBOUNDED PRECEDING) AS grp
                     FROM m
                 ), r AS (
                     SELECT character_id, min(s) AS f, max(e) AS t, count(*) AS n FROM g GROUP BY character_id, grp
                 )
                 SELECT DISTINCT ON (character_id) character_id, f, t, n FROM r
                 WHERE t - f >= $3 ORDER BY character_id, t - f DESC, f",
            )
            .bind(big(since))
            .bind(big(gap_ms))
            .bind(big(min_ms))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| PlayRun {
                    character_id: r.get("character_id"),
                    from: u(r, "f"),
                    to: u(r, "t"),
                    battles: u(r, "n"),
                })
                .collect())
        })
    }

    fn alert_record(
        &self,
        found: Found,
        now: u64,
        span_ms: u64,
    ) -> BoxFuture<'_, Result<Recorded, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            // Một lần ghi mỗi (luật, nhân vật) mỗi lúc: hai lần quét cùng lúc không mở hai cảnh báo.
            sqlx::query("SELECT pg_advisory_xact_lock(hashtext($1), hashtext($2))")
                .bind(found.rule.code())
                .bind(found.character_id.to_string())
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            let last = sqlx::query(
                "SELECT id, status, severity, last_seen FROM alerts WHERE rule = $1 AND character_id = $2
                 ORDER BY id DESC LIMIT 1",
            )
            .bind(found.rule.code())
            .bind(found.character_id)
            .fetch_optional(&mut *tx)
            .await
            .map_err(backend)?;
            let evidence = found.evidence.to_string();
            let level = found.severity.level() as i16;
            let cont = last.as_ref().and_then(|r| {
                let status = AlertStatus::from_code(r.get::<&str, _>("status"))?;
                let before = Severity::from_level(r.get::<i16, _>("severity").clamp(0, 3) as u8);
                continues(status, u(r, "last_seen"), now, span_ms)
                    .then(|| (u(r, "id"), status_after(status, before, found.severity)))
            });
            let rec = match cont {
                Some((id, status)) => {
                    sqlx::query(
                        "UPDATE alerts SET severity = $2, status = $3, evidence = $4::jsonb, last_seen = $5,
                             hits = hits + 1
                         WHERE id = $1",
                    )
                    .bind(big(id))
                    .bind(level)
                    .bind(status.code())
                    .bind(&evidence)
                    .bind(big(now))
                    .execute(&mut *tx)
                    .await
                    .map_err(backend)?;
                    Recorded { id, created: false }
                }
                None => {
                    let id = sqlx::query_scalar::<_, i64>(
                        "INSERT INTO alerts (rule, character_id, severity, status, evidence, first_seen, last_seen)
                         VALUES ($1, $2, $3, 'new', $4::jsonb, $5, $5) RETURNING id",
                    )
                    .bind(found.rule.code())
                    .bind(found.character_id)
                    .bind(level)
                    .bind(&evidence)
                    .bind(big(now))
                    .fetch_one(&mut *tx)
                    .await
                    .map_err(backend)?;
                    Recorded {
                        id: id.max(0) as u64,
                        created: true,
                    }
                }
            };
            tx.commit().await.map_err(backend)?;
            Ok(rec)
        })
    }

    fn alerts<'a>(
        &'a self,
        f: &'a AlertFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<Alert>, StoreError>> {
        Box::pin(async move {
            const FROM: &str = "alerts a LEFT JOIN characters c ON c.id = a.character_id
                 WHERE ($1::text IS NULL OR a.status = $1) AND ($2::text[] IS NULL OR a.rule = ANY($2))
                 AND ($3::smallint IS NULL OR a.severity = $3) AND ($4::bigint IS NULL OR a.character_id = $4)";
            let status = f.status.map(|s| s.code());
            let rule = f.rule_codes();
            let sev = f.severity.map(|s| s.level() as i16);
            let total = sqlx::query_scalar::<_, i64>(&format!("SELECT count(*) FROM {FROM}"))
                .bind(status)
                .bind(&rule)
                .bind(sev)
                .bind(f.character_id)
                .fetch_one(self.pool())
                .await
                .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM {FROM} ORDER BY a.last_seen DESC, a.id DESC LIMIT $5 OFFSET $6"
            ))
            .bind(status)
            .bind(&rule)
            .bind(sev)
            .bind(f.character_id)
            .bind(limit as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(HistoryPage {
                rows: rows.iter().filter_map(alert_row).collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn alert(&self, id: u64) -> BoxFuture<'_, Result<Option<Alert>, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM alerts a LEFT JOIN characters c ON c.id = a.character_id WHERE a.id = $1"
            ))
            .bind(big(id))
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.as_ref().and_then(alert_row))
        })
    }

    fn alert_set<'a>(
        &'a self,
        id: u64,
        status: Option<AlertStatus>,
        note: Option<&'a str>,
        actor: &'a str,
        now: u64,
    ) -> BoxFuture<'a, Result<Option<Alert>, StoreError>> {
        Box::pin(async move {
            sqlx::query(
                "UPDATE alerts SET status = coalesce($2, status), note = coalesce($3, note), updated_by = $4,
                     updated_at = $5
                 WHERE id = $1",
            )
            .bind(big(id))
            .bind(status.map(|s| s.code()))
            .bind(note)
            .bind(actor)
            .bind(big(now))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            self.alert(id).await
        })
    }

    fn alerts_seen<'a>(
        &'a self,
        f: &'a AlertFilter,
        actor: &'a str,
        now: u64,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE alerts SET status = $1, updated_by = $6, updated_at = $7
                 WHERE status = $2 AND ($3::text[] IS NULL OR rule = ANY($3))
                 AND ($4::smallint IS NULL OR severity = $4) AND ($5::bigint IS NULL OR character_id = $5)",
            )
            .bind(AlertStatus::Seen.code())
            .bind(AlertStatus::New.code())
            .bind(f.rule_codes())
            .bind(f.severity.map(|s| s.level() as i16))
            .bind(f.character_id)
            .bind(actor)
            .bind(big(now))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected())
        })
    }

    fn alert_counts(&self) -> BoxFuture<'_, Result<AlertCounts, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query("SELECT status, count(*) AS n FROM alerts GROUP BY status")
                .fetch_all(self.pool())
                .await
                .map_err(backend)?;
            let mut c = AlertCounts::default();
            for r in &rows {
                let n = u(r, "n");
                match AlertStatus::from_code(r.get::<&str, _>("status")) {
                    Some(AlertStatus::New) => c.new = n,
                    Some(AlertStatus::Seen) => c.seen = n,
                    Some(AlertStatus::Ignored) => c.ignored = n,
                    None => {}
                }
            }
            Ok(c)
        })
    }

    fn alert_rule_counts<'a>(
        &'a self,
        f: &'a AlertFilter,
    ) -> BoxFuture<'a, Result<Vec<(AlertRule, u64)>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT rule, count(*) AS n FROM alerts
                 WHERE ($1::text IS NULL OR status = $1) AND ($2::smallint IS NULL OR severity = $2)
                 AND ($3::bigint IS NULL OR character_id = $3)
                 GROUP BY rule",
            )
            .bind(f.status.map(|s| s.code()))
            .bind(f.severity.map(|s| s.level() as i16))
            .bind(f.character_id)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .filter_map(|r| Some((AlertRule::from_code(r.get::<&str, _>("rule"))?, u(r, "n"))))
                .collect())
        })
    }

    fn alerts_prune(&self, before: u64) -> BoxFuture<'_, Result<u64, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query("DELETE FROM alerts WHERE last_seen < $1")
                .bind(big(before))
                .execute(self.pool())
                .await
                .map_err(backend)?;
            Ok(r.rows_affected())
        })
    }
}
