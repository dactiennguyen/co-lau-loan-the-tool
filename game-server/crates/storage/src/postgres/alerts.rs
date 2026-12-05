//! Cảnh báo bất thường của `PgStore` (`crate::alerts`, migration 0046). Mỗi câu đọc chỉ khoảng gần nhất theo chỉ mục
//! thời gian (`item_log_item_at`, `battle_log_at`, `journal_log_at`, `action_log_at`, `login_log_at`, `market_sold_at`,
//! `sent_mails_at`) và gom trong database (GROUP BY), không đọc từng dòng lên.

use sqlx::postgres::PgRow;
use sqlx::Row;

use game_core::alerts::{
    continues, status_after, Alert, AlertRule, AlertStatus, ExpGain, Found, IpTrade, MoneyNet,
    RatedGroup, Severity, TradeVia,
};
use game_core::history::ActionKind;
use game_core::wallet::{MONEY_LUONG, MONEY_XU};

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
            .bind(MONEY_LUONG as i32)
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
                     WHERE at >= $1 AND kind = 'exp' AND source <> 'admin' AND (detail->>'exp')::bigint > 0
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
                     WHERE l.at >= $1 AND l.result IN ('ok', 'register') AND l.ip <> '' AND NOT (l.ip = ANY($2))
                 ), mi AS (
                     SELECT i.mail_id, sum(i.qty)::bigint AS q FROM sent_mail_items i
                     JOIN sent_mails s ON s.mail_id = i.mail_id WHERE s.created_at >= $1 GROUP BY i.mail_id
                 ), t AS (
                     SELECT seller_id AS a, buyer_id AS b, 'market' AS via, count(*) AS n, sum(price)::bigint AS xu,
                         0::bigint AS items, max(closed_at) AS last_at
                     FROM market_listings
                     WHERE status = 1 AND closed_at >= $1 AND buyer_id IS NOT NULL AND buyer_id <> seller_id
                     GROUP BY seller_id, buyer_id
                     UNION ALL
                     SELECT s.sender_id, s.recipient_id, 'mail', count(*), 0::bigint,
                         coalesce(sum(mi.q), 0)::bigint, max(s.created_at)
                     FROM sent_mails s LEFT JOIN mi ON mi.mail_id = s.mail_id
                     WHERE s.created_at >= $1 AND s.recipient_id IS NOT NULL AND s.recipient_id <> s.sender_id
                     GROUP BY s.sender_id, s.recipient_id
                 )
                 SELECT t.a, ca.name AS a_name, t.b, cb.name AS b_name, t.via, t.n, t.xu, t.items, t.last_at,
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
                        items: u(r, "items"),
                        ips,
                        last_at: u(r, "last_at"),
                    })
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
                 WHERE ($1::text IS NULL OR a.status = $1) AND ($2::text IS NULL OR a.rule = $2)
                 AND ($3::smallint IS NULL OR a.severity = $3) AND ($4::bigint IS NULL OR a.character_id = $4)";
            let status = f.status.map(|s| s.code());
            let rule = f.rule.map(|s| s.code());
            let sev = f.severity.map(|s| s.level() as i16);
            let total = sqlx::query_scalar::<_, i64>(&format!("SELECT count(*) FROM {FROM}"))
                .bind(status)
                .bind(rule)
                .bind(sev)
                .bind(f.character_id)
                .fetch_one(self.pool())
                .await
                .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM {FROM} ORDER BY a.last_seen DESC, a.id DESC LIMIT $5 OFFSET $6"
            ))
            .bind(status)
            .bind(rule)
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
