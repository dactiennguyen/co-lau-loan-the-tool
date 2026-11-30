//! Chỉ số của nhân vật, tính từ hệ, cấp, điểm tiềm năng đã cộng và đồ đang mặc, theo công thức đo trên game gốc
//! (F2, docs/app/events/12-skills-items.md#chỉ-số-theo-tiềm-năng; Lôi và chí mạng khớp lại trên 78 lần chụp chỉ số
//! trong cllt.db). Không lưu vào database: đổi `[character]`,
//! `[[element]]` hay chỉ số đồ trong `[[item]]` là mọi nhân vật đổi theo.
//!
//! | Chỉ số | Công thức (tiềm năng đã gồm phần đồ cộng) |
//! |---|---|
//! | Tiềm năng | khởi đầu của hệ + điểm đã cộng (+ Thể Lực tự cộng mỗi cấp) + đồ |
//! | Tấn công | Hỏa: Cường Lực; Thủy: ⌊1,3 × Nội Lực⌋; Lôi: ⌊0,8 × Thân Pháp + 0,15625 × Cường Lực⌋; + đồ |
//! | HP tối đa | Hỏa 6, Thủy 5, Lôi 4 × Thể Lực, + đồ |
//! | P.Thủ | ⌊Thân Pháp / 2⌋ + đồ |
//! | Chính xác, né tránh | Hỏa 3 và 2, Thủy 2 và 3, Lôi 3 và 1,5 × Thân Pháp, + đồ |
//! | Chí mạng (%) | ⌊5 + Thân Pháp / 8⌋, + đồ |
//! | Tim, âm dương, đào (mỗi viên) | 0,35/3 × Thể Lực HP; 1,86/3 × √Nội Lực nội lực; (12,4 + Cường Lực / 10,3)/3 nộ |

use crate::store::Player;
use crate::world::{Catalog, ElementDef, EquipDef, Potential};

/// Chỉ số lớn nhất: HP lưu vào cột INTEGER.
pub const STAT_MAX: u32 = i32::MAX as u32;

#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Stats {
    /// Cường Lực, Thân Pháp, Nội Lực, Thể Lực, đã gồm phần đồ cộng.
    pub potentials: [u32; 4],
    pub attack: u32,
    pub defense: u32,
    pub accuracy: u32,
    pub evasion: u32,
    /// Phần trăm.
    pub crit: u32,
    pub max_hp: u32,
    /// HP mỗi viên tim, nội lực mỗi viên âm dương, nộ mỗi viên đào.
    pub heart: f64,
    pub yin: f64,
    pub peach: f64,
}

/// Hệ của nhân vật; hệ không còn trong dữ liệu thì lấy hệ đầu tiên (dữ liệu luôn có đủ ba hệ).
fn element(cat: &Catalog, id: u8) -> &ElementDef {
    cat.element(id).unwrap_or(&cat.elements[0])
}

/// Chỉ số `v` của trang bị ở cấp cường hoá `plus`: mỗi cấp thêm 20% chỉ số gốc (làm tròn), ít nhất +1 mỗi cấp với
/// chỉ số khác 0. Gần đúng với các lần đo của game gốc, lệch tối đa 1 (Giáp Đại Tướng 16 → 19 → 23, công thức cho
/// 19, 22; Nhẫn Quỷ 17 → 20 → 24 đúng cả hai; docs/app/events/16-upgrade.md#chỉ-số-sau-khi-nâng). Công thức thật
/// chưa tìm ra.
pub fn plus_stat(v: u32, plus: u8) -> u32 {
    if v == 0 || plus == 0 {
        return v;
    }
    let n = plus as u64;
    let scaled = (v as u64 * (100 + 20 * n) + 50) / 100;
    scaled.max(v as u64 + n).min(u32::MAX as u64) as u32
}

