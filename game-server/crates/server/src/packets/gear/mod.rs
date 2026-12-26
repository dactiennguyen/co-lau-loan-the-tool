//! Gói chỉ số một món (README.md, bảng giao thức; `docs/rules/items.md#chỉ-số-riêng-từng-món`).

use game_core::data::Catalog;
use game_core::gear::{Bonus, Detail};

use crate::prelude::*;

/// Dòng dài nhất: một món có tối đa 10 chỉ số, cộng tối đa 6 dòng của bảo thạch khác chỉ số của món.
const LINES_MAX: usize = 16;

/// **Đuôi đá** (giao thức 21, docs/rules/smith.md#bảo-thạch): ngay trước [`stat_lines`] trong mọi bản ghi món, `u8 số lỗ
/// (0–6), u8 số sao (0–10), số lỗ × {u8 loại (0 = lỗ trống, 1–10), u8 cấp}`. Bảo thạch rời, đồ trên đất: `0, 0`.
pub(crate) fn gem_tail(w: Writer, gems: &game_core::model::Gems) -> Writer {
    (0..gems.holes as usize).fold(w.u8(gems.holes).u8(gems.stars), |w, i| {
        let (kind, level) = gems.at(i).unwrap_or((0, 0));
        w.u8(kind).u8(level)
    })
}

/// [`gem_tail`] rồi **chỉ số món** ở cuối mọi bản ghi món (Bag, BagSlots, Equipment, MailContent, MailSentList,
/// MarketPage, GroundList, GroundAdd, SmithQuote, SmithResult, đồ mặc của PlayerInfo): `u8 n, n × {u8 mã chỉ số, u32 giá
/// trị}`. Mã theo bảng `it0` của game gốc ([`game_core::gear::Stat::code`]), giá trị là **tổng** (gốc đã nhân phẩm chất +
/// cường hoá + bảo thạch, rồi nhân % sao: `gear::item_lines`), như `n × {mã; giá trị}` cuối bản ghi món của game gốc. Chỉ
/// số của chính món đó, không cộng thưởng đúng hệ, bộ, và vẫn gửi khi món hỏng. Món không phải trang bị: n = 0.
pub(crate) fn stat_lines(
    cat: &Catalog,
    w: Writer,
    item_id: u32,
    roll: u64,
    quality: u8,
    plus: u8,
    gems: &game_core::model::Gems,
) -> Writer {
    let w = gem_tail(w, gems);
    let lines = game_core::gear::item_lines(cat, item_id, roll, quality, plus, gems);
    let lines = &lines[..lines.len().min(LINES_MAX)];
    lines.iter().fold(w.u8(lines.len() as u8), |w, l| {
        w.u8(l.stat.code()).u32(l.total())
    })
}

/// ItemDetail: `u8 nơi, u8 ô, u32 mã, str tên, u8 phẩm chất, u8 cấp cường hoá, u8 hệ, u16 bậc, u8 n,
/// n × {u8 mã chỉ số (`it0`), str tên chỉ số, u32 gốc, u32 cường hoá}`. Món có bảo thạch, sao: phần đá và % sao nằm
/// chung cột cường hoá (bố cục không đổi ở giao thức 21), nên gốc + cường hoá bằng tổng của bản ghi món.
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
                    .str(&crate::text::tr(&l.stat))
                    .u32(l.base)
                    .u32(l.plus.saturating_add(l.gem))
            },
        )
        .into_bytes()
}

/// GearBonus: `u8 nơi, u8 ô, u8 hệ, u16 % đúng hệ, u8 đúng hệ nhân vật (0/1), u8 số món của bộ (0: không tính vào bộ),
/// u16 % tấn công của bộ, u16 % HP của bộ, u8 số món cùng hệ đang mặc, u8 bộ đang chạy (0/1), u8 n, n × {u8 số món,
/// u16 % tấn công, u16 % HP, u8 số món cùng hệ đang mặc} (mọi bậc món tính vào), u8 số món của bậc đang chạy (0: không)`.
pub(crate) fn bonus_body(b: &Bonus) -> Vec<u8> {
    let w = Writer::new()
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
        .u8(b.tiers.len() as u8);
    b.tiers
        .iter()
        .fold(w, |w, t| {
            w.u8(t.need)
                .u16(t.attack_percent.min(u16::MAX as u32) as u16)
                .u16(t.hp_percent.min(u16::MAX as u32) as u16)
                .u8(t.count)
        })
        .u8(b.active_need)
        .into_bytes()
}

