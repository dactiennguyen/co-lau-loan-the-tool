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
        titles: Vec::new(),
        stash: Vec::new(),
        outbox: Vec::new(),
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

/// Luật chỉ số game gốc [Đo] cho các test so với nhân vật đo: hệ số từng hệ (bằng tests/sample-world.toml), hệ số phẩm
/// chất, thưởng đúng hệ và bộ cùng hệ trước 12/12. world.toml giờ là số chủ game chọn (admin production 12/12: Lôi khởi
/// đầu Thân Pháp 20 thay Nội Lực 20, Lôi 10 sinh lực mỗi Thể Lực thay 4, đồ Hiếm ×110%, bộ 2/4/6 món…).
fn goc_rules(cat: &mut Catalog) {
    cat.elements = Catalog::sample().elements;
    cat.gear.quality_percent = [100, 100, 115, 130];
    cat.gear.element_match_percent = [0, 0, 5, 5];
    cat.gear.sets = crate::gear::GearRules::default().sets;
}

/// (mã, ô, tấn công, phòng thủ, thân pháp, nội lực, sinh lực, chí mạng)
type Worn = (u32, u8, u32, u32, u32, u32, u32, u32);

/// Nhân vật Lôi cấp 121 đo 30/11 (MN1): 6 món Lôi bậc 51 +6 Hiếm. Chỉ số món là tổng đo được (`s2c/9`), đặt thẳng vào
/// bảng vật phẩm như món cố định để khỏi phụ thuộc mã bốc. Luật chỉ số game gốc (`goc_rules`).
fn measured_lightning(quality: u8) -> (Catalog, Player) {
    let mut cat = Catalog::measured();
    goc_rules(&mut cat);
    // (mã, ô, tấn công, phòng thủ, thân pháp, nội lực, sinh lực, chí mạng)
    let worn: [Worn; 6] = [
        (130, 0, 0, 43, 47, 0, 0, 0),  // Vòng Anh Hùng
        (229, 1, 0, 49, 39, 0, 0, 0),  // Giáp Anh Hùng
        (286, 2, 62, 0, 39, 41, 0, 0), // Kiếm Anh Hùng
        (366, 3, 52, 0, 0, 0, 0, 6),   // Nhẫn Quỷ
        (689, 8, 0, 45, 0, 0, 483, 0), // Giày Anh Hùng
        (711, 9, 48, 0, 0, 0, 0, 7),   // Dây Chuyền Chữ Thập
    ];
    let mut p = player(2, 121, [0, 480, 0, 0]);
    for (id, slot, attack, defense, agility, inner, hp, crit) in worn {
        let it = cat.items.iter_mut().find(|i| i.id == id).unwrap();
        let eq = it.equip.as_mut().unwrap();
        *eq = EquipDef {
            slot: eq.slot,
            level: eq.level,
            gender: eq.gender,
            durability: eq.durability,
            fixed: true,
            attack,
            defense,
            agility,
            inner,
            hp,
            crit,
            ..Default::default()
        };
        p.equipment.push(Equipped {
            slot,
            item_id: id,
            durability: 30,
            element: 2,
            quality,
            ..Default::default()
        });
    }
    (cat, p)
}

#[test]
fn a_high_level_lightning_character_matches_the_game_and_gets_no_bonus_from_rare_gear() {
    // Game: Tấn công 655, P.Thủ 444, Chính xác 1.845, Né tránh 922, Chí mạng 43, HP 1.003 (6 món Lôi Hiếm, nhân vật Lôi).
    let (cat, p) = measured_lightning(1);
    let s = of(&cat, &p);
    assert_eq!(s.potentials, [10, 615, 61, 130]);
    assert_eq!(
        (s.attack, s.defense, s.accuracy, s.evasion, s.crit, s.max_hp),
        (655, 444, 1_845, 922, 43, 1_003)
    );
    assert!(
        crate::gear::active_set(&cat, &p).is_none(),
        "đồ Hiếm không tính bộ"
    );
}

#[test]
fn crit_from_agility_stops_at_thirty() {
    // Trần crit_base_max 30 của world.toml; Lôi khởi đầu Thân Pháp 10 như game gốc (`goc_rules`).
    let mut cat = Catalog::measured();
    goc_rules(&mut cat);
    // ⌊5 + 200 / 8⌋ = 30 vừa chạm trần; 615 vẫn 30.
    assert_eq!(of(&cat, &player(2, 1, [0, 190, 0, 0])).crit, 30);
    assert_eq!(of(&cat, &player(2, 1, [0, 182, 0, 0])).crit, 29);
    assert_eq!(of(&cat, &player(2, 1, [0, 605, 0, 0])).crit, 30);
}

