//! Linh thú: Pháp sư → Chế tạo → Linh thú → Khai Linh, Tẩy Linh, Phóng sinh. Luật: docs/rules/smith.md#linh-thú.
//!
//! Đo được (ảnh của người dùng 04/12, Chợ trời CT1): thú cưng có 2 dòng % mặc định theo loài, không tăng theo +N; thú lên
//! tới +8, mỗi cấp thêm đúng 3% vào một chỉ số ngẫu nhiên (ba con +8 đều có dòng thêm cộng lại 24%), trúng lại chỉ số cũ
//! thì cộng dồn; mọi thú trên Chợ trời CT1 đều phẩm chất Thường. Người dùng cho biết: Khai Linh Đan (30 Lượng) nâng thú
//! +1, mất 1 viên mỗi lần, luôn thành công; Tẩy Linh đưa thú về +0 bằng Tẩy Linh Phù; bộ chỉ số ngẫu nhiên là phòng thủ,
//! sức tấn công, kinh nghiệm, sát thương đánh thường và kỹ năng lên quái, sinh lực, đánh xuyên giáp (chỉ Slime và Dơi).
//! Cửa sổ (số ô, lời) và % của phẩm chất trên Thường là **project đặt**: client 1.2.0 không có chữ của các cửa sổ này.
//!
//! Mỗi lần Khai Linh lưu trong mã bốc (`roll`) của thú: 8 lần × 4 bit, lần 1 ở bit thấp, mỗi ô là vị trí trong
//! `spirit.pool` + 1 (0: chưa có). Thú cưng không bốc chỉ số (không có `[[gear.kinds]]` ô `pet`), nên `roll` của nó trống
//! trước lần Khai Linh đầu. Số % tính lúc đọc theo phẩm chất và bảng hiện tại, như chỉ số trang bị tính từ `roll`; dòng
//! đi theo thú qua túi, ô mặc, thư, Chợ trời mà không cần cột mới.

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
/// Số dòng tối đa của `spirit.pool` (4 bit, 0 là ô trống).
pub const SPIRIT_POOL_MAX: usize = 15;
const PICK_BITS: u32 = 4;
const PICK_MASK: u32 = (1 << PICK_BITS) - 1;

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

    /// Số ô của cửa sổ: Khai Linh 2 (thú, Khai Linh Đan), Tẩy Linh 2 (thú, Tẩy Linh Phù), Phóng sinh 1.
    pub fn slots(self) -> usize {
        match self {
            SpiritJob::Open | SpiritJob::Wash => 2,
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
    /// Khai Linh Đan, Tẩy Linh Phù (717, 718 của bảng vật phẩm).
    pub pill: u32,
    pub wash: u32,
    /// Số Khai Linh Đan mỗi lần Khai Linh.
    pub cost: u16,
    /// Cấp + tối đa của thú (1–8).
    pub max_level: u8,
    /// % mỗi lần Khai Linh theo phẩm chất của thú (Thường, Hiếm, Quý, Sử Thi).
    pub step: [u32; 4],
    /// Bộ chỉ số của Khai Linh (tối đa 15 dòng).
    pub pool: Vec<SpiritStat>,
    /// Phóng sinh trả lại bấy nhiêu Khai Linh Đan mỗi cấp + (0: không trả gì).
    pub release_refund: u16,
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
            cost: 1,
            max_level: SPIRIT_LEVEL_MAX,
            step: [3, 4, 5, 6],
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
    if s.step.iter().any(|v| !(1..=100).contains(v)) {
        out.push("smith: spirit.step cần 4 số 1–100 (Thường, Hiếm, Quý, Sử Thi)".into());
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
    if s.pill == s.wash {
        out.push("smith: spirit.pill, wash phải là hai món khác nhau".into());
    }
}

pub(super) fn spirit_problems(cat: &Catalog, out: &mut Vec<String>) {
    let s = &cat.smith.spirit;
    for (what, id) in [("pill", s.pill), ("wash", s.wash)] {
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
        if is_pet(cat, item.id) && spirit_eligible(cat, item.id).is_empty() {
            out.push(format!(
                "smith: spirit.pool không có chỉ số nào cho thú {}",
                item.id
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

/// Vị trí trong `spirit.pool` của từng lần Khai Linh, lần 1 trước.
pub fn spirit_picks(roll: u32) -> Vec<u8> {
    (0..SPIRIT_LEVEL_MAX as u32)
        .map(|i| ((roll >> (i * PICK_BITS)) & PICK_MASK) as u8)
        .take_while(|&v| v != 0)
        .map(|v| v - 1)
        .collect()
}

fn pack(picks: &[u8]) -> u32 {
    picks
        .iter()
        .take(SPIRIT_LEVEL_MAX as usize)
        .enumerate()
        .fold(0, |r, (i, &v)| {
            r | (((v as u32 + 1) & PICK_MASK) << (i as u32 * PICK_BITS))
        })
}

/// % mỗi lần Khai Linh của thú phẩm chất `quality`.
pub fn spirit_step(cat: &Catalog, quality: u8) -> u32 {
    cat.smith.spirit.step[(quality as usize).min(3)]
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

/// Bốc một dòng của bộ chỉ số theo `weight` từ số ngẫu nhiên `random`.
pub fn spirit_pick(cat: &Catalog, pet: u32, random: u32) -> Option<usize> {
    let pool = &cat.smith.spirit.pool;
    let can = spirit_eligible(cat, pet);
    let total: u64 = can.iter().map(|&i| pool[i].weight as u64).sum();
    if total == 0 {
        return None;
    }
    let mut left = Rng::new(random as u64 ^ 0x4B48_4149_4C49_4E48).next_u64() % total;
    can.into_iter().find(|&i| {
        let w = pool[i].weight as u64;
        let hit = left < w;
        left = left.saturating_sub(w);
        hit
    })
}

/// Các dòng Khai Linh của món `item` có mã bốc `roll`: mỗi chỉ số một dòng (theo lần đầu trúng), số = số lần trúng ×
/// % của phẩm chất. Rỗng với món không phải thú cưng.
pub fn spirit_lines(cat: &Catalog, item: u32, roll: u32, quality: u8) -> Vec<Line> {
    if !is_pet(cat, item) {
        return Vec::new();
    }
    let step = spirit_step(cat, quality);
    let pool = &cat.smith.spirit.pool;
    let mut out: Vec<Line> = Vec::new();
    for i in spirit_picks(roll) {
        let Some(p) = pool.get(i as usize) else {
            continue;
        };
        match out.iter_mut().find(|l| l.stat == p.stat) {
            Some(l) => l.base += step,
            None => out.push(Line {
                stat: p.stat,
                base: step,
                plus: 0,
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
        common: s.step[0],
        rare: s.step[1],
        precious: s.step[2],
        epic: s.step[3],
    }
}

/// Lời cửa sổ Tẩy Linh lúc trống.
pub fn wash_prompt(cat: &Catalog) -> SmithError {
    SmithError::WashPrompt {
        item: cat.item_name(cat.smith.spirit.wash),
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

/// Món đặt vào cửa sổ: thú cưng và chồng vật phẩm của việc. Đặt hai món cùng vai, ô trùng hay ô trống là lời cửa sổ
/// lúc trống; món không có vai là "Vật phẩm không phù hợp".
struct Placed {
    pet: Option<BagItem>,
    item: Option<BagItem>,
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
        roll,
        ..Grant::new(pet.item_id, 1)
    }
}

fn spirit_quote(text: Vec<QuoteLine>, preview: Vec<Grant>, p: &Player) -> Quote {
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

/// Dòng "Dùng … khoá thì thú cưng khoá giao dịch" khi món `what` khoá mà thú chưa khoá.
fn locked_note(text: &mut Vec<QuoteLine>, pet: &BagItem, by: bool, what: String) {
    if by && !pet.locked {
        text.push(SmithLine::PetLockedNote { item: what }.into());
    }
}

/// Cấp + của thú theo số lần Khai Linh (khớp `plus` của món).
fn level(pet: &BagItem) -> u8 {
    spirit_picks(pet.roll).len() as u8
}

/// Đổi thú ở ô `slot`: mã bốc, cấp +, khoá thêm.
fn set_pet(p: &mut Player, slot: u8, roll: u32, plus: u8, lock: bool) -> Result<(), SmithError> {
    let b = p
        .bag
        .iter_mut()
        .find(|b| b.slot == slot)
        .ok_or(SmithError::NotSuitable)?;
    b.roll = roll;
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
            pct: spirit_step(cat, plan.pet.quality),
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
        plan.pet.roll,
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
    let i = spirit_pick(cat, plan.pet.item_id, random).ok_or(SmithError::NotSuitable)?;
    let mut picks = spirit_picks(plan.pet.roll);
    picks.push(i as u8);
    let plus = plan.level + 1;
    items::take_at(&mut p.bag, plan.pill.slot, plan.cost).ok_or(SmithError::NotSuitable)?;
    set_pet(p, plan.pet.slot, pack(&picks), plus, plan.pill.locked)?;
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: SmithDone::SpiritOpen {
            pet: plus_name(cat, plan.pet.item_id, plus),
            pct: spirit_step(cat, plan.pet.quality),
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
}

pub fn plan_wash(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<WashPlan, GameError> {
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
    Ok(WashPlan { pet, wash, level })
}

pub fn quote_wash(cat: &Catalog, p: &Player, slots: &[u8]) -> Quote {
    let plan = match plan_wash(cat, p, slots) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let wash_name = cat.item_name(plan.wash.item_id);
    let mut text = vec![
        SmithLine::WashHeader {
            pet: plus_name(cat, plan.pet.item_id, plan.pet.plus),
        }
        .into(),
        SmithLine::WashStep { level: plan.level }.into(),
        SmithLine::ItemCount {
            item: wash_name.clone(),
            have: plan.wash.qty,
            need: 1,
        }
        .into(),
        SmithLine::Rate { rate: 100 }.into(),
    ];
    locked_note(&mut text, &plan.pet, plan.wash.locked, wash_name);
    let preview = vec![pet_grant(
        &plan.pet,
        0,
        0,
        plan.pet.locked || plan.wash.locked,
    )];
    spirit_quote(text, preview, p)
}

pub fn spirit_wash(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_wash(cat, p, slots)?;
    let before = p.bag.clone();
    items::take_at(&mut p.bag, plan.wash.slot, 1).ok_or(SmithError::NotSuitable)?;
    set_pet(p, plan.pet.slot, 0, 0, plan.wash.locked)?;
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: SmithDone::SpiritWash {
            pet: plus_name(cat, plan.pet.item_id, 0),
        },
        items: received(&before, &p.bag),
        log: Action {
            plus_after: 0,
            rate: Some(100),
            materials: vec![ActionItem::of_bag(&plan.wash, 1)],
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
