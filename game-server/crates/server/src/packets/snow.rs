//! Gói Sự kiện Noel (README.md, bảng giao thức; docs/rules/snow.md#gói).

use game_core::data::Catalog;
use game_core::model::Snow;
use game_core::snow::{self, CraftLimit, SnowRules};
use game_core::spend::Row;
use game_core::wallet::Currency;

use crate::prelude::*;

/// Việc của gói Snow (c2s).
pub(crate) mod op {
    pub const INFO: u8 = 0;
    pub const CRAFT: u8 = 1;
    pub const FREE: u8 = 2;
    pub const BUY: u8 = 3;
    pub const BUILD: u8 = 4;
    pub const CLAIM: u8 = 5;
    pub const RANKING: u8 = 6;
}

/// SnowRanking: `u8 n, n × {u32 hạng, u64 mã, str tên, u32 khối, u64 lúc đắp lần cuối}, u32 hạng của mình (0 chưa có tên), u32
/// khối, u64 lúc` (như RankingList, không có byte tab).
pub(crate) fn ranking_body(
    rows: &[game_core::ranking::Row],
    mine: &game_core::ranking::Mine,
) -> Vec<u8> {
    let rows = &rows[..rows.len().min(u8::MAX as usize)];
    rows.iter()
        .fold(Writer::new().u8(rows.len() as u8), |w, r| {
            w.u32(r.rank)
                .u64(r.id as u64)
                .str(&r.name)
                .u32(r.value)
                .u64(r.at)
        })
        .u32(mine.rank)
        .u32(mine.value)
        .u64(mine.at)
        .into_bytes()
}

/// SnowLimits: `u8 n, n × {u32 mã hộp, u32 đã chế, u32 tối đa cả đợt}`.
pub(crate) fn limits_body(list: &[CraftLimit]) -> Vec<u8> {
    let list = &list[..list.len().min(u8::MAX as usize)];
    list.iter()
        .fold(Writer::new().u8(list.len() as u8), |w, l| {
            w.u32(l.item).u32(l.crafted).u32(l.max)
        })
        .into_bytes()
}

/// SnowInfo của một nhân vật lúc `now`; `tab`: thẻ cửa sổ cần mở (0 chỉ cập nhật). `u8 trạng thái (0 tắt: hết gói, 1 đang
/// diễn ra, 2 ngày thu dọn), u8 thẻ, str tên, u64 hết sự kiện, u64 hết thu dọn (ms Unix)`, rồi **NPC** `u32 mã, str tên, u16 bản
/// đồ, u16 x, u16 y` (chỗ chân như gói Map), `u8 số ô mỗi bên quái không vào gần`, **Hoa Tuyết** `u32 mã (0 không có), str
/// tên, u32 số phát hôm nay (0 không phát), u8 đã nhận, u64 giá, u8 tiền, u32 còn mua được hôm nay`, **công thức** `u8 n, n ×
/// {u32 hộp, str tên, u64 phí, u8 tiền, u8 m, m × {u32 mã, str tên, u32 số}}`, **Khối Tuyết** `u32 mã, str tên, u32 đã đắp, u32
/// mốc cuối`, `u32 hộp đã mở`, **mốc hộp** `u8 g, g × {u32 hộp (0 mọi hộp), u32 số hộp đó đã mở, bảng}`, rồi bảng mốc đắp;
/// mỗi bảng `u8 n, n × {u32 mã, u32 số cần, u8 trạng thái, u8 m, m × thẻ}` như SpendInfo.
pub(crate) fn info_body(cat: &Catalog, r: &SnowRules, s: &Snow, now: u64, tab: u8) -> Vec<u8> {
    let Some(v) = snow::view(r, s, now) else {
        return off_body();
    };
    let name = |id: u32| crate::text::item_name(cat, id);
    let (x, y) = r.npc.feet();
    let t = &r.token;
    let w = Writer::new()
        .u8(if v.running { 1 } else { 2 })
        .u8(tab)
        .str(&r.name)
        .u64(r.event_end)
        .u64(r.close_at())
        .u32(r.npc.id)
        .str(&r.npc.name)
        .u16(r.npc.map)
        .u16(x)
        .u16(y)
        .u8(r.mob_gap)
        .u32(t.item)
        .str(&if t.item == 0 {
            String::new()
        } else {
            name(t.item)
        })
        .u32(t.free)
        .u8(v.own.free_taken as u8)
        .u64(t.price)
        .u8(t.currency() as u8)
        .u32(t.buy_per_day.saturating_sub(v.own.bought));
    let recipes = &r.recipes[..r.recipes.len().min(u8::MAX as usize)];
    let w = recipes.iter().fold(w.u8(recipes.len() as u8), |w, x| {
        let w = w
            .u32(x.item)
            .str(&name(x.item))
            .u64(x.fee)
            .u8(x.currency() as u8)
            .u8(x.materials.len().min(u8::MAX as usize) as u8);
        x.materials
            .iter()
            .take(u8::MAX as usize)
            .fold(w, |w, m| w.u32(m.item).str(&name(m.item)).u32(m.qty))
    });
    let w = w
        .u32(r.snow_item)
        .str(&name(r.snow_item))
        .u32(v.own.built)
        .u32(r.build_top())
        .u32(v.own.boxes);
    let tables = v.box_tables();
    let tables = &tables[..tables.len().min(u8::MAX as usize)];
    let w = tables.iter().fold(w.u8(tables.len() as u8), |w, t| {
        milestones(
            cat,
            w.u32(t.item).u32(t.opened.min(u32::MAX as u64) as u32),
            &t.rows,
        )
    });
    milestones(cat, w, &v.rows[1]).into_bytes()
}

