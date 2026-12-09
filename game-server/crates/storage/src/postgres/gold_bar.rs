//! Thanh vàng của `PgStore` (`crate::gold_bar`, migration 0058). Thứ tự khoá: dòng `characters` → dòng
//! `gold_bar_accounts` của tài khoản.

use sqlx::postgres::PgRow;
use sqlx::Row as _;

use game_core::common::Date;
use game_core::gold_bar::{Exchange, Tier};
use game_core::wallet::Currency;

use super::player::{date_text, save_player};
use super::{backend, big, load_player, PgStore};
use crate::{
    like_folded, BoxFuture, GoldBarFilter, GoldBarRow, GoldBarStore, GoldBarUpdate, HistoryPage,
    StoreError, HISTORY_PAGE_MAX,
};

const COLUMNS: &str = "g.id, g.at, g.username, g.character_id, coalesce(c.name, '') AS name, \
     to_char(g.period_start, 'YYYY-MM-DD') AS period_start, g.tier, g.currency, g.amount, g.cap, \
     g.bar_before, g.bar_after";

const FROM: &str = "gold_bar_log g LEFT JOIN characters c ON c.id = g.character_id
     WHERE ($1::bigint IS NULL OR g.character_id = $1) AND ($2::text IS NULL OR admin_fold(c.name) LIKE $2)
     AND ($3::text IS NULL OR admin_fold(g.username) LIKE $3)
     AND ($4::bigint IS NULL OR g.at >= $4) AND ($5::bigint IS NULL OR g.at < $5)";

fn u(v: i64) -> u64 {
    v.max(0) as u64
}

/// Bảng có CHECK cho `tier` và `currency`, cột ngày là `DATE` nên luôn đọc được; dòng hỏng thì bỏ.
fn row(r: &PgRow) -> Option<GoldBarRow> {
    Some(GoldBarRow {
        id: u(r.get("id")),
        at: u(r.get("at")),
        username: r.get("username"),
        character_id: r.get("character_id"),
        name: r.get("name"),
        exchange: Exchange {
            period: Date::parse(r.get::<&str, _>("period_start"))?,
            tier: Tier::from_id(r.get::<i16, _>("tier").clamp(0, 255) as u8)?,
            currency: Currency::from_u8(r.get::<i16, _>("currency").clamp(0, 255) as u8)?,
            amount: u(r.get("amount")),
            cap: u(r.get("cap")),
            before: u(r.get("bar_before")),
            after: u(r.get("bar_after")),
        },
    })
}

impl GoldBarStore for PgStore {
    fn gold_bar_exchange<'a>(
        &'a self,
        character_id: i64,
        at: u64,
        f: GoldBarUpdate<'a>,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(backend)?;
            let before = load_player(&mut tx, character_id, true)
                .await?
                .ok_or_else(|| StoreError::Backend(format!("không có nhân vật {character_id}")))?;
            let username = before.character.username.clone();
            // Dòng của tài khoản là khoá: nhân vật khác của cùng tài khoản phải chờ transaction này xong.
            sqlx::query(
                "INSERT INTO gold_bar_accounts (username) VALUES ($1) ON CONFLICT (username) DO NOTHING",
            )
            .bind(&username)
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            let had: Option<String> = sqlx::query_scalar(
                "SELECT to_char(first_day, 'YYYY-MM-DD') FROM gold_bar_accounts WHERE username = $1 FOR UPDATE",
            )
            .bind(&username)
            .fetch_one(&mut *tx)
            .await
            .map_err(backend)?;
            let had = had.as_deref().and_then(Date::parse);
            let mut first_day = had;
            let mut p = before.clone();
            let done = f(&mut p, &mut first_day);
            save_player(&mut tx, character_id, &before, &p).await?;
            if first_day != had {
                sqlx::query(
                    "UPDATE gold_bar_accounts SET first_day = $2::date WHERE username = $1",
                )
                .bind(&username)
                .bind(first_day.map(date_text))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            if !done.is_empty() {
                let periods: Vec<String> = done.iter().map(|e| date_text(e.period)).collect();
                let tiers: Vec<i16> = done.iter().map(|e| e.tier.id() as i16).collect();
                let currencies: Vec<i16> = done.iter().map(|e| e.currency as i16).collect();
                let amounts: Vec<i64> = done.iter().map(|e| big(e.amount)).collect();
                let caps: Vec<i64> = done.iter().map(|e| big(e.cap)).collect();
                let befores: Vec<i64> = done.iter().map(|e| big(e.before)).collect();
                let afters: Vec<i64> = done.iter().map(|e| big(e.after)).collect();
                // WITH ORDINALITY: mã tăng theo thứ tự đổi.
                sqlx::query(
                    "INSERT INTO gold_bar_log (at, username, character_id, period_start, tier, currency, amount, cap,
                         bar_before, bar_after)
                     SELECT $1::BIGINT, $2::TEXT, $3::BIGINT, t.day::DATE, t.tier, t.cur, t.amount, t.cap, t.b, t.a
                     FROM UNNEST($4::TEXT[], $5::SMALLINT[], $6::SMALLINT[], $7::BIGINT[], $8::BIGINT[], $9::BIGINT[],
                         $10::BIGINT[]) WITH ORDINALITY AS t(day, tier, cur, amount, cap, b, a, n)
                     ORDER BY t.n",
                )
                .bind(big(at))
                .bind(&username)
                .bind(character_id)
                .bind(&periods)
                .bind(&tiers)
                .bind(&currencies)
                .bind(&amounts)
                .bind(&caps)
                .bind(&befores)
                .bind(&afters)
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            tx.commit().await.map_err(backend)
        })
    }

    fn gold_bar_first_day<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Date>, StoreError>> {
        Box::pin(async move {
            let d: Option<Option<String>> = sqlx::query_scalar(
                "SELECT to_char(first_day, 'YYYY-MM-DD') FROM gold_bar_accounts WHERE username = $1",
            )
            .bind(username)
            .fetch_optional(&self.pool)
            .await
            .map_err(backend)?;
            Ok(d.flatten().as_deref().and_then(Date::parse))
        })
    }

    fn gold_bar_log<'a>(
        &'a self,
        f: &'a GoldBarFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<GoldBarRow>, StoreError>> {
        Box::pin(async move {
            let name = f.name.as_deref().map(like_folded);
            let username = f.username.as_deref().map(like_folded);
            let (from, to) = (f.from.map(big), f.to.map(big));
            let total = sqlx::query_scalar::<_, i64>(&format!("SELECT count(*) FROM {FROM}"))
                .bind(f.character_id)
                .bind(&name)
                .bind(&username)
                .bind(from)
                .bind(to)
                .fetch_one(&self.pool)
                .await
                .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM {FROM} ORDER BY g.at DESC, g.id DESC LIMIT $6 OFFSET $7"
            ))
            .bind(f.character_id)
            .bind(&name)
            .bind(&username)
            .bind(from)
            .bind(to)
            .bind(limit.min(HISTORY_PAGE_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(HistoryPage {
                rows: rows.iter().filter_map(row).collect(),
                total: u(total),
            })
        })
    }
}
