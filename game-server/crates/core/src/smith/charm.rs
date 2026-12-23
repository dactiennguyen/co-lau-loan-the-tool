//! Ghép bùa: từ 2 bùa cùng loại, cùng cấp (nhiều nhất theo từng bậc) ghép ra 1 bùa cấp kế (Bùa bảo vệ, Chuyển hoá trang bị). Của bản làm lại, game gốc
//! không có. Luật: docs/rules/smith.md#ghép-bùa.

use serde::{Deserialize, Serialize};

use super::{
    fee_line, finish, near_smith, pay, received, room_after, CharmRates, Done, Quote, SmithDone,
    SmithError, SmithLine, FEE_MAX,
};
use crate::action::{CommonError, GameError, Outcome};
use crate::data::Catalog;
use crate::history::{Action, ActionItem, ActionKind, ActionResult};
use crate::items::{self, Grant, LOCK_SCALE};
use crate::model::{BagItem, Player};
use crate::wallet::Currency;

/// Số bùa ít nhất mỗi lần ghép.
pub const CHARM_MIN: u32 = 2;
/// Số bùa nhiều nhất admin đặt được cho một bậc (5% mỗi bùa là đủ 100%).
pub const CHARM_LIMIT: u32 = 20;
const RATES_LIMIT: usize = (CHARM_LIMIT - CHARM_MIN + 1) as usize;

/// Một bậc ghép: `from` → `to`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct CharmStep {
    pub from: u32,
    pub to: u32,
    /// Tắt thì bùa `from` tạm không ghép được.
    pub open: bool,
    /// % thành công khi đặt 2, 3, 4… bùa. Số dòng quyết định số bùa nhiều nhất (`max`).
    pub rates: Vec<u8>,
    /// Phí mỗi lần, trả bằng `fee_currency`.
    pub fee: u64,
    /// 0 Xu, 1 Xu khóa (thiếu thì lấy cả Xu), 2 Kim. Không ghi ra khi là Xu khóa.
    #[serde(default = "xu_khoa", skip_serializing_if = "is_xu_khoa")]
    pub fee_currency: u8,
    /// Số bùa trả lại khi thất bại (luôn mất ít nhất 1 bùa).
    pub keep: u8,
    /// Phần vạn bùa ra khoá giao dịch: 10 000 luôn khoá, 0 không khoá, ở giữa bốc mỗi lần ghép. Không đặt thì theo bùa đặt vào
    /// (có một bùa khoá là khoá).
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub lock_rate: Option<u16>,
}

fn xu_khoa() -> u8 {
    Currency::XuKhoa as u8
}

fn is_xu_khoa(c: &u8) -> bool {
    *c == xu_khoa()
}

impl CharmStep {
    fn new(from: u32, to: u32) -> Self {
        Self {
            from,
            to,
            open: true,
            rates: vec![40, 60, 80, 100],
            fee: 0,
            fee_currency: xu_khoa(),
            keep: 1,
            lock_rate: None,
        }
    }

    /// Các tỉ lệ dùng được: tới dòng đầu tiên đủ 100%, thêm bùa nữa chỉ phí bùa.
    fn usable(&self) -> &[u8] {
        let n = self.rates.iter().position(|&r| r >= 100);
        &self.rates[..n.map_or(self.rates.len(), |i| i + 1)]
    }

    /// Số bùa nhiều nhất mỗi lần ghép.
    pub fn max(&self) -> u32 {
        CHARM_MIN + (self.usable().len() as u32).saturating_sub(1)
    }

    /// % của lần ghép `count` bùa; `None` khi ngoài 2–`max`.
    pub fn rate(&self, count: u32) -> Option<u8> {
        self.usable()
            .get(count.checked_sub(CHARM_MIN)? as usize)
            .copied()
    }

    fn currency(&self) -> Currency {
        Currency::from_u8(self.fee_currency).unwrap_or(Currency::XuKhoa)
    }

    /// Số bùa mất khi thất bại với `count` bùa đã đặt.
    fn lost(&self, count: u32) -> u32 {
        count.saturating_sub(u32::from(self.keep)).max(1)
    }
}

/// Số bùa nhiều nhất của từng loại bùa: `(món, số bùa)`, gửi client (gói SmithCharmLimits).
pub fn charm_limits(cat: &Catalog) -> Vec<(u32, u8)> {
    let steps = cat.smith.charm_steps.iter();
    steps.map(|s| (s.from, s.max() as u8)).collect()
}

/// Ghép tới Bùa thần cấp (816) và Chuyển hoá siêu cấp (830), mỗi bùa 20% (5 bùa là chắc chắn), thất bại trả lại 1 bùa, miễn phí.
pub fn default_charm_steps() -> Vec<CharmStep> {
    [
        (35, 36),
        (36, 37),
        (37, 38),
        (38, 816),
        (616, 617),
        (617, 618),
        (618, 830),
    ]
    .map(|(from, to)| CharmStep::new(from, to))
    .to_vec()
}

