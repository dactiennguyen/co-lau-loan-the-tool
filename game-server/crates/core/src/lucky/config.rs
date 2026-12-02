//! `[lucky_flip]` của `data/world.toml` (mục `lucky_flip` của trang quản trị): vé, số lượt của Lật x10, giới hạn ngày,
//! bảng quà. Luật: docs/rules/lucky.md#cấu-hình

use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use crate::data::Catalog;
use crate::wallet::Currency;

const PRIZES_MAX: usize = 100;
const QTY_MAX: u32 = 999;
const MONEY_MAX: u32 = 1_000_000;
const BATCH_MAX: u8 = 10;

fn one() -> u32 {
    1
}

fn yes() -> bool {
    true
}

/// Một quà của bảng: món (hay tiền 40–42) với số lượng bốc đều trong `min..=max`, chọn theo `weight`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct LuckyPrize {
    pub weight: u32,
    pub item: u32,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
    /// Món vào túi đã khoá giao dịch (tiền thì bỏ qua).
    #[serde(default = "yes")]
    pub locked: bool,
}

/// Bảng quà trống thì trò lật hình tắt.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct LuckyRules {
    /// Vé mỗi lượt lật (game gốc đếm vật phẩm 39 Vé may mắn trong túi, `sqin.a(39)`).
    pub ticket: u32,
    /// Số lượt của nút Lật x10.
    pub batch: u8,
    /// Số lượt tối đa mỗi ngày (giờ Việt Nam), 0 là không giới hạn.
    pub daily_max: u32,
    pub prizes: Vec<LuckyPrize>,
}

impl Default for LuckyRules {
    fn default() -> Self {
        LuckyRules {
            ticket: crate::lucky::TICKET,
            batch: BATCH_MAX,
            daily_max: 0,
            prizes: Vec::new(),
        }
    }
}

impl LuckyRules {
    pub fn enabled(&self) -> bool {
        !self.prizes.is_empty()
    }

    pub fn total_weight(&self) -> u64 {
        self.prizes.iter().map(|p| p.weight as u64).sum()
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.lucky_flip;
    if r.enabled() && cat.item(r.ticket).is_none() {
        out.push(format!("lucky_flip: vé {} không có", r.ticket));
    }
    if r.batch == 0 || r.batch > BATCH_MAX {
        out.push(format!("lucky_flip: batch cần 1–{BATCH_MAX}"));
    }
    if r.prizes.len() > PRIZES_MAX {
        out.push(format!("lucky_flip: tối đa {PRIZES_MAX} quà"));
    }
    if r.enabled() && r.total_weight() == 0 {
        out.push("lucky_flip: tổng weight phải > 0".into());
    }
    let mut seen = HashSet::new();
    for p in &r.prizes {
        let at = format!("lucky_flip: quà {}", p.item);
        let most = if Currency::of_item(p.item).is_some() {
            MONEY_MAX
        } else if cat.item(p.item).is_some() {
            QTY_MAX
        } else {
            out.push(format!("{at} không có"));
            continue;
        };
        if p.min == 0 || p.min > p.max || p.max > most {
            out.push(format!("{at} cần 1 ≤ min ≤ max ≤ {most}"));
        }
        if !seen.insert((p.item, p.min, p.max, p.locked)) {
            out.push(format!("{at} khai hai lần"));
        }
    }
}
