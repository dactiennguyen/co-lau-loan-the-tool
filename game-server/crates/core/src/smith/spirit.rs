//! Linh thú: Pháp sư → Chế tạo → Linh thú → Khai Linh, Tẩy Linh, Phóng sinh. Luật: docs/rules/smith.md#linh-thú.
//!
//! Đo được (ảnh của người dùng 04/12, Chợ trời CT1): thú cưng có 2 dòng % mặc định theo loài, không tăng theo +N; thú lên
//! tới +8, mỗi cấp thêm đúng 3% vào một chỉ số ngẫu nhiên (ba con +8 đều có dòng thêm cộng lại 24%), trúng lại chỉ số cũ
//! thì cộng dồn; mọi thú trên Chợ trời CT1 đều phẩm chất Thường. Người dùng cho biết: Khai Linh Đan (30 Kim) nâng thú
//! +1, mất 1 viên mỗi lần, luôn thành công; Tẩy Linh đưa thú về +0 bằng Tẩy Linh Phù; bộ chỉ số ngẫu nhiên là phòng thủ,
//! sức tấn công, kinh nghiệm, sát thương đánh thường và kỹ năng lên quái, sinh lực, đánh xuyên giáp (chỉ Slime và Dơi).
//! Cửa sổ (số ô, lời) và % của phẩm chất trên Thường là **project đặt**: client 1.2.0 không có chữ của các cửa sổ này.
//!
//! Từ 11/12 (chủ game chọn, khác các con +8 đo được có tới 5 dòng): thú có **đúng 3 dòng Khai Linh**. Lần Khai Linh đầu bốc
//! 3 chỉ số khác nhau (dòng 0%), mỗi lần +1 cộng % vào một trong 3 dòng. Tẩy Linh đưa thú về +0; đặt thêm Định Linh Phù thì
//! người chơi chọn một dòng giữ lại, thú về cấp bằng số lần của dòng đó (giữ dòng 9% = +3) và xoá các dòng còn lại.
//!
//! Các dòng lưu trong mã bốc (`roll`) của thú ([`spirit_slots`]); thú cưng không bốc chỉ số (không có `[[gear.kinds]]` ô
//! `pet`), nên `roll` của nó trống trước lần Khai Linh đầu. Số % tính lúc đọc theo phẩm chất và bảng hiện tại, như chỉ số
//! trang bị tính từ `roll`; dòng đi theo thú qua túi, ô mặc, thư, Chợ trời mà không cần cột mới.

use serde::{Deserialize, Serialize};

use super::{
    finish, near_smith, plus_name, received, Done, Quote, QuoteLine, SmithDone, SmithError,
    SmithLine,
};
use crate::action::{GameError, Outcome};
use crate::data::{Catalog, EquipSlot};
use crate::gear::{Line, Stat};
use crate::history::{Action, ActionItem, ActionKind};
use crate::items::{self, Grant};
use crate::model::{BagItem, Player};
use crate::rng::Rng;
use crate::wallet::Currency;

/// Số lần Khai Linh mã bốc chứa được (8 × 4 bit).
pub const SPIRIT_LEVEL_MAX: u8 = 8;
/// Số dòng tối đa của `spirit.pool` (4 bit, 0 là ô trống; 15 để dành cho dấu mã kiểu 3 dòng).
pub const SPIRIT_POOL_MAX: usize = 14;
/// Số dòng Khai Linh của một thú.
pub const SPIRIT_LINES: usize = 3;
const PICK_BITS: u32 = 4;
const PICK_MASK: u32 = (1 << PICK_BITS) - 1;
/// 4 bit cao của mã kiểu 3 dòng. Mã cũ có lần Khai Linh thứ 8 ở đó, tối đa vị trí 14 + 1.
const LINES_MARK: u32 = 0xF << 28;
const COUNT_SHIFT: u32 = 12;

/// Ba việc của Linh thú, theo thứ tự menu con [Đo CR1].
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum SpiritJob {
    Open = 0,
    Wash = 1,
    Release = 2,
}

impl SpiritJob {
    pub fn from_u8(v: u8) -> Option<Self> {
        match v {
            0 => Some(SpiritJob::Open),
            1 => Some(SpiritJob::Wash),
            2 => Some(SpiritJob::Release),
            _ => None,
        }
    }

    /// Số ô của cửa sổ: Khai Linh 2 (thú, Khai Linh Đan), Tẩy Linh 3 (thú, Tẩy Linh Phù, Định Linh Phù), Phóng sinh 1.
    pub fn slots(self) -> usize {
        match self {
            SpiritJob::Open => 2,
            SpiritJob::Wash => 3,
            SpiritJob::Release => 1,
        }
    }
}

/// Một chỉ số Khai Linh có thể ra: bốc theo `weight`; `pets` khác rỗng thì chỉ các thú đó ra được.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct SpiritStat {
    pub stat: Stat,
    pub weight: u32,
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub pets: Vec<u32>,
}

