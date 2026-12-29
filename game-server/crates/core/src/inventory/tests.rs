use super::*;
use crate::action::{CommonError, CommonNotice, GameError, Notice, Outcome};
use crate::common::time::{DAY_MS, HOUR_MS};
use crate::data::{Catalog, EquipSlot};
use crate::items::{self, starter_bag};
use crate::model::{BagItem, Character, Equipped, Player};
use crate::stats;
use InventoryError as E;
use InventoryNotice as N;

fn player(cat: &Catalog) -> Player {
    Player {
        character: Character {
            element: 1, // Hỏa: HP 6 × Thể Lực, cấp 1 là 60
            level: 1,
            hp: 10,
            map: 1,
            x: 880,
            y: 400, // cạnh Thợ Rèn (900, 400)
            ..Default::default()
        },
        bag: starter_bag(cat), // ô 0 bình máu ×10, ô 1 bình nội lực ×10, ô 2 kiếm gỗ, ô 3 áo vải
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

#[test]
fn potions_heal_up_to_the_max() {
    let cat = Catalog::sample();
    let mut p = player(&cat);
    let mut out = Outcome::default();
    use_item(&cat, &mut p, 0, &mut out).unwrap();
    assert_eq!(
        (p.character.hp, items::count(&p.bag, 1)),
        (60, 9),
        "chỉ hồi tới mức tối đa"
    );
    assert_eq!(
        out.notices,
        [Notice::from(N::Healed {
            item: "Bình máu nhỏ".into(),
            hp: 50
        })]
    );
    assert_eq!(
        use_item(&cat, &mut p, 0, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::HpFull)
    );
    assert_eq!(
        use_item(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::BattleOnly {
            item: "Bình nội lực nhỏ".into()
        })
    );
    assert_eq!(
        use_item(&cat, &mut p, 2, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::NotUsable {
            item: "Kiếm gỗ".into()
        })
    );
    assert_eq!(items::count(&p.bag, 1), 9);
}

#[test]
fn equip_swaps_and_unequip_needs_room() {
    let cat = Catalog::sample();
    let mut p = player(&cat);
    equip(&cat, &mut p, 2, &mut Outcome::default()).unwrap(); // kiếm gỗ
    equip(&cat, &mut p, 3, &mut Outcome::default()).unwrap(); // áo vải
    assert_eq!(
        p.equipment,
        [
            Equipped {
                slot: 0,
                item_id: 3,
                durability: 60,
                locked: true,
                ..Default::default()
            },
            Equipped {
                slot: 1,
                item_id: 4,
                durability: 60,
                locked: true,
                ..Default::default()
            }
        ]
    );
    assert_eq!(stats::of(&cat, &p).max_hp, 60 + 20);
    assert_eq!(
        equip(&cat, &mut p, 0, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::NotWearable {
            item: "Bình máu nhỏ".into()
        })
    );
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(6, 1)]);
    let slot = p.bag.iter().find(|b| b.item_id == 6).unwrap().slot;
    assert_eq!(
        equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::LevelToWear {
            level: 5,
            item: "Kiếm sắt".into()
        })
    );
    p.character.level = 5;
    equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
    assert_eq!(items::at(&p.bag, slot).unwrap().item_id, 3);
    assert_eq!(p.equipment[0].item_id, 6);

    p.character.hp = 104;
    unequip(&cat, &mut p, 1, &mut Outcome::default()).unwrap();
    assert_eq!(p.character.hp, 84);
    assert_eq!(
        unequip(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::EquipSlotEmpty { slot: "áo".into() })
    );
    while items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(5, 1)]) {}
    assert_eq!(
        unequip(&cat, &mut p, 0, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::BagFullUnequip)
    );
}

#[test]
fn durability_travels_with_the_item() {
    let cat = Catalog::sample();
    let mut p = player(&cat);
    p.character.level = 5;
    equip(&cat, &mut p, 2, &mut Outcome::default()).unwrap(); // kiếm gỗ
    p.equipment[0].durability = 0;
    unequip(&cat, &mut p, 0, &mut Outcome::default()).unwrap();
    assert_eq!(items::at(&p.bag, 2).unwrap().durability, 0);
    equip(&cat, &mut p, 2, &mut Outcome::default()).unwrap();
    assert_eq!(p.equipment[0].durability, 0);
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(6, 1)]);
    let slot = p.bag.iter().find(|b| b.item_id == 6).unwrap().slot;
    equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
    assert_eq!(
        items::at(&p.bag, slot).unwrap(),
        BagItem {
            slot,
            item_id: 3,
            qty: 1,
            durability: 0,
            locked: true,
            ..Default::default()
        },
        "mặc rồi thì khoá giao dịch, cởi ra vẫn khoá"
    );
    assert_eq!(p.equipment[0].durability, 60);
}

