//! Hòm thư của `PgStore` (migration 0013) và Thư đã gửi (migration 0021).

use sqlx::postgres::PgRow;
use sqlx::{PgConnection, Row};

use game_core::data::Catalog;
use game_core::mail::send::{self, Draft, PostDone, Posted, Sent};
use game_core::mail::*;
use game_core::model::{BagItem, Character, Term};

use super::PgStore;
use crate::postgres as pg;
use crate::{BoxFuture, MailStore, StoreError};

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn big(v: u64) -> i64 {
    v.min(i64::MAX as u64) as i64
}

const MAIL_COLUMNS: &str =
    "id, title, body, sender, created_at, expires_at, read, claimed, xu, kim";

fn mail_row(r: &PgRow) -> Mail {
    Mail {
        id: r.get::<i64, _>("id") as u64,
        title: r.get("title"),
        body: r.get("body"),
        sender: r.get("sender"),
        sent_at: r.get::<i64, _>("created_at").max(0) as u64,
        expires_at: r
            .get::<Option<i64>, _>("expires_at")
            .map(|t| t.max(0) as u64),
        read: r.get("read"),
        claimed: r.get("claimed"),
        xu: r.get::<i64, _>("xu").max(0) as u64,
        kim: r.get::<i64, _>("kim").max(0) as u64,
        items: Vec::new(),
    }
}

/// Một dòng của `mail_items` hay `sent_mail_items`.
fn item_row(r: &PgRow) -> MailItem {
    MailItem {
        item_id: r.get::<i32, _>("item_id") as u32,
        qty: r.get::<i32, _>("qty").clamp(0, u16::MAX as i32) as u16,
        durability: r.get::<i32, _>("durability").max(0) as u32,
        locked: r.get("locked"),
        plus: r.get::<i16, _>("plus") as u8,
        element: r.get::<i16, _>("element") as u8,
        quality: r.get::<i16, _>("quality") as u8,
        roll: r.get::<i64, _>("roll").max(0) as u64,
        term: Term::from_code(r.get("term")),
        gems: super::player::gems_of(r),
    }
}

async fn with_items(db_: &mut PgConnection, rows: Vec<PgRow>) -> Result<Vec<Mail>, StoreError> {
    let mut mails: Vec<Mail> = rows.iter().map(mail_row).collect();
    if mails.is_empty() {
        return Ok(mails);
    }
    let ids: Vec<i64> = mails.iter().map(|m| m.id as i64).collect();
    let items = sqlx::query(
        "SELECT mail_id, item_id, qty, durability, locked, plus, element, quality, roll, term, holes, stars, gems
         FROM mail_items WHERE mail_id = ANY($1) ORDER BY mail_id, pos",
    )
    .bind(&ids)
    .fetch_all(db_)
    .await
    .map_err(db)?;
    for r in items {
        let id = r.get::<i64, _>("mail_id") as u64;
        if let Some(m) = mails.iter_mut().find(|m| m.id == id) {
            m.items.push(item_row(&r));
        }
    }
    Ok(mails)
}

/// `Mail::spent` bằng SQL (thư `m`, `$2` là giờ hiện tại): không có quà, đã nhận, hay đã hết hạn.
const SPENT: &str = "(m.claimed
     OR (m.expires_at IS NOT NULL AND m.expires_at <= $2)
     OR (m.xu = 0 AND m.kim = 0
         AND NOT EXISTS (SELECT 1 FROM mail_items i WHERE i.mail_id = m.id)))";

