//! Gói Pháp sư, Đổi Kim, cửa hàng (README.md, bảng giao thức).

use game_core::common::Date;
use game_core::model::ShopWeek;
use game_core::shops::{self, Exchange, ShopsNotice};
use game_core::smith::{Done, Job, Quote};

use crate::packets::character::{bag_item, traits_and_stats};
use crate::prelude::*;

/// `week`, `today`: lượt mua tuần của người mở (số còn mua được của dòng giới hạn tuần).
pub(crate) fn shop_body(cat: &Catalog, npc: u32, week: &ShopWeek, today: Date) -> Vec<u8> {
    let name = cat.npc(npc).map_or("", |n| n.name.as_str());
    let list = shops::of_npc(cat, npc);
    let mut w = Writer::new().u32(npc).str(name).u8(list.len() as u8);
    for s in &list {
        let shop_name = match &s.name {
            Some(n) => n.clone(),
            None => crate::text::tr(&ShopsNotice::NpcShopName),
        };
        w = w
            .u16(s.id)
            .str(&shop_name)
            .u32(s.pay_item)
            .u16(s.rows.len() as u16);
        for r in &s.rows {
            let sell = cat.item(r.item).map_or(0, |i| i.sell);
            w = w
                .u32(r.slot)
                .u32(r.item)
                .str(&cat.item_name(r.item))
                .u8(r.pay.wire_id())
                .u64(r.price)
                .u64(sell);
        }
        // Như đuôi `i32 n; n × (i16 còn, i16 giới hạn)` của s2c/1190 game gốc (DS1); 0 khi không có dòng giới hạn.
        let left = shops::week_left(s, week, today);
        w = left
            .iter()
            .fold(w.u16(left.len() as u16), |w, &(l, m)| w.u16(l).u16(m));
    }
    w.into_bytes()
}

/// `q`: báo giá đã dịch (`handlers::smith` dịch các dòng của core rồi nối bằng `\n`).
pub(crate) fn quote_body(cat: &Catalog, job: Job, q: &Quote<String>) -> Vec<u8> {
    let w = Writer::new()
        .u8(job as u8)
        .u8(q.ready as u8)
        .str(&q.text)
        .u8(q.rate.min(100) as u8)
        .u64(q.fee)
        .u8(q.fee_currency as u8)
        .u64(q.kim)
        .u8(q.preview.len() as u8);
    let w = q.preview.iter().fold(w, |w, g| {
        let w = w.u32(g.item_id).str(&cat.item_name(g.item_id)).u16(g.qty);
        traits_and_stats(cat, w, g)
    });
    // Lựa chọn (Tẩy Linh có Định Linh Phù) chỉ gửi khi có: client cũ không đọc phần này, mà cũng không đặt được hai vật phẩm
    // vào cửa sổ Tẩy Linh nên không bao giờ nhận.
    if q.choices.is_empty() {
        return w.into_bytes();
    }
    q.choices
        .iter()
        .fold(w.u8(q.choices.len() as u8), |w, c| w.str(c))
        .into_bytes()
}

/// SmithCharmLimits: `u8 n, n × {u32 mã bùa, u8 số bùa nhiều nhất}`.
pub(crate) fn charm_limits_body(limits: &[(u32, u8)]) -> Vec<u8> {
    limits
        .iter()
        .fold(Writer::new().u8(limits.len() as u8), |w, &(item, max)| {
            w.u32(item).u8(max)
        })
        .into_bytes()
}

/// `d`: kết quả đã dịch.
pub(crate) fn result_body(cat: &Catalog, job: Job, d: &Done<String>) -> Vec<u8> {
    let w = Writer::new()
        .u8(job as u8)
        .u8(d.success as u8)
        .str(&d.text)
        .u8(d.items.len() as u8);
    d.items
        .iter()
        .fold(w, |w, it| bag_item(cat, w.u8(it.slot), it))
        .into_bytes()
}

