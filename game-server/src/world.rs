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
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize)]
#[serde(rename_all = "snake_case")]
pub enum EquipSlot {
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

/// Công dụng khi dùng (bình máu, bình nội lực).
#[derive(Debug, Clone, Default, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct UseEffect {
    #[serde(default)]
    pub hp: u32,
    #[serde(default)]
    pub mp: u32,
}

/// Trang bị: ô mặc, cấp tối thiểu, chỉ số cộng thêm.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct EquipDef {
    pub slot: EquipSlot,
    #[serde(default)]
    pub level: u16,
    #[serde(default)]
    pub attack: u32,
    #[serde(default)]
    pub defense: u32,
    #[serde(default)]
    pub hp: u32,
    #[serde(default)]
    pub mp: u32,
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
}

fn one() -> u16 {
    1
}

/// Kỹ năng: dùng trong trận ở lượt của mình, tốn nội lực, mất lượt. Hiệu quả ở cấp kỹ năng `k`:
/// sát thương `damage + damage_per_level × (k − 1)` (không bị phòng thủ trừ), hồi `heal + heal_per_level × (k − 1)`.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct SkillDef {
    pub id: u32,
    pub name: String,
    /// Hệ học được: 1 Hỏa, 2 Lôi, 4 Thủy; 0 là hệ nào cũng học được.
    #[serde(default)]
    pub element: u8,
    /// Cấp nhân vật tối thiểu để học.
    #[serde(default = "one_u16")]
    pub level: u16,
    #[serde(default = "five")]
    pub max_level: u8,
    /// Nội lực tốn mỗi lần dùng.
    pub mp: u32,
    #[serde(default)]
    pub damage: u32,
    #[serde(default)]
    pub damage_per_level: u32,
    #[serde(default)]
    pub heal: u32,
    #[serde(default)]
    pub heal_per_level: u32,
}

fn one_u16() -> u16 {
    1
}

fn five() -> u8 {
    5
}

impl SkillDef {
    /// `(sát thương, hồi máu)` ở cấp kỹ năng `k` (từ 1).
    pub fn effect(&self, k: u8) -> (u32, u32) {
        let up = k.max(1) as u32 - 1;
        (
            self.damage
                .saturating_add(self.damage_per_level.saturating_mul(up)),
            self.heal
                .saturating_add(self.heal_per_level.saturating_mul(up)),
        )
    }

    pub fn fits(&self, element: u8) -> bool {
        self.element == 0 || self.element == element
    }
}

/// Công thức chỉ số nhân vật (số tạm của project), khai `[character]` để đổi.
#[derive(Debug, Clone, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct CharacterRules {
    /// HP tối đa = `hp_base + hp_per_level × (cấp − 1) + hp_per_vitality × Thể lực` + đồ.
    pub hp_base: u32,
    pub hp_per_level: u32,
    pub hp_per_vitality: u32,
    /// Nội lực tối đa = `mp_base + mp_per_level × (cấp − 1) + mp_per_energy × Nội công` + đồ.
    pub mp_base: u32,
    pub mp_per_level: u32,
    pub mp_per_energy: u32,
    /// Sức đánh cộng thêm mỗi điểm Sức mạnh (ngoài phần theo cấp ở `[battle]`).
    pub attack_per_strength: u32,
    /// Phòng thủ mỗi điểm Phòng thủ: mỗi viên kiếm đối thủ ăn bớt bấy nhiêu sát thương (còn ít nhất 1).
    pub defense_per_point: u32,
    /// Điểm tiềm năng và điểm kỹ năng nhận mỗi lần lên cấp.
    pub points_per_level: u32,
    pub skill_points_per_level: u32,
}

