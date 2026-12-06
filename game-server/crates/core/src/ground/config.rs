//! Bảng `[ground]` và `[[drop_band]]` của `data/world.toml`. Luật: docs/rules/drops.md#cấu-hình

use crate::common::Quality;
use serde::{Deserialize, Serialize};

use crate::data::Catalog;
use crate::wallet::Currency;

#[derive(Debug, Clone, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct GroundRules {
    pub protect_secs: u32,
    pub expire_secs: u32,
    /// Để giữ bộ nhớ; đủ thì món cũ nhất bị bỏ.
    pub max_per_map: u32,
    pub spacing: u16,
    /// Sự kiện Xu khóa: mỗi đống Xu khóa của quái nhân `xu_khoa_percent`% (game gốc 200 cho cả server từ 22/11 09:02).
    pub xu_khoa_percent: u32,
}

impl Default for GroundRules {
    fn default() -> Self {
        Self {
            protect_secs: 16,
            expire_secs: 600,
            max_per_map: 200,
            spacing: 32,
            xu_khoa_percent: 100,
        }
    }
}

/// `quality` chỉ áp cho trang bị.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct DropRoll {
    pub chance: f64,
    pub items: Vec<u32>,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
    #[serde(default = "one_u8")]
    pub quality: u8,
    /// Phần 0..1 số lần dòng này ra mà món không khóa giao dịch; 0 là luôn khóa. Tiền trong `items` luôn bỏ qua
    /// (docs/rules/drops.md#không-khóa).
    #[serde(default, skip_serializing_if = "is_zero")]
    pub unlocked: f64,
}

/// Để `serde` bỏ trường `unlocked` bằng 0 khi ghi: JSON, TOML và dấu mặc định của bản sửa giữ y như trước khi có trường.
pub(crate) fn is_zero(v: &f64) -> bool {
    *v == 0.0
}

/// `unlocked` của một dòng rơi: trong 0..1, và khác 0 chỉ khi dòng ra được món không phải tiền (`money`: chỉ có tiền).
pub(crate) fn check_unlocked(out: &mut Vec<String>, at: &str, unlocked: f64, money: bool) {
    if !(0.0..=1.0).contains(&unlocked) {
        out.push(format!("{at}: unlocked {unlocked} ngoài 0..1"));
    } else if unlocked > 0.0 && money {
        out.push(format!(
            "{at}: tiền không có khóa hay không khóa, unlocked phải là 0"
        ));
    }
}

fn one() -> u32 {
    1
}

fn one_u8() -> u8 {
    1
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct DropBand {
    pub min_level: u16,
    pub max_level: u16,
    pub rolls: Vec<DropRoll>,
}

pub fn band(cat: &Catalog, level: u16) -> Option<&DropBand> {
    cat.drop_bands
        .iter()
        .find(|b| (b.min_level..=b.max_level).contains(&level))
}

const MONEY_MAX: u32 = 1_000_000;
const QTY_MAX: u32 = 999;
const ROLLS_MAX: usize = 20;

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let g = &cat.ground;
    if !(1..=86_400).contains(&g.expire_secs) || g.protect_secs > g.expire_secs {
        out.push(
            "ground: expire_secs phải từ 1 tới 86400, protect_secs không quá expire_secs".into(),
        );
    }
    if !(1..=1000).contains(&g.max_per_map) || g.spacing > 1000 {
        out.push("ground: max_per_map phải từ 1 tới 1000, spacing tối đa 1000".into());
    }
    let mut bands: Vec<&DropBand> = cat.drop_bands.iter().collect();
    bands.sort_by_key(|b| b.min_level);
    for w in bands.windows(2) {
        if w[1].min_level <= w[0].max_level {
            out.push(format!(
                "drop_band {}–{} chồng lên {}–{}",
                w[1].min_level, w[1].max_level, w[0].min_level, w[0].max_level
            ));
        }
    }
    if !(1..=1_000).contains(&cat.ground.xu_khoa_percent) {
        out.push("ground: xu_khoa_percent cần 1–1000".into());
    }
    for b in &cat.drop_bands {
        let at = format!("drop_band {}–{}", b.min_level, b.max_level);
        if b.min_level == 0 || b.min_level > b.max_level {
            out.push(format!("{at}: cần 1 ≤ min_level ≤ max_level"));
        }
        if b.rolls.len() > ROLLS_MAX {
            out.push(format!("{at}: quá {ROLLS_MAX} lần bốc"));
        }
        for r in &b.rolls {
            if !(0.0..=1.0).contains(&r.chance) {
                out.push(format!("{at}: chance {} ngoài 0..1", r.chance));
            }
            if r.items.is_empty() {
                out.push(format!("{at}: lần bốc không có món nào (items)"));
            }
            let money = r.items.iter().all(|&i| Currency::of_item(i).is_some());
            check_unlocked(out, &at, r.unlocked, money && !r.items.is_empty());
            if !Quality::is_valid_id(r.quality) {
                out.push(format!("{at}: phẩm chất {} ngoài 0..=3", r.quality));
            }
            for &id in &r.items {
                let most = if Currency::of_item(id).is_some() {
                    MONEY_MAX
                } else if cat.item(id).is_some() {
                    QTY_MAX
                } else {
                    out.push(format!("{at}: vật phẩm {id} không có"));
                    continue;
                };
                if r.min == 0 || r.min > r.max || r.max > most {
                    out.push(format!("{at}: vật phẩm {id} cần 1 ≤ min ≤ max ≤ {most}"));
                }
            }
        }
    }
}
