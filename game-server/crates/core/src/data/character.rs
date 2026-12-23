//! Hệ, công thức chỉ số chung và bảng EXP theo cấp. Luật: docs/rules/characters.md#chỉ-số

use serde::{Deserialize, Serialize};

use super::*;
use crate::characters;

/// Theo thứ tự trong gói tin và database.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(rename_all = "snake_case")]
pub enum Potential {
    Power = 0,
    Agility = 1,
    Inner = 2,
    Vitality = 3,
}

/// Tiềm năng ở đây đã gồm phần đồ cộng. Sửa lúc chạy bằng khoá `elements` của trang quản trị (`tuning::ELEMENTS`): chỉ sửa
/// hệ đã có, `id` và `name` theo world.toml (`tuning::pinned`).
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ElementDef {
    /// 1 Hỏa, 2 Lôi, 4 Thủy.
    pub id: u8,
    pub name: String,
    /// Tiềm năng gốc ở cấp 1. Tiềm năng của nhân vật tính mỗi lần đọc = `start` + điểm đã cộng (`stats::base`), nên đổi số
    /// này là đổi cả nhân vật đã tạo.
    pub start: [u16; 4],
    /// Tấn công = ⌊`attack_mul` × tiềm năng `attack_stat` + `attack_power_mul` × Cường Lực + `attack_add`⌋ + đồ.
    pub attack_stat: Potential,
    pub attack_mul: f64,
    #[serde(default)]
    pub attack_power_mul: f64,
    #[serde(default)]
    pub attack_add: f64,
    pub hp_per_vitality: u32,
    pub accuracy_per_agility: f64,
    pub evasion_per_agility: f64,
    /// Chí mạng (%) = ⌊min(`crit_base` + Thân Pháp / `crit_agility_divisor`, `crit_base_max`)⌋ + đồ.
    pub crit_agility_divisor: f64,
}

/// `[character]`. Sửa lúc chạy bằng khoá `character` của trang quản trị (`tuning::CHARACTER`): chỉ số tính lại mỗi lần đọc
/// nhân vật (người online nhận lại CharacterInfo), điểm mỗi cấp chỉ cho lần lên cấp sau.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct CharacterRules {
    /// Mỗi lần lên cấp: điểm tiềm năng, điểm kỹ năng, và Thể Lực tự cộng.
    pub points_per_level: u32,
    pub skill_points_per_level: u32,
    pub vitality_per_level: u32,
    pub defense_per_agility: f64,
    pub crit_base: f64,
    /// Chí mạng từ Thân Pháp (trước khi cộng đồ) không quá số này.
    pub crit_base_max: f64,
    pub heart_per_vitality: f64,
    pub yin_per_sqrt_inner: f64,
    pub peach_base: f64,
    pub peach_per_power: f64,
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
            crit_base_max: 30.0,
            heart_per_vitality: 0.35 / 3.0,
            yin_per_sqrt_inner: 1.86 / 3.0,
            peach_base: 12.4 / 3.0,
            peach_per_power: 1.0 / 30.9,
            mp_max: 100,
        }
    }
}

pub(crate) fn default_elements() -> Vec<ElementDef> {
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

pub(crate) fn check_levels(cat: &Catalog, out: &mut Vec<String>) {
    let e = &cat.level_exp;
    if !e.is_empty() && (e.len() < 2 || e[0] != 0 || e.windows(2).any(|w| w[0] >= w[1])) {
        out.push("level_exp: phải bắt đầu bằng 0, tăng dần, ít nhất 2 mốc".into());
    }
    if e.len() > u16::MAX as usize || e.last().is_some_and(|&v| v > XU_MAX) {
        out.push(format!(
            "level_exp: tối đa {} mốc, mỗi mốc tối đa {XU_MAX}",
            u16::MAX
        ));
    }
}

pub(crate) fn check_elements(cat: &Catalog, out: &mut Vec<String>) {
    duplicates(out, "hệ", cat.elements.iter().map(|e| e.id as u32));
    for id in characters::ELEMENT_IDS {
        if cat.element(id).is_none() {
            out.push(format!(
                "thiếu [[element]] id = {id} (tạo nhân vật chọn được hệ này)"
            ));
        }
    }
    for e in &cat.elements {
        if !characters::ELEMENT_IDS.contains(&e.id) {
            out.push(format!(
                "hệ {}: chỉ có hệ {:?}",
                e.id,
                characters::ELEMENT_IDS
            ));
        }
        long(out, &format!("hệ {}", e.id), "tên", &e.name, NAME_MAX);
        element_range_problems(e, out);
    }
}

/// Tiềm năng gốc mỗi ô tối đa (game gốc 10–20).
pub const ELEMENT_START_MAX: u16 = 1_000;
/// Hệ số nhân của tiềm năng (tấn công, chính xác, né tránh) tối đa.
pub const ELEMENT_MUL_MAX: f64 = 100.0;
/// Tấn công cộng thẳng tối đa.
pub const ELEMENT_ADD_MAX: f64 = 10_000.0;
/// HP mỗi Thể Lực: 1..=`ELEMENT_HP_MAX`.
pub const ELEMENT_HP_MAX: u32 = 1_000;
/// Số chia Thân Pháp ra chí mạng: `ELEMENT_CRIT_DIV_MIN..=ELEMENT_CRIT_DIV_MAX`.
pub const ELEMENT_CRIT_DIV_MIN: f64 = 0.1;
pub const ELEMENT_CRIT_DIV_MAX: f64 = 1_000.0;

/// Khoảng hợp lý của từng số một hệ (cả lúc khởi động và bản sửa khoá `elements`); chặn trên hẹp hơn giới hạn chung của
/// `number_problems`.
fn element_range_problems(e: &ElementDef, out: &mut Vec<String>) {
    let at = format!("hệ {}", e.id);
    if e.start.iter().any(|&v| v > ELEMENT_START_MAX) {
        out.push(format!(
            "{at}: start mỗi tiềm năng cần 0–{ELEMENT_START_MAX}"
        ));
    }
    if e.attack_stat == Potential::Vitality {
        out.push(format!("{at}: attack_stat chỉ là power, agility hay inner"));
    }
    for (what, v, max) in [
        ("attack_mul", e.attack_mul, ELEMENT_MUL_MAX),
        ("attack_power_mul", e.attack_power_mul, ELEMENT_MUL_MAX),
        ("attack_add", e.attack_add, ELEMENT_ADD_MAX),
        (
            "accuracy_per_agility",
            e.accuracy_per_agility,
            ELEMENT_MUL_MAX,
        ),
        (
            "evasion_per_agility",
            e.evasion_per_agility,
            ELEMENT_MUL_MAX,
        ),
    ] {
        if !(0.0..=max).contains(&v) {
            out.push(format!("{at}: {what} cần 0–{max}"));
        }
    }
    if !(1..=ELEMENT_HP_MAX).contains(&e.hp_per_vitality) {
        out.push(format!("{at}: hp_per_vitality cần 1–{ELEMENT_HP_MAX}"));
    }
    if !(ELEMENT_CRIT_DIV_MIN..=ELEMENT_CRIT_DIV_MAX).contains(&e.crit_agility_divisor) {
        out.push(format!(
            "{at}: crit_agility_divisor cần {ELEMENT_CRIT_DIV_MIN}–{ELEMENT_CRIT_DIV_MAX}"
        ));
    }
}

pub(crate) fn element_ok(cat: &Catalog, id: u8) -> bool {
    id == 0 || cat.element(id).is_some()
}
