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
}
