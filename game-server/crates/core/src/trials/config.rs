//! `[trials]` của `data/world.toml`: ải, sứ quân, tuyệt chiêu, thẻ Quân Lệnh (docs/rules/trials.md).

use serde::{Deserialize, Serialize};
use strum::{EnumIter, IntoEnumIterator};

use crate::boss::{draw_problems, PrizeDraw, PrizePick};
use crate::data::{element_ok, long, Catalog, MenuRow, MobDef, NAME_MAX};
use crate::match3::{piece, SIZE};
use crate::smith::PLUS_MAX;
use crate::wallet::Currency;

use super::run::LEVEL_MAX;

/// Số ải nhiều nhất (gói TrialInfo ghi số ải bằng `u8`; chế độ có 12 sứ quân).
pub const GATES_MAX: usize = 12;
const PERCENT_MAX: u32 = 1000;
/// % mà gói TrialInfo ghi bằng `u8`.
const SHORT_PERCENT_MAX: u32 = 200;
const TURNS_MAX: u8 = 20;
const NEED_MAX: u8 = 60;
const REPLAYS_MAX: u8 = 10;
/// Cửa sổ xếp vừa một hàng ba lá.
const HAND_MAX: u8 = 3;
/// Bàn mới có chừng 9 viên kiếm để thành kiếm lửa.
const FIRE_BOARD_MAX: u32 = 9;
/// Phản Kích lấy nhiều nhất bấy nhiêu % máu sứ quân, tính ở bậc cao nhất.
const RIPOSTE_MAX: u32 = 50;
/// Phá Trận ở bậc I bớt nhiều nhất bấy nhiêu viên.
const BREAKER_MAX: u32 = 5;
/// Số chiêu thêm nhiều nhất của một sứ quân.
const MORE_MAX: usize = 3;
/// Bề ngang của nửa bàn để Đỡ ([`Trick::Shift`]).
pub(super) const HALF: usize = SIZE / 2;
/// Vuốt hổ trùm 2 × 2 ô ([`Trick::Steal`]): ô trên trái của từng chỗ, dùng lần lượt. Chỉ ở giữa bàn, nơi khoảng 8 phần 10 số bàn có
/// nước phá trúng; sát mép thì chỉ còn 5–7 phần.
pub(super) const CLAWS: [(usize, usize); 7] =
    [(3, 1), (2, 4), (4, 2), (3, 5), (2, 2), (4, 4), (1, 3)];
/// Hai thanh cần ít đi bấy nhiêu viên khi bàn bị ngập ([`Trick::Tide`]).
const TIDE_EASE: u32 = 2;
/// Số viên gạch của mọi kiểu trong [`WALLS`].
pub(super) const WALL_BRICKS: u32 = 4;
/// Ô có gạch của từng bức thành ([`Trick::Wall`]), dùng lần lượt; bit thấp là ô đầu của hàng trên cùng.
pub(super) const WALLS: [u64; 4] = [
    // Bậc thang.
    0x0000_000c_3000_0000,
    // Tường ngang.
    0x0000_003c_0000_0000,
    // Cổng thành.
    0x0000_0024_1800_0000,
    // Hai tháp canh: hai bên xa nhau nên lâu vỡ nhất.
    0x0000_0042_4200_0000,
];
/// % sức đánh bị cướp nhiều nhất ([`Trick::Steal`]).
pub(super) const STOLEN_MAX: u32 = 60;
const CONTINUES_MAX: u8 = 100;
const CONTINUE_KIM_MAX: u32 = 1_000_000;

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
    /// Thanh Phản cần ít viên hơn.
    Breaker = 6,
    /// Mỗi kiếm lửa người chơi làm nổ cho thêm nộ.
    Blaze = 7,
    /// Vào trận bàn có sẵn kiếm lửa.
    FireBoard = 8,
    /// Máu hồi quá mức đầy thành khiên.
    BloodShield = 9,
    /// Vào trận có sẵn khiên; khiên vỡ thì sứ quân mất % máu tối đa.
    Riposte = 10,
    /// Kỹ năng tốn ít nội lực hơn.
    Thrift = 11,
    /// Kỹ năng đánh lúc sứ quân choáng gây thêm % sát thương.
    Seize = 12,
}