#[test]
fn repair_costs_one_hammer_and_fills_the_durability() {
    let cat = Catalog::sample();
    let mut p = player(&cat);
    equip(&cat, &mut p, 3, &mut Outcome::default()).unwrap(); // áo vải (+20 HP)
    p.equipment[0].durability = 0;
    assert_eq!(stats::of(&cat, &p).max_hp, 60, "áo hỏng không cộng HP");
    let fix = |p: &mut Player, place, slot| repair(&cat, p, place, slot, &mut Outcome::default());
    assert_eq!(
        fix(&mut p, 0, 1).unwrap_err(),
        GameError::from(E::NeedHammers { need: 1 })
    );
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(10002, 2)]);
    assert_eq!(
        fix(&mut p, 0, 0).unwrap_err(),
        GameError::from(E::EquipSlotEmpty {
            slot: "vũ khí".into()
        })
    );
    assert_eq!(
        fix(&mut p, 1, 0).unwrap_err(),
        GameError::from(E::NoDurability {
            item: "Bình máu nhỏ".into()
        })
    );
    let mut out = Outcome::default();
    repair(&cat, &mut p, 0, 1, &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(N::Repaired {
            item: "Áo vải".into(),
            max: 60
        })]
    );
    assert!(out.bag_changed && out.durability_changed && out.character_changed);
    assert_eq!(p.equipment[0].durability, 60);
    assert_eq!(items::count(&p.bag, 10002), 1);
    assert_eq!(stats::of(&cat, &p).max_hp, 80);
    assert_eq!(
        fix(&mut p, 0, 1).unwrap_err(),
        GameError::from(E::FullyRepaired {
            item: "Áo vải".into(),
            max: 60
        })
    );
    p.bag
        .iter_mut()
        .find(|b| b.item_id == 3)
        .unwrap()
        .durability = 5;
    let slot = p.bag.iter().find(|b| b.item_id == 3).unwrap().slot;
    fix(&mut p, 1, slot).unwrap();
    assert_eq!(items::at(&p.bag, slot).unwrap().durability, 60);
    assert_eq!(items::count(&p.bag, 10002), 0);
}

#[test]
fn repair_takes_the_items_own_hammer_count_across_stacks() {
    let cat = Catalog::measured();
    assert_eq!(cat.hammers(393), 5, "Cánh Tiên");
    assert_eq!(cat.hammers(375), 0, "Luyện Ngục Tầng 1");
    assert_eq!(cat.hammers(54), 1, "Nón Âu Lạc");
    let worn = |item_id, durability| BagItem {
        slot: 0,
        item_id,
        qty: 1,
        durability,
        ..Default::default()
    };
    let mut p = real_player(&[(1, 10002, 3)]);
    p.bag.insert(0, worn(393, 10));
    let fix = |p: &mut Player| repair(&cat, p, 1, 0, &mut Outcome::default());
    assert_eq!(
        fix(&mut p).unwrap_err(),
        GameError::from(E::NeedHammers { need: 5 })
    );
    assert_eq!(items::count(&p.bag, 10002), 3, "thiếu búa thì không trừ");
    p.bag.push(BagItem {
        slot: 2,
        item_id: 10002,
        qty: 4,
        locked: true,
        ..Default::default()
    });
    let mut out = Outcome::default();
    repair(&cat, &mut p, 1, 0, &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(N::Repaired {
            item: "Cánh Tiên".into(),
            max: 300
        })]
    );
    assert_eq!(items::at(&p.bag, 0).unwrap().durability, 300);
    assert_eq!(
        (items::at(&p.bag, 1).map(|b| b.qty), items::at(&p.bag, 2)),
        (Some(2), None),
        "lấy từ ô số lớn nhất trước, hết ô thì sang ô kế dưới"
    );
    let mut p = real_player(&[(1, 10002, 9)]);
    p.bag.insert(0, worn(375, 0));
    assert_eq!(fix(&mut p).unwrap_err(), GameError::from(E::NotRepairable));
    assert_eq!(items::count(&p.bag, 10002), 9);
}

#[test]
fn exp_x2_lasts_24_hours_and_stacks() {
    let cat = Catalog::sample();
    let mut p = player(&cat);
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(7, 2)]);
    let slot = p.bag.iter().find(|b| b.item_id == 7).unwrap().slot;
    let t0 = 1_795_297_931_886; // monoko dùng Tăng Kinh Nghiệm (F3)
    let mut out = Outcome::default();
    use_item_at(&cat, &mut p, slot, t0, &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(N::ExpX2 {
            item: "Tăng Kinh Nghiệm".into(),
            hours: 24,
            minutes: 0
        })]
    );
    assert!(out.effects_changed && out.bag_changed && out.character_changed);
    assert_eq!(exp_x2_left(&p.character, t0), 24 * HOUR_MS);
    // Đo: còn 8 giờ 23 phút, dùng thêm thành 32 giờ 23 phút.
    let t1 = 1_795_354_096_400;
    let mut out = Outcome::default();
    use_item_at(&cat, &mut p, slot, t1, &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(N::ExpX2 {
            item: "Tăng Kinh Nghiệm".into(),
            hours: 32,
            minutes: 23
        })]
    );
    assert_eq!(items::count(&p.bag, 7), 0);
    let mut p = player(&cat);
    p.character.exp_x2_until = t0;
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(7, 1)]);
    let slot = p.bag.iter().find(|b| b.item_id == 7).unwrap().slot;
    use_item_at(&cat, &mut p, slot, t1, &mut Outcome::default()).unwrap();
    assert_eq!(exp_x2_left(&p.character, t1), 24 * HOUR_MS);
}