/// Luật Linh thú (admin sửa được).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct SpiritRules {
    /// Khai Linh Đan, Tẩy Linh Phù, Định Linh Phù (717, 718, 719 của bảng vật phẩm).
    pub pill: u32,
    pub wash: u32,
    pub keep: u32,
    /// Số Khai Linh Đan mỗi lần Khai Linh.
    pub cost: u16,
    /// Cấp + tối đa của thú (1–8).
    pub max_level: u8,
    /// Số lần Khai Linh tối đa của một dòng (4 × 3% = 12%); dòng đủ thì các lần sau vào dòng khác. 3 dòng phải chứa đủ
    /// `max_level` lần.
    pub line_max: u8,
    /// % mỗi lần Khai Linh, mọi thú như nhau (thú không có phẩm chất). Cấu hình cũ ghi 4 số theo phẩm chất
    /// (Thường, Hiếm, Quý, Sử Thi): đọc số đầu (Thường).
    #[serde(deserialize_with = "step_or_old_four")]
    pub step: u32,
    /// Bộ chỉ số của Khai Linh (tối đa 15 dòng).
    pub pool: Vec<SpiritStat>,
    /// Phóng sinh trả lại bấy nhiêu Khai Linh Đan mỗi cấp + (0: không trả gì).
    pub release_refund: u16,
}

/// `step` là một số, hay 4 số theo phẩm chất của cấu hình cũ (trước 11/12): lấy số của Thường.
fn step_or_old_four<'de, D: serde::Deserializer<'de>>(d: D) -> Result<u32, D::Error> {
    #[derive(Deserialize)]
    #[serde(untagged)]
    enum Step {
        One(u32),
        Old([u32; 4]),
    }
    Ok(match Step::deserialize(d)? {
        Step::One(v) => v,
        Step::Old(v) => v[0],
    })
}

impl Default for SpiritRules {
    fn default() -> Self {
        let s = |stat| SpiritStat {
            stat,
            weight: 1,
            pets: Vec::new(),
        };
        Self {
            pill: 717,
            wash: 718,
            keep: 719,
            cost: 1,
            max_level: SPIRIT_LEVEL_MAX,
            line_max: 4,
            step: 3,
            pool: vec![
                s(Stat::DefensePct),
                s(Stat::AttackPct),
                s(Stat::ExpPct),
                s(Stat::NormalVsMob),
                s(Stat::SkillVsMob),
                s(Stat::HpPct),
                SpiritStat {
                    pets: vec![423, 425],
                    ..s(Stat::Pierce)
                },
            ],
            release_refund: 1,
        }
    }
}

pub(super) fn spirit_rule_problems(s: &SpiritRules, out: &mut Vec<String>) {
    if !(1..=999).contains(&s.cost) {
        out.push("smith: spirit.cost cần 1–999".into());
    }
    if !(1..=SPIRIT_LEVEL_MAX).contains(&s.max_level) {
        out.push(format!("smith: spirit.max_level cần 1–{SPIRIT_LEVEL_MAX}"));
    }
    if !(1..=100).contains(&s.step) {
        out.push("smith: spirit.step cần 1–100".into());
    }
    if s.line_max == 0 || s.line_max as usize * SPIRIT_LINES < s.max_level as usize {
        out.push(format!(
            "smith: spirit.line_max cần ≥ 1 và {SPIRIT_LINES} dòng × line_max ≥ max_level"
        ));
    }
    if s.pool.is_empty() || s.pool.len() > SPIRIT_POOL_MAX || s.pool.iter().any(|p| p.weight == 0) {
        out.push(format!(
            "smith: spirit.pool cần 1–{SPIRIT_POOL_MAX} dòng, weight > 0"
        ));
    }
    // Trả lại tối đa 8 × 99 viên: vừa một chồng Khai Linh Đan (999).
    if s.release_refund > 99 {
        out.push("smith: spirit.release_refund cần 0–99".into());
    }
    if s.pill == s.wash || s.pill == s.keep || s.wash == s.keep {
        out.push("smith: spirit.pill, wash, keep phải là ba món khác nhau".into());
    }
}

pub(super) fn spirit_problems(cat: &Catalog, out: &mut Vec<String>) {
    let s = &cat.smith.spirit;
    for (what, id) in [("pill", s.pill), ("wash", s.wash), ("keep", s.keep)] {
        if cat.item(id).is_none_or(|d| d.equip.is_some()) {
            out.push(format!(
                "smith: spirit.{what} {id} không có hay là trang bị"
            ));
        }
    }
    for p in &s.pool {
        if let Some(id) = p.pets.iter().find(|&&id| !is_pet(cat, id)) {
            out.push(format!("smith: spirit.pool pets {id} không phải thú cưng"));
        }
    }
    for item in &cat.items {
        if !is_pet(cat, item.id) {
            continue;
        }
        let can = spirit_eligible(cat, item.id).len();
        if can == 0 {
            out.push(format!(
                "smith: spirit.pool không có chỉ số nào cho thú {}",
                item.id
            ));
        } else if s.line_max > 0
            && can.min(SPIRIT_LINES) * (s.line_max as usize) < s.max_level as usize
        {
            // line_max 0 đã báo ở `spirit_rule_problems`.
            out.push(format!(
                "smith: spirit.line_max {} × {} dòng của thú {} không đủ {} lần Khai Linh",
                s.line_max,
                can.min(SPIRIT_LINES),
                item.id,
                s.max_level
            ));
        }
    }
    // Lần Khai Linh nằm trong mã bốc của thú cưng: thú cưng không được bốc chỉ số.
    if cat.gear.kinds.iter().any(|k| k.slot == EquipSlot::Pet) {
        out.push(
            "gear.kinds: không được có ô pet (mã bốc của thú cưng giữ các lần Khai Linh)".into(),
        );
    }
}