pub(super) fn charm_rule_problems(steps: &[CharmStep], out: &mut Vec<String>) {
    for (i, s) in steps.iter().enumerate() {
        let at = format!("smith: charm_steps {} → {}", s.from, s.to);
        if steps[..i].iter().any(|o| o.from == s.from) {
            out.push(format!("{at}: mỗi bùa chỉ một dòng"));
        }
        if !(1..=RATES_LIMIT).contains(&s.rates.len()) {
            out.push(format!(
                "{at}: rates cần 1–{RATES_LIMIT} số (2–{CHARM_LIMIT} bùa)"
            ));
        }
        if s.rates.iter().any(|r| !(1..=100).contains(r)) {
            out.push(format!("{at}: tỉ lệ cần 1–100%"));
        }
        if s.rates.windows(2).any(|w| w[1] < w[0]) {
            out.push(format!("{at}: thêm bùa thì tỉ lệ không được giảm"));
        }
        if s.fee > FEE_MAX {
            out.push(format!("{at}: phí tối đa {FEE_MAX}"));
        }
        if Currency::from_u8(s.fee_currency).is_none() {
            out.push(format!("{at}: fee_currency 0 Xu, 1 Xu khóa, 2 Kim"));
        }
        if s.lock_rate.is_some_and(|l| l > LOCK_SCALE) {
            out.push(format!("{at}: lock_rate 0–{LOCK_SCALE}"));
        }
        if usize::from(s.keep) > s.rates.len() {
            out.push(format!("{at}: trả lại tối đa {} bùa", s.rates.len()));
        }
    }
}

