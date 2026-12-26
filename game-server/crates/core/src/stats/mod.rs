//! Chỉ số tính mỗi lần, không lưu. Luật: docs/rules/characters.md#chỉ-số, docs/rules/items.md#chỉ-số-từ-đồ

use crate::data::{Catalog, ElementDef, EquipDef, Potential};
use crate::model::Player;

/// HP lưu vào cột INTEGER.
pub const STAT_MAX: u32 = i32::MAX as u32;

#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Stats {
    /// Đã gồm phần đồ cộng.
    pub potentials: [u32; 4],
    pub attack: u32,
    pub defense: u32,
    pub accuracy: u32,
    pub evasion: u32,
    /// %.
    pub crit: u32,
    pub max_hp: u32,
    /// Mỗi viên: tim cho HP, âm dương cho nội lực, đào cho nộ.
    pub heart: f64,
    pub yin: f64,
    pub peach: f64,
    /// % từ đồ (thú cưng): hấp thu sát thương, đánh xuyên giáp, cản đòn, kinh nghiệm, sát thương đánh thường và kỹ năng
    /// lên quái. % sức tấn công, sinh lực, phòng thủ đã nhân vào `attack`, `max_hp`, `defense`.
    pub absorb: u32,
    pub pierce: u32,
    pub block: u32,
    pub exp_pct: u32,
    pub normal_vs_mob: u32,
    pub skill_vs_mob: u32,
    /// % hồi sinh (cánh): docs/rules/battle.md#hồi-sinh
    pub revive: u32,
}

/// Hệ không còn trong dữ liệu thì lấy hệ đầu tiên (dữ liệu luôn có đủ ba hệ).
fn element(cat: &Catalog, id: u8) -> &ElementDef {
    cat.element(id).unwrap_or(&cat.elements[0])
}

pub fn plus_stat(v: u32, plus: u8) -> u32 {
    if v == 0 || plus == 0 {
        return v;
    }
    let n = plus as u64;
    let scaled = (v as u64 * (100 + 20 * n) + 50) / 100;
    scaled.max(v as u64 + n).min(u32::MAX as u64) as u32
}

/// Tổng chỉ số đồ đang mặc (món hỏng không tính, gồm bảo thạch và % sao: `gear::item_lines`), kèm thưởng "Đúng hệ nhân
/// vật" của từng món. Thú cưng, cánh không có thưởng
/// này: dòng % của thú tính đúng số hiện trên món (project đặt, docs/rules/smith.md#linh-thú).
fn gear(cat: &Catalog, p: &Player) -> EquipDef {
    let mut g = EquipDef::default();
    for e in &p.equipment {
        if crate::items::broken(cat, e.item_id, e.durability) || e.term.ended() {
            continue;
        }
        crate::gear::add_into(
            &mut g,
            &crate::gear::item_lines(cat, e.item_id, e.roll, e.quality, e.plus, &e.gems),
        );
        let pct = crate::gear::element_match_percent(cat, e.quality);
        if pct > 0
            && e.element == p.character.element
            && crate::gear::has_element_part(cat, e.item_id)
        {
            // Đúng hệ tính trên gốc + +N, không cộng đá, không nhân sao (chủ game duyệt 25/12).
            let lines = crate::gear::lines(cat, e.item_id, e.roll, e.quality, e.plus);
            crate::gear::add_into(&mut g, &crate::gear::match_bonus(&lines, pct));
        }
    }
    g
}

fn percent(v: u32, pct: u32) -> u32 {
    ((v as u64 * (100 + pct as u64)) / 100).min(STAT_MAX as u64) as u32
}

/// Tiềm năng gốc (hệ, điểm đã cộng, Thể Lực theo cấp), chưa gồm đồ.
fn base(cat: &Catalog, p: &Player) -> [u64; 4] {
    let c = &p.character;
    let el = element(cat, c.element);
    let mut pot: [u64; 4] = std::array::from_fn(|i| el.start[i] as u64 + c.alloc[i] as u64);
    pot[Potential::Vitality as usize] +=
        cat.character.vitality_per_level as u64 * (c.level.max(1) as u64 - 1);
    pot
}

/// Tiềm năng gốc chưa gồm đồ, theo thứ tự `Potential` (`stats[0..3]` của `s2c/9`; phần đồ cộng là
/// `of(..).potentials` trừ đi số này).
pub fn base_potentials(cat: &Catalog, p: &Player) -> [u32; 4] {
    base(cat, p).map(|v| v.min(STAT_MAX as u64) as u32)
}

pub fn of(cat: &Catalog, p: &Player) -> Stats {
    let c = &p.character;
    let r = &cat.character;
    let el = element(cat, c.element);
    let g = gear(cat, p);

    let mut pot = base(cat, p);
    for (v, add) in pot
        .iter_mut()
        .zip([g.power, g.agility, g.inner, g.vitality])
    {
        *v += add as u64;
    }
    let f = pot.map(|v| v as f64);
    let [power, agility, inner, vitality] = f;
    let plus = |base: f64, add: u32| (base.floor() + add as f64).clamp(0.0, STAT_MAX as f64) as u32;
    let (set_attack, set_hp) = crate::gear::set_percent(cat, p);
    Stats {
        potentials: pot.map(|v| v.min(STAT_MAX as u64) as u32),
        attack: percent(
            plus(
                el.attack_mul * f[el.attack_stat as usize]
                    + el.attack_power_mul * power
                    + el.attack_add,
                g.attack,
            ),
            set_attack.saturating_add(g.attack_pct),
        ),
        defense: percent(
            plus(r.defense_per_agility * agility, g.defense),
            g.defense_pct,
        ),
        accuracy: plus(el.accuracy_per_agility * agility, g.accuracy),
        evasion: plus(el.evasion_per_agility * agility, g.evasion),
        crit: plus(
            (r.crit_base + agility / el.crit_agility_divisor).min(r.crit_base_max),
            g.crit,
        ),
        max_hp: percent(
            plus(el.hp_per_vitality as f64 * vitality, g.hp),
            set_hp.saturating_add(g.hp_pct),
        ),
        heart: r.heart_per_vitality * vitality,
        yin: r.yin_per_sqrt_inner * inner.sqrt(),
        peach: r.peach_base + r.peach_per_power * power,
        absorb: g.absorb,
        pierce: g.pierce,
        block: g.block,
        exp_pct: g.exp_pct,
        normal_vs_mob: g.normal_vs_mob,
        skill_vs_mob: g.skill_vs_mob,
        revive: g.revive,
    }
}

pub fn clamp(cat: &Catalog, p: &mut Player) {
    let s = of(cat, p);
    p.character.hp = p.character.hp.min(s.max_hp);
}

pub fn refill(cat: &Catalog, p: &mut Player) {
    p.character.hp = of(cat, p).max_hp;
}

#[cfg(test)]
mod tests;