pub mod client {
    use super::*;

    /// Đọc [`gem_tail`] rồi khối chỉ số của [`stat_lines`]: `(mã chỉ số it0, tổng)`; bỏ đuôi đá.
    pub(crate) fn read_stat_lines(rd: &mut Reader) -> Option<Vec<(u8, u32)>> {
        read_gem_tail(rd)?;
        read_lines(rd)
    }

    /// Chỉ khối chỉ số, không có đuôi đá.
    pub(crate) fn read_lines(rd: &mut Reader) -> Option<Vec<(u8, u32)>> {
        rd.list_u8(|rd| Some((rd.u8()?, rd.u32()?)))
    }

    /// Đọc [`gem_tail`].
    pub(crate) fn read_gem_tail(rd: &mut Reader) -> Option<game_core::model::Gems> {
        let holes = rd.u8()?;
        let stars = rd.u8()?;
        if holes > game_core::model::HOLES_MAX {
            return None;
        }
        let mut gems = game_core::model::Gems {
            holes,
            stars,
            ..Default::default()
        };
        for i in 0..holes as usize {
            let (kind, level) = (rd.u8()?, rd.u8()?);
            gems.sockets[i] = if kind == 0 {
                0
            } else {
                game_core::model::Gems::socket(kind, level)
            };
        }
        Some(gems)
    }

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
        /// `(số món, % tấn công, % HP, số món cùng hệ đang mặc)`.
        pub tiers: Vec<(u8, u16, u16, u8)>,
        pub active_need: u8,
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
            tiers: rd.list_u8(|rd| Some((rd.u8()?, rd.u16()?, rd.u16()?, rd.u8()?)))?,
            active_need: rd.u8()?,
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

#[cfg(test)]
mod tests {
    use super::*;
    use crate::packets::character::client::{bag, equipment_rows};
    use crate::packets::character::{bag_body, equipment_body};
    use game_core::gear::{self, Stat};
    use game_core::model::Equipped;

    #[test]
    fn every_item_record_carries_the_same_stats_as_item_detail() {
        let cat = Catalog::builtin();
        let id = cat
            .items
            .iter()
            .find(|i| gear::rollable(&cat, i.id))
            .expect("có món bốc chỉ số")
            .id;
        let p = Player {
            bag: vec![
                BagItem {
                    slot: 5,
                    item_id: id,
                    qty: 1,
                    plus: 3,
                    quality: 2,
                    roll: 4_242,
                    ..Default::default()
                },
                BagItem {
                    slot: 9,
                    item_id: 1,
                    qty: 2,
                    ..Default::default()
                },
            ],
            equipment: vec![Equipped {
                slot: 0,
                item_id: id,
                plus: 3,
                quality: 2,
                roll: 4_242,
                ..Default::default()
            }],
            ..Default::default()
        };
        let d = gear::detail(&cat, &p, gear::BAG, 5).unwrap();
        let want: Vec<(u8, u32)> = d.lines.iter().map(|l| (l.stat.code(), l.total())).collect();
        assert!(!want.is_empty());
        let detail = client::read_item_detail(&detail_body(&cat, &d)).unwrap();
        assert_eq!(
            detail
                .lines
                .iter()
                .map(|l| (l.0, l.2 + l.3))
                .collect::<Vec<_>>(),
            want,
            "ItemDetail"
        );
        let (_, rows) = bag(&bag_body(&cat, 42, &p.bag)).unwrap();
        assert_eq!(rows[0].stats, want, "Bag");
        assert!(rows[1].stats.is_empty(), "món không phải trang bị: n = 0");
        let worn = equipment_rows(&equipment_body(&cat, &p)).unwrap();
        assert_eq!(worn[0].stats, want, "Equipment");
        assert!(want.iter().all(|&(c, _)| Stat::from_code(c).is_some()));
    }
}
