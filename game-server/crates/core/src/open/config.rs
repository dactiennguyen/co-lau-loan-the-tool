//! `[[open]]` của `data/world.toml`: món đập hay mở được, phí, bảng quà. Luật: docs/rules/open.md#cấu-hình

use std::collections::HashSet;

use serde::Deserialize;

use crate::data::{Catalog, XU_MAX};
use crate::wallet::Currency;

const GIFTS_MAX: usize = 50;
const QTY_MAX: u32 = 999;
const MONEY_MAX: u32 = 1_000_000;

fn one() -> u32 {
    1
}

/// Một phần quà: `item` (hay tiền 40–42) với số lượng bốc đều trong `min..=max`, chọn theo `weight`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct OpenGift {
    pub weight: u32,
    pub item: u32,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct OpenDef {
    pub item: u32,
    pub fee: u64,
    /// 0 Xu, 1 Xu khóa, 2 Lượng (như loại tiền trong gói tin).
    pub currency: u8,
    pub gifts: Vec<OpenGift>,
}

impl OpenDef {
    pub fn currency(&self) -> Currency {
        Currency::from_u8(self.currency).unwrap_or(Currency::XuKhoa)
    }

    pub fn total_weight(&self) -> u64 {
        self.gifts.iter().map(|g| g.weight as u64).sum()
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = HashSet::new();
    for o in &cat.opens {
        let at = format!("open {}", o.item);
        if !seen.insert(o.item) {
            out.push(format!("{at}: khai hai lần"));
        }
        if cat.item(o.item).is_none() {
            out.push(format!("{at}: vật phẩm không có"));
        }
        if Currency::from_u8(o.currency).is_none() {
            out.push(format!("{at}: currency {} ngoài 0..=2", o.currency));
        }
        if o.fee > XU_MAX {
            out.push(format!("{at}: phí quá {XU_MAX}"));
        }
        if o.gifts.is_empty() || o.gifts.len() > GIFTS_MAX || o.total_weight() == 0 {
            out.push(format!("{at}: cần 1–{GIFTS_MAX} phần quà, tổng weight > 0"));
        }
        for g in &o.gifts {
            let most = if Currency::of_item(g.item).is_some() {
                MONEY_MAX
            } else if cat.item(g.item).is_some() {
                QTY_MAX
            } else {
                out.push(format!("{at}: quà {} không có", g.item));
                continue;
            };
            if g.min == 0 || g.min > g.max || g.max > most {
                out.push(format!("{at}: quà {} cần 1 ≤ min ≤ max ≤ {most}", g.item));
            }
        }
    }
}
