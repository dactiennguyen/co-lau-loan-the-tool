//! Tuyệt chiêu trong trận: sứ quân tụ chiêu, người chơi Đỡ hay Phản (docs/rules/trials.md).
//! `battle::Battle` gọi vào đây; trận thường không có trạng thái này.

use serde::{Deserialize, Serialize};

use super::config::{BlowDef, Card, Gem, TrialRules, Trick, CLAWS, HALF, STOLEN_MAX, WALLS};
use super::run::Held;
use crate::match3::{Outcome, FIRE_SHARE_OF_SWORDS, SIZE};

const TURNS: u8 = u8::MAX;
/// Nước dâng tới đây là hết, để bàn luôn còn chỗ ăn.
const WATER_MAX: usize = 5;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Charge {
    /// Số lượt của cả lần tụ này.
    pub total: u8,
    /// Số lượt người chơi còn lại, kể cả lượt đang đi.
    pub left: u8,
    pub guard: Gem,
    pub counter: Gem,
    pub guard_have: u32,
    pub counter_have: u32,
    /// Lượt này đã ăn viên Đỡ ([`Trick::Volley`]), viên Phản ([`Trick::Heal`]), hay đã phá trúng vuốt ([`Trick::Steal`]).
    pub fed: bool,
    /// % đòn đã mạnh thêm ([`Trick::Decree`]).
    pub grown: u32,
    /// Số hàng ngập, tính từ dưới lên ([`Trick::Tide`]).
    pub water: usize,
    /// Cột đầu của vùng mà viên phá trong đó tính cho Đỡ ([`Trick::Cannon`], [`Trick::Shift`]).
    pub aim: usize,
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
    /// Trúng tên giữa lúc sứ quân tụ chiêu.
    Arrow = 5,
    /// Sứ quân vừa nổi giận.
    Fury = 6,
    /// Để lỡ vuốt hổ: vừa bị cướp thêm sức đánh.
    Stolen = 7,
    /// Phá trúng vuốt hổ.
    Reclaimed = 8,
    /// Khiên của người chơi vỡ, thẻ Phản Kích đánh trả.
    Riposte = 9,
    /// Lượt vừa rồi không ăn viên Phản: sứ quân vừa hồi máu.
    Mended = 10,
    /// Vừa bị hút nội lực.
    Drained = 11,
}

/// Phải trả sau một lượt để sứ quân tụ chiêu, % của số tối đa: máu người chơi mất vì tên, máu sứ quân hồi, nội lực bị hút.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Toll {
    pub arrow: u32,
    pub mend: u32,
    pub drain: u32,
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

/// Đếm cả trận (lượt leo cộng dồn), để đo cân bằng.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Serialize, Deserialize)]
pub struct Count {
    pub guarded: u32,
    pub partial: u32,
    pub countered: u32,
    pub hit: u32,
}

impl Count {
    pub fn add(&mut self, o: Count) {
        self.guarded = self.guarded.saturating_add(o.guarded);
        self.partial = self.partial.saturating_add(o.partial);
        self.countered = self.countered.saturating_add(o.countered);
        self.hit = self.hit.saturating_add(o.hit);
    }
}