fn milestones(cat: &Catalog, w: Writer, rows: &[Row]) -> Writer {
    let rows = &rows[..rows.len().min(u8::MAX as usize)];
    rows.iter().fold(w.u8(rows.len() as u8), |w, r| {
        let m = r.milestone;
        let items = &m.items[..m.items.len().min(u8::MAX as usize)];
        let w = w.u32(m.id).u32(m.need).u8(r.status).u8(items.len() as u8);
        items.iter().fold(w, |w, it| {
            let money = Currency::of_item(it.item).is_some();
            w.u32(it.item)
                .str(&crate::text::item_name(cat, it.item))
                .u32(it.qty)
                .u8((it.locked && !money) as u8)
        })
    })
}

/// SnowInfo khi sự kiện không mở: client bỏ NPC và đóng cửa sổ.
pub(crate) fn off_body() -> Vec<u8> {
    vec![0]
}

pub mod client {
    use super::*;
    pub use crate::packets::spend::client::SpendRow as SnowRow;

    /// Một bảng mốc hộp: hộp (0 mọi hộp), số đã mở, các mốc.
    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct SnowBoxTable {
        pub item: u32,
        pub opened: u32,
        pub rows: Vec<SnowRow>,
    }

    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct SnowRecipe {
        pub item: u32,
        pub name: String,
        pub fee: u64,
        pub currency: u8,
        /// `(mã, tên, số)`.
        pub materials: Vec<(u32, String, u32)>,
    }

    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct SnowInfo {
        pub state: u8,
        pub tab: u8,
        pub name: String,
        pub end: u64,
        pub close: u64,
        /// `(mã, tên, bản đồ, x, y)`.
        pub npc: (u32, String, u16, u16, u16),
        pub mob_gap: u8,
        pub token: u32,
        pub token_name: String,
        pub free: u32,
        pub free_taken: bool,
        pub price: u64,
        pub currency: u8,
        pub buy_left: u32,
        pub recipes: Vec<SnowRecipe>,
        pub snow: u32,
        pub snow_name: String,
        pub built: u32,
        pub build_top: u32,
        pub boxes: u32,
        pub box_tables: Vec<SnowBoxTable>,
        pub build_rows: Vec<SnowRow>,
    }

    pub fn ask() -> Vec<u8> {
        vec![op::INFO]
    }

