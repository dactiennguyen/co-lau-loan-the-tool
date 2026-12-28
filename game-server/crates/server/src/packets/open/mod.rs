//! Gói đập trứng, mở rương (README.md, bảng giao thức; như `s2c/1272` và `c2s/51` của game gốc, `docs/rules/open.md`).

use game_core::data::Catalog;
use game_core::open::{self, Batch, Opened};

use crate::prelude::*;

/// OpenFees: `u16 n, n × {u32 mã món, u64 phí, u8 loại tiền}` (như `s2c/1272`). Chỉ món có phí: như bảng của game gốc
/// (rương, Bình Huyết Linh (Đầy) không có trong bảng, client gửi ngay không hỏi).
pub(crate) fn fees_body(cat: &Catalog) -> Vec<u8> {
    let opens: Vec<_> = cat
        .opens
        .iter()
        .filter(|o| o.fee > 0)
        .take(u16::MAX as usize)
        .collect();
    opens
        .iter()
        .fold(Writer::new().u16(opens.len() as u16), |w, o| {
            w.u32(o.item).u64(o.fee).u8(o.currency() as u8)
        })
        .into_bytes()
}

/// OpenResult: `u32 món đã đập, u32 quà (mã món hay tiền 40, 42), u32 số lượng, u64 phí, u8 loại tiền`.
pub(crate) fn result_body(o: &Opened) -> Vec<u8> {
    Writer::new()
        .u32(o.item)
        .u32(o.gift)
        .u32(o.qty)
        .u64(o.fee)
        .u8(o.currency as u8)
        .into_bytes()
}

/// OpenBatch: `u32 món đã mở, u16 số xin mở, u16 số đã mở, u64 tổng phí, u8 loại tiền, u16 n, n × {u32 quà, u32 số
/// lượng, u8 cường hoá}` (quà gộp theo món và cường hoá, theo thứ tự nhận).
pub(crate) fn batch_body(b: &Batch) -> Vec<u8> {
    let gifts = b.gifts();
    let n = gifts.len().min(u16::MAX as usize);
    gifts
        .iter()
        .take(n)
        .fold(
            Writer::new()
                .u32(b.item)
                .u16(b.asked)
                .u16(b.opened.len() as u16)
                .u64(b.spent())
                .u8(b.currency as u8)
                .u16(n as u16),
            |w, g| {
                w.u32(g.gift)
                    .u32(g.qty.min(u32::MAX as u64) as u32)
                    .u8(g.plus)
            },
        )
        .into_bytes()
}

/// OpenChoosers: `u16 n, n × {u32 mã hộp, u8 m, m × u8 loại}`: hộp người chơi chọn loại đồ, loại theo `EquipSlot::index`.
pub(crate) fn choosers_body(cat: &Catalog) -> Vec<u8> {
    let boxes: Vec<_> = cat.opens.iter().filter(|o| o.choose).collect();
    boxes
        .iter()
        .fold(Writer::new().u16(boxes.len() as u16), |w, o| {
            let kinds = open::kinds(cat, o);
            let w = w.u32(o.item).u8(kinds.len() as u8);
            kinds.iter().fold(w, |w, k| w.u8(k.index()))
        })
        .into_bytes()
}

/// OpenPickers: `u16 n, n × {u32 mã hộp, u8 m, m × {u32 món, u16 ít nhất, u16 nhiều nhất, u16 số ngày dùng}}`: hộp người
/// chơi chọn đúng một món, số ngày 0 là vĩnh viễn.
pub(crate) fn pickers_body(cat: &Catalog) -> Vec<u8> {
    let boxes: Vec<_> = cat.opens.iter().filter(|o| o.pick).collect();
    boxes
        .iter()
        .fold(Writer::new().u16(boxes.len() as u16), |w, o| {
            let gifts = open::picks(o);
            let w = w.u32(o.item).u8(gifts.len() as u8);
            gifts.iter().fold(w, |w, g| {
                let qty = |n: u32| n.min(u16::MAX as u32) as u16;
                w.u32(g.item.unwrap_or_default())
                    .u16(qty(g.min))
                    .u16(qty(g.max))
                    .u16(g.days)
            })
        })
        .into_bytes()
}

pub mod client {
    use super::*;

    /// OpenPick: mở hộp chọn món `boxed` ở ô `slot`, nhận món `item`.
    pub fn pick(slot: u8, boxed: u32, item: u32) -> Vec<u8> {
        Writer::new().u8(slot).u32(boxed).u32(item).into_bytes()
    }

    /// Một hộp của OpenPickers: `(mã hộp, [(món, ít nhất, nhiều nhất, số ngày)])`.
    pub type Picker = (u32, Vec<(u32, u16, u16, u16)>);

    pub fn open_pickers(payload: &[u8]) -> Option<Vec<Picker>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u16(|rd| {
            let gift = |rd: &mut Reader| Some((rd.u32()?, rd.u16()?, rd.u16()?, rd.u16()?));
            Some((rd.u32()?, rd.list_u8(gift)?))
        })?;
        rd.done().then_some(v)
    }

    /// OpenChoose: mở hộp `boxed` ở ô `slot`, nhận một món loại `kind`.
    pub fn choose(slot: u8, boxed: u32, kind: u8) -> Vec<u8> {
        Writer::new().u8(slot).u32(boxed).u8(kind).into_bytes()
    }

    pub fn open_choosers(payload: &[u8]) -> Option<Vec<(u32, Vec<u8>)>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u16(|rd| Some((rd.u32()?, rd.list_u8(|rd| rd.u8())?)))?;
        rd.done().then_some(v)
    }

    pub fn open_item(slot: u8) -> Vec<u8> {
        vec![slot]
    }

    /// OpenItem mở nhiều: `u8 ô, u16 số món`.
    pub fn open_many(slot: u8, count: u16) -> Vec<u8> {
        Writer::new().u8(slot).u16(count).into_bytes()
    }

    /// Một dòng quà của OpenBatch: `(quà, số lượng, cường hoá)`.
    pub type BatchGift = (u32, u32, u8);

    /// `(món đã mở, số xin mở, số đã mở, tổng phí, loại tiền, quà)`.
    pub fn open_batch(payload: &[u8]) -> Option<(u32, u16, u16, u64, u8, Vec<BatchGift>)> {
        let mut rd = Reader::new(payload);
        let v = (
            rd.u32()?,
            rd.u16()?,
            rd.u16()?,
            rd.u64()?,
            rd.u8()?,
            rd.list_u16(|rd| Some((rd.u32()?, rd.u32()?, rd.u8()?)))?,
        );
        rd.done().then_some(v)
    }

    /// `(mã món, phí, loại tiền)`.
    pub fn open_fees(payload: &[u8]) -> Option<Vec<(u32, u64, u8)>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u16(|rd| Some((rd.u32()?, rd.u64()?, rd.u8()?)))?;
        rd.done().then_some(v)
    }

    /// `(món đã đập, quà, số lượng, phí, loại tiền)`.
    pub fn open_result(payload: &[u8]) -> Option<(u32, u32, u32, u64, u8)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u32()?, rd.u32()?, rd.u32()?, rd.u64()?, rd.u8()?);
        rd.done().then_some(v)
    }
}
