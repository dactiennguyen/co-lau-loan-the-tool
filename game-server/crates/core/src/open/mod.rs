//! Đập trứng, mở rương: trả phí, mất một món, nhận đúng một phần quà theo bảng. Luật: docs/rules/open.md

mod config;

pub use config::*;

use crate::data::Catalog;
use crate::items::{self, Grant};
use crate::model::Player;
use crate::quests::Outcome;
use crate::wallet::{self, amount_text, Currency};

/// Game gốc: "cần 3 ô trống" trong mô tả trứng.
pub const FREE_SLOTS: usize = 3;
pub const NEED_ROOM: &str = "Cần ít nhất 3 ô trống trong hành trang để đập trứng";
pub const NO_ITEM: &str = "Ô này không có đồ";

/// Kết quả một lần đập; tiền thì `gift` là mã tiền (40–42).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Opened {
    pub item: u32,
    pub gift: u32,
    pub qty: u32,
    pub fee: u64,
    pub currency: Currency,
}

pub fn def(cat: &Catalog, item_id: u32) -> Option<&OpenDef> {
    cat.opens.iter().find(|o| o.item == item_id)
}

/// `dice.0` chọn phần quà theo weight, `dice.1` chọn số lượng.
pub fn pick(o: &OpenDef, dice: (u64, u64)) -> (&OpenGift, u32) {
    let mut left = dice.0 % o.total_weight().max(1);
    let g = o
        .gifts
        .iter()
        .find(|g| {
            let hit = left < g.weight as u64;
            left = left.saturating_sub(g.weight as u64);
            hit
        })
        .unwrap_or(&o.gifts[0]);
    let span = (g.max - g.min) as u64 + 1;
    (g, g.min + (dice.1 % span) as u32)
}

fn lacking(cur: Currency) -> String {
    format!("Bạn không đủ {} để đập trứng", cur.name())
}

pub fn open(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    dice: (u64, u64),
    out: &mut Outcome,
) -> Result<Opened, String> {
    let it = items::at(&p.bag, slot).ok_or(NO_ITEM)?;
    let name = cat.item_name(it.item_id);
    let o = def(cat, it.item_id).ok_or(format!("{name} không mở được"))?;
    if items::free_slots(&p.bag, items::capacity(&p.character)) < FREE_SLOTS {
        return Err(NEED_ROOM.into());
    }
    let cur = o.currency();
    if wallet::balance(&p.character, cur) < o.fee {
        return Err(lacking(cur));
    }
    let (g, qty) = pick(o, dice);
    items::take_at(&mut p.bag, slot, 1).ok_or(NO_ITEM)?;
    wallet::pay(&mut p.character, cur, o.fee)?;
    if let Some(money) = Currency::of_item(g.item) {
        if !wallet::fits(&p.character, money, qty as u64) {
            return Err(wallet::over_cap(money));
        }
        wallet::gain(&mut p.character, money, qty as u64);
        out.notices.push(format!(
            "Bạn vừa nhận được {} {}",
            amount_text(qty as u64),
            money.name()
        ));
    } else {
        let grant = Grant::locked(g.item, qty.min(u16::MAX as u32) as u16);
        if !items::give(cat, p, &[grant]) {
            return Err(NEED_ROOM.into());
        }
        out.notices
            .push(format!("Bạn vừa nhận được {qty} {}", cat.item_name(g.item)));
    }
    out.notices.push(format!(
        "Đập {name} thành công, trừ {} {}",
        amount_text(o.fee),
        cur.name()
    ));
    out.bag_changed = true;
    out.character_changed = true;
    Ok(Opened {
        item: it.item_id,
        gift: g.item,
        qty,
        fee: o.fee,
        currency: cur,
    })
}

#[cfg(test)]
mod tests;
