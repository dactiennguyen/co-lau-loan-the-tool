//! Vật phẩm, túi khởi đầu và cửa hàng NPC. Luật: docs/rules/items.md

use serde::Deserialize;

use super::*;
use crate::items::{BAG_CAPACITY, BAG_LEVELS};

#[derive(Debug, Clone, Copy, PartialEq, Eq, Default, Deserialize, serde::Serialize)]
#[serde(rename_all = "snake_case")]
pub enum EquipSlot {
    #[default]
    Weapon,
    Armor,
    Hat,
    Shoes,
    Ring,
    Necklace,
    Pet,
    Wing,
    /// Cải trang (món loại 6 của game gốc 1.2.1): thay hình cả người, không chỉ số (docs/rules/items.md#cải-trang).
    Costume,
}

impl EquipSlot {
    pub const ALL: [EquipSlot; 9] = [
        EquipSlot::Weapon,
        EquipSlot::Armor,
        EquipSlot::Hat,
        EquipSlot::Shoes,
        EquipSlot::Ring,
        EquipSlot::Necklace,
        EquipSlot::Pet,
        EquipSlot::Wing,
        EquipSlot::Costume,
    ];

    /// 0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền, 6 thú cưng, 7 cánh, 8 cải trang (gói tin và database).
    pub fn index(self) -> u8 {
        self as u8
    }

    pub fn from_index(i: u8) -> Option<EquipSlot> {
        Self::ALL.get(i as usize).copied()
    }

    /// Mã như trong world.toml (`slot = "weapon"`), trả ra API quản trị.
    pub fn code(self) -> &'static str {
        match self {
            EquipSlot::Weapon => "weapon",
            EquipSlot::Armor => "armor",
            EquipSlot::Hat => "hat",
            EquipSlot::Shoes => "shoes",
            EquipSlot::Ring => "ring",
            EquipSlot::Necklace => "necklace",
            EquipSlot::Pet => "pet",
            EquipSlot::Wing => "wing",
            EquipSlot::Costume => "costume",
        }
    }

    pub fn label(self) -> &'static str {
        match self {
            EquipSlot::Weapon => "vũ khí",
            EquipSlot::Armor => "áo",
            EquipSlot::Hat => "nón",
            EquipSlot::Shoes => "giày",
            EquipSlot::Ring => "nhẫn",
            EquipSlot::Necklace => "dây chuyền",
            EquipSlot::Pet => "thú cưng",
            EquipSlot::Wing => "cánh",
            EquipSlot::Costume => "cải trang",
        }
    }
}

/// `hp_percent` là % HP tối đa, làm tròn xuống; `mp` chỉ trong trận; `exp`, `exp_hours`, `exp_lock_days`, `bag_level`,
/// `reset_points`, `reset_skills`, `auto_minutes` chỉ ngoài trận.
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
    /// Bình Kinh Nghiệm: dùng là nhận ngay N EXP (docs/rules/items.md#bình-kinh-nghiệm); admin sửa số ở khoá `exp_potions`.
    #[serde(default)]
    pub exp: u64,
    /// Ẩn Binh Phù: N ngày không nhận EXP khi đánh (docs/rules/items.md#khoá-exp).
    #[serde(default)]
    pub exp_lock_days: u32,
    /// Túi vải cấp 1..=`BAG_LEVELS` (`items::expand`); 0 là không phải.
    #[serde(default)]
    pub bag_level: u8,
    /// Tẩy Tủy Đan: trả lại điểm tiềm năng đã cộng.
    #[serde(default)]
    pub reset_points: bool,
    /// Tẩy Kinh Đan: kỹ năng về cấp 0, trả lại điểm kỹ năng đã tốn.
    #[serde(default)]
    pub reset_skills: bool,
    /// Bùa Tự Động: cộng N phút giờ tự động đánh quái (`crate::auto`, docs/rules/auto.md#bùa-tự-động).
    #[serde(default)]
    pub auto_minutes: u32,
}

impl UseEffect {
    /// Số công dụng riêng (EXP, x2 EXP, khoá EXP, Túi vải, tẩy điểm, tẩy kỹ năng): mỗi món tối đa một, không đi cùng hồi máu.
    fn kinds(&self) -> usize {
        [
            self.exp > 0,
            self.exp_hours > 0,
            self.exp_lock_days > 0,
            self.bag_level > 0,
            self.reset_points,
            self.reset_skills,
            self.auto_minutes > 0,
        ]
        .iter()
        .filter(|&&b| b)
        .count()
    }

