//! Lượt leo: ải kế, máu còn lại, thẻ đang mang, ba thẻ chờ chọn, Nghỉ quân hay Liều.

use serde::{Deserialize, Serialize};

use super::config::{Card, TrialRules};
use super::messages::TrialError;
use super::Count;
use crate::action::GameError;
use crate::common::Date;
use crate::items::RewardItem;
use crate::rng::Rng;

/// Số thẻ đưa ra mỗi lần chọn.
pub const OFFER: usize = 3;
pub const LEVEL_MAX: u8 = 3;
/// Thắng ải đã Liều thì thẻ đưa ra ít nhất bậc này.
const RISKY_LEVEL: u8 = 2;
/// Máu của lượt leo tính theo phần nghìn: đổi đồ giữa chừng không được lợi máu.
pub const FULL: u32 = 1000;

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub struct Held {
    pub card: Card,
    pub level: u8,
}

/// Lần quay sau ải vừa qua.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub struct Spin {
    pub card: Card,
    /// Bậc của thẻ sau khi quay.
    pub level: u8,
    pub hit: bool,
}

/// Số là mã trong gói.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "snake_case")]
pub enum Phase {
    /// Chờ vào ải kế (đang đánh cũng ở bước này).
    Ready = 1,
    Cards = 2,
    Camp = 3,
    Lost = 4,
    Won = 5,
    /// Vừa thua, còn được trả Kim đánh tiếp.
    Fallen = 6,
}

/// Vì sao hết lượt (Nhật ký nhân vật, thống kê).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, strum::EnumIter)]
#[serde(rename_all = "snake_case")]
pub enum End {
    Won,
    Lost,
    /// Người chơi dừng leo để nhận quà.
    Quit,
    /// Sang ngày mới.
    Day,
    /// Rớt mạng giữa trận quá số lần đánh lại.
    Dropped,
}

impl End {
    pub fn code(self) -> &'static str {
        match self {
            End::Won => "won",
            End::Lost => "lost",
            End::Quit => "quit",
            End::Day => "day",
            End::Dropped => "dropped",
        }
    }
}

mod date_text {
    use super::Date;
    use serde::{de::Error, Deserialize, Deserializer, Serializer};

    pub fn serialize<S: Serializer>(d: &Date, s: S) -> Result<S::Ok, S::Error> {
        s.collect_str(&format_args!("{:04}-{:02}-{:02}", d.year, d.month, d.day))
    }

    pub fn deserialize<'de, D: Deserializer<'de>>(d: D) -> Result<Date, D::Error> {
        let s = String::deserialize(d)?;
        Date::parse(&s).ok_or_else(|| D::Error::custom("sai ngày"))
    }
}

/// Món đã bốc được ở ải `gate` (từ 1).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub struct Got {
    pub gate: u8,
    pub item: RewardItem,
}

/// Lưu nguyên thành JSON (`character_welfare.trial`): thêm trường thì đặt `#[serde(default)]`.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct Run {
    /// Ngày xuất trận (giờ Việt Nam).
    #[serde(with = "date_text")]
    pub day: Date,
    /// Lúc xuất trận, ms Unix; cũng là mã của lượt.
    pub started: u64,
    /// Cấp lúc xuất trận, giữ tới hết lượt.
    pub level: u16,
    /// Phần nghìn ([`FULL`]).
    pub hp: u32,
    pub cleared: usize,
    pub hand: Vec<Held>,
    /// `level` là bậc nhận được nếu chọn.
    pub offer: Vec<Held>,
    /// Kết quả quay, để cửa sổ diễn lại; bỏ khi đã làm việc kế.
    #[serde(default)]
    pub spin: Option<Spin>,
    pub phase: Phase,
    /// Ải kế đang chịu phần thêm của Liều.
    pub risky: bool,
    /// Cánh đã hồi sinh trong lượt leo này.
    pub revived: bool,
    /// Đang trong trận của ải kế. Đọc lại mà còn bật thì trận đã mất: có `cut` là người chơi rời trận, không thì do server.
    pub fighting: bool,
    /// Người chơi rời trận đang đánh (rớt mạng, tắt app).
    #[serde(default)]
    pub cut: Option<Cut>,
    /// Trận của ải kế vừa mất vì rớt mạng, chưa đánh lại: dừng lúc này là thua, không thì sắp thua cứ tắt mạng rồi dừng.
    #[serde(default)]
    pub broken_off: bool,
    /// Số ải đã đánh lại vì rớt mạng giữa trận.
    pub replays: u8,
    /// Quà của các ải đã qua, nhận khi hết lượt (`day::claim`).
    #[serde(default)]
    pub gifts: Vec<Got>,
    /// Máu còn lại của sứ quân ải kế sau trận thua; `None`: đầy.
    #[serde(default)]
    pub mob_hp: Option<u32>,
    /// Số lần đã trả Kim đánh tiếp ở ải kế.
    #[serde(default)]
    pub continues: u8,
    /// Kim đã trả trong cả lượt leo.
    #[serde(default)]
    pub kim: u64,
    pub count: Count,
    pub end: Option<End>,
    /// Đã nhận quà.
    #[serde(default)]
    pub claimed: bool,
}

/// Trận lúc người chơi rời đi.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub struct Cut {
    pub mob_hp: u32,
    pub revived: bool,
}

impl Run {
    pub fn new(level: u16, day: Date, started: u64) -> Run {
        Run {
            day,
            started,
            level,
            hp: FULL,
            cleared: 0,
            hand: Vec::new(),
            offer: Vec::new(),
            spin: None,
            phase: Phase::Ready,
            risky: false,
            revived: false,
            fighting: false,
            cut: None,
            broken_off: false,
            replays: 0,
            gifts: Vec::new(),
            mob_hp: None,
            continues: 0,
            kim: 0,
            count: Count::default(),
            end: None,
            claimed: false,
        }
    }

