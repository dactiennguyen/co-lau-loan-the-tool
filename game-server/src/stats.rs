//! Chỉ số của nhân vật, tính từ cấp, điểm tiềm năng đã cộng và đồ đang mặc. Không lưu vào database: đổi công
//! thức trong `[character]`, `[battle]` hay chỉ số đồ trong `[[item]]` là mọi nhân vật đổi theo.

use crate::store::Player;
use crate::world::Catalog;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Stats {
    /// Sát thương mỗi viên kiếm.
    pub attack: u32,
    /// Bớt bấy nhiêu sát thương mỗi viên kiếm đối thủ ăn (còn ít nhất 1).
    pub defense: u32,
    pub max_hp: u32,
    pub max_mp: u32,
}

pub fn of(cat: &Catalog, p: &Player) -> Stats {
    let c = &p.character;
    let r = &cat.character;
    let b = &cat.battle;
    let above_1 = c.level.max(1) as u32 - 1;
    let [strength, vitality, energy, defense] = c.alloc.map(|v| v as u32);
    let mut s = Stats {
        attack: b.player_attack_base
            + b.player_attack_per_level * c.level as u32
            + r.attack_per_strength * strength,
        defense: r.defense_per_point * defense,
        max_hp: r.hp_base + r.hp_per_level * above_1 + r.hp_per_vitality * vitality,
        max_mp: r.mp_base + r.mp_per_level * above_1 + r.mp_per_energy * energy,
    };
    for e in &p.equipment {
        if let Some(eq) = cat.item(e.item_id).and_then(|i| i.equip.as_ref()) {
            s.attack += eq.attack;
            s.defense += eq.defense;
            s.max_hp += eq.hp;
            s.max_mp += eq.mp;
        }
    }
    s
}

/// HP, nội lực không vượt mức tối đa (sau khi cởi đồ hay đổi công thức).
pub fn clamp(cat: &Catalog, p: &mut Player) {
    let s = of(cat, p);
    p.character.hp = p.character.hp.min(s.max_hp);
    p.character.mp = p.character.mp.min(s.max_mp);
}

/// Hồi đầy HP và nội lực (lên cấp).
pub fn refill(cat: &Catalog, p: &mut Player) {
    let s = of(cat, p);
    p.character.hp = s.max_hp;
    p.character.mp = s.max_mp;
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::store::{Character, Equipped};

    #[test]
    fn level_points_and_gear_add_up() {
        let cat = Catalog::builtin();
        let mut p = Player {
            character: Character {
                level: 1,
                ..Default::default()
            },
            bag: Vec::new(),
            quests: Vec::new(),
            equipment: Vec::new(),
            skills: Vec::new(),
        };
        assert_eq!(
            of(&cat, &p),
            Stats {
                attack: 5,
                defense: 0,
                max_hp: 100,
                max_mp: 50
            }
        );
        p.character.level = 3;
        p.character.alloc = [2, 1, 1, 3];
        // Kiếm gỗ (+2 sức đánh), Áo vải (+1 phòng thủ, +20 HP).
        p.equipment = vec![
            Equipped {
                slot: 0,
                item_id: 3,
            },
            Equipped {
                slot: 1,
                item_id: 4,
            },
        ];
        assert_eq!(
            of(&cat, &p),
            Stats {
                attack: 4 + 3 + 2 * 2 + 2,
                defense: 3 + 1,
                max_hp: 100 + 40 + 10 + 20,
                max_mp: 50 + 20 + 5
            }
        );
        p.character.hp = 9999;
        clamp(&cat, &mut p);
        assert_eq!(p.character.hp, 170);
    }
}
