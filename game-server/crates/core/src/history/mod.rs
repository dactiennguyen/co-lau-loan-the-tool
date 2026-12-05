//! Lịch sử nhận, mất đồ của người chơi (docs/rules/admin.md#lịch-sử-trận-và-đồ): so đồ đang có trước và sau một thao
//! tác, ra từng dòng được, mất. Túi đồ và đồ đang mặc tính chung (mặc, tháo đồ không ra dòng nào); Xu, Xu khóa, Lượng
//! là món `wallet::MONEY_*`. Cùng chỗ: dòng Lịch sử đập, mở (`Action`), đăng nhập (`LoginResult`…), Nhật ký nhân vật
//! (`journal`).

mod action;
mod journal;
mod login;

pub use action::*;
pub use journal::*;
pub use login::*;

use std::collections::BTreeMap;

use crate::model::{BagItem, Character, Equipped, Player};
use crate::wallet::{MONEY_LUONG, MONEY_XU, MONEY_XU_KHOA};

/// Một dòng được (`qty > 0`) hay mất (`qty < 0`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Delta {
    pub item_id: u32,
    pub qty: i64,
    pub plus: u8,
    pub quality: u8,
    pub roll: u32,
    /// Hệ của món (0 không hệ; tiền 0).
    pub element: u8,
    /// Cờ khoá (không bán, không giao dịch được); tiền `false`.
    pub locked: bool,
    /// Tổng món này (mọi bản, mọi ô) sau thao tác; tiền là số dư.
    pub balance_after: i64,
}

/// Cùng món mà khác cấp cường hoá, phẩm chất, mã bốc, hệ hay cờ khoá là hai dòng (đổi +4 thành +5, Đổi hệ ra một dòng
/// mất, một dòng được), để mỗi dòng mất đủ thông tin tạo lại đúng món đó (hoàn đồ, docs/rules/admin.md#hoàn-đồ).
type Key = (u32, u8, u8, u32, u8, bool);

/// Đồ đang có của một nhân vật, gom theo `Key`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Holdings {
    items: BTreeMap<Key, i64>,
}

impl Holdings {
    pub fn of(c: &Character, bag: &[BagItem], equipment: &[Equipped]) -> Self {
        let mut items = BTreeMap::new();
        for (id, v) in [
            (MONEY_XU, c.xu),
            (MONEY_XU_KHOA, c.xu_khoa),
            (MONEY_LUONG, c.luong),
        ] {
            items.insert((id, 0, 0, 0, 0, false), v.min(i64::MAX as u64) as i64);
        }
        for b in bag {
            *items
                .entry((b.item_id, b.plus, b.quality, b.roll, b.element, b.locked))
                .or_insert(0) += b.qty as i64;
        }
        for e in equipment {
            *items
                .entry((e.item_id, e.plus, e.quality, e.roll, e.element, e.locked))
                .or_insert(0) += 1;
        }
        Self { items }
    }

    pub fn of_player(p: &Player) -> Self {
        Self::of(&p.character, &p.bag, &p.equipment)
    }

    fn total(&self, item_id: u32) -> i64 {
        self.items
            .range(
                (item_id, 0, 0, 0, 0, false)..=(item_id, u8::MAX, u8::MAX, u32::MAX, u8::MAX, true),
            )
            .map(|(_, v)| v)
            .sum()
    }
}

/// Các dòng khác nhau giữa `before` và `after`, theo mã món.
pub fn diff(before: &Holdings, after: &Holdings) -> Vec<Delta> {
    let mut keys: Vec<&Key> = before.items.keys().chain(after.items.keys()).collect();
    keys.sort();
    keys.dedup();
    keys.into_iter()
        .filter_map(|k| {
            let a = before.items.get(k).copied().unwrap_or(0);
            let b = after.items.get(k).copied().unwrap_or(0);
            (a != b).then(|| Delta {
                item_id: k.0,
                qty: b - a,
                plus: k.1,
                quality: k.2,
                roll: k.3,
                element: k.4,
                locked: k.5,
                balance_after: after.total(k.0),
            })
        })
        .collect()
}

#[cfg(test)]
mod tests;
