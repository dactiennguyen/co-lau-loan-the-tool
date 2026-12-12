//! Bảng `[[craft]]` của `data/world.toml`: công thức Chế tạo ở Pháp sư. Luật: docs/rules/craft.md#cấu-hình

use crate::common::Quality;
use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, EquipSlot, XU_MAX};
use crate::gear::Stat;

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
    /// Trang bị ngẫu nhiên (`slot`): chỉ bốc trong các món này, `[mã, trọng số]` (admin lưu phần vạn mỗi giới tính; project
    /// đặt 10/12 theo yêu cầu người dùng). Nhân vật chỉ bốc món đúng giới tính hay món chung, tỉ lệ = trọng số / tổng của
    /// các món đó. Trống (mặc định): chia đều mọi trang bị cùng ô, cùng cấp, đúng giới tính như cũ.
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub items: Vec<(u32, u16)>,
    /// Món ra lấy hệ của nhân vật chế thay cho hệ ngẫu nhiên (Băng Kiếm, project đặt 12/12 theo yêu cầu người dùng).
    #[serde(default, skip_serializing_if = "std::ops::Not::not")]
    pub own_element: bool,
    /// Chỉ số cố định của món ra (`roll`) thay cho chỉ số bốc: `lines` mọi hệ có, rồi dòng của hệ món
    /// (`element_lines`). Số là số đã tính phẩm chất (không nhân thêm), cường hoá cộng như mọi món. Trống: bốc như cũ.
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub lines: Vec<FixedLine>,
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub element_lines: Vec<ElementLines>,
}

/// Một dòng chỉ số cố định của món chế.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct FixedLine {
    pub stat: Stat,
    pub value: u32,
}

/// Các dòng cố định thêm cho món ra hệ `element`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ElementLines {
    pub element: u8,
    pub lines: Vec<FixedLine>,
}

impl CraftOutput {
    /// Có chỉ số cố định (`lines` hay `element_lines`).
    pub fn has_fixed_lines(&self) -> bool {
        !self.lines.is_empty() || self.element_lines.iter().any(|e| !e.lines.is_empty())
    }

    /// Các dòng cố định của món ra hệ `element`: dòng chung rồi dòng của hệ đó.
    pub fn fixed_lines(&self, element: u8) -> Vec<(Stat, u32)> {
        self.lines
            .iter()
            .chain(
                self.element_lines
                    .iter()
                    .filter(|e| e.element == element)
                    .flat_map(|e| &e.lines),
            )
            .map(|l| (l.stat, l.value))
            .collect()
    }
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
    /// Tỉ lệ % trang bị ngẫu nhiên ra Sử Thi thay cho `quality` (0: luôn `quality`). Bản cũ của `quality_weights`.
    #[serde(default)]
    pub epic_rate: u8,
    /// Trọng số ra từng phẩm chất của trang bị ngẫu nhiên, theo mã phẩm chất `[Thường, Hiếm, Quý, Sử Thi]`: tỉ lệ = trọng
    /// số / tổng (admin lưu theo điểm phần vạn, 100% = 10 000; project đặt 10/12 theo yêu cầu người dùng). Toàn 0: dùng
    /// `quality` và `epic_rate` như bản cũ ([`Self::quality_odds`]).
    #[serde(default)]
    pub quality_weights: [u16; QUALITIES],
    /// Món ra luôn khoá giao dịch. Bản cũ của `lock_rate`.
    #[serde(default)]
    pub locked: bool,
    /// Tỉ lệ món ra khoá giao dịch, phần vạn (10 000 = luôn khoá, 0 = không khoá; project đặt 10/12 theo yêu cầu người
    /// dùng, như % không khoá của rương rơi). Trống: theo `locked` ([`Self::lock_odds`]). Trả phí bằng Xu khóa hay lấy phải
    /// bản khoá của `lock_from` thì vẫn luôn khoá.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub lock_rate: Option<u16>,
    /// Lấy phải bản khoá giao dịch của một trong các nguyên liệu này (bản khoá lấy trước) thì món ra khoá [Đo CR1 lời cửa
    /// sổ cánh, Băng Kiếm: "Kim, Huyết khoá dùng trước, có dùng thì … khoá giao dịch"].
    #[serde(default)]
    pub lock_from: Vec<u32>,
}

/// Số phẩm chất (`Quality`, mã 0..=3), độ dài của `quality_weights`.
pub const QUALITIES: usize = Quality::MAX_ID as usize + 1;

