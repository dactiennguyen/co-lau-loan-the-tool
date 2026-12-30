//! `[trials]` của `data/world.toml`: ải, sứ quân, tuyệt chiêu, thẻ Quân Lệnh (docs/remake/thap-nhi-ai-plan.md).

use serde::{Deserialize, Serialize};
use strum::{EnumIter, IntoEnumIterator};

use crate::data::{Catalog, MobDef};
use crate::match3::piece;

/// Số ải nhiều nhất (gói TrialInfo ghi số ải bằng `u8`; chế độ có 12 sứ quân).
pub const GATES_MAX: usize = 12;
const PERCENT_MAX: u32 = 1000;
/// % mà gói TrialInfo ghi bằng `u8`.
const SHORT_PERCENT_MAX: u32 = 200;
/// Số mũ theo cấp lớn nhất.
const POW_MAX: f64 = 3.0;
const TURNS_MAX: u8 = 20;
const NEED_MAX: u8 = 60;

/// Loại viên của một thanh Đỡ hay Phản.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Serialize, Deserialize, EnumIter)]
#[serde(rename_all = "snake_case")]
pub enum Gem {
    Sword,
    Heart,
    #[default]
    YinYang,
    Peach,
    Drop,
    Star,
    Gold,
}

impl Gem {
    /// Thứ tự trong `match3::piece::KINDS`: chỉ số của `Outcome::cleared`, cũng là số gửi xuống client.
    pub fn index(self) -> usize {
        self as usize
    }

    pub fn piece(self) -> i16 {
        piece::KINDS[self.index()]
    }
}

/// Thẻ Quân Lệnh; số là mã trong gói.
#[derive(
    Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Hash, Serialize, Deserialize, EnumIter,
)]
pub enum Card {
    /// Kiếm mới rơi có nhiều kiếm lửa hơn (bàn chung, quái cũng ăn được).
    FireAttack = 1,
    /// Nước được thêm lượt gây thêm % sát thương.
    Chain = 2,
    /// Qua ải hồi % máu tối đa.
    Nourish = 3,
    /// Máu thấp thì gây thêm % sát thương.
    LastStand = 4,
    /// Vào trận có sẵn nội lực.
    Vigor = 5,
    /// Viên đúng loại tính nhiều hơn ở thanh Phản.
    Breaker = 6,
}

impl Card {
    pub fn id(self) -> u8 {
        self as u8
    }

    pub fn all() -> impl Iterator<Item = Card> {
        Card::iter()
    }
}

/// Số của từng thẻ ở bậc 1; bậc 2 nhân `level2_percent`.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct CardRules {
    /// % kiếm mới là kiếm lửa.
    pub fire_attack: u32,
    pub chain: u32,
    pub nourish: u32,
    pub last_stand: u32,
    /// Tử Chiến có tác dụng khi máu dưới % này.
    pub last_stand_below: u32,
    pub vigor: u32,
    /// % thêm cho mỗi viên của thanh Phản.
    pub breaker: u32,
    pub level2_percent: u32,
    /// Trần tổng % sát thương thêm của các thẻ (cộng với nhau).
    pub damage_cap: u32,
}

impl Default for CardRules {
    fn default() -> Self {
        CardRules {
            fire_attack: 25,
            chain: 20,
            nourish: 25,
            last_stand: 50,
            last_stand_below: 30,
            vigor: 50,
            breaker: 50,
            level2_percent: 150,
            damage_cap: 100,
        }
    }
}

impl CardRules {
    /// Số của `card` ở bậc `level` (1, 2).
    pub fn value(&self, card: Card, level: u8) -> u32 {
        let v = match card {
            Card::FireAttack => self.fire_attack,
            Card::Chain => self.chain,
            Card::Nourish => self.nourish,
            Card::LastStand => self.last_stand,
            Card::Vigor => self.vigor,
            Card::Breaker => self.breaker,
        };
        if level >= 2 {
            v.saturating_mul(self.level2_percent).div_ceil(100)
        } else {
            v
        }
    }
}

/// Sứ quân đổi loại viên của hai thanh giữa chừng (Lữ Đường).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Swap {
    /// Đổi khi còn bấy nhiêu lượt.
    pub left: u8,
    pub guard: Gem,
    pub counter: Gem,
}

