//! Gói của Pháp sư (110–113), Đổi lượng (114–115) và cửa hàng (OpenShop, Buy, gói Shop). Luật ở `crate::smith`,
//! `crate::shops`; bố cục gói ở README.md.
//!
//! Pháp sư không giữ cửa sổ: mỗi gói mang đủ món. `việc` 0 (hỏi giá) trả SmithQuote, không đổi gì; `việc` 1 (bắt
//! đầu) tính lại từ đầu rồi làm, trả SmithResult và các gói đổi (CharacterInfo, BagSlots…), không làm được thì chỉ
//! Notice. Số may rủi lấy từ bộ sinh số của kết nối (`roll`).

use super::*;
use crate::rng::Rng;
use crate::shops::{self, Exchange};
use crate::smith::{self as sm, Done, Job, Quote};

/// Số 0..100 cho một lần bấm Bắt đầu, từ bộ sinh số của kết nối: có seed cố định (test) thì `Rng::new(seed ^ mã kết
/// nối)`, nên test đoán trước được kết quả bằng `smith::roll`.
fn roll(shared: &Shared, conn: &mut Conn) -> u32 {
    let (seed, id) = (shared.seed, conn.id);
    let rng = conn.rng.get_or_insert_with(|| match seed {
        Some(s) => Rng::new(s ^ id),
        None => Rng::from_os(),
    });
    sm::roll(rng)
}

enum Request {
    Upgrade(sm::UpgradeRequest),
    Fuse(sm::FuseRequest),
    Split(u8),
    Transmute(sm::TransmuteRequest),
}

/// `u8 n, n × {u8 ô, u16 số viên}`.
fn read_stones(rd: &mut Reader) -> Option<Vec<(u8, u16)>> {
    (0..rd.u8()?).map(|_| Some((rd.u8()?, rd.u16()?))).collect()
}

/// `(bắt đầu?, yêu cầu)` của gói 110–113; sai bố cục là `None`.
fn parse(op: u16, payload: &[u8]) -> Option<(bool, Request)> {
    let mut rd = Reader::new(payload);
    let start = match rd.u8()? {
        0 => false,
        1 => true,
        _ => return None,
    };
    let req = match op {
        c2s::SMITH_UPGRADE => {
            let careful = rd.u8()? != 0;
            let item = rd.u8()?;
            let charm = Some(rd.u8()?).filter(|&s| s != u8::MAX);
            let stones = read_stones(&mut rd)?;
            Request::Upgrade(sm::UpgradeRequest {
                careful,
                item,
                charm,
                stones,
            })
        }
        c2s::SMITH_FUSE => {
            let xu_mode = rd.u8()? != 0;
            let stones = read_stones(&mut rd)?;
            Request::Fuse(sm::FuseRequest { xu_mode, stones })
        }
        c2s::SMITH_SPLIT => Request::Split(rd.u8()?),
        c2s::SMITH_TRANSMUTE => Request::Transmute(sm::TransmuteRequest {
            source: rd.u8()?,
            target: rd.u8()?,
            item: rd.u8()?,
        }),
        _ => return None,
    };
    rd.done().then_some((start, req))
}

/// Gói 110–115.
pub(super) async fn handle<W>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    op: u16,
    payload: &[u8],
) -> Result<(), String>
where
    W: AsyncWrite + Unpin,
{
    if op == c2s::LUONG_MENU || op == c2s::LUONG_EXCHANGE {
        return luong(w, shared, conn, peer, op, payload).await;
    }
    let Some((start, req)) = parse(op, payload) else {
        return fail(w, &format!("Gói {op} (Pháp sư) sai bố cục")).await;
    };
    let job = match &req {
        Request::Upgrade(_) => Job::Upgrade,
        Request::Fuse(_) => Job::Fuse,
        Request::Split(_) => Job::Split,
        Request::Transmute(_) => Job::Transmute,
    };
    if !start {
        let mut quote = None;
        act(w, shared, conn, peer, |cat, p, _| {
            quote = Some(match &req {
                Request::Upgrade(r) => sm::quote_upgrade(cat, p, r),
                Request::Fuse(r) => sm::quote_fuse(cat, p, r),
                Request::Split(s) => sm::quote_split(cat, p, *s),
                Request::Transmute(r) => sm::quote_transmute(cat, p, r),
            });
            Ok(())
        })
        .await?;
        if let Some(q) = quote {
            send(w, s2c::SMITH_QUOTE, &quote_body(&shared.catalog, job, &q)).await?;
        }
        return Ok(());
    }
    let dice = match job {
        Job::Upgrade | Job::Fuse => roll(shared, conn),
        _ => 0,
    };
    let mut done = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        done = Some(match &req {
            Request::Upgrade(r) => sm::upgrade(cat, p, r, dice, out)?,
            Request::Fuse(r) => sm::fuse(cat, p, r, dice, out)?,
            Request::Split(s) => sm::split(cat, p, *s, out)?,
            Request::Transmute(r) => sm::transmute(cat, p, r, out)?,
        });
        Ok(())
    })
    .await?;
    if let (Some((p, out)), Some(d)) = (r, done) {
        send(w, s2c::SMITH_RESULT, &result_body(&shared.catalog, job, &d)).await?;
        send_outcome(w, &shared.catalog, &p, &out, true).await?;
    }
    Ok(())
}