pub fn is_pet(cat: &Catalog, item: u32) -> bool {
    cat.item(item)
        .and_then(|d| d.equip.as_ref())
        .is_some_and(|e| e.slot == EquipSlot::Pet)
}

/// Một dòng Khai Linh: vị trí trong `spirit.pool` và số lần Khai Linh trúng dòng đó (0: đã bốc, chưa trúng lần nào).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct SpiritLine {
    pub pick: u8,
    pub count: u8,
}

/// Các dòng Khai Linh của mã bốc `roll`.
///
/// Mã kiểu 3 dòng: 4 bit cao là `0xF`, bit 0–11 là 3 ô vị trí + 1 (0: trống), bit 12–23 là số lần của từng ô. Mã cũ (thú
/// Khai Linh trước 11/12): 8 lần × 4 bit nối nhau, lần 1 ở bit thấp, mỗi ô là vị trí + 1; mỗi vị trí một dòng theo lần đầu
/// trúng, có thể hơn 3 dòng. Thú cũ giữ nguyên dòng tới lần Khai Linh hay Tẩy Linh kế tiếp.
pub fn spirit_slots(roll: u32) -> Vec<SpiritLine> {
    let nibble = |shift: u32| ((roll >> shift) & PICK_MASK) as u8;
    if roll & LINES_MARK == LINES_MARK {
        return (0..SPIRIT_LINES as u32)
            .map(|i| (nibble(i * PICK_BITS), nibble(COUNT_SHIFT + i * PICK_BITS)))
            .take_while(|&(pick, _)| pick != 0)
            .map(|(pick, count)| SpiritLine {
                pick: pick - 1,
                count,
            })
            .collect();
    }
    let mut out: Vec<SpiritLine> = Vec::new();
    for v in (0..SPIRIT_LEVEL_MAX as u32)
        .map(|i| nibble(i * PICK_BITS))
        .take_while(|&v| v != 0)
    {
        match out.iter_mut().find(|l| l.pick == v - 1) {
            Some(l) => l.count += 1,
            None => out.push(SpiritLine {
                pick: v - 1,
                count: 1,
            }),
        }
    }
    out
}

/// Mã bốc kiểu 3 dòng của `lines` (0 khi không có dòng nào).
fn pack(lines: &[SpiritLine]) -> u32 {
    if lines.is_empty() {
        return 0;
    }
    lines
        .iter()
        .take(SPIRIT_LINES)
        .zip(0u32..)
        .fold(LINES_MARK, |r, (l, i)| {
            r | ((l.pick as u32 + 1) & PICK_MASK) << (i * PICK_BITS)
                | (l.count as u32 & PICK_MASK) << (COUNT_SHIFT + i * PICK_BITS)
        })
}

/// Cấp + của thú theo các dòng Khai Linh (khớp `plus` của món).
pub fn spirit_level(roll: u32) -> u8 {
    spirit_slots(roll).iter().map(|l| l.count).sum()
}

/// Thú mã cũ hơn 3 dòng: giữ 3 dòng nhiều lần nhất (bằng nhau thì dòng ra trước), số lần của các dòng bỏ đi cộng vào dòng
/// nhiều nhất, để thú giữ nguyên cấp + và tổng %.
fn three(lines: Vec<SpiritLine>) -> Vec<SpiritLine> {
    if lines.len() <= SPIRIT_LINES {
        return lines;
    }
    let mut order: Vec<usize> = (0..lines.len()).collect();
    order.sort_by_key(|&i| std::cmp::Reverse(lines[i].count));
    let mut kept = order[..SPIRIT_LINES].to_vec();
    kept.sort_unstable();
    let extra: u8 = order[SPIRIT_LINES..].iter().map(|&i| lines[i].count).sum();
    let mut out: Vec<SpiritLine> = kept.iter().map(|&i| lines[i]).collect();
    let top = order[0];
    if let Some(l) = kept.iter().position(|&i| i == top) {
        out[l].count += extra;
    }
    out
}

/// Dời phần vượt `cap` lần của các dòng sang dòng còn chỗ: dòng nhiều lần nhất nhận trước (bằng nhau thì dòng ra trước).
/// Không đủ chỗ (thú nhiều lần hơn số dòng × `cap`) thì phần còn lại về dòng đầu. Tổng số lần giữ nguyên.
fn spread(lines: &mut [SpiritLine], cap: u8) {
    let mut left: u8 = lines.iter().map(|l| l.count.saturating_sub(cap)).sum();
    if left == 0 {
        return;
    }
    for l in lines.iter_mut() {
        l.count = l.count.min(cap);
    }
    let mut order: Vec<usize> = (0..lines.len()).collect();
    order.sort_by_key(|&i| std::cmp::Reverse(lines[i].count));
    for i in order {
        let add = (cap - lines[i].count).min(left);
        lines[i].count += add;
        left -= add;
    }
    if let Some(l) = lines.first_mut() {
        l.count += left;
    }
}

