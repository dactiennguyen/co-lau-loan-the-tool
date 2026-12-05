//! Đập trứng, mở rương: trả phí, mất một món, nhận đúng một phần quà theo bảng. Luật: docs/rules/open.md

mod config;
mod messages;

pub use config::*;
pub use messages::{OpenError, OpenNotice};

use crate::action::{CommonError, GameError, Outcome};
use crate::data::Catalog;
use crate::history::{Action, ActionItem, ActionKind, Spent};
use crate::items::{self, Grant};
use crate::model::Player;
use crate::wallet::{self, amount_text, Currency};

/// Game gốc: "cần 3 ô trống" trong mô tả trứng.
pub const FREE_SLOTS: usize = 3;

/// Kết quả một lần đập; tiền thì `gift` là mã tiền (40–42). Quà trang bị: `plus`, `element`, `quality` của món ra (0
/// với quà khác). `slot`: ô của món đã đập.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Opened {
    pub item: u32,
    pub gift: u32,
    pub qty: u32,
    pub fee: u64,
    pub currency: Currency,
    pub plus: u8,
    pub element: u8,
    pub quality: u8,
    pub slot: u8,
}

impl Opened {
    /// Dòng Lịch sử đập, mở: mất món đập và phí, nhận đúng phần quà.
    pub fn action(&self) -> Action {
        Action {
            slot: Some(self.slot),
            spent: Spent::of(self.currency, self.fee),
            materials: vec![ActionItem::plain(self.item, 1)],
            received: vec![ActionItem {
                item: self.gift,
                qty: self.qty,
                plus: self.plus,
                quality: self.quality,
                ..ActionItem::default()
            }],
            ..Action::new(ActionKind::Open, self.item)
        }
    }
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

/// Lời từ chối khi nhân vật thấp cấp hơn món.
fn low_level(level: u16, name: &str) -> GameError {
    OpenError::LevelToOpen {
        level,
        item: name.to_string(),
    }
    .into()
}

fn need_room() -> GameError {
    OpenError::NeedRoom { slots: FREE_SLOTS }.into()
}

pub fn open(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    dice: Dice,
    out: &mut Outcome,
) -> Result<Opened, GameError> {
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let name = cat.item_name(it.item_id);
    let o = def(cat, it.item_id).ok_or_else(|| OpenError::NotOpenable { item: name.clone() })?;
    if p.character.level < o.level {
        return Err(low_level(o.level, &name));
    }
    if items::free_slots(&p.bag, items::capacity(&p.character)) < FREE_SLOTS {
        return Err(need_room());
    }
    let cur = o.currency();
    if wallet::balance(&p.character, cur) < o.fee {
        return Err(OpenError::LackFee { currency: cur }.into());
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
        quality: 0,
        slot,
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
        items::take_at(&mut p.bag, slot, 1).ok_or(CommonError::SlotEmpty)?;
        wallet::pay(&mut p.character, cur, o.fee)?;
        if !items::give(cat, p, &[grant]) {
            return Err(need_room());
        }
        let item = cat.item_name(id);
        out.notices.push(if gear.plus > 0 {
            OpenNotice::ReceivedGearPlus {
                item,
                plus: gear.plus,
            }
        } else {
            OpenNotice::ReceivedGear { item }
        });
        got.gift = id;
        got.plus = gear.plus;
        got.element = grant.element;
        got.quality = grant.quality;
        return Ok(finish(o, &name, got, out));
    }
    let gift = g.item.unwrap_or_default();
    got.gift = gift;
    items::take_at(&mut p.bag, slot, 1).ok_or(CommonError::SlotEmpty)?;
    wallet::pay(&mut p.character, cur, o.fee)?;
    if let Some(money) = Currency::of_item(gift) {
        if !wallet::fits(&p.character, money, qty as u64) {
            return Err(wallet::over_cap(money).into());
        }
        wallet::gain(&mut p.character, money, qty as u64);
        out.notices.push(OpenNotice::ReceivedMoney {
            amount: amount_text(qty as u64),
            currency: money,
        });
    } else {
        let grant = Grant::locked(gift, qty.min(u16::MAX as u32) as u16);
        if !items::give(cat, p, &[grant]) {
            return Err(need_room());
        }
        out.notices.push(OpenNotice::Received {
            qty,
            item: cat.item_name(gift),
        });
    }
    Ok(finish(o, &name, got, out))
}

/// Câu cuối: "Đập … thành công, trừ …" như game gốc; món phí 0 thì "Mở … thành công" (project đặt: game gốc chưa đo).
fn finish(o: &OpenDef, name: &str, got: Opened, out: &mut Outcome) -> Opened {
    let item = name.to_string();
    out.notices.push(if o.fee == 0 {
        OpenNotice::Opened { item }
    } else {
        OpenNotice::Smashed {
            item,
            fee: amount_text(o.fee),
            currency: got.currency,
        }
    });
    out.bag_changed = true;
    out.character_changed = true;
    got
}

#[cfg(test)]
mod tests;