    /// Dùng N món một lần cộng dồn được (c2s UseMany): EXP, x2 EXP, khoá EXP, giờ tự động. Túi vải, tẩy điểm, tẩy kỹ năng và
    /// bình thì dùng từng cái (docs/rules/items.md#dùng-nhiều).
    pub fn repeatable(&self) -> bool {
        !self.heals()
            && self.mp == 0
            && (self.exp > 0
                || self.exp_hours > 0
                || self.exp_lock_days > 0
                || self.auto_minutes > 0)
    }

    pub fn heal(&self, max_hp: u32) -> u32 {
        let pct = (max_hp as u64 * self.hp_percent as u64 / 100) as u32;
        self.hp.saturating_add(pct)
    }

    pub fn heals(&self) -> bool {
        self.hp > 0 || self.hp_percent > 0
    }
}

pub const DEFAULT_DURABILITY: u32 = 60;

fn default_durability() -> u32 {
    DEFAULT_DURABILITY
}

pub const DEFAULT_HAMMERS: u32 = 1;

fn default_hammers() -> u32 {
    DEFAULT_HAMMERS
}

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
    /// Các chỉ số % (dòng mặc định của thú cưng): hấp thu, xuyên giáp, cản đòn, % sức tấn công, % sinh lực,
    /// % kinh nghiệm, % phòng thủ, % sát thương đánh thường và kỹ năng lên quái.
    pub absorb: u32,
    pub pierce: u32,
    pub block: u32,
    pub attack_pct: u32,
    pub hp_pct: u32,
    pub exp_pct: u32,
    pub defense_pct: u32,
    pub normal_vs_mob: u32,
    pub skill_vs_mob: u32,
    /// % hồi sinh (dòng của cánh): docs/rules/battle.md#hồi-sinh
    pub revive: u32,
    /// 0 là không bao giờ hỏng.
    #[serde(default = "default_durability")]
    pub durability: u32,
    /// Số búa một lần sửa tốn (`g` của data/items.json); 0 là không sửa được. docs/app/inventory.md#theo-từng-loại-món
    #[serde(default = "default_hammers")]
    pub hammers: u32,
    /// Nam 0, nữ 1 (`appearance[0]`); `None` là cả hai.
    pub gender: Option<u8>,
    /// Chỉ số cố định như trên, không bốc theo `[gear]` (nhẫn Luyện Ngục).
    pub fixed: bool,
    /// Mã hình thú cưng (`PET_FIRST..=PET_LAST`, như `graphic` của game gốc); chỉ ô `pet`, 0 ở ô khác.
    pub pet: u16,
    /// Mã tấm hình nón, áo, vũ khí, cánh, cải trang (`graphic` của game gốc, `data/items.json`); 0 là hình mặc định, ở ô
    /// cánh và ô cải trang bắt buộc khác 0 (docs/rules/multiplayer.md#đồ-người-khác-thấy).
    pub graphic: i32,
}

/// Mã hình thú cưng game gốc nhận (`com.mh.z.sqq.a(int)` 0x20b8278).
pub const PET_FIRST: u16 = 9300;
pub const PET_LAST: u16 = 9399;

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct ItemDef {
    pub id: u32,
    pub name: String,
    /// 1 là không xếp chồng.
    #[serde(default = "one")]
    pub stack: u16,
    #[serde(default)]
    pub price: u64,
    /// 0 là không bán được.
    #[serde(default)]
    pub sell: u64,
    #[serde(default, rename = "use")]
    pub use_effect: Option<UseEffect>,
    #[serde(default)]
    pub equip: Option<EquipDef>,
    #[serde(default)]
    pub repair: bool,
    /// 1..=12; 0 là không phải đá.
    #[serde(default)]
    pub stone: u8,
    /// Dùng được cho lần nâng tới +`charm`; 0 là không phải bùa.
    #[serde(default)]
    pub charm: u8,
    /// Món nguồn tối đa +`transmute`; 0 là không phải.
    #[serde(default)]
    pub transmute: u8,
}

pub const STONE_MAX: u8 = 12;