/// Thú chưa đủ 3 dòng: bốc thêm chỉ số chưa có (theo `weight`, các dòng `spirit.pool` thú `pet` ra được), dòng mới 0 lần.
fn fill(cat: &Catalog, pet: u32, lines: &mut Vec<SpiritLine>, rng: &mut Rng) {
    let pool = &cat.smith.spirit.pool;
    while lines.len() < SPIRIT_LINES {
        let has = |stat| {
            lines
                .iter()
                .any(|l| pool.get(l.pick as usize).is_some_and(|p| p.stat == stat))
        };
        let can: Vec<usize> = spirit_eligible(cat, pet)
            .into_iter()
            .filter(|&i| !has(pool[i].stat))
            .collect();
        let Some(i) = weighted(cat, &can, rng) else {
            break;
        };
        lines.push(SpiritLine {
            pick: i as u8,
            count: 0,
        });
    }
}

const SPREAD_SEED: u64 = 0x5452_414E_3132_5043;

/// Các dòng theo luật hiện tại trước một lần Khai Linh: 3 dòng (`three`), mỗi dòng tối đa `spirit.line_max` lần. Thú đập
/// trước khi có trần mà một dòng vượt trần: bốc thêm cho đủ 3 dòng (hạt giống từ mã bốc, đọc lại luôn ra một kết quả)
/// rồi dời phần vượt sang dòng khác (`spread`), giữ nguyên cấp + và tổng %.
fn settled(cat: &Catalog, pet: u32, roll: u32) -> Vec<SpiritLine> {
    let cap = cat.smith.spirit.line_max.max(1);
    let mut lines = three(spirit_slots(roll));
    if lines.iter().all(|l| l.count <= cap) {
        return lines;
    }
    fill(
        cat,
        pet,
        &mut lines,
        &mut Rng::new(roll as u64 ^ SPREAD_SEED),
    );
    spread(&mut lines, cap);
    lines
}

/// Các dòng của thú `pet` để hiện, tính chỉ số và chọn giữ: như mã bốc, trừ khi có dòng vượt `spirit.line_max` thì
/// theo [`settled`]. Thú mã cũ hơn 3 dòng mà không dòng nào vượt trần giữ nguyên các dòng tới lần Khai Linh kế tiếp.
pub fn spirit_rows(cat: &Catalog, pet: u32, roll: u32) -> Vec<SpiritLine> {
    let raw = spirit_slots(roll);
    if raw
        .iter()
        .all(|l| l.count <= cat.smith.spirit.line_max.max(1))
    {
        return raw;
    }
    settled(cat, pet, roll)
}

/// Các dòng chọn giữ được bằng Định Linh Phù: dòng đã trúng ít nhất một lần và còn trong bộ chỉ số, theo thứ tự trên thú
/// ([`spirit_rows`]). Lựa chọn gửi client và byte dòng giữ lại client gửi lên đều là vị trí trong danh sách này.
pub fn spirit_keepable(cat: &Catalog, pet: u32, roll: u32) -> Vec<SpiritLine> {
    let pool = &cat.smith.spirit.pool;
    spirit_rows(cat, pet, roll)
        .into_iter()
        .filter(|l| l.count > 0 && (l.pick as usize) < pool.len())
        .collect()
}

/// % mỗi lần Khai Linh.
pub fn spirit_step(cat: &Catalog) -> u32 {
    cat.smith.spirit.step
}

/// Các dòng bộ chỉ số thú `pet` ra được.
pub fn spirit_eligible(cat: &Catalog, pet: u32) -> Vec<usize> {
    cat.smith
        .spirit
        .pool
        .iter()
        .enumerate()
        .filter(|(_, p)| p.pets.is_empty() || p.pets.contains(&pet))
        .map(|(i, _)| i)
        .collect()
}

const PICK_SEED: u64 = 0x4B48_4149_4C49_4E48;

/// Bốc một trong các dòng `can` của bộ chỉ số theo `weight`.
fn weighted(cat: &Catalog, can: &[usize], rng: &mut Rng) -> Option<usize> {
    let pool = &cat.smith.spirit.pool;
    let total: u64 = can.iter().map(|&i| pool[i].weight as u64).sum();
    if total == 0 {
        return None;
    }
    let mut left = rng.next_u64() % total;
    can.iter().copied().find(|&i| {
        let w = pool[i].weight as u64;
        let hit = left < w;
        left = left.saturating_sub(w);
        hit
    })
}

/// Bốc một dòng của bộ chỉ số theo `weight` từ số ngẫu nhiên `random`.
pub fn spirit_pick(cat: &Catalog, pet: u32, random: u32) -> Option<usize> {
    weighted(
        cat,
        &spirit_eligible(cat, pet),
        &mut Rng::new(random as u64 ^ PICK_SEED),
    )
}

