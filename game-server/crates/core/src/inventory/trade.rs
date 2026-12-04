//! Bán cho NPC có cửa hàng. docs/rules/items.md

use super::{InventoryError, InventoryNotice};
use crate::action::{CommonError, GameError, Outcome};
use crate::data::{Catalog, NpcDef, TALK_RANGE};
use crate::items;
use crate::model::Player;
use crate::wallet::{self, Currency};

pub fn shop_near<'a>(cat: &'a Catalog, p: &Player, npc_id: u32) -> Result<&'a NpcDef, GameError> {
    let npc = cat
        .npc(npc_id)
        .ok_or(CommonError::NoSuchNpc { npc: npc_id })?;
    if !crate::shops::has_shop(cat, npc_id) {
        return Err(InventoryError::NoShop {
            npc: npc.name.clone(),
        }
        .into());
    }
    let c = &p.character;
    if npc.map != c.map || !npc.reaches(c.x, c.y, TALK_RANGE) {
        return Err(InventoryError::ComeCloser {
            npc: npc.name.clone(),
        }
        .into());
    }
    Ok(npc)
}

pub fn sell(
    cat: &Catalog,
    p: &mut Player,
    npc_id: u32,
    slot: u8,
    qty: u16,
    out: &mut Outcome,
) -> Result<(), GameError> {
    shop_near(cat, p, npc_id)?;
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let def = cat.item(it.item_id).ok_or(CommonError::ItemGone)?;
    if def.sell == 0 {
        return Err(InventoryError::NotSellable {
            item: def.name.clone(),
        }
        .into());
    }
    if qty == 0 || qty > it.qty {
        return Err(InventoryError::SellQty { max: it.qty as u32 }.into());
    }
    // Món khoá bán ra Xu khóa: không đổi được đồ khoá thành Xu.
    let cur = if it.locked {
        Currency::XuKhoa
    } else {
        Currency::Xu
    };
    let gain = def.sell.saturating_mul(qty as u64);
    if !wallet::fits(&p.character, cur, gain) {
        return Err(wallet::over_cap(cur).into());
    }
    items::take_at(&mut p.bag, slot, qty);
    wallet::gain(&mut p.character, cur, gain);
    out.notices.push(InventoryNotice::Sold {
        qty: qty as u32,
        item: def.name.clone(),
        amount: wallet::amount_text(gain),
        currency: cur.name().to_string(),
    });
    out.character_changed = true;
    out.bag_changed = true;
    Ok(())
}
