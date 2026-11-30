//! Dữ liệu thế giới (`data/world.toml`): bản đồ, NPC, cổng, quái, nhiệm vụ, điểm xuất hiện của nhân vật mới.
//! Server đọc lúc khởi động và kiểm tra hết; sai thì liệt kê mọi chỗ sai và không chạy.
//!
//! Toạ độ tính bằng đơn vị server; 32 đơn vị là một ô của lưới bản đồ (như game).

use std::collections::{HashMap, HashSet};

use serde::Deserialize;

use crate::characters;
use crate::items::BAG_CAPACITY;
use crate::match3::AiWeights;

/// Đơn vị server của một ô lưới.
pub const TILE: u16 = 32;
/// Khoảng cách xa nhất để nói chuyện với NPC: 3 ô.
pub const TALK_RANGE: u32 = 3 * TILE as u32;
/// Khoảng cách xa nhất để đi qua cổng: 2 ô.
pub const PORTAL_RANGE: u32 = 2 * TILE as u32;
/// Khoảng cách xa nhất để thách đấu quái: 3 ô.
pub const CHALLENGE_RANGE: u32 = 3 * TILE as u32;

/// Giới hạn độ dài (ký tự) và số lượng, để mỗi gói gửi xuống (Map, Quests, QuestDone) nằm gọn trong một khung.
pub const NAME_MAX: usize = 100;
pub const TEXT_MAX: usize = 500;
pub const DESCRIPTION_MAX: usize = 2000;
pub const STEPS_MAX: usize = 50;
pub const REWARD_ITEMS_MAX: usize = 20;
/// Mã vật phẩm, kỹ năng, nhiệm vụ lưu vào cột INTEGER.
pub const ID_MAX: u32 = i32::MAX as u32;
/// Số lớn nhất cho HP, nội lực, sức đánh, phòng thủ, hồi máu, sát thương và các hệ số trong dữ liệu.
pub const VALUE_MAX: u32 = 1_000_000;
/// Giá, EXP và Xu thưởng lớn nhất trong dữ liệu.
pub const XU_MAX: u64 = 1_000_000_000_000;

/// Hai điểm cách nhau không quá `range`.
pub fn near(ax: u16, ay: u16, bx: u16, by: u16, range: u32) -> bool {
    let dx = ax as i64 - bx as i64;
    let dy = ay as i64 - by as i64;
    dx * dx + dy * dy <= (range as i64) * (range as i64)
}

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct MapDef {
    pub id: u16,
    pub name: String,
    /// Kích thước bản đồ; toạ độ hợp lệ là `0..width`, `0..height`.
    pub width: u16,
    pub height: u16,
}

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct NpcDef {
    pub id: u32,
    pub name: String,
    pub map: u16,
    pub x: u16,
    pub y: u16,
    /// Vật phẩm NPC bán (có thì NPC là cửa hàng, cũng mua lại đồ của người chơi).
    #[serde(default)]
    pub shop: Vec<u32>,
}

/// Ô trang bị trên người.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default, Deserialize)]
#[serde(rename_all = "snake_case")]
pub enum EquipSlot {
    #[default]
    Weapon,
    Armor,
    Hat,
    Shoes,
    Ring,
    Necklace,
}

impl EquipSlot {
    pub const ALL: [EquipSlot; 6] = [
        EquipSlot::Weapon,
        EquipSlot::Armor,
        EquipSlot::Hat,
        EquipSlot::Shoes,
        EquipSlot::Ring,
        EquipSlot::Necklace,
    ];

    /// Số ô trong gói tin và database: 0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền.
    pub fn index(self) -> u8 {
        self as u8
    }

    pub fn from_index(i: u8) -> Option<EquipSlot> {
        Self::ALL.get(i as usize).copied()
    }

    pub fn label(self) -> &'static str {
        match self {
            EquipSlot::Weapon => "vũ khí",
            EquipSlot::Armor => "áo",
            EquipSlot::Hat => "nón",
            EquipSlot::Shoes => "giày",
            EquipSlot::Ring => "nhẫn",
            EquipSlot::Necklace => "dây chuyền",
        }
    }
}

/// Công dụng khi dùng: `hp` hồi máu (trong và ngoài trận), `hp_percent` hồi bấy nhiêu phần trăm HP tối đa (làm tròn
/// xuống, như Hoàn Linh Dược của game gốc), `mp` thêm nội lực (chỉ trong trận, vì nội lực không giữ qua trận),
/// `exp_hours` bật x2 EXP thắng trận thêm bấy nhiêu giờ (chỉ ngoài trận; còn hiệu lực thì cộng dồn, như Tăng Kinh
/// Nghiệm).
#[derive(Debug, Clone, Default, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct UseEffect {
    #[serde(default)]
    pub hp: u32,
    #[serde(default)]
    pub hp_percent: u32,
    #[serde(default)]
    pub mp: u32,
    #[serde(default)]
    pub exp_hours: u32,
}

impl UseEffect {
    /// HP hồi được với HP tối đa `max_hp` (chưa trừ phần đã đầy).
    pub fn heal(&self, max_hp: u32) -> u32 {
        let pct = (max_hp as u64 * self.hp_percent as u64 / 100) as u32;
        self.hp.saturating_add(pct)
    }

    /// Có hồi HP không.
    pub fn heals(&self) -> bool {
        self.hp > 0 || self.hp_percent > 0
    }
}

/// Độ bền mặc định của trang bị: 60, như gần hết đồ của game gốc (data/items.json: 451/731 món; đồ cao cấp 300).
pub const DEFAULT_DURABILITY: u32 = 60;

fn default_durability() -> u32 {
    DEFAULT_DURABILITY
}

/// Trang bị: ô mặc, cấp tối thiểu, chỉ số cộng thêm (như các mã chỉ số của đồ trong game: cường lực, thân pháp,
/// nội lực, thể lực, sức tấn công, phòng thủ, sinh lực, chính xác, né tránh, % chí mạng).
#[derive(Debug, Clone, Default, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct EquipDef {
    pub slot: EquipSlot,
    pub level: u16,
    /// Cộng vào tiềm năng (rồi tính ra chỉ số theo hệ).
    pub power: u32,
    pub agility: u32,
    pub inner: u32,
    pub vitality: u32,
    /// Cộng thẳng vào chỉ số.
    pub attack: u32,
    pub defense: u32,
    pub hp: u32,
    pub accuracy: u32,
    pub evasion: u32,
    pub crit: u32,
    /// Độ bền tối đa (mặc định `DEFAULT_DURABILITY`); 0 là không bao giờ hỏng. Độ bền 0 thì món không cộng gì.
    #[serde(default = "default_durability")]
    pub durability: u32,
    /// Chỉ nhân vật nam (0) hay nữ (1) mặc được (`appearance[0]`), như Nón Nam / Nón Nữ của game gốc; không khai là cả
    /// hai.
    pub gender: Option<u8>,
}

/// Bốn tiềm năng, theo thứ tự trong gói tin và database.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize)]
#[serde(rename_all = "snake_case")]
pub enum Potential {
    /// Cường Lực.
    Power = 0,
    /// Thân Pháp.
    Agility = 1,
    /// Nội Lực.
    Inner = 2,
    /// Thể Lực.
    Vitality = 3,
}

/// Hệ nhân vật và cách tính chỉ số riêng của hệ (F2, docs/app/events/12-skills-items.md#chỉ-số-theo-tiềm-năng).
/// Tiềm năng ở đây đã gồm phần đồ cộng.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct ElementDef {
    /// 1 Hỏa, 2 Lôi, 4 Thủy (như byte hệ của nhân vật trong game).
    pub id: u8,
    pub name: String,
    /// Tiềm năng ở cấp 1: Cường Lực, Thân Pháp, Nội Lực, Thể Lực.
    pub start: [u16; 4],
    /// Tấn công = ⌊`attack_mul` × tiềm năng `attack_stat` + `attack_power_mul` × Cường Lực + `attack_add`⌋ + đồ.
    pub attack_stat: Potential,
    pub attack_mul: f64,
    #[serde(default)]
    pub attack_power_mul: f64,
    #[serde(default)]
    pub attack_add: f64,
    /// HP tối đa = `hp_per_vitality` × Thể Lực + đồ.
    pub hp_per_vitality: u32,
    /// Chính xác = ⌊`accuracy_per_agility` × Thân Pháp⌋ + đồ; né tránh tương tự.
    pub accuracy_per_agility: f64,
    pub evasion_per_agility: f64,
    /// Chí mạng (%) = ⌊`crit_base` + Thân Pháp / `crit_agility_divisor`⌋ + đồ.
    pub crit_agility_divisor: f64,
}

/// Vật phẩm.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct ItemDef {
    pub id: u32,
    pub name: String,
    /// Số lượng tối đa trong một ô (1 là không xếp chồng).
    #[serde(default = "one")]
    pub stack: u16,
    /// Giá mua ở cửa hàng (Xu).
    #[serde(default)]
    pub price: u64,
    /// Giá cửa hàng mua lại (Xu); 0 là không bán được.
    #[serde(default)]
    pub sell: u64,
    #[serde(default, rename = "use")]
    pub use_effect: Option<UseEffect>,
    #[serde(default)]
    pub equip: Option<EquipDef>,
    /// Búa sửa đồ: gói Repair tốn 1 món này để đưa một trang bị về đầy độ bền (như Búa Sửa Chữa).
    #[serde(default)]
    pub repair: bool,
    /// Đá nâng cấp: cấp đá 1..=12 (0 là không phải đá). Đá cấp k có giá trị 4^(k−1) Đá cấp 1
    /// (docs/app/events/16-upgrade.md#các-loại-đá).
    #[serde(default)]
    pub stone: u8,
    /// Bùa bảo vệ (Pháp sư, `smith.rs`): dùng được cho lần nâng tới +`charm` (0 là không phải bùa).
    #[serde(default)]
    pub charm: u8,
    /// Vật phẩm Chuyển hoá trang bị (`smith.rs`): món nguồn tối đa +`transmute` (0 là không phải).
    #[serde(default)]
    pub transmute: u8,
}

/// Cấp đá cao nhất (Đá cấp 12).
pub const STONE_MAX: u8 = 12;

impl ItemDef {
    /// Giá trị của một viên đá tính bằng Đá cấp 1 (4^(cấp − 1)); 0 với món không phải đá.
    pub fn stone_value(&self) -> u64 {
        match self.stone {
            0 => 0,
            k => 4u64.pow(k as u32 - 1),
        }
    }
}

impl ItemDef {
    /// Độ bền tối đa; 0 với món không có độ bền (không phải trang bị, hay trang bị không hỏng).
    pub fn max_durability(&self) -> u32 {
        self.equip.as_ref().map_or(0, |e| e.durability)
    }
}

fn one() -> u16 {
    1
}

/// Một số theo cấp kỹ năng: một số cho mọi cấp, hoặc mảng đúng `max_level` số (cấp 1 trước).
#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(untagged)]
pub enum PerLevel<T> {
    One(T),
    Each(Vec<T>),
}

impl<T: Copy + Default> PerLevel<T> {
    /// Giá trị ở cấp `k` (từ 1; 0 coi như 1, quá mảng thì lấy phần tử cuối).
    pub fn at(&self, k: u8) -> T {
        match self {
            PerLevel::One(v) => *v,
            PerLevel::Each(v) => v
                .get(k.max(1) as usize - 1)
                .or(v.last())
                .copied()
                .unwrap_or_default(),
        }
    }