/// Bình Kinh Nghiệm (docs/rules/items.md#bình-kinh-nghiệm): nhận ngay `use.exp`, lên cấp như EXP nhiệm vụ; x2 EXP không nhân,
/// Ẩn Binh Phù không chặn; cấp tối đa đầy thanh thì từ chối và giữ bình.
#[test]
fn exp_potions_give_their_exp_at_once() {
    let cat = Catalog::measured();
    let small = cat
        .item(919)
        .and_then(|i| i.use_effect.as_ref())
        .unwrap()
        .exp;
    assert_eq!(small, 1_000_000);
    let mut p = player(&cat);
    let (level, points) = (p.character.level, p.character.points);
    p.character.exp_x2_until = u64::MAX;
    p.character.exp_lock_until = u64::MAX;
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(919, 2)]);
    let slot = p.bag.iter().find(|b| b.item_id == 919).unwrap().slot;
    let mut out = Outcome::default();
    use_item_at(&cat, &mut p, slot, 1_000, &mut out).unwrap();
    let mut want = Character {
        level,
        exp: 0,
        ..Character::default()
    };
    let up = crate::characters::gain_exp(&mut want, small, &cat);
    assert!(up > 0);
    assert_eq!(
        (p.character.level, p.character.exp),
        (want.level, want.exp),
        "không x2, không bị phù chặn"
    );
    assert_eq!(
        p.character.points - points,
        up as u32 * cat.character.points_per_level
    );
    assert_eq!(
        out.notices,
        [
            Notice::from(N::ExpGained {
                item: "Bình Kinh Nghiệm Nhỏ".into(),
                exp: "1.000.000".into()
            }),
            Notice::from(CommonNotice::LevelUp { level: want.level }),
        ]
    );
    assert!(out.bag_changed && out.character_changed && !out.effects_changed);
    assert_eq!(items::count(&p.bag, 919), 1);

    // Cấp tối đa: thanh chưa đầy thì đầy tới mức giữ được, đầy rồi thì từ chối và giữ bình.
    let max = cat.max_level();
    p.character.level = max;
    let cap = cat.exp_to_next(max);
    assert!(
        cap > small,
        "bảng EXP đo: thanh cấp tối đa lớn hơn một bình nhỏ"
    );
    p.character.exp = cap - 10;
    let mut out = Outcome::default();
    use_item_at(&cat, &mut p, slot, 1_000, &mut out).unwrap();
    assert_eq!(p.character.exp, cap);
    assert_eq!(
        out.notices,
        [Notice::from(N::ExpGained {
            item: "Bình Kinh Nghiệm Nhỏ".into(),
            exp: "10".into()
        })],
        "chỉ báo phần nhận được"
    );
    p.character.exp = cap;
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(920, 1)]);
    let big = p.bag.iter().find(|b| b.item_id == 920).unwrap().slot;
    assert_eq!(
        use_item_at(&cat, &mut p, big, 1_000, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::ExpFull)
    );
    assert_eq!(items::count(&p.bag, 920), 1);
}

/// Ẩn Binh Phù (docs/rules/items.md#khoá-exp): 7, 30 ngày từ lúc dùng, dùng thêm thì cộng dồn, hết hạn thì tính lại từ đầu.
#[test]
fn exp_lock_charms_run_for_days_and_stack() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(731, 2), (732, 1)]);
    let slot = |p: &Player, id| p.bag.iter().find(|b| b.item_id == id).unwrap().slot;
    let t0 = 1_795_297_931_886;
    let mut out = Outcome::default();
    let s7 = slot(&p, 731);
    use_item_at(&cat, &mut p, s7, t0, &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(N::ExpLocked {
            item: "Ẩn Binh Phù (7 ngày)".into(),
            days: 7,
            hours: 0
        })]
    );
    assert!(out.effects_changed && out.bag_changed && out.character_changed);
    assert_eq!(exp_lock_left(&p.character, t0), 7 * DAY_MS);
    assert_eq!(p.character.exp_x2_until, 0, "không đụng x2 EXP");
    // Một ngày một giờ sau dùng loại 30 ngày: còn 5 ngày 23 giờ + 30 ngày.
    let t1 = t0 + DAY_MS + HOUR_MS;
    let mut out = Outcome::default();
    let s30 = slot(&p, 732);
    use_item_at(&cat, &mut p, s30, t1, &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(N::ExpLocked {
            item: "Ẩn Binh Phù (30 ngày)".into(),
            days: 35,
            hours: 23
        })]
    );
    let t2 = t0 + 100 * DAY_MS;
    assert_eq!(exp_lock_left(&p.character, t2), 0, "đã hết hạn");
    use_item_at(&cat, &mut p, s7, t2, &mut Outcome::default()).unwrap();
    assert_eq!(exp_lock_left(&p.character, t2), 7 * DAY_MS);
    assert_eq!(items::count(&p.bag, 731) + items::count(&p.bag, 732), 0);

    // Gỡ sớm: hết khoá ngay, không trả món; gỡ lần nữa thì không có gì đổi.
    let mut out = Outcome::default();
    end_exp_lock(&mut p, t2 + 1, &mut out).unwrap();
    assert_eq!(out.notices, [Notice::from(N::ExpUnlocked)]);
    assert!(out.effects_changed && out.character_changed && !out.bag_changed);
    assert_eq!(p.character.exp_lock_until, 0);
    let mut out = Outcome::default();
    end_exp_lock(&mut p, t2 + 2, &mut out).unwrap();
    assert!(out.notices.is_empty() && !out.effects_changed);
}

#[test]
fn hoan_linh_duoc_heals_a_quarter_of_max_hp() {
    let cat = Catalog::sample();
    let mut p = player(&cat); // HP 10/60
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(0, 1)]);
    let slot = p.bag.iter().find(|b| b.item_id == 0).unwrap().slot;
    let mut out = Outcome::default();
    use_item(&cat, &mut p, slot, &mut out).unwrap();
    assert_eq!(p.character.hp, 10 + 15, "⌊25% × 60⌋");
    assert_eq!(
        out.notices,
        [Notice::from(N::Healed {
            item: "Hoàn Linh Dược".into(),
            hp: 15
        })]
    );
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(10001, 1)]);
    let slot = p.bag.iter().find(|b| b.item_id == 10001).unwrap().slot;
    assert_eq!(
        use_item(&cat, &mut p, slot, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::BattleOnly {
            item: "Kim Đan Dược".into()
        })
    );
}

