//! Gói Lật hình may mắn (README.md, bảng giao thức; như `c2s/1189` và `s2c/1189` của game gốc, `docs/rules/lucky.md`).

use game_core::data::Catalog;
use game_core::lucky::{Card, EventView, Flipped};
use game_core::wallet::Currency;

use crate::prelude::*;

fn card(w: Writer, cat: &Catalog, c: &Card) -> Writer {
    let name = crate::text::item_name(cat, c.item);
    w.u32(c.item).str(&name).u32(c.qty).u8(c.locked as u8)
}

fn cards(w: Writer, cat: &Catalog, list: &[Card]) -> Writer {
    let list = &list[..list.len().min(u8::MAX as usize)];
    list.iter()
        .fold(w.u8(list.len() as u8), |w, c| card(w, cat, c))
}

/// LuckyResult được: `u8 1, u8 chế độ, u8 ô, u8 n (9), n × thẻ` (lưới của lượt cuối), `u8 m, m × thẻ` (món đã nhận,
/// mỗi lượt một), `str chữ` ("Bạn nhận được: …", rồi mỗi mốc vừa gửi thư một dòng "Đạt mốc N lượt: …" sau `\n`).
/// **Thẻ**: `u32 mã vật phẩm (tiền 40, 42), str tên, u32 số lượng, u8 khoá`.
pub(crate) fn result_body(cat: &Catalog, f: &Flipped) -> Vec<u8> {
    let w = Writer::new().u8(1).u8(f.mode).u8(f.cell);
    let w = cards(w, cat, &f.board);
    let mut text = crate::text::tr(&f.text);
    for m in &f.milestones {
        text.push('\n');
        text.push_str(&crate::text::tr(m));
    }
    cards(w, cat, &f.rewards).str(&text).into_bytes()
}

/// LuckyMilestones (giao thức 16, thưởng mốc lượt lật, project đặt): `u8 trạng thái (0 tắt, 1 chưa bắt đầu, 2 đang diễn
/// ra, 3 đã kết thúc), u64 bắt đầu, u64 kết thúc (ms Unix; 0 khi tắt), u32 đã lật trong đợt, u8 n, n × mốc` theo số
/// lượt tăng dần. **Mốc**: `u32 mã, u32 số lượt cần, u8 đã gửi, u8 m, m × thẻ` (thẻ như LuckyResult; tiền luôn khoá 0).
pub(crate) fn milestones_body(cat: &Catalog, v: &EventView) -> Vec<u8> {
    let w = Writer::new()
        .u8(v.state.id())
        .u64(v.start)
        .u64(v.end)
        .u32(v.flips);
    let rows = &v.rows[..v.rows.len().min(u8::MAX as usize)];
    rows.iter()
        .fold(w.u8(rows.len() as u8), |w, r| {
            let m = r.milestone;
            let items = &m.items[..m.items.len().min(u8::MAX as usize)];
            let w = w
                .u32(m.id)
                .u32(m.need)
                .u8(r.sent as u8)
                .u8(items.len() as u8);
            items.iter().fold(w, |w, it| {
                let money = Currency::of_item(it.item).is_some();
                let c = Card {
                    item: it.item,
                    qty: it.qty,
                    locked: it.locked && !money,
                };
                card(w, cat, &c)
            })
        })
        .into_bytes()
}

/// LuckyResult không được: `u8 0, u8 chế độ, u8 ô, u8 0, u8 0, str lời` (server gửi thêm Notice cùng lời).
pub(crate) fn refused_body(mode: u8, cell: u8, text: &str) -> Vec<u8> {
    Writer::new()
        .u8(0)
        .u8(mode)
        .u8(cell)
        .u8(0)
        .u8(0)
        .str(text)
        .into_bytes()
}

pub mod client {
    use super::*;

    /// Một thẻ đã đọc: `(mã, tên, số lượng, khoá)`.
    pub type CardRow = (u32, String, u32, bool);

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct LuckyResult {
        pub ok: bool,
        pub mode: u8,
        pub cell: u8,
        pub board: Vec<CardRow>,
        pub rewards: Vec<CardRow>,
        pub text: String,
    }

    pub fn lucky_flip(mode: u8, cell: u8) -> Vec<u8> {
        vec![mode, cell]
    }

    /// Một mốc đã đọc của LuckyMilestones.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MilestoneRow {
        pub id: u32,
        pub need: u32,
        pub sent: bool,
        pub items: Vec<CardRow>,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct LuckyMilestones {
        pub state: u8,
        pub start: u64,
        pub end: u64,
        pub flips: u32,
        pub rows: Vec<MilestoneRow>,
    }

    pub fn lucky_milestones(payload: &[u8]) -> Option<LuckyMilestones> {
        let mut rd = Reader::new(payload);
        let (state, start, end, flips) = (rd.u8()?, rd.u64()?, rd.u64()?, rd.u32()?);
        let rows = rd.list_u8(|rd| {
            Some(MilestoneRow {
                id: rd.u32()?,
                need: rd.u32()?,
                sent: rd.u8()? != 0,
                items: rows(rd)?,
            })
        })?;
        rd.done().then_some(LuckyMilestones {
            state,
            start,
            end,
            flips,
            rows,
        })
    }

    fn rows(rd: &mut Reader) -> Option<Vec<CardRow>> {
        rd.list_u8(|rd| Some((rd.u32()?, rd.str()?, rd.u32()?, rd.u8()? != 0)))
    }

    pub fn lucky_result(payload: &[u8]) -> Option<LuckyResult> {
        let mut rd = Reader::new(payload);
        let (ok, mode, cell) = (rd.u8()? != 0, rd.u8()?, rd.u8()?);
        let board = rows(&mut rd)?;
        let rewards = rows(&mut rd)?;
        let text = rd.str()?;
        rd.done().then_some(LuckyResult {
            ok,
            mode,
            cell,
            board,
            rewards,
            text,
        })
    }
}

#[cfg(test)]
mod tests;
