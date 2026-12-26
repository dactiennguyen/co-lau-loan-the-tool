//! Bảng `[[craft]]` của `data/world.toml`: công thức Chế tạo ở Pháp sư. Luật: docs/rules/craft.md#cấu-hình

use crate::common::Quality;
use std::borrow::Cow;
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
    /// Các dòng của món ra theo đúng thứ tự hiện, mỗi dòng một kiểu: cố định, theo hệ hay ngẫu nhiên ([`LineSlot`];
    /// project đặt theo yêu cầu chủ game cho Băng Kiếm). Có `slots` thì không dùng `lines`, `element_lines` (cách lưu cũ,
    /// đọc như dòng cố định rồi dòng theo hệ: [`Self::line_slots`]).
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub slots: Vec<LineSlot>,
}

/// Một dòng chỉ số của món chế có chỉ số do công thức đặt.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(tag = "kind", rename_all = "snake_case", deny_unknown_fields)]
pub enum LineSlot {
    /// Mọi hệ cùng một chỉ số và số.
    Fixed { stat: Stat, value: u32 },
    /// Mỗi hệ một chỉ số; hệ không khai thì món hệ đó không có dòng này.
    Element { lines: Vec<ElementLine> },
    /// Bốc một chỉ số trong `pool`, mỗi chỉ số cùng cơ hội, số đều trong `min..=max`; bỏ chỉ số đã có ở dòng khác.
    Random { pool: Vec<RandomStat> },
}

/// Chỉ số của một hệ trong dòng theo hệ.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ElementLine {
    pub element: u8,
    pub stat: Stat,
    pub value: u32,
}

/// Một chỉ số bốc được của dòng ngẫu nhiên (số đã tính phẩm chất như dòng cố định).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct RandomStat {
    pub stat: Stat,
    pub min: u32,
    pub max: u32,
}

/// Trộn vào hạt giống của dòng ngẫu nhiên, để hạt nhỏ liền nhau không ra dãy số giống nhau.
const RANDOM_LINE_SEED: u64 = 0x9E37_79B9_7F4A_7C15;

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
    /// Có chỉ số do công thức đặt (`slots`, hay cách lưu cũ `lines`, `element_lines`).
    pub fn has_fixed_lines(&self) -> bool {
        !self.slots.is_empty()
            || !self.lines.is_empty()
            || self.element_lines.iter().any(|e| !e.lines.is_empty())
    }

    /// Có dòng ngẫu nhiên.
    pub fn has_random_lines(&self) -> bool {
        self.slots
            .iter()
            .any(|s| matches!(s, LineSlot::Random { pool } if !pool.is_empty()))
    }

    /// Các dòng theo thứ tự: `slots`, hay cách lưu cũ đổi ra dòng (mỗi dòng chung một dòng cố định, rồi dòng thứ i của
    /// mọi hệ gộp thành một dòng theo hệ).
    pub fn line_slots(&self) -> Cow<'_, [LineSlot]> {
        if !self.slots.is_empty() {
            return Cow::Borrowed(&self.slots);
        }
        let mut out: Vec<LineSlot> = self
            .lines
            .iter()
            .map(|l| LineSlot::Fixed {
                stat: l.stat,
                value: l.value,
            })
            .collect();
        let rows = self.element_lines.iter().map(|e| e.lines.len()).max();
        for i in 0..rows.unwrap_or(0) {
            out.push(LineSlot::Element {
                lines: self
                    .element_lines
                    .iter()
                    .filter_map(|e| {
                        e.lines.get(i).map(|l| ElementLine {
                            element: e.element,
                            stat: l.stat,
                            value: l.value,
                        })
                    })
                    .collect(),
            });
        }
        Cow::Owned(out)
    }

    /// Các dòng cố định và theo hệ của món hệ `element`, theo thứ tự (bỏ dòng ngẫu nhiên).
    pub fn fixed_lines(&self, element: u8) -> Vec<(Stat, u32)> {
        self.lines_for(element, None)
    }

    /// Mọi dòng của món hệ `element` theo thứ tự. Dòng ngẫu nhiên chỉ có khi có hạt giống `seed`: mỗi dòng xếp bộ bốc của
    /// nó theo hạt và vị trí dòng (không theo hệ), rồi lấy chỉ số đầu chưa có ở dòng cố định, theo hệ của món hay dòng
    /// ngẫu nhiên trước. Nhờ vậy Đổi hệ giữ dòng ngẫu nhiên, trừ dòng trùng chỉ số của hệ mới. Dòng tính lại mỗi lần đọc,
    /// nên thêm, bỏ, đổi chỗ một dòng hay sửa bộ của dòng ngẫu nhiên trước có thể đổi các dòng ngẫu nhiên sau trên mọi món
    /// đã có; bộ mà mọi chỉ số đã có ở dòng khác thì món đó không có dòng này.
    pub fn lines_for(&self, element: u8, seed: Option<u16>) -> Vec<(Stat, u32)> {
        let slots = self.line_slots();
        let fixed: Vec<Option<(Stat, u32)>> = slots
            .iter()
            .map(|s| match s {
                LineSlot::Fixed { stat, value } => Some((*stat, *value)),
                LineSlot::Element { lines } => lines
                    .iter()
                    .find(|l| l.element == element)
                    .map(|l| (l.stat, l.value)),
                LineSlot::Random { .. } => None,
            })
            .collect();
        let mut taken: Vec<Stat> = fixed.iter().flatten().map(|&(s, _)| s).collect();
        let mut out = Vec::new();
        for (i, slot) in slots.iter().enumerate() {
            match (slot, fixed[i], seed) {
                (_, Some(l), _) => out.push(l),
                (LineSlot::Random { pool }, None, Some(seed)) => {
                    if let Some(l) = random_pick(pool, seed, i, &taken) {
                        taken.push(l.0);
                        out.push(l);
                    }
                }
                _ => {}
            }
        }
        out
    }
}

