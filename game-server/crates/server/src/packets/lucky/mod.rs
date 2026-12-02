//! Gói Lật hình may mắn (README.md, bảng giao thức; như `c2s/1189` và `s2c/1189` của game gốc, `docs/rules/lucky.md`).

use game_core::data::Catalog;
use game_core::lucky::{Card, Flipped};
use game_core::wallet::Currency;

use crate::prelude::*;

fn card(w: Writer, cat: &Catalog, c: &Card) -> Writer {
    let name =
        Currency::of_item(c.item).map_or_else(|| cat.item_name(c.item), |m| m.name().to_string());
    w.u32(c.item).str(&name).u32(c.qty).u8(c.locked as u8)
}

fn cards(w: Writer, cat: &Catalog, list: &[Card]) -> Writer {
    let list = &list[..list.len().min(u8::MAX as usize)];
    list.iter()
        .fold(w.u8(list.len() as u8), |w, c| card(w, cat, c))
}

/// LuckyResult được: `u8 1, u8 chế độ, u8 ô, u8 n (9), n × thẻ` (lưới của lượt cuối), `u8 m, m × thẻ` (món đã nhận,
/// mỗi lượt một), `str chữ` ("Bạn nhận được: …"). **Thẻ**: `u32 mã vật phẩm (tiền 40–42), str tên, u32 số lượng,
/// u8 khoá`.
pub(crate) fn result_body(cat: &Catalog, f: &Flipped) -> Vec<u8> {
    let w = Writer::new().u8(1).u8(f.mode).u8(f.cell);
    let w = cards(w, cat, &f.board);
    cards(w, cat, &f.rewards).str(&f.text).into_bytes()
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

    fn rows(rd: &mut Reader) -> Option<Vec<CardRow>> {
        (0..rd.u8()?)
            .map(|_| Some((rd.u32()?, rd.str()?, rd.u32()?, rd.u8()? != 0)))
            .collect()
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
