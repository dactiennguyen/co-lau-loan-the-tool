//! Gói đồ trên đất (README.md, bảng giao thức).

use game_core::ground::{name, Ground, GroundItem};

use crate::packets::gear::stat_lines;
use crate::prelude::*;

fn write_item(cat: &Catalog, g: &Ground, w: Writer, it: &GroundItem, now: u64) -> Writer {
    let w = w
        .u64(it.id)
        .u32(it.item_id)
        .str(&name(cat, it.item_id))
        .u32(it.qty)
        .u16(it.x)
        .u16(it.y)
        .u8(it.element)
        .u8(it.quality)
        .u64(it.owner as u64)
        .u32(g.protect_left(it, now).min(u32::MAX as u64) as u32)
        .u32(g.expires_in(it, now).min(u32::MAX as u64) as u32);
    // Đồ trên đất luôn +0.
    stat_lines(cat, w, it.item_id, it.roll, it.quality, 0)
}

pub(crate) fn items_body(cat: &Catalog, g: &Ground, map: u16, items: &[GroundItem]) -> Vec<u8> {
    let now = g.now();
    items
        .iter()
        .fold(Writer::new().u16(map).u16(items.len() as u16), |w, it| {
            write_item(cat, g, w, it, now)
        })
        .into_bytes()
}

pub(crate) fn remove_body(map: u16, id: u64, reason: u8) -> Vec<u8> {
    Writer::new().u16(map).u64(id).u8(reason).into_bytes()
}

pub mod client {
    use super::*;

    pub fn pick_up(id: u64) -> Vec<u8> {
        Writer::new().u64(id).into_bytes()
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct GroundRow {
        pub id: u64,
        pub item_id: u32,
        pub name: String,
        pub qty: u32,
        pub x: u16,
        pub y: u16,
        pub element: u8,
        pub quality: u8,
        pub owner: i64,
        pub protect_ms: u32,
        pub expire_ms: u32,
        /// `(mã chỉ số it0, tổng)`.
        pub stats: Vec<(u8, u32)>,
    }

    /// Đọc GroundList hay GroundAdd: `(bản đồ, các món)`.
    pub fn ground_items(payload: &[u8]) -> Option<(u16, Vec<GroundRow>)> {
        let mut rd = Reader::new(payload);
        let map = rd.u16()?;
        let rows = (0..rd.u16()?)
            .map(|_| {
                Some(GroundRow {
                    id: rd.u64()?,
                    item_id: rd.u32()?,
                    name: rd.str()?,
                    qty: rd.u32()?,
                    x: rd.u16()?,
                    y: rd.u16()?,
                    element: rd.u8()?,
                    quality: rd.u8()?,
                    owner: rd.u64()? as i64,
                    protect_ms: rd.u32()?,
                    expire_ms: rd.u32()?,
                    stats: crate::packets::gear::client::read_stat_lines(&mut rd)?,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((map, rows))
    }

    /// Đọc GroundRemove: `(bản đồ, mã, lý do)`.
    pub fn ground_remove(payload: &[u8]) -> Option<(u16, u64, u8)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u16()?, rd.u64()?, rd.u8()?);
        rd.done().then_some(v)
    }
}

#[cfg(test)]
mod tests;
