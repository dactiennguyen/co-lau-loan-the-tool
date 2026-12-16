//! Giới hạn chung của dữ liệu (độ dài, mã, số lớn nhất, khoảng cách) và các hàm kiểm dùng chung.

use std::collections::HashSet;

use super::Catalog;

/// Đơn vị server.
pub const TILE: u16 = 32;

pub const TALK_RANGE: u32 = 3 * TILE as u32;

pub const PORTAL_RANGE: u32 = 2 * TILE as u32;

pub const CHALLENGE_RANGE: u32 = 3 * TILE as u32;

/// Để mỗi gói gửi xuống (Map, Quests, QuestDone) nằm gọn trong một khung.
pub const NAME_MAX: usize = 100;
pub const TEXT_MAX: usize = 500;
pub const DESCRIPTION_MAX: usize = 2000;
pub const STEPS_MAX: usize = 50;
pub const REWARD_ITEMS_MAX: usize = 20;

/// Lưu vào cột INTEGER.
pub const ID_MAX: u32 = i32::MAX as u32;

pub const VALUE_MAX: u32 = 1_000_000;

pub const XU_MAX: u64 = 1_000_000_000_000;

pub fn near(ax: u16, ay: u16, bx: u16, by: u16, range: u32) -> bool {
    let dx = ax as i64 - bx as i64;
    let dy = ay as i64 - by as i64;
    dx * dx + dy * dy <= (range as i64) * (range as i64)
}

/// Như `near`, với điểm kia là chỗ gần (ax, ay) nhất của đoạn ngang `left..=right` ở độ cao `y` (đường quái đi qua lại).
pub fn near_span(ax: u16, ay: u16, (left, right): (u16, u16), y: u16, range: u32) -> bool {
    near(ax, ay, ax.clamp(left.min(right), left.max(right)), y, range)
}

pub(crate) fn duplicates(out: &mut Vec<String>, what: &str, ids: impl Iterator<Item = u32>) {
    let mut seen = HashSet::new();
    for id in ids {
        if !seen.insert(id) {
            out.push(format!("{what} {id}: mã bị trùng"));
        }
    }
}

pub(crate) fn long(out: &mut Vec<String>, at: &str, what: &str, text: &str, max: usize) {
    let n = text.chars().count();
    if n > max {
        out.push(format!("{at}: {what} dài {n} ký tự, tối đa {max}"));
    }
}

pub(crate) fn place(cat: &Catalog, out: &mut Vec<String>, at: &str, map: u16, x: u16, y: u16) {
    match cat.map(map) {
        None => out.push(format!("{at}: bản đồ {map} không có")),
        Some(m) if x >= m.width || y >= m.height => out.push(format!(
            "{at}: ({x}, {y}) nằm ngoài bản đồ {map} ({} × {})",
            m.width, m.height
        )),
        Some(_) => {}
    }
}

impl Catalog {
    /// Chỉ số tính từ mã và số phải vừa cột database và không tràn khi cộng nhân.
    pub(crate) fn number_problems(&self, out: &mut Vec<String>) {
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
                v(&at, "use.exp_lock_days", e.exp_lock_days);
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
        for (at, n, max) in values {
            if n > max {
                out.push(format!("{at} = {n} lớn hơn {max}"));
            }
        }

        let mut floats: Vec<(String, f64)> = Vec::new();
        let r = &self.character;
        for (what, n) in [
            ("defense_per_agility", r.defense_per_agility),
            ("crit_base", r.crit_base),
            ("crit_base_max", r.crit_base_max),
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
            ("miss_k", b.miss_k),
            ("crit_k", b.crit_k),
            ("crit_multiplier", b.crit_multiplier),
            ("skill_crit_multiplier", b.skill_crit_multiplier),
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
        if self.character.crit_base_max < self.character.crit_base {
            out.push("character: crit_base_max phải ≥ crit_base".into());
        }
        if self.character.crit_base_max > 100.0 {
            out.push("character: crit_base_max tối đa 100 (%)".into());
        }
        if self.character.mp_max == 0 {
            out.push("character: mp_max phải lớn hơn 0".into());
        }
        for e in &self.elements {
            if e.crit_agility_divisor <= 0.0 {
                out.push(format!("hệ {}: crit_agility_divisor phải lớn hơn 0", e.id));
            }
        }
        if b.defense_k <= 0.0 || b.miss_scale <= 0.0 || b.miss_k <= 0.0 || b.crit_k <= 0.0 {
            out.push("battle: defense_k, miss_scale, miss_k và crit_k phải lớn hơn 0".into());
        }
    }
}