    /// Đã qua hết các ải.
    pub fn at_top(&self, rules: &TrialRules) -> bool {
        self.cleared >= rules.gates.len()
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
        (self.mob_hp, self.continues, self.broken_off) = (None, 0, false);
        self.draw_gift(rules, rng);
        let risky = std::mem::take(&mut self.risky);
        if self.at_top(rules) {
            self.finish(End::Won);
            return;
        }
        self.spin = self.roll(rules, rng);
        if risky || rules.gives_cards(self.cleared) {
            self.offer = self.draw(risky, rng);
            self.phase = Phase::Cards;
        } else {
            self.phase = self.after_cards(rules);
        }
    }

    /// Quay một thẻ đang mang, chưa tới bậc cao nhất: trúng thì lên một bậc.
    fn roll(&mut self, rules: &TrialRules, rng: &mut Rng) -> Option<Spin> {
        let low: Vec<usize> = (0..self.hand.len())
            .filter(|&i| self.hand[i].level < LEVEL_MAX)
            .collect();
        if low.is_empty() || rules.spin_percent == 0 {
            return None;
        }
        let h = &mut self.hand[low[rng.below(low.len())]];
        let hit = rng.below(100) < rules.spin_percent as usize;
        h.level += hit as u8;
        Some(Spin {
            card: h.card,
            level: h.level,
            hit,
        })
    }

    /// Bước sau khi xong phần thẻ của ải vừa qua.
    fn after_cards(&self, rules: &TrialRules) -> Phase {
        if rules.camps.contains(&(self.cleared as u8)) {
            Phase::Camp
        } else {
            Phase::Ready
        }
    }

    /// Bốc quà của ải vừa qua.
    fn draw_gift(&mut self, rules: &TrialRules, rng: &mut Rng) {
        let gate = self.cleared as u8;
        let row = rules.gifts_for(self.level).iter().find(|r| r.gate == gate);
        if let Some(item) = row.and_then(|r| r.draw().roll_item(rng)) {
            self.gifts.push(Got { gate, item });
        }
    }

    /// Số lần còn được trả Kim đánh tiếp ở ải kế.
    pub fn continues_left(&self, rules: &TrialRules) -> u8 {
        rules
            .gates
            .get(self.gate())
            .map_or(0, |g| g.continues.saturating_sub(self.continues))
    }

    /// Thua ải kế: còn lần đánh tiếp thì chờ người chơi trả Kim, không thì hết lượt vì `end`.
    pub fn fall(&mut self, rules: &TrialRules, end: End) {
        (self.fighting, self.broken_off) = (false, false);
        self.hp = 0;
        if self.continues_left(rules) > 0 {
            self.phase = Phase::Fallen;
        } else {
            self.finish(end);
        }
    }

    /// Đánh tiếp sau khi thua: người chơi đầy máu, sứ quân giữ máu còn lại. Trả số Kim phải trả.
    /// `agreed`: giá người chơi đã đồng ý.
    pub fn resume(&mut self, rules: &TrialRules, agreed: u32) -> Result<u64, GameError> {
        self.at(Phase::Fallen)?;
        let gate = rules.gates.get(self.gate()).ok_or(TrialError::WrongStep)?;
        if self.continues_left(rules) == 0 {
            return Err(TrialError::NoContinues.into());
        }
        if gate.continue_kim != agreed {
            return Err(TrialError::PriceChanged.into());
        }
        let price = gate.continue_kim as u64;
        self.continues += 1;
        self.kim += price;
        self.hp = FULL;
        self.phase = Phase::Ready;
        Ok(price)
    }

    /// Hết lượt. Thua thì mất quà của ải vừa qua, trừ quà ải 1.
    pub fn finish(&mut self, end: End) {
        self.end = Some(end);
        if matches!(end, End::Lost | End::Dropped) && self.cleared > 1 {
            let top = self.cleared as u8;
            self.gifts.retain(|g| g.gate != top);
        }
        self.fighting = false;
        self.offer.clear();
        self.spin = None;
        self.phase = if end == End::Won {
            Phase::Won
        } else {
            self.hp = 0;
            Phase::Lost
        };
    }

    /// Trận đang đánh bị mất. Do server (tắt giữa trận) thì coi như chưa vào ải. Người chơi rời trận thì đánh lại ải đó với máu
    /// lúc vào ải, quá số lần của `rules` thì tính là thua như mọi trận thua: sứ quân giữ máu còn lại.
    pub fn dropped(&mut self, rules: &TrialRules) {
        let Some(cut) = self.cut.take() else {
            self.fighting = false;
            return;
        };
        self.revived |= cut.revived;
        if self.replays < rules.replays {
            self.replays += 1;
            (self.fighting, self.broken_off) = (false, true);
        } else {
            self.mob_hp = Some(cut.mob_hp.max(1));
            self.fall(rules, End::Dropped);
        }
    }

    /// Thẻ khác nhau, trừ thẻ đã bậc cao nhất; thẻ đang mang thì ra ở bậc kế.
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
            let least = if risky { RISKY_LEVEL } else { 1 };
            out.push(Held {
                card,
                level: (level(card) + 1).max(least),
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
        self.spin = None;
        self.phase = self.after_cards(rules);
        Ok(())
    }

    pub fn camp(&mut self, rules: &TrialRules, risk: bool) -> Result<(), GameError> {
        self.at(Phase::Camp)?;
        if risk {
            self.risky = true;
        } else {
            self.heal(rules.camp_heal);
        }
        self.spin = None;
        self.phase = Phase::Ready;
        Ok(())
    }
}
