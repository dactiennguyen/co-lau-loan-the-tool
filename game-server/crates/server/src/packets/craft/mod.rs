//! Gói Chế tạo (README.md, bảng giao thức; `docs/rules/craft.md`).

use game_core::craft::{CraftDef, Crafted};
use game_core::data::Catalog;

use crate::prelude::*;

/// CraftList: `u16 n`, mỗi công thức `u16 mã, u8 nhóm, str tên, u16 cấp cần, u8 tỉ lệ %, u64 Xu, u8 trả Xu khóa hoặc Xu,
/// u8 k, k × {u32 mã, str tên, u16 số}, u32 món ra (0: trang bị ngẫu nhiên), u8 ô trang bị (255: không), u16 cấp món
/// ra, u16 số món ra`.
pub(crate) fn list_body(cat: &Catalog, list: &[CraftDef]) -> Vec<u8> {
    let list = &list[..list.len().min(u16::MAX as usize)];
    list.iter()
        .fold(Writer::new().u16(list.len() as u16), |w, c| {
            let inputs = &c.inputs[..c.inputs.len().min(u8::MAX as usize)];
            let w = inputs.iter().fold(
                w.u16(c.id)
                    .u8(c.group)
                    .str(&c.name)
                    .u16(c.level)
                    .u8(c.rate)
                    .u64(c.xu)
                    .u8(c.xu_khoa as u8)
                    .u8(inputs.len() as u8),
                |w, &(id, q)| w.u32(id).str(&cat.item_name(id)).u16(q),
            );
            w.u32(c.output.item)
                .u8(c.output.slot.map_or(u8::MAX, |s| s.index()))
                .u16(c.output.level)
                .u16(c.output.qty)
        })
        .into_bytes()
}

/// CraftResult: `u16 mã, u16 số lần, u16 thành công, u8 n, n × u32 món nhận` (mỗi mã một lần).
pub(crate) fn result_body(c: &Crafted) -> Vec<u8> {
    let items = &c.items[..c.items.len().min(u8::MAX as usize)];
    items
        .iter()
        .fold(
            Writer::new()
                .u16(c.id)
                .u16(c.times)
                .u16(c.successes)
                .u8(items.len() as u8),
            |w, &id| w.u32(id),
        )
        .into_bytes()
}

pub mod client {
    use super::*;

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct RecipeRow {
        pub id: u16,
        pub group: u8,
        pub name: String,
        pub level: u16,
        pub rate: u8,
        pub xu: u64,
        /// Phí trả bằng Xu khóa hoặc Xu (Bậc I).
        pub xu_khoa: bool,
        /// `(mã, tên, số)`.
        pub inputs: Vec<(u32, String, u16)>,
        pub item: u32,
        pub slot: u8,
        pub out_level: u16,
        pub qty: u16,
    }

    pub fn craft(id: u16, times: u16) -> Vec<u8> {
        Writer::new().u16(id).u16(times).into_bytes()
    }

    pub fn read_craft_list(payload: &[u8]) -> Option<Vec<RecipeRow>> {
        let mut rd = Reader::new(payload);
        let mut out = Vec::new();
        for _ in 0..rd.u16()? {
            let (id, group, name, level, rate, xu, xu_khoa) = (
                rd.u16()?,
                rd.u8()?,
                rd.str()?,
                rd.u16()?,
                rd.u8()?,
                rd.u64()?,
                rd.u8()? != 0,
            );
            let inputs = (0..rd.u8()?)
                .map(|_| Some((rd.u32()?, rd.str()?, rd.u16()?)))
                .collect::<Option<Vec<_>>>()?;
            out.push(RecipeRow {
                id,
                group,
                name,
                level,
                rate,
                xu,
                xu_khoa,
                inputs,
                item: rd.u32()?,
                slot: rd.u8()?,
                out_level: rd.u16()?,
                qty: rd.u16()?,
            });
        }
        rd.done().then_some(out)
    }

    /// `(mã, số lần, thành công, món nhận)`.
    pub fn read_craft_result(payload: &[u8]) -> Option<(u16, u16, u16, Vec<u32>)> {
        let mut rd = Reader::new(payload);
        let head = (rd.u16()?, rd.u16()?, rd.u16()?);
        let items = (0..rd.u8()?)
            .map(|_| rd.u32())
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((head.0, head.1, head.2, items))
    }
}
