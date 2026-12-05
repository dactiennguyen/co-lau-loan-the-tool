//! Bảng `[[craft]]` của `data/world.toml`: công thức Chế tạo ở Pháp sư. Luật: docs/rules/craft.md#cấu-hình

use crate::common::Quality;
use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, EquipSlot, XU_MAX};

fn one() -> u16 {
    1
}

fn hundred() -> u8 {
    100
}

/// Món ra: một món cố định (`item`) hay một trang bị ngẫu nhiên của ô `slot` và cấp mặc `level`. `roll`: món cố định là
/// trang bị (sáu ô có hệ) mà vẫn bốc hệ, chỉ số riêng và phẩm chất như trang bị ngẫu nhiên (Băng Kiếm, project đặt
/// 05/12 theo yêu cầu người dùng; game gốc chưa chế thật).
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
    #[serde(default)]
    pub roll: bool,
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct CraftDef {
    pub id: u16,
    /// Cửa sổ trong menu Chế tạo: 0 trang bị, 1 cánh, 2 Băng Kiếm (`GROUP_*`).
    pub group: u8,
    pub name: String,
    /// `[mã, số lượng]` mỗi lần làm.
    pub inputs: Vec<(u32, u16)>,
    /// Phí mỗi lần, trả bằng Xu (hay Xu khóa khi `xu_khoa`).
    #[serde(default)]
    pub xu: u64,
    /// Phí trả bằng "Xu khóa hoặc Xu" (Bậc I [Đo CR1]): Xu khóa nếu đủ, không thì Xu (thứ tự là project đặt); trả bằng
    /// Xu khóa thì món ra khoá giao dịch [Đo CR1: "Dùng Xu khóa thì trang bị chế ra khoá giao dịch"].
    #[serde(default)]
    pub xu_khoa: bool,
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
    /// Tỉ lệ % trang bị ngẫu nhiên ra Sử Thi thay cho `quality` (0: luôn `quality`).
    #[serde(default)]
    pub epic_rate: u8,
    /// Món ra luôn khoá giao dịch.
    #[serde(default)]
    pub locked: bool,
    /// Lấy phải bản khoá giao dịch của một trong các nguyên liệu này (bản khoá lấy trước) thì món ra khoá [Đo CR1 lời cửa
    /// sổ cánh, Băng Kiếm: "Kim, Huyết khoá dùng trước, có dùng thì … khoá giao dịch"].
    #[serde(default)]
    pub lock_from: Vec<u32>,
}

pub const GROUP_GEAR: u8 = 0;
pub const GROUP_WINGS: u8 = 1;
pub const GROUP_ICE_SWORD: u8 = 2;

const INPUTS_MAX: usize = 8;
const QTY_MAX: u16 = 999;

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = HashSet::new();
    for c in &cat.crafts {
        let at = format!("craft {}", c.id);
        if !seen.insert(c.id) {
            out.push(format!("{at}: khai hai lần"));
        }
        if c.name.trim().is_empty() || c.group > GROUP_ICE_SWORD {
            out.push(format!("{at}: cần tên, nhóm 0..={GROUP_ICE_SWORD}"));
        }
        if c.inputs.is_empty() || c.inputs.len() > INPUTS_MAX {
            out.push(format!("{at}: cần 1–{INPUTS_MAX} nguyên liệu"));
        }
        for &(id, q) in c.inputs.iter().chain(&c.fail_lose) {
            if cat.item(id).is_none() || q == 0 || q > QTY_MAX {
                out.push(format!("{at}: nguyên liệu {id} ×{q} không hợp lệ"));
            }
        }
        if c.xu_khoa && c.xu == 0 {
            out.push(format!("{at}: xu_khoa cần phí xu > 0"));
        }
        for id in &c.lock_from {
            if !c.inputs.iter().any(|&(i, _)| i == *id) {
                out.push(format!("{at}: lock_from {id} không phải nguyên liệu"));
            }
        }
        if c.xu > XU_MAX
            || c.rate == 0
            || c.rate > 100
            || c.epic_rate > 100
            || !Quality::is_valid_id(c.quality)
        {
            out.push(format!(
                "{at}: xu ≤ {XU_MAX}, rate 1–100, epic_rate 0–100, quality 0..=3"
            ));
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
                } else if o.roll
                    && (o.qty != 1
                        || !crate::gear::has_element_part(cat, id)
                        || !crate::gear::rollable(cat, id))
                {
                    out.push(format!(
                        "{at}: roll cần món ra là trang bị bốc chỉ số được (sáu ô có hệ), qty 1"
                    ));
                }
            }
            _ => out.push(format!("{at}: output cần đúng một trong item, slot")),
        }
        if o.qty == 0 || o.qty > QTY_MAX {
            out.push(format!("{at}: qty 1–{QTY_MAX}"));
        }
    }
}