/// Một lần Khai Linh trên các dòng của mã `roll` ([`settled`]): bốc thêm chỉ số chưa có cho đủ 3 dòng, rồi cộng một lần
/// vào một trong các dòng chưa đủ `spirit.line_max` lần, theo `weight`. Trả các dòng mới và vị trí dòng vừa cộng.
fn open_lines(cat: &Catalog, pet: u32, roll: u32, random: u32) -> Option<(Vec<SpiritLine>, usize)> {
    let pool = &cat.smith.spirit.pool;
    let cap = cat.smith.spirit.line_max.max(1);
    let mut rng = Rng::new(random as u64 ^ PICK_SEED);
    let mut lines = settled(cat, pet, roll);
    fill(cat, pet, &mut lines, &mut rng);
    let can: Vec<usize> = lines
        .iter()
        .filter(|l| l.count < cap)
        .map(|l| l.pick as usize)
        .filter(|&i| i < pool.len())
        .collect();
    let i = weighted(cat, &can, &mut rng)?;
    let at = lines.iter().position(|l| l.pick as usize == i)?;
    lines[at].count += 1;
    Some((lines, at))
}

/// Các dòng Khai Linh của món `item` có mã bốc `roll`: mỗi chỉ số một dòng, số = số lần trúng × % mỗi lần. Dòng đã bốc mà
/// chưa trúng lần nào (0%) không hiện; nó vẫn nằm trong mã bốc. Rỗng với món không phải thú cưng.
pub fn spirit_lines(cat: &Catalog, item: u32, roll: u32) -> Vec<Line> {
    if !is_pet(cat, item) {
        return Vec::new();
    }
    let step = spirit_step(cat);
    let pool = &cat.smith.spirit.pool;
    let mut out: Vec<Line> = Vec::new();
    for l in spirit_rows(cat, item, roll)
        .into_iter()
        .filter(|l| l.count > 0)
    {
        let Some(p) = pool.get(l.pick as usize) else {
            continue;
        };
        let base = l.count as u32 * step;
        match out.iter_mut().find(|o| o.stat == p.stat) {
            Some(o) => o.base += base,
            None => out.push(Line {
                stat: p.stat,
                base,
                plus: 0,
                gem: 0,
            }),
        }
    }
    out
}

/// Lời cửa sổ Khai Linh lúc trống.
pub fn open_prompt(cat: &Catalog) -> SmithError {
    let s = &cat.smith.spirit;
    SmithError::OpenPrompt {
        cost: s.cost,
        pill: cat.item_name(s.pill),
        max: s.max_level,
        step: s.step,
    }
}

/// Lời cửa sổ Tẩy Linh lúc trống.
pub fn wash_prompt(cat: &Catalog) -> SmithError {
    SmithError::WashPrompt {
        item: cat.item_name(cat.smith.spirit.wash),
        keep: cat.item_name(cat.smith.spirit.keep),
    }
}

/// Lời cửa sổ Phóng sinh lúc trống.
pub fn release_prompt(cat: &Catalog) -> SmithError {
    match cat.smith.spirit.release_refund {
        0 => SmithError::ReleasePrompt,
        n => SmithError::ReleasePromptRefund {
            n,
            item: cat.item_name(cat.smith.spirit.pill),
        },
    }
}

pub fn prompt(cat: &Catalog, job: SpiritJob) -> SmithError {
    match job {
        SpiritJob::Open => open_prompt(cat),
        SpiritJob::Wash => wash_prompt(cat),
        SpiritJob::Release => release_prompt(cat),
    }
}

/// Món đặt vào cửa sổ: thú cưng, chồng vật phẩm của việc và (Tẩy Linh) chồng Định Linh Phù. Đặt hai món cùng vai, ô trùng
/// hay ô trống là lời cửa sổ lúc trống; món không có vai là "Vật phẩm không phù hợp".
struct Placed {
    pet: Option<BagItem>,
    item: Option<BagItem>,
    keep: Option<BagItem>,
}

fn place(cat: &Catalog, p: &Player, job: SpiritJob, slots: &[u8]) -> Result<Placed, GameError> {
    near_smith(cat, p)?;
    let empty = || prompt(cat, job);
    if slots.is_empty() || slots.len() > job.slots() {
        return Err(empty().into());
    }
    let s = &cat.smith.spirit;
    let role = match job {
        SpiritJob::Open => Some(s.pill),
        SpiritJob::Wash => Some(s.wash),
        SpiritJob::Release => None,
    };
    let mut out = Placed {
        pet: None,
        item: None,
        keep: None,
    };
    for (i, &slot) in slots.iter().enumerate() {
        if slots[..i].contains(&slot) {
            return Err(empty().into());
        }
        let b = items::at(&p.bag, slot).ok_or_else(empty)?;
        let at = if is_pet(cat, b.item_id) {
            &mut out.pet
        } else if role == Some(b.item_id) {
            &mut out.item
        } else if job == SpiritJob::Wash && b.item_id == s.keep {
            &mut out.keep
        } else {
            return Err(SmithError::NotSuitable.into());
        };
        if at.replace(b).is_some() {
            return Err(empty().into());
        }
    }
    Ok(out)
}

