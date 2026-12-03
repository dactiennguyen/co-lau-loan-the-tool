//! Gói đập trứng, mở rương (README.md, bảng giao thức; như `s2c/1272` và `c2s/51` của game gốc, `docs/rules/open.md`).

use game_core::data::Catalog;
use game_core::open::Opened;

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
            w.u32(o.item).u64(o.fee).u8(o.currency)
        })
        .into_bytes()
}

/// OpenResult: `u32 món đã đập, u32 quà (mã món hay tiền 40–42), u32 số lượng, u64 phí, u8 loại tiền`.
pub(crate) fn result_body(o: &Opened) -> Vec<u8> {
    Writer::new()
        .u32(o.item)
        .u32(o.gift)
        .u32(o.qty)
        .u64(o.fee)
        .u8(o.currency as u8)
        .into_bytes()
}

pub mod client {
    use super::*;

    pub fn open_item(slot: u8) -> Vec<u8> {
        vec![slot]
    }

    /// `(mã món, phí, loại tiền)`.
    pub fn open_fees(payload: &[u8]) -> Option<Vec<(u32, u64, u8)>> {
        let mut rd = Reader::new(payload);
        let v = (0..rd.u16()?)
            .map(|_| Some((rd.u32()?, rd.u64()?, rd.u8()?)))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(v)
    }

    /// `(món đã đập, quà, số lượng, phí, loại tiền)`.
    pub fn open_result(payload: &[u8]) -> Option<(u32, u32, u32, u64, u8)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u32()?, rd.u32()?, rd.u32()?, rd.u64()?, rd.u8()?);
        rd.done().then_some(v)
    }
}
