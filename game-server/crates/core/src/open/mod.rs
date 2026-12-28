//! Đập trứng, mở rương: trả phí, mất một món, nhận đúng một phần quà theo bảng. Luật: docs/rules/open.md

mod choose;
mod config;
mod messages;

pub use choose::{choose, kinds, pick_item, picks};
pub use config::*;
pub use messages::{OpenError, OpenNotice, OpenRow};

use crate::action::{CommonError, GameError, List, Outcome};
use crate::data::Catalog;
use crate::history::{Action, ActionItem, ActionKind, Spent};
use crate::items::{self, Grant};
use crate::model::{Player, Term};
use crate::snow::Recipe;
use crate::wallet::{self, amount_text, Currency};

/// Game gốc: "cần 3 ô trống" trong mô tả trứng.
pub const FREE_SLOTS: usize = 3;

/// Số món nhiều nhất của một lần mở nhiều (OpenItem có số lượng); xin nhiều hơn thì mở chừng này. Project đặt (game gốc
/// chỉ đập từng quả), chặn một gói làm quá nhiều việc.
pub const MAX_BATCH: u16 = 100;

/// Kết quả một lần đập; tiền thì `gift` là mã tiền (40, 42). Quà trang bị: `plus`, `element`, `quality` của món ra (0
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
    /// Bao nhiêu trong `qty` món ra không khoá (`OpenGift::lock_rate`); tiền luôn 0.
    pub unlocked: u32,
    /// Hạn dùng của món ra (cải trang).
    pub term: Term,
}

impl Opened {
    /// Dòng Lịch sử đập, mở: mất món đập và phí, nhận đúng phần quà.
    pub fn action(&self) -> Action {
        Action {
            slot: Some(self.slot),
            spent: Spent::of(self.currency, self.fee),
            materials: vec![ActionItem::plain(self.item, 1)],
            received: [
                (self.qty - self.unlocked.min(self.qty), true),
                (self.unlocked.min(self.qty), false),
            ]
            .into_iter()
            .filter(|&(n, _)| n > 0)
            .map(|(qty, locked)| ActionItem {
                item: self.gift,
                qty,
                plus: self.plus,
                quality: self.quality,
                locked,
                term: self.term,
                ..ActionItem::default()
            })
            .collect(),
            ..Action::new(ActionKind::Open, self.item)
        }
    }
}

/// Ba số ngẫu nhiên của một lần đập: chọn phần quà, chọn số lượng (hay món của quà trang bị), mã bốc chỉ số (cũng là hạt
/// bốc khoá từng món khi quà có `lock_rate` lưng chừng).
pub type Dice = (u64, u64, u64);

/// Món `item_id` mở được: có trong `[[open]]`, hay là hộp của Sự kiện Noel (mở được cả sau khi sự kiện đóng).
pub fn def(cat: &Catalog, item_id: u32) -> Option<OpenBox<'_>> {
    let event = || cat.snow_event.recipe(item_id).and_then(Recipe::opening);
    cat.opens
        .iter()
        .find(|o| o.item == item_id)
        .map(OpenDef::view)
        .or_else(event)
}

/// Sử dụng (UseItem) món ở ô `slot` là đập: món mở được ([`def`]) và không có `use`.
pub fn on_use(cat: &Catalog, p: &Player, slot: u8) -> bool {
    items::at(&p.bag, slot).is_some_and(|it| {
        def(cat, it.item_id).is_some()
            && cat.item(it.item_id).is_some_and(|d| d.use_effect.is_none())
    })
}

