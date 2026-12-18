//! Gói Chợ trời (README.md, bảng giao thức).

use game_core::market::{rules, MarketLabel, Page, CATEGORIES, MINE};

use crate::packets::gear::stat_lines;
use crate::prelude::*;
use crate::text::tr;

/// Luật theo `[market]` đang chạy (`cat.market`, khoá cấu hình `market`).
pub(crate) fn info_body(cat: &Catalog, counts: &[u32; 9]) -> Vec<u8> {
    let r = &cat.market;
    let w = Writer::new().u8(CATEGORIES.len() as u8);
    CATEGORIES
        .iter()
        .enumerate()
        .fold(w, |w, (i, name)| {
            w.u8(i as u8).str(&tr(name)).u32(counts[i])
        })
        .str(&tr(&rules(r)))
        .u64(r.list_fee)
        .u16(r.list_hours)
        .u8(r.fee_percent)
        .u64(r.price_min)
        .u64(r.price_max)
        .u8(r.listings_max)
        // Bán bằng Ken (giao thức 17).
        .u8(r.luong_enabled as u8)
        .u64(r.luong_price_min)
        .u64(r.luong_price_max)
        .u8(r.luong_fee_percent)
        .into_bytes()
}

pub(crate) fn category_name(category: u8) -> String {
    match category {
        MINE => tr(&MarketLabel::Selling),
        c => CATEGORIES.get(c as usize).map(tr).unwrap_or_default(),
    }
}

pub(crate) fn page_body(cat: &Catalog, p: &Page) -> Vec<u8> {
    let w = Writer::new()
        .u8(p.category)
        .str(&category_name(p.category))
        .u16(p.pages)
        .u16(p.page)
        .u8(p.rows.len() as u8);
    p.rows
        .iter()
        .fold(w, |w, l| {
            let w = w
                .u64(l.id)
                .u32(l.item.item_id)
                .str(&game_core::costume::name(cat, l.item.item_id, l.item.term))
                .str(&l.seller)
                .u16(l.item.qty)
                .u8(l.item.plus)
                .u8(l.item.element)
                .u8(l.item.quality)
                .u32(l.item.durability)
                .u32(cat.max_durability(l.item.item_id))
                .u64(l.price)
                .u8(l.currency as u8)
                .u64(l.expires_at);
            let it = &l.item;
            stat_lines(cat, w, it.item_id, it.roll, it.quality, it.plus)
        })
        .into_bytes()
}

pub(crate) fn listed_body(id: u64, slot: u8, qty: u16) -> Vec<u8> {
    Writer::new().u64(id).u8(slot).u16(qty).into_bytes()
}

pub(crate) fn id_body(id: u64) -> Vec<u8> {
    id.to_be_bytes().to_vec()
}

pub mod client {
    use super::*;

    /// Trang từ 1.
    pub fn market_page_of(category: u8, page: u16) -> Vec<u8> {
        Writer::new().u8(category).u16(page).into_bytes()
    }

    /// MarketSearch 96: trang từ 1, `sort` 0 mới đăng trước, 1 giá mỗi cái tăng, 2 giảm.
    pub fn market_search_of(category: u8, page: u16, sort: u8, name: &str) -> Vec<u8> {
        Writer::new()
            .u8(category)
            .u16(page)
            .u8(sort)
            .str(name)
            .into_bytes()
    }

    /// MarketSearch 96 kèm byte lọc tiền ở cuối (18/12): 0 chỉ tin Xu, 2 chỉ tin Ken.
    pub fn market_search_in(
        category: u8,
        page: u16,
        sort: u8,
        name: &str,
        currency: u8,
    ) -> Vec<u8> {
        let mut body = market_search_of(category, page, sort, name);
        body.push(currency);
        body
    }

    /// `currency`: 0 Xu, 2 Ken (giao thức 17).
    pub fn market_sell(slot: u8, qty: u16, price: u64, currency: u8) -> Vec<u8> {
        Writer::new()
            .u8(slot)
            .u16(qty)
            .u64(price)
            .u8(currency)
            .into_bytes()
    }

    pub fn listing_id(id: u64) -> Vec<u8> {
        id.to_be_bytes().to_vec()
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MarketInfo {
        pub categories: Vec<(u8, String, u32)>,
        pub rules: String,
        pub fee: u64,
        pub hours: u16,
        pub percent: u8,
        pub min_price: u64,
        pub max_price: u64,
        pub per_seller: u8,
        pub luong_enabled: bool,
        pub luong_min: u64,
        pub luong_max: u64,
        pub luong_percent: u8,
    }

    pub fn market_info(payload: &[u8]) -> Option<MarketInfo> {
        let mut rd = Reader::new(payload);
        let categories = rd.list_u8(|rd| Some((rd.u8()?, rd.str()?, rd.u32()?)))?;
        let info = MarketInfo {
            categories,
            rules: rd.str()?,
            fee: rd.u64()?,
            hours: rd.u16()?,
            percent: rd.u8()?,
            min_price: rd.u64()?,
            max_price: rd.u64()?,
            per_seller: rd.u8()?,
            luong_enabled: rd.flag()?,
            luong_min: rd.u64()?,
            luong_max: rd.u64()?,
            luong_percent: rd.u8()?,
        };
        rd.done().then_some(info)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct ListingRow {
        pub id: u64,
        pub item_id: u32,
        pub name: String,
        pub seller: String,
        pub qty: u16,
        pub plus: u8,
        pub element: u8,
        pub quality: u8,
        pub durability: u32,
        pub max_durability: u32,
        pub price: u64,
        /// 0 Xu, 2 Ken.
        pub currency: u8,
        pub expires_at: u64,
        /// `(mã chỉ số it0, tổng)`.
        pub stats: Vec<(u8, u32)>,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MarketPage {
        pub category: u8,
        pub name: String,
        pub pages: u16,
        pub page: u16,
        pub rows: Vec<ListingRow>,
    }

    pub fn market_page(payload: &[u8]) -> Option<MarketPage> {
        let mut rd = Reader::new(payload);
        let mut p = MarketPage {
            category: rd.u8()?,
            name: rd.str()?,
            pages: rd.u16()?,
            page: rd.u16()?,
            rows: Vec::new(),
        };
        for _ in 0..rd.u8()? {
            p.rows.push(ListingRow {
                id: rd.u64()?,
                item_id: rd.u32()?,
                name: rd.str()?,
                seller: rd.str()?,
                qty: rd.u16()?,
                plus: rd.u8()?,
                element: rd.u8()?,
                quality: rd.u8()?,
                durability: rd.u32()?,
                max_durability: rd.u32()?,
                price: rd.u64()?,
                currency: rd.u8()?,
                expires_at: rd.u64()?,
                stats: crate::packets::gear::client::read_stat_lines(&mut rd)?,
            });
        }
        rd.done().then_some(p)
    }

    /// MarketListed: `(mã tin, ô túi, số lượng)`.
    pub fn market_listed(payload: &[u8]) -> Option<(u64, u8, u16)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()?, rd.u8()?, rd.u16()?);
        rd.done().then_some(v)
    }

    pub fn market_id(payload: &[u8]) -> Option<u64> {
        let mut rd = Reader::new(payload);
        let v = rd.u64()?;
        rd.done().then_some(v)
    }
}

#[cfg(test)]
mod tests;