impl Card {
    pub fn id(self) -> u8 {
        self as u8
    }

    pub fn all() -> impl Iterator<Item = Card> {
        Card::iter()
    }
}

/// Số của từng thẻ ở bậc 1; bậc 2, 3 nhân `level2_percent`, `level3_percent` (riêng Phá Trận nhân thẳng số bậc).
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
    /// Thanh Phản cần ít đi bấy nhiêu viên, không quá nửa số viên.
    pub breaker: u32,
    /// Nộ thêm cho mỗi kiếm lửa nổ.
    pub blaze: u32,
    /// Số kiếm lửa có sẵn.
    pub fire_board: u32,
    /// % máu hồi dư thành khiên, và khiên đó nhiều nhất bấy nhiêu % máu tối đa.
    pub blood_shield: u32,
    pub blood_shield_cap: u32,
    /// Khiên vỡ thì sứ quân mất bấy nhiêu % máu tối đa; khiên có sẵn bằng bấy nhiêu % máu tối đa của người chơi.
    pub riposte: u32,
    pub riposte_shield: u32,
    pub thrift: u32,
    pub seize: u32,
    pub level2_percent: u32,
    pub level3_percent: u32,
    /// Trần tổng % sát thương thêm của các thẻ (cộng với nhau).
    pub damage_cap: u32,
}

impl Default for CardRules {
    fn default() -> Self {
        CardRules {
            fire_attack: 20,
            chain: 20,
            nourish: 15,
            last_stand: 40,
            last_stand_below: 40,
            vigor: 30,
            breaker: 1,
            blaze: 30,
            fire_board: 3,
            blood_shield: 40,
            blood_shield_cap: 15,
            riposte: 3,
            riposte_shield: 10,
            thrift: 12,
            seize: 30,
            level2_percent: 150,
            level3_percent: 200,
            damage_cap: 100,
        }
    }
}

impl CardRules {
    /// Số của `card` ở bậc `level` (1–[`LEVEL_MAX`]).
    pub fn value(&self, card: Card, level: u8) -> u32 {
        if card == Card::Breaker {
            return self.breaker.saturating_mul(level.max(1) as u32);
        }
        let v = match card {
            Card::FireAttack => self.fire_attack,
            Card::Chain => self.chain,
            Card::Nourish => self.nourish,
            Card::LastStand => self.last_stand,
            Card::Vigor => self.vigor,
            Card::Breaker => self.breaker,
            Card::Blaze => self.blaze,
            Card::FireBoard => self.fire_board,
            Card::BloodShield => self.blood_shield,
            Card::Riposte => self.riposte,
            Card::Thrift => self.thrift,
            Card::Seize => self.seize,
        };
        let percent = match level {
            0 | 1 => 100,
            2 => self.level2_percent,
            _ => self.level3_percent,
        };
        v.saturating_mul(percent).div_ceil(100)
    }