/// Dòng ngẫu nhiên thứ `index` của món hạt `seed`: xếp `pool` theo hạt và vị trí dòng (số của từng chỉ số bốc trước khi
/// xếp), lấy chỉ số đầu không nằm trong `taken`.
fn random_pick(
    pool: &[RandomStat],
    seed: u16,
    index: usize,
    taken: &[Stat],
) -> Option<(Stat, u32)> {
    let mut rng = crate::rng::Rng::new(
        (seed as u64 ^ RANDOM_LINE_SEED)
            .wrapping_add((index as u64 + 1).wrapping_mul(0xA24B_AED4_963E_E407)),
    );
    let mut order: Vec<(Stat, u32)> = pool
        .iter()
        .map(|r| {
            let (lo, hi) = (r.min.min(r.max), r.min.max(r.max));
            (r.stat, lo + rng.below((hi - lo) as usize + 1) as u32)
        })
        .collect();
    for i in (1..order.len()).rev() {
        order.swap(i, rng.below(i + 1));
    }
    order.into_iter().find(|(s, _)| !taken.contains(s))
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
    /// dùng, như % không khoá của rương rơi). Trống: theo `locked` ([`Self::lock_odds`]). Lấy phải bản khoá của
    /// `lock_from` thì vẫn luôn khoá.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub lock_rate: Option<u16>,
    /// Lấy phải bản khoá giao dịch của một trong các nguyên liệu này (bản khoá lấy trước) thì món ra khoá [Đo CR1 lời cửa
    /// sổ cánh, Băng Kiếm: "Kim Thạch, Huyết Thạch khoá dùng trước, có dùng thì … khoá giao dịch"].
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
/// Băng Tâm, nguyên liệu chính của Băng Kiếm: lời "Cần N Băng Tâm" tìm món này trong `inputs`, không theo thứ tự dòng.
pub const ICE_HEART: u32 = 21;

const INPUTS_MAX: usize = 8;
const QTY_MAX: u16 = 999;
/// Trần một dòng chỉ số cố định, như trần của bảng `[gear]`.
const FIXED_LINE_MAX: u32 = 100_000;
/// Số dòng tối đa của món chế có chỉ số do công thức đặt: gói chỉ số món gửi tối đa 10 dòng.
pub const SLOTS_MAX: usize = 10;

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
        // Chế hỏng không mất quá số đã kiểm khi bấm (`inputs`): server chỉ kiểm `inputs`, app chỉ cảnh báo mất đá theo đó.
        for &(id, _) in &c.fail_lose {
            let sum = |list: &[(u32, u16)]| -> u32 {
                list.iter()
                    .filter(|&&(i, _)| i == id)
                    .map(|&(_, q)| q as u32)
                    .sum()
            };
            if sum(&c.fail_lose) > sum(&c.inputs) {
                out.push(format!(
                    "{at}: fail_lose {id} nhiều hơn số cần trong inputs"
                ));
            }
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

/// Hệ theo nhân vật, chỉ số do công thức đặt: chỉ cho món cố định bốc chỉ số (`roll`); không vừa `slots` vừa cách lưu cũ;
/// tối đa `SLOTS_MAX` dòng; mỗi hệ có thật và khai một lần (cả trong một dòng theo hệ); dòng cố định và theo hệ của một
/// hệ không trùng chỉ số; dòng ngẫu nhiên có bộ bốc không trùng chỉ số; số 1..=`FIXED_LINE_MAX`, `min` ≤ `max`.
fn fixed_problems(cat: &Catalog, at: &str, o: &CraftOutput, out: &mut Vec<String>) {
    if (o.own_element || o.has_fixed_lines()) && !o.roll {
        out.push(format!(
            "{at}: own_element, lines, element_lines, slots chỉ dùng với roll = true"
        ));
    }
    if !o.slots.is_empty() && (!o.lines.is_empty() || !o.element_lines.is_empty()) {
        out.push(format!(
            "{at}: slots không dùng chung với lines, element_lines"
        ));
    }
    let real = |e: u8| cat.elements.iter().any(|d| d.id == e);
    let mut seen = HashSet::new();
    for e in &o.element_lines {
        if !real(e.element) || !seen.insert(e.element) {
            out.push(format!(
                "{at}: element_lines hệ {} không có hay khai hai lần",
                e.element
            ));
        }
    }
    let slots = o.line_slots();
    if slots.len() > SLOTS_MAX {
        out.push(format!("{at}: tối đa {SLOTS_MAX} dòng"));
    }
    let ok = |v: u32| (1..=FIXED_LINE_MAX).contains(&v);
    for (i, slot) in slots.iter().enumerate() {
        let n = i + 1;
        match slot {
            LineSlot::Fixed { value, .. } if !ok(*value) => {
                out.push(format!("{at}: dòng {n}: số ngoài 1–{FIXED_LINE_MAX}"))
            }
            LineSlot::Element { lines } => {
                let mut seen = HashSet::new();
                for l in lines {
                    if !real(l.element) || !seen.insert(l.element) || !ok(l.value) {
                        out.push(format!(
                            "{at}: dòng {n}: hệ {} không có, khai hai lần hay số ngoài 1–{FIXED_LINE_MAX}",
                            l.element
                        ));
                    }
                }
            }
            LineSlot::Random { pool } => {
                let mut seen = HashSet::new();
                if pool.is_empty() {
                    out.push(format!(
                        "{at}: dòng {n}: dòng ngẫu nhiên cần ít nhất một chỉ số"
                    ));
                }
                for r in pool {
                    if !seen.insert(r.stat) || !ok(r.min) || !ok(r.max) || r.min > r.max {
                        out.push(format!(
                            "{at}: dòng {n}: {:?} trùng hay ngoài 1 ≤ từ ≤ đến ≤ {FIXED_LINE_MAX}",
                            r.stat
                        ));
                    }
                }
            }
            _ => {}
        }
    }
    let mut elements: Vec<u8> = cat.elements.iter().map(|d| d.id).collect();
    if elements.is_empty() {
        elements.push(0);
    }
    for e in elements {
        let mut stats = HashSet::new();
        for (stat, _) in o.fixed_lines(e) {
            if !stats.insert(stat) {
                out.push(format!("{at}: dòng cố định hệ {e}: {stat:?} trùng"));
            }
        }
    }
}