#[test]
fn drop_and_sort_the_bag() {
    let cat = Catalog::sample();
    let mut p = player(&cat);
    let mut out = Outcome::default();
    drop_item(&cat, &mut p, 1, &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(N::DroppedMany {
            item: "Bình nội lực nhỏ".into(),
            qty: 10
        })]
    );
    assert_eq!(
        drop_item(&cat, &mut p, 1, &mut Outcome::default()).unwrap_err(),
        GameError::from(CommonError::SlotEmpty)
    );
    assert_eq!(p.bag.iter().map(|b| b.slot).collect::<Vec<_>>(), [0, 2, 3]);
    let mut out = Outcome::default();
    sort_bag(&mut p, &mut out).unwrap();
    assert!(out.bag_changed);
    assert_eq!(
        p.bag
            .iter()
            .map(|b| (b.slot, b.item_id))
            .collect::<Vec<_>>(),
        [(0, 1), (1, 3), (2, 4)]
    );
}

#[test]
fn points_go_into_stats() {
    let cat = Catalog::sample();
    let mut p = player(&cat);
    assert_eq!(
        add_points(&mut p, 0, 1, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::PointsLeft { left: 0 })
    );
    p.character.points = 5;
    add_points(&mut p, 3, 3, &mut Outcome::default()).unwrap();
    assert_eq!((p.character.points, p.character.alloc), (2, [0, 0, 0, 3]));
    assert_eq!(stats::of(&cat, &p).max_hp, 78);
    assert_eq!(
        add_points(&mut p, 4, 1, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::NoSuchStat)
    );
}

#[test]
fn learning_skills_follows_the_game() {
    let cat = Catalog::sample();
    let mut p = player(&cat);
    p.character.element = 1; // Hỏa
    let learn = |p: &mut Player, id| learn_skill(&cat, p, id, &mut Outcome::default());
    assert_eq!(
        learn(&mut p, 2000).unwrap_err(),
        GameError::from(E::WrongElement {
            skill: "Xích Lôi Công".into()
        })
    );
    assert_eq!(
        learn(&mut p, 1000).unwrap_err(),
        GameError::from(E::LevelToLearn {
            need: 2,
            skill: "Hỏa Cầu Thuật".into(),
            next: 1
        })
    );
    p.character.level = 10;
    assert_eq!(
        learn(&mut p, 1000).unwrap_err(),
        GameError::from(E::SkillPoints { cost: 1, have: 0 })
    );
    p.character.skill_points = 9;
    assert_eq!(
        learn(&mut p, 1003).unwrap_err(),
        GameError::from(E::LearnFirst {
            skill: "Hỏa Cầu Thuật".into()
        })
    );
    learn(&mut p, 1000).unwrap();
    learn(&mut p, 1000).unwrap();
    assert_eq!(
        learn(&mut p, 1000).unwrap_err(),
        GameError::from(E::LevelToLearn {
            need: 12,
            skill: "Hỏa Cầu Thuật".into(),
            next: 3
        })
    );
    learn(&mut p, 1003).unwrap();
    assert_eq!(p.character.skill_points, 9 - 1 - 1 - 2);
    assert_eq!(
        p.skills
            .iter()
            .map(|s| (s.skill_id, s.level))
            .collect::<Vec<_>>(),
        [(1000, 2), (1003, 1)]
    );
    p.character.level = 150;
    p.character.skill_points = 100;
    for _ in 2..20 {
        learn(&mut p, 1000).unwrap();
    }
    assert_eq!(p.character.skill_points, 100 - 8 - 20);
    assert_eq!(
        learn(&mut p, 1000).unwrap_err(),
        GameError::from(E::SkillMaxed {
            skill: "Hỏa Cầu Thuật".into()
        })
    );
}

#[test]
fn selling_at_a_shop() {
    let cat = Catalog::sample();
    let mut p = player(&cat);
    p.character.xu = 100;
    sell(&cat, &mut p, 2, 0, 4, &mut Outcome::default()).unwrap(); // 4 bình máu × 5
    assert_eq!((p.character.xu, items::count(&p.bag, 1)), (120, 6));
    assert_eq!(
        sell(&cat, &mut p, 4, 0, 1, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::ComeCloser {
            npc: "Bà Bán Thuốc".into()
        })
    );
    assert_eq!(
        sell(&cat, &mut p, 1, 0, 1, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::NoShop {
            npc: "Trưởng Làng".into()
        })
    );
    p.bag[0].locked = true;
    sell(&cat, &mut p, 2, 0, 2, &mut Outcome::default()).unwrap();
    assert_eq!(p.character.xu, 130, "đồ khoá cũng bán ra Xu");
    p.character.xu = crate::data::XU_MAX;
    assert_eq!(
        sell(&cat, &mut p, 2, 0, 1, &mut Outcome::default()).unwrap_err(),
        GameError::from(CommonError::MoneyFull {
            currency: crate::wallet::Currency::Xu
        })
    );
    assert_eq!(items::count(&p.bag, 1), 4);
}

