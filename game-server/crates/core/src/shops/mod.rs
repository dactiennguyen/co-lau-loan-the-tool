//! Cửa hàng NPC (`[[shop]]` và `shop = [...]` của NPC) và Đổi lượng. Luật: docs/rules/shops.md

mod config;

pub use config::*;

use crate::data::{near, Catalog, TALK_RANGE};
use crate::inventory::{shop_near, TRADE_MAX};
use crate::items::{self, Grant};
use crate::model::Player;
use crate::quests::Outcome;
use crate::wallet::{self, amount_text, Currency};

/// Mã của cửa hàng dựng từ `shop = [...]` của NPC.
pub const NPC_LIST_SHOP: u16 = u16::MAX;
pub const BAG_FULL: &str = "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";
pub const BAD_QTY: &str = "Số lượng không chính xác!";

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Row {
    pub slot: u32,
    pub item: u32,
    pub currency: Currency,
    pub price: u64,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Shop {
    pub id: u16,
    pub name: String,
    pub rows: Vec<Row>,
}

/// Theo thứ tự trong dữ liệu; cửa hàng `shop = [...]` (nếu có) đứng cuối.
pub fn of_npc(cat: &Catalog, npc_id: u32) -> Vec<Shop> {
    let mut out: Vec<Shop> = cat
        .shops
        .iter()
        .filter(|s| s.npc == npc_id)
        .map(|s| Shop {
            id: s.id,
            name: s.name.clone(),
            rows: s
                .rows
                .iter()
                .map(|r| Row {
                    slot: r.slot,
                    item: r.item,
                    currency: Currency::from_u8(r.currency.unwrap_or(s.currency))
                        .unwrap_or(Currency::Xu),
                    price: r.price,
                })
                .collect(),
        })
        .collect();
    if let Some(n) = cat.npc(npc_id).filter(|n| !n.shop.is_empty()) {
        out.push(Shop {
            id: NPC_LIST_SHOP,
            name: "Cửa hàng".into(),
            rows: n
                .shop
                .iter()
                .map(|&item| Row {
                    slot: item,
                    item,
                    currency: Currency::Xu,
                    price: cat.item(item).map_or(0, |i| i.price),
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

/// Dòng hàng của gói Buy bán trang bị có mã bốc chỉ số: chỉ khi đó mới cần lấy số ngẫu nhiên cho `buy`.
pub fn sells_rolled_gear(cat: &Catalog, req: BuyRequest) -> bool {
    of_npc(cat, req.npc)
        .iter()
        .find(|s| s.id == req.shop)
        .and_then(|s| s.rows.iter().find(|r| r.slot == req.slot))
        .is_some_and(|r| crate::gear::rollable(cat, r.item))
}

/// `gear_roll`: mã bốc chỉ số cho trang bị vừa mua (docs/rules/items.md#chỉ-số-riêng-từng-món).
pub fn buy(
    cat: &Catalog,
    p: &mut Player,
    req: BuyRequest,
    gear_roll: u32,
    out: &mut Outcome,
) -> Result<(), String> {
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
        .ok_or("Không có cửa hàng này")?;
    let row = *shop
        .rows
        .iter()
        .find(|r| r.slot == slot)
        .ok_or("Cửa hàng không có món này")?;
    let def = cat
        .item(row.item)
        .ok_or("Vật phẩm không còn trong dữ liệu")?;
    if qty == 0 || qty > TRADE_MAX || (def.stack == 1 && qty > 1) {
        return Err(BAD_QTY.into());
    }
    let cost = row.price.saturating_mul(qty as u64);
    if wallet::balance(&p.character, row.currency) < cost {
        return Err(format!("Không đủ {} để thực hiện", row.currency.name()));
    }
    let rolled = crate::gear::rollable(cat, row.item);
    let g = Grant {
        locked: row.currency == Currency::XuKhoa,
        element: if def.equip.is_some() {
            p.character.element
        } else {
            0
        },
        quality: if rolled { cat.gear.shop_quality } else { 0 },
        roll: if rolled { gear_roll } else { 0 },
        ..Grant::new(row.item, qty)
    };
    if !items::add_grants(cat, &mut p.bag, &[g]) {
        return Err(BAG_FULL.into());
    }
    wallet::pay(&mut p.character, row.currency, cost)?;
    out.notices
        .push(format!("Bạn vừa mua thành công! {qty} {}", def.name));
    out.character_changed = true;
    out.bag_changed = true;
    Ok(())
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Exchange {
    /// 0 lấy Xu, 1 lấy Xu khóa.
    pub option: u8,
    pub label: String,
    pub luong: u64,
    pub currency: Currency,
    pub amount: u64,
}

pub const EXCHANGE_TEXT: &str = "Con muốn đổi gì.";

pub fn exchange_menu(cat: &Catalog, p: &Player, npc_id: u32) -> Result<Vec<Exchange>, String> {
    let r = &cat.luong_exchange;
    let npc = cat
        .npc(npc_id)
        .ok_or_else(|| format!("Không có NPC {npc_id}"))?;
    if r.npc == 0 || r.npc != npc_id {
        return Err(format!("{} không đổi lượng", npc.name));
    }
    let c = &p.character;
    if npc.map != c.map || !near(c.x, c.y, npc.x, npc.y, TALK_RANGE) {
        return Err(format!("Hãy lại gần {}", npc.name));
    }
    Ok([(0, Currency::Xu, r.xu), (1, Currency::XuKhoa, r.xu_khoa)]
        .into_iter()
        .filter(|&(_, _, amount)| amount > 0)
        .map(|(option, currency, amount)| Exchange {
            option,
            label: format!(
                "{} lượng nhận {} {}",
                r.luong,
                amount_text(amount),
                currency.name()
            ),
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
) -> Result<(), String> {
    let e = exchange_menu(cat, p, npc_id)?
        .into_iter()
        .find(|e| e.option == option)
        .ok_or("Không có lựa chọn này")?;
    let c = &mut p.character;
    if !wallet::fits(c, e.currency, e.amount) {
        return Err(wallet::over_cap(e.currency));
    }
    wallet::pay(c, Currency::Luong, e.luong)?;
    wallet::gain(c, e.currency, e.amount);
    out.notices.push(format!(
        "Bạn vừa nhận được {} {}",
        amount_text(e.amount),
        e.currency.name()
    ));
    out.character_changed = true;
    Ok(())
}

#[cfg(test)]
mod tests;
