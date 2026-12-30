//! Tẩy cánh, cải trang: Pháp sư → Linh thú & cánh → Tẩy cánh, cải trang. Luật: docs/rules/smith.md#tẩy-cánh-cải-trang.
//!
//! Đổi mã bốc (`roll`) của món nên mọi dòng chỉ số bốc lại; cấp +, khoá, hạn dùng giữ nguyên. Dòng của cánh, cải trang tính
//! lúc đọc từ mã bốc và cấp + ([`crate::gear::wing_lines`]), nên phần cộng của cấp + tự tính trên các dòng mới: cải trang
//! mỗi cấp thêm `plus_percent`% số gốc, cánh đủ số lần cộng `step` nhưng chia lại ngẫu nhiên. Project đặt, game gốc không có.

use serde::{Deserialize, Serialize};

use super::pair::placed_from;
use super::worn::{gear_or_worn_at, piece_at, put_back};
use super::{
    finish, near_smith, plus_name, received, Done, Quote, QuoteLine, SmithDone, SmithError,
    SmithLine, StatList,
};
use crate::action::{GameError, Outcome};
use crate::data::{Catalog, EquipSlot};
use crate::gear;
use crate::history::{Action, ActionItem, ActionKind};
use crate::items::{self, Grant};
use crate::model::{BagItem, Player};
use crate::wallet::Currency;

/// Ô của cửa sổ: cánh hay cải trang, và chồng phù tẩy.
pub const WASH_SLOTS: usize = 2;
/// Số phù mỗi lần tối đa: một chồng của bảng vật phẩm.
pub const WASH_COST_MAX: u16 = 99;

/// Phù tẩy của một loại món và số phù mỗi lần.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct WashCost {
    pub item: u32,
    pub cost: u16,
}

/// Luật Tẩy cánh, cải trang (admin sửa được). Hai loại dùng chung một phù cũng được.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct GearWashRules {
    /// Tẩy Vũ Phù (831).
    pub wing: WashCost,
    /// Tẩy Diện Phù (832).
    pub costume: WashCost,
}

impl Default for GearWashRules {
    fn default() -> Self {
        Self {
            wing: WashCost { item: 831, cost: 1 },
            costume: WashCost { item: 832, cost: 1 },
        }
    }
}

impl GearWashRules {
    /// Phù và số phù của món ô `slot`; `None`: loại món không tẩy được.
    pub fn of(&self, slot: EquipSlot) -> Option<WashCost> {
        match slot {
            EquipSlot::Wing => Some(self.wing),
            EquipSlot::Costume => Some(self.costume),
            _ => None,
        }
    }

    fn uses(&self, item: u32) -> bool {
        self.wing.item == item || self.costume.item == item
    }
}

pub(super) fn wash_rule_problems(r: &GearWashRules, out: &mut Vec<String>) {
    for (what, c) in [("wing", r.wing), ("costume", r.costume)] {
        if !(1..=WASH_COST_MAX).contains(&c.cost) {
            out.push(format!(
                "smith: gear_wash.{what}.cost cần 1–{WASH_COST_MAX}"
            ));
        }
    }
}

pub(super) fn wash_problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.smith.gear_wash;
    for (what, c) in [("wing", r.wing), ("costume", r.costume)] {
        if cat.item(c.item).is_none_or(|d| d.equip.is_some()) {
            out.push(format!(
                "smith: gear_wash.{what}.item {} không có hay là trang bị",
                c.item
            ));
        } else if c.cost > cat.stack(c.item) {
            // Cửa sổ chỉ nhận một chồng phù.
            out.push(format!(
                "smith: gear_wash.{what}.cost {} nhiều hơn một chồng của món {} ({})",
                c.cost,
                c.item,
                cat.stack(c.item)
            ));
        }
    }
}

