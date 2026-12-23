//! Giao dịch ủng hộ trên PostgreSQL (bảng `donations`, migration 0055; `promo` và bảng `donate_milestones`, migration
//! 0068).

use sqlx::postgres::PgRow;
use sqlx::{PgConnection, Row};

use game_core::donate::{Donation, DonationStatus};
use game_core::wallet::{self, Currency};

use super::{backend, big, PgStore};
use crate::donate::*;
use crate::history::HistoryPage;
use crate::{BoxFuture, StoreError};

const COLUMNS: &str =
    "id, tx_id, description, amount, incoming, status, username, character_id, kim, \
     bonus_percent, promo, note, actor, created_at, updated_at";

/// Ngày Việt Nam của cột `created_at` (ms), như `vn_day_of`.
const VN_DAY: &str = "((created_at + 25200000) / 86400000)";

fn row(r: &PgRow) -> Option<Donation> {
    let status: String = r.try_get("status").ok()?;
    Some(Donation {
        id: r.try_get::<i64, _>("id").ok()? as u64,
        tx_id: r.try_get("tx_id").ok()?,
        description: r.try_get("description").ok()?,
        amount: r.try_get::<i64, _>("amount").ok()?.max(0) as u64,
        incoming: r.try_get("incoming").ok()?,
        status: DonationStatus::from_code(&status)?,
        username: r.try_get("username").ok()?,
        character_id: r.try_get("character_id").ok()?,
        kim: r.try_get::<i64, _>("kim").ok()?.max(0) as u64,
        bonus_percent: r.try_get::<i32, _>("bonus_percent").ok()?.max(0) as u32,
        promo: r.try_get("promo").ok()?,
        note: r.try_get("note").ok()?,
        actor: r.try_get("actor").ok()?,
        created_at: r.try_get::<i64, _>("created_at").ok()?.max(0) as u64,
        updated_at: r.try_get::<i64, _>("updated_at").ok()?.max(0) as u64,
    })
}

fn totals(r: &PgRow) -> DonationTotals {
    let n = |k: &str| r.try_get::<i64, _>(k).unwrap_or(0).max(0) as u64;
    DonationTotals {
        count: n("n"),
        amount: n("amount"),
        kim: n("kim"),
    }
}

/// `%chuỗi%` cho `ILIKE`, thoát `%`, `_`, `\`.
fn like(q: &str) -> String {
    let mut s = String::from("%");
    for c in q.chars() {
        if matches!(c, '%' | '_' | '\\') {
            s.push('\\');
        }
        s.push(c);
    }
    s.push('%');
    s
}

/// Đổi dòng `id` khi trạng thái đang là một trong `from` (`DonateStore::donation_move`).
async fn move_row(
    db_: &mut PgConnection,
    id: u64,
    from: &[DonationStatus],
    set: &DonationSet,
) -> Result<Option<Donation>, StoreError> {
    let from: Vec<&str> = from.iter().map(|s| s.code()).collect();
    let r = sqlx::query(&format!(
        "UPDATE donations SET status = $3, username = coalesce($4, username),
             character_id = coalesce($5, character_id), kim = coalesce($6, kim),
             note = coalesce($7, note), actor = coalesce($8, actor), updated_at = $9,
             bonus_percent = CASE WHEN $10 THEN $11 ELSE bonus_percent END,
             promo = CASE WHEN $10 THEN $12 ELSE promo END
         WHERE id = $1 AND status = ANY($2)
         RETURNING {COLUMNS}"
    ))
    .bind(big(id))
    .bind(&from)
    .bind(set.status.code())
    .bind(&set.username)
    .bind(set.character_id)
    .bind(set.kim.map(big))
    .bind(&set.note)
    .bind(&set.actor)
    .bind(big(set.now))
    .bind(set.bonus.is_some())
    .bind(
        set.bonus
            .as_ref()
            .map_or(0, |b| b.0.min(i32::MAX as u32) as i32),
    )
    .bind(set.bonus.as_ref().and_then(|b| b.1.clone()))
    .fetch_optional(db_)
    .await
    .map_err(backend)?;
    Ok(r.as_ref().and_then(row))
}

