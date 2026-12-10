//! Cửa hàng NPC (`[[shop]]` và `shop = [...]` của NPC) và Đổi Ken. Luật: docs/rules/shops.md

mod config;
mod messages;

pub use config::*;
pub use messages::{ShopsError, ShopsNotice};

use crate::action::{CommonError, GameError, Outcome};
use crate::common::Date;
use crate::data::{Catalog, TALK_RANGE};
use crate::inventory::{shop_near, TRADE_MAX};
use crate::items::{self, Grant};
use crate::model::{Player, ShopWeek};
use crate::wallet::{self, amount_text, Currency};

/// Mã của cửa hàng dựng từ `shop = [...]` của NPC.
pub const NPC_LIST_SHOP: u16 = u16::MAX;

/// Dòng hàng trả bằng gì.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Pay {
    /// Tiền trong ví.
    Wallet(Currency),
    /// Vật phẩm trong túi (`[[shop]] pay_item`), khoá trước (`items::remove`).
    Item(u32),
}

impl Pay {
    /// Mã loại tiền trong gói Shop: 0 Xu, 1 Xu khóa, 2 Ken, 3 vật phẩm làm tiền của cửa hàng.
    pub fn wire_id(self) -> u8 {
        match self {
            Pay::Wallet(c) => c as u8,
            Pay::Item(_) => PAY_ITEM_WIRE,
        }
    }
}

/// Mã loại tiền "vật phẩm" trong gói Shop (giao thức 10).
pub const PAY_ITEM_WIRE: u8 = 3;

/// Thang của `lock_rate` (dòng hàng) và [`Row::lock`]: phần vạn, như `craft::LOCK_SCALE`.
pub const LOCK_SCALE: u16 = 10_000;

