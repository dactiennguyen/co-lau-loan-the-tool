//! Chợ trời của `PgStore` (migration 0014).

use sqlx::postgres::PgRow;
use sqlx::{PgConnection, Row};

use game_core::action::Translate;
use game_core::data::Catalog;
use game_core::mail::{Mail, MailItem};
use game_core::market::*;
use game_core::model::Term;
use game_core::wallet::Currency;

use super::mail;
use super::PgStore;
use crate::postgres as pg;
use crate::{BoxFuture, MarketStore, StoreError};

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn big(v: u64) -> i64 {
    v.min(i64::MAX as u64) as i64
}

pub(crate) const LISTING_COLUMNS: &str =
    "id, seller_id, seller_name, category, item_id, qty, durability, plus, element, \
     quality, roll, term, price, currency, listed_at, expires_at, holes, stars, gems";

pub(crate) fn listing_row(r: &PgRow) -> Listing {
    Listing {
        id: r.get::<i64, _>("id") as u64,
        seller_id: r.get("seller_id"),
        seller: r.get("seller_name"),
        category: r.get::<i16, _>("category") as u8,
        item: MailItem {
            item_id: r.get::<i32, _>("item_id") as u32,
            qty: r.get::<i32, _>("qty").clamp(0, u16::MAX as i32) as u16,
            durability: r.get::<i32, _>("durability").max(0) as u32,
            locked: false,
            plus: r.get::<i16, _>("plus") as u8,
            element: r.get::<i16, _>("element") as u8,
            quality: r.get::<i16, _>("quality") as u8,
            roll: r.get::<i64, _>("roll").max(0) as u64,
            term: Term::from_code(r.get("term")),
            gems: super::player::gems_of(r),
        },
        price: r.get::<i64, _>("price").max(0) as u64,
        // Cột chỉ nhận 0, 2 (migration 0069); số lạ coi như Xu.
        currency: Currency::from_u8(r.get::<i16, _>("currency").clamp(0, 2) as u8)
            .unwrap_or_default(),
        listed_at: r.get::<i64, _>("listed_at").max(0) as u64,
        expires_at: r.get::<i64, _>("expires_at").max(0) as u64,
    }
}

/// `FOR UPDATE`: người mua khác đang giữ khoá thì chờ; họ mua xong thì dòng không còn `status = 0`.
async fn lock_listing(db_: &mut PgConnection, id: u64) -> Result<Option<Listing>, StoreError> {
    let row = sqlx::query(&format!(
        "SELECT {LISTING_COLUMNS} FROM market_listings WHERE id = $1 AND status = 0 FOR UPDATE"
    ))
    .bind(big(id))
    .fetch_optional(db_)
    .await
    .map_err(db)?;
    Ok(row.as_ref().map(listing_row))
}

pub(crate) async fn close(
    db_: &mut PgConnection,
    id: u64,
    status: i16,
    buyer: Option<i64>,
    now: u64,
) -> Result<(), StoreError> {
    sqlx::query(
        "UPDATE market_listings SET status = $2, buyer_id = $3, closed_at = $4 WHERE id = $1",
    )
    .bind(big(id))
    .bind(status)
    .bind(buyer)
    .bind(big(now))
    .execute(db_)
    .await
    .map_err(db)?;
    Ok(())
}