    fn values(&self) -> Vec<T> {
        match self {
            PerLevel::One(v) => vec![*v],
            PerLevel::Each(v) => v.clone(),
        }
    }

    fn len_ok(&self, n: u8) -> bool {
        match self {
            PerLevel::One(_) => true,
            PerLevel::Each(v) => v.len() == n as usize,
        }
    }
}

impl<T: Default> Default for PerLevel<T> {
    fn default() -> Self {
        PerLevel::One(T::default())
    }
}

fn per_one_u32() -> PerLevel<u32> {
    PerLevel::One(1)
}

fn per_one_u16() -> PerLevel<u16> {
    PerLevel::One(1)
}

/// Phá vùng `width × height` (cột × hàng): `count` vùng ("phá hủy N vùng"), hoặc từ `min` tới `max` vùng.
#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Areas {
    pub width: u8,
    pub height: u8,
    #[serde(default)]
    pub count: Option<PerLevel<u8>>,
    #[serde(default)]
    pub min: Option<PerLevel<u8>>,
    #[serde(default)]
    pub max: Option<PerLevel<u8>>,
}

impl Areas {
    /// `(ít nhất, nhiều nhất)` số vùng ở cấp `k`.
    pub fn range(&self, k: u8) -> (u8, u8) {
        match (&self.count, &self.min, &self.max) {
            (Some(n), _, _) => (n.at(k), n.at(k)),
            (None, Some(a), Some(b)) => (a.at(k), b.at(k)),
            _ => (0, 0),
        }
    }
}

/// Từ `min` tới `max` (quân bị phá ngẫu nhiên, quân biến thành kiếm lửa).
#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Range {
    pub min: PerLevel<u8>,
    pub max: PerLevel<u8>,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize)]
#[serde(rename_all = "snake_case")]
pub enum BuffStat {
    Attack,
    Defense,
    Evasion,
}

/// Tăng chỉ số của người dùng `amount` trong `turns` lượt.
#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Buff {
    pub stat: BuffStat,
    pub amount: PerLevel<u32>,
    pub turns: PerLevel<u8>,
}

/// `chance`% cơ hội làm đối phương giảm `amount` phòng thủ trong `turns` lượt.
#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Weaken {
    pub chance: PerLevel<u8>,
    pub amount: PerLevel<u32>,
    pub turns: PerLevel<u8>,
}

/// `chance`% cơ hội hút `hp` sinh lực của đối phương.
#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Drain {
    pub chance: PerLevel<u8>,
    pub hp: PerLevel<u32>,
}

/// Kỹ năng, như cây kỹ năng của game gốc (`s2c/30`, `data/skills.json`; khối `[[skill]]` của `world.toml` sinh bằng
/// `tools/skills-to-toml.py`). Mọi số có thể khác nhau theo cấp (`PerLevel`).
///
/// Dùng trong trận ở lượt của mình: tốn `mp` nội lực, phá quân (`areas`, `random`, `rows`, `cols`) hay biến quân
/// thành kiếm lửa (`fire`), rồi bàn rơi như sau một nước đi. Mọi viên bị phá hay rơi theo chuỗi tính như viên ăn
/// được. Kỹ năng có `damage` (K) đánh `W × (3 + số kiếm ăn được) + K`, với `W` là sát thương một viên kiếm của
/// người dùng; nộ đầy thì phần kiếm gấp đôi; không hụt. Hồi `heal` và `heal_percent`% HP tối đa. Có đoạn ≥ 4 trong
/// chuỗi rơi, hoặc trúng `keep_turn`% thì được đi tiếp. Hiệu ứng nhiều lượt và có tỉ lệ (`crate::battle`): `buff`
/// tăng chỉ số của người dùng, `weaken` có tỉ lệ giảm P.Thủ của đối phương, trong một số nước của cả hai bên;
/// `drain` có tỉ lệ hút máu từ phần sát thương vừa gây; `sap` trừ nội lực của đối phương.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct SkillDef {
    pub id: u32,
    pub name: String,
    /// Hệ học được: 1 Hỏa, 2 Lôi, 4 Thủy; 0 là hệ nào cũng học được.
    #[serde(default)]
    pub element: u8,
    /// Kỹ năng phải học trước (cấp 1 trở lên).
    #[serde(default)]
    pub requires: Option<u32>,
    #[serde(default = "one_u8")]
    pub max_level: u8,
    /// Điểm kỹ năng tốn để lên cấp này.
    #[serde(default = "per_one_u32")]
    pub points: PerLevel<u32>,
    /// Cấp nhân vật cần để học cấp này.
    #[serde(default = "per_one_u16")]
    pub level: PerLevel<u16>,
    /// Nội lực tốn mỗi lần dùng.
    pub mp: PerLevel<u32>,
    #[serde(default)]
    pub damage: PerLevel<u32>,
    #[serde(default)]
    pub heal: PerLevel<u32>,
    #[serde(default)]
    pub heal_percent: PerLevel<u32>,
    #[serde(default)]
    pub areas: Option<Areas>,
    #[serde(default)]
    pub random: Option<Range>,
    #[serde(default)]
    pub rows: Option<PerLevel<u8>>,
    #[serde(default)]
    pub cols: Option<PerLevel<u8>>,
    #[serde(default)]
    pub fire: Option<Range>,
    /// Phần trăm cơ hội được đi tiếp (100: luôn).
    #[serde(default)]
    pub keep_turn: PerLevel<u8>,
    #[serde(default)]
    pub buff: Option<Buff>,
    #[serde(default)]
    pub weaken: Option<Weaken>,
    #[serde(default)]
    pub drain: Option<Drain>,
    /// Triệt tiêu bấy nhiêu phần trăm năng lượng của đối phương.
    #[serde(default)]
    pub sap: Option<PerLevel<u8>>,
}

fn one_u8() -> u8 {
    1
}

impl SkillDef {
    pub fn fits(&self, element: u8) -> bool {
        self.element == 0 || self.element == element
    }

    /// Kỹ năng có ít nhất một hiệu ứng server làm được trong trận: sát thương, hồi máu, phá quân, kiếm lửa, tăng
    /// chỉ số, giảm P.Thủ, hút máu, trừ nội lực. Cả 27 kỹ năng của game gốc đều dùng được.
    pub fn usable(&self) -> bool {
        self.damage.values().iter().any(|&v| v > 0)
            || self.heal.values().iter().any(|&v| v > 0)
            || self.heal_percent.values().iter().any(|&v| v > 0)
            || self.breaks()
            || self.fire.is_some()
            || self.buff.is_some()
            || self.weaken.is_some()
            || self.drain.is_some()
            || self.sap.is_some()
    }

    /// Kỹ năng phá quân trên bàn.
    pub fn breaks(&self) -> bool {
        self.areas.is_some() || self.random.is_some() || self.rows.is_some() || self.cols.is_some()
    }

    /// Câu mô tả cấp `k`, đúng chữ của game gốc (`s2c/30`).
    pub fn describe(&self, k: u8) -> String {
        let mut s = String::new();
        let d = self.damage.at(k);
        if d > 0 {
            s += &format!("Tấn công và gây {d} sát thương cho đối phương");
            let then = if let Some(a) = &self.areas {
                let (lo, hi) = a.range(k);
                let (w, h) = (a.width, a.height);
                Some(if a.count.is_some() {
                    format!("phá hủy {lo} vùng {w}x{h} các quân cờ")
                } else {
                    format!("phá hủy từ {lo} đến {hi} vùng {w}x{h} các quân cờ")
                })
            } else if let Some(r) = &self.random {
                Some(format!(
                    "phá hủy ngẫu nhiên từ {} đến {} quân cờ",
                    r.min.at(k),
                    r.max.at(k)
                ))
            } else if let Some(n) = &self.rows {
                Some(format!("phá hủy {} hàng ngang các quân cờ", n.at(k)))
            } else if let Some(n) = &self.cols {
                Some(format!("phá hủy {} hàng dọc các quân cờ", n.at(k)))
            } else if let Some(x) = &self.drain {
                Some(format!(
                    "có {}% cơ hội hấp thu {} sinh lực bị mất của đối phương để phục hồi sinh lực cho bản thân",
                    x.chance.at(k),
                    x.hp.at(k)
                ))
            } else {
                self.weaken.as_ref().map(|x| {
                    format!(
                        "có {}% cơ hội làm đối phương bị giảm {} lực phòng thủ trong {} lượt",
                        x.chance.at(k),
                        x.amount.at(k),
                        x.turns.at(k)
                    )
                })
            };
            if let Some(t) = then {
                s += ", đồng thời ";
                s += &t;
            }
            s += ".";
        }
        let mut add = |t: String| {
            if !s.is_empty() {
                s.push(' ');
            }
            s += &t;
        };
        let p = self.heal_percent.at(k);
        if p > 0 {
            add(format!("Phục hồi {p}% sinh lực cho bản thân."));
        }
        let h = self.heal.at(k);
        if h > 0 {
            add(format!("Phục hồi {h} sinh lực cho bản thân."));
        }
        if let Some(b) = &self.buff {
            let (a, t) = (b.amount.at(k), b.turns.at(k));
            add(match b.stat {
                BuffStat::Attack => format!("Tăng {a} lực tấn công trong {t} lượt."),
                BuffStat::Defense => format!("Tăng {a} lực phòng thủ cho nhân vật trong {t} lượt."),
                BuffStat::Evasion => format!("Tăng {a} né tránh cho nhân vật trong {t} lượt."),
            });
        }
        if let Some(x) = &self.sap {
            add(format!("Triệt tiêu {}% năng lượng của kẻ thù.", x.at(k)));
        }
        let keep = self.keep_turn.at(k);
        if let Some(f) = &self.fire {
            add(format!(
                "Biến từ {} đến {} quân cờ thành kiếm lửa, và có {keep}% cơ hội đi tiếp 1 lượt.",
                f.min.at(k),
                f.max.at(k)
            ));
        } else if keep >= 100 {
            add("Được đi tiếp sau khi dùng.".into());
        } else if keep > 0 {
            add(format!("Có {keep}% cơ hội đi tiếp 1 lượt."));
        }
        s
    }
}

/// Công thức chỉ số chung cho mọi hệ (F2, đo trên game gốc), khai `[character]` để đổi. Phần riêng của từng hệ ở
/// `[[element]]`.
#[derive(Debug, Clone, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct CharacterRules {
    /// Mỗi lần lên cấp: điểm tiềm năng, điểm kỹ năng, và Thể Lực tự cộng.
    pub points_per_level: u32,
    pub skill_points_per_level: u32,
    pub vitality_per_level: u32,
    /// P.Thủ = ⌊`defense_per_agility` × Thân Pháp⌋ + đồ.
    pub defense_per_agility: f64,
    /// Chí mạng (%) = ⌊`crit_base` + Thân Pháp / hệ số của hệ⌋ + đồ.
    pub crit_base: f64,
    /// HP mỗi viên tim = `heart_per_vitality` × Thể Lực (game: một hàng 3 tim hồi ≈ 0,35 × Thể Lực).
    pub heart_per_vitality: f64,
    /// Nội lực mỗi viên âm dương = `yin_per_sqrt_inner` × √Nội Lực (hàng 3 viên ≈ 1,86 × √Nội Lực).
    pub yin_per_sqrt_inner: f64,
    /// Nộ mỗi viên đào = `peach_base + peach_per_power` × Cường Lực (hàng 3 viên ≈ 12,4 + Cường Lực / 10,3).
    pub peach_base: f64,
    pub peach_per_power: f64,
    /// Thanh nội lực trong trận (game: 100 = 4 thành). Nội lực vào trận là 0 và mất khi hết trận.
    pub mp_max: u32,
}