#[test]
fn four_fine_items_of_one_element_make_a_set_and_matching_items_add_five_percent() {
    let (cat, rare) = measured_lightning(1);
    let base = of(&cat, &rare);
    let (mut cat, mut p) = measured_lightning(2);
    // Mặc định chỉ Sử Thi kích bộ (`active_quality` 3), còn đúng hệ thì Quý cũng +5% (chủ game đặt 07/12, như game gốc).
    // Đúng hệ 5% của mỗi món Quý: thân pháp 47, 39, 39 → +2, +2, +2 (làm tròn); tấn công 62, 52, 48 → +3, +3, +2.
    let s = of(&cat, &p);
    assert_eq!(s.potentials[1], 615 + 6, "Quý: thưởng đúng hệ");
    assert_eq!(
        crate::gear::set_percent(&cat, &p),
        (0, 0),
        "Quý: không thành bộ"
    );
    // Cơ chế khi Quý kích cả bộ (`active_quality` 2, như game gốc).
    cat.gear.active_quality = 2;
    let s = of(&cat, &p);
    assert_eq!(s.potentials[1], 615 + 6);
    let attack = (0.8 * 621.0 + 0.15625 * 10.0) as u32 + 162 + 8;
    // Sáu món Quý cùng hệ: bậc 4 (+8%) cộng "thêm" bậc 6 (+4%) = +12% [Đo 05/12].
    assert_eq!(crate::gear::set_percent(&cat, &p), (12, 12));
    assert_eq!(s.attack, attack * 112 / 100, "bộ 6 món: +12% tấn công");
    assert!(s.max_hp > base.max_hp * 112 / 100);
    // Năm món Quý: chỉ bậc 4 món.
    p.equipment[5].quality = 1;
    assert_eq!(
        crate::gear::active_set(&cat, &p).map(|(_, t)| t.need),
        Some(4)
    );
    assert_eq!(crate::gear::set_percent(&cat, &p), (8, 8));
    // Ba món Quý còn độ bền, ba món Hiếm: chưa đủ bộ.
    for e in p.equipment.iter_mut().skip(3) {
        e.quality = 1;
    }
    assert!(crate::gear::active_set(&cat, &p).is_none());
    // Đủ 4 Quý nhưng một món hỏng: không tính.
    p.equipment[3].quality = 2;
    assert!(crate::gear::active_set(&cat, &p).is_some());
    p.equipment[3].durability = 0;
    assert!(crate::gear::active_set(&cat, &p).is_none());
    // Khác hệ nhân vật: không có 5%, và sáu món Quý hệ Thủy trên nhân vật Lôi không thành bộ (game gốc chỉ đếm món
    // cùng hệ nhân vật): chỉ số như đồ Hiếm.
    let (mut cat, mut p) = measured_lightning(2);
    cat.gear.active_quality = 2;
    for e in &mut p.equipment {
        e.element = 4;
    }
    let s = of(&cat, &p);
    assert_eq!(s.potentials[1], 615);
    assert!(crate::gear::active_set(&cat, &p).is_none());
    assert_eq!(s.max_hp, 1_003);
    // Bốn món Lôi Quý, hai món Thủy Quý: bộ 4 món của hệ Lôi, không phải 6.
    for e in p.equipment.iter_mut().take(4) {
        e.element = 2;
    }
    assert_eq!(
        crate::gear::active_set(&cat, &p).map(|(el, t)| (el, t.need)),
        Some((2, 4))
    );
}

/// Bảng "Thông tin" của người khác: tiềm năng gốc không gồm đồ, phần đồ cộng = tổng − gốc (`docs/rules/social.md`).
#[test]
fn base_potentials_leave_out_gear() {
    let cat = Catalog::sample();
    let mut p = player(2, 6, [1, 19, 0, 0]);
    let bare = of(&cat, &p).potentials;
    assert_eq!(base_potentials(&cat, &p), bare);
    p.equipment = vec![Equipped {
        slot: 0,
        item_id: 3,
        durability: 60,
        ..Default::default()
    }];
    assert_eq!(base_potentials(&cat, &p), bare);
    let worn = of(&cat, &p).potentials;
    assert!(worn.iter().zip(bare).all(|(w, b)| *w >= b));
}

/// Bảo thạch cộng thẳng vào dòng của món, sao nhân cả dòng; thưởng "Đúng hệ" vẫn tính trên gốc + +N (chủ game duyệt 25/12).
#[test]
fn gems_and_stars_count_in_the_stats_but_not_in_the_element_match_bonus() {
    use crate::gear::Stat;
    use crate::model::Gems;
    let (cat, mut p) = measured_lightning(2);
    let before = of(&cat, &p);
    let e = p.equipment[0];
    let agility = |gems: &Gems| {
        crate::gear::item_lines(&cat, e.item_id, e.roll, e.quality, e.plus, gems)
            .into_iter()
            .find(|l| l.stat == Stat::Agility)
            .unwrap()
    };
    let raw = agility(&Gems::NONE).total();
    // Thân Pháp cấp 6: +12.
    p.equipment[0].gems = Gems {
        holes: 1,
        stars: 0,
        sockets: [Gems::socket(2, 6), 0, 0, 0, 0, 0],
    };
    assert_eq!(of(&cat, &p).potentials[1], before.potentials[1] + 12);
    // 10 sao: cả dòng (gốc + đá) +10%; thưởng đúng hệ không đổi.
    p.equipment[0].gems.stars = 10;
    let line = agility(&p.equipment[0].gems);
    assert_eq!(line.total(), (raw + 12) * 110 / 100);
    assert_eq!(
        of(&cat, &p).potentials[1],
        before.potentials[1] + line.total() - raw
    );
}