fn need_pet(cat: &Catalog, job: SpiritJob, placed: &Placed) -> Result<BagItem, SmithError> {
    placed.pet.ok_or_else(|| prompt(cat, job))
}

fn pet_grant(pet: &BagItem, roll: u32, plus: u8, locked: bool) -> Grant {
    Grant {
        locked,
        plus,
        element: pet.element,
        quality: pet.quality,
        roll: roll as u64,
        ..Grant::new(pet.item_id, 1)
    }
}

fn spirit_quote(text: Vec<QuoteLine>, preview: Vec<Grant>, p: &Player) -> Quote {
    spirit_quote_if(text, preview, p, Ok(()))
}

/// Như [`spirit_quote`]; `extra` lỗi thì thêm lời đó và không sẵn sàng.
fn spirit_quote_if(
    text: Vec<QuoteLine>,
    preview: Vec<Grant>,
    p: &Player,
    extra: Result<(), SmithError>,
) -> Quote {
    let q = Quote {
        ready: false,
        text,
        rate: 100,
        fee: 0,
        fee_currency: Currency::Xu,
        kim: 0,
        preview,
        choices: Vec::new(),
    };
    finish(q, p, extra)
}

/// Dòng "Dùng … khoá thì thú cưng khoá giao dịch" khi món `what` khoá mà thú chưa khoá.
fn locked_note(text: &mut Vec<QuoteLine>, pet: &BagItem, by: bool, what: String) {
    if by && !pet.locked {
        text.push(SmithLine::PetLockedNote { item: what }.into());
    }
}

/// Mã Khai Linh của thú: nằm gọn trong phần hạt của mã bốc.
fn roll_of(pet: &BagItem) -> u32 {
    crate::gear::roll_seed(pet.roll)
}

fn level(pet: &BagItem) -> u8 {
    spirit_level(roll_of(pet))
}

/// Đổi thú ở ô `slot`: mã bốc, cấp +, khoá thêm.
fn set_pet(p: &mut Player, slot: u8, roll: u32, plus: u8, lock: bool) -> Result<(), SmithError> {
    let b = p
        .bag
        .iter_mut()
        .find(|b| b.slot == slot)
        .ok_or(SmithError::NotSuitable)?;
    b.roll = roll as u64;
    b.plus = plus;
    b.locked |= lock;
    Ok(())
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct OpenPlan {
    pub pet: BagItem,
    pub pill: BagItem,
    pub cost: u16,
    /// Cấp + hiện tại.
    pub level: u8,
}

pub fn plan_open(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<OpenPlan, GameError> {
    let placed = place(cat, p, SpiritJob::Open, slots)?;
    let pet = need_pet(cat, SpiritJob::Open, &placed)?;
    let s = &cat.smith.spirit;
    let name = plus_name(cat, pet.item_id, pet.plus);
    let level = level(&pet);
    if level >= s.max_level {
        return Err(SmithError::SpiritMaxed {
            pet: name,
            max: s.max_level,
        }
        .into());
    }
    let pill_name = cat.item_name(s.pill);
    let Some(pill) = placed.item else {
        return Err(SmithError::OpenNeedPill {
            pet: name,
            cost: s.cost,
            pill: pill_name,
        }
        .into());
    };
    if pill.qty < s.cost {
        return Err(SmithError::NeedItems {
            need: s.cost,
            item: pill_name,
            have: pill.qty,
        }
        .into());
    }
    if spirit_eligible(cat, pet.item_id).is_empty() {
        return Err(SmithError::NotSuitable.into());
    }
    Ok(OpenPlan {
        pet,
        pill,
        cost: s.cost,
        level,
    })
}

pub fn quote_open(cat: &Catalog, p: &Player, slots: &[u8]) -> Quote {
    let plan = match plan_open(cat, p, slots) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let pill_name = cat.item_name(plan.pill.item_id);
    let mut text = vec![
        SmithLine::OpenHeader {
            pet: plus_name(cat, plan.pet.item_id, plan.pet.plus),
        }
        .into(),
        SmithLine::OpenStep {
            level: plan.level,
            next: plan.level + 1,
            pct: spirit_step(cat),
        }
        .into(),
        SmithLine::ItemCount {
            item: pill_name.clone(),
            have: plan.pill.qty,
            need: plan.cost,
        }
        .into(),
        SmithLine::Rate { rate: 100 }.into(),
    ];
    locked_note(&mut text, &plan.pet, plan.pill.locked, pill_name);
    let preview = vec![pet_grant(
        &plan.pet,
        roll_of(&plan.pet),
        plan.pet.plus,
        plan.pet.locked || plan.pill.locked,
    )];
    spirit_quote(text, preview, p)
}

/// `random`: số ngẫu nhiên của server để bốc chỉ số.
pub fn spirit_open(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    random: u32,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_open(cat, p, slots)?;
    let before = p.bag.clone();
    let (lines, at) = open_lines(cat, plan.pet.item_id, roll_of(&plan.pet), random)
        .ok_or(SmithError::NotSuitable)?;
    let i = lines[at].pick as usize;
    let plus = plan.level + 1;
    items::take_at(&mut p.bag, plan.pill.slot, plan.cost).ok_or(SmithError::NotSuitable)?;
    set_pet(p, plan.pet.slot, pack(&lines), plus, plan.pill.locked)?;
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: SmithDone::SpiritOpen {
            pet: plus_name(cat, plan.pet.item_id, plus),
            pct: spirit_step(cat),
            stat: cat.smith.spirit.pool[i].stat.lower(),
        },
        items: received(&before, &p.bag),
        log: Action {
            plus_after: plus,
            rate: Some(100),
            materials: vec![ActionItem::of_bag(&plan.pill, plan.cost)],
            ..Action::on(ActionKind::SpiritOpen, &plan.pet)
        },
    })
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct WashPlan {
    pub pet: BagItem,
    pub wash: BagItem,
    pub level: u8,
    pub keep: Option<KeepPlan>,
}

/// Định Linh Phù đã đặt và dòng giữ lại (`None`: chưa chọn; `choices`: các dòng chọn được).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct KeepPlan {
    pub item: BagItem,
    pub line: Option<SpiritLine>,
    pub choices: Vec<SpiritLine>,
}

