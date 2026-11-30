//! Túi đồ: 42 ô như túi trong game (bản 1.1.1). Danh mục vật phẩm ở `data/world.toml` (`[[item]]`, `world.rs`).
//!
//! Độ bền của trang bị (docs/app/events/12-skills-items.md#độ-bền): món mới luôn đầy độ bền; sau mỗi trận mọi món
//! đang mặc còn độ bền mất ít nhất 1 (`wear`); xuống tới 10% độ bền tối đa thì báo "… sắp hỏng, hãy sửa", về 0 thì
//! "… đã hỏng" và món không cộng chỉ số (`stats.rs`) tới khi sửa bằng búa.

use crate::store::{BagItem, Player};
use crate::world::{Catalog, EquipSlot};

pub const BAG_CAPACITY: u8 = 42;

/// Báo "sắp hỏng" khi độ bền xuống tới bấy nhiêu phần trăm độ bền tối đa (game gốc: 6/60, 1.500/1.503 câu báo đến
/// đúng trận độ bền từ 7 trở lên về 6 trở xuống).
pub const WARN_PERCENT: u32 = 10;

/// Túi đồ của nhân vật mới (`start_items` trong dữ liệu), mỗi món một ô từ ô 0.
pub fn starter_bag(cat: &Catalog) -> Vec<BagItem> {
    cat.start_items
        .iter()
        .enumerate()
        .map(|(slot, &(item_id, qty))| BagItem {
            slot: slot as u8,
            item_id,
            qty,
            durability: cat.max_durability(item_id),
            ..Default::default()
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

/// Một món sắp vào túi (mua, thưởng, nhặt, thư), kèm thuộc tính riêng của món.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Grant {
    pub item_id: u32,
    pub qty: u16,
    pub locked: bool,
    pub plus: u8,
    pub element: u8,
    pub quality: u8,
}

impl Grant {
    /// Món chưa khoá, không hệ, phẩm chất Thường, +0.
    pub fn new(item_id: u32, qty: u16) -> Self {
        Grant {
            item_id,
            qty,
            ..Default::default()
        }
    }

    /// Món đã khoá giao dịch (đồ rơi, quà, mua bằng Xu khóa).
    pub fn locked(item_id: u32, qty: u16) -> Self {
        Grant {
            locked: true,
            ..Grant::new(item_id, qty)
        }
    }

    /// Ô `b` có nhận thêm món này vào chồng được không: cùng loại, cùng khoá, cùng cấp cường hoá, hệ, phẩm chất.
    fn stacks_on(&self, b: &BagItem) -> bool {
        b.item_id == self.item_id
            && b.locked == self.locked
            && b.plus == self.plus
            && b.element == self.element
            && b.quality == self.quality
    }
}

/// Thêm các món `(mã, số lượng)` chưa khoá vào túi; xem `add_grants`.
pub fn add(cat: &Catalog, bag: &mut Vec<BagItem>, items: &[(u32, u16)]) -> bool {
    let grants: Vec<Grant> = items.iter().map(|&(id, qty)| Grant::new(id, qty)).collect();
    add_grants(cat, bag, &grants)
}

/// Thêm các món vào túi: dồn vào ô cùng loại (cùng khoá, cấp, hệ, phẩm chất) còn chỗ trước, rồi sang ô trống nhỏ
/// nhất. Không đủ chỗ cho tất cả thì không thêm gì và trả `false`.
pub fn add_grants(cat: &Catalog, bag: &mut Vec<BagItem>, items: &[Grant]) -> bool {
    let mut next = bag.clone();
    for g in items {
        let stack = cat.stack(g.item_id);
        let mut left = g.qty;
        for b in next.iter_mut().filter(|b| g.stacks_on(b)) {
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
                item_id: g.item_id,
                qty: put,
                durability: cat.max_durability(g.item_id),
                locked: g.locked,
                plus: g.plus,
                element: g.element,
                quality: g.quality,
            });
            left -= put;
        }
    }
    next.sort_by_key(|b| b.slot);
    *bag = next;
    true
}

/// Các ô đổi giữa túi `before` và `after`: ô có món khác (hay số lượng, độ bền, thuộc tính khác) và ô vừa trống,
/// theo thứ tự ô. Server gửi gói BagSlots với các ô này thay cho cả túi.
pub fn changed_slots(before: &[BagItem], after: &[BagItem]) -> Vec<(u8, Option<BagItem>)> {
    (0..BAG_CAPACITY)
        .filter_map(|slot| {
            let a = at(before, slot);
            let b = at(after, slot);
            (a != b).then_some((slot, b))
        })
        .collect()
}