impl Default for CharacterRules {
    fn default() -> Self {
        CharacterRules {
            points_per_level: 4,
            skill_points_per_level: 1,
            vitality_per_level: 1,
            defense_per_agility: 0.5,
            crit_base: 5.0,
            heart_per_vitality: 0.35 / 3.0,
            yin_per_sqrt_inner: 1.86 / 3.0,
            peach_base: 12.4 / 3.0,
            peach_per_power: 1.0 / 30.9,
            mp_max: 100,
        }
    }
}

/// Cổng: đứng gần (`PORTAL_RANGE`) thì đi được sang `to_map` ở `(to_x, to_y)`.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct PortalDef {
    pub id: u32,
    pub name: String,
    pub map: u16,
    pub x: u16,
    pub y: u16,
    pub to_map: u16,
    pub to_x: u16,
    pub to_y: u16,
    /// Cấp tối thiểu để qua cổng (0 là không cần).
    #[serde(default)]
    pub min_level: u16,
}

/// Loại quái và chỉ số trong trận.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct MobDef {
    pub id: u32,
    pub name: String,
    pub level: u16,
    /// Hệ (1 Hỏa, 2 Lôi, 4 Thủy; 0 không hệ). Chỉ để hiện: game không có luật khắc hệ nào đo được.
    #[serde(default)]
    pub element: u8,
    pub hp: u32,
    /// Tấn công và P.Thủ, tính sát thương như của người chơi.
    pub attack: u32,
    #[serde(default)]
    pub defense: u32,
    /// Chính xác, né tránh (có thể âm: quái trong game khớp với né tránh −400…−130).
    #[serde(default = "mob_accuracy")]
    pub accuracy: i32,
    #[serde(default = "mob_evasion")]
    pub evasion: i32,
    /// Chí mạng (%). Quái trong game không chí mạng lần nào trong 1644 đòn kiếm.
    #[serde(default)]
    pub crit: u32,
    /// HP mỗi viên tim, nội lực mỗi viên âm dương, nộ mỗi viên đào.
    #[serde(default = "mob_heart")]
    pub heart: f64,
    #[serde(default = "mob_yin")]
    pub yin: f64,
    #[serde(default = "mob_peach")]
    pub peach: f64,
    /// Boss của bản đồ: chọn nước theo `ai_boss` (khôn nhất).
    #[serde(default)]
    pub boss: bool,
    /// EXP gốc khi thắng (chưa kể giọt nước, sao ăn trong trận). Không khai thì
    /// `round(mob_exp_mul × cấp^mob_exp_pow)` của `[battle]`.
    #[serde(default)]
    pub exp: Option<u64>,
    /// Xu gốc khi thắng. Quái game gốc không cho (Xu chỉ đến từ thỏi vàng), nên mặc định 0.
    #[serde(default)]
    pub xu: u64,
    /// Cách quái chọn nước (như `MobAiWeights` bên C#). Không khai thì theo bậc cấp (`[[ai_tier]]`) hay `ai_boss`.
    #[serde(default)]
    pub ai: Option<AiWeights>,
    /// Mã các kỹ năng quái dùng trong trận (ở cấp `mob_skill_level` của `[battle]`). Không khai thì mọi kỹ năng
    /// cùng hệ với quái (hệ 0: kỹ năng không hệ); `[]` là không dùng kỹ năng.
    #[serde(default)]
    pub skills: Option<Vec<u32>>,
    #[serde(default)]
    pub drops: Vec<Drop>,
}

/// Đồ rơi khi thắng: `chance` là xác suất 0..1.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Drop {
    pub item: u32,
    pub qty: u16,
    pub chance: f64,
}

/// Một con quái đứng trên bản đồ. Bị đánh thắng thì biến mất `respawn_secs` giây rồi hiện lại.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct SpawnDef {
    pub id: u32,
    pub mob: u32,
    pub map: u16,
    pub x: u16,
    pub y: u16,
    #[serde(default = "default_respawn")]
    pub respawn_secs: u32,
}

fn default_respawn() -> u32 {
    10
}

fn mob_accuracy() -> i32 {
    250
}

fn mob_evasion() -> i32 {
    -250
}

fn mob_heart() -> f64 {
    5.0
}

fn mob_yin() -> f64 {
    2.5
}

fn mob_peach() -> f64 {
    4.5
}

/// Luật trận đấu, khai `[battle]` để đổi. Mặc định là số đo trên game gốc (F2 và các trận trong cllt.db,
/// docs/app/events/07-auto-battle.md).
///
/// Đòn 3 kiếm `H = Tấn công × (1 + level_gap × (cấp bên đánh − cấp bên bị đánh)) × defense_k / (defense_k + P.Thủ
/// bên bị đánh)`; `n` kiếm gây `n × H / 3`. Đánh hụt (cả đòn gây 0) với xác suất
/// `1 / (1 + e^(−(Né tránh bên bị đánh − Chính xác bên đánh) / miss_scale))`; chí mạng nhân `crit_multiplier`.
#[derive(Debug, Clone, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct BattleRules {
    /// Thời gian mỗi lượt của người chơi; hết giờ thì mất lượt.
    pub turn_secs: u8,
    /// Nộ đầy thì đòn kiếm (hay phần kiếm của kỹ năng) kế tiếp gấp đôi, rồi nộ về 0.
    pub rage_full: u32,
    pub level_gap: f64,
    pub defense_k: f64,
    pub miss_scale: f64,
    pub crit_multiplier: f64,
    pub exp_per_drop: u64,
    pub exp_per_star: u64,
    pub xu_per_gold: u64,
    /// EXP gốc của quái không khai `exp`: `round(mob_exp_mul × cấp^mob_exp_pow)`.
    pub mob_exp_mul: f64,
    pub mob_exp_pow: f64,
    /// EXP gốc theo chênh cấp `d = cấp mình − cấp quái`: `d > 0` giảm `exp_gap_penalty` mỗi cấp; `d < 0` thêm
    /// `exp_gap_bonus` mỗi cấp, tối đa `exp_bonus_levels` cấp. Phần sao, giọt nước không đổi theo cấp.
    pub exp_gap_penalty: f64,
    pub exp_gap_bonus: f64,
    pub exp_bonus_levels: u16,
    /// Cao hơn quái quá bấy nhiêu cấp thì thắng không được EXP, Xu nào (kể cả sao, giọt, vàng).
    pub reward_max_gap: u16,
    /// Thua thì HP về bấy nhiêu phần trăm HP tối đa (game gốc: hồi đầy), và mất
    /// `round(lose_exp_mul × cấp^lose_exp_pow)` EXP (không xuống cấp).
    pub lose_hp_percent: u32,
    pub lose_exp_mul: f64,
    pub lose_exp_pow: f64,
    /// Lượt của quái: có kỹ năng đủ nội lực thì dùng với xác suất `mob_skill_chance` (game gốc: 50%, như nhau ở mọi
    /// mức nội lực, mọi cấp quái, cả boss), bốc đều một kỹ năng trong số đủ nội lực; không thì đổi viên.
    pub mob_skill_chance: f64,
    /// Cấp kỹ năng của quái. Game gốc: quái mọi cấp (7–105, cả boss) đều đánh `3W + 11`, tức kỹ năng gốc cấp 1.
    pub mob_skill_level: u8,
    /// Hao độ bền sau mỗi trận (thắng, thua hay bỏ chạy), như game gốc (3.672 trận,
    /// docs/app/events/12-skills-items.md#độ-bền): mọi món đang mặc còn độ bền mất 1; thêm 1 với xác suất
    /// `wear_skill_chance` cho mỗi lần người chơi dùng kỹ năng (vũ khí), và `wear_hit_chance` cho mỗi lượt đi của
    /// quái (mỗi món khác, bốc riêng từng món).
    pub wear_skill_chance: f64,
    pub wear_hit_chance: f64,
}

impl Default for BattleRules {
    fn default() -> Self {
        BattleRules {
            turn_secs: 30,
            rage_full: 100,
            level_gap: 0.0175,
            defense_k: 200.0,
            miss_scale: 130.0,
            crit_multiplier: 1.5,
            exp_per_drop: 2,
            exp_per_star: 4,
            xu_per_gold: 2,
            mob_exp_mul: 1.113,
            mob_exp_pow: 1.522,
            exp_gap_penalty: 0.01,
            exp_gap_bonus: 0.025,
            exp_bonus_levels: 8,
            reward_max_gap: 20,
            lose_hp_percent: 100,
            lose_exp_mul: 0.615,
            lose_exp_pow: 1.36,
            mob_skill_chance: 0.5,
            mob_skill_level: 1,
            wear_skill_chance: 0.1,
            wear_hit_chance: 0.04,
        }
    }
}

/// Chỗ nhân vật mới xuất hiện.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Start {
    pub map: u16,
    pub x: u16,
    pub y: u16,
}