#[test]
fn gendered_gear_needs_the_right_character() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    p.character.level = 60;
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(227, 1), (179, 1)]); // Giáp Đại Tướng nữ, nam
    let slot = |p: &Player, id| p.bag.iter().find(|b| b.item_id == id).unwrap().slot;
    let s = slot(&p, 227);
    assert_eq!(
        equip(&cat, &mut p, s, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::FemaleOnly {
            item: "Giáp Đại Tướng".into()
        })
    );
    let s = slot(&p, 179);
    equip(&cat, &mut p, s, &mut Outcome::default()).unwrap();
    p.character.appearance[0] = 1;
    let s = slot(&p, 227);
    equip(&cat, &mut p, s, &mut Outcome::default()).unwrap();
}

/// Nhân vật trên dữ liệu thật (Túi vải, Tẩy Tủy Đan, Tẩy Kinh Đan ở `data/world.toml`).
fn real_player(bag: &[(u8, u32, u16)]) -> Player {
    Player {
        character: Character {
            element: 1,
            level: 30,
            map: 1,
            ..Default::default()
        },
        bag: bag
            .iter()
            .map(|&(slot, item_id, qty)| BagItem {
                slot,
                item_id,
                qty,
                ..Default::default()
            })
            .collect(),
        ..Default::default()
    }
}

#[test]
fn bag_cloth_must_go_in_level_order_and_is_used_up() {
    let cat = Catalog::measured();
    let mut p = real_player(&[(0, 432, 2), (1, 433, 1), (2, 621, 1)]);
    for slot in [1, 2] {
        let before = p.clone();
        let err = use_item(&cat, &mut p, slot, &mut Outcome::default()).unwrap_err();
        assert_eq!(err, GameError::from(E::BagNeedLevel { level: 1 }));
        assert_eq!(p, before, "từ chối thì không mất món");
    }
    let mut out = Outcome::default();
    use_item(&cat, &mut p, 0, &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(N::BagExpanded {
            item: "Túi vải cấp 1".into(),
            added: 6,
            cap: 48,
            max: 90
        })]
    );
    assert!(out.character_changed && out.bag_changed);
    assert_eq!(items::capacity(&p.character), 48);
    assert_eq!(items::count(&p.bag, 432), 1);
    assert_eq!(
        use_item(&cat, &mut p, 0, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::BagLevelUsed { level: 1 })
    );
    assert_eq!(items::count(&p.bag, 432), 1);
    use_item(&cat, &mut p, 1, &mut Outcome::default()).unwrap();
    assert_eq!(items::capacity(&p.character), 54);
    assert_eq!(items::count(&p.bag, 433), 0);
}

#[test]
fn tay_tuy_dan_returns_every_allocated_point() {
    let cat = Catalog::measured();
    let mut p = real_player(&[(4, 47, 2)]);
    // Cấp 30: 4 × 29 = 116 điểm, đã cộng 106.
    p.character.points = 10;
    p.character.alloc = [40, 30, 20, 16];
    stats::refill(&cat, &mut p);
    let hp_before = p.character.hp;
    let mut out = Outcome::default();
    use_item(&cat, &mut p, 4, &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(N::PointsReset {
            item: "Tẩy Tủy Đan".into(),
            points: 106
        })]
    );
    assert_eq!((p.character.points, p.character.alloc), (116, [0; 4]));
    let max_hp = stats::of(&cat, &p).max_hp;
    assert!(max_hp < hp_before, "bớt Thể Lực thì HP tối đa giảm");
    assert_eq!(p.character.hp, max_hp, "HP bị giới hạn lại");
    assert_eq!(items::count(&p.bag, 47), 1);
    assert_eq!(
        use_item(&cat, &mut p, 4, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::NoPointsSpent)
    );
    assert_eq!(items::count(&p.bag, 47), 1, "từ chối thì không mất món");
}

#[test]
fn tay_kinh_dan_resets_skills_and_refunds_what_they_cost() {
    let cat = Catalog::measured();
    let mut p = real_player(&[(7, 645, 1)]);
    p.character.level = 150;
    p.character.skill_points = 200;
    for (id, times) in [(1000, 15), (1001, 3)] {
        for _ in 0..times {
            learn_skill(&cat, &mut p, id, &mut Outcome::default()).unwrap();
        }
    }
    let spent = 200 - p.character.skill_points;
    assert_eq!(
        spent,
        10 + 5 * 2 + 3 * 2,
        "Hỏa Cầu Thuật 1–10: 1, 11–15: 2; Hỏa Kiếm Thuật 2 mỗi cấp"
    );
    // Kỹ năng không còn trong dữ liệu: không biết đã tốn bao nhiêu, giữ nguyên.
    p.skills.push(crate::model::SkillLevel {
        skill_id: 99_999,
        level: 3,
    });
    let mut out = Outcome::default();
    use_item(&cat, &mut p, 7, &mut out).unwrap();
    assert_eq!(
        out.notices,
        [Notice::from(N::SkillsReset {
            item: "Tẩy Kinh Đan".into(),
            points: spent
        })]
    );
    assert!(out.skills_changed && out.character_changed && out.bag_changed);
    assert_eq!(p.character.skill_points, 200);
    assert_eq!(
        p.skills.iter().map(|s| s.skill_id).collect::<Vec<_>>(),
        [99_999]
    );
    assert!(p.bag.is_empty());
    p.bag = real_player(&[(7, 645, 1)]).bag;
    assert_eq!(
        use_item(&cat, &mut p, 7, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::NoSkillsLearned)
    );
}