/// Tổng chỉ số của đồ đang mặc (theo cấp cường hoá của từng món). Món hỏng (độ bền 0) không cộng gì, như game gốc (Q6: món về 0 thì HP tối đa và
/// sức đánh tụt ngay trận đó; docs/app/events/12-skills-items.md#độ-bền).
fn gear(cat: &Catalog, p: &Player) -> EquipDef {
    let mut g = EquipDef::default();
    for e in &p.equipment {
        if crate::items::broken(cat, e.item_id, e.durability) {
            continue;
        }
        if let Some(eq) = cat.item(e.item_id).and_then(|i| i.equip.as_ref()) {
            for (sum, add) in [
                (&mut g.power, eq.power),
                (&mut g.agility, eq.agility),
                (&mut g.inner, eq.inner),
                (&mut g.vitality, eq.vitality),
                (&mut g.attack, eq.attack),
                (&mut g.defense, eq.defense),
                (&mut g.hp, eq.hp),
                (&mut g.accuracy, eq.accuracy),
                (&mut g.evasion, eq.evasion),
                (&mut g.crit, eq.crit),
            ] {
                *sum = sum.saturating_add(plus_stat(add, e.plus));
            }
        }
    }
    g
}

pub fn of(cat: &Catalog, p: &Player) -> Stats {
    let c = &p.character;
    let r = &cat.character;
    let el = element(cat, c.element);
    let g = gear(cat, p);

    let mut pot: [u64; 4] = std::array::from_fn(|i| el.start[i] as u64 + c.alloc[i] as u64);
    pot[Potential::Vitality as usize] += r.vitality_per_level as u64 * (c.level.max(1) as u64 - 1);
    for (v, add) in pot
        .iter_mut()
        .zip([g.power, g.agility, g.inner, g.vitality])
    {
        *v += add as u64;
    }
    let f = pot.map(|v| v as f64);
    let [power, agility, inner, vitality] = f;
    // ⌊công thức⌋ + phần đồ cộng thẳng, chặn ở STAT_MAX.
    let plus = |base: f64, add: u32| (base.floor() + add as f64).clamp(0.0, STAT_MAX as f64) as u32;
    Stats {
        potentials: pot.map(|v| v.min(STAT_MAX as u64) as u32),
        attack: plus(
            el.attack_mul * f[el.attack_stat as usize]
                + el.attack_power_mul * power
                + el.attack_add,
            g.attack,
        ),
        defense: plus(r.defense_per_agility * agility, g.defense),
        accuracy: plus(el.accuracy_per_agility * agility, g.accuracy),
        evasion: plus(el.evasion_per_agility * agility, g.evasion),
        crit: plus(r.crit_base + agility / el.crit_agility_divisor, g.crit),
        max_hp: plus(el.hp_per_vitality as f64 * vitality, g.hp),
        heart: r.heart_per_vitality * vitality,
        yin: r.yin_per_sqrt_inner * inner.sqrt(),
        peach: r.peach_base + r.peach_per_power * power,
    }
}

/// HP không vượt mức tối đa (sau khi cởi đồ hay đổi công thức).
pub fn clamp(cat: &Catalog, p: &mut Player) {
    let s = of(cat, p);
    p.character.hp = p.character.hp.min(s.max_hp);
}