pub(crate) fn kim_menu_body(cat: &Catalog, npc: u32, menu: &[Exchange]) -> Vec<u8> {
    let name = cat.npc(npc).map_or("", |n| n.name.as_str());
    menu.iter()
        .fold(
            Writer::new()
                .u32(npc)
                .str(name)
                .str(&crate::text::tr(&ShopsNotice::ExchangeText))
                .u8(menu.len() as u8),
            |w, e| {
                w.u8(e.option)
                    .str(&crate::text::tr(&e.label))
                    .u64(e.kim)
                    .u8(e.currency as u8)
                    .u64(e.amount)
            },
        )
        .into_bytes()
}

pub mod client {
    use crate::packets::character::client::{read_bag_item as read_item, BagRow};
    use game_protocol::{Reader, Writer};

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct ShopRowInfo {
        pub slot: u32,
        pub item: u32,
        pub name: String,
        pub currency: u8,
        pub price: u64,
        pub sell: u64,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct ShopTab {
        pub id: u16,
        pub name: String,
        /// Vật phẩm làm tiền (0: không).
        pub pay_item: u32,
        pub rows: Vec<ShopRowInfo>,
        /// (còn mua được, giới hạn tuần) theo dòng; rỗng khi không có dòng giới hạn.
        pub left: Vec<(u16, u16)>,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct ShopList {
        pub npc: u32,
        pub name: String,
        pub shops: Vec<ShopTab>,
    }

    pub fn shop(payload: &[u8]) -> Option<ShopList> {
        let mut rd = Reader::new(payload);
        let (npc, name) = (rd.u32()?, rd.str()?);
        let shops = (0..rd.u8()?)
            .map(|_| {
                let (id, name, pay_item) = (rd.u16()?, rd.str()?, rd.u32()?);
                let rows = (0..rd.u16()?)
                    .map(|_| {
                        Some(ShopRowInfo {
                            slot: rd.u32()?,
                            item: rd.u32()?,
                            name: rd.str()?,
                            currency: rd.u8()?,
                            price: rd.u64()?,
                            sell: rd.u64()?,
                        })
                    })
                    .collect::<Option<Vec<_>>>()?;
                let left = (0..rd.u16()?)
                    .map(|_| Some((rd.u16()?, rd.u16()?)))
                    .collect::<Option<Vec<_>>>()?;
                Some(ShopTab {
                    id,
                    name,
                    pay_item,
                    rows,
                    left,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(ShopList { npc, name, shops })
    }

    /// OpenShop: mã NPC.
    pub fn open_shop(npc: u32) -> Vec<u8> {
        Writer::new().u32(npc).into_bytes()
    }

    pub fn buy(npc: u32, shop: u16, slot: u32, qty: u16) -> Vec<u8> {
        Writer::new()
            .u32(npc)
            .u16(shop)
            .u32(slot)
            .u16(qty)
            .into_bytes()
    }

    fn stones(w: Writer, stones: &[(u8, u16)]) -> Writer {
        stones
            .iter()
            .fold(w.u8(stones.len() as u8), |w, &(s, n)| w.u8(s).u16(n))
    }

    /// SmithUpgrade: `start` false là hỏi giá; `charm` None là không có bùa (255).
    pub fn smith_upgrade(
        start: bool,
        careful: bool,
        item: u8,
        charm: Option<u8>,
        stone_slots: &[(u8, u16)],
    ) -> Vec<u8> {
        let w = Writer::new()
            .u8(start as u8)
            .u8(careful as u8)
            .u8(item)
            .u8(charm.unwrap_or(u8::MAX));
        stones(w, stone_slots).into_bytes()
    }

    /// SmithFuse: `xu_mode` là cửa sổ [Xu] (false là [Xu khóa]).
    pub fn smith_fuse(start: bool, xu_mode: bool, stone_slots: &[(u8, u16)]) -> Vec<u8> {
        stones(Writer::new().u8(start as u8).u8(xu_mode as u8), stone_slots).into_bytes()
    }

    /// Ghép bùa: `(ô, số bùa)`.
    pub fn smith_charm(start: bool, picks: &[(u8, u16)]) -> Vec<u8> {
        stones(Writer::new().u8(start as u8), picks).into_bytes()
    }

    pub fn smith_split(start: bool, item: u8) -> Vec<u8> {
        Writer::new().u8(start as u8).u8(item).into_bytes()
    }

    pub fn smith_transmute(start: bool, source: u8, target: u8, item: u8) -> Vec<u8> {
        Writer::new()
            .u8(start as u8)
            .u8(source)
            .u8(target)
            .u8(item)
            .into_bytes()
    }

    /// SmithReelement 116, SmithRingMerge 117, SmithGearWash 124: `u8 việc, u8 n, n × u8 ô`.
    pub fn smith_slots(start: bool, slots: &[u8]) -> Vec<u8> {
        slots
            .iter()
            .fold(
                Writer::new().u8(start as u8).u8(slots.len() as u8),
                |w, &s| w.u8(s),
            )
            .into_bytes()
    }

    /// SmithSpirit 118: `u8 việc, u8 loại, u8 n, n × u8 ô` (+ `u8 dòng giữ lại` của Tẩy Linh có Định Linh Phù).
    pub fn smith_spirit(start: bool, job: u8, slots: &[u8], keep: Option<u8>) -> Vec<u8> {
        let w = slots.iter().fold(
            Writer::new().u8(start as u8).u8(job).u8(slots.len() as u8),
            |w, &s| w.u8(s),
        );
        match keep {
            Some(k) => w.u8(k),
            None => w,
        }
        .into_bytes()
    }

    pub fn kim_menu(npc: u32) -> Vec<u8> {
        Writer::new().u32(npc).into_bytes()
    }

    pub fn kim_exchange(npc: u32, option: u8) -> Vec<u8> {
        Writer::new().u32(npc).u8(option).into_bytes()
    }

    /// Món xem trước có `slot` 0.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct QuoteInfo {
        pub job: u8,
        pub ready: bool,
        pub text: String,
        pub rate: u8,
        pub fee: u64,
        pub fee_currency: u8,
        pub kim: u64,
        pub preview: Vec<BagRow>,
        /// Lựa chọn (Tẩy Linh có Định Linh Phù); gói không có phần này là rỗng.
        pub choices: Vec<String>,
    }

    pub fn read_smith_quote(payload: &[u8]) -> Option<QuoteInfo> {
        let mut rd = Reader::new(payload);
        let q = QuoteInfo {
            job: rd.u8()?,
            ready: rd.u8()? != 0,
            text: rd.str()?,
            rate: rd.u8()?,
            fee: rd.u64()?,
            fee_currency: rd.u8()?,
            kim: rd.u64()?,
            preview: rd.list_u8(|rd| read_item(rd, 0))?,
            choices: Vec::new(),
        };
        let mut q = q;
        if !rd.done() {
            q.choices = rd.list_u8(|rd| rd.str())?;
        }
        rd.done().then_some(q)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct ResultInfo {
        pub job: u8,
        pub success: bool,
        pub text: String,
        pub items: Vec<BagRow>,
    }

    pub fn read_smith_result(payload: &[u8]) -> Option<ResultInfo> {
        let mut rd = Reader::new(payload);
        let r = ResultInfo {
            job: rd.u8()?,
            success: rd.u8()? != 0,
            text: rd.str()?,
            items: rd.list_u8(|rd| {
                let slot = rd.u8()?;
                read_item(rd, slot)
            })?,
        };
        rd.done().then_some(r)
    }

    /// KimMenu: lựa chọn là `(số chọn, chữ, Kim, loại tiền nhận, số nhận)`.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct KimMenuInfo {
        pub npc: u32,
        pub name: String,
        pub text: String,
        pub options: Vec<(u8, String, u64, u8, u64)>,
    }

    pub fn read_kim_menu(payload: &[u8]) -> Option<KimMenuInfo> {
        let mut rd = Reader::new(payload);
        let m = KimMenuInfo {
            npc: rd.u32()?,
            name: rd.str()?,
            text: rd.str()?,
            options: rd
                .list_u8(|rd| Some((rd.u8()?, rd.str()?, rd.u64()?, rd.u8()?, rd.u64()?)))?,
        };
        rd.done().then_some(m)
    }
}
