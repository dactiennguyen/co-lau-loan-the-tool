//! Gói chỉ số một món (README.md, bảng giao thức; `docs/rules/items.md#chỉ-số-riêng-từng-món`).

use game_core::data::Catalog;
use game_core::gear::{Bonus, Detail};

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

/// GearBonus: `u8 nơi, u8 ô, u8 hệ, u16 % đúng hệ, u8 đúng hệ nhân vật (0/1), u8 số món của bộ (0: không tính vào bộ),
/// u16 % tấn công của bộ, u16 % HP của bộ, u8 số món cùng hệ đang mặc, u8 bộ đang chạy (0/1)`.
pub(crate) fn bonus_body(b: &Bonus) -> Vec<u8> {
    Writer::new()
        .u8(b.place)
        .u8(b.slot)
        .u8(b.element)
        .u16(b.match_percent.min(u16::MAX as u32) as u16)
        .u8(b.match_active as u8)
        .u8(b.set_need)
        .u16(b.set_attack_percent.min(u16::MAX as u32) as u16)
        .u16(b.set_hp_percent.min(u16::MAX as u32) as u16)
        .u8(b.set_count)
        .u8(b.set_active as u8)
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

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct BonusRow {
        pub place: u8,
        pub slot: u8,
        pub element: u8,
        pub match_percent: u16,
        pub match_active: bool,
        pub set_need: u8,
        pub set_attack_percent: u16,
        pub set_hp_percent: u16,
        pub set_count: u8,
        pub set_active: bool,
    }

    pub fn read_gear_bonus(payload: &[u8]) -> Option<BonusRow> {
        let mut rd = Reader::new(payload);
        let row = BonusRow {
            place: rd.u8()?,
            slot: rd.u8()?,
            element: rd.u8()?,
            match_percent: rd.u16()?,
            match_active: rd.u8()? == 1,
            set_need: rd.u8()?,
            set_attack_percent: rd.u16()?,
            set_hp_percent: rd.u16()?,
            set_count: rd.u8()?,
            set_active: rd.u8()? == 1,
        };
        rd.done().then_some(row)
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
