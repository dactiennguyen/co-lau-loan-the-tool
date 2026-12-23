//! Mã giới thiệu của `PgStore` (migration 0084).

use game_core::referral::Paid;
use game_core::wallet::{self, Currency};
use sqlx::postgres::PgRow;
use sqlx::Row;

use super::{backend, big, PgStore};
use crate::history::HistoryPage;
use crate::referral::*;
use crate::{like_folded, BoxFuture, StoreError};

fn u(r: &PgRow, k: &str) -> u64 {
    r.get::<i64, _>(k).max(0) as u64
}

fn rest(r: &PgRow, k: &str) -> u8 {
    r.get::<i16, _>(k).clamp(0, 99) as u8
}

fn grant(r: &PgRow) -> ReferralGrant {
    ReferralGrant {
        tx_id: r.get("tx_id"),
        inviter: r.get("inviter_id"),
        invitee: r.get("invitee_id"),
        amount: u(r, "amount"),
        inviter_kim: u(r, "inviter_kim"),
        invitee_kim: u(r, "invitee_kim"),
        inviter_rest: rest(r, "inviter_rest"),
        invitee_rest: rest(r, "invitee_rest"),
        inviter_credited: r.get("inviter_credited"),
        invitee_credited: r.get("invitee_credited"),
        at: u(r, "created_at"),
    }
}

const GRANT: &str = "tx_id, inviter_id, invitee_id, amount, inviter_kim, invitee_kim,
     inviter_rest, invitee_rest, inviter_credited, invitee_credited, created_at";

fn person(r: &PgRow) -> ReferralPerson {
    ReferralPerson {
        id: r.get("id"),
        username: r.get("username"),
        name: r.get("name"),
        created_at: u(r, "created_at"),
    }
}

const PERSON: &str = "SELECT c.id, c.username, c.name,
         (extract(epoch FROM a.created_at) * 1000)::bigint AS created_at
     FROM characters c JOIN accounts a ON a.username = c.username";

/// Tổng thưởng của cặp `r` (bảng `referrals`).
const PAIR: &str = "LEFT JOIN LATERAL (
     SELECT count(*) AS n, coalesce(sum(amount), 0)::bigint AS amount,
         coalesce(sum(inviter_kim), 0)::bigint AS inviter_kim,
         coalesce(sum(invitee_kim), 0)::bigint AS invitee_kim
     FROM referral_grants WHERE inviter_id = r.inviter_id AND invitee_id = r.invitee_id) g ON true";