/// Lời cửa sổ lúc trống.
pub fn gear_wash_prompt(cat: &Catalog) -> SmithError {
    let r = &cat.smith.gear_wash;
    SmithError::GearWashPrompt {
        wing_cost: r.wing.cost,
        wing_item: cat.item_name(r.wing.item),
        costume_cost: r.costume.cost,
        costume_item: cat.item_name(r.costume.item),
    }
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct GearWashPlan {
    pub gear: BagItem,
    pub charm: BagItem,
    pub cost: u16,
}

pub fn plan_gear_wash(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<GearWashPlan, GameError> {
    near_smith(cat, p)?;
    let rules = &cat.smith.gear_wash;
    let empty = || gear_wash_prompt(cat);
    let mut gear: Option<(BagItem, WashCost)> = None;
    let mut charm: Option<BagItem> = None;
    // Cánh, cải trang đang mặc tẩy được, không phải cởi ra (smith::worn).
    for b in placed_from(slots, WASH_SLOTS, |s| piece_at(p, s)).map_err(|_| empty())? {
        if rules.uses(b.item_id) {
            if charm.replace(b).is_some() {
                return Err(empty().into());
            }
            continue;
        }
        let (b, def) = gear_or_worn_at(cat, p, b.slot)?;
        // Cải trang hết hạn không mặc lại được; món không có dòng để bốc (admin bỏ bảng dòng) thì tẩy không đổi gì.
        let cost = def
            .equip
            .as_ref()
            .and_then(|e| rules.of(e.slot))
            .filter(|_| !b.term.ended() && gear::has_wing_lines(cat, b.item_id))
            .ok_or(SmithError::NotSuitable)?;
        if gear.replace((b, cost)).is_some() {
            return Err(empty().into());
        }
    }
    let Some((gear, WashCost { item, cost })) = gear else {
        return Err(empty().into());
    };
    let item_name = cat.item_name(item);
    let Some(charm) = charm else {
        return Err(SmithError::GearWashNeedItem {
            gear: plus_name(cat, gear.item_id, gear.plus),
            cost,
            item: item_name,
        }
        .into());
    };
    if charm.item_id != item {
        return Err(SmithError::GearWashWrongItem {
            gear: plus_name(cat, gear.item_id, gear.plus),
            item: item_name,
        }
        .into());
    }
    if charm.qty < cost {
        return Err(SmithError::NeedItems {
            need: cost,
            item: item_name,
            have: charm.qty,
        }
        .into());
    }
    Ok(GearWashPlan { gear, charm, cost })
}

/// Các dòng của món (gốc, phần của cấp +, đá và sao) để ghi vào lời, khớp bản ghi món.
fn stats(cat: &Catalog, b: &BagItem, roll: u64) -> StatList {
    StatList::new(&gear::item_lines(
        cat, b.item_id, roll, b.quality, b.plus, &b.gems,
    ))
}

pub fn quote_gear_wash(cat: &Catalog, p: &Player, slots: &[u8]) -> Quote {
    let plan = match plan_gear_wash(cat, p, slots) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let g = &plan.gear;
    let charm = cat.item_name(plan.charm.item_id);
    let mut text: Vec<QuoteLine> = vec![
        SmithLine::GearWashHeader {
            gear: plus_name(cat, g.item_id, g.plus),
        }
        .into(),
        SmithLine::GearWashNow {
            stats: stats(cat, g, g.roll),
        }
        .into(),
        SmithLine::GearWashStep { plus: g.plus }.into(),
        SmithLine::ItemCount {
            item: charm.clone(),
            have: plan.charm.qty,
            need: plan.cost,
        }
        .into(),
    ];
    let locks = plan.charm.locked && !g.locked;
    if locks {
        text.push(SmithLine::GearLockedNote { item: charm }.into());
    }
    let q = Quote {
        ready: false,
        text,
        rate: 100,
        fee: 0,
        fee_currency: Currency::Xu,
        kim: 0,
        // Mã 0: món sẽ ra chưa có dòng nào, vì dòng mới chỉ biết sau khi tẩy.
        preview: vec![Grant {
            locked: g.locked || locks,
            plus: g.plus,
            element: g.element,
            quality: g.quality,
            roll: 0,
            term: g.term,
            gems: g.gems,
            ..Grant::new(g.item_id, 1)
        }],
        choices: Vec::new(),
    };
    finish(q, p, Ok(()))
}

/// `seed`: hạt bốc mới ([`gear::new_roll`]); món tẩy xong theo bảng dòng đang chạy.
pub fn gear_wash(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    seed: u32,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_gear_wash(cat, p, slots)?;
    let roll = gear::stamp(cat, plan.gear.item_id, seed);
    let before = p.bag.clone();
    items::take_at(&mut p.bag, plan.charm.slot, plan.cost).ok_or(SmithError::NotSuitable)?;
    let gear = BagItem {
        roll,
        locked: plan.gear.locked || plan.charm.locked,
        ..plan.gear
    };
    put_back(cat, p, &gear, out)?;
    out.bag_changed = true;
    let mut items = received(&before, &p.bag);
    // Món đang mặc không ở túi: app vẫn cần bản ghi mới của nó.
    if !items.iter().any(|b| b.slot == gear.slot) {
        items.push(gear);
    }
    Ok(Done {
        success: true,
        text: SmithDone::GearWash {
            gear: plus_name(cat, plan.gear.item_id, plan.gear.plus),
            stats: stats(cat, &plan.gear, roll),
        },
        items,
        log: Action {
            rate: Some(100),
            materials: vec![ActionItem::of_bag(&plan.charm, plan.cost)],
            ..Action::on(ActionKind::GearWash, &plan.gear)
        },
    })
}