impl Default for CharacterRules {
    fn default() -> Self {
        CharacterRules {
            hp_base: 100,
            hp_per_level: 20,
            hp_per_vitality: 10,
            mp_base: 50,
            mp_per_level: 10,
            mp_per_energy: 5,
            attack_per_strength: 2,
            defense_per_point: 1,
            points_per_level: 5,
            skill_points_per_level: 1,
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
    pub hp: u32,
    /// Nội lực tối đa.
    #[serde(default)]
    pub mp: u32,
    /// Sát thương mỗi viên kiếm quái ăn.
    pub attack: u32,
    /// Bớt bấy nhiêu sát thương mỗi viên kiếm người chơi ăn (còn ít nhất 1).
    #[serde(default)]
    pub defense: u32,
    /// EXP và Xu người chơi nhận khi thắng (chưa kể giọt nước, sao, vàng ăn trong trận).
    #[serde(default)]
    pub exp: u64,
    #[serde(default)]
    pub xu: u64,
    /// Cách quái chọn nước (như `MobAiWeights` bên C#).
    #[serde(default)]
    pub ai: AiWeights,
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

/// Luật trận đấu. Mọi số đều có mặc định (số tạm của project), khai `[battle]` để đổi.
#[derive(Debug, Clone, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct BattleRules {
    /// Thời gian mỗi lượt của người chơi; hết giờ thì mất lượt.
    pub turn_secs: u8,
    pub heal_per_heart: u32,
    pub mana_per_yin_yang: u32,
    pub rage_per_peach: u32,
    /// Nộ đầy thì đòn kiếm kế tiếp gấp đôi, rồi nộ về 0.
    pub rage_full: u32,
    pub exp_per_drop: u64,
    pub exp_per_star: u64,
    pub xu_per_gold: u64,
    /// Sát thương mỗi viên kiếm của người chơi: `player_attack_base + player_attack_per_level × cấp`.
    pub player_attack_base: u32,
    pub player_attack_per_level: u32,
    /// Thua thì HP còn bấy nhiêu phần trăm HP tối đa.
    pub lose_hp_percent: u32,
}

impl Default for BattleRules {
    fn default() -> Self {
        BattleRules {
            turn_secs: 30,
            heal_per_heart: 3,
            mana_per_yin_yang: 2,
            rage_per_peach: 5,
            rage_full: 100,
            exp_per_drop: 2,
            exp_per_star: 4,
            xu_per_gold: 2,
            player_attack_base: 4,
            player_attack_per_level: 1,
            lose_hp_percent: 33,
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

/// Một bước của nhiệm vụ.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(tag = "kind", rename_all = "snake_case", deny_unknown_fields)]
pub enum Step {
    Level {
        level: u16,
        text: String,
    },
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
    Kill {
        mob: u32,
        count: u32,
        text: String,
    },
    Reach {
        map: u16,
        text: String,
    },
}

impl Step {
    pub fn text(&self) -> &str {
        match self {
            Step::Level { text, .. }
            | Step::Talk { text, .. }
            | Step::Give { text, .. }
            | Step::Kill { text, .. }
            | Step::Reach { text, .. } => text,
        }
    }

    /// Tiến độ cần để xong bước.
    pub fn need(&self) -> u32 {
        match self {
            Step::Give { count, .. } | Step::Kill { count, .. } => *count,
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
    #[serde(default, rename = "quest")]
    pub quests: Vec<QuestDef>,
}

/// File dữ liệu đi kèm mã nguồn; test và server không chỉ định file khác thì dùng file này.
pub const BUILTIN: &str = include_str!("../data/world.toml");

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

    /// Số lượng tối đa một ô; mã không có thì 1.
    pub fn stack(&self, id: u32) -> u16 {
        self.item(id).map_or(1, |i| i.stack.max(1))
    }

    pub fn skill(&self, id: u32) -> Option<&SkillDef> {
        self.skills.iter().find(|k| k.id == id)
    }

    pub fn mob(&self, id: u32) -> Option<&MobDef> {
        self.mobs.iter().find(|m| m.id == id)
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
            }
            if let Some(e) = &it.equip {
                v(&at, "equip.attack", e.attack);
                v(&at, "equip.defense", e.defense);
                v(&at, "equip.hp", e.hp);
                v(&at, "equip.mp", e.mp);
                v(&at, "equip.level", e.level as u32);
            }
        }
        for k in &self.skills {
            let at = format!("kỹ năng {}", k.id);
            v(&at, "mp", k.mp);
            v(&at, "damage", k.damage);
            v(&at, "damage_per_level", k.damage_per_level);
            v(&at, "heal", k.heal);
            v(&at, "heal_per_level", k.heal_per_level);
        }
        for m in &self.mobs {
            let at = format!("quái {}", m.id);
            v(&at, "hp", m.hp);
            v(&at, "mp", m.mp);
            v(&at, "attack", m.attack);
            v(&at, "defense", m.defense);
        }
        let r = &self.character;
        for (what, n) in [
            ("hp_base", r.hp_base),
            ("hp_per_level", r.hp_per_level),
            ("hp_per_vitality", r.hp_per_vitality),
            ("mp_base", r.mp_base),
            ("mp_per_level", r.mp_per_level),
            ("mp_per_energy", r.mp_per_energy),
            ("attack_per_strength", r.attack_per_strength),
            ("defense_per_point", r.defense_per_point),
            ("points_per_level", r.points_per_level),
            ("skill_points_per_level", r.skill_points_per_level),
        ] {
            v("character", what, n);
        }
        let b = &self.battle;
        for (what, n) in [
            ("heal_per_heart", b.heal_per_heart),
            ("mana_per_yin_yang", b.mana_per_yin_yang),
            ("rage_per_peach", b.rage_per_peach),
            ("rage_full", b.rage_full),
            ("player_attack_base", b.player_attack_base),
            ("player_attack_per_level", b.player_attack_per_level),
        ] {
            v("battle", what, n);
        }
        let mut x = |at: String, n: u64| values.push((at, n, XU_MAX));
        for it in &self.items {
            x(format!("vật phẩm {}: price", it.id), it.price);
            x(format!("vật phẩm {}: sell", it.id), it.sell);
        }
        for m in &self.mobs {
            x(format!("quái {}: exp", m.id), m.exp);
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
    }

    /// Mọi chỗ sai của dữ liệu.
    fn problems(&self) -> Vec<String> {
        let mut out = Vec::new();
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
        duplicates(&mut out, "kỹ năng", self.skills.iter().map(|k| k.id));
        for k in &self.skills {
            let at = format!("kỹ năng {}", k.id);
            long(&mut out, &at, "tên", &k.name, NAME_MAX);
            if ![0, 1, 2, 4].contains(&k.element) {
                out.push(format!("{at}: hệ {} không có (0, 1, 2, 4)", k.element));
            }
            if k.level == 0 || k.level > characters::MAX_LEVEL {
                out.push(format!(
                    "{at}: cấp {} ngoài 1..={}",
                    k.level,
                    characters::MAX_LEVEL
                ));
            }
            if k.max_level == 0 {
                out.push(format!("{at}: max_level phải lớn hơn 0"));
            }
            if k.damage == 0 && k.heal == 0 {
                out.push(format!("{at}: phải có damage hoặc heal"));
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
            if m.level == 0 || m.level > characters::MAX_LEVEL {
                out.push(format!(
                    "{at}: cấp {} ngoài 1..={}",
                    m.level,
                    characters::MAX_LEVEL
                ));
            }
            if m.hp == 0 {
                out.push(format!("{at}: hp phải lớn hơn 0"));
            }
            if m.drops.len() > REWARD_ITEMS_MAX {
                out.push(format!("{at}: quá {REWARD_ITEMS_MAX} loại đồ rơi"));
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
            if p.min_level > characters::MAX_LEVEL {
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
            if q.reward.items.len() > REWARD_ITEMS_MAX {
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
                if let Step::Talk { say: Some(say), .. } | Step::Give { say: Some(say), .. } = step
                {
                    long(&mut out, &at, "say", say, TEXT_MAX);
                }
                match step {
                    Step::Level { level, .. } => {
                        if *level == 0 || *level > characters::MAX_LEVEL {
                            out.push(format!(
                                "{at}: cấp {level} ngoài 1..={}",
                                characters::MAX_LEVEL
                            ));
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
                }
            }
            for &(item, qty) in &q.reward.items {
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
        let cat = Catalog::parse(BUILTIN).unwrap();
        assert_eq!(cat.quests.len(), 3);
        assert!(cat.inside(cat.start.map, cat.start.x, cat.start.y));
    }

    #[test]
    fn near_uses_straight_line_distance() {
        assert!(near(0, 0, 96, 0, TALK_RANGE));
        assert!(!near(0, 0, 97, 0, TALK_RANGE));
        assert!(near(100, 100, 160, 180, 100)); // 60, 80 → 100
        assert!(!near(100, 100, 161, 180, 100));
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

    #[test]
    fn numbers_too_big_for_the_database_are_rejected() {
        let text = r#"
            start = { map = 1, x = 0, y = 0 }
            [character]
            hp_per_vitality = 2000000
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
            "character: hp_per_vitality = 2000000 lớn hơn 1000000",
            "battle: xu_per_gold = 2000000000000 lớn hơn 1000000000000",
        ] {
            assert!(err.contains(want), "thiếu \"{want}\" trong:\n{err}");
        }
    }
}