/// `dice.0` chọn phần quà theo weight, `dice.1` chọn số lượng (quà trang bị luôn 1).
pub fn pick(o: OpenBox<'_>, dice: (u64, u64)) -> (&OpenGift, u32) {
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

/// Món của quà trang bị cho nhân vật cấp `level`, giới tính `gender`: bảng theo cấp, lọc giới tính và `wanted`, `dice` bốc đều.
pub fn pick_gear(
    cat: &Catalog,
    g: &GearGift,
    level: u16,
    gender: u8,
    wanted: impl Fn(u32) -> bool,
    dice: u64,
) -> Option<u32> {
    let pool: Vec<u32> = g
        .pool(level)?
        .items
        .iter()
        .copied()
        .filter(|&id| fits_gender(cat, id, gender) && wanted(id))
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

/// Món ở ô `slot` mở được với cấp của nhân vật: mã, tên, bảng của nó.
fn openable<'a>(
    cat: &'a Catalog,
    p: &Player,
    slot: u8,
) -> Result<(u32, String, OpenBox<'a>), GameError> {
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let name = cat.item_name(it.item_id);
    let o = def(cat, it.item_id).ok_or_else(|| OpenError::NotOpenable { item: name.clone() })?;
    if p.character.level < o.level {
        return Err(low_level(o.level, &name));
    }
    Ok((it.item_id, name, o))
}

/// Đủ chỗ trong túi và đủ phí cho một lần mở.
fn affordable(p: &Player, o: OpenBox<'_>) -> Result<(), GameError> {
    if items::free_slots(&p.bag, items::capacity(&p.character)) < FREE_SLOTS {
        return Err(need_room());
    }
    if wallet::balance(&p.character, o.currency) < o.fee {
        return Err(OpenError::LackFee {
            currency: o.currency,
        }
        .into());
    }
    Ok(())
}

pub fn open(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    dice: Dice,
    out: &mut Outcome,
) -> Result<Opened, GameError> {
    let (item, name, o) = openable(cat, p, slot)?;
    if o.choose {
        return Err(OpenError::ChooseNeedsUpdate { item: name }.into());
    }
    if o.pick {
        return Err(OpenError::PickNeedsUpdate { item: name }.into());
    }
    affordable(p, o)?;
    let (g, qty) = pick(o, (dice.0, dice.1));
    if let Some(gear) = &g.gear {
        let c = &p.character;
        let id =
            pick_gear(cat, gear, c.level, c.appearance[0], |_| true, dice.1).ok_or_else(|| {
                let need = gear.pools.first().map_or(o.level, |p| p.min_level);
                low_level(need, &name)
            })?;
        return give_gear(cat, p, slot, (o, g, gear), id, dice.2, out);
    }
    give_item(cat, p, (slot, item, &name), o, (g, qty), dice.2, out)
}

/// Trả phí, mất hộp `item` (tên `name`) ở ô `slot`, nhận `qty` phần quà món hay tiền `g` của hộp `o`. `seed`: hạt bốc khoá.
fn give_item(
    cat: &Catalog,
    p: &mut Player,
    (slot, item, name): (u8, u32, &str),
    o: OpenBox<'_>,
    (g, qty): (&OpenGift, u32),
    seed: u64,
    out: &mut Outcome,
) -> Result<Opened, GameError> {
    let cur = o.currency;
    let gift = g.item.unwrap_or_default();
    let mut got = Opened {
        item,
        gift,
        qty,
        fee: o.fee,
        currency: cur,
        plus: 0,
        element: 0,
        quality: 0,
        slot,
        unlocked: 0,
        term: Term::days(g.days),
    };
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
        // Khoá theo `lock_rate` của quà; tỉ lệ lưng chừng thì một phần khoá, phần còn lại không (hai chồng).
        let n = qty.min(u16::MAX as u32) as u16;
        let locked = items::locked_count(g.lock(), n, seed);
        let grants: Vec<Grant> = [(locked, true), (n - locked, false)]
            .into_iter()
            .filter(|&(k, _)| k > 0)
            .map(|(k, lock)| Grant {
                locked: lock,
                term: got.term,
                ..Grant::new(gift, k)
            })
            .collect();
        if !items::give(cat, p, &grants) {
            return Err(need_room());
        }
        got.unlocked = (n - locked) as u32;
        out.notices.push(OpenNotice::Received {
            qty,
            item: crate::costume::name(cat, gift, got.term),
        });
    }
    Ok(finish(o, name, got, out))
}