    pub fn craft(item: u32, qty: u16) -> Vec<u8> {
        Writer::new().u8(op::CRAFT).u32(item).u16(qty).into_bytes()
    }

    pub fn free() -> Vec<u8> {
        vec![op::FREE]
    }

    pub fn buy(qty: u16) -> Vec<u8> {
        Writer::new().u8(op::BUY).u16(qty).into_bytes()
    }

    pub fn build(qty: u16) -> Vec<u8> {
        Writer::new().u8(op::BUILD).u16(qty).into_bytes()
    }

    /// `track`: 0 hộp đã mở, 1 khối đã đắp; `id` 0 là mọi mốc nhận được.
    pub fn claim(track: u8, id: u32) -> Vec<u8> {
        Writer::new().u8(op::CLAIM).u8(track).u32(id).into_bytes()
    }

    fn rows(rd: &mut Reader) -> Option<Vec<SnowRow>> {
        rd.list_u8(|rd| {
            Some(SnowRow {
                id: rd.u32()?,
                need: rd.u32()?,
                status: rd.u8()?,
                items: rd.list_u8(|rd| Some((rd.u32()?, rd.str()?, rd.u32()?, rd.u8()? != 0)))?,
            })
        })
    }

    pub fn snow_info(payload: &[u8]) -> Option<SnowInfo> {
        let mut rd = Reader::new(payload);
        let state = rd.u8()?;
        if state == 0 {
            return rd.done().then(SnowInfo::default);
        }
        let i = SnowInfo {
            state,
            tab: rd.u8()?,
            name: rd.str()?,
            end: rd.u64()?,
            close: rd.u64()?,
            npc: (rd.u32()?, rd.str()?, rd.u16()?, rd.u16()?, rd.u16()?),
            mob_gap: rd.u8()?,
            token: rd.u32()?,
            token_name: rd.str()?,
            free: rd.u32()?,
            free_taken: rd.u8()? != 0,
            price: rd.u64()?,
            currency: rd.u8()?,
            buy_left: rd.u32()?,
            recipes: rd.list_u8(|rd| {
                Some(SnowRecipe {
                    item: rd.u32()?,
                    name: rd.str()?,
                    fee: rd.u64()?,
                    currency: rd.u8()?,
                    materials: rd.list_u8(|rd| Some((rd.u32()?, rd.str()?, rd.u32()?)))?,
                })
            })?,
            snow: rd.u32()?,
            snow_name: rd.str()?,
            built: rd.u32()?,
            build_top: rd.u32()?,
            boxes: rd.u32()?,
            box_tables: rd.list_u8(|rd| {
                Some(SnowBoxTable {
                    item: rd.u32()?,
                    opened: rd.u32()?,
                    rows: rows(rd)?,
                })
            })?,
            build_rows: rows(&mut rd)?,
        };
        rd.done().then_some(i)
    }

    /// SnowLimits: `(mã hộp, đã chế, tối đa)`.
    pub fn snow_limits(payload: &[u8]) -> Option<Vec<(u32, u32, u32)>> {
        let mut rd = Reader::new(payload);
        let list = rd.list_u8(|rd| Some((rd.u32()?, rd.u32()?, rd.u32()?)))?;
        rd.done().then_some(list)
    }

    pub fn ranking() -> Vec<u8> {
        vec![op::RANKING]
    }

    /// SnowRanking: các dòng và dòng của mình.
    pub fn snow_ranking(
        payload: &[u8],
    ) -> Option<(Vec<game_core::ranking::Row>, game_core::ranking::Mine)> {
        let mut rd = Reader::new(payload);
        let rows = rd.list_u8(|rd| {
            Some(game_core::ranking::Row {
                rank: rd.u32()?,
                id: rd.u64()? as i64,
                name: rd.str()?,
                value: rd.u32()?,
                at: rd.u64()?,
            })
        })?;
        let mine = game_core::ranking::Mine {
            rank: rd.u32()?,
            value: rd.u32()?,
            at: rd.u64()?,
        };
        rd.done().then_some((rows, mine))
    }
}
