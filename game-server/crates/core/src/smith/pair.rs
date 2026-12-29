//! Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục: hai cửa sổ 2 ô của Pháp sư → Chế tạo (game gốc `s2c/99` "abcd1005",
//! "abcd1008", đo CR1). Luật: docs/rules/smith.md#đổi-hệ-trang-bị và #ghép-nhẫn-luyện-ngục.
//!
//! Lời cửa sổ lúc trống và các số (Linh Châu theo bậc, 50%, miễn phí, 2 nhẫn cùng tầng còn nguyên độ bền, thất bại mất 1
//! nhẫn và nhẫn khoá mất trước) đo CR1. Còn lại là **project đặt** vì CR1 chưa làm thật lần nào: hệ mới theo loại Linh
//! Châu, Đổi hệ 100% không tốn Xu, giữ cấp + và chỉ số, Linh Châu khoá thì món khoá, nhẫn ra đầy độ bền và khoá khi có
//! nhẫn khoá, tầng cuối không ghép tiếp, mọi lời từ chối và kết quả.

use super::{
    finish, gear_at, near_smith, plus_name, received, Done, Quote, ReelementNeeds, SmithDone,
    SmithError, SmithLine,
};
use crate::action::{GameError, Outcome};
use crate::data::{Catalog, EquipSlot};
use crate::history::{Action, ActionItem, ActionKind, ActionResult};
use crate::items::{self, Grant};
use crate::model::{BagItem, Player};
use crate::wallet::Currency;

/// Ô của cửa sổ Ghép Nhẫn [Đo CR1: `s2c/99` n = 2].
pub const PAIR_SLOTS: usize = 2;

/// Ô của cửa sổ Đổi hệ: 1 trang bị và tối đa 2 chồng Linh Châu cùng loại, để dùng chung Linh Châu khoá và không khoá
/// (project đặt 11/12; game gốc CR1 có 2 ô).
pub const REELEMENT_SLOTS: usize = 3;

/// Tên hệ cho lời của Pháp sư; `None`: món không hệ (lời có biến thể riêng, "không hệ" nằm trong câu i18n).
fn element_name(cat: &Catalog, e: u8) -> Option<String> {
    cat.element_name(e).map(str::to_string)
}

/// Tên hệ mới của Đổi hệ (hệ của Linh Châu: 1, 2 hay 4, có tên trong world.toml). Thiếu tên (dữ liệu hỏng) thì chuỗi
/// rỗng, trước đây là "không hệ".
fn target_element(cat: &Catalog, e: u8) -> String {
    element_name(cat, e).unwrap_or_default()
}

/// Lời cửa sổ Ghép Nhẫn Luyện Ngục với `n` nhẫn đã đặt (`n` = 0 là lời lúc trống [Đo CR1]).
pub fn ring_prompt(rate: u8, n: usize) -> SmithError {
    SmithError::RingPrompt { rate, n }
}

/// Ô túi của các món đặt vào cửa sổ: 1–`max` ô khác nhau.
pub(super) fn placed(p: &Player, slots: &[u8], max: usize) -> Result<Vec<BagItem>, ()> {
    placed_from(slots, max, |s| items::at(&p.bag, s))
}

/// Như `placed`, món của mỗi ô lấy bằng `at` (Tẩy cánh, cải trang: cả món đang mặc).
pub(super) fn placed_from(
    slots: &[u8],
    max: usize,
    at: impl Fn(u8) -> Option<BagItem>,
) -> Result<Vec<BagItem>, ()> {
    if slots.is_empty()
        || slots.len() > max
        || slots
            .iter()
            .enumerate()
            .any(|(i, s)| slots[..i].contains(s))
    {
        return Err(());
    }
    slots.iter().map(|&s| at(s).ok_or(())).collect()
}

/// Số Linh Châu cần cho món cấp `level`.
pub fn reelement_need(cat: &Catalog, level: u16) -> u16 {
    cat.smith
        .reelement
        .iter()
        .rev()
        .find(|c| c.min_level <= level)
        .map_or(1, |c| c.stones)
}

