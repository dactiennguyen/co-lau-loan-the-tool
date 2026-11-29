//! Vật phẩm và túi đồ. Danh mục là bộ tạm của project (sau này đọc từ database hoặc file dữ liệu).
//! Sức chứa 42 ô như túi trong game (bản 1.1.1).

use crate::store::BagItem;

pub const BAG_CAPACITY: u8 = 42;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct ItemDef {
    pub id: u32,
    pub name: &'static str,
    /// Số lượng tối đa trong một ô (1 là không xếp chồng).
    pub stack: u16,
}

pub const ITEMS: [ItemDef; 4] = [
    ItemDef {
        id: 1,
        name: "Bình máu nhỏ",
        stack: 99,
    },
    ItemDef {
        id: 2,
        name: "Bình nội lực nhỏ",
        stack: 99,
    },
    ItemDef {
        id: 3,
        name: "Kiếm gỗ",
        stack: 1,
    },
    ItemDef {
        id: 4,
        name: "Áo vải",
        stack: 1,
    },
];

pub fn find(id: u32) -> Option<&'static ItemDef> {
    ITEMS.iter().find(|i| i.id == id)
}

/// Tên hiện cho người chơi; mã không có trong danh mục thì hiện "Vật phẩm #mã".
pub fn name(id: u32) -> String {
    find(id).map_or_else(|| format!("Vật phẩm #{id}"), |i| i.name.to_string())
}

/// Túi đồ của nhân vật mới.
pub fn starter_bag() -> Vec<BagItem> {
    [(1, 10), (2, 10), (3, 1), (4, 1)]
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

/// Thêm các món `(mã, số lượng)` vào túi: dồn vào ô cùng loại còn chỗ trước, rồi sang ô trống nhỏ nhất.
/// Không đủ chỗ cho tất cả thì không thêm gì và trả `false`. Mã không có trong danh mục coi như không xếp chồng.
pub fn add(bag: &mut Vec<BagItem>, items: &[(u32, u16)]) -> bool {
    let mut next = bag.clone();
    for &(item_id, qty) in items {
        let stack = find(item_id).map_or(1, |d| d.stack.max(1));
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

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_starter_bag_fits_the_catalog() {
        let bag = starter_bag();
        assert!(bag.len() <= BAG_CAPACITY as usize);
        for (i, it) in bag.iter().enumerate() {
            assert_eq!(it.slot as usize, i);
            let def = find(it.item_id).expect("món khởi đầu phải có trong danh mục");
            assert!((1..=def.stack).contains(&it.qty));
        }
        assert_eq!(name(1), "Bình máu nhỏ");
        assert_eq!(name(999), "Vật phẩm #999");
    }

    #[test]
    fn add_stacks_first_then_uses_free_slots() {
        let mut bag = starter_bag(); // ô 0: 10 bình máu, ô 1: 10 bình nội lực, ô 2, 3: kiếm, áo
        assert!(add(&mut bag, &[(1, 95), (3, 2)]));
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
        let mut bag: Vec<BagItem> = (0..BAG_CAPACITY)
            .map(|slot| BagItem {
                slot,
                item_id: 3,
                qty: 1,
            })
            .collect();
        let before = bag.clone();
        assert!(!add(&mut bag, &[(4, 1)]));
        assert_eq!(bag, before);
        // Còn chỗ trong ô cùng loại thì vẫn thêm được dù túi đã kín ô.
        bag[0] = BagItem {
            slot: 0,
            item_id: 1,
            qty: 98,
        };
        assert!(add(&mut bag, &[(1, 1)]));
        assert!(!add(&mut bag, &[(1, 1)]));
    }

    #[test]
    fn remove_takes_all_or_nothing() {
        let mut bag = starter_bag();
        assert!(!remove(&mut bag, 1, 11));
        assert_eq!(count(&bag, 1), 10);
        assert!(remove(&mut bag, 1, 10));
        assert_eq!(count(&bag, 1), 0);
        assert!(bag.iter().all(|b| b.item_id != 1));
    }
}
