//! Lượt leo: ải kế, máu còn lại, thẻ đang mang, ba thẻ chờ chọn, Nghỉ quân hay Liều.

use super::config::{Card, TrialRules};
use super::messages::TrialError;
use crate::action::GameError;
use crate::rng::Rng;

/// Số thẻ đưa ra sau mỗi ải.
pub const OFFER: usize = 3;
pub const LEVEL_MAX: u8 = 2;
/// Máu của lượt leo tính theo phần nghìn: đổi đồ giữa chừng không được lợi máu.
pub const FULL: u32 = 1000;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Held {
    pub card: Card,
    pub level: u8,
}

/// Số là mã trong gói.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Phase {
    /// Chờ vào ải kế (đang đánh cũng ở bước này).
    Ready = 1,
    Cards = 2,
    Camp = 3,
    Lost = 4,
    Won = 5,
}

#[derive(Debug, Clone, PartialEq)]
pub struct Run {
    /// Cấp lúc xuất trận, giữ tới hết lượt.
    pub level: u16,
    /// Phần nghìn ([`FULL`]).
    pub hp: u32,
    pub cleared: usize,
    pub hand: Vec<Held>,
    /// `level` là bậc nhận được nếu chọn.
    pub offer: Vec<Held>,
    pub phase: Phase,
    /// Ải kế đang chịu phần thêm của Liều.
    pub risky: bool,
    /// Cánh đã hồi sinh trong lượt leo này.
    pub revived: bool,
}

impl Run {
    pub fn new(level: u16) -> Run {
        Run {
            level,
            hp: FULL,
            cleared: 0,
            hand: Vec::new(),
            offer: Vec::new(),
            phase: Phase::Ready,
            risky: false,
            revived: false,
        }
    }

    /// Ải kế, đếm từ 0.
    pub fn gate(&self) -> usize {
        self.cleared
    }

    pub fn over(&self) -> bool {
        matches!(self.phase, Phase::Lost | Phase::Won)
    }

    fn at(&self, phase: Phase) -> Result<(), GameError> {
        if self.phase == phase {
            Ok(())
        } else {
            Err(TrialError::WrongStep.into())
        }
    }

    pub fn check_enter(&self) -> Result<(), GameError> {
        self.at(Phase::Ready)
    }

    pub fn hp_of(&self, max_hp: u32) -> u32 {
        ((max_hp as u64 * self.hp as u64).div_ceil(FULL as u64) as u32).clamp(1, max_hp.max(1))
    }

    fn heal(&mut self, percent: u32) {
        self.hp = (self.hp + percent * FULL / 100).min(FULL);
    }

    pub fn won(&mut self, rules: &TrialRules, hp: u32, max_hp: u32, revived: bool, rng: &mut Rng) {
        self.revived |= revived;
        self.hp = ((hp as u64 * FULL as u64 / max_hp.max(1) as u64) as u32).clamp(1, FULL);
        let nourish = self.hand.iter().find(|h| h.card == Card::Nourish).copied();
        if let Some(h) = nourish {
            self.heal(rules.cards.value(h.card, h.level));
        }
        self.cleared += 1;
        let risky = std::mem::take(&mut self.risky);
        if self.cleared >= rules.gates.len() {
            self.phase = Phase::Won;
            self.offer.clear();
            return;
        }
        self.offer = self.draw(risky, rng);
        self.phase = Phase::Cards;
    }

    pub fn lost(&mut self) {
        self.phase = Phase::Lost;
        self.hp = 0;
        self.offer.clear();
    }

    /// Thẻ khác nhau, trừ thẻ đã bậc 2; thẻ đang mang thì ra ở bậc 2.
    fn draw(&self, risky: bool, rng: &mut Rng) -> Vec<Held> {
        let level = |c: Card| {
            self.hand
                .iter()
                .find(|h| h.card == c)
                .map_or(0, |h| h.level)
        };
        let mut pool: Vec<Card> = Card::all().filter(|&c| level(c) < LEVEL_MAX).collect();
        let mut out = Vec::new();
        while out.len() < OFFER && !pool.is_empty() {
            let card = pool.swap_remove(rng.below(pool.len()));
            out.push(Held {
                card,
                level: if risky || level(card) > 0 {
                    LEVEL_MAX
                } else {
                    1
                },
            });
        }
        out
    }

    /// `index` `None`: không lấy thẻ nào. `drop`: thẻ đang mang phải bỏ khi tay đã đầy.
    pub fn pick(
        &mut self,
        rules: &TrialRules,
        index: Option<usize>,
        drop: Option<usize>,
    ) -> Result<(), GameError> {
        self.at(Phase::Cards)?;
        if let Some(i) = index {
            let got = *self.offer.get(i).ok_or(TrialError::NoSuchCard)?;
            if let Some(h) = self.hand.iter_mut().find(|h| h.card == got.card) {
                h.level = got.level;
            } else if self.hand.len() < rules.hand_max as usize {
                self.hand.push(got);
            } else {
                let at = drop
                    .and_then(|d| self.hand.get_mut(d))
                    .ok_or(TrialError::HandFull)?;
                *at = got;
            }
        }
        self.offer.clear();
        self.phase = if rules.camps.contains(&(self.cleared as u8)) {
            Phase::Camp
        } else {
            Phase::Ready
        };
        Ok(())
    }

    pub fn camp(&mut self, rules: &TrialRules, risk: bool) -> Result<(), GameError> {
        self.at(Phase::Camp)?;
        if risk {
            self.risky = true;
        } else {
            self.heal(rules.camp_heal);
        }
        self.phase = Phase::Ready;
        Ok(())
    }
}