impl MarketStore for PgStore {
    fn market_counts(&self, now: u64) -> BoxFuture<'_, Result<[u32; 9], StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT category, count(*) AS n FROM market_listings
                 WHERE status = 0 AND expires_at > $1 GROUP BY category",
            )
            .bind(big(now))
            .fetch_all(self.pool())
            .await
            .map_err(db)?;
            let mut n = [0u32; 9];
            for r in rows {
                let c = (r.get::<i16, _>("category").clamp(0, 8)) as usize;
                n[c] = r.get::<i64, _>("n").clamp(0, u32::MAX as i64) as u32;
            }
            Ok(n)
        })
    }

    fn market_page<'a>(
        &'a self,
        category: u8,
        viewer: i64,
        page: u16,
        search: &'a Filter,
        now: u64,
    ) -> BoxFuture<'a, Result<Page, StoreError>> {
        Box::pin(async move {
            // Đang bán của mình gồm cả món đã hết hạn mà chưa trả về.
            let mine = category == MINE;
            let (mut filter, key) = if mine {
                ("seller_id = $1".to_string(), viewer)
            } else {
                (
                    "category = $1 AND expires_at > $2".to_string(),
                    category as i64,
                )
            };
            // Tìm theo tên: handler đã đổi từ khoá thành danh sách mã vật phẩm khớp (`market::matching_items`).
            let items: Option<Vec<i32>> = search
                .items
                .as_ref()
                .map(|v| v.iter().map(|&id| id.min(i32::MAX as u32) as i32).collect());
            if items.is_some() {
                filter += &format!(" AND item_id = ANY(${})", if mine { 2 } else { 3 });
            }
            // Mã tiền là số của enum, không phải chữ người chơi gửi: ghép thẳng được.
            if let Some(c) = search.currency {
                filter += &format!(" AND currency = {}", c as i16);
            }
            // Tin Xu trước rồi tin Kim, trong mỗi loại giá mỗi cái làm tròn xuống trên bigint, bằng nhau thì mới trước
            // (như `market::sort_listings`).
            let order = match search.sort {
                Sort::Newest => "id DESC",
                Sort::PriceUp => "currency, price / GREATEST(qty, 1) ASC, id DESC",
                Sort::PriceDown => "currency, price / GREATEST(qty, 1) DESC, id DESC",
            };
            let count_sql =
                format!("SELECT count(*) FROM market_listings WHERE status = 0 AND {filter}");
            let mut count = sqlx::query_scalar::<_, i64>(&count_sql).bind(key);
            if !mine {
                count = count.bind(big(now));
            }
            if let Some(v) = &items {
                count = count.bind(v.clone());
            }
            let total = count.fetch_one(self.pool()).await.map_err(db)?;
            let (pages, page, skip) = Page::bounds(total.max(0) as usize, page);
            let rows_sql = format!(
                "SELECT {LISTING_COLUMNS} FROM market_listings WHERE status = 0 AND {filter}
                 ORDER BY {order} LIMIT {PAGE_SIZE} OFFSET {skip}"
            );
            let mut q = sqlx::query(&rows_sql).bind(key);
            if !mine {
                q = q.bind(big(now));
            }
            if let Some(v) = items {
                q = q.bind(v);
            }
            let rows = q.fetch_all(self.pool()).await.map_err(db)?;
            Ok(Page {
                category,
                pages,
                page,
                rows: rows.iter().map(listing_row).collect(),
            })
        })
    }

    fn market_list<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        slot: u8,
        qty: u16,
        price: u64,
        currency: Currency,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            let mut c = mail::lock_purse(&mut tx, seller).await?;
            let mut bag = pg::bag_rows(&mut tx, seller).await?;
            let open: i64 = sqlx::query_scalar(
                "SELECT count(*) FROM market_listings WHERE seller_id = $1 AND status = 0",
            )
            .bind(seller)
            .fetch_one(&mut *tx)
            .await
            .map_err(db)?;
            let bag_before = bag.clone();
            let item = match list_item(
                cat,
                &mut c,
                &mut bag,
                slot,
                qty,
                price,
                currency,
                open as usize,
            ) {
                Ok(item) => item,
                Err(e) => return Ok(Err(e)),
            };
            let mut l = Listing {
                id: 0,
                seller_id: seller,
                seller: c.name.clone(),
                category: category_of(cat, item.item_id),
                item,
                price,
                currency,
                listed_at: now,
                expires_at: now.saturating_add(cat.market.list_ms()),
            };
            let id: i64 = sqlx::query_scalar(
                "INSERT INTO market_listings (seller_id, seller_name, category, item_id, qty, durability, plus,
                     element, quality, roll, term, price, currency, listed_at, expires_at, holes, stars, gems)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18)
                 RETURNING id",
            )
            .bind(seller)
            .bind(&l.seller)
            .bind(l.category as i16)
            .bind(item.item_id.min(i32::MAX as u32) as i32)
            .bind(item.qty as i32)
            .bind(item.durability.min(i32::MAX as u32) as i32)
            .bind(item.plus as i16)
            .bind(item.element as i16)
            .bind(item.quality as i16)
            .bind(item.roll as i64)
            .bind(item.term.code())
            .bind(big(price))
            .bind(currency as i16)
            .bind(big(now))
            .bind(big(l.expires_at))
            .bind(item.gems.holes as i16)
            .bind(item.gems.stars as i16)
            .bind(item.gems.sockets_i64())
            .fetch_one(&mut *tx)
            .await
            .map_err(db)?;
            l.id = id as u64;
            mail::save_purse(&mut tx, &c, &bag_before, &bag).await?;
            tx.commit().await.map_err(db)?;
            Ok(Ok(Trade {
                listing: l,
                bag_before,
                bag,
                money_changed: true,
                mail: None,
            }))
        })
    }

    fn market_buy<'a>(
        &'a self,
        cat: &'a Catalog,
        buyer: i64,
        id: u64,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            let mut c = mail::lock_purse(&mut tx, buyer).await?;
            let mut bag = pg::bag_rows(&mut tx, buyer).await?;
            let Some(l) = lock_listing(&mut tx, id).await? else {
                return Ok(Err(MarketError::Gone.into()));
            };
            let bag_before = bag.clone();
            let note = match buy(cat, buyer, &mut c, &mut bag, &l, now, text) {
                Ok(n) => n,
                Err(e) => return Ok(Err(e)),
            };
            close(&mut tx, id, 1, Some(buyer), now).await?;
            let sent = mail::insert_mail(&mut tx, l.seller_id, note, now).await?;
            mail::save_purse(&mut tx, &c, &bag_before, &bag).await?;
            tx.commit().await.map_err(db)?;
            Ok(Ok(Trade {
                mail: sent.map(|s| (l.seller_id, s)),
                listing: l,
                bag_before,
                bag,
                money_changed: true,
            }))
        })
    }

    fn market_cancel<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        id: u64,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            let c = mail::lock_purse(&mut tx, seller).await?;
            let mut bag = pg::bag_rows(&mut tx, seller).await?;
            let Some(l) = lock_listing(&mut tx, id)
                .await?
                .filter(|l| l.seller_id == seller)
            else {
                return Ok(Err(MarketError::Gone.into()));
            };
            let bag_before = bag.clone();
            close(&mut tx, id, 2, None, now).await?;
            let sent = match cancel(cat, &mut bag, game_core::items::capacity(&c), &l, text) {
                Some(note) => mail::insert_mail(&mut tx, seller, note, now).await?,
                None => None,
            };
            mail::save_purse(&mut tx, &c, &bag_before, &bag).await?;
            tx.commit().await.map_err(db)?;
            Ok(Ok(Trade {
                mail: sent.map(|s| (seller, s)),
                listing: l,
                bag_before,
                bag,
                money_changed: false,
            }))
        })
    }

    fn market_extend<'a>(
        &'a self,
        rules: &'a MarketRules,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(db)?;
            let mut c = mail::lock_purse(&mut tx, seller).await?;
            let Some(mut l) = lock_listing(&mut tx, id)
                .await?
                .filter(|l| l.seller_id == seller)
            else {
                return Ok(Err(MarketError::Gone.into()));
            };
            if let Err(e) = extend(rules, &mut c, &mut l, now) {
                return Ok(Err(e));
            }
            sqlx::query("UPDATE market_listings SET expires_at = $2 WHERE id = $1")
                .bind(big(id))
                .bind(big(l.expires_at))
                .execute(&mut *tx)
                .await
                .map_err(db)?;
            let bag = pg::bag_rows(&mut tx, seller).await?;
            mail::save_purse(&mut tx, &c, &bag, &bag).await?;
            tx.commit().await.map_err(db)?;
            Ok(Ok(Trade {
                listing: l,
                bag_before: bag.clone(),
                bag,
                money_changed: true,
                mail: None,
            }))
        })
    }

    fn market_expire<'a>(
        &'a self,
        cat: &'a Catalog,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Vec<(i64, Mail)>, StoreError>> {
        Box::pin(async move {
            const BATCH: i64 = 100;
            let mut sent = Vec::new();
            loop {
                let mut tx = self.pool().begin().await.map_err(db)?;
                // SKIP LOCKED: món đang có người mua (hay thu hồi) thì để lần sau, không chờ.
                let rows = sqlx::query(&format!(
                    "SELECT {LISTING_COLUMNS} FROM market_listings WHERE status = 0 AND expires_at <= $1
                     ORDER BY id LIMIT $2 FOR UPDATE SKIP LOCKED"
                ))
                .bind(big(now))
                .bind(BATCH)
                .fetch_all(&mut *tx)
                .await
                .map_err(db)?;
                let mut batch = Vec::new();
                for l in rows.iter().map(listing_row) {
                    close(&mut tx, l.id, 3, None, now).await?;
                    if let Some(m) =
                        mail::insert_mail(&mut tx, l.seller_id, expired_mail(cat, &l, text), now)
                            .await?
                    {
                        batch.push((l.seller_id, m));
                    }
                }
                tx.commit().await.map_err(db)?;
                sent.extend(batch);
                if (rows.len() as i64) < BATCH {
                    return Ok(sent);
                }
            }
        })
    }
}