impl ItemDef {
    pub fn stone_value(&self) -> u64 {
        match self.stone {
            0 => 0,
            k => 4u64.pow(k as u32 - 1),
        }
    }
}

impl ItemDef {
    pub fn max_durability(&self) -> u32 {
        self.equip.as_ref().map_or(0, |e| e.durability)
    }

    pub fn hammers(&self) -> u32 {
        self.equip.as_ref().map_or(0, |e| e.hammers)
    }
}

fn one() -> u16 {
    1
}

pub(crate) fn check_items(cat: &Catalog, out: &mut Vec<String>) {
    duplicates(out, "vật phẩm", cat.items.iter().map(|i| i.id));
    for it in &cat.items {
        let at = format!("vật phẩm {}", it.id);
        long(out, &at, "tên", &it.name, NAME_MAX);
        if it.stack == 0 {
            out.push(format!("{at}: stack phải lớn hơn 0"));
        }
        if it.use_effect.is_some() && it.equip.is_some() {
            out.push(format!("{at}: không thể vừa dùng được vừa mặc được"));
        }
        if let Some(e) = &it.use_effect {
            let restores = e.hp > 0 || e.hp_percent > 0 || e.mp > 0;
            if !restores && e.kinds() == 0 {
                out.push(format!("{at}: use không có công dụng nào"));
            }
            if e.hp_percent > 100 {
                out.push(format!("{at}: use.hp_percent phải trong 0..=100"));
            }
            if e.exp > crate::tuning::EXP_POTION_MAX {
                out.push(format!(
                    "{at}: use.exp phải trong 0..={}",
                    crate::tuning::EXP_POTION_MAX
                ));
            }
            if e.bag_level > BAG_LEVELS {
                out.push(format!("{at}: use.bag_level phải trong 0..={BAG_LEVELS}"));
            }
            // Các công dụng này chỉ ngoài trận: đi cùng hồi máu thì dùng trong trận sẽ mất phần đó.
            if e.kinds() > 1 || (e.kinds() == 1 && restores) {
                out.push(format!(
                    "{at}: use.exp, exp_hours, exp_lock_days, bag_level, reset_points, reset_skills, auto_minutes không đi cùng nhau hay cùng hp, hp_percent, mp"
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
                "{at}: mã 40, 42 dành cho Xu, Kim trong thư và đồ trên đất"
            ));
        }
        if it.id == crate::wallet::MONEY_RETIRED {
            out.push(format!(
                "{at}: mã 41 từng là một loại tiền đã bỏ, không dùng lại"
            ));
        }
        if it.stone > STONE_MAX {
            out.push(format!("{at}: stone phải trong 0..={STONE_MAX}"));
        }
        if it.stone > 0 && (it.equip.is_some() || it.use_effect.is_some() || it.repair) {
            out.push(format!("{at}: đá (stone) không thể mặc, dùng hay sửa đồ"));
        }
        if let Some(e) = &it.equip {
            let is_pet = e.slot == EquipSlot::Pet;
            if is_pet != (PET_FIRST..=PET_LAST).contains(&e.pet) {
                out.push(format!(
                    "{at}: ô pet cần equip.pet trong {PET_FIRST}..={PET_LAST}, ô khác để pet = 0"
                ));
            }
            if e.slot == EquipSlot::Wing && e.graphic <= 0 {
                out.push(format!("{at}: ô wing cần equip.graphic (mã tấm cánh)"));
            }
            if e.slot == EquipSlot::Costume && e.graphic <= 0 {
                out.push(format!(
                    "{at}: ô costume cần equip.graphic (mã tấm cải trang)"
                ));
            }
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
    if cat.start_items.len() > BAG_CAPACITY as usize {
        out.push(format!("start_items: quá {BAG_CAPACITY} ô"));
    }
    for &(item, qty) in &cat.start_items {
        match cat.item(item) {
            None => out.push(format!("start_items: vật phẩm {item} không có")),
            Some(it) if qty == 0 || qty > it.stack.max(1) => out.push(format!(
                "start_items: vật phẩm {item} số lượng {qty} ngoài 1..={}",
                it.stack
            )),
            Some(_) => {}
        }
    }
    for n in &cat.npcs {
        for &item in &n.shop {
            match cat.item(item) {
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
}