/// Tuyệt chiêu của một sứ quân.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct BlowDef {
    pub name: String,
    /// Mã kỹ năng client dùng để diễn (không theo luật của kỹ năng đó).
    pub skill: u32,
    /// % máu tối đa của người chơi khi không Đỡ được viên nào.
    pub percent: u32,
    pub guard: Gem,
    pub counter: Gem,
    #[serde(default)]
    pub swap: Option<Swap>,
}

/// Một ải: chỉ số khai ở cấp `base_level`.
#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct GateDef {
    pub name: String,
    pub sprite: u32,
    #[serde(default)]
    pub element: u8,
    pub hp: u32,
    pub attack: u32,
    pub defense: u32,
    pub accuracy: i32,
    pub evasion: i32,
    #[serde(default)]
    pub crit: u32,
    /// Vào trận đã đầy nộ.
    #[serde(default)]
    pub enraged: bool,
    /// Mỗi viên đào cho sứ quân bao nhiêu nộ (không khai: như quái thường).
    #[serde(default)]
    pub peach: Option<f64>,
    pub blow: BlowDef,
}

/// `[trials]`. `enabled = false`: dòng NPC báo "chưa mở", server không nhận gói nào của chế độ.
#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct TrialRules {
    pub enabled: bool,
    pub npc: u32,
    pub label: String,
    pub min_level: u16,
    pub base_level: u16,
    pub hp_pow: f64,
    pub attack_pow: f64,
    pub defense_pow: f64,
    /// Số lượt sứ quân tụ chiêu và số lượt nghỉ giữa hai chiêu.
    pub charge_turns: u8,
    pub rest_turns: u8,
    pub guard_need: u8,
    pub counter_need: u8,
    /// % sát thương thêm lúc sứ quân choáng.
    pub open_percent: u32,
    /// Số thẻ mang tối đa.
    pub hand_max: u8,
    /// Sau các ải này (đếm từ 1) thì chọn Nghỉ quân hay Liều.
    pub camps: Vec<u8>,
    pub camp_heal: u32,
    /// Liều: máu và tấn công của ải kế thêm %.
    pub risk_percent: u32,
    pub cards: CardRules,
    pub gates: Vec<GateDef>,
}

impl Default for TrialRules {
    fn default() -> Self {
        TrialRules {
            enabled: false,
            npc: 0,
            label: "Thập Nhị Ải".into(),
            min_level: 30,
            base_level: 124,
            hp_pow: 1.0398,
            attack_pow: 1.3964,
            defense_pow: 0.5256,
            charge_turns: 4,
            rest_turns: 2,
            guard_need: 7,
            counter_need: 6,
            open_percent: 100,
            hand_max: 3,
            camps: vec![3],
            camp_heal: 30,
            risk_percent: 25,
            cards: CardRules::default(),
            gates: Vec::new(),
        }
    }
}

impl TrialRules {
    pub fn on(&self) -> bool {
        self.enabled && !self.gates.is_empty()
    }