#[derive(Debug, Clone, PartialEq)]
pub struct Trial {
    /// Tầng đang đánh, từ 1.
    pub floor: u8,
    /// Các chiêu dùng lần lượt; `turn`: chiêu đang tụ (đang nghỉ thì là chiêu vừa dùng).
    blows: Vec<BlowDef>,
    turn: usize,
    /// Đã tụ mấy lần.
    charges: u32,
    charge_turns: u8,
    rest_turns: u8,
    /// Của chiêu đang tụ; `guard_base`, `counter_base` là số viên chung.
    pub guard_need: u32,
    pub counter_need: u32,
    guard_base: u32,
    counter_base: u32,
    pub open_percent: u32,
    pub hand: Vec<Held>,
    fire: f64,
    chain: u32,
    last_stand: u32,
    last_stand_below: u32,
    damage_cap: u32,
    /// Thanh Phản cần ít đi bấy nhiêu viên (thẻ Phá Trận).
    breaker: u32,
    /// Nộ thêm cho mỗi kiếm lửa nổ.
    pub blaze: u32,
    /// % nội lực kỹ năng được bớt.
    pub thrift: u32,
    seize: u32,
    /// Khiên của người chơi: đỡ thay máu. `blood`: % máu hồi dư thành khiên, tới `blood_cap`.
    pub shield: u32,
    blood: u32,
    blood_cap: u32,
    /// % máu tối đa sứ quân mất khi khiên vỡ.
    riposte: u32,
    pub charge: Option<Charge>,
    /// Số lượt nghỉ còn lại trước chiêu kế.
    pub rest: u8,
    /// Sứ quân sẽ mất lượt kế.
    pub stunned: bool,
    /// Người chơi đang gây thêm `open_percent`%.
    pub open: bool,
    pub event: Event,
    /// Gạch còn trên bàn, phần của thanh Phản đã phá được, và đã sập mấy bức thành ([`Trick::Wall`]).
    bricks: u64,
    broken: u32,
    fallen: usize,
    /// Vuốt hổ đã nhảy mấy lần ([`Trick::Steal`]).
    leaps: usize,
    /// % máu mà dưới đó sứ quân nổi giận, và đã nổi giận chưa.
    fury_below: u32,
    pub fury: bool,
    /// % sức đánh của người chơi đang bị sứ quân giữ ([`Trick::Steal`]).
    pub stolen: u32,
    /// Chờ `take_toll`.
    toll: Toll,
    /// Nội lực đã bị hút trong lần tụ này; Phản thì chuyển sang `refund`, đòn ra thì mất ([`Trick::Sap`]).
    drained: u32,
    /// Chờ `take_refund`.
    refund: u32,
    pub count: Count,
}

impl Trial {
    /// `gate`: thứ tự ải từ 0, phải có trong `rules`; `max_hp`: máu tối đa của người chơi.
    pub fn new(rules: &TrialRules, gate: usize, hand: &[Held], max_hp: u32) -> Trial {
        let def = &rules.gates[gate];
        let pace = rules.pace(def);
        let c = &rules.cards;
        let of = |card: Card| {
            hand.iter()
                .find(|h| h.card == card)
                .map_or(0, |h| c.value(card, h.level))
        };
        let part = |percent: u32| (max_hp as u64 * percent as u64 / 100) as u32;
        let fire = of(Card::FireAttack);
        let riposte = of(Card::Riposte);
        let mut t = Trial {
            floor: gate as u8 + 1,
            blows: std::iter::once(&def.blow)
                .chain(&def.more)
                .cloned()
                .collect(),
            turn: 0,
            charges: 0,
            charge_turns: pace.charge_turns,
            rest_turns: pace.rest_turns,
            guard_need: 0,
            counter_need: 0,
            guard_base: pace.guard_need as u32,
            counter_base: pace.counter_need as u32,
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
            breaker: of(Card::Breaker),
            blaze: of(Card::Blaze),
            thrift: of(Card::Thrift).min(100),
            seize: of(Card::Seize),
            shield: if riposte > 0 {
                part(c.riposte_shield)
            } else {
                0
            },
            blood: of(Card::BloodShield),
            blood_cap: part(c.blood_shield_cap),
            riposte,
            charge: None,
            rest: 0,
            stunned: false,
            open: false,
            event: Event::None,
            bricks: 0,
            broken: 0,
            fallen: 0,
            leaps: 0,
            fury_below: def.fury,
            fury: false,
            stolen: 0,
            toll: Toll::default(),
            drained: 0,
            refund: 0,
            count: Count::default(),
        };
        t.start_charge();
        t
    }

    /// Sứ quân vào trận với máu còn lại của trận trước: đã dưới mốc nổi giận thì lần tụ đầu nhanh luôn.
    pub fn meet(&mut self, hp: u32, max_hp: u32) {
        self.watch(hp, max_hp);
        if let Some(c) = self.charge.as_mut().filter(|_| self.fury) {
            c.total = c.total.saturating_sub(1).max(1);
            c.left = c.total;
        }
    }

    pub fn fire_share(&self) -> f64 {
        self.fire
    }

    pub fn blow(&self) -> &BlowDef {
        &self.blows[self.turn]
    }

