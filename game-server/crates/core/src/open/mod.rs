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

/// Kết quả một lần đập; tiền thì `gift` là mã tiền (40–42). Quà trang bị: `plus`, `element` của món ra (0 với quà khác).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Opened {
    pub item: u32,
    pub gift: u32,
    pub qty: u32,
    pub fee: u64,
    pub currency: Currency,
    pub plus: u8,
    pub element: u8,
}

/// Ba số ngẫu nhiên của một lần đập: chọn phần quà, chọn số lượng (hay món của quà trang bị), mã bốc chỉ số.
pub type Dice = (u64, u64, u64);

pub fn def(cat: &Catalog, item_id: u32) -> Option<&OpenDef> {
    cat.opens.iter().find(|o| o.item == item_id)
}

/// Sử dụng (UseItem) món ở ô `slot` là đập: món có trong `[[open]]` và không có `use`.
pub fn on_use(cat: &Catalog, p: &Player, slot: u8) -> bool {
    items::at(&p.bag, slot).is_some_and(|it| {
        def(cat, it.item_id).is_some()
            && cat.item(it.item_id).is_some_and(|d| d.use_effect.is_none())
    })
}

/// `dice.0` chọn phần quà theo weight, `dice.1` chọn số lượng (quà trang bị luôn 1).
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
    if g.gear.is_some() {
        return (g, 1);
    }
    let span = g.max.saturating_sub(g.min) as u64 + 1;
    (g, g.min + (dice.1 % span) as u32)
}

/// Món của quà trang bị cho nhân vật cấp `level`, giới tính `gender`: bảng theo cấp, lọc giới tính, `dice` bốc đều.
pub fn pick_gear(cat: &Catalog, g: &GearGift, level: u16, gender: u8, dice: u64) -> Option<u32> {
    let pool: Vec<u32> = g
        .pool(level)?
        .items
        .iter()
        .copied()
        .filter(|&id| fits_gender(cat, id, gender))
        .collect();
    (!pool.is_empty()).then(|| pool[(dice % pool.len() as u64) as usize])
}

/// Câu từ chối khi nhân vật thấp cấp hơn món (project đặt, theo câu Chế tạo của game gốc "Cần đạt cấp 51 mới chế tạo
/// được Áo Bậc II").
pub fn low_level(level: u16, name: &str) -> String {
    format!("Cần đạt cấp {level} mới mở được {name}")
}

fn lacking(cur: Currency) -> String {
    format!("Bạn không đủ {} để đập trứng", cur.name())
}

pub fn open(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    dice: Dice,
    out: &mut Outcome,
) -> Result<Opened, String> {
    let it = items::at(&p.bag, slot).ok_or(NO_ITEM)?;
    let name = cat.item_name(it.item_id);
    let o = def(cat, it.item_id).ok_or(format!("{name} không mở được"))?;
    if p.character.level < o.level {
        return Err(low_level(o.level, &name));
    }
    if items::free_slots(&p.bag, items::capacity(&p.character)) < FREE_SLOTS {
        return Err(NEED_ROOM.into());
    }
    let cur = o.currency();
    if wallet::balance(&p.character, cur) < o.fee {
        return Err(lacking(cur));
    }
    let (g, qty) = pick(o, (dice.0, dice.1));
    let mut got = Opened {
        item: it.item_id,
        gift: 0,
        qty,
        fee: o.fee,
        currency: cur,
        plus: 0,
        element: 0,
    };
    if let Some(gear) = &g.gear {
        let c = &p.character;
        let level = c.level;
        let id = pick_gear(cat, gear, level, c.appearance[0], dice.1).ok_or_else(|| {
            let need = gear.pools.first().map_or(o.level, |p| p.min_level);
            low_level(need, &name)
        })?;
        let grant = Grant {
            locked: true,
            plus: gear.plus,
            element: c.element,
            quality: gear.quality,
            roll: if crate::gear::rollable(cat, id) {
                (dice.2 as u32).max(1)
            } else {
                0
            },
            ..Grant::new(id, 1)
        };
        items::take_at(&mut p.bag, slot, 1).ok_or(NO_ITEM)?;
        wallet::pay(&mut p.character, cur, o.fee)?;
        if !items::give(cat, p, &[grant]) {
            return Err(NEED_ROOM.into());
        }
        let plus = if gear.plus > 0 {
            format!(" +{}", gear.plus)
        } else {
            String::new()
        };
        out.notices
            .push(format!("Bạn vừa nhận được 1 {}{plus}", cat.item_name(id)));
        got.gift = id;
        got.plus = gear.plus;
        got.element = grant.element;
        return Ok(finish(o, &name, got, out));
    }
    let gift = g.item.unwrap_or_default();
    got.gift = gift;
    items::take_at(&mut p.bag, slot, 1).ok_or(NO_ITEM)?;
    wallet::pay(&mut p.character, cur, o.fee)?;
    if let Some(money) = Currency::of_item(gift) {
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
        let grant = Grant::locked(gift, qty.min(u16::MAX as u32) as u16);
        if !items::give(cat, p, &[grant]) {
            return Err(NEED_ROOM.into());
        }
        out.notices
            .push(format!("Bạn vừa nhận được {qty} {}", cat.item_name(gift)));
    }
    Ok(finish(o, &name, got, out))
}

/// Câu cuối: "Đập … thành công, trừ …" như game gốc; món phí 0 thì "Mở … thành công" (project đặt: game gốc chưa đo).
fn finish(o: &OpenDef, name: &str, got: Opened, out: &mut Outcome) -> Opened {
    out.notices.push(if o.fee == 0 {
        format!("Mở {name} thành công")
    } else {
        format!(
            "Đập {name} thành công, trừ {} {}",
            amount_text(o.fee),
            got.currency.name()
        )
    });
    out.bag_changed = true;
    out.character_changed = true;
    got
}

#[cfg(test)]
mod tests;