    /// Sứ quân của ải `gate` (đếm từ 0) ở cấp `level`; `risky`: đã chọn Liều trước ải này.
    pub fn mob(&self, gate: usize, level: u16, risky: bool) -> Option<MobDef> {
        let g = self.gates.get(gate)?;
        let k = level.max(1) as f64 / self.base_level.max(1) as f64;
        let more = if risky {
            1.0 + self.risk_percent as f64 / 100.0
        } else {
            1.0
        };
        let scale =
            |v: u32, p: f64, m: f64| (v as f64 * k.powf(p) * m).round().min(u32::MAX as f64) as u32;
        // Chính xác, né của quái thường tăng gần như thẳng theo cấp.
        let line = |v: i32| (v as f64 * k).round() as i32;
        Some(MobDef {
            name: g.name.clone(),
            level: level.max(1),
            element: g.element,
            sprite: g.sprite,
            hp: scale(g.hp, self.hp_pow, more).max(1),
            attack: scale(g.attack, self.attack_pow, more).max(1),
            defense: scale(g.defense, self.defense_pow, 1.0),
            accuracy: line(g.accuracy),
            evasion: line(g.evasion),
            crit: g.crit,
            peach: g.peach.unwrap_or_else(crate::data::mob_peach),
            // Chọn nước theo boss.
            boss: true,
            // Chỉ có tuyệt chiêu: người chơi còn đọc được bàn.
            skills: Some(Vec::new()),
            id: 0,
            heart: crate::data::mob_heart(),
            yin: crate::data::mob_yin(),
            exp: Some(0),
            xu: 0,
            ai: None,
            drops: Vec::new(),
            drop_one: false,
            drop_none: 0.0,
        })
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.trials;
    if !r.enabled {
        return;
    }
    let mut bad = |s: String| out.push(format!("trials: {s}"));
    if cat.npc(r.npc).is_none() {
        bad(format!("không có NPC {}", r.npc));
    }
    if r.gates.is_empty() || r.gates.len() > GATES_MAX {
        bad(format!("cần 1–{GATES_MAX} ải"));
    }
    if r.base_level == 0 {
        bad("base_level cần từ 1".into());
    }
    for (what, v) in [
        ("charge_turns", r.charge_turns),
        ("rest_turns", r.rest_turns),
    ] {
        if v == 0 || v > TURNS_MAX {
            bad(format!("{what} cần 1–{TURNS_MAX}"));
        }
    }
    for (what, v) in [
        ("guard_need", r.guard_need),
        ("counter_need", r.counter_need),
    ] {
        if v == 0 || v > NEED_MAX {
            bad(format!("{what} cần 1–{NEED_MAX}"));
        }
    }
    for (what, v) in [
        ("hp_pow", r.hp_pow),
        ("attack_pow", r.attack_pow),
        ("defense_pow", r.defense_pow),
    ] {
        if !(0.0..=POW_MAX).contains(&v) {
            bad(format!("{what} cần 0–{POW_MAX}"));
        }
    }
    let c = &r.cards;
    for (what, v, max) in [
        ("open_percent", r.open_percent, SHORT_PERCENT_MAX),
        ("risk_percent", r.risk_percent, SHORT_PERCENT_MAX),
        ("camp_heal", r.camp_heal, 100),
        ("cards.fire_attack", c.fire_attack, 100),
        ("cards.last_stand_below", c.last_stand_below, 100),
        ("cards.chain", c.chain, PERCENT_MAX),
        ("cards.nourish", c.nourish, PERCENT_MAX),
        ("cards.last_stand", c.last_stand, PERCENT_MAX),
        ("cards.vigor", c.vigor, PERCENT_MAX),
        ("cards.breaker", c.breaker, PERCENT_MAX),
        ("cards.level2_percent", c.level2_percent, PERCENT_MAX),
        ("cards.damage_cap", c.damage_cap, PERCENT_MAX),
    ] {
        if v > max {
            bad(format!("{what} tối đa {max}"));
        }
    }
    if c.value(Card::FireAttack, 2) > 100 {
        bad("cards.fire_attack ở bậc 2 quá 100%".into());
    }
    // Luôn còn đủ thẻ chưa lên bậc 2 để đưa ra.
    let most = Card::all().count() - super::OFFER;
    if r.hand_max == 0 || r.hand_max as usize > most {
        bad(format!("hand_max cần 1–{most}"));
    }
    // Qua ải cuối là xong, không còn ải kế để Nghỉ quân hay Liều.
    if r.camps
        .iter()
        .any(|&c| c == 0 || c as usize >= r.gates.len())
    {
        bad(format!("camps cần 1–{}", r.gates.len().saturating_sub(1)));
    }
    for (i, g) in r.gates.iter().enumerate() {
        let at = i + 1;
        if g.name.trim().is_empty() || g.blow.name.trim().is_empty() {
            bad(format!("ải {at}: name, blow.name không được trống"));
        }
        if g.blow
            .swap
            .is_some_and(|s| s.left == 0 || s.left >= r.charge_turns)
        {
            bad(format!("ải {at}: blow.swap.left cần nhỏ hơn charge_turns"));
        }
        if g.hp == 0 || g.attack == 0 {
            bad(format!("ải {at}: hp, attack cần từ 1"));
        }
        if g.blow.percent == 0 || g.blow.percent > 100 {
            bad(format!("ải {at}: blow.percent cần 1–100"));
        }
        if cat.skill(g.blow.skill).is_none() {
            bad(format!("ải {at}: không có kỹ năng {}", g.blow.skill));
        }
        if g.blow.guard == g.blow.counter || g.blow.swap.is_some_and(|s| s.guard == s.counter) {
            bad(format!("ải {at}: Đỡ và Phản phải khác loại viên"));
        }
    }
}