    /// % của đòn đang tụ, kể cả phần mạnh thêm.
    pub fn percent(&self) -> u32 {
        let grown = self.charge.map_or(0, |c| c.grown);
        self.blow().percent.saturating_add(grown).min(100)
    }

    /// Còn bấy nhiêu lượt thì hai thanh đổi loại viên; 0: không đổi, hay đã đổi rồi.
    pub fn swap_left(&self) -> u8 {
        let swap = self.blow().swap.map_or(0, |s| s.left);
        let left = self.charge.map_or(0, |c| c.left);
        if left > swap {
            swap
        } else {
            0
        }
    }

    /// Số của `trick` ở chiêu đang dùng; 0 khi chiêu không có phần đó.
    fn trick(&self, trick: Trick) -> u32 {
        let b = self.blow();
        if b.trick == trick {
            b.trick_value
        } else {
            0
        }
    }

    /// Số cột của vùng tính cho Đỡ; 0: chiêu này đếm theo loại viên.
    fn width(&self) -> usize {
        match self.blow().trick {
            Trick::Shift => HALF,
            _ => self.trick(Trick::Cannon) as usize,
        }
    }

    fn start_charge(&mut self) {
        self.turn = self.charges as usize % self.blows.len();
        let b = self.blow();
        let (guard, counter) = (b.guard, b.counter);
        let fastest = self.trick(Trick::Hurry).min(TURNS as u32) as u8;
        let total = if fastest > 0 {
            let sooner = self.charges.min(TURNS as u32) as u8;
            let floor = fastest.min(self.charge_turns);
            self.charge_turns.saturating_sub(sooner).max(floor)
        } else {
            self.charge_turns
        };
        let total = if self.fury { total - 1 } else { total }.max(1);
        let aim = match self.blow().trick {
            Trick::Shift => self.charges as usize % 2 * HALF,
            Trick::Cannon => (self.charges as usize * 5 + 3) % (SIZE + 1 - self.width()),
            _ => 0,
        };
        let water = self.trick(Trick::Tide) as usize;
        self.charges += 1;
        let wall = self.blow().trick == Trick::Wall;
        self.guard_need = self.blow().guard_need(self.guard_base);
        let need = self.blow().counter_need(self.counter_base);
        // Phá Trận không bớt quá nửa số viên.
        self.counter_need = need.saturating_sub(self.breaker).max(need.div_ceil(2));
        if wall && self.bricks == 0 {
            self.bricks = WALLS[self.fallen % WALLS.len()];
            for _ in self.counter_need..need {
                self.bricks &= self.bricks - 1;
            }
        }
        self.charge = Some(Charge {
            total,
            left: total,
            guard,
            counter,
            guard_have: 0,
            counter_have: if wall { self.broken } else { 0 },
            fed: false,
            grown: 0,
            water,
            aim,
        });
    }

    /// Máu hồi quá mức đầy: thẻ Huyết Thuẫn biến thành khiên. Khiên đang nhiều hơn trần (Phản Kích) thì giữ nguyên.
    pub fn overheal(&mut self, over: u32) {
        let more = (over as u64 * self.blood as u64 / 100).min(u32::MAX as u64) as u32;
        let cap = self.blood_cap.max(self.shield);
        self.shield = self.shield.saturating_add(more).min(cap);
    }

    /// Khiên đỡ trước cho máu: phần sát thương còn lại, và % máu tối đa sứ quân mất nếu khiên vừa vỡ (Phản Kích, mỗi trận một lần).
    pub fn absorb(&mut self, damage: u32) -> (u32, u32) {
        let taken = damage.min(self.shield);
        self.shield -= taken;
        if taken == 0 || self.shield > 0 {
            return (damage - taken, 0);
        }
        let back = std::mem::take(&mut self.riposte);
        if back > 0 && self.event == Event::None {
            self.event = Event::Riposte;
        }
        (damage - taken, back)
    }

