//! Tuyệt chiêu trong trận: sứ quân tụ chiêu, người chơi Đỡ hay Phản (docs/remake/thap-nhi-ai-plan.md mục 3).
//! `battle::Battle` gọi vào đây; trận thường không có trạng thái này.

use super::config::{BlowDef, Card, Gem, TrialRules};
use super::run::Held;
use crate::match3::FIRE_SHARE_OF_SWORDS;

/// Một viên ở thanh Phản tính bằng phần trăm, để thẻ Phá Trận cho 1,5 viên.
pub const PIECE: u32 = 100;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Charge {
    /// Số lượt người chơi còn lại, kể cả lượt đang đi.
    pub left: u8,
    pub guard: Gem,
    pub counter: Gem,
    pub guard_have: u32,
    /// Đơn vị [`PIECE`].
    pub counter_have: u32,
}

/// Chuyện vừa xảy ra với tuyệt chiêu trong nước này; số là mã trong gói.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub enum Event {
    #[default]
    None = 0,
    /// Đòn ra mà Đỡ đủ: không mất máu.
    Guarded = 1,
    /// Đỡ được một phần.
    Partial = 2,
    Countered = 3,
    /// Không Đỡ viên nào.
    Hit = 4,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Pass {
    Normal,
    /// Sứ quân mất lượt này.
    Stunned,
}

/// Đòn ra ở lượt quái: phần vạn máu tối đa người chơi phải chịu.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Strike {
    pub skill: u32,
    pub per_10k: u32,
}

/// Đếm cả trận, để đo cân bằng.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Count {
    pub guarded: u32,
    pub partial: u32,
    pub countered: u32,
    pub hit: u32,
}

#[derive(Debug, Clone, PartialEq)]
pub struct Trial {
    pub blow: BlowDef,
    pub charge_turns: u8,
    rest_turns: u8,
    pub guard_need: u32,
    /// Đơn vị [`PIECE`].
    pub counter_need: u32,
    open_percent: u32,
    pub hand: Vec<Held>,
    fire: f64,
    chain: u32,
    last_stand: u32,
    last_stand_below: u32,
    damage_cap: u32,
    piece: u32,
    pub charge: Option<Charge>,
    /// Số lượt nghỉ còn lại trước chiêu kế.
    pub rest: u8,
    /// Sứ quân sẽ mất lượt kế.
    pub stunned: bool,
    /// Người chơi đang gây thêm `open_percent`%.
    pub open: bool,
    pub event: Event,
    pub count: Count,
}

impl Trial {
    pub fn new(rules: &TrialRules, blow: &BlowDef, hand: &[Held]) -> Trial {
        let c = &rules.cards;
        let of = |card: Card| {
            hand.iter()
                .find(|h| h.card == card)
                .map_or(0, |h| c.value(card, h.level))
        };
        let fire = of(Card::FireAttack);
        let mut t = Trial {
            blow: blow.clone(),
            charge_turns: rules.charge_turns,
            rest_turns: rules.rest_turns,
            guard_need: rules.guard_need as u32,
            counter_need: rules.counter_need as u32 * PIECE,
            open_percent: rules.open_percent,
            hand: hand.to_vec(),
            fire: if fire == 0 {
                FIRE_SHARE_OF_SWORDS
            } else {
                fire as f64 / 100.0
            },
            chain: of(Card::Chain),
            last_stand: of(Card::LastStand),
            last_stand_below: c.last_stand_below,
            damage_cap: c.damage_cap,
            piece: PIECE + of(Card::Breaker),
            charge: None,
            rest: 0,
            stunned: false,
            open: false,
            event: Event::None,
            count: Count::default(),
        };
        t.start_charge();
        t
    }

    pub fn fire_share(&self) -> f64 {
        self.fire
    }

    fn start_charge(&mut self) {
        self.charge = Some(Charge {
            left: self.charge_turns,
            guard: self.blow.guard,
            counter: self.blow.counter,
            guard_have: 0,
            counter_have: 0,
        });
    }

    /// % sát thương của người chơi (100 là như thường): thẻ cộng với nhau, có trần, rồi mới nhân phần lúc choáng.
    pub fn damage_percent(&self, hp: u32, max_hp: u32, extra_turn: bool) -> u32 {
        let mut add = 0;
        if extra_turn {
            add += self.chain;
        }
        if (hp as u64) * 100 < max_hp as u64 * self.last_stand_below as u64 {
            add += self.last_stand;
        }
        let cards = 100 + add.min(self.damage_cap);
        if self.open {
            cards * (100 + self.open_percent) / 100
        } else {
            cards
        }
    }

    /// Viên người chơi vừa phá, theo `piece::KINDS`.
    pub fn tally(&mut self, cleared: &[u32; 7]) {
        let Some(c) = &mut self.charge else { return };
        c.guard_have = (c.guard_have + cleared[c.guard.index()]).min(self.guard_need);
        c.counter_have =
            (c.counter_have + cleared[c.counter.index()] * self.piece).min(self.counter_need);
        if c.counter_have >= self.counter_need {
            self.charge = None;
            self.rest = self.rest_turns;
            self.stunned = true;
            self.open = true;
            self.event = Event::Countered;
            self.count.countered += 1;
        }
    }

    /// Lượt sắp chuyển từ người chơi sang quái.
    pub fn pass_turn(&mut self) -> Pass {
        if self.stunned {
            self.stunned = false;
            return Pass::Stunned;
        }
        self.open = false;
        self.count_down();
        Pass::Normal
    }

    /// Người chơi hết giờ: quái vẫn đi (client chờ nước của quái sau gói BattleSkip), nên lượt choáng để dành cho lần sau.
    pub fn skipped(&mut self) {
        if !self.stunned {
            self.open = false;
            self.count_down();
        }
    }

    fn count_down(&mut self) {
        if let Some(c) = &mut self.charge {
            c.left = c.left.saturating_sub(1);
            if let Some(s) = self.blow.swap.filter(|s| s.left == c.left) {
                (c.guard, c.counter) = (s.guard, s.counter);
            }
        } else {
            self.rest = self.rest.saturating_sub(1);
            if self.rest == 0 {
                self.start_charge();
            }
        }
    }

    /// Lượt quái: chiêu đã đủ thì ra đòn thay cho nước đi.
    pub fn strike(&mut self) -> Option<Strike> {
        let c = self.charge.filter(|c| c.left == 0)?;
        self.charge = None;
        self.rest = self.rest_turns;
        let missing = self.guard_need.saturating_sub(c.guard_have);
        let per_10k = (self.blow.percent * 100 * missing).div_ceil(self.guard_need.max(1));
        self.event = if missing == 0 {
            self.count.guarded += 1;
            Event::Guarded
        } else if c.guard_have > 0 {
            self.count.partial += 1;
            Event::Partial
        } else {
            self.count.hit += 1;
            Event::Hit
        };
        Some(Strike {
            skill: self.blow.skill,
            per_10k,
        })
    }

    pub fn take_event(&mut self) -> Event {
        std::mem::take(&mut self.event)
    }
}