    /// Số phụ của `card`, không đổi theo bậc; 0: thẻ không có.
    pub fn extra(&self, card: Card) -> u32 {
        match card {
            Card::LastStand => self.last_stand_below,
            Card::BloodShield => self.blood_shield_cap,
            Card::Riposte => self.riposte_shield,
            _ => 0,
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

/// Phần riêng của tuyệt chiêu; `BlowDef::trick_value` là số của nó. Số là mã trong gói.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Serialize, Deserialize, EnumIter)]
#[serde(rename_all = "snake_case")]
pub enum Trick {
    #[default]
    None = 0,
    /// Đang tụ chiêu, lượt nào người chơi không ăn viên Phản thì sứ quân hồi bấy nhiêu % máu tối đa.
    Heal = 1,
    /// Đang tụ chiêu thì chịu ít sát thương đi bấy nhiêu %.
    Ward = 2,
    /// Đang tụ chiêu, mỗi lượt qua đi thì đánh thường mạnh thêm bấy nhiêu %.
    Rally = 3,
    /// Đang tụ chiêu, mỗi lượt hút bấy nhiêu % nội lực tối đa: Phản thì lấy lại hết, để đòn ra thì mất.
    Sap = 4,
    /// Chiêu sau tụ nhanh hơn chiêu trước một lượt, nhanh nhất bấy nhiêu lượt.
    Hurry = 5,
    /// Bị Phản thì sứ quân mất bấy nhiêu % máu tối đa.
    Backfire = 6,
    /// Mỗi lượt qua đi, hai thanh tụt bấy nhiêu viên.
    Ebb = 7,
    /// Đỡ thiếu thì vẫn chịu trọn đòn; không dùng số.
    Crush = 8,
    /// Thanh Phản cần ít đi bấy nhiêu viên.
    Opening = 9,
    /// Đang tụ chiêu, lượt nào người chơi không ăn viên Đỡ thì trúng tên, mất bấy nhiêu % máu tối đa.
    Volley = 10,
    /// Đang tụ chiêu, người chơi ăn một viên kiếm thì đòn mạnh thêm bấy nhiêu %.
    Decree = 11,
    /// Đang tụ chiêu, mỗi lượt vuốt hổ chụp một chỗ khác trên bàn ([`CLAWS`]): người chơi phá viên ở đó thì lấy lại bấy nhiêu % sức
    /// đánh, để lỡ cả lượt thì bị cướp thêm bấy nhiêu; cộng dồn tới [`STOLEN_MAX`], Phản không lấy lại được.
    Steal = 12,
    /// Pháo ngắm bấy nhiêu cột liền nhau: thanh Đỡ đếm viên phá trong vùng đó, loại nào cũng được.
    Cannon = 13,
    /// Nước ngập từ hàng dưới cùng, mỗi lượt dâng thêm bấy nhiêu hàng: viên người chơi phá dưới nước không tính gì, hai thanh cần ít
    /// viên hơn ([`TIDE_EASE`]).
    Tide = 14,
    /// Bàn chia đôi, giằng co: viên phá ở nửa này thêm cho Đỡ và bớt của Phản, ở nửa kia thì ngược lại, loại nào cũng được; mỗi lượt
    /// qua đi hai nửa đổi chỗ. Đỡ cần bấy nhiêu viên, Phản cần gấp rưỡi.
    Shift = 15,
    /// Thành chặn bấy nhiêu % sát thương lúc tụ chiêu, gạch nằm trên bàn ([`WALLS`]): người chơi phá viên ở ô có gạch thì gạch vỡ, vỡ
    /// hết là Phản. Gạch đã vỡ không mọc lại ở lần tụ sau; sau một lần Phản thì dựng bức thành kế.
    Wall = 16,
}

impl Trick {
    pub fn id(self) -> u8 {
        self as u8
    }

    /// Khoảng cho phép của `trick_value`.
    fn range(self) -> std::ops::RangeInclusive<u32> {
        match self {
            Trick::None | Trick::Crush => 0..=0,
            Trick::Rally => 1..=100,
            Trick::Ward | Trick::Backfire | Trick::Wall => 1..=90,
            // 4 cột thì lần tụ nào cũng ngắm một chỗ (`Trial::start_charge`).
            Trick::Cannon => 1..=3,
            Trick::Tide => 1..=2,
            Trick::Hurry => 1..=TURNS_MAX as u32,
            Trick::Ebb | Trick::Opening => 1..=5,
            Trick::Heal | Trick::Sap | Trick::Volley | Trick::Steal => 1..=50,
            Trick::Shift => 1..=NEED_MAX as u32,
            Trick::Decree => 1..=20,
        }
    }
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
    #[serde(default)]
    pub trick: Trick,
    #[serde(default)]
    pub trick_value: u32,
}

/// Thanh Đỡ, Phản không đếm theo loại viên: số gửi thay cho [`Gem::index`].
pub const ANY_IN_ZONE: u8 = 255;
pub const OUT_OF_ZONE: u8 = 254;
pub const BRICKS: u8 = 253;
pub const HALF_BOARD: u8 = 252;

impl BlowDef {
    /// Số của thanh Đỡ trong gói khi viên Đỡ là `gem`.
    pub fn guard_kind(&self, gem: Gem) -> u8 {
        match self.trick {
            Trick::Cannon => ANY_IN_ZONE,
            Trick::Shift => HALF_BOARD,
            _ => gem.index() as u8,
        }
    }

    /// Thanh Đỡ cần bấy nhiêu viên; `base` là số chung của mọi tầng.
    pub fn guard_need(&self, base: u32) -> u32 {
        match self.trick {
            Trick::Shift => self.trick_value,
            Trick::Tide => base.saturating_sub(TIDE_EASE).max(1),
            _ => base,
        }
    }

    /// Thanh Phản cần bấy nhiêu viên (thành: bấy nhiêu gạch); `base` là số chung của mọi tầng.
    pub fn counter_need(&self, base: u32) -> u32 {
        match self.trick {
            Trick::Wall => WALL_BRICKS,
            Trick::Shift => (self.trick_value * 3).div_ceil(2),
            Trick::Tide => base.saturating_sub(TIDE_EASE).max(1),
            Trick::Opening => base.saturating_sub(self.trick_value).max(1),
            _ => base,
        }
    }

    pub fn counter_kind(&self, gem: Gem) -> u8 {
        match self.trick {
            Trick::Wall => BRICKS,
            Trick::Shift => OUT_OF_ZONE,
            _ => gem.index() as u8,
        }
    }
}

/// Một ải. Sứ quân có sức cố định, ai leo cũng gặp như nhau: yếu quá thì không qua được.
#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct GateDef {
    pub name: String,
    pub sprite: u32,
    /// Cấp của sứ quân: tính chênh cấp trong trận, không chặn ai vào.
    pub level: u16,
    /// Đồ cộng mà chỉ số của tầng được cân cho vừa: ghi chú cho admin, không vào trận đánh, không gửi cho client.
    #[serde(default)]
    pub plus: u8,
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
    /// Các chiêu dùng lần lượt sau `blow`, hết thì quay lại `blow`.
    #[serde(default)]
    pub more: Vec<BlowDef>,
    /// Máu sứ quân dưới bấy nhiêu % thì nổi giận: chiêu tụ nhanh hơn một lượt (0: không có).
    #[serde(default)]
    pub fury: u32,
    /// Thua ở ải này thì được trả Kim đánh tiếp mấy lần (0: thua là hết lượt), và giá mỗi lần.
    #[serde(default = "continues")]
    pub continues: u8,
    #[serde(default = "continue_kim")]
    pub continue_kim: u32,
    /// Nhịp riêng của ải; không khai thì theo số chung của [`TrialRules`].
    #[serde(default)]
    pub charge_turns: Option<u8>,
    #[serde(default)]
    pub rest_turns: Option<u8>,
    #[serde(default)]
    pub guard_need: Option<u8>,
    #[serde(default)]
    pub counter_need: Option<u8>,
}

/// Nhịp của một ải: số riêng, thiếu thì số chung ([`TrialRules::pace`]).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Pace {
    pub charge_turns: u8,
    pub rest_turns: u8,
    pub guard_need: u8,
    pub counter_need: u8,
}

fn continues() -> u8 {
    2
}

fn continue_kim() -> u32 {
    10
}

/// Quà của một bậc cấp (tính theo cấp lúc xuất trận), cả hai đầu.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct GiftBand {
    pub from: u16,
    pub to: u16,
    /// Mỗi ải nhiều nhất một dòng; cộng dồn theo số ải đã qua.
    pub rows: Vec<GiftRow>,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct GiftRow {
    /// Từ 1.
    pub gate: u8,
    /// Qua ải thì được đúng một món, bốc theo `weight`.
    pub picks: Vec<PrizePick>,
}

impl GiftRow {
    pub fn draw(&self) -> PrizeDraw {
        PrizeDraw {
            picks: self.picks.clone(),
        }
    }
}

/// `[trials]`. `enabled = false`: dòng NPC báo "chưa mở", server không nhận gói nào của chế độ.
#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct TrialRules {
    pub enabled: bool,
    pub npc: u32,
    pub label: String,
    pub min_level: u16,
    /// Số lượt sứ quân tụ chiêu, số lượt nghỉ giữa hai chiêu, số viên của hai thanh; ải nào có số riêng thì dùng số riêng.
    pub charge_turns: u8,
    pub rest_turns: u8,
    pub guard_need: u8,
    pub counter_need: u8,
    /// % sát thương thêm lúc sứ quân choáng.
    pub open_percent: u32,
    /// Số thẻ mang tối đa.
    pub hand_max: u8,
    /// Ra thẻ sau tầng 1, rồi cứ bấy nhiêu tầng một lần (1: tầng nào cũng ra).
    pub card_every: u8,
    /// Qua một tầng thì quay một lần: % trúng, trúng thì một thẻ đang mang lên một bậc (0: không quay).
    pub spin_percent: u32,
    /// Sau các ải này (đếm từ 1) thì chọn Nghỉ quân hay Liều.
    pub camps: Vec<u8>,
    pub camp_heal: u32,
    /// Liều: máu và tấn công của ải kế thêm %.
    pub risk_percent: u32,
    /// Số lần được đánh lại ải khi rớt mạng giữa trận, cho cả lượt leo; quá số đó thì rớt mạng là hết lượt.
    pub replays: u8,
    pub cards: CardRules,
    pub gates: Vec<GateDef>,
    pub gifts: Vec<GiftBand>,
}