impl DonateStore for PgStore {
    fn donation_insert(
        &self,
        n: NewDonation,
    ) -> BoxFuture<'_, Result<(Donation, bool), StoreError>> {
        Box::pin(async move {
            let inserted = sqlx::query(&format!(
                "INSERT INTO donations (tx_id, description, amount, incoming, status, username, character_id, kim,
                     bonus_percent, note, created_at, updated_at, promo)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $11, $12)
                 ON CONFLICT (tx_id) DO NOTHING
                 RETURNING {COLUMNS}"
            ))
            .bind(&n.tx_id)
            .bind(&n.description)
            .bind(big(n.amount))
            .bind(n.incoming)
            .bind(n.status.code())
            .bind(&n.username)
            .bind(n.character_id)
            .bind(big(n.kim))
            .bind(n.bonus_percent.min(i32::MAX as u32) as i32)
            .bind(&n.note)
            .bind(big(n.at))
            .bind(&n.promo)
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            if let Some(d) = inserted.as_ref().and_then(row) {
                return Ok((d, true));
            }
            let old = sqlx::query(&format!("SELECT {COLUMNS} FROM donations WHERE tx_id = $1"))
                .bind(&n.tx_id)
                .fetch_one(self.pool())
                .await
                .map_err(backend)?;
            row(&old)
                .map(|d| (d, false))
                .ok_or_else(|| StoreError::Backend("donations: dòng đọc không được".into()))
        })
    }

    fn donation(&self, id: u64) -> BoxFuture<'_, Result<Option<Donation>, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!("SELECT {COLUMNS} FROM donations WHERE id = $1"))
                .bind(big(id))
                .fetch_optional(self.pool())
                .await
                .map_err(backend)?;
            Ok(r.as_ref().and_then(row))
        })
    }

    fn donation_move<'a>(
        &'a self,
        id: u64,
        from: &'a [DonationStatus],
        set: DonationSet,
    ) -> BoxFuture<'a, Result<Option<Donation>, StoreError>> {
        Box::pin(async move {
            let mut c = self.pool().acquire().await.map_err(backend)?;
            move_row(&mut c, id, from, &set).await
        })
    }

    fn donation_credit_wallet<'a>(
        &'a self,
        id: u64,
        from: &'a [DonationStatus],
        to: i64,
        kim: u64,
        mail_key: &'a str,
        set: DonationSet,
    ) -> BoxFuture<'a, Result<WalletCredit, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            // Khoá nhân vật trước rồi mới tới dòng giao dịch, như nhận thư (nhân vật trước thư).
            let mut c = super::mail::lock_purse(&mut tx, to).await?;
            let codes: Vec<&str> = from.iter().map(|s| s.code()).collect();
            let open = sqlx::query(
                "SELECT 1 FROM donations WHERE id = $1 AND status = ANY($2) FOR UPDATE",
            )
            .bind(big(id))
            .bind(&codes)
            .fetch_optional(&mut *tx)
            .await
            .map_err(backend)?;
            // Bỏ `tx` là huỷ transaction.
            if open.is_none() {
                return Ok(WalletCredit::Gone);
            }
            // Thư thêm khoá vào `mail_keys` khi gửi (migration 0023): đọc sau khi khoá dòng giao dịch, mọi lần gửi thư cảm
            // ơn cũng đi dưới `donate::gate()`.
            let mailed =
                sqlx::query("SELECT 1 FROM mail_keys WHERE character_id = $1 AND dedup_key = $2")
                    .bind(to)
                    .bind(mail_key)
                    .fetch_optional(&mut *tx)
                    .await
                    .map_err(backend)?;
            if mailed.is_some() {
                return Ok(WalletCredit::Mailed);
            }
            if !wallet::fits(&c, Currency::Kim, kim) {
                return Ok(WalletCredit::Full);
            }
            wallet::gain(&mut c, Currency::Kim, kim);
            sqlx::query("UPDATE characters SET kim = $2 WHERE id = $1")
                .bind(to)
                .bind(big(c.kim))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            let Some(row) = move_row(&mut tx, id, from, &set).await? else {
                return Ok(WalletCredit::Gone);
            };
            tx.commit().await.map_err(backend)?;
            Ok(WalletCredit::Done {
                row: Box::new(row),
                balance: c.kim,
            })
        })
    }

    fn donations<'a>(
        &'a self,
        f: &'a DonationFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<Donation>, StoreError>> {
        Box::pin(async move {
            const WHERE: &str = "WHERE ($1::text IS NULL OR status = $1)
                 AND ($2::text[] IS NULL OR status = ANY($2))
                 AND ($3::text IS NULL OR tx_id ILIKE $3 OR description ILIKE $3 OR username ILIKE $3)
                 AND ($4::bigint IS NULL OR created_at >= $4) AND ($5::bigint IS NULL OR created_at < $5)
                 AND ($6::boolean IS NULL OR incoming = $6)
                 AND ($7::boolean IS NULL OR (status = $8 AND (actor IS NOT NULL) = $7))";
            let status = f.status.map(|s| s.code());
            let pending = f.pending.then(DonationStatus::pending_codes);
            let search = f
                .search
                .as_deref()
                .map(str::trim)
                .filter(|q| !q.is_empty())
                .map(like);
            let from = f.from.map(big);
            let to = f.to.map(big);
            let total =
                sqlx::query_scalar::<_, i64>(&format!("SELECT count(*) FROM donations {WHERE}"))
                    .bind(status)
                    .bind(&pending)
                    .bind(&search)
                    .bind(from)
                    .bind(to)
                    .bind(f.incoming)
                    .bind(f.manual)
                    .bind(DonationStatus::Credited.code())
                    .fetch_one(self.pool())
                    .await
                    .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM donations {WHERE}
                 ORDER BY created_at DESC, id DESC LIMIT $9 OFFSET $10"
            ))
            .bind(status)
            .bind(&pending)
            .bind(&search)
            .bind(from)
            .bind(to)
            .bind(f.incoming)
            .bind(f.manual)
            .bind(DonationStatus::Credited.code())
            .bind(limit as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(HistoryPage {
                rows: rows.iter().filter_map(row).collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn donations_of<'a>(
        &'a self,
        username: &'a str,
        limit: usize,
    ) -> BoxFuture<'a, Result<Vec<Donation>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM donations WHERE username = $1 AND incoming
                 ORDER BY created_at DESC, id DESC LIMIT $2"
            ))
            .bind(username)
            .bind(limit as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows.iter().filter_map(row).collect())
        })
    }

    fn donation_days(
        &self,
        from: u64,
        to: u64,
    ) -> BoxFuture<'_, Result<Vec<DonationDay>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(&format!(
                "SELECT {VN_DAY} AS day, count(*) AS n, coalesce(sum(amount), 0)::bigint AS amount,
                     coalesce(sum(kim), 0)::bigint AS kim
                 FROM donations WHERE status = $1 AND created_at >= $2 AND created_at < $3
                 GROUP BY 1 ORDER BY 1"
            ))
            .bind(DonationStatus::Credited.code())
            .bind(big(from))
            .bind(big(to))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| DonationDay {
                    day: r.try_get::<i64, _>("day").unwrap_or(0),
                    totals: totals(r),
                })
                .collect())
        })
    }

    fn donation_top(
        &self,
        from: u64,
        to: u64,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Donor>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT d.username, coalesce(max(c.name), '') AS name, count(*) AS n,
                     coalesce(sum(d.amount), 0)::bigint AS amount, coalesce(sum(d.kim), 0)::bigint AS kim
                 FROM donations d LEFT JOIN characters c ON c.username = d.username
                 WHERE d.status = $1 AND d.username IS NOT NULL AND d.created_at >= $2 AND d.created_at < $3
                 GROUP BY d.username ORDER BY amount DESC, d.username LIMIT $4",
            )
            .bind(DonationStatus::Credited.code())
            .bind(big(from))
            .bind(big(to))
            .bind(limit as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| Donor {
                    username: r.try_get("username").unwrap_or_default(),
                    name: r.try_get("name").unwrap_or_default(),
                    totals: totals(r),
                })
                .collect())
        })
    }

    fn donation_pending(&self) -> BoxFuture<'_, Result<DonationTotals, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "SELECT count(*) AS n, coalesce(sum(amount), 0)::bigint AS amount,
                     coalesce(sum(kim), 0)::bigint AS kim
                 FROM donations WHERE status = ANY($1)",
            )
            .bind(DonationStatus::pending_codes())
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(totals(&r))
        })
    }

    fn donation_last(&self) -> BoxFuture<'_, Result<Option<u64>, StoreError>> {
        Box::pin(async move {
            let v = sqlx::query_scalar::<_, Option<i64>>("SELECT max(created_at) FROM donations")
                .fetch_one(self.pool())
                .await
                .map_err(backend)?;
            Ok(v.map(|v| v.max(0) as u64))
        })
    }

    fn donate_webhook_key(&self) -> BoxFuture<'_, Result<Option<WebhookKeyRow>, StoreError>> {
        Box::pin(async move {
            let Some(r) = sqlx::query(
                "SELECT hash, hint, updated_at, updated_by FROM donate_webhook_key WHERE id = 1",
            )
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?
            else {
                return Ok(None);
            };
            let hash: Vec<u8> = r.try_get("hash").map_err(backend)?;
            let Ok(hash) = <[u8; 32]>::try_from(hash.as_slice()) else {
                return Err(StoreError::Backend(
                    "donate_webhook_key.hash không đủ 32 byte".into(),
                ));
            };
            Ok(Some(WebhookKeyRow {
                hash,
                hint: r.try_get("hint").map_err(backend)?,
                updated_at: r.try_get::<i64, _>("updated_at").map_err(backend)?.max(0) as u64,
                updated_by: r.try_get("updated_by").map_err(backend)?,
            }))
        })
    }

    fn donate_webhook_key_set(
        &self,
        key: Option<WebhookKeyRow>,
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            match key {
                None => {
                    sqlx::query("DELETE FROM donate_webhook_key")
                        .execute(self.pool())
                        .await
                        .map_err(backend)?;
                }
                Some(k) => {
                    sqlx::query(
                        "INSERT INTO donate_webhook_key (id, hash, hint, updated_at, updated_by)
                         VALUES (1, $1, $2, $3, $4)
                         ON CONFLICT (id) DO UPDATE SET hash = EXCLUDED.hash, hint = EXCLUDED.hint,
                             updated_at = EXCLUDED.updated_at, updated_by = EXCLUDED.updated_by",
                    )
                    .bind(k.hash.as_slice())
                    .bind(&k.hint)
                    .bind(big(k.updated_at))
                    .bind(&k.updated_by)
                    .execute(self.pool())
                    .await
                    .map_err(backend)?;
                }
            }
            Ok(())
        })
    }

    fn donation_sum<'a>(
        &'a self,
        username: &'a str,
        from: u64,
        to: u64,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "SELECT coalesce(sum(amount), 0)::bigint AS amount FROM donations
                 WHERE username = $1 AND incoming AND status = $2 AND created_at >= $3 AND created_at < $4",
            )
            .bind(username)
            .bind(DonationStatus::Credited.code())
            .bind(big(from))
            .bind(big(to))
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.try_get::<i64, _>("amount").unwrap_or(0).max(0) as u64)
        })
    }

    fn donation_had<'a>(
        &'a self,
        username: &'a str,
        from: u64,
        to: u64,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let codes: Vec<&str> = GIFTED.iter().map(|s| s.code()).collect();
            let r = sqlx::query(
                "SELECT EXISTS (SELECT 1 FROM donations WHERE username = $1 AND incoming AND status = ANY($2)
                     AND created_at >= $3 AND created_at < $4) AS had",
            )
            .bind(username)
            .bind(&codes)
            .bind(big(from))
            .bind(big(to))
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.try_get::<bool, _>("had").unwrap_or(false))
        })
    }

    fn donate_milestone_add(&self, m: MilestoneGrant) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let items = serde_json::to_string(&m.items).unwrap_or_else(|_| "[]".into());
            let r = sqlx::query(
                "INSERT INTO donate_milestones (username, character_id, period, amount, kim, items, tx_id, created_at)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8)
                 ON CONFLICT (username, period, amount) DO NOTHING",
            )
            .bind(&m.username)
            .bind(m.character_id)
            .bind(&m.window)
            .bind(big(m.amount))
            .bind(big(m.kim))
            .bind(items)
            .bind(&m.tx_id)
            .bind(big(m.at))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn donate_milestones(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage<MilestoneGrant>, StoreError>> {
        Box::pin(async move {
            let total = sqlx::query("SELECT count(*) AS n FROM donate_milestones")
                .fetch_one(self.pool())
                .await
                .map_err(backend)?
                .try_get::<i64, _>("n")
                .unwrap_or(0)
                .max(0) as u64;
            let rows = sqlx::query(
                "SELECT id, username, character_id, period, amount, kim, items, tx_id, created_at
                 FROM donate_milestones ORDER BY created_at DESC, id DESC LIMIT $1 OFFSET $2",
            )
            .bind(limit.min(i64::MAX as usize) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let n = |r: &PgRow, k: &str| r.try_get::<i64, _>(k).unwrap_or(0).max(0) as u64;
            Ok(HistoryPage {
                rows: rows
                    .iter()
                    .map(|r| MilestoneGrant {
                        id: n(r, "id"),
                        username: r.try_get("username").unwrap_or_default(),
                        character_id: r.try_get("character_id").unwrap_or(0),
                        window: r.try_get("period").unwrap_or_default(),
                        amount: n(r, "amount"),
                        kim: n(r, "kim"),
                        items: r
                            .try_get::<String, _>("items")
                            .ok()
                            .and_then(|s| serde_json::from_str(&s).ok())
                            .unwrap_or_default(),
                        tx_id: r.try_get("tx_id").unwrap_or_default(),
                        at: n(r, "created_at"),
                    })
                    .collect(),
                total,
            })
        })
    }

    fn donation_accounts<'a>(
        &'a self,
        folded: &'a str,
    ) -> BoxFuture<'a, Result<Vec<AccountMatch>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT a.username, c.id FROM accounts a LEFT JOIN characters c ON c.username = a.username
                 WHERE replace(a.username, '_', '') = $1 ORDER BY a.username",
            )
            .bind(folded)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .filter_map(|r| {
                    Some((
                        r.try_get::<String, _>("username").ok()?,
                        r.try_get::<Option<i64>, _>("id").ok()?,
                    ))
                })
                .collect())
        })
    }
}
