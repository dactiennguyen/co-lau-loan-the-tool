//! `[[open]]` của `data/world.toml`: món đập hay mở được, phí, bảng quà. Luật: docs/rules/open.md#cấu-hình

use std::collections::HashSet;

use serde::Deserialize;

use crate::data::{Catalog, EquipSlot, XU_MAX};
use crate::smith::PLUS_MAX;
use crate::wallet::Currency;

const GIFTS_MAX: usize = 50;
const QTY_MAX: u32 = 999;
const MONEY_MAX: u32 = 1_000_000;
const POOLS_MAX: usize = 20;
const POOL_ITEMS_MAX: usize = 200;
/// Cấp nhân vật cao nhất một bảng được đòi.
const LEVEL_MAX: u16 = 1000;

fn one() -> u32 {
    1
}

/// Như phẩm chất mặc định của đồ rơi (`DropRoll::quality`, docs/rules/drops.md#bảng-đồ-rơi): 1 Hiếm.
fn rare() -> u8 {
    1
}

/// Một phần quà, chọn theo `weight`: hoặc `item` (hay tiền 40–42) với số lượng bốc đều trong `min..=max`, hoặc `gear`
/// (một trang bị theo cấp, giới tính và hệ của nhân vật).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct OpenGift {
    pub weight: u32,
    #[serde(default)]
    pub item: Option<u32>,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
    #[serde(default)]
    pub gear: Option<GearGift>,
}

impl OpenGift {
    pub fn item(weight: u32, item: u32, min: u32, max: u32) -> Self {
        OpenGift {
            weight,
            item: Some(item),
            min,
            max,
            gear: None,
        }
    }
}

/// Quà là một trang bị: chọn `pools` theo cấp nhân vật (dòng cuối có `min_level` ≤ cấp), lọc món đúng giới tính
/// (món không giới tính luôn được), bốc đều; món ra mang hệ của nhân vật, cường hoá `plus`, phẩm chất `quality`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct GearGift {
    pub plus: u8,
    #[serde(default = "rare")]
    pub quality: u8,
    pub pools: Vec<GearPool>,
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct GearPool {
    /// Cấp nhân vật thấp nhất dùng bảng này.
    pub min_level: u16,
    pub items: Vec<u32>,
}

impl GearGift {
    /// Bảng của nhân vật cấp `level`; `None` khi thấp hơn mọi bảng.
    pub fn pool(&self, level: u16) -> Option<&GearPool> {
        self.pools.iter().rev().find(|p| p.min_level <= level)
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct OpenDef {
    pub item: u32,
    pub fee: u64,
    /// 0 Xu, 1 Xu khóa, 2 Lượng (như loại tiền trong gói tin).
    pub currency: u8,
    /// Cấp nhân vật thấp nhất được mở (cấp mặc của món ở game gốc); 0 là không đòi.
    #[serde(default)]
    pub level: u16,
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

/// Món mặc được của giới tính `gender` (0 nam, 1 nữ): món không giới tính hay đúng giới tính.
pub fn fits_gender(cat: &Catalog, item: u32, gender: u8) -> bool {
    cat.item(item)
        .and_then(|i| i.equip.as_ref())
        .is_some_and(|e| e.gender.is_none_or(|g| g == gender))
}

fn gear_problems(cat: &Catalog, at: &str, o: &OpenDef, g: &GearGift, out: &mut Vec<String>) {
    if g.plus > PLUS_MAX {
        out.push(format!("{at}: gear plus {} ngoài 0..={PLUS_MAX}", g.plus));
    }
    if g.quality > 3 {
        out.push(format!("{at}: gear quality {} ngoài 0..=3", g.quality));
    }
    if g.pools.is_empty() || g.pools.len() > POOLS_MAX {
        out.push(format!("{at}: gear cần 1–{POOLS_MAX} bảng"));
    }
    if g.pools.windows(2).any(|w| w[0].min_level >= w[1].min_level) {
        out.push(format!("{at}: gear pools phải xếp min_level tăng dần"));
    }
    if let Some(first) = g.pools.first() {
        if first.min_level > o.level.max(1) {
            out.push(format!(
                "{at}: bảng gear đầu cần min_level ≤ level của món ({}), đang {}",
                o.level.max(1),
                first.min_level
            ));
        }
    }
    for p in &g.pools {
        let pat = format!("{at}: gear min_level {}", p.min_level);
        if p.items.is_empty() || p.items.len() > POOL_ITEMS_MAX {
            out.push(format!("{pat}: cần 1–{POOL_ITEMS_MAX} món"));
        }
        if p.min_level > LEVEL_MAX {
            out.push(format!("{pat}: min_level quá {LEVEL_MAX}"));
        }
        for &id in &p.items {
            let Some(eq) = cat.item(id).and_then(|i| i.equip.as_ref()) else {
                out.push(format!("{pat}: món {id} không có hay không phải trang bị"));
                continue;
            };
            if matches!(eq.slot, EquipSlot::Pet | EquipSlot::Wing) {
                out.push(format!("{pat}: món {id} là thú cưng hay cánh"));
            }
            if eq.level > p.min_level {
                out.push(format!(
                    "{pat}: món {id} cấp mặc {} cao hơn min_level",
                    eq.level
                ));
            }
        }
        for gender in [0, 1] {
            if !p.items.iter().any(|&id| fits_gender(cat, id, gender)) {
                out.push(format!("{pat}: không có món nào cho giới tính {gender}"));
            }
        }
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
        if o.level > LEVEL_MAX {
            out.push(format!("{at}: level quá {LEVEL_MAX}"));
        }
        if o.gifts.is_empty() || o.gifts.len() > GIFTS_MAX || o.total_weight() == 0 {
            out.push(format!("{at}: cần 1–{GIFTS_MAX} phần quà, tổng weight > 0"));
        }
        for g in &o.gifts {
            match (g.item, &g.gear) {
                (Some(item), None) => {
                    let most = if Currency::of_item(item).is_some() {
                        MONEY_MAX
                    } else if cat.item(item).is_some() {
                        QTY_MAX
                    } else {
                        out.push(format!("{at}: quà {item} không có"));
                        continue;
                    };
                    if g.min == 0 || g.min > g.max || g.max > most {
                        out.push(format!("{at}: quà {item} cần 1 ≤ min ≤ max ≤ {most}"));
                    }
                }
                (None, Some(gear)) => {
                    if g.min != 1 || g.max != 1 {
                        out.push(format!("{at}: quà gear luôn 1 món, bỏ min, max"));
                    }
                    gear_problems(cat, &at, o, gear, out);
                }
                _ => out.push(format!("{at}: mỗi phần quà cần đúng một trong item, gear")),
            }
        }
    }
}
