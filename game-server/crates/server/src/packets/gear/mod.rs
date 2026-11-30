//! Gói chỉ số một món (README.md, bảng giao thức; `docs/rules/items.md#chỉ-số-riêng-từng-món`).

use game_core::data::Catalog;
use game_core::gear::Detail;

use crate::prelude::*;

/// Dòng dài nhất: một món có tối đa 10 chỉ số.
const LINES_MAX: usize = 10;

/// ItemDetail: `u8 nơi, u8 ô, u32 mã, str tên, u8 phẩm chất, u8 cấp cường hoá, u8 hệ, u16 bậc, u8 n,
/// n × {u8 mã chỉ số, str tên chỉ số, u32 gốc, u32 cường hoá}`.
pub(crate) fn detail_body(cat: &Catalog, d: &Detail) -> Vec<u8> {
    let lines = &d.lines[..d.lines.len().min(LINES_MAX)];
    lines
        .iter()
        .fold(
            Writer::new()
                .u8(d.place)
                .u8(d.slot)
                .u32(d.item_id)
                .str(&cat.item_name(d.item_id))
                .u8(d.quality)
                .u8(d.plus)
                .u8(d.element)
                .u16(d.tier)
                .u8(lines.len() as u8),
            |w, l| {
                w.u8(l.stat.code())
                    .str(l.stat.name())
                    .u32(l.base)
                    .u32(l.plus)
            },
        )
        .into_bytes()
}

pub mod client {
    use super::*;

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct DetailRow {
        pub place: u8,
        pub slot: u8,
        pub item_id: u32,
        pub name: String,
        pub quality: u8,
        pub plus: u8,
        pub element: u8,
        pub tier: u16,
        /// `(mã chỉ số, tên, gốc, cường hoá)`.
        pub lines: Vec<(u8, String, u32, u32)>,
    }

    pub fn item_detail(place: u8, slot: u8) -> Vec<u8> {
        vec![place, slot]
    }

    pub fn read_item_detail(payload: &[u8]) -> Option<DetailRow> {
        let mut rd = Reader::new(payload);
        let mut row = DetailRow {
            place: rd.u8()?,
            slot: rd.u8()?,
            item_id: rd.u32()?,
            name: rd.str()?,
            quality: rd.u8()?,
            plus: rd.u8()?,
            element: rd.u8()?,
            tier: rd.u16()?,
            lines: Vec::new(),
        };
        for _ in 0..rd.u8()? {
            row.lines.push((rd.u8()?, rd.str()?, rd.u32()?, rd.u32()?));
        }
        rd.done().then_some(row)
    }
}
