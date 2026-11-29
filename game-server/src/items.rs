//! Túi đồ: 42 ô như túi trong game (bản 1.1.1). Danh mục vật phẩm ở `data/world.toml` (`[[item]]`, `world.rs`).

use crate::store::BagItem;
use crate::world::Catalog;

pub const BAG_CAPACITY: u8 = 42;

/// Túi đồ của nhân vật mới (`start_items` trong dữ liệu), mỗi món một ô từ ô 0.
pub fn starter_bag(cat: &Catalog) -> Vec<BagItem> {
    cat.start_items
        .iter()
        .enumerate()
        .map(|(slot, &(item_id, qty))| BagItem {
            slot: slot as u8,
            item_id,
            qty,
        })
        .collect()
}

/// Tổng số lượng của một vật phẩm trong túi.
pub fn count(bag: &[BagItem], item_id: u32) -> u32 {
    bag.iter()
        .filter(|b| b.item_id == item_id)
        .map(|b| b.qty as u32)
        .sum()
}

/// Còn bao nhiêu ô trống.
pub fn free_slots(bag: &[BagItem]) -> usize {
    BAG_CAPACITY as usize - bag.len().min(BAG_CAPACITY as usize)
}

/// Thêm các món `(mã, số lượng)` vào túi: dồn vào ô cùng loại còn chỗ trước, rồi sang ô trống nhỏ nhất.
/// Không đủ chỗ cho tất cả thì không thêm gì và trả `false`.
pub fn add(cat: &Catalog, bag: &mut Vec<BagItem>, items: &[(u32, u16)]) -> bool {
    let mut next = bag.clone();
    for &(item_id, qty) in items {
        let stack = cat.stack(item_id);
        let mut left = qty;
        for b in next.iter_mut().filter(|b| b.item_id == item_id) {
            let room = stack.saturating_sub(b.qty).min(left);
            b.qty += room;
            left -= room;
        }
        while left > 0 {
            let Some(slot) = (0..BAG_CAPACITY).find(|s| next.iter().all(|b| b.slot != *s)) else {
                return false;
            };
            let put = left.min(stack);
            next.push(BagItem {
                slot,
                item_id,
                qty: put,
            });
            left -= put;
        }
    }
    next.sort_by_key(|b| b.slot);
    *bag = next;
    true
}

/// Trừ `qty` món `item_id`, lấy từ ô có số thứ tự lớn trước; ô hết thì bỏ. Không đủ thì không trừ và trả `false`.
pub fn remove(bag: &mut Vec<BagItem>, item_id: u32, qty: u32) -> bool {
    if count(bag, item_id) < qty {
        return false;
    }
    let mut left = qty;
    for b in bag.iter_mut().rev().filter(|b| b.item_id == item_id) {
        let take = (b.qty as u32).min(left);
        b.qty -= take as u16;
        left -= take;
    }
    bag.retain(|b| b.qty > 0);
    true
}

/// Trừ `qty` món ở ô `slot`. Ô trống hoặc không đủ thì trả `None`; được thì trả mã vật phẩm.
pub fn take_at(bag: &mut Vec<BagItem>, slot: u8, qty: u16) -> Option<u32> {
    let i = bag.iter().position(|b| b.slot == slot)?;
    if qty == 0 || bag[i].qty < qty {
        return None;
    }
    let item = bag[i].item_id;
    bag[i].qty -= qty;
    if bag[i].qty == 0 {
        bag.remove(i);
    }
    Some(item)
}

/// Món ở ô `slot`.
pub fn at(bag: &[BagItem], slot: u8) -> Option<BagItem> {
    bag.iter().find(|b| b.slot == slot).copied()
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_starter_bag_follows_the_data() {
        let cat = Catalog::builtin();
        let bag = starter_bag(&cat);
        assert_eq!(
            bag.iter()
                .map(|b| (b.slot, b.item_id, b.qty))
                .collect::<Vec<_>>(),
            [(0, 1, 10), (1, 2, 10), (2, 3, 1), (3, 4, 1)]
        );
        assert_eq!(cat.item_name(1), "Bình máu nhỏ");
        assert_eq!(cat.item_name(999), "Vật phẩm #999");
    }

    #[test]
    fn add_stacks_first_then_uses_free_slots() {
        let cat = Catalog::builtin();
        let mut bag = starter_bag(&cat);
        assert!(add(&cat, &mut bag, &[(1, 95), (3, 2)]));
        assert_eq!(count(&bag, 1), 105);
        let slots: Vec<_> = bag.iter().map(|b| (b.slot, b.item_id, b.qty)).collect();
        assert_eq!(
            slots,
            [
                (0, 1, 99),
                (1, 2, 10),
                (2, 3, 1),
                (3, 4, 1),
                (4, 1, 6),
                (5, 3, 1),
                (6, 3, 1)
            ]
        );
    }

    #[test]
    fn a_full_bag_takes_nothing() {
        let cat = Catalog::builtin();
        let mut bag: Vec<BagItem> = (0..BAG_CAPACITY)
            .map(|slot| BagItem {
                slot,
                item_id: 3,
                qty: 1,
            })
            .collect();
        let before = bag.clone();
        assert_eq!(free_slots(&bag), 0);
        assert!(!add(&cat, &mut bag, &[(4, 1)]));
        assert_eq!(bag, before);
        // Còn chỗ trong ô cùng loại thì vẫn thêm được dù túi đã kín ô.
        bag[0] = BagItem {
            slot: 0,
            item_id: 1,
            qty: 98,
        };
        assert!(add(&cat, &mut bag, &[(1, 1)]));
        assert!(!add(&cat, &mut bag, &[(1, 1)]));
    }

    #[test]
    fn remove_and_take_at() {
        let cat = Catalog::builtin();
        let mut bag = starter_bag(&cat);
        assert!(!remove(&mut bag, 1, 11));
        assert!(remove(&mut bag, 1, 10));
        assert!(bag.iter().all(|b| b.item_id != 1));
        assert_eq!(take_at(&mut bag, 1, 11), None);
        assert_eq!(take_at(&mut bag, 1, 4), Some(2));
        assert_eq!(at(&bag, 1).unwrap().qty, 6);
        assert_eq!(take_at(&mut bag, 2, 1), Some(3));
        assert_eq!(at(&bag, 2), None);
        assert_eq!(take_at(&mut bag, 9, 1), None);
    }
}