impl ReferralStore for PgStore {
    fn referral_person(
        &self,
        id: i64,
    ) -> BoxFuture<'_, Result<Option<ReferralPerson>, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!("{PERSON} WHERE c.id = $1"))
                .bind(id)
                .fetch_optional(self.pool())
                .await
                .map_err(backend)?;
            Ok(r.as_ref().map(person))
        })
    }

    fn referral_code(
        &self,
        id: i64,
        fresh: String,
    ) -> BoxFuture<'_, Result<Option<String>, StoreError>> {
        Box::pin(async move {
            const OWN: &str = "SELECT code FROM referral_codes WHERE character_id = $1";
            let own = || {
                sqlx::query_scalar::<_, String>(OWN)
                    .bind(id)
                    .fetch_optional(self.pool())
            };
            if let Some(code) = own().await.map_err(backend)? {
                return Ok(Some(code));
            }
            // Trùng khoá nào cũng bỏ qua: hai nơi cùng tạo thì cả hai đọc mã vào trước, trùng mã người khác thì đọc ra rỗng.
            sqlx::query(
                "INSERT INTO referral_codes (character_id, code)
                 SELECT id, $2 FROM characters WHERE id = $1 ON CONFLICT DO NOTHING",
            )
            .bind(id)
            .bind(&fresh)
            .execute(self.pool())
            .await
            .map_err(backend)?;
            own().await.map_err(backend)
        })
    }

    fn referral_by_code<'a>(
        &'a self,
        code: &'a str,
    ) -> BoxFuture<'a, Result<Option<ReferralPerson>, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!(
                "{PERSON} JOIN referral_codes k ON k.character_id = c.id WHERE k.code = $1"
            ))
            .bind(code)
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.as_ref().map(person))
        })
    }

    fn referral_of(&self, invitee: i64) -> BoxFuture<'_, Result<Option<ReferralLink>, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "SELECT r.inviter_id, c.name, r.created_at
                 FROM referrals r JOIN characters c ON c.id = r.inviter_id WHERE r.invitee_id = $1",
            )
            .bind(invitee)
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.map(|r| ReferralLink {
                inviter: r.get("inviter_id"),
                name: r.get("name"),
                at: u(&r, "created_at"),
            }))
        })
    }

    fn referral_add(
        &self,
        invitee: i64,
        inviter: i64,
        at: u64,
    ) -> BoxFuture<'_, Result<ReferralAdd, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            // Khoá theo thứ tự mã: hai người nhập mã của nhau cùng lúc thì chờ nhau, không khoá chéo. Bỏ `tx` là huỷ.
            let alive = sqlx::query(
                "SELECT id FROM characters WHERE id = ANY($1) ORDER BY id FOR NO KEY UPDATE",
            )
            .bind([invitee, inviter])
            .fetch_all(&mut *tx)
            .await
            .map_err(backend)?
            .len();
            if alive < 2 {
                return Ok(ReferralAdd::Missing);
            }
            let mutual =
                sqlx::query("SELECT 1 FROM referrals WHERE invitee_id = $1 AND inviter_id = $2")
                    .bind(inviter)
                    .bind(invitee)
                    .fetch_optional(&mut *tx)
                    .await
                    .map_err(backend)?;
            if mutual.is_some() {
                return Ok(ReferralAdd::Mutual);
            }
            let added = sqlx::query(
                "INSERT INTO referrals (invitee_id, inviter_id, created_at) VALUES ($1, $2, $3)
                 ON CONFLICT (invitee_id) DO NOTHING",
            )
            .bind(invitee)
            .bind(inviter)
            .bind(big(at))
            .execute(&mut *tx)
            .await
            .map_err(backend)?
            .rows_affected();
            tx.commit().await.map_err(backend)?;
            Ok(if added > 0 {
                ReferralAdd::Added
            } else {
                ReferralAdd::Already
            })
        })
    }

    fn referral_remove(&self, invitee: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let n = sqlx::query("DELETE FROM referrals WHERE invitee_id = $1")
                .bind(invitee)
                .execute(self.pool())
                .await
                .map_err(backend)?
                .rows_affected();
            Ok(n > 0)
        })
    }

    fn referral_invited(
        &self,
        inviter: i64,
        limit: usize,
    ) -> BoxFuture<'_, Result<InvitedList, StoreError>> {
        Box::pin(async move {
            let t = sqlx::query(
                "SELECT (SELECT count(*) FROM referrals WHERE inviter_id = $1) AS total,
                     (SELECT coalesce(sum(inviter_kim), 0)::bigint FROM referral_grants
                      WHERE inviter_id = $1) AS kim",
            )
            .bind(inviter)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT c.name, c.level, g.inviter_kim AS kim
                 FROM referrals r JOIN characters c ON c.id = r.invitee_id {PAIR}
                 WHERE r.inviter_id = $1 ORDER BY r.created_at DESC, r.invitee_id DESC LIMIT $2"
            ))
            .bind(inviter)
            .bind(limit as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(InvitedList {
                total: u(&t, "total"),
                kim: u(&t, "kim"),
                rows: rows
                    .iter()
                    .map(|r| Invited {
                        name: r.get("name"),
                        level: r.get::<i32, _>("level").clamp(0, u16::MAX as i32) as u16,
                        kim: u(r, "kim"),
                    })
                    .collect(),
            })
        })
    }

    fn referral_paid(&self, inviter: i64, invitee: i64) -> BoxFuture<'_, Result<Paid, StoreError>> {
        Box::pin(async move {
            // Dòng mới nhất, kèm tổng của mọi dòng.
            let r = sqlx::query(
                "SELECT inviter_rest, invitee_rest, (sum(inviter_kim) OVER ())::bigint AS kim
                 FROM referral_grants WHERE inviter_id = $1 AND invitee_id = $2
                 ORDER BY seq DESC LIMIT 1",
            )
            .bind(inviter)
            .bind(invitee)
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.map_or(Paid::default(), |r| Paid {
                kim: u(&r, "kim"),
                inviter_rest: rest(&r, "inviter_rest"),
                invitee_rest: rest(&r, "invitee_rest"),
            }))
        })
    }

    fn referral_grant<'a>(
        &'a self,
        tx_id: &'a str,
    ) -> BoxFuture<'a, Result<Option<ReferralGrant>, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!(
                "SELECT {GRANT} FROM referral_grants WHERE tx_id = $1"
            ))
            .bind(tx_id)
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.as_ref().map(grant))
        })
    }

    fn referral_grant_add(
        &self,
        g: ReferralGrant,
    ) -> BoxFuture<'_, Result<ReferralGrant, StoreError>> {
        Box::pin(async move {
            sqlx::query(&format!(
                "INSERT INTO referral_grants ({GRANT}) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11)
                 ON CONFLICT (tx_id) DO NOTHING"
            ))
            .bind(&g.tx_id)
            .bind(g.inviter)
            .bind(g.invitee)
            .bind(big(g.amount))
            .bind(big(g.inviter_kim))
            .bind(big(g.invitee_kim))
            .bind(g.inviter_rest as i16)
            .bind(g.invitee_rest as i16)
            .bind(g.inviter_credited)
            .bind(g.invitee_credited)
            .bind(big(g.at))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(self.referral_grant(&g.tx_id).await?.unwrap_or(g))
        })
    }

    fn referral_credit<'a>(
        &'a self,
        tx_id: &'a str,
        to: i64,
        kim: u64,
        mail_key: &'a str,
    ) -> BoxFuture<'a, Result<ReferralCredit, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            // Khoá nhân vật trước rồi mới tới dòng thưởng, như `donation_credit_wallet`. Bỏ `tx` là huỷ transaction.
            let mut c = super::mail::lock_purse(&mut tx, to).await?;
            let marked = sqlx::query(
                "UPDATE referral_grants SET inviter_credited = inviter_credited OR inviter_id = $2,
                     invitee_credited = invitee_credited OR invitee_id = $2
                 WHERE tx_id = $1 AND ((inviter_id = $2 AND NOT inviter_credited)
                     OR (invitee_id = $2 AND NOT invitee_credited))",
            )
            .bind(tx_id)
            .bind(to)
            .execute(&mut *tx)
            .await
            .map_err(backend)?
            .rows_affected();
            if marked == 0 {
                return Ok(ReferralCredit::Gone);
            }
            let mailed =
                sqlx::query("SELECT 1 FROM mail_keys WHERE character_id = $1 AND dedup_key = $2")
                    .bind(to)
                    .bind(mail_key)
                    .fetch_optional(&mut *tx)
                    .await
                    .map_err(backend)?;
            if mailed.is_some() {
                return Ok(ReferralCredit::Mailed);
            }
            if !wallet::fits(&c, Currency::Kim, kim) {
                return Ok(ReferralCredit::Full);
            }
            wallet::gain(&mut c, Currency::Kim, kim);
            sqlx::query("UPDATE characters SET kim = $2 WHERE id = $1")
                .bind(to)
                .bind(big(c.kim))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            tx.commit().await.map_err(backend)?;
            Ok(ReferralCredit::Done { balance: c.kim })
        })
    }

    fn referral_rows<'a>(
        &'a self,
        search: Option<&'a str>,
        id: Option<i64>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ReferralRow>, StoreError>> {
        Box::pin(async move {
            const FROM: &str = "FROM referrals r JOIN characters e ON e.id = r.invitee_id
                 JOIN characters i ON i.id = r.inviter_id
                 LEFT JOIN referral_codes k ON k.character_id = r.inviter_id";
            const WHERE: &str = "WHERE (($1::text IS NULL AND $2::bigint IS NULL)
                 OR admin_fold(e.name) LIKE $1 OR admin_fold(i.name) LIKE $1
                 OR k.code = upper($3)
                 OR e.id = $2 OR i.id = $2)";
            let like = search.map(like_folded);
            let total: i64 = sqlx::query_scalar(&format!("SELECT count(*) {FROM} {WHERE}"))
                .bind(&like)
                .bind(id)
                .bind(search)
                .fetch_one(self.pool())
                .await
                .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT r.invitee_id, e.name AS invitee_name, r.inviter_id, i.name AS inviter_name, coalesce(k.code, '') AS code,
                     r.created_at, g.n, g.amount, g.inviter_kim, g.invitee_kim
                 {FROM} {PAIR} {WHERE}
                 ORDER BY r.created_at DESC, r.invitee_id DESC LIMIT $4 OFFSET $5"
            ))
            .bind(&like)
            .bind(id)
            .bind(search)
            .bind(limit as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(HistoryPage {
                rows: rows
                    .iter()
                    .map(|r| ReferralRow {
                        invitee: r.get("invitee_id"),
                        invitee_name: r.get("invitee_name"),
                        inviter: r.get("inviter_id"),
                        inviter_name: r.get("inviter_name"),
                        code: r.get("code"),
                        at: u(r, "created_at"),
                        donations: u(r, "n"),
                        amount: u(r, "amount"),
                        inviter_kim: u(r, "inviter_kim"),
                        invitee_kim: u(r, "invitee_kim"),
                    })
                    .collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn referral_stats(&self) -> BoxFuture<'_, Result<ReferralStats, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "SELECT l.links, l.inviters, g.* FROM
                     (SELECT count(*) AS links, count(DISTINCT inviter_id) AS inviters FROM referrals) l,
                     (SELECT count(*) AS donations, coalesce(sum(amount), 0)::bigint AS amount,
                         coalesce(sum(inviter_kim), 0)::bigint AS inviter_kim,
                         coalesce(sum(invitee_kim), 0)::bigint AS invitee_kim
                      FROM referral_grants) g",
            )
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(ReferralStats {
                links: u(&r, "links"),
                inviters: u(&r, "inviters"),
                donations: u(&r, "donations"),
                amount: u(&r, "amount"),
                inviter_kim: u(&r, "inviter_kim"),
                invitee_kim: u(&r, "invitee_kim"),
            })
        })
    }

    fn referral_top(&self, limit: usize) -> BoxFuture<'_, Result<Vec<ReferralTop>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "WITH l AS (SELECT inviter_id, count(*) AS invited FROM referrals GROUP BY 1),
                     g AS (SELECT inviter_id, sum(amount)::bigint AS amount, sum(inviter_kim)::bigint AS kim
                           FROM referral_grants GROUP BY 1)
                 SELECT c.id, c.name, coalesce(l.invited, 0) AS invited, coalesce(g.amount, 0) AS amount,
                     coalesce(g.kim, 0) AS kim
                 FROM l FULL JOIN g USING (inviter_id) JOIN characters c ON c.id = inviter_id
                 ORDER BY kim DESC, invited DESC, c.id LIMIT $1",
            )
            .bind(limit as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| ReferralTop {
                    inviter: r.get("id"),
                    name: r.get("name"),
                    invited: u(r, "invited"),
                    amount: u(r, "amount"),
                    kim: u(r, "kim"),
                })
                .collect())
        })
    }
}
