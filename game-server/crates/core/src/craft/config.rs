//! Bảng `[[craft]]` của `data/world.toml`: công thức Chế tạo ở Pháp sư. Luật: docs/rules/craft.md#cấu-hình

use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, EquipSlot, XU_MAX};

fn one() -> u16 {
    1
}

fn hundred() -> u8 {
    100
}

/// Món ra: một món cố định (`item`) hay một trang bị ngẫu nhiên của ô `slot` và cấp mặc `level`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct CraftOutput {
    #[serde(default)]
    pub item: u32,
    #[serde(default)]
    pub slot: Option<EquipSlot>,
    #[serde(default)]
    pub level: u16,
    #[serde(default = "one")]
    pub qty: u16,
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct CraftDef {
    pub id: u16,
    /// Nhóm trong menu: 0 trang bị, 1 cánh, 2 Băng Kiếm, 3 đổi Băng Tâm.
    pub group: u8,
    pub name: String,
    /// `[mã, số lượng]` mỗi lần làm.
    pub inputs: Vec<(u32, u16)>,
    /// Phí mỗi lần, trả bằng Xu.
    #[serde(default)]
    pub xu: u64,
    /// Cấp nhân vật cần.
    #[serde(default)]
    pub level: u16,
    /// Tỉ lệ thành công %.
    #[serde(default = "hundred")]
    pub rate: u8,
    pub output: CraftOutput,
    /// Thất bại thì mất các món này thay cho `inputs` (rỗng: mất cả `inputs`).
    #[serde(default)]
    pub fail_lose: Vec<(u32, u16)>,
    /// Phẩm chất của trang bị ngẫu nhiên.
    #[serde(default)]
    pub quality: u8,
    /// Món ra khoá giao dịch.
    #[serde(default)]
    pub locked: bool,
    /// Làm nhiều lần trong một gói (Đổi 1, 5, hết).
    #[serde(default)]
    pub repeat: bool,
}

const INPUTS_MAX: usize = 8;
const QTY_MAX: u16 = 999;

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = HashSet::new();
    for c in &cat.crafts {
        let at = format!("craft {}", c.id);
        if !seen.insert(c.id) {
            out.push(format!("{at}: khai hai lần"));
        }
        if c.name.trim().is_empty() || c.group > 3 {
            out.push(format!("{at}: cần tên, nhóm 0..=3"));
        }
        if c.inputs.is_empty() || c.inputs.len() > INPUTS_MAX {
            out.push(format!("{at}: cần 1–{INPUTS_MAX} nguyên liệu"));
        }
        for &(id, q) in c.inputs.iter().chain(&c.fail_lose) {
            if cat.item(id).is_none() || q == 0 || q > QTY_MAX {
                out.push(format!("{at}: nguyên liệu {id} ×{q} không hợp lệ"));
            }
        }
        if c.xu > XU_MAX || c.rate == 0 || c.rate > 100 || c.quality > 3 {
            out.push(format!("{at}: xu ≤ {XU_MAX}, rate 1–100, quality 0..=3"));
        }
        let o = &c.output;
        match (o.item, o.slot) {
            (0, Some(slot)) => {
                if !cat.items.iter().any(|i| {
                    i.equip
                        .as_ref()
                        .is_some_and(|e| e.slot == slot && e.level == o.level && !e.fixed)
                }) {
                    out.push(format!(
                        "{at}: không có trang bị {:?} cấp {}",
                        slot, o.level
                    ));
                }
            }
            (id, None) if id != 0 => {
                if cat.item(id).is_none() {
                    out.push(format!("{at}: món ra {id} không có"));
                }
            }
            _ => out.push(format!("{at}: output cần đúng một trong item, slot")),
        }
        if o.qty == 0 || o.qty > QTY_MAX {
            out.push(format!("{at}: qty 1–{QTY_MAX}"));
        }
    }
}