#[test]
fn pets_go_in_their_own_slot_and_show_their_picture() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    p.bag.clear();
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(424, 1), (423, 1)]);
    assert_eq!(items::worn_pet(&cat, &p.equipment), 0);
    let mut out = Outcome::default();
    equip(&cat, &mut p, 0, &mut out).unwrap();
    assert!(out.equipment_changed);
    let pet = EquipSlot::Pet.index();
    assert_eq!((pet, EquipSlot::Pet.label()), (6, "thú cưng"));
    assert_eq!(p.equipment.len(), 1);
    assert_eq!((p.equipment[0].slot, p.equipment[0].item_id), (pet, 424));
    assert_eq!(items::worn_pet(&cat, &p.equipment), 9300);
    assert!(!items::broken(&cat, 424, 0), "thú cưng không có độ bền");
    let slot = p.bag.iter().find(|b| b.item_id == 423).unwrap().slot;
    equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
    assert_eq!(items::worn_pet(&cat, &p.equipment), 9302);
    unequip(&cat, &mut p, pet, &mut Outcome::default()).unwrap();
    assert_eq!(items::worn_pet(&cat, &p.equipment), 0);
}

#[test]
fn a_pet_item_needs_a_pet_picture() {
    let bad = |equip: &str| {
        let text = format!(
            "{}\n[[item]]\nid = 9999\nname = \"Thú thử\"\nequip = {{ {equip} }}\n",
            crate::data::SAMPLE
        );
        Catalog::parse(&text).unwrap_err()
    };
    assert!(bad("slot = \"pet\", level = 1").contains("ô pet cần equip.pet trong 9300..=9399"));
    assert!(bad("slot = \"ring\", level = 1, pet = 9300").contains("ô pet cần equip.pet"));
}

#[test]
fn others_see_the_hat_clothing_and_weapon_pictures_with_the_weapon_plus_and_element() {
    let cat = Catalog::measured();
    assert_eq!(items::look(&cat, &[]), items::Look::NONE);
    assert_eq!(items::Look::NONE.weapon_element, -1, "không cầm vũ khí");
    let worn = |slot: EquipSlot, item_id, plus, element| Equipped {
        slot: slot.index(),
        item_id,
        durability: 60,
        plus,
        element,
        ..Default::default()
    };
    let gear = [
        worn(EquipSlot::Hat, 48, 0, 1),
        worn(EquipSlot::Armor, 147, 0, 1),
        worn(EquipSlot::Weapon, 246, 7, 4),
        worn(EquipSlot::Pet, 424, 0, 0),
    ];
    let l = items::look(&cat, &gear);
    assert_eq!(
        (l.hat, l.clothing, l.weapon, l.weapon_plus, l.weapon_element),
        (90200, 70100, 80000, 7, 4)
    );
    assert_eq!((l.pet, l.wing, l.aura, l.hide_hat), (9300, 0, 0, false));
    let sample = items::look(&cat, &[worn(EquipSlot::Weapon, 3, 2, 0)]);
    assert_eq!(
        (sample.weapon, sample.weapon_plus, sample.weapon_element),
        (0, 2, 0),
        "món mẫu không có hình: kiếm gỗ mặc định"
    );
    let unknown = items::look(&cat, &[worn(EquipSlot::Weapon, 999_999, 3, 2)]);
    assert_eq!(unknown, items::Look::NONE);
}

#[test]
fn a_wing_goes_in_its_own_slot_next_to_the_pet_from_level_51() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    p.bag.clear();
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(396, 1), (424, 1)]);
    assert_eq!(
        equip(&cat, &mut p, 0, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::LevelToWear {
            level: 51,
            item: "Cánh Quỷ".into()
        })
    );
    p.character.level = 51;
    p.character.appearance[0] = 1;
    equip(&cat, &mut p, 0, &mut Outcome::default()).unwrap();
    let slot = p.bag.iter().find(|b| b.item_id == 424).unwrap().slot;
    equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
    let wing = EquipSlot::Wing.index();
    assert_eq!((wing, EquipSlot::Wing.label()), (7, "cánh"));
    let worn: Vec<_> = p.equipment.iter().map(|e| (e.slot, e.item_id)).collect();
    assert_eq!(worn, [(6, 424), (wing, 396)], "thú và cánh cùng lúc");
    assert_eq!(p.equipment[1].durability, 300);
    let l = items::look(&cat, &p.equipment);
    assert_eq!((l.wing, l.pet), (130100, 9300));
    unequip(&cat, &mut p, wing, &mut Outcome::default()).unwrap();
    assert_eq!(items::look(&cat, &p.equipment).wing, 0);
    assert_eq!(crate::market::category_of(&cat, 396), 6, "Vật Phẩm Khác");
}

#[test]
fn the_aura_follows_the_fourth_highest_plus_of_the_worn_gear() {
    let cat = Catalog::measured();
    let worn = |slot: EquipSlot, item_id, plus| Equipped {
        slot: slot.index(),
        item_id,
        durability: 60,
        plus,
        ..Default::default()
    };
    let set = |plus: [u8; 4]| {
        [
            worn(EquipSlot::Hat, 48, plus[0]),
            worn(EquipSlot::Armor, 147, plus[1]),
            worn(EquipSlot::Weapon, 246, plus[2]),
            worn(EquipSlot::Ring, 306, plus[3]),
        ]
    };
    let aura = |gear: &[Equipped]| items::aura(&cat, gear);
    assert_eq!(aura(&set([8, 8, 8, 7])), 0, "món thứ tư chưa tới +8");
    assert_eq!(aura(&set([8, 8, 8, 8])), 1);
    assert_eq!(aura(&set([16, 16, 16, 12])), 2);
    assert_eq!(aura(&set([14, 15, 16, 14])), 3);
    assert_eq!(aura(&set([16; 4])), 4);
    assert_eq!(aura(&set([16; 4])[..3]), 0, "chỉ ba món");
    let mut five = set([16, 16, 16, 8]).to_vec();
    five.push(worn(EquipSlot::Shoes, 670, 14));
    assert_eq!(aura(&five), 3, "bốn món cao nhất");
    let mut pet = set([16, 16, 16, 0]).to_vec();
    pet.push(worn(EquipSlot::Pet, 425, 8));
    assert_eq!(aura(&pet), 0, "thú +8 (Khai Linh) không phải cường hoá");
    assert_eq!(items::look(&cat, &set([12; 4])).aura, 2);
}