/// Trả phí, mất hộp ở ô `slot`, nhận trang bị `id` của quà `(hộp, quà, gear)`: hệ nhân vật, cường hoá và phẩm chất của quà.
/// `seed`: mã bốc chỉ số, cũng là hạt bốc khoá.
fn give_gear(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    (o, g, gear): (OpenBox<'_>, &OpenGift, &GearGift),
    id: u32,
    seed: u64,
    out: &mut Outcome,
) -> Result<Opened, GameError> {
    let boxed = items::at(&p.bag, slot)
        .ok_or(CommonError::SlotEmpty)?
        .item_id;
    let element = p.character.element;
    // Hạt khoá khác mã bốc chỉ số (cùng `seed`) để hai việc không dính nhau.
    let locked = items::locked_count(g.lock(), 1, seed.rotate_left(32)) == 1;
    let plus = gear.plus_of(cat, id);
    let grant = Grant {
        locked,
        plus,
        element,
        quality: gear.quality,
        roll: if crate::gear::rollable(cat, id) {
            crate::gear::stamp(cat, id, crate::gear::plain_roll(seed as u32))
        } else {
            0
        },
        ..Grant::new(id, 1)
    };
    items::take_at(&mut p.bag, slot, 1).ok_or(CommonError::SlotEmpty)?;
    wallet::pay(&mut p.character, o.currency, o.fee)?;
    if !items::give(cat, p, &[grant]) {
        return Err(need_room());
    }
    let item = cat.item_name(id);
    out.notices.push(if plus > 0 {
        OpenNotice::ReceivedGearPlus { item, plus }
    } else {
        OpenNotice::ReceivedGear { item }
    });
    let got = Opened {
        item: boxed,
        gift: id,
        qty: 1,
        fee: o.fee,
        currency: o.currency,
        plus,
        element,
        quality: gear.quality,
        slot,
        unlocked: u32::from(!locked),
        term: Term::Forever,
    };
    Ok(finish(o, &cat.item_name(boxed), got, out))
}

/// Kết quả một lần mở nhiều: `opened` theo thứ tự, mỗi phần như một lần mở. `asked`: số người chơi xin (sau khi cắt
/// theo [`MAX_BATCH`]).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Batch {
    pub item: u32,
    pub asked: u16,
    pub currency: Currency,
    pub slot: u8,
    pub opened: Vec<Opened>,
}

/// Một dòng quà đã gộp: cùng món (hay tiền) và cùng cấp cường hoá thì cộng số lượng, theo thứ tự nhận lần đầu.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct GiftSum {
    pub gift: u32,
    pub qty: u64,
    pub plus: u8,
    pub quality: u8,
    pub term: Term,
}

impl Batch {
    /// Tổng phí đã trả cho các món đã mở.
    pub fn spent(&self) -> u64 {
        self.opened.iter().map(|o| o.fee).sum()
    }

    pub fn gifts(&self) -> Vec<GiftSum> {
        let mut rows: Vec<GiftSum> = Vec::new();
        for o in &self.opened {
            match rows.iter_mut().find(|r| {
                (r.gift, r.plus, r.quality, r.term) == (o.gift, o.plus, o.quality, o.term)
            }) {
                Some(r) => r.qty += o.qty as u64,
                None => rows.push(GiftSum {
                    gift: o.gift,
                    qty: o.qty as u64,
                    plus: o.plus,
                    quality: o.quality,
                    term: o.term,
                }),
            }
        }
        rows
    }

    /// Một dòng Lịch sử đập, mở cho cả lần: mất `n` món và tổng phí, nhận quà đã gộp (như [`Opened::action`], phần khoá
    /// và phần không khoá là hai dòng, để hoàn đồ trả đúng món).
    pub fn action(&self) -> Action {
        let mut received: Vec<ActionItem> = Vec::new();
        for o in &self.opened {
            for r in o.action().received {
                match received.iter_mut().find(|x| {
                    (x.item, x.plus, x.quality, x.locked, x.term)
                        == (r.item, r.plus, r.quality, r.locked, r.term)
                }) {
                    Some(x) => x.qty = x.qty.saturating_add(r.qty),
                    None => received.push(r),
                }
            }
        }
        Action {
            slot: Some(self.slot),
            spent: Spent::of(self.currency, self.spent()),
            materials: vec![ActionItem::plain(self.item, self.opened.len() as u32)],
            received,
            ..Action::new(ActionKind::Open, self.item)
        }
    }
}

/// Ô có món `item` để mở tiếp: ô `slot` nếu còn, không thì ô nhỏ nhất còn món đó.
fn next_slot(p: &Player, item: u32, slot: u8) -> Option<u8> {
    if items::at(&p.bag, slot).is_some_and(|b| b.item_id == item) {
        return Some(slot);
    }
    p.bag
        .iter()
        .filter(|b| b.item_id == item)
        .map(|b| b.slot)
        .min()
}