/// LuongMenu, LuongExchange.
async fn luong<W>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    op: u16,
    payload: &[u8],
) -> Result<(), String>
where
    W: AsyncWrite + Unpin,
{
    let mut rd = Reader::new(payload);
    let npc = rd.u32();
    let option = if op == c2s::LUONG_EXCHANGE {
        rd.u8()
    } else {
        Some(0)
    };
    let (Some(npc), Some(option)) = (npc, option) else {
        return fail(w, "Gói Đổi lượng sai bố cục").await;
    };
    if !rd.done() {
        return fail(w, "Gói Đổi lượng sai bố cục").await;
    }
    if op == c2s::LUONG_EXCHANGE {
        return plain(w, shared, conn, peer, |cat, p, out| {
            shops::exchange(cat, p, npc, option, out)
        })
        .await;
    }
    let mut menu = None;
    act(w, shared, conn, peer, |cat, p, _| {
        menu = Some(shops::exchange_menu(cat, p, npc)?);
        Ok(())
    })
    .await?;
    if let Some(m) = menu {
        send(
            w,
            s2c::LUONG_MENU,
            &luong_menu_body(&shared.catalog, npc, &m),
        )
        .await?;
    }
    Ok(())
}

/// OpenShop (trả Shop) và Buy.
pub(super) async fn shop<W>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    op: u16,
    payload: &[u8],
) -> Result<(), String>
where
    W: AsyncWrite + Unpin,
{
    let mut rd = Reader::new(payload);
    if op == c2s::BUY {
        let (npc, shop_id, slot, qty) = (rd.u32(), rd.u16(), rd.u32(), rd.u16());
        let (Some(npc), Some(shop_id), Some(slot), Some(qty)) = (npc, shop_id, slot, qty) else {
            return fail(w, "Gói Buy sai bố cục").await;
        };
        if !rd.done() {
            return fail(w, "Gói Buy sai bố cục").await;
        }
        return plain(w, shared, conn, peer, |cat, p, out| {
            shops::buy(cat, p, npc, shop_id, slot, qty, out)
        })
        .await;
    }
    let Some(npc) = rd.u32().filter(|_| rd.done()) else {
        return fail(w, "Gói OpenShop sai bố cục").await;
    };
    let mut found = None;
    act(w, shared, conn, peer, |cat, p, _| {
        found = Some(inventory::shop_near(cat, p, npc)?.id);
        Ok(())
    })
    .await?;
    if let Some(id) = found {
        send(w, s2c::SHOP, &shop_body(&shared.catalog, id)).await?;
    }
    Ok(())
}

/// Shop: `u32 mã NPC, str tên NPC, u8 số cửa hàng`; mỗi cửa hàng: `u16 mã, str tên, u16 n`; mỗi dòng: `u32 ô, u32 mã
/// vật phẩm, str tên, u8 loại tiền (0 Xu, 1 Xu khóa, 2 Lượng), u64 giá một món, u64 giá NPC mua lại (0 không mua)`.
fn shop_body(cat: &Catalog, npc: u32) -> Vec<u8> {
    let name = cat.npc(npc).map_or("", |n| n.name.as_str());
    let list = shops::of_npc(cat, npc);
    let mut w = Writer::new().u32(npc).str(name).u8(list.len() as u8);
    for s in &list {
        w = w.u16(s.id).str(&s.name).u16(s.rows.len() as u16);
        for r in &s.rows {
            let sell = cat.item(r.item).map_or(0, |i| i.sell);
            w = w
                .u32(r.slot)
                .u32(r.item)
                .str(&cat.item_name(r.item))
                .u8(r.currency as u8)
                .u64(r.price)
                .u64(sell);
        }
    }
    w.into_bytes()
}

