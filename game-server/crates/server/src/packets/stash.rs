//! Gói Kho đồ (`docs/rules/stash.md#gói`), như `c2s/1294`, `s2c/1294` của game gốc 1.2.1.

use game_core::data::Catalog;
use game_core::model::{BagItem, Term};
use game_core::stash::CAPACITY;

use super::character::bag_item;
use crate::prelude::*;

/// Trạng thái hạn dùng của một món: 0 đã hết hạn, 1 số ngày chưa bắt đầu đếm, 2 hết hạn lúc (ms Unix), như gói Costume;
/// 3 vĩnh viễn.
fn term(w: Writer, t: Term) -> Writer {
    match t {
        Term::Ended => w.u8(0).u64(0),
        Term::Days(n) => w.u8(1).u64(n as u64),
        Term::Until(at) => w.u8(2).u64(at),
        Term::Forever => w.u8(3).u64(0),
    }
}

/// Stash: `u8 mở (1 mở cửa sổ, 0 chỉ cập nhật), u8 sức chứa, u8 n, n × {u8 ô, bản ghi món như Bag, u32 độ bền, u32 độ bền tối đa
/// (0: món không có độ bền), u8 trạng thái hạn, u64 số}`.
pub(crate) fn stash_body(cat: &Catalog, open: bool, stash: &[BagItem]) -> Vec<u8> {
    let w = Writer::new()
        .u8(open as u8)
        .u8(CAPACITY)
        .u8(stash.len() as u8);
    stash
        .iter()
        .fold(w, |w, it| {
            let w = bag_item(cat, w.u8(it.slot), it)
                .u32(it.durability)
                .u32(cat.max_durability(it.item_id));
            term(w, it.term)
        })
        .into_bytes()
}

pub mod client {
    use super::*;
    use crate::packets::character::client::{read_bag_item, BagRow};

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct StashRow {
        pub item: BagRow,
        pub durability: u32,
        pub max_durability: u32,
        /// `(trạng thái, số)`.
        pub term: (u8, u64),
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct StashInfo {
        pub open: bool,
        pub capacity: u8,
        pub rows: Vec<StashRow>,
    }

    pub fn stash(payload: &[u8]) -> Option<StashInfo> {
        let mut rd = Reader::new(payload);
        let (open, capacity) = (rd.flag()?, rd.u8()?);
        let rows = rd.list_u8(|rd| {
            let slot = rd.u8()?;
            Some(StashRow {
                item: read_bag_item(rd, slot)?,
                durability: rd.u32()?,
                max_durability: rd.u32()?,
                term: (rd.u8()?, rd.u64()?),
            })
        })?;
        rd.done().then_some(StashInfo {
            open,
            capacity,
            rows,
        })
    }

    fn moving(what: u8, slot: u8, item: u32, qty: u16) -> Vec<u8> {
        Writer::new()
            .u8(what)
            .u8(slot)
            .u32(item)
            .u16(qty)
            .into_bytes()
    }

    pub fn deposit(slot: u8, item: u32, qty: u16) -> Vec<u8> {
        moving(1, slot, item, qty)
    }

    pub fn withdraw(slot: u8, item: u32, qty: u16) -> Vec<u8> {
        moving(2, slot, item, qty)
    }

    pub fn sort() -> Vec<u8> {
        vec![3]
    }
}
