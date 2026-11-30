//! Chợ trời của `MemoryStore`: chỉ giữ món đang bán.

use game_core::data::Catalog;
use game_core::mail::Mail;
use game_core::market::*;
use game_core::model::{BagItem, Character};

use super::MemoryStore;
use crate::{BoxFuture, MarketStore, Store, StoreError};

#[derive(Default)]
pub struct MemoryMarket {
    last_id: u64,
    pub(crate) open: Vec<Listing>,
}

impl MemoryMarket {
    fn find(&self, id: u64) -> Option<usize> {
        self.open.iter().position(|l| l.id == id)
    }
}

impl MemoryStore {
    /// Khoá như `update_player`; chỉ ghi túi, tiền khi `f` làm được.
    async fn trade<'a, F>(&'a self, id: i64, f: F) -> Result<Done, StoreError>
    where
        F: FnOnce(&mut Character, &mut Vec<BagItem>, &mut MemoryMarket) -> Done + Send + 'a,
    {
        let mut out = Err(String::new());
        self.update_player(
            id,
            Box::new(|p| {
                let mut m = self.market.lock().unwrap();
                let (mut c, mut bag) = (p.character.clone(), p.bag.clone());
                out = f(&mut c, &mut bag, &mut m);
                if out.is_ok() {
                    (p.character, p.bag) = (c, bag);
                }
            }),
        )
        .await?;
        Ok(out)
    }
}

impl MarketStore for MemoryStore {
    fn market_counts(&self, now: u64) -> BoxFuture<'_, Result<[u32; 9], StoreError>> {
        let mut n = [0u32; 9];
        for l in self.market.lock().unwrap().open.iter() {
            if !l.expired(now) {
                n[l.category.min(8) as usize] += 1;
            }
        }
        Box::pin(async move { Ok(n) })
    }

    fn market_page(
        &self,
        category: u8,
        viewer: i64,
        page: u16,
        now: u64,
    ) -> BoxFuture<'_, Result<Page, StoreError>> {
        let m = self.market.lock().unwrap();
        let mut all: Vec<&Listing> = m
            .open
            .iter()
            .filter(|l| match category {
                MINE => l.seller_id == viewer,
                c => l.category == c && !l.expired(now),
            })
            .collect();
        all.sort_by_key(|l| std::cmp::Reverse(l.id));
        let (pages, page, skip) = Page::bounds(all.len(), page);
        let rows = all
            .into_iter()
            .skip(skip)
            .take(PAGE_SIZE)
            .cloned()
            .collect();
        let p = Page {
            category,
            pages,
            page,
            rows,
        };
        Box::pin(async move { Ok(p) })
    }

    fn market_list<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        slot: u8,
        qty: u16,
        price: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(self.trade(seller, move |c, bag, m| {
            let open = m.open.iter().filter(|l| l.seller_id == seller).count();
            let bag_before = bag.clone();
            let item = list_item(cat, c, bag, slot, qty, price, open)?;
            m.last_id += 1;
            let l = Listing {
                id: m.last_id,
                seller_id: seller,
                seller: c.name.clone(),
                category: category_of(cat, item.item_id),
                item,
                price,
                listed_at: now,
                expires_at: now + LIST_MS,
            };
            m.open.push(l.clone());
            Ok(Trade {
                listing: l,
                bag_before,
                bag: bag.clone(),
                money_changed: true,
                mail: None,
            })
        }))
    }

    fn market_buy<'a>(
        &'a self,
        cat: &'a Catalog,
        buyer: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(self.trade(buyer, move |c, bag, m| {
            let i = m.find(id).ok_or(GONE)?;
            let l = m.open[i].clone();
            let bag_before = bag.clone();
            let note = buy(cat, buyer, c, bag, &l, now)?;
            m.open.remove(i);
            let sent = self.mail.lock().unwrap().insert(l.seller_id, note, now);
            Ok(Trade {
                mail: sent.map(|s| (l.seller_id, s)),
                listing: l,
                bag_before,
                bag: bag.clone(),
                money_changed: true,
            })
        }))
    }

    fn market_cancel<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(self.trade(seller, move |c, bag, m| {
            let i = m.find(id).filter(|&i| m.open[i].seller_id == seller);
            let l = m.open.remove(i.ok_or(GONE)?);
            let bag_before = bag.clone();
            let back = cancel(cat, bag, game_core::items::capacity(c), &l);
            let sent = back.and_then(|note| self.mail.lock().unwrap().insert(seller, note, now));
            Ok(Trade {
                mail: sent.map(|s| (seller, s)),
                listing: l,
                bag_before,
                bag: bag.clone(),
                money_changed: false,
            })
        }))
    }

    fn market_extend(
        &self,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<Done, StoreError>> {
        Box::pin(self.trade(seller, move |c, bag, m| {
            let i = m.find(id).filter(|&i| m.open[i].seller_id == seller);
            let l = &mut m.open[i.ok_or(GONE)?];
            extend(c, l, now)?;
            Ok(Trade {
                listing: l.clone(),
                bag_before: bag.clone(),
                bag: bag.clone(),
                money_changed: true,
                mail: None,
            })
        }))
    }

    fn market_expire<'a>(
        &'a self,
        cat: &'a Catalog,
        now: u64,
    ) -> BoxFuture<'a, Result<Vec<(i64, Mail)>, StoreError>> {
        let mut m = self.market.lock().unwrap();
        let (gone, open): (Vec<Listing>, Vec<Listing>) =
            m.open.drain(..).partition(|l| l.expired(now));
        m.open = open;
        let mut book = self.mail.lock().unwrap();
        let sent: Vec<(i64, Mail)> = gone
            .iter()
            .filter_map(|l| {
                let s = book.insert(l.seller_id, expired_mail(cat, l), now)?;
                Some((l.seller_id, s))
            })
            .collect();
        Box::pin(async move { Ok(sent) })
    }
}
