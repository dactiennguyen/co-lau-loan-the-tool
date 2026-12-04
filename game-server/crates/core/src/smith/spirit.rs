//! Linh thú: Pháp sư → Chế tạo → Linh thú → Khai Linh, Tẩy Linh, Phóng sinh. Luật: docs/rules/smith.md#linh-thú.
//!
//! Game gốc chỉ đo được menu con ("Cậu muốn ta giúp việc gì.": Khai Linh, Tẩy Linh, Phóng sinh, CR1 03/12) và lời mô tả
//! của Khai Linh Đan, Tẩy Linh Phù, Định Linh Phù (bảng vật phẩm). Client 1.2.0 (bản mới nhất trên Google Play, 30/11) không
//! có chữ nào của các cửa sổ này, nên cửa sổ do server gốc gửi và chưa đọc được. Mọi luật ở đây là **project đặt**
//! (người dùng yêu cầu làm 04/12): số ô, số dòng, phí, bộ chỉ số, lời cửa sổ, Phóng sinh trả lại gì.
//!
//! Dòng Khai Linh nằm trong mã bốc (`roll`) của thú cưng: thú cưng không bốc chỉ số (không có `[[gear.kinds]]` ô `pet`),
//! nên `roll` của nó trống. Mỗi dòng 10 bit (dòng 1 ở bit thấp), 0 là chưa mở; chỉ số và số của dòng tính từ hạt giống đó
//! và bảng `spirit.pool` lúc đọc, như chỉ số trang bị tính từ `roll` và bảng `[gear]`. Nhờ vậy dòng đi theo thú qua túi,
//! ô mặc, thư, Chợ trời mà không cần cột mới.

use serde::{Deserialize, Serialize};

use super::{at_smith, finish, plus_name, received, Done, Quote, BAG_NO_ROOM, NOT_SUITABLE};
use crate::data::{Catalog, EquipSlot};
use crate::gear::{Line, Stat};
use crate::items::{self, Grant};
use crate::model::{BagItem, Player};
use crate::quests::Outcome;
use crate::rng::Rng;
use crate::wallet::Currency;

/// Số dòng Khai Linh tối đa mà mã bốc chứa được (3 × 10 bit).
pub const SPIRIT_LINES_MAX: usize = 3;
const SEED_BITS: u32 = 10;
const SEED_MASK: u32 = (1 << SEED_BITS) - 1;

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

/// Một chỉ số dòng Khai Linh có thể ra: bốc theo `weight`, số trong `min..=max`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct SpiritStat {
    pub stat: Stat,
    pub min: u32,
    pub max: u32,
    pub weight: u32,
}

/// Luật Linh thú (project đặt, admin sửa được).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct SpiritRules {
    /// Khai Linh Đan, Tẩy Linh Phù, Định Linh Phù (717, 718, 719 của bảng vật phẩm).
    pub pill: u32,
    pub wash: u32,
    pub keep: u32,
    /// Số Khai Linh Đan để mở dòng 1, 2, 3; số phần tử là số dòng tối đa (1–3).
    pub costs: Vec<u16>,
    /// Bộ chỉ số của dòng Khai Linh.
    pub pool: Vec<SpiritStat>,
    /// Phóng sinh trả lại bấy nhiêu Khai Linh Đan mỗi dòng đã mở (0: không trả gì).
    pub release_refund: u16,
}

impl Default for SpiritRules {
    fn default() -> Self {
        let s = |stat, min, max| SpiritStat {
            stat,
            min,
            max,
            weight: 1,
        };
        Self {
            pill: 717,
            wash: 718,
            keep: 719,
            costs: vec![1, 2, 3],
            pool: vec![
                s(Stat::Power, 2, 8),
                s(Stat::Inner, 2, 8),
                s(Stat::Agility, 2, 8),
                s(Stat::Vitality, 2, 8),
                s(Stat::Attack, 3, 12),
                s(Stat::Defense, 3, 12),
                s(Stat::Hp, 20, 80),
            ],
            release_refund: 1,
        }
    }
}