/// Lời cửa sổ Đổi hệ lúc trống [Đo CR1]: số Linh Châu của từng bậc trang bị (`[[gear.kinds]]`, trừ cánh) theo
/// `smith.reelement`, các bậc liền nhau cùng số viên gộp một dòng.
pub fn reelement_prompt(cat: &Catalog) -> SmithError {
    let mut tiers: Vec<u16> = cat
        .gear
        .kinds
        .iter()
        .filter(|k| !matches!(k.slot, EquipSlot::Wing | EquipSlot::Pet))
        .map(|k| k.tier)
        .collect();
    tiers.sort_unstable();
    tiers.dedup();
    let mut rows: Vec<(Vec<u16>, u16)> = Vec::new();
    for t in tiers {
        let need = reelement_need(cat, t);
        match rows.last_mut() {
            Some((same, n)) if *n == need => same.push(t),
            _ => rows.push((vec![t], need)),
        }
    }
    SmithError::ReelementPrompt {
        needs: ReelementNeeds::new(&rows),
    }
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ReelementPlan {
    pub gear: BagItem,
    /// Các chồng Linh Châu đã đặt (cùng loại), chồng khoá trước.
    pub stones: Vec<BagItem>,
    pub need: u16,
    pub element: u8,
}

impl ReelementPlan {
    /// Tổng Linh Châu đã đặt.
    pub fn have(&self) -> u16 {
        self.stones
            .iter()
            .fold(0u16, |n, b| n.saturating_add(b.qty))
    }

    /// Số lấy ở từng chồng: chồng khoá trước, rồi chồng không khoá.
    pub fn takes(&self) -> Vec<(BagItem, u16)> {
        let mut rest = self.need;
        let mut out = Vec::new();
        for b in &self.stones {
            let n = rest.min(b.qty);
            if n > 0 {
                out.push((*b, n));
                rest -= n;
            }
        }
        out
    }

    /// Có dùng tới Linh Châu khoá: món ra khoá giao dịch.
    pub fn uses_locked(&self) -> bool {
        self.takes().iter().any(|(b, _)| b.locked)
    }
}

/// Trang bị đổi hệ được: như Nâng cấp (không thú cưng), có phần hệ (không cánh) và không phải món chỉ số cố định
/// (Luyện Ngục, Băng Kiếm).
pub(super) fn reelement_gear(cat: &Catalog, p: &Player, b: &BagItem) -> bool {
    gear_at(cat, p, b.slot).is_ok_and(|(_, d)| d.equip.as_ref().is_some_and(|e| !e.fixed))
        && crate::gear::has_element_part(cat, b.item_id)
}

pub fn plan_reelement(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<ReelementPlan, GameError> {
    near_smith(cat, p)?;
    let placed = placed(p, slots, REELEMENT_SLOTS).map_err(|_| reelement_prompt(cat))?;
    let mut gear = None;
    let mut stones: Vec<BagItem> = Vec::new();
    let mut element = None;
    for b in placed {
        if let Some(l) = cat.smith.linh_chau.iter().find(|l| l.item == b.item_id) {
            if stones.first().is_some_and(|s| s.item_id != b.item_id) {
                return Err(SmithError::ReelementMixed.into());
            }
            stones.push(b);
            element = Some(l.element);
        } else if reelement_gear(cat, p, &b) {
            if gear.replace(b).is_some() {
                return Err(reelement_prompt(cat).into());
            }
        } else {
            return Err(SmithError::NotSuitable.into());
        }
    }
    let Some(gear) = gear else {
        return Err(reelement_prompt(cat).into());
    };
    let level = cat
        .item(gear.item_id)
        .and_then(|d| d.equip.as_ref())
        .map_or(0, |e| e.level);
    let need = reelement_need(cat, level);
    let name = plus_name(cat, gear.item_id, gear.plus);
    let Some(element) = element else {
        return Err(match element_name(cat, gear.element) {
            Some(element) => SmithError::ReelementNeed {
                item: name,
                element,
                need,
            },
            None => SmithError::ReelementNeedNoElement { item: name, need },
        }
        .into());
    };
    if element == gear.element {
        return Err(SmithError::AlreadyElement {
            item: name,
            element: target_element(cat, element),
        }
        .into());
    }
    // Chồng khoá trước (sắp xếp giữ thứ tự đặt trong cùng loại khoá).
    stones.sort_by_key(|b| !b.locked);
    let plan = ReelementPlan {
        gear,
        stones,
        need,
        element,
    };
    if plan.have() < need {
        return Err(SmithError::NeedItems {
            need,
            item: cat.item_name(plan.stones[0].item_id),
            have: plan.have(),
        }
        .into());
    }
    Ok(plan)
}

fn reelement_grant(cat: &Catalog, plan: &ReelementPlan) -> Grant {
    let g = &plan.gear;
    Grant {
        locked: g.locked || plan.uses_locked(),
        plus: g.plus,
        element: plan.element,
        quality: g.quality,
        roll: crate::gear::reelement_roll(cat, g.item_id, g.roll, plan.element),
        gems: g.gems,
        ..Grant::new(g.item_id, 1)
    }
}

pub fn quote_reelement(cat: &Catalog, p: &Player, slots: &[u8]) -> Quote {
    let plan = match plan_reelement(cat, p, slots) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let item = plus_name(cat, plan.gear.item_id, plan.gear.plus);
    let to = target_element(cat, plan.element);
    let head = match element_name(cat, plan.gear.element) {
        Some(from) => SmithLine::Reelement { item, from, to },
        None => SmithLine::ReelementFromNone { item, to },
    };
    let mut text = vec![
        head.into(),
        SmithLine::ItemCount {
            item: cat.item_name(plan.stones[0].item_id),
            have: plan.have(),
            need: plan.need,
        }
        .into(),
        SmithLine::Rate { rate: 100 }.into(),
    ];
    if plan.uses_locked() && !plan.gear.locked {
        text.push(SmithLine::ReelementLockedNote.into());
    }
    let q = Quote {
        ready: false,
        text,
        rate: 100,
        fee: 0,
        fee_currency: Currency::Xu,
        kim: 0,
        preview: vec![reelement_grant(cat, &plan)],
        choices: Vec::new(),
    };
    finish(q, p, Ok(()))
}

pub fn reelement(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_reelement(cat, p, slots)?;
    let before = p.bag.clone();
    let takes = plan.takes();
    for (b, n) in &takes {
        items::take_at(&mut p.bag, b.slot, *n).ok_or(SmithError::NotSuitable)?;
    }
    let g = reelement_grant(cat, &plan);
    let b = p
        .bag
        .iter_mut()
        .find(|b| b.slot == plan.gear.slot)
        .ok_or(SmithError::NotSuitable)?;
    b.element = g.element;
    b.roll = g.roll;
    b.locked = g.locked;
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: SmithDone::Reelement {
            item: plus_name(cat, plan.gear.item_id, plan.gear.plus),
            element: target_element(cat, plan.element),
        },
        items: received(&before, &p.bag),
        log: Action {
            element_after: plan.element,
            rate: Some(100),
            materials: takes
                .iter()
                .map(|(b, n)| ActionItem::of_bag(b, *n))
                .collect(),
            ..Action::on(ActionKind::Reelement, &plan.gear)
        },
    })
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct RingPlan {
    pub rings: [BagItem; 2],
    pub next: u32,
    /// Nhẫn mất khi thất bại: nhẫn khoá trước [Đo CR1 lời].
    pub lose: u8,
}

fn tier_of(cat: &Catalog, item: u32) -> Option<usize> {
    cat.smith.ring_tiers.iter().position(|&r| r == item)
}

pub fn plan_ring(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<RingPlan, GameError> {
    near_smith(cat, p)?;
    let rate = cat.smith.ring_rate;
    let rings = placed(p, slots, PAIR_SLOTS).map_err(|_| ring_prompt(rate, 0))?;
    if rings.iter().any(|b| tier_of(cat, b.item_id).is_none()) {
        return Err(SmithError::NotSuitable.into());
    }
    let [a, b] = rings[..] else {
        return Err(ring_prompt(rate, rings.len()).into());
    };
    if a.item_id != b.item_id {
        return Err(SmithError::RingSameTier.into());
    }
    if let Some(worn) = [a, b]
        .iter()
        .find(|r| r.durability < cat.max_durability(r.item_id))
    {
        return Err(SmithError::RingWorn {
            item: cat.item_name(worn.item_id),
        }
        .into());
    }
    let tier = tier_of(cat, a.item_id).unwrap_or(0);
    let Some(&next) = cat.smith.ring_tiers.get(tier + 1) else {
        return Err(SmithError::RingTop {
            item: cat.item_name(a.item_id),
        }
        .into());
    };
    let lose = if b.locked && !a.locked {
        b.slot
    } else {
        a.slot
    };
    Ok(RingPlan {
        rings: [a, b],
        next,
        lose,
    })
}

fn ring_grant(plan: &RingPlan) -> Grant {
    Grant {
        locked: plan.rings.iter().any(|r| r.locked),
        ..Grant::new(plan.next, 1)
    }
}

pub fn quote_ring(cat: &Catalog, p: &Player, slots: &[u8]) -> Quote {
    let plan = match plan_ring(cat, p, slots) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let rate = cat.smith.ring_rate;
    let item = cat.item_name(plan.next);
    let result = if plan.rings.iter().any(|r| r.locked) {
        SmithLine::RingResultLocked { item }
    } else {
        SmithLine::RingResult { item }
    };
    let text = vec![ring_prompt(rate, 2).into(), result.into()];
    let q = Quote {
        ready: false,
        text,
        rate: rate as u32,
        fee: 0,
        fee_currency: Currency::Xu,
        kim: 0,
        preview: vec![ring_grant(&plan)],
        choices: Vec::new(),
    };
    finish(q, p, Ok(()))
}

/// `dice` 0..100: thành công khi nhỏ hơn `ring_rate`. Thành công mất cả 2 nhẫn và nhận nhẫn tầng kế (đầy độ bền); thất
/// bại mất 1 nhẫn (khoá trước), nhẫn kia còn.
pub fn ring_merge(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    dice: u32,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_ring(cat, p, slots)?;
    let before = p.bag.clone();
    let ok = dice < cat.smith.ring_rate as u32;
    let name = cat.item_name(plan.rings[0].item_id);
    let mut log = Action {
        result: if ok {
            ActionResult::Success
        } else {
            ActionResult::Failed
        },
        rate: Some(cat.smith.ring_rate as u32),
        roll: Some(dice),
        ..Action::on(ActionKind::RingMerge, &plan.rings[0])
    };
    let text = if ok {
        log.materials = plan
            .rings
            .iter()
            .map(|r| ActionItem::of_bag(r, 1))
            .collect();
        log.received = vec![ActionItem::of_grant(&ring_grant(&plan))];
        for r in &plan.rings {
            items::take_at(&mut p.bag, r.slot, 1).ok_or(SmithError::NotSuitable)?;
        }
        if !items::give(cat, p, &[ring_grant(&plan)]) {
            return Err(SmithError::BagNoRoom.into());
        }
        SmithDone::RingOk {
            item: cat.item_name(plan.next),
        }
    } else {
        log.materials = plan
            .rings
            .iter()
            .filter(|r| r.slot == plan.lose)
            .map(|r| ActionItem::of_bag(r, 1))
            .collect();
        items::take_at(&mut p.bag, plan.lose, 1).ok_or(SmithError::NotSuitable)?;
        SmithDone::RingFail { item: name }
    };
    out.bag_changed = true;
    Ok(Done {
        success: ok,
        text,
        items: received(&before, &p.bag),
        log,
    })
}