impl Pay {
    /// Phần vạn món mua về khoá khi dòng không đặt `lock_rate`: Xu khóa hay vật phẩm thì khoá [Đo, Cẩm nang; DS1: cờ khoá
    /// 0], Xu hay Ken thì không.
    pub fn default_lock(self) -> u16 {
        match self {
            Pay::Wallet(Currency::XuKhoa) | Pay::Item(_) => LOCK_SCALE,
            Pay::Wallet(_) => 0,
        }
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Row {
    pub slot: u32,
    pub item: u32,
    pub pay: Pay,
    pub price: u64,
    /// Giới hạn mua mỗi tuần (0: không giới hạn).
    pub week: u16,
    /// Phần vạn món mua về khoá: `lock_rate` của dòng, không có thì [`Pay::default_lock`].
    pub lock: u16,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Shop {
    pub id: u16,
    /// Tên trong `[[shop]]` của world.toml; `None`: cửa hàng `shop = [...]` của NPC, tên là `ShopsNotice::NpcShopName`.
    pub name: Option<String>,
    /// Vật phẩm làm tiền (0: không; tiền theo từng dòng).
    pub pay_item: u32,
    pub rows: Vec<Row>,
}

impl Shop {
    /// Có dòng giới hạn tuần (gói Shop gửi kèm số còn mua được).
    pub fn limited(&self) -> bool {
        self.rows.iter().any(|r| r.week > 0)
    }
}

/// Theo thứ tự trong dữ liệu; cửa hàng `shop = [...]` (nếu có) đứng cuối.
pub fn of_npc(cat: &Catalog, npc_id: u32) -> Vec<Shop> {
    let mut out: Vec<Shop> = cat
        .shops
        .iter()
        .filter(|s| s.npc == npc_id)
        .map(|s| {
            let mut rows: Vec<Row> = s
                .rows
                .iter()
                .map(|r| {
                    let pay = pay_of(s, r).unwrap_or(Pay::Wallet(Currency::Xu));
                    Row {
                        slot: r.slot,
                        item: r.item,
                        pay,
                        price: r.price,
                        week: r.week,
                        lock: r
                            .lock_rate
                            .map_or(pay.default_lock(), |l| l.min(LOCK_SCALE)),
                    }
                })
                .collect();
            if s.sort_price {
                // Sắp ổn định: cùng tiền, cùng giá thì giữ thứ tự của `rows`.
                rows.sort_by_key(|r| (r.pay.wire_id(), r.price));
            }
            Shop {
                id: s.id,
                name: Some(s.name.clone()),
                pay_item: s.pay_item,
                rows,
            }
        })
        .collect();
    if let Some(n) = cat.npc(npc_id).filter(|n| !n.shop.is_empty()) {
        out.push(Shop {
            id: NPC_LIST_SHOP,
            name: None,
            pay_item: 0,
            rows: n
                .shop
                .iter()
                .map(|&item| Row {
                    slot: item,
                    item,
                    pay: Pay::Wallet(Currency::Xu),
                    price: cat.item(item).map_or(0, |i| i.price),
                    week: 0,
                    lock: 0,
                })
                .collect(),
        });
    }
    out
}

pub fn has_shop(cat: &Catalog, npc_id: u32) -> bool {
    cat.shops.iter().any(|s| s.npc == npc_id) || cat.npc(npc_id).is_some_and(|n| !n.shop.is_empty())
}

/// Gói Buy: NPC, cửa hàng, ô cửa hàng, số lượng.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct BuyRequest {
    pub npc: u32,
    pub shop: u16,
    pub slot: u32,
    pub qty: u16,
}

/// Dòng hàng mà gói Buy chọn.
fn row_of(cat: &Catalog, req: BuyRequest) -> Option<Row> {
    of_npc(cat, req.npc)
        .into_iter()
        .find(|s| s.id == req.shop)
        .and_then(|s| s.rows.into_iter().find(|r| r.slot == req.slot))
}

/// Dòng hàng của gói Buy bán trang bị có mã bốc chỉ số: chỉ khi đó mới cần lấy số ngẫu nhiên cho `buy`.
pub fn sells_rolled_gear(cat: &Catalog, req: BuyRequest) -> bool {
    row_of(cat, req).is_some_and(|r| crate::gear::rollable(cat, r.item))
}

/// Dòng hàng của gói Buy có tỉ lệ khoá lưng chừng (không phải 0 hay 10 000): chỉ khi đó mới cần [`BuyRolls::lock`].
pub fn sells_random_lock(cat: &Catalog, req: BuyRequest) -> bool {
    row_of(cat, req).is_some_and(|r| r.lock > 0 && r.lock < LOCK_SCALE)
}

/// Số ngẫu nhiên server lấy trước cho một lần mua (`sells_rolled_gear`, `sells_random_lock`); 0 khi dòng không cần.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct BuyRolls {
    /// Mã bốc chỉ số trang bị (docs/rules/items.md#chỉ-số-riêng-từng-món).
    pub gear: u32,
    /// Hạt của dãy số bốc khoá từng món.
    pub lock: u64,
}

impl BuyRolls {
    pub fn gear(gear: u32) -> Self {
        BuyRolls { gear, lock: 0 }
    }
}

/// Bao nhiêu trong `qty` món mua về bị khoá: mỗi món bốc riêng một số dưới 10 000, nhỏ hơn `lock` thì khoá.
fn locked_count(lock: u16, qty: u16, seed: u64) -> u16 {
    match lock {
        0 => 0,
        l if l >= LOCK_SCALE => qty,
        l => {
            let mut rng = crate::rng::Rng::new(seed);
            (0..qty)
                .filter(|_| (rng.below(LOCK_SCALE as usize) as u16) < l)
                .count() as u16
        }
    }
}

/// Thứ Hai (giờ Việt Nam) của tuần chứa `today`: lượt mua tuần làm mới lúc 00:00 thứ Hai [project đặt; game gốc "Làm mới lượt
/// mua: sáng thứ Hai", giờ chưa đo].
pub fn week_of(today: Date) -> Date {
    crate::activity::week_of(today)
}

/// Số món đã mua tuần của `today` ở dòng `slot` của cửa hàng `shop`.
pub fn bought(w: &ShopWeek, today: Date, shop: u16, slot: u32) -> u16 {
    if w.week != Some(week_of(today)) {
        return 0;
    }
    w.bought
        .iter()
        .find(|&&(s, o, _)| s == shop && o == slot)
        .map_or(0, |&(_, _, n)| n)
}

/// (còn mua được, giới hạn tuần) của từng dòng theo thứ tự (gói Shop); rỗng khi cửa hàng không có dòng giới hạn. Dòng không
/// giới hạn: (0, 0).
pub fn week_left(shop: &Shop, w: &ShopWeek, today: Date) -> Vec<(u16, u16)> {
    if !shop.limited() {
        return Vec::new();
    }
    shop.rows
        .iter()
        .map(|r| {
            let used = bought(w, today, shop.id, r.slot);
            (r.week.saturating_sub(used), r.week)
        })
        .collect()
}

/// Ghi thêm `qty` món đã mua tuần của `today` (sang tuần mới thì bỏ số của tuần cũ).
fn record(w: &mut ShopWeek, today: Date, shop: u16, slot: u32, qty: u16) {
    let week = week_of(today);
    if w.week != Some(week) {
        w.week = Some(week);
        w.bought.clear();
    }
    match w
        .bought
        .iter_mut()
        .find(|(s, o, _)| *s == shop && *o == slot)
    {
        Some(b) => b.2 = b.2.saturating_add(qty),
        None => w.bought.push((shop, slot, qty)),
    }
}

/// `rolls`: số ngẫu nhiên lấy trước ([`BuyRolls`]). `today`: ngày giờ Việt Nam (giới hạn tuần).
pub fn buy(
    cat: &Catalog,
    p: &mut Player,
    req: BuyRequest,
    rolls: BuyRolls,
    today: Date,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let BuyRequest {
        npc: npc_id,
        shop: shop_id,
        slot,
        qty,
    } = req;
    shop_near(cat, p, npc_id)?;
    let shop = of_npc(cat, npc_id)
        .into_iter()
        .find(|s| s.id == shop_id)
        .ok_or(ShopsError::NoShop)?;
    let row = *shop
        .rows
        .iter()
        .find(|r| r.slot == slot)
        .ok_or(ShopsError::NoRow)?;
    let def = cat.item(row.item).ok_or(CommonError::ItemGone)?;
    if qty == 0 || qty > TRADE_MAX || (def.stack == 1 && qty > 1) {
        return Err(ShopsError::BadQty.into());
    }
    if row.week > 0 {
        let left = row
            .week
            .saturating_sub(bought(&p.welfare.shop_week, today, shop.id, row.slot));
        if left == 0 {
            return Err(ShopsError::WeekUsed.into());
        }
        if qty > left {
            return Err(ShopsError::WeekLeft {
                left,
                item: def.name.clone(),
            }
            .into());
        }
    }
    let cost = row.price.saturating_mul(qty as u64);
    match row.pay {
        Pay::Wallet(currency) => {
            if wallet::balance(&p.character, currency) < cost {
                return Err(ShopsError::NotEnough { currency }.into());
            }
        }
        // Trừ trước khi cho món: Lệnh bài hết chồng thì ô đó trống cho món mới. Lỗi sau đó (túi đầy) thì `act` bỏ cả hai.
        Pay::Item(id) => {
            if !items::remove(&mut p.bag, id, cost.min(u32::MAX as u64) as u32) {
                return Err(ShopsError::NotEnoughItem {
                    item: cat.item_name(id),
                }
                .into());
            }
        }
    }
    let rolled = crate::gear::rollable(cat, row.item);
    let g = Grant {
        element: if def.equip.is_some() {
            p.character.element
        } else {
            0
        },
        quality: if rolled { cat.gear.shop_quality } else { 0 },
        roll: if rolled { rolls.gear } else { 0 },
        ..Grant::new(row.item, qty)
    };
    // Khoá theo `lock` của dòng; tỉ lệ lưng chừng thì một phần khoá, phần còn lại không (hai chồng).
    let locked = locked_count(row.lock, qty, rolls.lock);
    let grants: Vec<Grant> = [(locked, true), (qty - locked, false)]
        .into_iter()
        .filter(|&(n, _)| n > 0)
        .map(|(n, locked)| Grant {
            qty: n,
            locked,
            ..g
        })
        .collect();
    if !items::give(cat, p, &grants) {
        return Err(CommonError::FullBag.into());
    }
    match row.pay {
        Pay::Wallet(currency) => {
            wallet::pay(&mut p.character, currency, cost)?;
            out.character_changed = true;
            out.notices.push(ShopsNotice::Bought {
                qty,
                item: def.name.clone(),
            });
        }
        // DS1: "Đã mua Đá cấp 5" (mua 1); mua nhiều: câu project đặt.
        Pay::Item(_) if qty == 1 => out.notices.push(ShopsNotice::BoughtOne {
            item: def.name.clone(),
        }),
        Pay::Item(_) => out.notices.push(ShopsNotice::BoughtMany {
            qty,
            item: def.name.clone(),
        }),
    }
    if row.week > 0 {
        record(&mut p.welfare.shop_week, today, shop.id, row.slot, qty);
    }
    out.bag_changed = true;
    Ok(())
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Exchange {
    /// 0 lấy Xu, 1 lấy Xu khóa.
    pub option: u8,
    /// Chữ trên nút.
    pub label: ShopsNotice,
    pub luong: u64,
    pub currency: Currency,
    pub amount: u64,
}

pub fn exchange_menu(cat: &Catalog, p: &Player, npc_id: u32) -> Result<Vec<Exchange>, GameError> {
    let r = &cat.luong_exchange;
    let npc = cat
        .npc(npc_id)
        .ok_or(CommonError::NoSuchNpc { npc: npc_id })?;
    if r.npc == 0 || r.npc != npc_id {
        return Err(ShopsError::NoExchange {
            npc: npc.name.clone(),
        }
        .into());
    }
    let c = &p.character;
    if npc.map != c.map || !npc.reaches(c.x, c.y, TALK_RANGE) {
        return Err(ShopsError::ComeCloser {
            npc: npc.name.clone(),
        }
        .into());
    }
    Ok([(0, Currency::Xu, r.xu), (1, Currency::XuKhoa, r.xu_khoa)]
        .into_iter()
        .filter(|&(_, _, amount)| amount > 0)
        .map(|(option, currency, amount)| Exchange {
            option,
            label: ShopsNotice::ExchangeLabel {
                luong: r.luong,
                amount: amount_text(amount),
                currency,
            },
            luong: r.luong,
            currency,
            amount,
        })
        .collect())
}

pub fn exchange(
    cat: &Catalog,
    p: &mut Player,
    npc_id: u32,
    option: u8,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let e = exchange_menu(cat, p, npc_id)?
        .into_iter()
        .find(|e| e.option == option)
        .ok_or(ShopsError::NoOption)?;
    let c = &mut p.character;
    if !wallet::fits(c, e.currency, e.amount) {
        return Err(wallet::over_cap(e.currency).into());
    }
    wallet::pay(c, Currency::Luong, e.luong)?;
    wallet::gain(c, e.currency, e.amount);
    out.notices.push(ShopsNotice::Exchanged {
        amount: amount_text(e.amount),
        currency: e.currency,
    });
    out.character_changed = true;
    Ok(())
}

#[cfg(test)]
mod tests;