/// Trong transaction đang mở; đã có thư cùng khoá thì không thêm và trả `None`.
pub(crate) async fn insert_mail(
    db_: &mut PgConnection,
    to: i64,
    mail: NewMail,
    now: u64,
) -> Result<Option<Mail>, StoreError> {
    let mail = mail.clamped();
    // Khoá đã dùng (kể cả thư đã xoá, bảng mail_keys) thì không thêm.
    if let Some(key) = &mail.key {
        let fresh = sqlx::query(
            "INSERT INTO mail_keys (character_id, dedup_key, at) VALUES ($1, $2, $3) ON CONFLICT DO NOTHING",
        )
        .bind(to)
        .bind(key)
        .bind(big(now))
        .execute(&mut *db_)
        .await
        .map_err(db)?;
        if fresh.rows_affected() == 0 {
            return Ok(None);
        }
    }
    let id = sqlx::query_scalar::<_, i64>(
        "INSERT INTO mails (character_id, title, body, sender, created_at, expires_at, xu, kim, dedup_key)
         VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
         ON CONFLICT (character_id, dedup_key) WHERE dedup_key IS NOT NULL DO NOTHING
         RETURNING id",
    )
    .bind(to)
    .bind(&mail.title)
    .bind(&mail.body)
    .bind(&mail.sender)
    .bind(big(now))
    .bind(mail.expires_at.map(big))
    .bind(big(mail.xu))
    .bind(big(mail.kim))
    .bind(&mail.key)
    .fetch_optional(&mut *db_)
    .await
    .map_err(db)?;
    let Some(id) = id else {
        return Ok(None);
    };
    for (pos, it) in mail.items.iter().enumerate() {
        sqlx::query(
            "INSERT INTO mail_items (mail_id, pos, item_id, qty, durability, locked, plus, element, quality, roll,
                 term, holes, stars, gems)
             VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14)",
        )
        .bind(id)
        .bind(pos as i16)
        .bind(it.item_id.min(i32::MAX as u32) as i32)
        .bind(it.qty as i32)
        .bind(it.durability.min(i32::MAX as u32) as i32)
        .bind(it.locked)
        .bind(it.plus as i16)
        .bind(it.element as i16)
        .bind(it.quality as i16)
        .bind(it.roll as i64)
        .bind(it.term.code())
        .bind(it.gems.holes as i16)
        .bind(it.gems.stars as i16)
        .bind(it.gems.sockets_i64())
        .execute(&mut *db_)
        .await
        .map_err(db)?;
    }
    Ok(Some(mail.into_mail(id as u64, now)))
}

/// `FOR NO KEY UPDATE`: chặn `update_player` nhưng không chặn khoá ngoại (`KEY SHARE`) của thư mới, nên mua và thu hồi cùng món không thành khoá vòng.
pub(crate) async fn lock_purse(
    db_: &mut PgConnection,
    character_id: i64,
) -> Result<Character, StoreError> {
    let r = sqlx::query(
        "SELECT name, xu, kim, bag_extra FROM characters WHERE id = $1 FOR NO KEY UPDATE",
    )
    .bind(character_id)
    .fetch_one(db_)
    .await
    .map_err(db)?;
    Ok(Character {
        id: character_id,
        name: r.get("name"),
        xu: r.get::<i64, _>("xu").max(0) as u64,
        kim: r.get::<i64, _>("kim").max(0) as u64,
        bag_extra: r.get::<i16, _>("bag_extra").clamp(0, u8::MAX as i16) as u8,
        ..Default::default()
    })
}

pub(crate) async fn save_purse(
    db_: &mut PgConnection,
    c: &Character,
    before: &[BagItem],
    bag: &[BagItem],
) -> Result<(), StoreError> {
    sqlx::query("UPDATE characters SET xu = $2, kim = $3 WHERE id = $1")
        .bind(c.id)
        .bind(big(c.xu))
        .bind(big(c.kim))
        .execute(&mut *db_)
        .await
        .map_err(db)?;
    pg::save_bag(db_, c.id, before, bag).await
}

async fn insert_sent(
    db_: &mut PgConnection,
    from: i64,
    to: i64,
    s: &Sent,
) -> Result<(), StoreError> {
    sqlx::query(
        "INSERT INTO sent_mails (mail_id, sender_id, recipient_id, recipient_name, title, body, created_at)
         VALUES ($1, $2, $3, $4, $5, $6, $7)",
    )
    .bind(big(s.id))
    .bind(from)
    .bind(to)
    .bind(&s.to)
    .bind(&s.title)
    .bind(&s.body)
    .bind(big(s.sent_at))
    .execute(&mut *db_)
    .await
    .map_err(db)?;
    for (pos, it) in s.items.iter().enumerate() {
        sqlx::query(
            "INSERT INTO sent_mail_items (mail_id, pos, item_id, qty, durability, locked, plus, element, quality, roll,
                 term, holes, stars, gems)
             VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14)",
        )
        .bind(big(s.id))
        .bind(pos as i16)
        .bind(it.item_id.min(i32::MAX as u32) as i32)
        .bind(it.qty as i32)
        .bind(it.durability.min(i32::MAX as u32) as i32)
        .bind(it.locked)
        .bind(it.plus as i16)
        .bind(it.element as i16)
        .bind(it.quality as i16)
        .bind(it.roll as i64)
        .bind(it.term.code())
        .bind(it.gems.holes as i16)
        .bind(it.gems.stars as i16)
        .bind(it.gems.sockets_i64())
        .execute(&mut *db_)
        .await
        .map_err(db)?;
    }
    Ok(())
}