/// SmithQuote: `u8 việc (0 nâng cấp, 1 luyện đá, 2 tách đá, 3 chuyển hoá), u8 sẵn sàng, str chữ, u8 tỉ lệ %, u64 phí,
/// u8 tiền phí (0 Xu, 1 Xu khóa: thiếu thì lấy cả Xu), u64 Lượng, u8 n`, n món sẽ ra: `u32 mã, str tên, u16 số
/// lượng`, rồi thuộc tính riêng (`traits`).
fn quote_body(cat: &Catalog, job: Job, q: &Quote) -> Vec<u8> {
    let w = Writer::new()
        .u8(job as u8)
        .u8(q.ready as u8)
        .str(&q.text)
        .u8(q.rate.min(100) as u8)
        .u64(q.fee)
        .u8(q.fee_currency as u8)
        .u64(q.luong)
        .u8(q.preview.len() as u8);
    q.preview
        .iter()
        .fold(w, |w, g| {
            let w = w.u32(g.item_id).str(&cat.item_name(g.item_id)).u16(g.qty);
            traits(w, g.locked, g.plus, g.element, g.quality)
        })
        .into_bytes()
}

/// SmithResult: `u8 việc, u8 kết quả (1 thành công, 0 thất bại), str chữ, u8 n`, n món sau việc (món vừa nâng, đá
/// nhận được, món nguồn và đích): `u8 ô túi`, rồi như một món của Bag.
fn result_body(cat: &Catalog, job: Job, d: &Done) -> Vec<u8> {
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

/// LuongMenu: `u32 mã NPC, str tên NPC, str lời ("Con muốn đổi gì."), u8 n`; mỗi lựa chọn: `u8 số chọn, str chữ ("50
/// lượng nhận 55.000 Xu khóa"), u64 Lượng, u8 loại tiền nhận, u64 số nhận`.
fn luong_menu_body(cat: &Catalog, npc: u32, menu: &[Exchange]) -> Vec<u8> {
    let name = cat.npc(npc).map_or("", |n| n.name.as_str());
    menu.iter()
        .fold(
            Writer::new()
                .u32(npc)
                .str(name)
                .str(shops::EXCHANGE_TEXT)
                .u8(menu.len() as u8),
            |w, e| {
                w.u8(e.option)
                    .str(&e.label)
                    .u64(e.luong)
                    .u8(e.currency as u8)
                    .u64(e.amount)
            },
        )
        .into_bytes()
}

/// Dựng và đọc gói của Pháp sư, Đổi lượng, cửa hàng (có ở `server::client`).
pub mod client {
    use crate::protocol::{Reader, Writer};
    use crate::server::client::BagRow;

    /// Một dòng hàng của gói Shop.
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
        pub rows: Vec<ShopRowInfo>,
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
                let (id, name) = (rd.u16()?, rd.str()?);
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
                Some(ShopTab { id, name, rows })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(ShopList { npc, name, shops })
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

    pub fn luong_menu(npc: u32) -> Vec<u8> {
        Writer::new().u32(npc).into_bytes()
    }

    pub fn luong_exchange(npc: u32, option: u8) -> Vec<u8> {
        Writer::new().u32(npc).u8(option).into_bytes()
    }

    /// Một món sau `u32 mã`: tên, số lượng, thuộc tính riêng.
    fn read_item(rd: &mut Reader, slot: u8) -> Option<BagRow> {
        Some(BagRow {
            slot,
            item_id: rd.u32()?,
            name: rd.str()?,
            qty: rd.u16()?,
            locked: rd.u8()? != 0,
            plus: rd.u8()?,
            element: rd.u8()?,
            quality: rd.u8()?,
        })
    }

    /// SmithQuote. Món xem trước có `slot` 0.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct QuoteInfo {
        pub job: u8,
        pub ready: bool,
        pub text: String,
        pub rate: u8,
        pub fee: u64,
        pub fee_currency: u8,
        pub luong: u64,
        pub preview: Vec<BagRow>,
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
            luong: rd.u64()?,
            preview: (0..rd.u8()?)
                .map(|_| read_item(&mut rd, 0))
                .collect::<Option<Vec<_>>>()?,
        };
        rd.done().then_some(q)
    }

    /// SmithResult.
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
            items: (0..rd.u8()?)
                .map(|_| {
                    let slot = rd.u8()?;
                    read_item(&mut rd, slot)
                })
                .collect::<Option<Vec<_>>>()?,
        };
        rd.done().then_some(r)
    }

    /// LuongMenu: lựa chọn là `(số chọn, chữ, Lượng, loại tiền nhận, số nhận)`.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct LuongMenuInfo {
        pub npc: u32,
        pub name: String,
        pub text: String,
        pub options: Vec<(u8, String, u64, u8, u64)>,
    }

    pub fn read_luong_menu(payload: &[u8]) -> Option<LuongMenuInfo> {
        let mut rd = Reader::new(payload);
        let m = LuongMenuInfo {
            npc: rd.u32()?,
            name: rd.str()?,
            text: rd.str()?,
            options: (0..rd.u8()?)
                .map(|_| Some((rd.u8()?, rd.str()?, rd.u64()?, rd.u8()?, rd.u64()?)))
                .collect::<Option<Vec<_>>>()?,
        };
        rd.done().then_some(m)
    }
}