/// Mở nhiều món cùng loại với món ở ô `slot` (hết ô này thì lấy ô khác có cùng món), mỗi món một bộ số trong `dice`:
/// mỗi món quay quà độc lập như [`open`]. Số món là `dice.len()` (cắt theo [`MAX_BATCH`] và số món có trong túi). Cần đủ
/// phí cho cả số đó trước khi mở. Món đầu không mở được thì từ chối như [`open`], không đổi gì; món sau không mở được
/// (túi đầy, tiền đầy) thì dừng, giữ các món trước và báo `Stopped` (không mất món, không trừ phí của món chưa mở).
/// Lời: một dòng quà gộp, một dòng "Đập N … thành công, trừ …", rồi lý do dừng nếu có.
pub fn open_many(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    dice: &[Dice],
    out: &mut Outcome,
) -> Result<Batch, GameError> {
    let it = items::at(&p.bag, slot)
        .filter(|_| !dice.is_empty())
        .ok_or(CommonError::SlotEmpty)?;
    let name = cat.item_name(it.item_id);
    let o = def(cat, it.item_id).ok_or_else(|| OpenError::NotOpenable { item: name.clone() })?;
    if o.choose {
        return Err(OpenError::ChooseNeedsUpdate { item: name }.into());
    }
    if o.pick {
        return Err(OpenError::PickNeedsUpdate { item: name }.into());
    }
    let asked = dice.len().min(MAX_BATCH as usize) as u16;
    let want = (asked as u32).min(items::count(&p.bag, it.item_id)) as usize;
    let cur = o.currency;
    if wallet::balance(&p.character, cur) < o.fee.saturating_mul(want as u64) {
        return Err(OpenError::LackFee { currency: cur }.into());
    }
    let mut batch = Batch {
        item: it.item_id,
        asked,
        currency: cur,
        slot,
        opened: Vec::with_capacity(want),
    };
    let mut stopped = None;
    for (i, d) in dice.iter().take(want).enumerate() {
        let Some(at) = next_slot(p, it.item_id, slot) else {
            break;
        };
        let before = (p.bag.clone(), p.character.clone());
        // Lời của từng món bỏ đi: người chơi chỉ thấy dòng gộp.
        match open(cat, p, at, *d, &mut Outcome::default()) {
            Ok(got) => batch.opened.push(got),
            Err(e) if i == 0 => return Err(e),
            Err(e) => {
                (p.bag, p.character) = before;
                stopped = Some(e);
                break;
            }
        }
    }
    let n = batch.opened.len() as u32;
    out.notices.push(OpenNotice::ReceivedMany {
        list: received_list(cat, &batch),
    });
    out.notices.push(if o.fee == 0 {
        OpenNotice::OpenedMany {
            count: n,
            item: name,
        }
    } else {
        OpenNotice::SmashedMany {
            count: n,
            item: name,
            fee: amount_text(batch.spent()),
            currency: cur,
        }
    });
    if let Some(reason) = stopped {
        out.notices.push(OpenNotice::Stopped {
            reason: Box::new(reason),
            after: n,
            asked: want as u32,
        });
    }
    out.bag_changed = true;
    out.character_changed = true;
    Ok(batch)
}

/// "3 × Huyết Thạch, 1.250 Xu, 1 × Nón Thần Long +12": quà đã gộp theo thứ tự nhận.
pub fn received_list(cat: &Catalog, b: &Batch) -> List<OpenRow> {
    b.gifts()
        .into_iter()
        .map(|g| match Currency::of_item(g.gift) {
            Some(currency) => OpenRow::Money {
                amount: amount_text(g.qty),
                currency,
            },
            None if g.plus > 0 => OpenRow::GearPlus {
                qty: amount_text(g.qty),
                item: cat.item_name(g.gift),
                plus: g.plus,
            },
            None => OpenRow::Item {
                qty: amount_text(g.qty),
                item: crate::costume::name(cat, g.gift, g.term),
            },
        })
        .collect::<Vec<_>>()
        .into()
}

/// Câu cuối: "Đập … thành công, trừ …" như game gốc; món phí 0 thì "Mở … thành công" (project đặt: game gốc chưa đo).
fn finish(o: OpenBox<'_>, name: &str, got: Opened, out: &mut Outcome) -> Opened {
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