impl MailStore for PgStore {
    fn send_mail(
        &self,
        to: i64,
        mail: NewMail,
        now: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            let sent = insert_mail(&mut tx, to, mail, now).await?;
            tx.commit().await.map_err(db)?;
            Ok(sent)
        })
    }

    fn mails(
        &self,
        character_id: i64,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Mail>, StoreError>> {
        Box::pin(async move {
            let mut c = self.pool().acquire().await.map_err(db)?;
            let rows = sqlx::query(&format!(
                "SELECT {MAIL_COLUMNS} FROM mails WHERE character_id = $1 ORDER BY id DESC LIMIT $2"
            ))
            .bind(character_id)
            .bind(limit as i64)
            .fetch_all(&mut *c)
            .await
            .map_err(db)?;
            with_items(&mut c, rows).await
        })
    }

    fn mail_by_key<'a>(
        &'a self,
        character_id: i64,
        key: &'a str,
    ) -> BoxFuture<'a, Result<Option<Mail>, StoreError>> {
        Box::pin(async move {
            let mut c = self.pool().acquire().await.map_err(db)?;
            let rows = sqlx::query(&format!(
                "SELECT {MAIL_COLUMNS} FROM mails WHERE character_id = $1 AND dedup_key = $2"
            ))
            .bind(character_id)
            .bind(key)
            .fetch_all(&mut *c)
            .await
            .map_err(db)?;
            Ok(with_items(&mut c, rows).await?.pop())
        })
    }

    fn open_mail(
        &self,
        character_id: i64,
        mail_id: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>> {
        Box::pin(async move {
            let mut c = self.pool().acquire().await.map_err(db)?;
            let rows = sqlx::query(&format!(
                "UPDATE mails SET read = true WHERE character_id = $1 AND id = $2 RETURNING {MAIL_COLUMNS}"
            ))
            .bind(character_id)
            .bind(big(mail_id))
            .fetch_all(&mut *c)
            .await
            .map_err(db)?;
            Ok(with_items(&mut c, rows).await?.pop())
        })
    }

    fn has_unread(&self, character_id: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            sqlx::query_scalar::<_, bool>(
                "SELECT EXISTS (SELECT 1 FROM mails WHERE character_id = $1 AND NOT read)",
            )
            .bind(character_id)
            .fetch_one(self.pool())
            .await
            .map_err(db)
        })
    }

    fn claim_mail<'a>(
        &'a self,
        cat: &'a Catalog,
        character_id: i64,
        pick: Pick,
        now: u64,
    ) -> BoxFuture<'a, Result<Claim, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            // Khoá nhân vật trước rồi mới tới thư, như mọi đường khác có cả hai.
            let mut c = lock_purse(&mut tx, character_id).await?;
            let mut bag = pg::bag_rows(&mut tx, character_id).await?;
            let filter = match pick {
                Pick::One(_) => "id = $2",
                Pick::All => "NOT claimed",
            };
            let sql = format!(
                "SELECT {MAIL_COLUMNS} FROM mails WHERE character_id = $1 AND {filter}
                 ORDER BY id DESC FOR UPDATE"
            );
            let mut q = sqlx::query(&sql).bind(character_id);
            if let Pick::One(id) = pick {
                q = q.bind(big(id));
            }
            let rows = q.fetch_all(&mut *tx).await.map_err(db)?;
            let mut mails = with_items(&mut tx, rows).await?;
            let done = claim(cat, &mut c, &mut bag, &mut mails, pick, now);
            if done.claimed.is_empty() {
                return Ok(done);
            }
            save_purse(&mut tx, &c, &done.bag_before, &done.bag).await?;
            let ids: Vec<i64> = done.claimed.iter().map(|&i| big(i)).collect();
            sqlx::query("UPDATE mails SET claimed = true, read = true WHERE id = ANY($1)")
                .bind(&ids)
                .execute(&mut *tx)
                .await
                .map_err(db)?;
            // Thư đã gửi của người gửi: sau dòng thư (cùng thứ tự với xoá thư), không đường nào khoá ngược lại.
            sqlx::query("UPDATE sent_mails SET claimed = true WHERE mail_id = ANY($1)")
                .bind(&ids)
                .execute(&mut *tx)
                .await
                .map_err(db)?;
            tx.commit().await.map_err(db)?;
            Ok(done)
        })
    }

    fn delete_mail(
        &self,
        character_id: i64,
        mail_id: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<Delete, StoreError>> {
        Box::pin(async move {
            // Chỉ xoá thư không còn gì để nhận (`Mail::spent`, cùng điều kiện với `delete_spent_mails`).
            let r = sqlx::query(&format!(
                "DELETE FROM mails m WHERE m.character_id = $1 AND m.id = $3 AND {SPENT}"
            ))
            .bind(character_id)
            .bind(big(now))
            .bind(big(mail_id))
            .execute(self.pool())
            .await
            .map_err(db)?;
            if r.rows_affected() > 0 {
                return Ok(Delete::Deleted);
            }
            let left = sqlx::query("SELECT 1 FROM mails WHERE character_id = $1 AND id = $2")
                .bind(character_id)
                .bind(big(mail_id))
                .fetch_optional(self.pool())
                .await
                .map_err(db)?;
            Ok(if left.is_some() {
                Delete::HasGift
            } else {
                Delete::NotFound
            })
        })
    }

    fn delete_spent_mails(
        &self,
        character_id: i64,
        now: u64,
    ) -> BoxFuture<'_, Result<u32, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(&format!(
                "DELETE FROM mails m WHERE m.character_id = $1 AND {SPENT}"
            ))
            .bind(character_id)
            .bind(big(now))
            .execute(self.pool())
            .await
            .map_err(db)?;
            Ok(r.rows_affected().min(u32::MAX as u64) as u32)
        })
    }

    fn send_player_mail<'a>(
        &'a self,
        cat: &'a Catalog,
        from: i64,
        draft: Draft,
        now: u64,
    ) -> BoxFuture<'a, Result<PostDone, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            // Không khoá dòng người nhận: thêm thư chỉ lấy `KEY SHARE` (khoá ngoại), nên hai người gửi cho nhau
            // cùng lúc (mỗi người giữ `FOR NO KEY UPDATE` dòng mình) không thành khoá vòng.
            let found =
                sqlx::query("SELECT id, name FROM characters WHERE lower(name) = lower($1)")
                    .bind(&draft.to)
                    .fetch_optional(&mut *tx)
                    .await
                    .map_err(db)?;
            let Some(r) = found else {
                let name = draft.to.clone();
                return Ok(Err(MailError::NoSuchCharacter { name }.into()));
            };
            let (to, to_name): (i64, String) = (r.get("id"), r.get("name"));
            if to == from {
                return Ok(Err(MailError::SendToSelf.into()));
            }
            let mut c = lock_purse(&mut tx, from).await?;
            let bag_before = pg::bag_rows(&mut tx, from).await?;
            let recent: i64 = sqlx::query_scalar(
                "SELECT count(*) FROM sent_mails WHERE sender_id = $1 AND created_at > $2",
            )
            .bind(from)
            .bind(big(now.saturating_sub(send::DAY_MS)))
            .fetch_one(&mut *tx)
            .await
            .map_err(db)?;
            let mut bag = bag_before.clone();
            let items = match send::take(cat, &mut c, &mut bag, &draft, recent.max(0) as usize) {
                Ok(items) => items,
                Err(e) => return Ok(Err(e)),
            };
            let letter = send::letter(&c.name, &draft, items);
            let Some(mail) = insert_mail(&mut tx, to, letter, now).await? else {
                return Err(StoreError::Backend("thư người chơi trùng khoá".into()));
            };
            insert_sent(&mut tx, from, to, &Sent::of(&to_name, &mail)).await?;
            save_purse(&mut tx, &c, &bag_before, &bag).await?;
            tx.commit().await.map_err(db)?;
            Ok(Ok(Posted {
                to,
                to_name,
                mail,
                bag_before,
                bag,
            }))
        })
    }

    fn sent_mails(&self, from: i64, limit: usize) -> BoxFuture<'_, Result<Vec<Sent>, StoreError>> {
        Box::pin(async move {
            let mut c = self.pool().acquire().await.map_err(db)?;
            let rows = sqlx::query(
                "SELECT mail_id, recipient_name, title, body, created_at, claimed FROM sent_mails
                 WHERE sender_id = $1 ORDER BY created_at DESC, mail_id DESC LIMIT $2",
            )
            .bind(from)
            .bind(limit as i64)
            .fetch_all(&mut *c)
            .await
            .map_err(db)?;
            let mut list: Vec<Sent> = rows
                .iter()
                .map(|r| Sent {
                    id: r.get::<i64, _>("mail_id") as u64,
                    to: r.get("recipient_name"),
                    title: r.get("title"),
                    body: r.get("body"),
                    sent_at: r.get::<i64, _>("created_at").max(0) as u64,
                    claimed: r.get("claimed"),
                    items: Vec::new(),
                })
                .collect();
            if list.is_empty() {
                return Ok(list);
            }
            let ids: Vec<i64> = list.iter().map(|s| s.id as i64).collect();
            let items = sqlx::query(
                "SELECT mail_id, item_id, qty, durability, locked, plus, element, quality, roll, term, holes,
                     stars, gems
                 FROM sent_mail_items WHERE mail_id = ANY($1) ORDER BY mail_id, pos",
            )
            .bind(&ids)
            .fetch_all(&mut *c)
            .await
            .map_err(db)?;
            for r in items {
                let id = r.get::<i64, _>("mail_id") as u64;
                if let Some(s) = list.iter_mut().find(|s| s.id == id) {
                    s.items.push(item_row(&r));
                }
            }
            Ok(list)
        })
    }
}