/// Trừ `qty` món `item_id` (bước đưa đồ của nhiệm vụ): lấy món "rẻ" trước, tức chưa cường hoá, phẩm chất thấp, đã
/// khoá, rồi tới ô có số thứ tự lớn; ô hết thì bỏ. Không đủ thì không trừ và trả `false`.
pub fn remove(bag: &mut Vec<BagItem>, item_id: u32, qty: u32) -> bool {
    if count(bag, item_id) < qty {
        return false;
    }
    let mut order: Vec<usize> = (0..bag.len())
        .filter(|&i| bag[i].item_id == item_id)
        .collect();
    order.sort_by_key(|&i| {
        let b = &bag[i];
        (b.plus, b.quality, !b.locked, std::cmp::Reverse(b.slot))
    });
    let mut left = qty;
    for i in order {
        let b = &mut bag[i];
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

/// Sắp xếp túi như nút Sắp xếp của game gốc (`c2s/1257`, I1): dồn các món về đầu túi, đánh số lại ô từ 0, giữ
/// nguyên thứ tự; không gộp chồng.
pub fn sort(bag: &mut [BagItem]) {
    bag.sort_by_key(|b| b.slot);
    for (i, b) in bag.iter_mut().enumerate() {
        b.slot = i as u8;
    }
}

/// Độ bền hợp lệ theo dữ liệu hiện tại: món không có độ bền thì 0, món có thì không quá độ bền tối đa (dữ liệu đổi,
/// hay món có từ trước migration 0008). Món dữ liệu hiện không có thì giữ nguyên, để khi món được khai lại không bị
/// coi là hỏng. Gọi lúc vào game.
pub fn normalize(cat: &Catalog, p: &mut Player) {
    let fix = |item_id: u32, durability: &mut u32| {
        if cat.item(item_id).is_some() {
            *durability = (*durability).min(cat.max_durability(item_id));
        }
    };
    for b in &mut p.bag {
        fix(b.item_id, &mut b.durability);
    }
    for e in &mut p.equipment {
        fix(e.item_id, &mut e.durability);
    }
}

/// Món có độ bền mà đã hỏng (độ bền 0): không cộng chỉ số.
pub fn broken(cat: &Catalog, item_id: u32, durability: u32) -> bool {
    durability == 0 && cat.max_durability(item_id) > 0
}

/// Hao độ bền sau một trận: mỗi món đang mặc còn độ bền mất `1 + extra[ô]` (không xuống dưới 0). Trả các câu báo của
/// game gốc: "X sắp hỏng, hãy sửa" khi vừa xuống tới `WARN_PERCENT`% độ bền tối đa, "X đã hỏng" khi vừa về 0.
pub fn wear(cat: &Catalog, p: &mut Player, extra: &[u32; EquipSlot::ALL.len()]) -> Vec<String> {
    let mut notices = Vec::new();
    for e in &mut p.equipment {
        let max = cat.max_durability(e.item_id);
        if max == 0 || e.durability == 0 {
            continue;
        }
        let before = e.durability;
        let lose = 1 + extra.get(e.slot as usize).copied().unwrap_or(0);
        e.durability = before.saturating_sub(lose);
        let warn = max * WARN_PERCENT / 100;
        let name = cat.item_name(e.item_id);
        if e.durability == 0 {
            notices.push(format!("{name} đã hỏng"));
        } else if before > warn && e.durability <= warn {
            notices.push(format!("{name} sắp hỏng, hãy sửa"));
        }
    }
    notices
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_starter_bag_follows_the_data() {
        let cat = Catalog::sample();
        let bag = starter_bag(&cat);
        assert_eq!(
            bag.iter()
                .map(|b| (b.slot, b.item_id, b.qty, b.durability))
                .collect::<Vec<_>>(),
            [(0, 1, 10, 0), (1, 2, 10, 0), (2, 3, 1, 60), (3, 4, 1, 60)],
            "trang bị mới đầy độ bền (mặc định 60), bình không có độ bền"
        );
        assert_eq!(cat.item_name(1), "Bình máu nhỏ");
        assert_eq!(cat.item_name(999), "Vật phẩm #999");
    }

    #[test]
    fn add_stacks_first_then_uses_free_slots() {
        let cat = Catalog::sample();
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
        let cat = Catalog::sample();
        let mut bag: Vec<BagItem> = (0..BAG_CAPACITY)
            .map(|slot| BagItem {
                slot,
                item_id: 3,
                qty: 1,
                durability: 60,
                ..Default::default()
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
            durability: 0,
            ..Default::default()
        };
        assert!(add(&cat, &mut bag, &[(1, 1)]));
        assert!(!add(&cat, &mut bag, &[(1, 1)]));
    }

    #[test]
    fn remove_and_take_at() {
        let cat = Catalog::sample();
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

    #[test]
    fn sort_closes_the_gaps_and_keeps_the_order() {
        let cat = Catalog::sample();
        let mut bag = starter_bag(&cat);
        bag.remove(1);
        bag[2].slot = 9;
        sort(&mut bag);
        assert_eq!(
            bag.iter().map(|b| (b.slot, b.item_id)).collect::<Vec<_>>(),
            [(0, 1), (1, 3), (2, 4)]
        );
    }

    fn wearing(durability: u32) -> Player {
        use crate::store::{Character, Equipped};
        Player {
            character: Character::default(),
            bag: Vec::new(),
            quests: Vec::new(),
            equipment: vec![
                Equipped {
                    slot: 0,
                    item_id: 3,
                    durability,
                    ..Default::default()
                },
                Equipped {
                    slot: 1,
                    item_id: 4,
                    durability: 60,
                    ..Default::default()
                },
            ],
            skills: Vec::new(),
            ..Default::default()
        }
    }

    #[test]
    fn wear_warns_at_ten_percent_and_breaks_at_zero() {
        let cat = Catalog::sample();
        let mut p = wearing(8);
        assert!(wear(&cat, &mut p, &[0; 6]).is_empty(), "8 → 7: chưa báo");
        assert_eq!(wear(&cat, &mut p, &[0; 6]), ["Kiếm gỗ sắp hỏng, hãy sửa"]);
        assert_eq!(p.equipment[0].durability, 6);
        assert!(wear(&cat, &mut p, &[0; 6]).is_empty(), "đã báo rồi");
        assert_eq!(wear(&cat, &mut p, &[9, 0, 0, 0, 0, 0]), ["Kiếm gỗ đã hỏng"]);
        assert_eq!(
            (p.equipment[0].durability, p.equipment[1].durability),
            (0, 56)
        );
        assert!(broken(&cat, 3, 0) && !broken(&cat, 1, 0));
        assert!(wear(&cat, &mut p, &[0; 6]).is_empty(), "hỏng rồi thì thôi");
        assert_eq!(p.equipment[0].durability, 0);
        // Hao nhiều một lúc vẫn báo sắp hỏng nếu chưa về 0.
        let mut p = wearing(10);
        assert_eq!(
            wear(&cat, &mut p, &[5, 0, 0, 0, 0, 0]),
            ["Kiếm gỗ sắp hỏng, hãy sửa"]
        );
    }

    #[test]
    fn normalize_follows_the_data() {
        let cat = Catalog::sample();
        let mut p = wearing(i32::MAX as u32);
        p.bag = vec![BagItem {
            slot: 0,
            item_id: 1,
            qty: 3,
            durability: i32::MAX as u32,
            ..Default::default()
        }];
        normalize(&cat, &mut p);
        assert_eq!((p.equipment[0].durability, p.bag[0].durability), (60, 0));
    }

    #[test]
    fn locked_and_unlocked_items_never_share_a_slot() {
        let cat = Catalog::sample();
        let mut bag = Vec::new();
        assert!(add_grants(
            &cat,
            &mut bag,
            &[Grant::new(1, 5), Grant::locked(1, 3), Grant::new(1, 2)]
        ));
        assert_eq!(
            bag.iter()
                .map(|b| (b.slot, b.qty, b.locked))
                .collect::<Vec<_>>(),
            [(0, 7, false), (1, 3, true)]
        );
        let before = bag.clone();
        assert!(add_grants(&cat, &mut bag, &[Grant::locked(1, 1)]));
        take_at(&mut bag, 0, 7);
        assert_eq!(
            changed_slots(&before, &bag),
            [
                (0, None),
                (
                    1,
                    Some(BagItem {
                        slot: 1,
                        item_id: 1,
                        qty: 4,
                        locked: true,
                        ..Default::default()
                    })
                )
            ]
        );
    }

    #[test]
    fn a_quest_takes_the_cheapest_copies_first() {
        let item = |slot, plus, locked| BagItem {
            slot,
            item_id: 3,
            qty: 1,
            plus,
            locked,
            ..Default::default()
        };
        let mut bag = vec![item(0, 0, true), item(1, 3, false), item(2, 0, false)];
        assert!(remove(&mut bag, 3, 2));
        assert_eq!(
            bag.iter().map(|b| (b.slot, b.plus)).collect::<Vec<_>>(),
            [(1, 3)],
            "món +3 còn lại"
        );
    }
}