/// Hồi đầy HP (lên cấp).
pub fn refill(cat: &Catalog, p: &mut Player) {
    p.character.hp = of(cat, p).max_hp;
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::store::{Character, Equipped};

    fn player(element: u8, level: u16, alloc: [u16; 4]) -> Player {
        Player {
            character: Character {
                element,
                level,
                alloc,
                ..Default::default()
            },
            bag: Vec::new(),
            quests: Vec::new(),
            equipment: Vec::new(),
            skills: Vec::new(),
            daily: Default::default(),
        }
    }

    /// Các mẫu đo trên game gốc (docs/app/user-data.md, 12-skills-items.md).
    #[test]
    fn matches_the_measured_characters() {
        let cat = Catalog::sample();
        // manina (Hỏa) cấp 3: tiềm năng [22, 10, 10, 12] (2 điểm vào Cường Lực), Tấn công 22, P.Thủ 5 (chưa tính
        // nón +4), Chính xác 30, Né tránh 20, Chí mạng 6.
        let s = of(&cat, &player(1, 3, [2, 0, 0, 0]));
        assert_eq!(s.potentials, [22, 10, 10, 12]);
        assert_eq!(
            (s.attack, s.defense, s.accuracy, s.evasion, s.crit, s.max_hp),
            (22, 5, 30, 20, 6, 72)
        );
        // Nick thứ hai (Thủy) cấp 2: [10, 20, 10, 11], Chính xác 40, Né tránh 60, Chí mạng 7.
        let s = of(&cat, &player(4, 2, [0; 4]));
        assert_eq!(s.potentials, [10, 20, 10, 11]);
        assert_eq!(
            (s.attack, s.defense, s.accuracy, s.evasion, s.crit, s.max_hp),
            (13, 10, 40, 60, 7, 55)
        );
        // manina cấp 21 với Cường Lực 32, Thể Lực 30: Tấn công 32, HP 180.
        let s = of(&cat, &player(1, 21, [12, 0, 0, 0]));
        assert_eq!((s.attack, s.max_hp), (32, 180));
        // Hàng 3 viên: Thể Lực 31 hồi 11 HP; Cường Lực 27 nạp 15 nộ; Nội Lực 10 nạp 6 nội lực.
        let s = of(&cat, &player(1, 22, [7, 0, 0, 0]));
        assert_eq!((s.potentials[0], s.potentials[3]), (27, 31));
        assert_eq!((3.0 * s.heart).round(), 11.0);
        assert_eq!((3.0 * s.peach).round(), 15.0);
        assert_eq!((3.0 * s.yin).round(), 6.0);
    }

    #[test]
    fn lightning_matches_the_measured_character_and_gear_adds_up() {
        let cat = Catalog::sample();
        // Hello123 (Lôi) đo trên game gốc: cấp 3 tiềm năng [11, 10, 20, 12] (1 điểm Cường Lực của nhiệm vụ),
        // Tấn công 9, P.Thủ 5, Chính xác 30, Né tránh 15, Chí mạng 6, HP 48.
        let s = of(&cat, &player(2, 3, [1, 0, 0, 0]));
        assert_eq!(s.potentials, [11, 10, 20, 12]);
        assert_eq!(
            (s.attack, s.defense, s.accuracy, s.evasion, s.crit, s.max_hp),
            (9, 5, 30, 15, 6, 48)
        );
        // Cấp 6, Thân Pháp 29: Tấn công 24, P.Thủ 14, Chính xác 87, Né tránh 43, Chí mạng 8, HP 60.
        let mut p = player(2, 6, [1, 19, 0, 0]);
        let s = of(&cat, &p);
        assert_eq!(
            (s.attack, s.defense, s.accuracy, s.evasion, s.crit, s.max_hp),
            (24, 14, 87, 43, 8, 60)
        );
        // Kiếm gỗ (+2 tấn công), Áo vải (+1 phòng thủ, +20 HP).
        p.equipment = vec![
            Equipped {
                slot: 0,
                item_id: 3,
                durability: 60,
                ..Default::default()
            },
            Equipped {
                slot: 1,
                item_id: 4,
                durability: 1,
                ..Default::default()
            },
        ];
        let s2 = of(&cat, &p);
        assert_eq!(
            (s2.attack, s2.defense, s2.max_hp),
            (s.attack + 2, s.defense + 1, s.max_hp + 20)
        );
        p.character.hp = 9999;
        clamp(&cat, &mut p);
        assert_eq!(p.character.hp, s2.max_hp);
        // Áo vải hỏng (độ bền 0): không cộng gì nữa, HP bị giới hạn lại.
        p.equipment[1].durability = 0;
        let s3 = of(&cat, &p);
        assert_eq!((s3.defense, s3.max_hp), (s.defense, s.max_hp));
        clamp(&cat, &mut p);
        assert_eq!(p.character.hp, s.max_hp);
    }

    #[test]
    fn huge_rules_stop_at_the_database_limit() {
        let mut cat = Catalog::sample();
        cat.elements[0].hp_per_vitality = crate::world::VALUE_MAX;
        let p = player(1, 150, [0, 0, 0, u16::MAX]);
        assert_eq!(of(&cat, &p).max_hp, STAT_MAX);
    }

    #[test]
    fn upgraded_gear_adds_about_twenty_percent_a_level() {
        assert_eq!([0, 1, 2].map(|n| plus_stat(16, n)), [16, 19, 22]);
        assert_eq!([0, 1, 2].map(|n| plus_stat(17, n)), [17, 20, 24]);
        assert_eq!(plus_stat(1, 1), 2, "ít nhất +1 mỗi cấp");
        assert_eq!(plus_stat(0, 16), 0);
        assert_eq!(plus_stat(100, 16), 420);
    }
}
