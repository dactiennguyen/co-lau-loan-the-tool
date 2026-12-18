//! Chợ trời của `MemoryStore`: món đang bán, và món đã đóng (bán, thu hồi, hết hạn, gỡ) cho thống kê giá.

use game_core::action::{CommonError, Translate};
use game_core::data::Catalog;
use game_core::mail::Mail;
use game_core::market::*;
use game_core::model::{BagItem, Character};
use game_core::wallet::Currency;

use super::MemoryStore;
use crate::{BoxFuture, MarketStore, Store, StoreError};

#[derive(Default)]
pub struct MemoryMarket {
    last_id: u64,
    pub(crate) open: Vec<Listing>,
    /// Như dòng `status` ≠ 0 của `market_listings`.
    pub(crate) closed: Vec<Closed>,
}

/// Tin đã đóng: `status` 1 đã bán, 2 thu hồi, 3 hết hạn, 4 quản trị viên gỡ (như migration 0014, 0018).
pub(crate) struct Closed {
    pub(crate) listing: Listing,
    pub(crate) status: u8,
    pub(crate) buyer: Option<i64>,
    pub(crate) at: u64,
}

pub(crate) const SOLD: u8 = 1;
const CANCELLED: u8 = 2;
const EXPIRED: u8 = 3;
pub(crate) const REMOVED: u8 = 4;

impl MemoryMarket {
    fn find(&self, id: u64) -> Option<usize> {
        self.open.iter().position(|l| l.id == id)
    }

    pub(crate) fn close(&mut self, listing: Listing, status: u8, buyer: Option<i64>, at: u64) {
        self.closed.push(Closed {
            listing,
            status,
            buyer,
            at,
        });
    }
}