impl Default for TrialRules {
    fn default() -> Self {
        TrialRules {
            enabled: false,
            npc: 0,
            label: "Vượt Tháp".into(),
            min_level: 51,
            charge_turns: 4,
            rest_turns: 2,
            guard_need: 7,
            counter_need: 6,
            open_percent: 100,
            hand_max: 3,
            card_every: 2,
            spin_percent: 30,
            camps: vec![3],
            camp_heal: 30,
            risk_percent: 25,
            replays: 1,
            cards: CardRules::default(),
            gates: Vec::new(),
            gifts: Vec::new(),
        }
    }
}

impl TrialRules {
    pub fn on(&self) -> bool {
        self.enabled && !self.gates.is_empty()
    }

    pub fn pace(&self, g: &GateDef) -> Pace {
        Pace {
            charge_turns: g.charge_turns.unwrap_or(self.charge_turns),
            rest_turns: g.rest_turns.unwrap_or(self.rest_turns),
            guard_need: g.guard_need.unwrap_or(self.guard_need),
            counter_need: g.counter_need.unwrap_or(self.counter_need),
        }
    }

    /// Qua ải `cleared` (đếm từ 1) thì được chọn thẻ.
    pub fn gives_cards(&self, cleared: usize) -> bool {
        cleared % self.card_every.max(1) as usize == 1 % self.card_every.max(1) as usize
    }