/// `keep`: vị trí dòng giữ lại trong [`spirit_keepable`] (gói SmithSpirit có thêm byte này khi người chơi đã chọn). Không có
/// Định Linh Phù thì bỏ qua.
pub fn plan_wash(
    cat: &Catalog,
    p: &Player,
    slots: &[u8],
    keep: Option<u8>,
) -> Result<WashPlan, GameError> {
    let placed = place(cat, p, SpiritJob::Wash, slots)?;
    let pet = need_pet(cat, SpiritJob::Wash, &placed)?;
    let name = plus_name(cat, pet.item_id, pet.plus);
    let level = level(&pet);
    if level == 0 {
        return Err(SmithError::NeverOpened { pet: name }.into());
    }
    let Some(wash) = placed.item else {
        return Err(SmithError::WashNeedItem {
            pet: name,
            item: cat.item_name(cat.smith.spirit.wash),
        }
        .into());
    };
    let keep = placed.keep.map(|item| {
        let choices = spirit_keepable(cat, pet.item_id, roll_of(&pet));
        let line = keep.and_then(|k| choices.get(k as usize).copied());
        KeepPlan {
            item,
            line,
            choices,
        }
    });
    Ok(WashPlan {
        pet,
        wash,
        level,
        keep,
    })
}

/// Số Định Linh Phù để giữ dòng `line`: bằng số lần của dòng (giữ 3% = 1 viên, 6% = 2, 9% = 3, 12% = 4), chủ game chọn.
/// Tẩy Linh Phù luôn 1 viên (nó chỉ xoá các dòng còn lại).
fn keep_cost(line: SpiritLine) -> u16 {
    line.count.max(1) as u16
}

/// Đủ `need` Định Linh Phù chưa.
fn enough_keep(cat: &Catalog, k: &KeepPlan, need: u16) -> Result<(), SmithError> {
    if k.item.qty >= need {
        return Ok(());
    }
    Err(SmithError::NeedItems {
        need,
        item: cat.item_name(k.item.item_id),
        have: k.item.qty,
    })
}

/// Dòng `l` đọc ra (chỉ số, %); `None` khi bộ chỉ số không còn dòng đó.
fn line_stat(cat: &Catalog, l: SpiritLine) -> Option<(Stat, u32)> {
    let p = cat.smith.spirit.pool.get(l.pick as usize)?;
    Some((p.stat, l.count as u32 * spirit_step(cat)))
}

pub fn quote_wash(cat: &Catalog, p: &Player, slots: &[u8], keep: Option<u8>) -> Quote {
    let plan = match plan_wash(cat, p, slots, keep) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let pet = &plan.pet;
    let wash_name = cat.item_name(plan.wash.item_id);
    let mut text: Vec<QuoteLine> = vec![SmithLine::WashHeader {
        pet: plus_name(cat, pet.item_id, pet.plus),
    }
    .into()];
    let Some(k) = &plan.keep else {
        text.extend([
            SmithLine::WashStep { level: plan.level }.into(),
            SmithLine::ItemCount {
                item: wash_name.clone(),
                have: plan.wash.qty,
                need: 1,
            }
            .into(),
            SmithLine::Rate { rate: 100 }.into(),
        ]);
        locked_note(&mut text, pet, plan.wash.locked, wash_name);
        let preview = vec![pet_grant(pet, 0, 0, pet.locked || plan.wash.locked)];
        return spirit_quote(text, preview, p);
    };
    let keep_name = cat.item_name(k.item.item_id);
    let Some(line) = k.line else {
        // Chưa chọn dòng: các dòng chọn được, client hiện hộp chọn rồi hỏi giá lại kèm vị trí đã chọn.
        text.push(SmithError::WashChooseLine { item: keep_name }.into());
        let mut q = spirit_quote(text, Vec::new(), p);
        q.ready = false;
        q.choices = k
            .choices
            .iter()
            .filter_map(|&l| line_stat(cat, l).map(|s| (s, l.count)))
            .map(|((stat, pct), level)| {
                vec![SmithLine::KeepChoice {
                    stat: stat.lower(),
                    pct,
                    level,
                }
                .into()]
            })
            .collect();
        return q;
    };
    let Some((stat, pct)) = line_stat(cat, line) else {
        return Quote::refused(SmithError::NotSuitable.into());
    };
    let need = keep_cost(line);
    text.extend([
        SmithLine::WashKeepStep {
            stat: stat.lower(),
            pct,
            level: line.count,
        }
        .into(),
        SmithLine::ItemCount {
            item: wash_name.clone(),
            have: plan.wash.qty,
            need: 1,
        }
        .into(),
        SmithLine::ItemCount {
            item: keep_name.clone(),
            have: k.item.qty,
            need,
        }
        .into(),
        SmithLine::Rate { rate: 100 }.into(),
    ]);
    locked_note(&mut text, pet, plan.wash.locked, wash_name);
    locked_note(
        &mut text,
        pet,
        k.item.locked && !plan.wash.locked,
        keep_name,
    );
    let locked = pet.locked || plan.wash.locked || k.item.locked;
    let preview = vec![pet_grant(pet, pack(&[line]), line.count, locked)];
    spirit_quote_if(text, preview, p, enough_keep(cat, k, need))
}

