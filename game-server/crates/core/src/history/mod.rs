//! Lịch sử nhận, mất đồ của người chơi (docs/rules/admin.md#lịch-sử-trận-và-đồ): so đồ đang có trước và sau một thao
//! tác, ra từng dòng được, mất. Túi đồ, kho đồ và đồ đang mặc tính chung (mặc, tháo, cất, lấy ra không ra dòng nào); Xu, Kim
//! là món `wallet::MONEY_*`. Cùng chỗ: dòng Lịch sử đập, mở (`Action`), đăng nhập (`LoginResult`…), Nhật ký nhân vật
//! (`journal`).

mod action;
mod journal;
mod login;

pub use action::*;
pub use journal::*;
pub use login::*;

use std::collections::BTreeMap;

use crate::model::{BagItem, Character, Equipped, Gems, Player, Term};
use crate::wallet::{MONEY_KIM, MONEY_XU};

/// Một dòng được (`qty > 0`) hay mất (`qty < 0`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Delta {
    pub item_id: u32,
    pub qty: i64,
    pub plus: u8,
    pub quality: u8,
    pub roll: u64,
    /// Hệ của món (0 không hệ; tiền 0).
    pub element: u8,
    /// Cờ khoá (không bán, không giao dịch được); tiền `false`.
    pub locked: bool,
    /// Hạn dùng của món (cải trang).
    pub term: Term,
    /// Lỗ, bảo thạch, sao của món (mất món có đá thì dòng mất ghi đủ đá, docs/rules/smith.md#bảo-thạch).
    pub gems: Gems,
    /// Tổng món này (mọi bản, mọi ô) sau thao tác; tiền là số dư.
    pub balance_after: i64,
}

/// Cùng món mà khác cấp cường hoá, phẩm chất, mã bốc, hệ, cờ khoá hay lỗ / đá / sao là hai dòng (đổi +4 thành +5, Đổi hệ ra một dòng
/// mất, một dòng được), để mỗi dòng mất đủ thông tin tạo lại đúng món đó (hoàn đồ, docs/rules/admin.md#hoàn-đồ). Hạn dùng
/// không tách dòng: mặc cải trang lần đầu (bắt đầu đếm) hay hết hạn không phải được hay mất món.
type Key = (u32, u8, u8, u64, u8, bool, Gems);

/// Đồ đang có của một nhân vật, gom theo `Key`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Holdings {
    items: BTreeMap<Key, (i64, Term)>,
}

impl Holdings {
    /// `bags`: mọi món trong túi và trong kho.
    fn of<'a>(
        c: &Character,
        bags: impl Iterator<Item = &'a BagItem>,
        equipment: &[Equipped],
    ) -> Self {
        let mut items = BTreeMap::new();
        for (id, v) in [(MONEY_XU, c.xu), (MONEY_KIM, c.kim)] {
            let v = v.min(i64::MAX as u64) as i64;
            items.insert((id, 0, 0, 0, 0, false, Gems::NONE), (v, Term::Forever));
        }
        for b in bags {
            (items
                .entry((
                    b.item_id, b.plus, b.quality, b.roll, b.element, b.locked, b.gems,
                ))
                .or_insert((0, b.term)))
            .0 += b.qty as i64;
        }
        for e in equipment {
            (items
                .entry((
                    e.item_id, e.plus, e.quality, e.roll, e.element, e.locked, e.gems,
                ))
                .or_insert((0, e.term)))
            .0 += 1;
        }
        Self { items }
    }

    pub fn of_player(p: &Player) -> Self {
        Self::of(&p.character, p.bag.iter().chain(&p.stash), &p.equipment)
    }

    /// Cộng (trừ) một khoản tiền đã ghi lịch sử ở chỗ khác, để lần so sau không ghi lại.
    pub fn adjust_money(&mut self, c: crate::wallet::Currency, by: i64) {
        let key = (c.item_id(), 0, 0, 0, 0, false, Gems::NONE);
        self.items.entry(key).or_insert((0, Term::Forever)).0 += by;
    }

    fn total(&self, item_id: u32) -> i64 {
        self.items
            .range(
                (item_id, 0, 0, 0, 0, false, Gems::NONE)
                    ..=(
                        item_id,
                        u8::MAX,
                        u8::MAX,
                        u64::MAX,
                        u8::MAX,
                        true,
                        Gems {
                            holes: u8::MAX,
                            stars: u8::MAX,
                            sockets: [u8::MAX; 6],
                        },
                    ),
            )
            .map(|(_, v)| v.0)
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
            let (a, had) = before.items.get(k).copied().unwrap_or_default();
            let (b, has) = after.items.get(k).copied().unwrap_or_default();
            (a != b).then(|| Delta {
                item_id: k.0,
                qty: b - a,
                plus: k.1,
                quality: k.2,
                roll: k.3,
                element: k.4,
                locked: k.5,
                term: if b < a { had } else { has },
                gems: k.6,
                balance_after: after.total(k.0),
            })
        })
        .collect()
}

#[cfg(test)]
mod tests;