/// Thang của `lock_rate`: phần vạn.
pub const LOCK_SCALE: u16 = 10_000;

impl CraftDef {
    /// Phần vạn món ra khoá: `lock_rate` nếu có (chặn ở 10 000), không thì 10 000 khi `locked`, 0 khi không.
    pub fn lock_odds(&self) -> u16 {
        match self.lock_rate {
            Some(r) => r.min(LOCK_SCALE),
            None if self.locked => LOCK_SCALE,
            None => 0,
        }
    }

    /// Trọng số ra từng phẩm chất (`[Thường, Hiếm, Quý, Sử Thi]`): `quality_weights` nếu có, không thì suy từ bản cũ trên
    /// thang 100 (`quality`, cộng `epic_rate`% Sử Thi khi `quality` dưới Sử Thi).
    pub fn quality_odds(&self) -> [u16; QUALITIES] {
        if self.quality_weights.iter().any(|&w| w > 0) {
            return self.quality_weights;
        }
        let mut r = [0u16; QUALITIES];
        let q = (self.quality as usize).min(QUALITIES - 1);
        let epic = Quality::Epic.id() as usize;
        let e = if q < epic {
            self.epic_rate.min(100) as u16
        } else {
            0
        };
        r[q] = 100 - e;
        r[epic] += e;
        r
    }
}

pub const GROUP_GEAR: u8 = 0;
pub const GROUP_WINGS: u8 = 1;
pub const GROUP_ICE_SWORD: u8 = 2;

const INPUTS_MAX: usize = 8;
const QTY_MAX: u16 = 999;
/// Trần một dòng chỉ số cố định, như trần của bảng `[gear]`.
const FIXED_LINE_MAX: u32 = 100_000;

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
        if c.lock_rate.is_some_and(|r| r > LOCK_SCALE) {
            out.push(format!("{at}: lock_rate 0–{LOCK_SCALE}"));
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
                // Như ô chọn của admin: cùng ô, cùng cấp món ra, không phải trang bị cố định.
                for &(id, _) in &o.items {
                    if !cat
                        .item(id)
                        .and_then(|i| i.equip.as_ref())
                        .is_some_and(|e| e.slot == slot && e.level == o.level && !e.fixed)
                    {
                        out.push(format!(
                            "{at}: output.items {id} không phải trang bị {slot:?} cấp {} (không cố định)",
                            o.level
                        ));
                    }
                }
                if !o.items.is_empty() && o.items.iter().all(|&(_, w)| w == 0) {
                    out.push(format!(
                        "{at}: output.items cần ít nhất một món trọng số > 0"
                    ));
                }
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
                if !o.items.is_empty() {
                    out.push(format!("{at}: output.items chỉ dùng với slot"));
                }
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
        fixed_problems(cat, &at, o, out);
        if o.qty == 0 || o.qty > QTY_MAX {
            out.push(format!("{at}: qty 1–{QTY_MAX}"));
        }
    }
}

/// Hệ theo nhân vật, chỉ số cố định: chỉ cho món cố định bốc chỉ số (`roll`); mỗi hệ có thật và khai một lần; một món
/// không trùng chỉ số; số 1..=`FIXED_LINE_MAX`.
fn fixed_problems(cat: &Catalog, at: &str, o: &CraftOutput, out: &mut Vec<String>) {
    if (o.own_element || o.has_fixed_lines()) && !o.roll {
        out.push(format!(
            "{at}: own_element, lines, element_lines chỉ dùng với roll = true"
        ));
    }
    let mut seen = HashSet::new();
    for e in &o.element_lines {
        if !cat.elements.iter().any(|d| d.id == e.element) || !seen.insert(e.element) {
            out.push(format!(
                "{at}: element_lines hệ {} không có hay khai hai lần",
                e.element
            ));
        }
    }
    let mut elements: Vec<u8> = cat.elements.iter().map(|d| d.id).collect();
    if elements.is_empty() {
        elements.push(0);
    }
    for e in elements {
        let lines = o.fixed_lines(e);
        let mut stats = HashSet::new();
        for (stat, v) in lines {
            if !stats.insert(stat) || v == 0 || v > FIXED_LINE_MAX {
                out.push(format!(
                    "{at}: dòng cố định hệ {e}: {stat:?} trùng hay ngoài 1–{FIXED_LINE_MAX}"
                ));
            }
        }
    }
}