pub fn spirit_wash(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    keep: Option<u8>,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_wash(cat, p, slots, keep)?;
    let before = p.bag.clone();
    let mut materials = vec![ActionItem::of_bag(&plan.wash, 1)];
    let (roll, plus, lock, text) = match &plan.keep {
        None => (
            0,
            0,
            plan.wash.locked,
            SmithDone::SpiritWash {
                pet: plus_name(cat, plan.pet.item_id, 0),
            },
        ),
        Some(k) => {
            let Some(line) = k.line else {
                return Err(SmithError::WashChooseLine {
                    item: cat.item_name(k.item.item_id),
                }
                .into());
            };
            let (stat, pct) = line_stat(cat, line).ok_or(SmithError::NotSuitable)?;
            let need = keep_cost(line);
            enough_keep(cat, k, need)?;
            items::take_at(&mut p.bag, k.item.slot, need).ok_or(SmithError::NotSuitable)?;
            materials.push(ActionItem::of_bag(&k.item, need));
            (
                pack(&[line]),
                line.count,
                plan.wash.locked || k.item.locked,
                SmithDone::SpiritWashKeep {
                    pet: plus_name(cat, plan.pet.item_id, line.count),
                    pct,
                    stat: stat.lower(),
                },
            )
        }
    };
    items::take_at(&mut p.bag, plan.wash.slot, 1).ok_or(SmithError::NotSuitable)?;
    set_pet(p, plan.pet.slot, roll, plus, lock)?;
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text,
        items: received(&before, &p.bag),
        log: Action {
            plus_after: plus,
            rate: Some(100),
            materials,
            ..Action::on(ActionKind::SpiritWash, &plan.pet)
        },
    })
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ReleasePlan {
    pub pet: BagItem,
    /// Khai Linh Đan trả lại (khoá như thú).
    pub refund: Option<Grant>,
}

pub fn plan_release(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<ReleasePlan, GameError> {
    let placed = place(cat, p, SpiritJob::Release, slots)?;
    let pet = need_pet(cat, SpiritJob::Release, &placed)?;
    let s = &cat.smith.spirit;
    let n = level(&pet) as u16 * s.release_refund;
    let refund = (n > 0).then(|| Grant {
        locked: pet.locked,
        ..Grant::new(s.pill, n)
    });
    Ok(ReleasePlan { pet, refund })
}

pub fn quote_release(cat: &Catalog, p: &Player, slots: &[u8]) -> Quote {
    let plan = match plan_release(cat, p, slots) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let back = match &plan.refund {
        Some(g) => SmithLine::ReleaseBack {
            qty: g.qty,
            item: cat.item_name(g.item_id),
        },
        None => SmithLine::ReleaseNothing,
    };
    let text = vec![
        SmithLine::ReleaseHeader {
            pet: plus_name(cat, plan.pet.item_id, plan.pet.plus),
        }
        .into(),
        SmithLine::ReleaseGone.into(),
        back.into(),
    ];
    spirit_quote(text, plan.refund.into_iter().collect(), p)
}

pub fn spirit_release(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_release(cat, p, slots)?;
    let before = p.bag.clone();
    items::take_at(&mut p.bag, plan.pet.slot, 1).ok_or(SmithError::NotSuitable)?;
    if let Some(g) = &plan.refund {
        if !items::give(cat, p, std::slice::from_ref(g)) {
            return Err(SmithError::BagNoRoom.into());
        }
    }
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: SmithDone::SpiritRelease {
            pet: plus_name(cat, plan.pet.item_id, plan.pet.plus),
        },
        items: received(&before, &p.bag),
        log: Action {
            rate: Some(100),
            materials: vec![ActionItem::of_bag(&plan.pet, 1)],
            received: plan.refund.iter().map(ActionItem::of_grant).collect(),
            ..Action::on(ActionKind::SpiritRelease, &plan.pet)
        },
    })
}
