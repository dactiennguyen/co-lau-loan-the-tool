use super::*;
use crate::model::{Character, Equipped};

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
        welfare: Default::default(),
    }
}

// Đo trên game gốc: docs/app/user-data.md, 12-skills-items.md.
#[test]
fn matches_the_measured_characters() {
    let cat = Catalog::sample();
    // Đo manina (Hỏa) cấp 3: Tấn công 22, P.Thủ 5 (chưa tính nón +4), Chính xác 30, Né tránh 20, Chí mạng 6.
    let s = of(&cat, &player(1, 3, [2, 0, 0, 0]));
    assert_eq!(s.potentials, [22, 10, 10, 12]);
    assert_eq!(
        (s.attack, s.defense, s.accuracy, s.evasion, s.crit, s.max_hp),
        (22, 5, 30, 20, 6, 72)
    );
    // Đo nick thứ hai (Thủy) cấp 2: Chính xác 40, Né tránh 60, Chí mạng 7.
    let s = of(&cat, &player(4, 2, [0; 4]));
    assert_eq!(s.potentials, [10, 20, 10, 11]);
    assert_eq!(
        (s.attack, s.defense, s.accuracy, s.evasion, s.crit, s.max_hp),
        (13, 10, 40, 60, 7, 55)
    );
    let s = of(&cat, &player(1, 21, [12, 0, 0, 0]));
    assert_eq!((s.attack, s.max_hp), (32, 180));
    let s = of(&cat, &player(1, 22, [7, 0, 0, 0]));
    assert_eq!((s.potentials[0], s.potentials[3]), (27, 31));
    assert_eq!((3.0 * s.heart).round(), 11.0);
    assert_eq!((3.0 * s.peach).round(), 15.0);
    assert_eq!((3.0 * s.yin).round(), 6.0);
}

#[test]
fn lightning_matches_the_measured_character_and_gear_adds_up() {
    let cat = Catalog::sample();
    // Đo Hello123 (Lôi) cấp 3: Tấn công 9, P.Thủ 5, Chính xác 30, Né tránh 15, Chí mạng 6, HP 48.
    let s = of(&cat, &player(2, 3, [1, 0, 0, 0]));
    assert_eq!(s.potentials, [11, 10, 20, 12]);
    assert_eq!(
        (s.attack, s.defense, s.accuracy, s.evasion, s.crit, s.max_hp),
        (9, 5, 30, 15, 6, 48)
    );
    let mut p = player(2, 6, [1, 19, 0, 0]);
    let s = of(&cat, &p);
    assert_eq!(
        (s.attack, s.defense, s.accuracy, s.evasion, s.crit, s.max_hp),
        (24, 14, 87, 43, 8, 60)
    );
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
    p.equipment[1].durability = 0;
    let s3 = of(&cat, &p);
    assert_eq!((s3.defense, s3.max_hp), (s.defense, s.max_hp));
    clamp(&cat, &mut p);
    assert_eq!(p.character.hp, s.max_hp);
}

#[test]
fn huge_rules_stop_at_the_database_limit() {
    let mut cat = Catalog::sample();
    cat.elements[0].hp_per_vitality = crate::data::VALUE_MAX;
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