#[test]
fn hide_hat_is_kept_on_the_character_and_shown_to_others() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    assert!(!items::look_of(&cat, &p, 0).hide_hat);
    let mut out = Outcome::default();
    hide_hat(&mut p, true, &mut out).unwrap();
    assert!(out.character_changed && p.character.hide_hat);
    assert!(items::look_of(&cat, &p, 0).hide_hat);
    hide_hat(&mut p, false, &mut Outcome::default()).unwrap();
    assert!(!items::look_of(&cat, &p, 0).hide_hat);
}

// docs/rules/items.md#cải-trang
#[test]
fn a_costume_goes_in_its_own_slot_and_changes_the_look() {
    let mut cat = Catalog::measured();
    cat.gear.costume.lines = 0; // chỉ số của cải trang: costume/tests.rs
    let mut p = player(&cat);
    p.bag.clear();
    p.character.appearance[0] = 1; // nữ: cải trang cả nam nữ đều mặc được
    items::add(
        &cat,
        &mut p.bag,
        items::BAG_CAPACITY,
        &[(799, 1), (800, 1), (396, 1)],
    );
    let costume = EquipSlot::Costume.index();
    assert_eq!(
        (
            costume,
            EquipSlot::Costume.label(),
            EquipSlot::Costume.code()
        ),
        (8, "cải trang", "costume")
    );
    assert_eq!(EquipSlot::from_index(8), Some(EquipSlot::Costume));
    assert_eq!(EquipSlot::from_index(9), None);
    let before = stats::of(&cat, &p);
    equip(&cat, &mut p, 0, &mut Outcome::default()).unwrap();
    assert_eq!(
        p.equipment
            .iter()
            .map(|e| (e.slot, e.item_id))
            .collect::<Vec<_>>(),
        [(costume, 799)],
        "cấp 1 mặc được"
    );
    assert_eq!(stats::of(&cat, &p), before, "bảng không có dòng nào");
    assert_eq!(items::look(&cat, &p.equipment).clothing, 140700);
    assert!(!items::broken(&cat, 799, 0), "không có độ bền");
    assert!(!crate::gear::rollable(&cat, 799) && !crate::gear::has_element_part(&cat, 799));
    // Món cải trang khác thay vào cùng ô, món cũ về chỗ vừa trống.
    let slot = p.bag.iter().find(|b| b.item_id == 800).unwrap().slot;
    equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
    assert_eq!(items::look(&cat, &p.equipment).clothing, 140800);
    assert_eq!(items::at(&p.bag, slot).map(|b| b.item_id), Some(799));
    // Cánh vẫn mặc cùng lúc (vẽ riêng).
    p.character.level = 51;
    let slot = p.bag.iter().find(|b| b.item_id == 396).unwrap().slot;
    equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
    let l = items::look(&cat, &p.equipment);
    assert_eq!((l.clothing, l.wing), (140800, 130100));
    let mut out = Outcome::default();
    unequip(&cat, &mut p, costume, &mut out).unwrap();
    assert!(out.equipment_changed && out.character_changed);
    assert_eq!(items::look(&cat, &p.equipment).clothing, 0);
    assert!(p.bag.iter().any(|b| b.item_id == 800));
    assert_eq!(crate::market::category_of(&cat, 800), 6, "Vật Phẩm Khác");
    // Không độ bền: trận không trừ gì.
    let slot = p.bag.iter().find(|b| b.item_id == 800).unwrap().slot;
    equip(&cat, &mut p, slot, &mut Outcome::default()).unwrap();
    assert!(items::wear(&cat, &mut p, &[]).is_empty());
    assert_eq!(
        p.equipment
            .iter()
            .find(|e| e.slot == costume)
            .unwrap()
            .durability,
        0
    );
}

#[test]
fn a_costume_item_needs_a_picture() {
    let text = format!(
        "{}\n[[item]]\nid = 9999\nname = \"Cải trang thử\"\nequip = {{ slot = \"costume\", level = 1, durability = 0 }}\n",
        crate::data::SAMPLE
    );
    assert!(Catalog::parse(&text)
        .unwrap_err()
        .contains("ô costume cần equip.graphic"));
}

#[test]
fn the_aura_ignores_the_costume() {
    let cat = Catalog::measured();
    let worn = |slot: EquipSlot, item_id, plus| Equipped {
        slot: slot.index(),
        item_id,
        durability: 60,
        plus,
        ..Default::default()
    };
    let three = [
        worn(EquipSlot::Hat, 48, 16),
        worn(EquipSlot::Armor, 147, 16),
        worn(EquipSlot::Weapon, 246, 16),
    ];
    let mut with = three.to_vec();
    // Cải trang +8 không tính là món thứ tư.
    with.push(worn(EquipSlot::Costume, 799, 8));
    assert_eq!(items::aura(&cat, &with), 0);
    with.push(worn(EquipSlot::Ring, 306, 16));
    assert_eq!(items::aura(&cat, &with), 4);
    assert_eq!(items::look(&cat, &with).clothing, 140700);
}