/// Một bước của nhiệm vụ. `say` (không bắt buộc) là lời NPC lúc xong bước, như `s2c/34` của game gốc: lời của NPC
/// trong bước (nói chuyện, đưa đồ, tỷ thí), không thì của người giao nhiệm vụ.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(tag = "kind", rename_all = "snake_case", deny_unknown_fields)]
pub enum Step {
    /// "Đạt cấp độ N": xong ngay khi đủ cấp.
    Level {
        level: u16,
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
    /// "Nói chuyện với X", "Báo cáo với X": đứng gần NPC và nói chuyện.
    Talk {
        npc: u32,
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
    Give {
        npc: u32,
        item: u32,
        count: u32,
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
    /// "Tiêu diệt X": thắng `count` trận với quái `mob`.
    Kill {
        mob: u32,
        count: u32,
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
    /// "Trinh sát X", "Đến vùng đất X": vào bản đồ `map`.
    Reach {
        map: u16,
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
    /// "Nâng điểm tiềm năng": cộng ít nhất 1 điểm tiềm năng.
    Stat {
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
    /// "Sử dụng điểm kỹ năng": học hay nâng một kỹ năng. Như game gốc, đã học kỹ năng nào từ trước thì xong ngay.
    Skill {
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
    /// "Gây N sát thương lên X": cộng dồn sát thương gây lên quái `mob` qua các trận, thắng hay thua.
    Damage {
        mob: u32,
        amount: u32,
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
    /// "Tỷ thí với X", "Đánh bại X" (X là NPC): nói chuyện với NPC thì vào trận với quái `mob` của NPC đó (không
    /// đứng trên bản đồ); thắng là xong.
    Duel {
        npc: u32,
        mob: u32,
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
}

impl Step {
    pub fn text(&self) -> &str {
        match self {
            Step::Level { text, .. }
            | Step::Talk { text, .. }
            | Step::Give { text, .. }
            | Step::Kill { text, .. }
            | Step::Reach { text, .. }
            | Step::Stat { text, .. }
            | Step::Skill { text, .. }
            | Step::Damage { text, .. }
            | Step::Duel { text, .. } => text,
        }
    }

    pub fn say(&self) -> Option<&str> {
        match self {
            Step::Level { say, .. }
            | Step::Talk { say, .. }
            | Step::Give { say, .. }
            | Step::Kill { say, .. }
            | Step::Reach { say, .. }
            | Step::Stat { say, .. }
            | Step::Skill { say, .. }
            | Step::Damage { say, .. }
            | Step::Duel { say, .. } => say.as_deref(),
        }
    }

    /// NPC của bước (nói chuyện, đưa đồ, tỷ thí).
    pub fn npc(&self) -> Option<u32> {
        match self {
            Step::Talk { npc, .. } | Step::Give { npc, .. } | Step::Duel { npc, .. } => Some(*npc),
            _ => None,
        }
    }

    /// Tiến độ cần để xong bước.
    pub fn need(&self) -> u32 {
        match self {
            Step::Give { count, .. } | Step::Kill { count, .. } => *count,
            Step::Damage { amount, .. } => *amount,
            _ => 1,
        }
    }
}

#[derive(Debug, Clone, Default, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Requires {
    #[serde(default)]
    pub level: u16,
    #[serde(default)]
    pub quest: Option<u32>,
}

#[derive(Debug, Clone, Default, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Reward {
    #[serde(default)]
    pub exp: u64,
    #[serde(default)]
    pub xu: u64,
    /// `[mã vật phẩm, số lượng]`.
    #[serde(default)]
    pub items: Vec<(u32, u16)>,
    /// Thay cho `items` khi nhân vật là nữ (game gốc: bộ Áo Lụa, Giày Lụa, Khăn Vòng thay bộ Hào Kiệt, Nón Lá).
    #[serde(default)]
    pub female: Option<Vec<(u32, u16)>>,
    /// Thêm một món bốc ngẫu nhiên trong danh sách (game gốc: vũ khí của nhiệm vụ 2).
    #[serde(default)]
    pub one_of: Vec<(u32, u16)>,
}

impl Reward {
    /// Mọi món có thể được thưởng (để kiểm dữ liệu).
    pub fn all_items(&self) -> impl Iterator<Item = &(u32, u16)> {
        self.items
            .iter()
            .chain(self.female.iter().flatten())
            .chain(&self.one_of)
    }
}

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct QuestDef {
    pub id: u32,
    pub name: String,
    #[serde(default)]
    pub description: String,
    /// NPC giao nhiệm vụ; nói chuyện với NPC này để nhận thưởng khi lần trước túi đầy.
    pub giver: u32,
    #[serde(default)]
    pub requires: Requires,
    pub steps: Vec<Step>,
    #[serde(default)]
    pub reward: Reward,
}

/// Lỗi trong một `[[skill]]`: mảng theo cấp phải đủ `max_level` số, cấp nhân vật trong `1..=max_level` của nhân
/// vật, phần trăm không quá 100, số vùng / quân / hàng vừa bàn 8 × 8, mỗi kỹ năng một cách tác động lên bàn.
fn skill_problems(out: &mut Vec<String>, at: &str, k: &SkillDef, max_level: u16) {
    use crate::match3::SIZE;
    let n = k.max_level;
    if n == 0 {
        out.push(format!("{at}: max_level phải lớn hơn 0"));
        return;
    }
    let mut lens: Vec<(&str, bool)> = vec![
        ("points", k.points.len_ok(n)),
        ("level", k.level.len_ok(n)),
        ("mp", k.mp.len_ok(n)),
        ("damage", k.damage.len_ok(n)),
        ("heal", k.heal.len_ok(n)),
        ("heal_percent", k.heal_percent.len_ok(n)),
        ("keep_turn", k.keep_turn.len_ok(n)),
    ];
    let range = |r: &Range| r.min.len_ok(n) && r.max.len_ok(n);
    if let Some(a) = &k.areas {
        lens.push((
            "areas",
            [&a.count, &a.min, &a.max]
                .iter()
                .all(|x| x.as_ref().is_none_or(|v| v.len_ok(n))),
        ));
    }
    if let Some(r) = &k.random {
        lens.push(("random", range(r)));
    }
    if let Some(r) = &k.fire {
        lens.push(("fire", range(r)));
    }
    for (what, x) in [("rows", &k.rows), ("cols", &k.cols), ("sap", &k.sap)] {
        if let Some(x) = x {
            lens.push((what, x.len_ok(n)));
        }
    }
    if let Some(b) = &k.buff {
        lens.push(("buff", b.amount.len_ok(n) && b.turns.len_ok(n)));
    }
    if let Some(w) = &k.weaken {
        lens.push((
            "weaken",
            w.chance.len_ok(n) && w.amount.len_ok(n) && w.turns.len_ok(n),
        ));
    }
    if let Some(d) = &k.drain {
        lens.push(("drain", d.chance.len_ok(n) && d.hp.len_ok(n)));
    }
    for (what, ok) in lens {
        if !ok {
            out.push(format!("{at}: {what} phải là một số hoặc mảng {n} số"));
        }
    }
    if k.level.values().iter().any(|&l| l == 0 || l > max_level) {
        out.push(format!(
            "{at}: level (cấp nhân vật cần) ngoài 1..={max_level}"
        ));
    }
    let percents = [
        (
            "heal_percent",
            k.heal_percent.values().into_iter().max().unwrap_or(0),
        ),
        (
            "keep_turn",
            k.keep_turn.values().into_iter().max().unwrap_or(0) as u32,
        ),
        (
            "sap",
            k.sap
                .as_ref()
                .map_or(0, |x| x.values().into_iter().max().unwrap_or(0) as u32),
        ),
        (
            "weaken.chance",
            k.weaken.as_ref().map_or(0, |x| {
                x.chance.values().into_iter().max().unwrap_or(0) as u32
            }),
        ),
        (
            "drain.chance",
            k.drain.as_ref().map_or(0, |x| {
                x.chance.values().into_iter().max().unwrap_or(0) as u32
            }),
        ),
    ];
    for (what, p) in percents {
        if p > 100 {
            out.push(format!("{at}: {what} = {p} quá 100%"));
        }
    }
    let board = [
        k.areas.is_some(),
        k.random.is_some(),
        k.rows.is_some(),
        k.cols.is_some(),
        k.fire.is_some(),
    ];
    if board.iter().filter(|&&b| b).count() > 1 {
        out.push(format!(
            "{at}: chỉ được một trong areas, random, rows, cols, fire"
        ));
    }
    let cells = (SIZE * SIZE) as u8;
    let bad_range = |lo: &PerLevel<u8>, hi: &PerLevel<u8>, most: u8| {
        (1..=n).any(|l| lo.at(l) > hi.at(l) || hi.at(l) == 0 || hi.at(l) > most)
    };
    if let Some(a) = &k.areas {
        if !(1..=SIZE as u8).contains(&a.width) || !(1..=SIZE as u8).contains(&a.height) {
            out.push(format!("{at}: areas: width, height phải trong 1..={SIZE}"));
        } else {
            let spots = (SIZE as u8 - a.width + 1) * (SIZE as u8 - a.height + 1);
            let ok = match (&a.count, &a.min, &a.max) {
                (Some(c), None, None) => !bad_range(c, c, spots),
                (None, Some(lo), Some(hi)) => !bad_range(lo, hi, spots),
                _ => false,
            };
            if !ok {
                out.push(format!(
                    "{at}: areas cần count, hoặc min ≤ max, từ 1 tới {spots} vùng"
                ));
            }
        }
    }
    for (what, r) in [("random", &k.random), ("fire", &k.fire)] {
        if let Some(r) = r {
            if bad_range(&r.min, &r.max, cells) {
                out.push(format!("{at}: {what} cần min ≤ max, từ 1 tới {cells} quân"));
            }
        }
    }
    for (what, x) in [("rows", &k.rows), ("cols", &k.cols)] {
        if let Some(x) = x {
            if bad_range(x, x, SIZE as u8) {
                out.push(format!("{at}: {what} phải trong 1..={SIZE}"));
            }
        }
    }
    if !k.usable() {
        out.push(format!("{at}: kỹ năng không có hiệu ứng nào"));
    }
}

/// Toàn bộ dữ liệu của `data/world.toml`, đã kiểm tra.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Catalog {
    pub start: Start,
    /// Túi đồ của nhân vật mới: `[mã vật phẩm, số lượng]`.
    #[serde(default)]
    pub start_items: Vec<(u32, u16)>,
    #[serde(default)]
    pub character: CharacterRules,
    #[serde(default = "default_elements", rename = "element")]
    pub elements: Vec<ElementDef>,
    /// Mốc EXP tích luỹ bắt đầu mỗi cấp (cấp 1 là 0), thêm một mốc chặn trên của cấp cao nhất. Bảng của game gốc
    /// (gói kết thúc trận, 249 cặp + cấp 1, 2). Không khai thì `100 × cấp²` mỗi cấp, tối đa cấp 150.
    #[serde(default)]
    pub level_exp: Vec<u64>,
    #[serde(default, rename = "item")]
    pub items: Vec<ItemDef>,
    #[serde(default, rename = "skill")]
    pub skills: Vec<SkillDef>,
    #[serde(default, rename = "map")]
    pub maps: Vec<MapDef>,
    #[serde(default, rename = "npc")]
    pub npcs: Vec<NpcDef>,
    #[serde(default, rename = "portal")]
    pub portals: Vec<PortalDef>,
    #[serde(default, rename = "mob")]
    pub mobs: Vec<MobDef>,
    #[serde(default, rename = "spawn")]
    pub spawns: Vec<SpawnDef>,
    #[serde(default)]
    pub battle: BattleRules,
    /// AI quái theo bậc cấp (bậc đầu có `max_level` ≥ cấp quái), và AI của boss.
    #[serde(default = "default_ai_tiers", rename = "ai_tier")]
    pub ai_tiers: Vec<AiTier>,
    #[serde(default = "default_ai_boss")]
    pub ai_boss: AiWeights,
    #[serde(default, rename = "quest")]
    pub quests: Vec<QuestDef>,
    /// Nhiệm vụ hằng ngày (`[daily]`, `daily.rs`).
    #[serde(default)]
    pub daily: crate::daily::DailyRules,
    /// Boss thế giới có máu chung (`[[world_boss]]`, `boss.rs`).
    #[serde(default, rename = "world_boss")]
    pub world_bosses: Vec<crate::boss::WorldBossDef>,
    /// Đồ rơi trên đất (`[ground]`) và bảng đồ rơi theo cấp quái (`[[drop_band]]`), `ground.rs`.
    #[serde(default)]
    pub ground: crate::ground::GroundRules,
    #[serde(default, rename = "drop_band")]
    pub drop_bands: Vec<crate::ground::DropBand>,
    /// Cửa hàng NPC có loại tiền riêng từng dòng (`[[shop]]`) và Đổi lượng (`[luong_exchange]`), `shops.rs`.
    #[serde(default, rename = "shop")]
    pub shops: Vec<crate::shops::ShopDef>,
    #[serde(default)]
    pub luong_exchange: crate::shops::ExchangeRules,
    /// Pháp sư: nâng cấp, luyện đá, tách đá, chuyển hoá (`[smith]`, `smith.rs`).
    #[serde(default)]
    pub smith: crate::smith::SmithRules,
}

/// Một bậc AI quái: quái cấp tới `max_level` (và trên bậc trước) chọn nước theo `ai`.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct AiTier {
    pub max_level: u16,
    pub ai: AiWeights,
}

fn ai(piece: [f64; 7], cascade: f64, extra_turn: f64, first_found: f64) -> AiWeights {
    AiWeights {
        piece,
        cascade,
        extra_turn,
        first_found,
    }
}

/// Trọng số fit trên 626.043 nước đổi viên của quái trong 78.625 trận của game gốc (`npm run mob-ai`,
/// docs/app/events/07-auto-battle.md#quái-khôn-theo-cấp-boss-khôn-nhất-2811): quái càng cao cấp càng khôn.
fn default_ai_tiers() -> Vec<AiTier> {
    let t = |max_level, a| AiTier { max_level, ai: a };
    vec![
        t(
            29,
            ai(
                [0.539, 0.429, 0.331, 0.234, 0.055, 0.033, 0.024],
                -0.048,
                1.47,
                1.045,
            ),
        ),
        t(
            46,
            ai(
                [0.582, 0.446, 0.282, 0.217, -0.055, -0.024, -0.053],
                -0.073,
                1.856,
                0.754,
            ),
        ),
        t(
            83,
            ai(
                [0.827, 0.641, 0.496, 0.362, 0.005, 0.002, 0.008],
                -0.085,
                2.385,
                0.965,
            ),
        ),
        t(
            u16::MAX,
            ai(
                [1.3, 0.988, 0.666, 0.497, 0.084, 0.103, 0.065],
                -0.104,
                3.695,
                1.211,
            ),
        ),
    ]
}

/// Boss của bản đồ ở mọi cấp khôn như nhau (khôn nhất).
fn default_ai_boss() -> AiWeights {
    ai(
        [1.558, 1.119, 0.766, 0.564, 0.028, 0.052, 0.045],
        -0.118,
        4.199,
        1.459,
    )
}

/// Ba hệ của game, khớp với 78 lần chụp chỉ số của 6 nhân vật (cllt.db). Tiềm năng khởi đầu suy từ chỉ số ở cấp
/// 2–3: Hỏa `[20, 10, 10, 10]`, Lôi `[10, 10, 20, 10]`, Thủy `[10, 20, 10, 10]`.
fn default_elements() -> Vec<ElementDef> {
    let base = ElementDef {
        id: 1,
        name: "Hỏa".into(),
        start: [20, 10, 10, 10],
        attack_stat: Potential::Power,
        attack_mul: 1.0,
        attack_power_mul: 0.0,
        attack_add: 0.0,
        hp_per_vitality: 6,
        accuracy_per_agility: 3.0,
        evasion_per_agility: 2.0,
        crit_agility_divisor: 8.0,
    };
    vec![
        base.clone(),
        ElementDef {
            id: 2,
            name: "Lôi".into(),
            start: [10, 10, 20, 10],
            attack_stat: Potential::Agility,
            attack_mul: 0.8,
            attack_power_mul: 0.15625,
            hp_per_vitality: 4,
            evasion_per_agility: 1.5,
            ..base.clone()
        },
        ElementDef {
            id: 4,
            name: "Thủy".into(),
            start: [10, 20, 10, 10],
            attack_stat: Potential::Inner,
            attack_mul: 1.3,
            hp_per_vitality: 5,
            accuracy_per_agility: 2.0,
            evasion_per_agility: 3.0,
            ..base
        },
    ]
}

/// File dữ liệu đi kèm mã nguồn; test và server không chỉ định file khác thì dùng file này.
pub const BUILTIN: &str = include_str!("../data/world.toml");
/// Thế giới mẫu cho test.
pub const SAMPLE: &str = include_str!("../tests/sample-world.toml");

impl Catalog {
    /// Đọc và kiểm tra. Lỗi trả về liệt kê hết chỗ sai, mỗi chỗ một dòng.
    pub fn parse(text: &str) -> Result<Self, String> {
        let cat: Catalog = toml::from_str(text).map_err(|e| format!("Sai cú pháp: {e}"))?;
        let problems = cat.problems();
        if problems.is_empty() {
            Ok(cat)
        } else {
            Err(problems.join("\n"))
        }
    }

    pub fn load(path: &str) -> Result<Self, String> {
        let text =
            std::fs::read_to_string(path).map_err(|e| format!("Không đọc được {path}: {e}"))?;
        Self::parse(&text).map_err(|e| format!("{path}:\n{e}"))
    }

    pub fn builtin() -> Self {
        Self::parse(BUILTIN).expect("data/world.toml đi kèm phải hợp lệ (có test kiểm tra)")
    }

    /// Thế giới mẫu nhỏ cho test (`tests/sample-world.toml`): bản đồ, NPC, quái, nhiệm vụ do project đặt, luật như
    /// `data/world.toml`. Test dựa vào nội dung cụ thể (Lợn Rừng, Trưởng Làng…) dùng bộ này để không đổi theo dữ
    /// liệu thật.
    pub fn sample() -> Self {
        Self::parse(SAMPLE).expect("tests/sample-world.toml phải hợp lệ")
    }

    pub fn quest(&self, id: u32) -> Option<&QuestDef> {
        self.quests.iter().find(|q| q.id == id)
    }

    pub fn npc(&self, id: u32) -> Option<&NpcDef> {
        self.npcs.iter().find(|n| n.id == id)
    }

    pub fn map(&self, id: u16) -> Option<&MapDef> {
        self.maps.iter().find(|m| m.id == id)
    }

    pub fn item(&self, id: u32) -> Option<&ItemDef> {
        self.items.iter().find(|i| i.id == id)
    }

    /// Tên hiện cho người chơi; mã không có trong dữ liệu thì "Vật phẩm #mã".
    pub fn item_name(&self, id: u32) -> String {
        self.item(id)
            .map_or_else(|| format!("Vật phẩm #{id}"), |i| i.name.clone())
    }

    /// Độ bền tối đa của vật phẩm `id`; 0 khi không có độ bền hay không có trong dữ liệu.
    pub fn max_durability(&self, id: u32) -> u32 {
        self.item(id).map_or(0, ItemDef::max_durability)
    }

    /// Số lượng tối đa một ô; mã không có thì 1.
    pub fn stack(&self, id: u32) -> u16 {
        self.item(id).map_or(1, |i| i.stack.max(1))
    }

    /// Cấp cao nhất: số mốc của `level_exp` trừ 1 (mốc cuối là chặn trên của cấp cao nhất); không khai thì 150.
    pub fn max_level(&self) -> u16 {
        if self.level_exp.len() >= 2 {
            (self.level_exp.len() - 1) as u16
        } else {
            150
        }
    }

    /// EXP cần để qua cấp `level` (từ 1): hiệu hai mốc liên tiếp; không khai `level_exp` thì `100 × cấp²`.
    pub fn exp_to_next(&self, level: u16) -> u64 {
        let l = level.clamp(1, self.max_level()) as usize;
        match self.level_exp.get(l) {
            Some(&to) => to - self.level_exp[l - 1],
            None => 100 * (l as u64) * (l as u64),
        }
    }

    pub fn element(&self, id: u8) -> Option<&ElementDef> {
        self.elements.iter().find(|e| e.id == id)
    }

    pub fn skill(&self, id: u32) -> Option<&SkillDef> {
        self.skills.iter().find(|k| k.id == id)
    }

    /// Trọng số AI của quái: `ai` nếu khai, không thì `ai_boss` hay bậc cấp.
    pub fn mob_ai<'a>(&'a self, m: &'a MobDef) -> &'a AiWeights {
        if let Some(a) = &m.ai {
            return a;
        }
        if m.boss {
            return &self.ai_boss;
        }
        self.ai_tiers
            .iter()
            .find(|t| m.level <= t.max_level)
            .or(self.ai_tiers.last())
            .map_or(&self.ai_boss, |t| &t.ai)
    }

    /// Kỹ năng quái dùng trong trận: `skills` nếu khai, không thì mọi kỹ năng cùng hệ (theo thứ tự trong dữ liệu).
    pub fn mob_skills(&self, m: &MobDef) -> Vec<&SkillDef> {
        match &m.skills {
            Some(ids) => ids.iter().filter_map(|&id| self.skill(id)).collect(),
            None => self
                .skills
                .iter()
                .filter(|k| k.element == m.element)
                .collect(),
        }
    }

    /// EXP gốc của quái: `exp` nếu khai, không thì theo cấp.
    pub fn mob_exp(&self, m: &MobDef) -> u64 {
        m.exp.unwrap_or_else(|| {
            let b = &self.battle;
            (b.mob_exp_mul * (m.level as f64).powf(b.mob_exp_pow)).round() as u64
        })
    }

    pub fn mob(&self, id: u32) -> Option<&MobDef> {
        self.mobs.iter().find(|m| m.id == id)
    }

    /// Cấu hình boss thế giới của spawn `id`, nếu spawn đó là boss có máu chung.
    pub fn world_boss(&self, spawn: u32) -> Option<&crate::boss::WorldBossDef> {
        self.world_bosses.iter().find(|b| b.spawn == spawn)
    }

    pub fn spawn(&self, id: u32) -> Option<&SpawnDef> {
        self.spawns.iter().find(|s| s.id == id)
    }

    pub fn portal(&self, id: u32) -> Option<&PortalDef> {
        self.portals.iter().find(|p| p.id == id)
    }

    pub fn map_name(&self, id: u16) -> String {
        self.map(id)
            .map_or_else(|| format!("bản đồ {id}"), |m| m.name.clone())
    }

    /// Điểm `(x, y)` có nằm trong bản đồ `map` không.
    pub fn inside(&self, map: u16, x: u16, y: u16) -> bool {
        self.map(map).is_some_and(|m| x < m.width && y < m.height)
    }

    /// Mã và số quá lớn: chỉ số tính từ chúng phải vừa cột database và không tràn khi cộng nhân.
    fn number_problems(&self, out: &mut Vec<String>) {
        let mut id = |at: String, v: u32| {
            if v > ID_MAX {
                out.push(format!("{at}: mã {v} lớn hơn {ID_MAX}"));
            }
        };
        self.items
            .iter()
            .for_each(|i| id(format!("vật phẩm {}", i.id), i.id));
        self.skills
            .iter()
            .for_each(|k| id(format!("kỹ năng {}", k.id), k.id));
        self.quests
            .iter()
            .for_each(|q| id(format!("nhiệm vụ {}", q.id), q.id));

        let mut values: Vec<(String, u64, u64)> = Vec::new();
        let mut v = |at: &str, what: &str, n: u32| {
            values.push((format!("{at}: {what}"), n as u64, VALUE_MAX as u64))
        };
        for it in &self.items {
            let at = format!("vật phẩm {}", it.id);
            if let Some(e) = &it.use_effect {
                v(&at, "use.hp", e.hp);
                v(&at, "use.mp", e.mp);
                v(&at, "use.exp_hours", e.exp_hours);
            }
            if let Some(e) = &it.equip {
                for (what, n) in [
                    ("equip.power", e.power),
                    ("equip.agility", e.agility),
                    ("equip.inner", e.inner),
                    ("equip.vitality", e.vitality),
                    ("equip.attack", e.attack),
                    ("equip.defense", e.defense),
                    ("equip.hp", e.hp),
                    ("equip.accuracy", e.accuracy),
                    ("equip.evasion", e.evasion),
                    ("equip.crit", e.crit),
                    ("equip.level", e.level as u32),
                    ("equip.durability", e.durability),
                ] {
                    v(&at, what, n);
                }
            }
        }
        for k in &self.skills {
            let at = format!("kỹ năng {}", k.id);
            for (what, n) in [
                ("points", &k.points),
                ("mp", &k.mp),
                ("damage", &k.damage),
                ("heal", &k.heal),
                ("heal_percent", &k.heal_percent),
            ] {
                v(&at, what, n.values().into_iter().max().unwrap_or(0));
            }
        }
        for m in &self.mobs {
            let at = format!("quái {}", m.id);
            v(&at, "hp", m.hp);
            v(&at, "attack", m.attack);
            v(&at, "defense", m.defense);
            v(&at, "crit", m.crit);
            v(&at, "|accuracy|", m.accuracy.unsigned_abs());
            v(&at, "|evasion|", m.evasion.unsigned_abs());
        }
        let r = &self.character;
        for (what, n) in [
            ("points_per_level", r.points_per_level),
            ("skill_points_per_level", r.skill_points_per_level),
            ("vitality_per_level", r.vitality_per_level),
            ("mp_max", r.mp_max),
        ] {
            v("character", what, n);
        }
        for e in &self.elements {
            v(
                &format!("hệ {}", e.id),
                "hp_per_vitality",
                e.hp_per_vitality,
            );
        }
        let b = &self.battle;
        v("battle", "rage_full", b.rage_full);
        let mut x = |at: String, n: u64| values.push((at, n, XU_MAX));
        for it in &self.items {
            x(format!("vật phẩm {}: price", it.id), it.price);
            x(format!("vật phẩm {}: sell", it.id), it.sell);
        }
        for m in &self.mobs {
            x(format!("quái {}: exp", m.id), m.exp.unwrap_or(0));
            x(format!("quái {}: xu", m.id), m.xu);
        }
        for q in &self.quests {
            x(format!("nhiệm vụ {}: reward.exp", q.id), q.reward.exp);
            x(format!("nhiệm vụ {}: reward.xu", q.id), q.reward.xu);
        }
        x("battle: exp_per_drop".into(), b.exp_per_drop);
        x("battle: exp_per_star".into(), b.exp_per_star);
        x("battle: xu_per_gold".into(), b.xu_per_gold);
        for (at, n, max) in values {
            if n > max {
                out.push(format!("{at} = {n} lớn hơn {max}"));
            }
        }

        // Hệ số thực: hữu hạn, không âm, không quá VALUE_MAX.
        let mut floats: Vec<(String, f64)> = Vec::new();
        let r = &self.character;
        for (what, n) in [
            ("defense_per_agility", r.defense_per_agility),
            ("crit_base", r.crit_base),
            ("heart_per_vitality", r.heart_per_vitality),
            ("yin_per_sqrt_inner", r.yin_per_sqrt_inner),
            ("peach_base", r.peach_base),
            ("peach_per_power", r.peach_per_power),
        ] {
            floats.push((format!("character: {what}"), n));
        }
        for e in &self.elements {
            for (what, n) in [
                ("attack_mul", e.attack_mul),
                ("attack_power_mul", e.attack_power_mul),
                ("attack_add", e.attack_add),
                ("accuracy_per_agility", e.accuracy_per_agility),
                ("evasion_per_agility", e.evasion_per_agility),
                ("crit_agility_divisor", e.crit_agility_divisor),
            ] {
                floats.push((format!("hệ {}: {what}", e.id), n));
            }
        }
        for m in &self.mobs {
            for (what, n) in [("heart", m.heart), ("yin", m.yin), ("peach", m.peach)] {
                floats.push((format!("quái {}: {what}", m.id), n));
            }
        }
        let b = &self.battle;
        for (what, n) in [
            ("level_gap", b.level_gap),
            ("defense_k", b.defense_k),
            ("miss_scale", b.miss_scale),
            ("crit_multiplier", b.crit_multiplier),
            ("mob_exp_mul", b.mob_exp_mul),
            ("mob_exp_pow", b.mob_exp_pow),
            ("exp_gap_penalty", b.exp_gap_penalty),
            ("exp_gap_bonus", b.exp_gap_bonus),
            ("lose_exp_mul", b.lose_exp_mul),
            ("lose_exp_pow", b.lose_exp_pow),
            ("mob_skill_chance", b.mob_skill_chance),
            ("wear_skill_chance", b.wear_skill_chance),
            ("wear_hit_chance", b.wear_hit_chance),
        ] {
            floats.push((format!("battle: {what}"), n));
        }
        for (at, n) in floats {
            if !(0.0..=VALUE_MAX as f64).contains(&n) {
                out.push(format!("{at} = {n} phải trong 0..={VALUE_MAX}"));
            }
        }
        for e in &self.elements {
            if e.crit_agility_divisor <= 0.0 {
                out.push(format!("hệ {}: crit_agility_divisor phải lớn hơn 0", e.id));
            }
        }
        if b.defense_k <= 0.0 || b.miss_scale <= 0.0 {
            out.push("battle: defense_k và miss_scale phải lớn hơn 0".into());
        }
    }

    /// Mọi chỗ sai của dữ liệu.
    fn problems(&self) -> Vec<String> {
        let mut out = Vec::new();
        let max_level = self.max_level();
        let e = &self.level_exp;
        if !e.is_empty() && (e.len() < 2 || e[0] != 0 || e.windows(2).any(|w| w[0] >= w[1])) {
            out.push("level_exp: phải bắt đầu bằng 0, tăng dần, ít nhất 2 mốc".into());
        }
        if e.len() > u16::MAX as usize || e.last().is_some_and(|&v| v > XU_MAX) {
            out.push(format!(
                "level_exp: tối đa {} mốc, mỗi mốc tối đa {XU_MAX}",
                u16::MAX
            ));
        }
        duplicates(&mut out, "bản đồ", self.maps.iter().map(|m| m.id as u32));
        duplicates(&mut out, "NPC", self.npcs.iter().map(|n| n.id));
        duplicates(&mut out, "cổng", self.portals.iter().map(|p| p.id));
        duplicates(&mut out, "quái", self.mobs.iter().map(|m| m.id));
        duplicates(&mut out, "spawn", self.spawns.iter().map(|s| s.id));
        duplicates(&mut out, "nhiệm vụ", self.quests.iter().map(|q| q.id));
        let npcs: HashSet<u32> = self.npcs.iter().map(|n| n.id).collect();
        let mobs: HashSet<u32> = self.mobs.iter().map(|m| m.id).collect();
        let quests: HashSet<u32> = self.quests.iter().map(|q| q.id).collect();
        let item_ok = |id: u32| self.item(id).is_some();
        let place = |out: &mut Vec<String>, at: &str, map: u16, x: u16, y: u16| match self.map(map)
        {
            None => out.push(format!("{at}: bản đồ {map} không có")),
            Some(m) if x >= m.width || y >= m.height => out.push(format!(
                "{at}: ({x}, {y}) nằm ngoài bản đồ {map} ({} × {})",
                m.width, m.height
            )),
            Some(_) => {}
        };

        let long = |out: &mut Vec<String>, at: &str, what: &str, text: &str, max: usize| {
            let n = text.chars().count();
            if n > max {
                out.push(format!("{at}: {what} dài {n} ký tự, tối đa {max}"));
            }
        };
        duplicates(&mut out, "vật phẩm", self.items.iter().map(|i| i.id));
        for it in &self.items {
            let at = format!("vật phẩm {}", it.id);
            long(&mut out, &at, "tên", &it.name, NAME_MAX);
            if it.stack == 0 {
                out.push(format!("{at}: stack phải lớn hơn 0"));
            }
            if it.use_effect.is_some() && it.equip.is_some() {
                out.push(format!("{at}: không thể vừa dùng được vừa mặc được"));
            }
            if let Some(e) = &it.use_effect {
                if e.hp == 0 && e.hp_percent == 0 && e.mp == 0 && e.exp_hours == 0 {
                    out.push(format!("{at}: use không có công dụng nào"));
                }
                if e.hp_percent > 100 {
                    out.push(format!("{at}: use.hp_percent phải trong 0..=100"));
                }
                // x2 EXP chỉ bật ngoài trận: món vừa hồi máu, nội lực vừa x2 EXP mà dùng trong trận thì mất phần x2.
                if e.exp_hours > 0 && (e.hp > 0 || e.hp_percent > 0 || e.mp > 0) {
                    out.push(format!(
                        "{at}: use.exp_hours không đi cùng hp, hp_percent, mp"
                    ));
                }
            }
            if it.repair && (it.equip.is_some() || it.use_effect.is_some()) {
                out.push(format!(
                    "{at}: búa sửa đồ (repair) không thể mặc hay dùng được"
                ));
            }
            if crate::wallet::Currency::of_item(it.id).is_some() {
                out.push(format!(
                    "{at}: mã 40–42 dành cho Xu, Xu khóa, Lượng trong thư và đồ trên đất"
                ));
            }
            if it.stone > STONE_MAX {
                out.push(format!("{at}: stone phải trong 0..={STONE_MAX}"));
            }
            if it.stone > 0 && (it.equip.is_some() || it.use_effect.is_some() || it.repair) {
                out.push(format!("{at}: đá (stone) không thể mặc, dùng hay sửa đồ"));
            }
            if it.equip.is_some() && it.stack != 1 {
                out.push(format!("{at}: trang bị phải có stack = 1"));
            }
            if it.sell > it.price && it.price > 0 {
                out.push(format!(
                    "{at}: giá bán lại ({}) cao hơn giá mua ({})",
                    it.sell, it.price
                ));
            }
        }
        if self.start_items.len() > BAG_CAPACITY as usize {
            out.push(format!("start_items: quá {BAG_CAPACITY} ô"));
        }
        for &(item, qty) in &self.start_items {
            match self.item(item) {
                None => out.push(format!("start_items: vật phẩm {item} không có")),
                Some(it) if qty == 0 || qty > it.stack.max(1) => out.push(format!(
                    "start_items: vật phẩm {item} số lượng {qty} ngoài 1..={}",
                    it.stack
                )),
                Some(_) => {}
            }
        }
        for n in &self.npcs {
            for &item in &n.shop {
                match self.item(item) {
                    None => out.push(format!(
                        "NPC {}: cửa hàng bán vật phẩm {item} không có",
                        n.id
                    )),
                    Some(it) if it.price == 0 => out.push(format!(
                        "NPC {}: cửa hàng bán vật phẩm {item} nhưng vật phẩm chưa có giá",
                        n.id
                    )),
                    Some(_) => {}
                }
            }
        }
        // Bản đồ có không, điểm có nằm trong không.
        duplicates(&mut out, "hệ", self.elements.iter().map(|e| e.id as u32));
        for id in characters::ELEMENT_IDS {
            if self.element(id).is_none() {
                out.push(format!(
                    "thiếu [[element]] id = {id} (tạo nhân vật chọn được hệ này)"
                ));
            }
        }
        for e in &self.elements {
            if !characters::ELEMENT_IDS.contains(&e.id) {
                out.push(format!(
                    "hệ {}: chỉ có hệ {:?}",
                    e.id,
                    characters::ELEMENT_IDS
                ));
            }
            long(&mut out, &format!("hệ {}", e.id), "tên", &e.name, NAME_MAX);
        }
        let element_ok = |id: u8| id == 0 || self.element(id).is_some();
        duplicates(&mut out, "kỹ năng", self.skills.iter().map(|k| k.id));
        for k in &self.skills {
            let at = format!("kỹ năng {}", k.id);
            long(&mut out, &at, "tên", &k.name, NAME_MAX);
            if !element_ok(k.element) {
                out.push(format!("{at}: hệ {} không có", k.element));
            }
            skill_problems(&mut out, &at, k, max_level);
            if let Some(r) = k.requires {
                match self.skill(r) {
                    None => out.push(format!("{at}: kỹ năng học trước {r} không có")),
                    Some(q) if q.element != k.element => {
                        out.push(format!("{at}: kỹ năng học trước {r} khác hệ"))
                    }
                    _ => {}
                }
                // Chuỗi học trước không được quay vòng.
                let mut cur = Some(r);
                for _ in 0..=self.skills.len() {
                    cur = cur.and_then(|id| self.skill(id)).and_then(|q| q.requires);
                    if cur == Some(k.id) {
                        out.push(format!("{at}: kỹ năng học trước quay vòng"));
                        break;
                    }
                }
            }
        }
        for m in &self.maps {
            if m.width < TILE || m.height < TILE {
                out.push(format!("bản đồ {}: nhỏ hơn một ô ({TILE} × {TILE})", m.id));
            }
            long(
                &mut out,
                &format!("bản đồ {}", m.id),
                "tên",
                &m.name,
                NAME_MAX,
            );
        }
        for n in &self.npcs {
            long(&mut out, &format!("NPC {}", n.id), "tên", &n.name, NAME_MAX);
        }
        for p in &self.portals {
            long(
                &mut out,
                &format!("cổng {}", p.id),
                "tên",
                &p.name,
                NAME_MAX,
            );
        }
        for m in &self.mobs {
            let at = format!("quái {}", m.id);
            long(&mut out, &at, "tên", &m.name, NAME_MAX);
            if m.level == 0 || m.level > max_level {
                out.push(format!("{at}: cấp {} ngoài 1..={max_level}", m.level));
            }
            if m.hp == 0 {
                out.push(format!("{at}: hp phải lớn hơn 0"));
            }
            if !element_ok(m.element) {
                out.push(format!("{at}: hệ {} không có", m.element));
            }
            if m.drops.len() > REWARD_ITEMS_MAX {
                out.push(format!("{at}: quá {REWARD_ITEMS_MAX} loại đồ rơi"));
            }
            for &k in m.skills.iter().flatten() {
                if self.skill(k).is_none() {
                    out.push(format!("{at}: kỹ năng {k} không có"));
                }
            }
            for d in &m.drops {
                if !item_ok(d.item) {
                    out.push(format!("{at}: đồ rơi vật phẩm {} không có", d.item));
                }
                if d.qty == 0 {
                    out.push(format!("{at}: đồ rơi vật phẩm {} số lượng 0", d.item));
                }
                if !(0.0..=1.0).contains(&d.chance) {
                    out.push(format!(
                        "{at}: đồ rơi vật phẩm {} chance {} ngoài 0..1",
                        d.item, d.chance
                    ));
                }
            }
        }
        for sp in &self.spawns {
            let at = format!("spawn {}", sp.id);
            if self.mob(sp.mob).is_none() {
                out.push(format!("{at}: quái {} không có", sp.mob));
            }
            place(&mut out, &at, sp.map, sp.x, sp.y);
        }
        self.number_problems(&mut out);
        if self.ai_tiers.is_empty()
            || self
                .ai_tiers
                .windows(2)
                .any(|w| w[0].max_level >= w[1].max_level)
        {
            out.push("ai_tier: phải có ít nhất một bậc, max_level tăng dần".into());
        }
        let finite = |a: &AiWeights| {
            a.piece.iter().all(|v| v.is_finite())
                && [a.cascade, a.extra_turn, a.first_found]
                    .iter()
                    .all(|v| v.is_finite())
        };
        if !self.ai_tiers.iter().all(|t| finite(&t.ai))
            || !finite(&self.ai_boss)
            || !self.mobs.iter().all(|m| m.ai.as_ref().is_none_or(finite))
        {
            out.push("ai: trọng số phải là số hữu hạn".into());
        }
        let b = &self.battle;
        if b.turn_secs == 0 {
            out.push("battle: turn_secs phải lớn hơn 0".into());
        }
        if b.rage_full == 0 {
            out.push("battle: rage_full phải lớn hơn 0".into());
        }
        if b.lose_hp_percent == 0 || b.lose_hp_percent > 100 {
            out.push("battle: lose_hp_percent phải trong 1..=100".into());
        }
        if b.mob_skill_chance > 1.0 {
            out.push("battle: mob_skill_chance phải trong 0..=1".into());
        }
        if b.wear_skill_chance > 1.0 || b.wear_hit_chance > 1.0 {
            out.push("battle: wear_skill_chance, wear_hit_chance phải trong 0..=1".into());
        }
        if b.mob_skill_level == 0 {
            out.push("battle: mob_skill_level phải lớn hơn 0".into());
        }
        let s = self.start;
        place(&mut out, "start", s.map, s.x, s.y);
        for n in &self.npcs {
            place(&mut out, &format!("NPC {}", n.id), n.map, n.x, n.y);
        }
        for p in &self.portals {
            let at = format!("cổng {}", p.id);
            place(&mut out, &at, p.map, p.x, p.y);
            place(
                &mut out,
                &format!("{at}, chỗ đến"),
                p.to_map,
                p.to_x,
                p.to_y,
            );
            if p.min_level > max_level {
                out.push(format!("{at}: min_level {} quá cấp tối đa", p.min_level));
            }
        }
        for q in &self.quests {
            let at = format!("nhiệm vụ {}", q.id);
            if q.name.trim().is_empty() {
                out.push(format!("{at}: thiếu tên"));
            }
            if !npcs.contains(&q.giver) {
                out.push(format!("{at}: NPC giao nhiệm vụ {} không có", q.giver));
            }
            match q.requires.quest {
                Some(r) if r == q.id => out.push(format!("{at}: yêu cầu chính nó")),
                Some(r) if !quests.contains(&r) => {
                    out.push(format!("{at}: nhiệm vụ yêu cầu {r} không có"))
                }
                _ => {}
            }
            if q.steps.is_empty() {
                out.push(format!("{at}: không có bước nào"));
            }
            if q.steps.len() > STEPS_MAX {
                out.push(format!("{at}: quá {STEPS_MAX} bước"));
            }
            let r = &q.reward;
            let most = r.items.len().max(r.female.as_ref().map_or(0, |f| f.len()))
                + !r.one_of.is_empty() as usize;
            if most > REWARD_ITEMS_MAX || r.one_of.len() > REWARD_ITEMS_MAX {
                out.push(format!("{at}: quá {REWARD_ITEMS_MAX} vật phẩm thưởng"));
            }
            long(&mut out, &at, "tên", &q.name, NAME_MAX);
            long(&mut out, &at, "mô tả", &q.description, DESCRIPTION_MAX);
            for (i, step) in q.steps.iter().enumerate() {
                let at = format!("{at}, bước {}", i + 1);
                if step.text().trim().is_empty() {
                    out.push(format!("{at}: thiếu text"));
                }
                long(&mut out, &at, "text", step.text(), TEXT_MAX);
                if let Some(say) = step.say() {
                    long(&mut out, &at, "say", say, TEXT_MAX);
                }
                match step {
                    Step::Level { level, .. } => {
                        if *level == 0 || *level > max_level {
                            out.push(format!("{at}: cấp {level} ngoài 1..={max_level}"));
                        }
                    }
                    Step::Talk { npc, .. } => {
                        if !npcs.contains(npc) {
                            out.push(format!("{at}: NPC {npc} không có"));
                        }
                    }
                    Step::Give {
                        npc, item, count, ..
                    } => {
                        if !npcs.contains(npc) {
                            out.push(format!("{at}: NPC {npc} không có"));
                        }
                        if !item_ok(*item) {
                            out.push(format!("{at}: vật phẩm {item} không có"));
                        }
                        if *count == 0 {
                            out.push(format!("{at}: count phải lớn hơn 0"));
                        }
                    }
                    Step::Kill { mob, count, .. } => {
                        if !mobs.contains(mob) {
                            out.push(format!("{at}: quái {mob} không có"));
                        }
                        if *count == 0 {
                            out.push(format!("{at}: count phải lớn hơn 0"));
                        }
                    }
                    Step::Reach { map, .. } => {
                        if self.map(*map).is_none() {
                            out.push(format!("{at}: bản đồ {map} không có"));
                        }
                    }
                    Step::Stat { .. } | Step::Skill { .. } => {}
                    Step::Damage { mob, amount, .. } => {
                        if !mobs.contains(mob) {
                            out.push(format!("{at}: quái {mob} không có"));
                        }
                        if *amount == 0 {
                            out.push(format!("{at}: amount phải lớn hơn 0"));
                        }
                    }
                    Step::Duel { npc, mob, .. } => {
                        if !npcs.contains(npc) {
                            out.push(format!("{at}: NPC {npc} không có"));
                        }
                        if !mobs.contains(mob) {
                            out.push(format!("{at}: quái {mob} không có"));
                        }
                        // Thắng quái này ở đâu cũng tính là thắng tỷ thí (và ngược lại tính vào bước diệt quái),
                        // nên quái tỷ thí không được đứng trên bản đồ.
                        if let Some(sp) = self.spawns.iter().find(|sp| sp.mob == *mob) {
                            out.push(format!(
                                "{at}: quái tỷ thí {mob} không được có trên bản đồ (spawn {})",
                                sp.id
                            ));
                        }
                    }
                }
            }
            for &(item, qty) in q.reward.all_items() {
                if !item_ok(item) {
                    out.push(format!("{at}: phần thưởng vật phẩm {item} không có"));
                }
                if qty == 0 {
                    out.push(format!("{at}: phần thưởng vật phẩm {item} số lượng 0"));
                }
            }
        }
        // Yêu cầu nối thành vòng (1 cần 2, 2 cần 1) thì không ai nhận được nhiệm vụ nào trong vòng.
        let needs: HashMap<u32, u32> = self
            .quests
            .iter()
            .filter_map(|q| Some((q.id, q.requires.quest?)))
            .collect();
        let mut reported = HashSet::new();
        for q in &self.quests {
            let mut seen = vec![q.id];
            let mut at = q.id;
            while let Some(&next) = needs.get(&at) {
                if let Some(i) = seen.iter().position(|&s| s == next) {
                    let cycle = &seen[i..];
                    if cycle.iter().all(|c| reported.insert(*c)) {
                        let names: Vec<String> = cycle.iter().map(|c| c.to_string()).collect();
                        out.push(format!(
                            "nhiệm vụ {} yêu cầu nhau thành vòng",
                            names.join(" → ")
                        ));
                    }
                    break;
                }
                seen.push(next);
                at = next;
            }
        }
        crate::daily::problems(self, &mut out);
        crate::boss::problems(self, &mut out);
        crate::ground::problems(self, &mut out);
        crate::shops::problems(self, &mut out);
        crate::smith::problems(self, &mut out);
        out
    }
}

fn duplicates(out: &mut Vec<String>, what: &str, ids: impl Iterator<Item = u32>) {
    let mut seen = HashSet::new();
    for id in ids {
        if !seen.insert(id) {
            out.push(format!("{what} {id}: mã bị trùng"));
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_bundled_data_is_valid() {
        // Thế giới thật: 13 bản đồ của game gốc (M1 Làng Thanh Khê … M14 Huyền Hồ) với nhiệm vụ chính 2–45.
        let cat = Catalog::parse(BUILTIN).unwrap();
        assert_eq!(cat.maps.len(), 13);
        assert_eq!(
            cat.maps[..2]
                .iter()
                .map(|m| (m.id, m.name.as_str(), m.width, m.height))
                .collect::<Vec<_>>(),
            [
                (1, "Làng Thanh Khê", 4992, 736),
                (2, "Trại Vân Sơn", 2880, 1120)
            ]
        );
        assert_eq!(
            cat.quests.iter().map(|q| q.id).collect::<Vec<_>>(),
            (2..=45).collect::<Vec<_>>()
        );
        assert!(cat.inside(cat.start.map, cat.start.x, cat.start.y));
        assert!(cat.spawns.iter().all(|s| cat.inside(s.map, s.x, s.y)));
        // Bộ mẫu cho test cũng hợp lệ.
        assert_eq!(Catalog::sample().quests.len(), 3);
    }

    #[test]
    fn the_exp_table_is_the_original_games() {
        let cat = Catalog::builtin();
        assert_eq!(cat.max_level(), 251);
        // Cấp 1: 0 → 50, cấp 3: 150 → 300, cấp 21: 13841 → 15882 (hồ sơ nhân vật trong game gốc).
        assert_eq!(
            (cat.exp_to_next(1), cat.exp_to_next(3), cat.exp_to_next(21)),
            (50, 150, 2041)
        );
        assert_eq!(cat.exp_to_next(0), 50);
        // Không khai bảng thì 100 × cấp², tối đa cấp 150.
        let mut plain = cat.clone();
        plain.level_exp.clear();
        assert_eq!((plain.max_level(), plain.exp_to_next(10)), (150, 10_000));
    }

    #[test]
    fn mobs_get_smarter_with_level_and_bosses_are_smartest() {
        let cat = Catalog::builtin();
        let mut m = cat.mob(1).unwrap().clone();
        let sword = |m: &MobDef| cat.mob_ai(m).piece[0];
        let mut last = 0.0;
        for level in [1, 40, 60, 120] {
            m.level = level;
            assert!(sword(&m) > last, "cấp {level}");
            last = sword(&m);
        }
        m.boss = true;
        assert_eq!(cat.mob_ai(&m), &cat.ai_boss);
        assert!(cat.ai_boss.extra_turn > cat.ai_tiers[3].ai.extra_turn);
        m.ai = Some(AiWeights::default());
        assert_eq!(
            cat.mob_ai(&m),
            &AiWeights::default(),
            "ai khai trong dữ liệu thì dùng"
        );
    }

    #[test]
    fn near_uses_straight_line_distance() {
        assert!(near(0, 0, 96, 0, TALK_RANGE));
        assert!(!near(0, 0, 97, 0, TALK_RANGE));
        assert!(near(100, 100, 160, 180, 100)); // 60, 80 → 100
        assert!(!near(100, 100, 161, 180, 100));
    }

    /// Cả 27 kỹ năng × 20 cấp khớp gói `s2c/30` của game gốc (`data/skills.json` ở gốc repo): học trước, điểm, cấp
    /// nhân vật, nội lực, và câu mô tả sinh lại đúng từng chữ.
    #[test]
    fn skills_are_the_original_games() {
        let cat = Catalog::builtin();
        let text =
            std::fs::read_to_string(concat!(env!("CARGO_MANIFEST_DIR"), "/../data/skills.json"))
                .unwrap();
        let json: serde_json::Value = serde_json::from_str(&text).unwrap();
        let mut levels = 0;
        for (el, tree) in json["trees"].as_object().unwrap() {
            for s in tree.as_array().unwrap() {
                let id = s["id"].as_u64().unwrap() as u32;
                let k = cat
                    .skill(id)
                    .unwrap_or_else(|| panic!("thiếu kỹ năng {id}"));
                assert_eq!(k.name, s["name"].as_str().unwrap());
                assert_eq!(k.element.to_string(), *el);
                let pre = s["prerequisite"].as_i64().unwrap();
                assert_eq!(k.requires, (pre >= 0).then_some(pre as u32), "{id}");
                let lv = s["levels"].as_array().unwrap();
                assert_eq!(k.max_level as usize, lv.len());
                for l in lv {
                    let n = l["level"].as_u64().unwrap() as u8;
                    assert_eq!(k.points.at(n) as u64, l["cost"].as_u64().unwrap());
                    assert_eq!(k.level.at(n) as u64, l["requiredLevel"].as_u64().unwrap());
                    assert_eq!(k.mp.at(n) as u64, l["mana"].as_u64().unwrap());
                    assert_eq!(
                        k.describe(n),
                        l["description"].as_str().unwrap(),
                        "{id} cấp {n}"
                    );
                    levels += 1;
                }
            }
        }
        assert_eq!((cat.skills.len(), levels), (27, 540));
        // Cả 27 kỹ năng dùng được trong trận, kể cả 4 kỹ năng chỉ tăng chỉ số hay trừ nội lực.
        let not_yet: Vec<u32> = cat
            .skills
            .iter()
            .filter(|k| !k.usable())
            .map(|k| k.id)
            .collect();
        assert!(not_yet.is_empty(), "{not_yet:?}");
        for id in [1002, 2001, 2002, 4002] {
            let k = cat.skill(id).unwrap();
            assert!(k.usable() && (k.buff.is_some() || k.sap.is_some()), "{id}");
        }
    }

    #[test]
    fn bad_data_lists_every_problem() {
        let text = r#"
            start = { map = 1, x = 900, y = 10 }
            [[map]]
            id = 1
            name = "A"
            width = 800
            height = 600
            [[npc]]
            id = 1
            name = "N"
            map = 9
            x = 0
            y = 0
            [[npc]]
            id = 2
            name = "M"
            map = 1
            x = 10
            y = 600
            [[mob]]
            id = 4
            name = "Q"
            level = 0
            hp = 0
            attack = 1
            skills = [12]
            drops = [{ item = 77, qty = 1, chance = 1.5 }]
            [[spawn]]
            id = 1
            mob = 9
            map = 1
            x = 5000
            y = 0
            [[portal]]
            id = 1
            name = "Cổng"
            map = 1
            x = 10
            y = 10
            to_map = 5
            to_x = 0
            to_y = 0
            [[quest]]
            id = 1
            name = "Một"
            giver = 7
            requires = { quest = 2 }
            steps = [ { kind = "talk", npc = 5, text = "x" }, { kind = "give", npc = 1, item = 99, count = 0, text = "y" } ]
            reward = { items = [[42, 1]] }
            [[quest]]
            id = 2
            name = "Hai"
            giver = 1
            requires = { quest = 1 }
            steps = [ { kind = "kill", mob = 3, count = 1, text = "z" } ]
        "#;
        let err = Catalog::parse(text).unwrap_err();
        for want in [
            "start: (900, 10) nằm ngoài bản đồ 1 (800 × 600)",
            "NPC 1: bản đồ 9 không có",
            "NPC 2: (10, 600) nằm ngoài bản đồ 1 (800 × 600)",
            "cổng 1, chỗ đến: bản đồ 5 không có",
            "nhiệm vụ 1: NPC giao nhiệm vụ 7 không có",
            "nhiệm vụ 1, bước 1: NPC 5 không có",
            "nhiệm vụ 1, bước 2: vật phẩm 99 không có",
            "nhiệm vụ 1, bước 2: count phải lớn hơn 0",
            "nhiệm vụ 1: phần thưởng vật phẩm 42 không có",
            "nhiệm vụ 2, bước 1: quái 3 không có",
            "nhiệm vụ 1 → 2 yêu cầu nhau thành vòng",
            "quái 4: cấp 0 ngoài 1..=150",
            "quái 4: hp phải lớn hơn 0",
            "quái 4: đồ rơi vật phẩm 77 không có",
            "quái 4: kỹ năng 12 không có",
            "quái 4: đồ rơi vật phẩm 77 chance 1.5 ngoài 0..1",
            "spawn 1: quái 9 không có",
            "spawn 1: (5000, 0) nằm ngoài bản đồ 1 (800 × 600)",
        ] {
            assert!(err.contains(want), "thiếu \"{want}\" trong:\n{err}");
        }
        let long_name = format!(
            "start = {{ map = 1, x = 0, y = 0 }}\n[[map]]\nid = 1\nname = \"{}\"\nwidth = 64\nheight = 64",
            "a".repeat(NAME_MAX + 1)
        );
        assert_eq!(
            Catalog::parse(&long_name).unwrap_err(),
            "bản đồ 1: tên dài 101 ký tự, tối đa 100"
        );
        assert!(Catalog::parse("[[quest]]\nid = 1\nkhongco = 2")
            .unwrap_err()
            .starts_with("Sai cú pháp"));
    }

    /// Vật phẩm của game gốc trong dữ liệu đi kèm, và kiểm tra các trường mới của vật phẩm.
    #[test]
    fn items_with_durability_percent_heal_exp_x2_and_hammers() {
        let cat = Catalog::builtin();
        let hoan = cat.item(0).unwrap();
        assert_eq!(hoan.name, "Hoàn Linh Dược");
        assert_eq!(
            hoan.use_effect.as_ref().unwrap().heal(145),
            36,
            "A1, P5: +36 ở 145"
        );
        assert_eq!(
            hoan.use_effect.as_ref().unwrap().heal(682),
            170,
            "F3: +170 ở 682"
        );
        assert_eq!(
            cat.item(7).unwrap().use_effect.as_ref().unwrap().exp_hours,
            24
        );
        assert!(cat.item(10002).unwrap().repair);
        assert_eq!(
            cat.max_durability(48),
            60,
            "Nón Lá: độ bền 60 như data/items.json"
        );
        assert_eq!(cat.max_durability(1), 0);

        let text = r#"
            start = { map = 1, x = 0, y = 0 }
            [[map]]
            id = 1
            name = "A"
            width = 64
            height = 64
            [[item]]
            id = 1
            name = "Rỗng"
            use = {}
            [[item]]
            id = 2
            name = "Quá tay"
            use = { hp_percent = 101 }
            [[item]]
            id = 3
            name = "Búa lạ"
            repair = true
            equip = { slot = "weapon" }
            [battle]
            wear_hit_chance = 1.5
        "#;
        let err = Catalog::parse(text).unwrap_err();
        for want in [
            "vật phẩm 1: use không có công dụng nào",
            "vật phẩm 2: use.hp_percent phải trong 0..=100",
            "vật phẩm 3: búa sửa đồ (repair) không thể mặc hay dùng được",
            "battle: wear_skill_chance, wear_hit_chance phải trong 0..=1",
        ] {
            assert!(err.contains(want), "thiếu \"{want}\" trong:\n{err}");
        }
    }

    #[test]
    fn numbers_too_big_for_the_database_are_rejected() {
        let text = r#"
            start = { map = 1, x = 0, y = 0 }
            [character]
            mp_max = 2000000
            [battle]
            xu_per_gold = 2000000000000
            [[map]]
            id = 1
            name = "A"
            width = 64
            height = 64
            [[item]]
            id = 3000000000
            name = "Kiếm"
            price = 2000000000000
            equip = { slot = "weapon", attack = 1000001 }
            [[mob]]
            id = 1
            name = "Q"
            level = 1
            hp = 1000001
            attack = 1
        "#;
        let err = Catalog::parse(text).unwrap_err();
        for want in [
            "vật phẩm 3000000000: mã 3000000000 lớn hơn 2147483647",
            "vật phẩm 3000000000: equip.attack = 1000001 lớn hơn 1000000",
            "vật phẩm 3000000000: price = 2000000000000 lớn hơn 1000000000000",
            "quái 1: hp = 1000001 lớn hơn 1000000",
            "character: mp_max = 2000000 lớn hơn 1000000",
            "battle: xu_per_gold = 2000000000000 lớn hơn 1000000000000",
        ] {
            assert!(err.contains(want), "thiếu \"{want}\" trong:\n{err}");
        }
    }
}