    /// % sát thương của người chơi (100 là như thường): thẻ cộng với nhau, có trần, rồi mới nhân phần lúc choáng.
    pub fn damage_percent(&self, hp: u32, max_hp: u32, extra_turn: bool, skill: bool) -> u32 {
        let mut add = 0;
        if extra_turn {
            add += self.chain;
        }
        if (hp as u64) * 100 < max_hp as u64 * self.last_stand_below as u64 {
            add += self.last_stand;
        }
        if skill && self.open {
            add += self.seize;
        }
        let cards = (100 + add.min(self.damage_cap)) * 100u32.saturating_sub(self.stolen) / 100;
        if self.open {
            cards * (100 + self.open_percent) / 100
        } else if self.charge.is_some() {
            let ward = self.trick(Trick::Ward) + self.trick(Trick::Wall);
            cards * 100u32.saturating_sub(ward) / 100
        } else {
            cards
        }
    }

    /// % sát thương đánh thường của sứ quân (100 là như thường).
    pub fn mob_percent(&self) -> u32 {
        let passed = self.charge.map_or(0, |c| c.total.saturating_sub(c.left));
        100 + self.trick(Trick::Rally) * passed as u32 + self.stolen
    }

    /// Ô bàn của vùng tính cho Đỡ, vùng ngập, gạch thành hay vuốt hổ, bit thấp là ô đầu; 0: không có.
    pub fn zone(&self) -> u64 {
        let Some(c) = &self.charge else { return 0 };
        if self.blow().trick == Trick::Wall {
            return self.bricks;
        }
        if self.blow().trick == Trick::Steal {
            let (row, col) = CLAWS[self.leaps % CLAWS.len()];
            let claw = 0b11 << (row * SIZE + col);
            // Hết lượt thì chỉ còn chờ đòn ra.
            return if c.fed || c.left == 0 {
                0
            } else {
                claw | claw << SIZE
            };
        }
        let width = self.width();
        (0..SIZE * SIZE)
            .filter(|i| (c.aim..c.aim + width).contains(&(i % SIZE)) || i / SIZE >= SIZE - c.water)
            .fold(0, |z, i| z | 1 << i)
    }

    /// Phần của `o` có tính cho người chơi: bỏ viên phá dưới nước.
    pub fn seen(&self, o: &Outcome) -> Outcome {
        let mut o = o.clone();
        let water = self.charge.map_or(0, |c| c.water);
        o.fires[SIZE - water..].fill(0);
        for row in &mut o.rows[SIZE - water..] {
            for (sum, n) in o.cleared.iter_mut().zip(std::mem::take(row)) {
                *sum -= n;
            }
        }
        o
    }

    /// Hai thanh Đỡ, Phản thêm (hay bớt) bao nhiêu viên từ `o` (đã qua `seen`).
    pub fn fills(&self, o: &Outcome) -> (i32, i32) {
        let Some(c) = &self.charge else { return (0, 0) };
        let zone = |width: usize| o.cols[c.aim..c.aim + width].iter().sum();
        let guard: u32 = match self.width() {
            0 => o.cleared[c.guard.index()],
            width => zone(width),
        };
        let counter = match self.blow().trick {
            Trick::Wall => (o.cells & self.bricks).count_ones() as i32,
            Trick::Shift => {
                let other = o.cols.iter().sum::<u32>() - guard;
                let more = guard as i32 - other as i32;
                return (more, -more);
            }
            _ => o.cleared[c.counter.index()] as i32,
        };
        (guard as i32, counter)
    }

    /// Nước người chơi vừa đi (đã qua `seen`). Trả % máu tối đa sứ quân mất vì chính chiêu của mình.
    pub fn tally(&mut self, o: &Outcome) -> u32 {
        let backfire = self.trick(Trick::Backfire);
        let decree = self.trick(Trick::Decree);
        let (guard, counter) = self.fills(o);
        let steal = self.trick(Trick::Steal);
        let clawed = steal > 0 && o.cells & self.zone() != 0;
        if clawed {
            self.stolen = self.stolen.saturating_sub(steal);
            self.event = Event::Reclaimed;
        }
        let wall = self.blow().trick == Trick::Wall;
        let fed = match self.blow().trick {
            Trick::Steal => clawed,
            Trick::Heal => counter > 0,
            _ => guard > 0,
        };
        let Some(c) = &mut self.charge else { return 0 };
        c.grown = c
            .grown
            .saturating_add(o.cleared[Gem::Sword.index()] * decree);
        c.fed |= fed;
        c.guard_have = c
            .guard_have
            .saturating_add_signed(guard)
            .min(self.guard_need);
        c.counter_have = c
            .counter_have
            .saturating_add_signed(counter)
            .min(self.counter_need);
        if wall {
            self.bricks &= !o.cells;
            self.broken = c.counter_have;
        }
        if c.counter_have >= self.counter_need {
            self.charge = None;
            self.rest = self.rest_turns;
            self.stunned = true;
            self.open = true;
            self.refund = std::mem::take(&mut self.drained);
            if wall {
                (self.bricks, self.broken) = (0, 0);
                self.fallen += 1;
            }
            self.event = Event::Countered;
            self.count.countered += 1;
            return backfire;
        }
        0
    }