impl MemoryStore {
    /// Khoá như `update_player`; chỉ ghi túi, tiền khi `f` làm được.
    async fn trade<'a, F>(&'a self, id: i64, f: F) -> Result<Done, StoreError>
    where
        F: FnOnce(&mut Character, &mut Vec<BagItem>, &mut MemoryMarket) -> Done + Send + 'a,
    {
        let mut out = Err(CommonError::ServerError.into());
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

    fn market_page<'a>(
        &'a self,
        category: u8,
        viewer: i64,
        page: u16,
        filter: &'a Filter,
        now: u64,
    ) -> BoxFuture<'a, Result<Page, StoreError>> {
        let m = self.market.lock().unwrap();
        let mut all: Vec<&Listing> = m
            .open
            .iter()
            .filter(|l| match category {
                MINE => l.seller_id == viewer,
                c => l.category == c && !l.expired(now),
            })
            .filter(|l| filter.keeps(l))
            .collect();
        sort_listings(&mut all, filter.sort);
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
        currency: Currency,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(self.trade(seller, move |c, bag, m| {
            let open = m.open.iter().filter(|l| l.seller_id == seller).count();
            let bag_before = bag.clone();
            let item = list_item(cat, c, bag, slot, qty, price, currency, open)?;
            m.last_id += 1;
            let l = Listing {
                id: m.last_id,
                seller_id: seller,
                seller: c.name.clone(),
                category: category_of(cat, item.item_id),
                item,
                price,
                currency,
                listed_at: now,
                expires_at: now.saturating_add(cat.market.list_ms()),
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
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(self.trade(buyer, move |c, bag, m| {
            let i = m.find(id).ok_or(MarketError::Gone)?;
            let l = m.open[i].clone();
            let bag_before = bag.clone();
            let note = buy(cat, buyer, c, bag, &l, now, text)?;
            m.open.remove(i);
            m.close(l.clone(), SOLD, Some(buyer), now);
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
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(self.trade(seller, move |c, bag, m| {
            let i = m.find(id).filter(|&i| m.open[i].seller_id == seller);
            let l = m.open.remove(i.ok_or(MarketError::Gone)?);
            m.close(l.clone(), CANCELLED, None, now);
            let bag_before = bag.clone();
            let back = cancel(cat, bag, game_core::items::capacity(c), &l, text);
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

    fn market_extend<'a>(
        &'a self,
        rules: &'a MarketRules,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>> {
        Box::pin(self.trade(seller, move |c, bag, m| {
            let i = m.find(id).filter(|&i| m.open[i].seller_id == seller);
            let l = &mut m.open[i.ok_or(MarketError::Gone)?];
            extend(rules, c, l, now)?;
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
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Vec<(i64, Mail)>, StoreError>> {
        let mut m = self.market.lock().unwrap();
        let (gone, open): (Vec<Listing>, Vec<Listing>) =
            m.open.drain(..).partition(|l| l.expired(now));
        m.open = open;
        for l in &gone {
            m.close(l.clone(), EXPIRED, None, now);
        }
        let mut book = self.mail.lock().unwrap();
        let sent: Vec<(i64, Mail)> = gone
            .iter()
            .filter_map(|l| {
                let s = book.insert(l.seller_id, expired_mail(cat, l, text), now)?;
                Some((l.seller_id, s))
            })
            .collect();
        Box::pin(async move { Ok(sent) })
    }
}

#[cfg(test)]
mod tests {
    use std::task::{Context, Poll, Waker};

    use game_core::mail::MailItem;

    use super::*;

    /// `market_page` của bộ nhớ trả ngay, không cần runtime.
    fn now_or_never<T>(f: BoxFuture<'_, T>) -> T {
        let mut f = f;
        match f.as_mut().poll(&mut Context::from_waker(Waker::noop())) {
            Poll::Ready(v) => v,
            Poll::Pending => panic!("bộ nhớ không chờ"),
        }
    }

    #[test]
    fn search_filters_before_paging_and_sorts_by_price_of_one() {
        let store = MemoryStore::default();
        {
            let mut m = store.market.lock().unwrap();
            // 1..=25: mã lẻ là Kiếm gỗ (3), mã chẵn Kiếm sắt (6); món 7 số lượng 4.
            for id in 1..=25u64 {
                m.open.push(Listing {
                    id,
                    seller_id: 9,
                    category: 0,
                    item: MailItem {
                        item_id: if id % 2 == 1 { 3 } else { 6 },
                        qty: if id == 7 { 4 } else { 1 },
                        ..Default::default()
                    },
                    price: 1_000 * (id % 5 + 1),
                    expires_at: u64::MAX,
                    ..Default::default()
                });
            }
        }
        let page =
            |page, filter: &Filter| now_or_never(store.market_page(0, 1, page, filter, 0)).unwrap();
        let all = page(1, &Filter::default());
        assert_eq!((all.pages, all.rows.len(), all.rows[0].id), (2, 20, 25));

        let odd = Filter {
            items: Some(vec![3]),
            ..Default::default()
        };
        let p1 = page(1, &odd);
        assert_eq!((p1.pages, p1.rows.len()), (1, 13), "13 món lẻ: 1 trang");
        assert!(p1.rows.iter().all(|l| l.item.item_id == 3));

        let none = Filter {
            items: Some(vec![]),
            sort: Sort::PriceUp,
            ..Default::default()
        };
        let p = page(3, &none);
        assert_eq!((p.pages, p.page, p.rows.len()), (1, 1, 0));

        // Giá mỗi cái tăng dần, bằng nhau thì mới trước; món 7 (3.000 / 4 = 750) rẻ nhất.
        let up = page(
            1,
            &Filter {
                items: Some(vec![3]),
                sort: Sort::PriceUp,
                ..Default::default()
            },
        );
        let ids: Vec<u64> = up.rows.iter().map(|l| l.id).collect();
        assert_eq!(ids, [7, 25, 15, 5, 21, 11, 1, 17, 23, 13, 3, 19, 9]);
        let down = page(
            1,
            &Filter {
                items: Some(vec![3]),
                sort: Sort::PriceDown,
                ..Default::default()
            },
        );
        let ids: Vec<u64> = down.rows.iter().map(|l| l.id).collect();
        assert_eq!(ids, [19, 9, 23, 13, 3, 17, 21, 11, 1, 25, 15, 5, 7]);

        // Trang 2 sau khi xếp: lấy tiếp đúng thứ tự trên toàn bộ món khớp.
        let p2 = page(
            2,
            &Filter {
                sort: Sort::PriceUp,
                ..Default::default()
            },
        );
        assert_eq!((p2.page, p2.rows.len()), (2, 5));
        let p1 = page(
            1,
            &Filter {
                sort: Sort::PriceUp,
                ..Default::default()
            },
        );
        let unit = |l: &Listing| unit_price(l.price, l.item.qty);
        assert!(unit(p1.rows.last().unwrap()) <= unit(&p2.rows[0]));
    }

    #[test]
    fn currency_filter_counts_pages_after_filtering() {
        let store = MemoryStore::default();
        {
            let mut m = store.market.lock().unwrap();
            // 1..=45: mã chia hết cho 3 bán bằng Ken (15 tin), còn lại Xu (30 tin).
            for id in 1..=45u64 {
                m.open.push(Listing {
                    id,
                    seller_id: 9,
                    item: MailItem {
                        item_id: if id % 2 == 1 { 3 } else { 6 },
                        qty: 1,
                        ..Default::default()
                    },
                    price: id,
                    currency: if id % 3 == 0 {
                        Currency::Luong
                    } else {
                        Currency::Xu
                    },
                    expires_at: u64::MAX,
                    ..Default::default()
                });
            }
        }
        let page =
            |page, filter: Filter| now_or_never(store.market_page(0, 1, page, &filter, 0)).unwrap();
        let only = |c| Filter {
            currency: Some(c),
            ..Default::default()
        };
        let ken = page(1, only(Currency::Luong));
        assert_eq!((ken.pages, ken.rows.len(), ken.rows[0].id), (1, 15, 45));
        assert!(ken.rows.iter().all(|l| l.currency == Currency::Luong));
        let xu = page(2, only(Currency::Xu));
        assert_eq!((xu.pages, xu.page, xu.rows.len()), (2, 2, 10));
        assert!(xu.rows.iter().all(|l| l.currency == Currency::Xu));

        // Cùng lúc lọc tên và xếp theo giá.
        let both = page(
            1,
            Filter {
                items: Some(vec![3]),
                currency: Some(Currency::Luong),
                sort: Sort::PriceUp,
            },
        );
        let ids: Vec<u64> = both.rows.iter().map(|l| l.id).collect();
        assert_eq!(ids, [3, 9, 15, 21, 27, 33, 39, 45]);
    }
}