/// Bùa có thật, cùng loại, ra bùa cấp cao hơn (nên các bậc không bao giờ thành vòng tròn).
pub(super) fn charm_problems(cat: &Catalog, out: &mut Vec<String>) {
    for s in &cat.smith.charm_steps {
        let grade = |id| {
            cat.item(id)
                .map(|d| (d.charm, d.transmute))
                .unwrap_or_default()
        };
        let (from, to) = (grade(s.from), grade(s.to));
        let up = |a: u8, b: u8, other: (u8, u8)| a > 0 && b > a && other == (0, 0);
        if !up(from.0, to.0, (from.1, to.1)) && !up(from.1, to.1, (from.0, to.0)) {
            out.push(format!(
                "smith: charm_steps {} → {} cần hai Bùa bảo vệ hay hai Chuyển hoá, món ra cấp cao hơn",
                s.from, s.to
            ));
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct CharmPlan {
    pub step: CharmStep,
    /// `(chồng trong túi, số bùa lấy)`: chồng khoá trước, rồi theo thứ tự đặt.
    pub picks: Vec<(BagItem, u16)>,
    pub count: u32,
    pub rate: u8,
}

impl CharmPlan {
    /// Lấy `n` bùa, chồng khoá trước.
    fn takes(&self, n: u32) -> Vec<(BagItem, u16)> {
        let mut left = n;
        self.picks
            .iter()
            .filter_map(|(b, qty)| {
                let take = left.min(u32::from(*qty)) as u16;
                left -= u32::from(take);
                (take > 0).then_some((*b, take))
            })
            .collect()
    }

    /// Đủ chỗ cho bùa ra (khoá hay không, bốc ra kiểu nào cũng vừa) sau khi trừ hết bùa đặt.
    fn room(&self, cat: &Catalog, p: &Player) -> Result<(), SmithError> {
        let takes: Vec<(u8, u16)> = self
            .takes(self.count)
            .iter()
            .map(|(b, n)| (b.slot, *n))
            .collect();
        let lock = self.lock();
        if lock < LOCK_SCALE {
            room_after(cat, p, &takes, &[self.grant(false)])?;
        }
        if lock > 0 {
            room_after(cat, p, &takes, &[self.grant(true)])?;
        }
        Ok(())
    }

    /// Phần vạn bùa ra khoá: `lock_rate` của bậc, không đặt thì theo bùa đặt vào.
    fn lock(&self) -> u16 {
        match self.step.lock_rate {
            Some(l) => l.min(LOCK_SCALE),
            None if self.picks.iter().any(|(b, _)| b.locked) => LOCK_SCALE,
            None => 0,
        }
    }

    fn grant(&self, locked: bool) -> Grant {
        Grant {
            locked,
            ..Grant::new(self.step.to, 1)
        }
    }
}

/// `picks`: `(ô túi, số bùa)`, cùng ô gửi nhiều lần thì cộng dồn.
pub fn plan_charm(cat: &Catalog, p: &Player, picks: &[(u8, u16)]) -> Result<CharmPlan, GameError> {
    near_smith(cat, p)?;
    let mut merged: Vec<(BagItem, u16)> = Vec::new();
    for &(slot, qty) in picks {
        if qty == 0 {
            return Err(SmithError::BadQty.into());
        }
        match merged.iter_mut().find(|(b, _)| b.slot == slot) {
            Some(m) => m.1 = m.1.saturating_add(qty),
            None => merged.push((items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?, qty)),
        }
    }
    let Some(first) = merged.first().map(|(b, _)| b.item_id) else {
        let steps = cat.smith.charm_steps.iter().filter(|s| s.open);
        return Err(SmithError::CharmPrompt {
            min: CHARM_MIN,
            max: steps.map(CharmStep::max).max().unwrap_or(CHARM_MIN),
        }
        .into());
    };
    let known = |id| cat.item(id).is_some_and(|d| d.charm > 0 || d.transmute > 0);
    if merged.iter().any(|(b, _)| !known(b.item_id)) {
        return Err(SmithError::NotSuitable.into());
    }
    if merged.iter().any(|(b, _)| b.item_id != first) {
        return Err(SmithError::CharmSameKind.into());
    }
    if merged.iter().any(|(b, qty)| *qty > b.qty) {
        return Err(SmithError::NotEnoughQty.into());
    }
    let item = cat.item_name(first);
    let Some(step) = cat.smith.charm_steps.iter().find(|s| s.from == first) else {
        return Err(SmithError::CharmTop { item }.into());
    };
    if !step.open {
        return Err(SmithError::CharmClosed { item }.into());
    }
    let count: u32 = merged.iter().map(|(_, q)| u32::from(*q)).sum();
    let Some(rate) = step.rate(count) else {
        return Err(if count < CHARM_MIN {
            SmithError::CharmNeedMore {
                item,
                rates: CharmRates::new(CHARM_MIN, step.usable()),
            }
        } else {
            SmithError::CharmTooMany { max: step.max() }
        }
        .into());
    };
    merged.sort_by_key(|(b, _)| !b.locked);
    Ok(CharmPlan {
        step: step.clone(),
        picks: merged,
        count,
        rate,
    })
}

pub fn quote_charm(cat: &Catalog, p: &Player, picks: &[(u8, u16)]) -> Quote {
    let plan = match plan_charm(cat, p, picks) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let lock = plan.lock();
    let item = cat.item_name(plan.step.to);
    let mut text = vec![
        match lock {
            0 => SmithLine::CharmResult { item },
            LOCK_SCALE => SmithLine::CharmResultLocked { item },
            lock => SmithLine::CharmResultMaybeLocked { item, lock },
        }
        .into(),
        SmithLine::Rate {
            rate: u32::from(plan.rate),
        }
        .into(),
    ];
    if plan.step.fee > 0 {
        text.push(fee_line(plan.step.fee, plan.step.currency()));
    }
    if plan.rate < 100 {
        let lost = plan.step.lost(plan.count);
        text.push(
            SmithLine::CharmFail {
                lost,
                kept: plan.count - lost,
            }
            .into(),
        );
    }
    let q = Quote {
        ready: false,
        text,
        rate: u32::from(plan.rate),
        fee: plan.step.fee,
        fee_currency: plan.step.currency(),
        kim: 0,
        preview: vec![plan.grant(lock == LOCK_SCALE)],
        choices: Vec::new(),
    };
    finish(q, p, plan.room(cat, p))
}

/// `dice` 0..100: thành công khi nhỏ hơn tỉ lệ. Thành công mất mọi bùa đã đặt, nhận 1 bùa cấp kế; thất bại trả lại `keep`
/// bùa (bùa khoá mất trước). Phí mất ở cả hai. `lock_seed`: hạt bốc khoá của bùa ra khi `lock_rate` lưng chừng.
pub fn charm_merge(
    cat: &Catalog,
    p: &mut Player,
    picks: &[(u8, u16)],
    dice: u32,
    lock_seed: u32,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_charm(cat, p, picks)?;
    plan.room(cat, p)?;
    let spent = pay(p, plan.step.fee, plan.step.currency(), 0)?;
    let success = dice < u32::from(plan.rate);
    let before = p.bag.clone();
    let lost = if success {
        plan.count
    } else {
        plan.step.lost(plan.count)
    };
    let takes = plan.takes(lost);
    for (b, n) in &takes {
        items::take_at(&mut p.bag, b.slot, *n).ok_or(SmithError::NotEnoughQty)?;
    }
    let mut log = Action {
        result: ActionResult::of(success, 0, 0),
        rate: Some(u32::from(plan.rate)),
        roll: Some(dice),
        spent,
        materials: takes
            .iter()
            .map(|(b, n)| ActionItem::of_bag(b, *n))
            .collect(),
        ..Action::new(ActionKind::CharmMerge, plan.step.to)
    };
    let text = if success {
        let locked = items::locked_count(plan.lock(), 1, u64::from(lock_seed)) > 0;
        let grant = plan.grant(locked);
        log.received = vec![ActionItem::of_grant(&grant)];
        if !items::give(cat, p, &[grant]) {
            return Err(SmithError::BagNoRoom.into());
        }
        SmithDone::CharmOk {
            item: cat.item_name(plan.step.to),
        }
    } else {
        SmithDone::CharmFail {
            lost,
            item: cat.item_name(plan.step.from),
        }
    };
    out.bag_changed = true;
    out.character_changed |= plan.step.fee > 0;
    Ok(Done {
        success,
        text,
        items: received(&before, &p.bag),
        log,
    })
}