    /// Bảng quà của cấp `level`.
    pub fn gifts_for(&self, level: u16) -> &[GiftRow] {
        self.gifts
            .iter()
            .find(|b| (b.from..=b.to).contains(&level))
            .map_or(&[], |b| &b.rows)
    }

    /// Sứ quân của ải `gate` (đếm từ 0); `risky`: đã chọn Liều trước ải này.
    pub fn mob(&self, gate: usize, risky: bool) -> Option<MobDef> {
        let g = self.gates.get(gate)?;
        let more = if risky {
            1.0 + self.risk_percent as f64 / 100.0
        } else {
            1.0
        };
        let scale = |v: u32| (v as f64 * more).round().min(u32::MAX as f64) as u32;
        Some(MobDef {
            name: g.name.clone(),
            level: g.level.max(1),
            element: g.element,
            sprite: g.sprite,
            hp: scale(g.hp).max(1),
            attack: scale(g.attack).max(1),
            defense: g.defense,
            accuracy: g.accuracy,
            evasion: g.evasion,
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

/// Menu (cả menu con) có dòng lá đúng chữ `label` không, như `npc_menu::action` so.
fn has_row(rows: &[MenuRow], label: &str) -> bool {
    rows.iter().any(|r| {
        if r.menu.is_empty() {
            r.label == label
        } else {
            has_row(&r.menu, label)
        }
    })
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.trials;
    // Chưa khai gì (dữ liệu test nhỏ). Khai rồi thì kiểm cả lúc tắt, để bật lên là chạy được.
    if !r.enabled && r.gates.is_empty() {
        return;
    }
    let mut bad = |s: String| out.push(format!("trials: {s}"));
    match cat.npc(r.npc) {
        None => bad(format!("không có NPC {}", r.npc)),
        // Chỉ vào được bằng dòng của NPC: bản sửa `npcs` thiếu dòng thì bật lên cũng không ai vào được. Kiểm lúc bật để bản sửa cũ
        // không chặn máy chủ khởi động khi chế độ còn tắt.
        Some(n) if r.enabled && !has_row(&n.menu, &r.label) => bad(format!(
            "NPC {} không có dòng \"{}\" (xem mục npcs)",
            r.npc, r.label
        )),
        Some(_) => {}
    }
    if r.gates.is_empty() || r.gates.len() > GATES_MAX {
        bad(format!("cần 1–{GATES_MAX} tầng"));
    }
    if r.min_level == 0 || r.min_level > cat.max_level() {
        bad(format!("Từ cấp cần 1–{}", cat.max_level()));
    }
    if r.replays > REPLAYS_MAX {
        bad(format!("Số lần đánh lại khi rớt mạng tối đa {REPLAYS_MAX}"));
    }
    for (what, v) in [
        ("Số lượt tụ chiêu", r.charge_turns),
        ("Số lượt nghỉ", r.rest_turns),
    ] {
        if v == 0 || v > TURNS_MAX {
            bad(format!("{what} cần 1–{TURNS_MAX}"));
        }
    }
    for (what, v) in [
        ("Số viên để Đỡ đủ", r.guard_need),
        ("Số viên để Phản", r.counter_need),
    ] {
        if v == 0 || v > NEED_MAX {
            bad(format!("{what} cần 1–{NEED_MAX}"));
        }
    }
    let c = &r.cards;
    for (what, v, max) in [
        (
            "Sát thương thêm lúc sứ quân choáng",
            r.open_percent,
            SHORT_PERCENT_MAX,
        ),
        ("Liều: sứ quân mạnh thêm", r.risk_percent, SHORT_PERCENT_MAX),
        ("Nghỉ quân: hồi máu", r.camp_heal, 100),
        ("Hỏa Công", c.fire_attack, 100),
        ("Tử Chiến: khi máu dưới", c.last_stand_below, 100),
        ("Liên Hoàn", c.chain, PERCENT_MAX),
        ("Dưỡng Quân", c.nourish, PERCENT_MAX),
        ("Tử Chiến: sát thương thêm", c.last_stand, PERCENT_MAX),
        ("Khí Thịnh", c.vigor, PERCENT_MAX),
        ("Phá Trận", c.breaker, BREAKER_MAX),
        ("Liệt Hỏa", c.blaze, 100),
        ("Hỏa Trận", c.fire_board, FIRE_BOARD_MAX),
        ("Huyết Thuẫn", c.blood_shield, PERCENT_MAX),
        ("Huyết Thuẫn: khiên nhiều nhất", c.blood_shield_cap, 100),
        ("Phản Kích", c.riposte, RIPOSTE_MAX),
        ("Phản Kích: khiên có sẵn", c.riposte_shield, 100),
        ("Tiết Khí", c.thrift, 100),
        ("Thừa Thế", c.seize, PERCENT_MAX),
        ("Bậc II so với bậc I", c.level2_percent, PERCENT_MAX),
        ("Bậc III so với bậc I", c.level3_percent, PERCENT_MAX),
        ("Tỉ lệ quay trúng", r.spin_percent, 100),
        (
            "Trần sát thương thêm của các thẻ",
            c.damage_cap,
            PERCENT_MAX,
        ),
    ] {
        if v > max {
            bad(format!("{what} tối đa {max}"));
        }
    }
    if c.level2_percent < 100 || c.level3_percent < c.level2_percent {
        bad("Bậc II cần từ 100% bậc I, Bậc III không được thấp hơn Bậc II".into());
    }
    for (name, card, max) in [
        ("Hỏa Công", Card::FireAttack, 100),
        ("Tiết Khí", Card::Thrift, 100),
        ("Phản Kích", Card::Riposte, RIPOSTE_MAX),
    ] {
        for level in 2..=LEVEL_MAX {
            if c.value(card, level) > max {
                bad(format!(
                    "{name} nhân với Bậc {} không được quá {max}%",
                    "I".repeat(level as usize)
                ));
            }
        }
    }
    if r.hand_max == 0 || r.hand_max > HAND_MAX {
        bad(format!("Số thẻ mang tối đa cần 1–{HAND_MAX}"));
    }
    if r.card_every == 0 || r.card_every as usize > GATES_MAX {
        bad(format!("Cứ mấy tầng thì ra thẻ cần 1–{GATES_MAX}"));
    }
    // Qua ải cuối là xong, không còn ải kế để Nghỉ quân hay Liều.
    let camp_ok = |&c: &u8| c > 0 && (c as usize) < r.gates.len();
    if !r.camps.iter().all(camp_ok) || r.camps.windows(2).any(|w| w[0] >= w[1]) {
        bad(format!(
            "Chọn Nghỉ quân hay Liều sau tầng: cần tầng 1–{}, tăng dần",
            r.gates.len().saturating_sub(1)
        ));
    }
    for (i, g) in r.gates.iter().enumerate() {
        let at = i + 1;
        if g.name.trim().is_empty()
            || std::iter::once(&g.blow)
                .chain(&g.more)
                .any(|b| b.name.trim().is_empty())
        {
            bad(format!(
                "tầng {at}: tên sứ quân, tên chiêu không được trống"
            ));
        }
        if g.level == 0 || g.level > cat.max_level() {
            bad(format!("tầng {at}: Cấp sứ quân cần 1–{}", cat.max_level()));
        }
        if g.plus > PLUS_MAX {
            bad(format!("tầng {at}: Đồ vừa sức tối đa +{PLUS_MAX}"));
        }
        if g.more.len() > MORE_MAX {
            bad(format!("tầng {at}: tối đa {MORE_MAX} chiêu thêm"));
        }
        if g.continues > CONTINUES_MAX {
            bad(format!(
                "tầng {at}: số lần đánh tiếp tối đa {CONTINUES_MAX}"
            ));
        }
        if g.continue_kim == 0 || g.continue_kim > CONTINUE_KIM_MAX {
            bad(format!(
                "tầng {at}: Kim mỗi lần đánh tiếp cần 1–{CONTINUE_KIM_MAX}"
            ));
        }
        if g.hp == 0 || g.attack == 0 {
            bad(format!("tầng {at}: Máu, Tấn công cần từ 1"));
        }
        for (what, v, max) in [
            ("Lượt tụ chiêu", g.charge_turns, TURNS_MAX),
            ("Lượt nghỉ", g.rest_turns, TURNS_MAX),
            ("Viên để Đỡ", g.guard_need, NEED_MAX),
            ("Viên để Phản", g.counter_need, NEED_MAX),
        ] {
            if v.is_some_and(|v| v == 0 || v > max) {
                bad(format!("tầng {at}: {what} cần 1–{max}"));
            }
        }
        let pace = r.pace(g);
        if !element_ok(cat, g.element) {
            bad(format!("tầng {at}: hệ {} không có", g.element));
        }
        if g.fury > 90 {
            bad(format!("tầng {at}: Nổi giận cần 0–90% máu"));
        } else if g.fury > 0 && pace.charge_turns < 2 {
            bad(format!("tầng {at}: có Nổi giận thì Lượt tụ chiêu cần từ 2"));
        }
        for b in std::iter::once(&g.blow).chain(&g.more) {
            // Nổi giận thì tụ nhanh hơn một lượt, `Hurry` thì nhanh dần tới số của nó: vẫn phải kịp đổi viên.
            let fastest = match b.trick {
                Trick::Hurry => pace
                    .charge_turns
                    .min(b.trick_value.min(TURNS_MAX as u32) as u8),
                _ => pace.charge_turns,
            };
            let turns = fastest.saturating_sub((g.fury > 0) as u8);
            if b.swap.is_some_and(|s| s.left == 0 || s.left >= turns) {
                bad(format!(
                    "tầng {at}: đổi loại viên khi còn mấy lượt phải nhỏ hơn số lượt tụ lúc nhanh nhất ({turns})"
                ));
            }
            if b.percent == 0 || b.percent > 100 {
                bad(format!("tầng {at}: % máu mất của chiêu cần 1–100"));
            }
            if cat.skill(b.skill).is_none() {
                bad(format!("tầng {at}: không có kỹ năng {}", b.skill));
            }
            if b.guard == b.counter || b.swap.is_some_and(|s| s.guard == s.counter) {
                bad(format!("tầng {at}: Đỡ và Phản phải khác loại viên"));
            }
            let range = b.trick.range();
            if !range.contains(&b.trick_value) {
                bad(format!(
                    "tầng {at}: số của lối chơi cần {}–{}",
                    range.start(),
                    range.end()
                ));
            } else if b.trick == Trick::Opening && b.trick_value >= pace.counter_need as u32 {
                bad(format!(
                    "tầng {at}: Sơ hở phải bớt ít hơn số viên để Phản ({})",
                    pace.counter_need
                ));
            }
        }
    }
    let mut top = 0;
    let mut draws = Vec::new();
    for b in &r.gifts {
        let at = format!("gifts cấp {}–{}", b.from, b.to);
        if b.from <= top || b.to < b.from {
            bad(format!("{at}: các bậc cấp phải tăng dần, không chồng nhau"));
        }
        top = top.max(b.to);
        let mut last = 0;
        for g in &b.rows {
            if g.gate <= last || g.gate as usize > r.gates.len() {
                bad(format!(
                    "{at}: số tầng phải tăng dần, trong 1–{}",
                    r.gates.len()
                ));
            }
            last = last.max(g.gate);
            if g.picks.iter().any(|k| Currency::of_item(k.item).is_some()) {
                bad(format!("{at}, tầng {}: chỉ phát vật phẩm", g.gate));
            }
            draws.push((format!("trials: {at}, tầng {}", g.gate), g.draw()));
        }
    }
    for (i, g) in r.gates.iter().enumerate() {
        let at = format!("trials: tầng {}", i + 1);
        long(out, &at, "tên sứ quân", &g.name, NAME_MAX);
        for b in std::iter::once(&g.blow).chain(&g.more) {
            long(out, &at, "tên chiêu", &b.name, NAME_MAX);
        }
    }
    for (at, d) in draws {
        draw_problems(cat, &d, &at, out);
    }
}

/// Chỗ đáng xem lại khi lưu, không chặn. Món không khoá đã có `tuning::warnings` nhắc.
pub fn warnings(r: &TrialRules, max_level: u16) -> Vec<String> {
    let mut out = Vec::new();
    if r.gifts.is_empty() {
        out.push("Chưa có quà nào: leo xong không được gì".to_string());
    }
    // Cấp vào được mà không bậc quà nào trùm: leo xong không được gì.
    let mut next = r.min_level.max(1) as u32;
    for b in &r.gifts {
        if b.from as u32 > next {
            out.push(format!("Cấp {next}–{} chưa có bậc quà nào", b.from - 1));
        }
        next = next.max(b.to as u32 + 1);
    }
    if !r.gifts.is_empty() && next <= max_level as u32 {
        out.push(format!("Cấp {next} trở lên chưa có bậc quà nào"));
    }
    for b in &r.gifts {
        let none: Vec<String> = (1..=r.gates.len())
            .filter(|&n| b.rows.iter().all(|g| g.gate as usize != n))
            .map(|n| n.to_string())
            .collect();
        if !none.is_empty() {
            out.push(format!(
                "Quà cấp {}–{}: tầng {} chưa có quà",
                b.from,
                b.to,
                none.join(", ")
            ));
        }
    }
    out
}