    /// Máu sứ quân lúc này: xuống dưới mốc thì nổi giận, tới hết trận. Đang có chuyện khác phải báo thì để lượt sau.
    pub fn watch(&mut self, hp: u32, max_hp: u32) {
        let quiet = self.event == Event::None;
        if quiet && !self.fury && (hp as u64) * 100 < max_hp as u64 * self.fury_below as u64 {
            self.fury = true;
            self.event = Event::Fury;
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
        let (swap, ebb) = (self.blow().swap, self.trick(Trick::Ebb));
        let (arrow, mend) = (self.trick(Trick::Volley), self.trick(Trick::Heal));
        let drain = self.trick(Trick::Sap);
        let tide = self.trick(Trick::Tide) as usize;
        let shift = self.blow().trick == Trick::Shift;
        let steal = self.trick(Trick::Steal);
        if let Some(c) = &mut self.charge {
            if arrow > 0 && !c.fed && c.guard_have < self.guard_need {
                self.toll.arrow = arrow;
                if self.event == Event::None {
                    self.event = Event::Arrow;
                }
            }
            if !c.fed {
                self.toll.mend = mend;
            }
            self.toll.drain = drain;
            if steal > 0 {
                if !c.fed && self.stolen < STOLEN_MAX {
                    self.stolen = (self.stolen + steal).min(STOLEN_MAX);
                    if self.event == Event::None {
                        self.event = Event::Stolen;
                    }
                }
                self.leaps += 1;
            }
            c.fed = false;
            c.left = c.left.saturating_sub(1);
            // Lượt cuối không tụt nữa: đòn ra ngay sau đó.
            if c.left > 0 {
                c.guard_have = c.guard_have.saturating_sub(ebb);
                c.counter_have = c.counter_have.saturating_sub(ebb);
            }
            if c.left > 0 {
                c.water = (c.water + tide).min(WATER_MAX);
                if shift {
                    c.aim = HALF - c.aim;
                }
            }
            if let Some(s) = swap.filter(|s| s.left == c.left) {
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
        self.drained = 0;
        self.rest = self.rest_turns;
        let percent = self.blow().percent.saturating_add(c.grown).min(100);
        let missing = self.guard_need.saturating_sub(c.guard_have);
        let crushed = missing > 0 && self.blow().trick == Trick::Crush;
        let strike = Strike {
            skill: self.blow().skill,
            per_10k: if crushed {
                percent * 100
            } else {
                (percent * 100 * missing).div_ceil(self.guard_need.max(1))
            },
        };
        self.event = if missing == 0 {
            self.count.guarded += 1;
            Event::Guarded
        } else if c.guard_have > 0 && !crushed {
            self.count.partial += 1;
            Event::Partial
        } else {
            self.count.hit += 1;
            Event::Hit
        };
        Some(strike)
    }

    pub fn take_toll(&mut self) -> Toll {
        std::mem::take(&mut self.toll)
    }

    /// Lượt vừa rồi sứ quân hồi `mended` máu, hút `drained` nội lực; bằng 0 (đang đầy máu, đã cạn nội lực) thì không có gì để báo.
    pub fn paid(&mut self, mended: u32, drained: u32) {
        self.drained += drained;
        if self.event == Event::None {
            self.event = match (mended, drained) {
                (0, 0) => Event::None,
                (0, _) => Event::Drained,
                _ => Event::Mended,
            };
        }
    }

    /// Nội lực bị hút được trả lại khi vừa Phản.
    pub fn take_refund(&mut self) -> u32 {
        std::mem::take(&mut self.refund)
    }

    pub fn take_event(&mut self) -> Event {
        std::mem::take(&mut self.event)
    }
}