#[test]
fn use_many_multiplies_the_effect_and_takes_that_many() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    items::add(
        &cat,
        &mut p.bag,
        items::BAG_CAPACITY,
        &[(7, 5), (919, 3), (47, 4)],
    );
    let slot = |p: &Player, id: u32| p.bag.iter().find(|b| b.item_id == id).unwrap().slot;
    let t0 = 1_795_297_931_886;

    // 3 Tăng Kinh Nghiệm: 72 giờ x2, một thông báo, còn 2 món.
    let mut out = Outcome::default();
    let at = slot(&p, 7);
    use_many(&cat, &mut p, at, 3, t0, &mut out).unwrap();
    assert_eq!(exp_x2_left(&p.character, t0), 3 * 24 * HOUR_MS);
    assert_eq!(
        out.notices,
        [Notice::from(N::ExpX2Many {
            item: "Tăng Kinh Nghiệm".into(),
            count: 3,
            hours: 72,
            minutes: 0
        })]
    );
    assert!(out.effects_changed && out.bag_changed && out.character_changed);
    assert_eq!(items::count(&p.bag, 7), 2);

    // Xin nhiều hơn chồng: dùng hết chồng.
    let mut out = Outcome::default();
    let at = slot(&p, 7);
    use_many(&cat, &mut p, at, 99, t0, &mut out).unwrap();
    assert_eq!(exp_x2_left(&p.character, t0), 5 * 24 * HOUR_MS);
    assert_eq!(items::count(&p.bag, 7), 0);

    // Bình Kinh Nghiệm: EXP nhân số bình, tên ghi số bình.
    let small = cat.item(919).unwrap().use_effect.as_ref().unwrap().exp;
    let mut want = p.character.clone();
    crate::characters::gain_exp(&mut want, small * 2, &cat);
    let mut out = Outcome::default();
    let at = slot(&p, 919);
    use_many(&cat, &mut p, at, 2, t0, &mut out).unwrap();
    assert_eq!((p.character.level, p.character.exp), (want.level, want.exp));
    assert_eq!(
        out.notices[0],
        Notice::from(N::ExpGainedMany {
            item: "Bình Kinh Nghiệm Nhỏ".into(),
            count: 2,
            exp: crate::wallet::amount_text(small * 2),
        })
    );
    assert_eq!(items::count(&p.bag, 919), 1);

    // Món không cộng dồn: xin 2 thì từ chối, giữ nguyên món.
    let mut out = Outcome::default();
    let at = slot(&p, 47);
    assert_eq!(
        use_many(&cat, &mut p, at, 2, t0, &mut out).unwrap_err(),
        GameError::from(E::OneAtATime {
            item: "Tẩy Tủy Đan".into()
        })
    );
    assert_eq!(items::count(&p.bag, 47), 4);
    assert!(out.notices.is_empty());
}

#[test]
fn use_many_potions_stop_when_the_last_bar_is_full() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    let max = cat.max_level();
    let (cap, small) = (
        cat.exp_to_next(max),
        cat.item(919).unwrap().use_effect.as_ref().unwrap().exp,
    );
    p.character.level = max;
    // Còn chỗ cho 2 bình rưỡi: lấy 3 bình, giữ phần còn lại như bấm từng bình rồi bị ExpFull.
    p.character.exp = cap - small * 5 / 2;
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(919, 10)]);
    let at = p.bag.iter().find(|b| b.item_id == 919).unwrap().slot;
    let mut out = Outcome::default();
    use_many(&cat, &mut p, at, 10, 0, &mut out).unwrap();
    assert_eq!(p.character.exp, cap);
    assert_eq!(items::count(&p.bag, 919), 7);
    assert_eq!(
        out.notices,
        [Notice::from(N::ExpGainedMany {
            item: "Bình Kinh Nghiệm Nhỏ".into(),
            count: 3,
            exp: crate::wallet::amount_text(small * 5 / 2),
        })]
    );
    assert_eq!(
        use_many(&cat, &mut p, at, 10, 0, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::ExpFull)
    );
    assert_eq!(items::count(&p.bag, 919), 7);
}

#[test]
fn use_many_of_an_unusable_item_says_not_usable() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    // Một món xếp chồng không có hiệu ứng dùng (đá, nguyên liệu, Bùa Tự Động 8 giờ ở world.toml).
    let id = cat
        .items
        .iter()
        .find(|d| {
            d.use_effect.is_none() && crate::titles::card(&cat, d.id).is_none() && {
                let mut bag = Vec::new();
                items::add(&cat, &mut bag, items::BAG_CAPACITY, &[(d.id, 3)]) && bag.len() == 1
            }
        })
        .unwrap()
        .id;
    items::add(&cat, &mut p.bag, items::BAG_CAPACITY, &[(id, 3)]);
    let at = p.bag.iter().find(|b| b.item_id == id).unwrap().slot;
    assert_eq!(
        use_many(&cat, &mut p, at, 2, 0, &mut Outcome::default()).unwrap_err(),
        GameError::from(E::NotUsable {
            item: cat.item(id).unwrap().name.clone()
        })
    );
    assert_eq!(items::count(&p.bag, id), 3);
}
