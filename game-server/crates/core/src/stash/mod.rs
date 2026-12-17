//! Kho đồ: chỗ cất đồ riêng của từng nhân vật, mở từ dòng "Kho đồ" của NPC (Ngọc Nga). Luật: docs/rules/stash.md

mod messages;

pub use messages::StashError;

use crate::action::{CommonError, GameError, Outcome};
use crate::data::{Catalog, MenuRow, TALK_RANGE};
use crate::items;
use crate::model::{BagItem, Player};
use crate::npc_menu::STASH_LABEL;

/// Số ô của kho, như game gốc 1.2.1 [Đo: ảnh "16 / 30", mặc định của client].
pub const CAPACITY: u8 = 30;

/// Nhân vật đứng cạnh một NPC có dòng "Kho đồ" không: cửa sổ mở từ NPC nên mọi thao tác đều phải còn ở đó.
pub fn near_keeper(cat: &Catalog, p: &Player) -> Result<(), StashError> {
    let c = &p.character;
    cat.npcs
        .iter()
        .any(|n| n.map == c.map && has_row(&n.menu) && n.reaches(c.x, c.y, TALK_RANGE))
        .then_some(())
        .ok_or(StashError::TooFar)
}

fn has_row(rows: &[MenuRow]) -> bool {
    rows.iter().any(|r| {
        if r.menu.is_empty() {
            r.label.replace('\n', " ") == STASH_LABEL
        } else {
            has_row(&r.menu)
        }
    })
}

/// Cất `qty` món ở ô túi `slot` vào kho. `item_id`: món client đang thấy ở ô đó; khác thì túi đã đổi, không làm.
pub fn deposit(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    item_id: u32,
    qty: u16,
    out: &mut Outcome,
) -> Result<(), GameError> {
    near_keeper(cat, p)?;
    let (bag, stash) =
        moved(cat, &p.bag, &p.stash, CAPACITY, slot, item_id, qty)?.ok_or(StashError::Full)?;
    (p.bag, p.stash) = (bag, stash);
    (out.bag_changed, out.stash_changed) = (true, true);
    Ok(())
}

/// Lấy `qty` món ở ô kho `slot` về túi.
pub fn withdraw(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    item_id: u32,
    qty: u16,
    out: &mut Outcome,
) -> Result<(), GameError> {
    near_keeper(cat, p)?;
    let cap = items::capacity(&p.character);
    let (stash, bag) =
        moved(cat, &p.stash, &p.bag, cap, slot, item_id, qty)?.ok_or(CommonError::FullBag)?;
    (p.bag, p.stash) = (bag, stash);
    (out.bag_changed, out.stash_changed) = (true, true);
    Ok(())
}

/// Gộp chồng dở rồi dồn về các ô đầu, như Sắp xếp của túi.
pub fn sort(cat: &Catalog, p: &mut Player, out: &mut Outcome) -> Result<(), GameError> {
    near_keeper(cat, p)?;
    if p.stash.is_empty() {
        return Err(StashError::Empty.into());
    }
    items::compact(cat, &mut p.stash);
    items::sort(&mut p.stash);
    out.stash_changed = true;
    Ok(())
}

type Sides = (Vec<BagItem>, Vec<BagItem>);

/// Dời `qty` món từ ô `slot` của `from` sang `to`: dồn vào chồng cùng loại trước, rồi ô trống nhỏ nhất trong `cap` ô đầu.
/// Món giữ nguyên khoá, cấp cường hoá, hệ, phẩm chất, chỉ số, độ bền, hạn dùng. Trả hai bên sau khi dời; `None` khi `to`
/// không đủ chỗ (cả hoặc không gì).
fn moved(
    cat: &Catalog,
    from: &[BagItem],
    to: &[BagItem],
    cap: u8,
    slot: u8,
    item_id: u32,
    qty: u16,
) -> Result<Option<Sides>, GameError> {
    let it = items::at(from, slot).ok_or(StashError::Changed)?;
    if it.item_id != item_id || qty == 0 || qty > it.qty {
        return Err(StashError::Changed.into());
    }
    let (mut from, mut to) = (from.to_vec(), to.to_vec());
    items::take_at(&mut from, slot, qty);
    let stack = cat.stack(item_id).max(1);
    let mut left = qty;
    if stack > 1 {
        for b in to.iter_mut().filter(|b| items::same_stack(b, &it)) {
            let put = stack.saturating_sub(b.qty).min(left);
            b.qty += put;
            left -= put;
        }
    }
    while left > 0 {
        let Some(slot) = items::free_slot(&to, cap) else {
            return Ok(None);
        };
        let put = left.min(stack);
        to.push(BagItem {
            slot,
            qty: put,
            ..it
        });
        left -= put;
    }
    to.sort_by_key(|b| b.slot);
    Ok(Some((from, to)))
}

#[cfg(test)]
mod tests;