pub(super) fn spirit_rule_problems(s: &SpiritRules, out: &mut Vec<String>) {
    if s.costs.is_empty()
        || s.costs.len() > SPIRIT_LINES_MAX
        || s.costs.iter().any(|c| !(1..=999).contains(c))
    {
        out.push(format!(
            "smith: spirit.costs cần 1–{SPIRIT_LINES_MAX} dòng, mỗi dòng 1–999"
        ));
    }
    if s.pool.is_empty()
        || s.pool
            .iter()
            .any(|p| p.weight == 0 || p.min == 0 || p.min > p.max || p.max > 100_000)
    {
        out.push(
            "smith: spirit.pool cần ít nhất 1 dòng, weight > 0, 1 ≤ min ≤ max ≤ 100000".into(),
        );
    }
    if s.release_refund > 999 {
        out.push("smith: spirit.release_refund cần 0–999".into());
    }
    let ids = [s.pill, s.wash, s.keep];
    if (1..3).any(|i| ids[..i].contains(&ids[i])) {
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
    // Dòng Khai Linh nằm trong mã bốc của thú cưng: thú cưng không được bốc chỉ số.
    if cat.gear.kinds.iter().any(|k| k.slot == EquipSlot::Pet) {
        out.push("gear.kinds: không được có ô pet (mã bốc của thú cưng giữ dòng Khai Linh)".into());
    }
}

pub fn is_pet(cat: &Catalog, item: u32) -> bool {
    cat.item(item)
        .and_then(|d| d.equip.as_ref())
        .is_some_and(|e| e.slot == EquipSlot::Pet)
}

/// Hạt giống các dòng Khai Linh đã mở, dòng 1 trước.
pub fn spirit_seeds(roll: u32) -> Vec<u16> {
    (0..SPIRIT_LINES_MAX as u32)
        .map(|i| ((roll >> (i * SEED_BITS)) & SEED_MASK) as u16)
        .take_while(|&s| s != 0)
        .collect()
}

fn pack(seeds: &[u16]) -> u32 {
    seeds
        .iter()
        .take(SPIRIT_LINES_MAX)
        .enumerate()
        .fold(0, |r, (i, &s)| {
            r | ((s as u32 & SEED_MASK) << (i as u32 * SEED_BITS))
        })
}

/// Hạt giống 1..=1023 của dòng mới từ một số ngẫu nhiên.
pub fn spirit_seed(random: u32) -> u16 {
    (random % SEED_MASK) as u16 + 1
}

/// Chỉ số và số của dòng Khai Linh thứ `index` (từ 0) với hạt giống `seed`, theo bảng hiện tại.
pub fn spirit_line(cat: &Catalog, seed: u16, index: usize) -> Option<Line> {
    let pool = &cat.smith.spirit.pool;
    let total: u64 = pool.iter().map(|p| p.weight as u64).sum();
    if seed == 0 || total == 0 {
        return None;
    }
    let mut rng = Rng::new(((seed as u64) << 8 | index as u64) ^ 0x4B48_4149_4C49_4E48);
    let mut left = rng.next_u64() % total;
    let p = pool.iter().find(|p| {
        let hit = left < p.weight as u64;
        left = left.saturating_sub(p.weight as u64);
        hit
    })?;
    Some(Line {
        stat: p.stat,
        base: p.min + rng.below((p.max - p.min) as usize + 1) as u32,
        plus: 0,
    })
}

/// Các dòng Khai Linh của món `item` có mã bốc `roll`; rỗng với món không phải thú cưng.
pub fn spirit_lines(cat: &Catalog, item: u32, roll: u32) -> Vec<Line> {
    if !is_pet(cat, item) {
        return Vec::new();
    }
    spirit_seeds(roll)
        .into_iter()
        .enumerate()
        .filter_map(|(i, s)| spirit_line(cat, s, i))
        .collect()
}

fn max_lines(cat: &Catalog) -> usize {
    cat.smith.spirit.costs.len().min(SPIRIT_LINES_MAX)
}

/// Lời cửa sổ Khai Linh lúc trống.
pub fn open_prompt(cat: &Catalog) -> String {
    let costs: Vec<String> = cat
        .smith
        .spirit
        .costs
        .iter()
        .enumerate()
        .map(|(i, c)| format!("dòng {}: {c} viên", i + 1))
        .collect();
    format!(
        "Khai Linh: 1 thú cưng và Khai Linh Đan\nMỗi lần mở 1 dòng chỉ số ngẫu nhiên\n{}",
        capitalize(&costs.join(" · "))
    )
}

/// Lời cửa sổ Tẩy Linh lúc trống.
pub const WASH_PROMPT: &str = "Tẩy Linh: 1 thú cưng và 1 Tẩy Linh Phù\nXoá các dòng Khai Linh\nMỗi Định Linh Phù giữ lại 1 dòng, từ dòng 1";

/// Lời cửa sổ Phóng sinh lúc trống.
pub fn release_prompt(cat: &Catalog) -> String {
    match cat.smith.spirit.release_refund {
        0 => "Phóng sinh: đặt 1 thú cưng\nThú cưng sẽ mất hẳn".into(),
        n => format!(
            "Phóng sinh: đặt 1 thú cưng\nThú cưng sẽ mất hẳn, nhận lại {n} {} mỗi dòng Khai Linh",
            cat.item_name(cat.smith.spirit.pill)
        ),
    }
}

pub fn prompt(cat: &Catalog, job: SpiritJob) -> String {
    match job {
        SpiritJob::Open => open_prompt(cat),
        SpiritJob::Wash => WASH_PROMPT.into(),
        SpiritJob::Release => release_prompt(cat),
    }
}

fn capitalize(s: &str) -> String {
    let mut c = s.chars();
    c.next()
        .map(|f| f.to_uppercase().chain(c).collect())
        .unwrap_or_default()
}

fn line_text(l: &Line) -> String {
    format!("{} +{}", l.stat.name(), l.total())
}

/// Món đặt vào cửa sổ, chia theo vai: thú cưng và các chồng vật phẩm của việc. Đặt hai món cùng vai, ô trùng hay ô trống
/// là lời cửa sổ lúc trống; món không có vai là "Vật phẩm không phù hợp".
struct Placed {
    pet: Option<BagItem>,
    /// Theo thứ tự `roles` của việc.
    items: Vec<Option<BagItem>>,
}

fn place(cat: &Catalog, p: &Player, job: SpiritJob, slots: &[u8]) -> Result<Placed, String> {
    at_smith(cat, p)?;
    let empty = || prompt(cat, job);
    if slots.is_empty() || slots.len() > job.slots() {
        return Err(empty());
    }
    let s = &cat.smith.spirit;
    let roles: &[u32] = match job {
        SpiritJob::Open => &[s.pill],
        SpiritJob::Wash => &[s.wash, s.keep],
        SpiritJob::Release => &[],
    };
    let mut out = Placed {
        pet: None,
        items: vec![None; roles.len()],
    };
    for (i, &slot) in slots.iter().enumerate() {
        if slots[..i].contains(&slot) {
            return Err(empty());
        }
        let b = items::at(&p.bag, slot).ok_or_else(empty)?;
        let place = if is_pet(cat, b.item_id) {
            &mut out.pet
        } else if let Some(r) = roles.iter().position(|&r| r == b.item_id) {
            &mut out.items[r]
        } else {
            return Err(NOT_SUITABLE.into());
        };
        if place.replace(b).is_some() {
            return Err(empty());
        }
    }
    Ok(out)
}

fn need_pet(cat: &Catalog, job: SpiritJob, placed: &Placed) -> Result<BagItem, String> {
    placed.pet.ok_or_else(|| prompt(cat, job))
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct OpenPlan {
    pub pet: BagItem,
    pub pill: BagItem,
    pub cost: u16,
    /// Dòng sẽ mở (từ 0).
    pub index: usize,
}

pub fn plan_open(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<OpenPlan, String> {
    let placed = place(cat, p, SpiritJob::Open, slots)?;
    let pet = need_pet(cat, SpiritJob::Open, &placed)?;
    let name = plus_name(cat, pet.item_id, pet.plus);
    let index = spirit_seeds(pet.roll).len();
    let max = max_lines(cat);
    if index >= max {
        return Err(format!("{name} đã đủ {max} dòng Khai Linh"));
    }
    let cost = cat.smith.spirit.costs[index];
    let pill_name = cat.item_name(cat.smith.spirit.pill);
    let Some(pill) = placed.items[0] else {
        return Err(format!(
            "Khai Linh: {name} (dòng {index}/{max})\nCần {cost} {pill_name}"
        ));
    };
    if pill.qty < cost {
        return Err(format!("Cần {cost} {pill_name} (đang có {})", pill.qty));
    }
    Ok(OpenPlan {
        pet,
        pill,
        cost,
        index,
    })
}

fn pet_grant(pet: &BagItem, roll: u32, locked: bool) -> Grant {
    Grant {
        locked,
        plus: pet.plus,
        element: pet.element,
        quality: pet.quality,
        roll,
        ..Grant::new(pet.item_id, 1)
    }
}

fn spirit_quote(text: String, preview: Vec<Grant>, p: &Player) -> Quote {
    let q = Quote {
        ready: false,
        text,
        rate: 100,
        fee: 0,
        fee_currency: Currency::XuKhoa,
        luong: 0,
        preview,
    };
    finish(q, p, Ok(()))
}

fn locked_note(pet: &BagItem, by: bool, what: &str) -> String {
    if by && !pet.locked {
        format!("\nDùng {what} khoá thì thú cưng khoá giao dịch")
    } else {
        String::new()
    }
}

pub fn quote_open(cat: &Catalog, p: &Player, slots: &[u8]) -> Quote {
    let plan = match plan_open(cat, p, slots) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let pill_name = cat.item_name(plan.pill.item_id);
    let text = format!(
        "Khai Linh: {}\nDòng {}/{}: chỉ số ngẫu nhiên\n{pill_name}: {}/{}\nTỉ lệ thành công: 100%{}",
        plus_name(cat, plan.pet.item_id, plan.pet.plus),
        plan.index + 1,
        max_lines(cat),
        plan.pill.qty,
        plan.cost,
        locked_note(&plan.pet, plan.pill.locked, &pill_name),
    );
    let preview = vec![pet_grant(
        &plan.pet,
        plan.pet.roll,
        plan.pet.locked || plan.pill.locked,
    )];
    spirit_quote(text, preview, p)
}

/// `random`: số ngẫu nhiên của server cho hạt giống dòng mới.
pub fn spirit_open(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    random: u32,
    out: &mut Outcome,
) -> Result<Done, String> {
    let plan = plan_open(cat, p, slots)?;
    let before = p.bag.clone();
    let mut seeds = spirit_seeds(plan.pet.roll);
    let seed = spirit_seed(random);
    seeds.push(seed);
    items::take_at(&mut p.bag, plan.pill.slot, plan.cost).ok_or(NOT_SUITABLE)?;
    let b = p
        .bag
        .iter_mut()
        .find(|b| b.slot == plan.pet.slot)
        .ok_or(NOT_SUITABLE)?;
    b.roll = pack(&seeds);
    b.locked |= plan.pill.locked;
    out.bag_changed = true;
    let line = spirit_line(cat, seed, plan.index).ok_or(NOT_SUITABLE)?;
    Ok(Done {
        success: true,
        text: format!(
            "Khai Linh thành công! {} thêm dòng {}",
            plus_name(cat, plan.pet.item_id, plan.pet.plus),
            line_text(&line)
        ),
        items: received(&before, &p.bag),
    })
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct WashPlan {
    pub pet: BagItem,
    pub wash: BagItem,
    /// Chồng Định Linh Phù và số lá dùng (0 khi không dùng).
    pub keep: Option<(BagItem, u16)>,
    pub lines: usize,
}

impl WashPlan {
    pub fn kept(&self) -> usize {
        self.keep.map_or(0, |(_, n)| n as usize)
    }

    fn locks(&self) -> bool {
        self.wash.locked || self.keep.is_some_and(|(k, _)| k.locked)
    }
}

pub fn plan_wash(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<WashPlan, String> {
    let placed = place(cat, p, SpiritJob::Wash, slots)?;
    let pet = need_pet(cat, SpiritJob::Wash, &placed)?;
    let name = plus_name(cat, pet.item_id, pet.plus);
    let lines = spirit_seeds(pet.roll).len();
    if lines == 0 {
        return Err(format!("{name} chưa có dòng Khai Linh"));
    }
    let wash_name = cat.item_name(cat.smith.spirit.wash);
    let Some(wash) = placed.items[0] else {
        return Err(format!(
            "Tẩy Linh: {name} ({lines} dòng Khai Linh)\nCần 1 {wash_name}"
        ));
    };
    // Giữ hết thì không còn gì để tẩy: dùng tối đa số dòng − 1 lá.
    let keep = placed.items[1]
        .map(|k| (k, k.qty.min(lines as u16 - 1)))
        .filter(|&(_, n)| n > 0);
    Ok(WashPlan {
        pet,
        wash,
        keep,
        lines,
    })
}

pub fn quote_wash(cat: &Catalog, p: &Player, slots: &[u8]) -> Quote {
    let plan = match plan_wash(cat, p, slots) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let kept = plan.kept();
    let mut text = format!(
        "Tẩy Linh: {}\nXoá {} dòng, giữ {kept} dòng\n{}: {}/1",
        plus_name(cat, plan.pet.item_id, plan.pet.plus),
        plan.lines - kept,
        cat.item_name(plan.wash.item_id),
        plan.wash.qty,
    );
    if let Some((k, n)) = plan.keep {
        text += &format!("\n{}: {}/{n}", cat.item_name(k.item_id), k.qty);
    }
    text += "\nTỉ lệ thành công: 100%";
    text += &locked_note(&plan.pet, plan.locks(), "vật phẩm");
    let seeds = spirit_seeds(plan.pet.roll);
    let preview = vec![pet_grant(
        &plan.pet,
        pack(&seeds[..kept]),
        plan.pet.locked || plan.locks(),
    )];
    spirit_quote(text, preview, p)
}

pub fn spirit_wash(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    out: &mut Outcome,
) -> Result<Done, String> {
    let plan = plan_wash(cat, p, slots)?;
    let before = p.bag.clone();
    let kept = plan.kept();
    let seeds = spirit_seeds(plan.pet.roll);
    items::take_at(&mut p.bag, plan.wash.slot, 1).ok_or(NOT_SUITABLE)?;
    if let Some((k, n)) = plan.keep {
        items::take_at(&mut p.bag, k.slot, n).ok_or(NOT_SUITABLE)?;
    }
    let b = p
        .bag
        .iter_mut()
        .find(|b| b.slot == plan.pet.slot)
        .ok_or(NOT_SUITABLE)?;
    b.roll = pack(&seeds[..kept]);
    b.locked |= plan.locks();
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: format!(
            "Tẩy Linh thành công! {} còn {kept} dòng Khai Linh",
            plus_name(cat, plan.pet.item_id, plan.pet.plus)
        ),
        items: received(&before, &p.bag),
    })
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ReleasePlan {
    pub pet: BagItem,
    /// Khai Linh Đan trả lại (khoá như thú).
    pub refund: Option<Grant>,
}

pub fn plan_release(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<ReleasePlan, String> {
    let placed = place(cat, p, SpiritJob::Release, slots)?;
    let pet = need_pet(cat, SpiritJob::Release, &placed)?;
    let s = &cat.smith.spirit;
    let n = spirit_seeds(pet.roll).len() as u16 * s.release_refund;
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
        Some(g) => format!("Nhận lại: {} {}", g.qty, cat.item_name(g.item_id)),
        None => "Không nhận lại gì".into(),
    };
    let text = format!(
        "Phóng sinh: {}\nThú cưng sẽ mất hẳn\n{back}",
        plus_name(cat, plan.pet.item_id, plan.pet.plus)
    );
    spirit_quote(text, plan.refund.into_iter().collect(), p)
}

pub fn spirit_release(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    out: &mut Outcome,
) -> Result<Done, String> {
    let plan = plan_release(cat, p, slots)?;
    let before = p.bag.clone();
    items::take_at(&mut p.bag, plan.pet.slot, 1).ok_or(NOT_SUITABLE)?;
    if let Some(g) = &plan.refund {
        if !items::give(cat, p, std::slice::from_ref(g)) {
            return Err(BAG_NO_ROOM.into());
        }
    }
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: format!(
            "Đã phóng sinh {}",
            plus_name(cat, plan.pet.item_id, plan.pet.plus)
        ),
        items: received(&before, &p.bag),
    })
}
