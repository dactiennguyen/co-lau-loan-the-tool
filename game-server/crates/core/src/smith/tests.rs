use super::*;
use crate::action::GameError;
use crate::history::{ActionItem, ActionKind, ActionResult};
use crate::model::{Character, Term};

use SmithError as E;
use SmithLine as L;

fn ql(l: SmithLine) -> QuoteLine {
    l.into()
}

/// Báo giá bị từ chối: một dòng lời từ chối.
fn refused(e: impl Into<GameError>) -> Vec<QuoteLine> {
    vec![QuoteLine::Game(e.into())]
}

fn err(e: SmithError) -> GameError {
    e.into()
}

static D: std::sync::LazyLock<SmithRules> = std::sync::LazyLock::new(SmithRules::default);

fn player(cat: &Catalog) -> Player {
    let npc = cat.npc(161).unwrap();
    Player {
        character: Character {
            element: 1,
            level: 60,
            map: npc.map,
            x: npc.x,
            y: npc.y,
            xu: 1_000_000,
            kim: 1_000,
            ..Default::default()
        },
        ..Default::default()
    }
}

fn put(p: &mut Player, slot: u8, item_id: u32, qty: u16, plus: u8, locked: bool) {
    p.bag.retain(|b| b.slot != slot);
    p.bag.push(BagItem {
        slot,
        item_id,
        qty,
        plus,
        locked,
        durability: 60,
        ..Default::default()
    });
    p.bag.sort_by_key(|b| b.slot);
}

fn stone(k: u8) -> u32 {
    410 + k as u32
}

#[test]
fn upgrade_rates_match_every_measured_window() {
    // Đo 16-upgrade.md: bảng J1/J2 và O1.
    let cases: &[(u8, &[u8], bool, u32)] = &[
        (0, &[5], false, 80),
        (1, &[1], false, 11),
        (1, &[1, 1], false, 22),
        (1, &[3], false, 75),
        (1, &[4], false, 75),
        (1, &[5], false, 75),
        (1, &[6], false, 75),
        (1, &[9], false, 75),
        (1, &[5, 5, 5], false, 75),
        (1, &[4, 5], false, 75),
        (1, &[1, 3], false, 75),
        (1, &[1], true, 16),
        (1, &[1, 1], true, 33),
        (1, &[5], true, 100),
        (0, &[1], false, 16),
        (0, &[1, 1], false, 33),
        (0, &[3], false, 80),
        (0, &[1, 4], false, 80),
        (0, &[1], true, 24),
        (0, &[1, 1], true, 49),
        (1, &[2, 3], false, 75),
        (0, &[5], true, 100),
        (0, &[2], false, 66),
        (2, &[3], false, 32),
        (3, &[5], false, 65),
        (3, &[5, 5], true, 97),
        (4, &[5], false, 60),
        (4, &[5, 5], true, 90),
        (5, &[5], false, 50),
        (5, &[5, 5], true, 82),
        (6, &[5], false, 25),
        (6, &[5, 5, 5, 5], true, 75),
        (7, &[5], false, 5),
        (7, &[6], false, 20),
    ];
    for &(plus, st, careful, want) in cases {
        let v: u64 = st.iter().map(|&k| stone_value(k)).sum();
        assert_eq!(
            upgrade_rate(&D, EquipSlot::Ring, plus, v, careful),
            want,
            "+{plus} đá {st:?} cẩn thận {careful}"
        );
    }
    // Đo O1: 65/97, 60/90, 55/82, 50/75.
    for p in 3..=6 {
        let s = DEFAULT_STEPS[p as usize];
        assert_eq!(
            upgrade_rate(&D, EquipSlot::Ring, p, u64::MAX / 200, true),
            s.cap * 3 / 2
        );
    }
}

#[test]
fn from_plus_6_each_kind_of_gear_needs_its_own_value() {
    // Đo MN1 (6 món bậc 51 +6): tỉ lệ sau từng viên Đá 3, Đá 3, Đá 5, Đá 5, Đá 5, Đá 5 ở Thường rồi Cẩn thận.
    let cases: [(EquipSlot, [u32; 6], [u32; 6]); 4] = [
        (
            EquipSlot::Hat,
            [2, 4, 43, 50, 50, 50],
            [3, 6, 64, 75, 75, 75],
        ),
        (
            EquipSlot::Shoes,
            [2, 4, 43, 50, 50, 50],
            [3, 6, 64, 75, 75, 75],
        ),
        (
            EquipSlot::Necklace,
            [1, 3, 28, 50, 50, 50],
            [1, 4, 42, 75, 75, 75],
        ),
        (
            EquipSlot::Weapon,
            [0, 1, 10, 19, 28, 37],
            [0, 1, 15, 28, 42, 55],
        ),
    ];
    for (slot, normal, careful) in cases {
        let mut v = 0;
        for (i, k) in [3, 3, 5, 5, 5, 5].into_iter().enumerate() {
            v += stone_value(k);
            assert_eq!(
                upgrade_rate(&D, slot, 6, v, false),
                normal[i],
                "{slot:?} {i}"
            );
            assert_eq!(
                upgrade_rate(&D, slot, 6, v, true),
                careful[i],
                "{slot:?} {i}"
            );
        }
    }
    assert_eq!(
        [EquipSlot::Ring, EquipSlot::Armor, EquipSlot::Weapon].map(|s| need_for(&D, s, 6)),
        [1_024, 655, 2_816]
    );
    // Nón, áo, giày +5→+6 chưa đo theo loại: theo R của nhẫn.
    assert_eq!(
        need_for(&D, EquipSlot::Armor, 5),
        need_for(&D, EquipSlot::Ring, 5)
    );
}

/// Tỉ lệ Thường game gốc hiện khi app đặt 18 viên cùng cấp vào món bậc 51 (log app 02–27/11, dòng "18 viên Đá cấp k
/// chỉ được X%"; docs/rules/smith.md#nâng-cấp), và các lần đo cũ J2, O1 (dưới trần).
#[test]
fn upgrade_rates_by_kind_match_app_log() {
    use EquipSlot::*;
    // (loại, cấp +, cấp đá, số viên, tỉ lệ)
    let cases = [
        (Ring, 2, 1, 18, 36),
        (Ring, 3, 1, 18, 7),
        (Ring, 3, 2, 18, 28),
        (Necklace, 3, 2, 18, 28),
        (Ring, 4, 1, 18, 5),
        (Ring, 4, 2, 18, 22),
        (Necklace, 4, 2, 18, 22),
        (Hat, 3, 1, 18, 13),
        (Hat, 3, 2, 18, 54),
        (Armor, 3, 1, 18, 13),
        (Armor, 3, 2, 18, 54),
        (Hat, 4, 1, 18, 10),
        (Hat, 4, 2, 18, 40),
        (Weapon, 3, 1, 18, 2),
        (Weapon, 3, 2, 18, 11),
        (Weapon, 3, 3, 18, 45),
        (Weapon, 4, 3, 18, 33),
        (Weapon, 5, 3, 18, 21),
        // J2: Giáp Đại Tướng +1, một và hai Đá 1; O1: nhẫn +2 Đá 3, +5 Đá 5.
        (Armor, 1, 1, 1, 11),
        (Armor, 1, 1, 2, 22),
        (Ring, 2, 3, 1, 32),
        (Ring, 5, 5, 1, 50),
    ];
    for (slot, plus, k, n, want) in cases {
        assert_eq!(
            upgrade_rate(&D, slot, plus, n * stone_value(k), false),
            want,
            "{slot:?} +{plus} {n} Đá {k}"
        );
    }
    // Chạm trần như log: 18 Đá 5 ở nón +3 (65%), vũ khí +3 (65%), vũ khí +5 (55%).
    for (slot, plus, cap) in [(Hat, 3, 65), (Weapon, 3, 65), (Weapon, 5, 55)] {
        assert_eq!(
            upgrade_rate(&D, slot, plus, 18 * stone_value(5), false),
            cap
        );
    }
}

#[test]
fn fees_and_kim_match_the_measured_numbers() {
    let ring: Vec<u64> = (0..7)
        .map(|p| upgrade_fee(&D, EquipSlot::Ring, p))
        .collect();
    assert_eq!(ring, [10, 23, 83, 395, 500, 800, 1_625], "open beta");
    let armor: Vec<u64> = (0..7).map(|p| upgrade_fee(&D, EquipSlot::Hat, p)).collect();
    assert_eq!(armor, [8, 18, 50, 210, 290, 405, 1_300]);
    let weapon: Vec<u64> = (0..7)
        .map(|p| upgrade_fee(&D, EquipSlot::Weapon, p))
        .collect();
    assert_eq!(
        weapon,
        [30, 70, 205, 975, 1_350, 2_100, 4_300],
        "+6→+7: MN1"
    );
    assert_eq!(upgrade_fee(&D, EquipSlot::Necklace, 6), 1_625);
    assert_eq!(upgrade_fee(&D, EquipSlot::Shoes, 6), 1_300);
    let kim: Vec<u64> = DEFAULT_STEPS[..7].iter().map(|s| s.kim).collect();
    assert_eq!(kim, [5, 5, 5, 5, 5, 10, 15]);
    for w in DEFAULT_STEPS.windows(2) {
        assert!(w[0].need < w[1].need && w[0].cap >= w[1].cap);
        assert!(
            w[0].fee_ring < w[1].fee_ring
                && w[0].fee_armor < w[1].fee_armor
                && w[0].fee_weapon < w[1].fee_weapon
        );
        assert!(w[0].kim <= w[1].kim);
    }
    assert!(DEFAULT_STEPS
        .iter()
        .all(|s| s.fee_armor < s.fee_ring && s.fee_ring < s.fee_weapon));
}

#[test]
fn caps_failures_and_tiers() {
    assert_eq!(
        [1, 20, 21, 50, 51, 100, 101, 150, 151, 200].map(|l| plus_cap(&D, l)),
        [4, 4, 8, 8, 12, 12, 16, 16, 20, 20]
    );
    // Đo O1: +7 thất bại về +4.
    let got: Vec<u8> = (0..20).map(fail_level).collect();
    assert_eq!(
        got,
        [0, 1, 2, 3, 4, 4, 4, 4, 8, 8, 8, 8, 12, 12, 14, 14, 16, 16, 18, 18]
    );
    assert_eq!(tier_name(1), "0");
    assert_eq!(tier_name(51), "II");
}

#[test]
fn fuse_rules_match_every_measured_window() {
    // Đo bảng Luyện đá: J2, J3, LD1, LD2.
    let cases: &[(&[u8], u8, u64, u32)] = &[
        (&[1, 1], 2, 2, 50),
        (&[4, 4], 5, 103, 50),
        (&[4, 4, 4], 5, 103, 75),
        (&[5, 5], 6, 410, 50),
        (&[5, 5, 5], 6, 410, 75),
        (&[5, 5, 5, 5], 6, 410, 100),
        (&[5, 5, 5, 5, 5], 7, 1_639, 31),
        (&[5, 5, 5, 5, 5, 5], 7, 1_639, 37),
        (&[5, 5, 5, 5, 5, 5, 5], 7, 1_639, 43),
        (&[5, 5, 5, 5, 5, 5, 5, 5], 7, 1_639, 50),
        (&[4, 5], 6, 410, 31),
        (&[2, 3], 4, 26, 31),
        (&[2, 2, 2, 2], 3, 7, 100),
        (&[2, 2, 2, 2, 2, 2, 2, 2], 4, 26, 50),
        (&[5; 11], 7, 1_639, 68),
        (&[5; 10], 7, 1_639, 62),
        (&[5, 5, 5, 5, 5, 8], 9, 26_215, 26),
        (&[5, 5, 5, 5, 5, 6], 7, 1_639, 56),
        (&[6, 6], 7, 1_639, 50),
    ];
    for &(st, t, fee, rate) in cases {
        let v: u64 = st.iter().map(|&k| stone_value(k)).sum();
        let got = fuse_target(v).unwrap();
        assert_eq!(
            (got, fuse_fee(got), fuse_rate(v, got)),
            (t, fee, rate),
            "{st:?}"
        );
    }
    assert_eq!(
        [3, 8, 9, 10, 11, 12].map(fuse_fee),
        [7, 6_554, 26_215, 104_858, 419_431, 1_677_722]
    );
    assert_eq!(fuse_target(stone_value(12) + 1), None);
}

#[test]
fn split_returns_the_measured_stones() {
    use EquipSlot::*;
    // J3: giáp +1 → 2 Đá cấp 1. SP1 (01/12): câu "Nhận được" ở +7 của nhẫn, nón, vũ khí bậc 51.
    assert_eq!(stones_for(split_value(&D, Armor, 1)), [(1, 2)]);
    assert_eq!(
        stones_for(split_value(&D, Ring, 7)),
        [(1, 3), (4, 1), (6, 1)]
    );
    assert_eq!(
        stones_for(split_value(&D, Hat, 7)),
        [(1, 1), (2, 2), (3, 3), (4, 1), (5, 2)]
    );
    assert_eq!(
        stones_for(split_value(&D, Weapon, 7)),
        [(1, 1), (3, 3), (4, 1), (5, 3), (6, 2)]
    );
    // Vài mức giữa: nhẫn +4 (3 Đá 1, 2 Đá 3, 2 Đá 4), vũ khí +3 (2 Đá 3, 1 Đá 4), nón +6 (1 Đá 1, 3 Đá 3, 1 Đá 5).
    assert_eq!(
        stones_for(split_value(&D, Ring, 4)),
        [(1, 3), (3, 2), (4, 2)]
    );
    assert_eq!(
        stones_for(split_value(&D, Necklace, 4)),
        [(1, 3), (3, 2), (4, 2)]
    );
    assert_eq!(stones_for(split_value(&D, Weapon, 3)), [(3, 2), (4, 1)]);
    assert_eq!(
        stones_for(split_value(&D, Shoes, 6)),
        [(1, 1), (3, 3), (5, 1)]
    );
    // Bước +6→+7 đo được bằng ⌈R/2⌉ của từng loại: cùng luật cho từ +8.
    for slot in EquipSlot::ALL
        .into_iter()
        .filter(|s| !SMITH_REFUSES.contains(s))
    {
        assert_eq!(
            split_value(&D, slot, 7) - split_value(&D, slot, 6),
            need_for(&D, slot, 6).div_ceil(2),
            "{slot:?}"
        );
        assert_eq!(
            split_value(&D, slot, 8) - split_value(&D, slot, 7),
            need_for(&D, slot, 7).div_ceil(2)
        );
        let mut last = 0;
        for p in 1..=PLUS_MAX {
            assert!(split_value(&D, slot, p) > last);
            last = split_value(&D, slot, p);
        }
        assert_eq!(split_value(&D, slot, 0), 0);
    }
}

#[test]
fn upgrade_success_locks_and_failure_drops_to_the_milestone() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 306, 1, 0, false); // Nhẫn Trơn (bậc 1, trần +4)
    put(&mut p, 1, stone(1), 3, 0, true);
    put(&mut p, 2, stone(5), 2, 0, true);
    let req = |careful, stones: &[(u8, u16)]| UpgradeRequest {
        careful,
        item: 0,
        charm: None,
        stones: stones.to_vec(),
    };
    let q = quote_upgrade(&cat, &p, &req(false, &[(1, 1)]));
    assert!(q.ready);
    assert_eq!(
        q.text,
        [
            ql(L::Fee {
                fee: 10,
                currency: Currency::Xu
            }),
            ql(L::Rate { rate: 16 }),
            ql(L::FailKeep { plus: 0 }),
        ]
    );
    assert_eq!((q.rate, q.fee, q.kim), (16, 10, 0));
    assert_eq!(q.preview[0].plus, 1);
    // Đo J3 X1: 16%.
    let mut out = Outcome::default();
    let d = upgrade(&cat, &mut p, &req(false, &[(1, 1)]), 16, &mut out).unwrap();
    assert!(!d.success);
    assert_eq!((d.items[0].plus, d.items[0].locked), (0, false));
    assert_eq!(items::at(&p.bag, 1).unwrap().qty, 2);
    assert_eq!(p.character.xu, 1_000_000 - 10);
    // Lịch sử: đúng tỉ lệ, số bốc, phí và đá đã dùng; dưới +4 thất bại không tụt.
    let want = Action {
        result: ActionResult::Failed,
        slot: Some(0),
        item_locked: false,
        rate: Some(16),
        roll: Some(16),
        spent: Spent {
            xu: 10,
            ..Default::default()
        },
        materials: vec![ActionItem::plain(stone(1), 1)],
        ..Action::new(ActionKind::Upgrade, 306)
    };
    assert_eq!(d.log, want);
    let d = upgrade(&cat, &mut p, &req(false, &[(1, 1)]), 15, &mut out).unwrap();
    assert!(d.success);
    assert_eq!((d.items[0].plus, d.items[0].locked), (1, true));
    assert_eq!(
        (
            d.log.result,
            d.log.plus_before,
            d.log.plus_after,
            d.log.roll
        ),
        (ActionResult::Success, 0, 1, Some(15))
    );
    let d = upgrade(&cat, &mut p, &req(true, &[(2, 2)]), 99, &mut out).unwrap();
    assert!(d.success && d.items[0].plus == 2);
    assert_eq!(p.character.kim, 1_000 - 5);
    assert_eq!(
        (d.log.rate, d.log.roll, d.log.spent.kim),
        (Some(100), Some(99), 5),
        "Cẩn thận: tỉ lệ thật đã dùng, Kim đã trả"
    );
    assert_eq!(d.log.materials, [ActionItem::plain(stone(5), 2)]);
    assert!(items::at(&p.bag, 2).is_none());
}

#[test]
fn a_charm_keeps_the_level_and_is_used_up_either_way() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 333, 1, 7, true); // Nhẫn Thái Cực +7 (bậc 21, trần +8)
    put(&mut p, 1, stone(6), 5, 0, true);
    put(&mut p, 2, 35, 3, 0, false); // Bùa bảo vệ sơ cấp ×3
    let req = |charm| UpgradeRequest {
        careful: false,
        item: 0,
        charm,
        stones: vec![(1, 1)],
    };
    assert_eq!(quote_upgrade(&cat, &p, &req(Some(2))).rate, 20);
    assert_eq!(
        quote_upgrade(&cat, &p, &req(None)).text.last(),
        Some(&ql(L::FailTo { plus: 4 }))
    );
    // Có bùa: báo trước là thất bại vẫn giữ cấp hiện tại.
    let q = quote_upgrade(&cat, &p, &req(Some(2)));
    assert_eq!(
        q.text.last(),
        Some(&ql(L::CharmKeep {
            plus: q.preview[0].plus - 1
        }))
    );
    let mut out = Outcome::default();
    let d = upgrade(&cat, &mut p, &req(Some(2)), 50, &mut out).unwrap();
    assert!(!d.success && d.items[0].plus == 7);
    assert_eq!(
        d.text,
        SmithDone::UpgradeFailCharm {
            item: "Nhẫn Thái Cực +7".into()
        }
    );
    assert_eq!(items::count(&p.bag, 35), 2);
    assert_eq!(
        (d.log.result, d.log.plus_before, d.log.plus_after),
        (ActionResult::Failed, 7, 7),
        "Bùa giữ cấp: thất bại, không tụt"
    );
    assert_eq!(
        d.log.materials,
        [
            ActionItem::plain(stone(6), 1),
            ActionItem {
                locked: false,
                ..ActionItem::plain(35, 1)
            }
        ],
        "Bùa là nguyên liệu đã tốn"
    );
    let d = upgrade(&cat, &mut p, &req(None), 50, &mut out).unwrap();
    assert_eq!(d.items[0].plus, 4);
    assert_eq!(
        (d.log.result, d.log.plus_before, d.log.plus_after),
        (ActionResult::Downgraded, 7, 4)
    );
    assert_eq!(
        d.text,
        SmithDone::UpgradeFail {
            item: "Nhẫn Thái Cực +4".into()
        }
    );
    let d = upgrade(&cat, &mut p, &req(Some(2)), 0, &mut out).unwrap();
    assert!(d.success && d.items[0].plus == 5);
    assert_eq!(
        d.text,
        SmithDone::UpgradeOk {
            item: "Nhẫn Thái Cực".into(),
            plus: 5
        }
    );
    assert_eq!(items::count(&p.bag, 35), 1);
    p.bag.iter_mut().find(|b| b.slot == 0).unwrap().plus = 8;
    assert_eq!(
        plan_upgrade(&cat, &p, &req(None)).unwrap_err(),
        err(E::PlusMaxed {
            item: "Nhẫn Thái Cực".into(),
            cap: 8
        })
    );
    put(&mut p, 0, 354, 1, 8, true); // Nhẫn Đại Tướng +8 (bậc 51)
    assert_eq!(
        plan_upgrade(&cat, &p, &req(Some(2))).unwrap_err(),
        err(E::CharmTooLow {
            item: "Bùa bảo vệ sơ cấp".into(),
            max: 8
        })
    );
}

#[test]
fn the_fail_line_warns_of_a_wasted_charm_and_is_left_out_at_a_sure_rate() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 333, 1, 4, true); // Nhẫn Thái Cực +4: đúng mốc, thất bại không tụt
    put(&mut p, 1, stone(6), 5, 0, true);
    put(&mut p, 2, 35, 3, 0, false);
    let req = |charm| UpgradeRequest {
        careful: false,
        item: 0,
        charm,
        stones: vec![(1, 1)],
    };
    assert_eq!(
        quote_upgrade(&cat, &p, &req(None)).text.last(),
        Some(&ql(L::FailKeep { plus: 4 }))
    );
    assert_eq!(
        quote_upgrade(&cat, &p, &req(Some(2))).text.last(),
        Some(&ql(L::CharmUnused { plus: 4 })),
        "bùa vẫn bị dùng nên phải báo"
    );
    put(&mut p, 0, 306, 1, 0, false);
    put(&mut p, 1, stone(1), 18, 0, true);
    let sure = UpgradeRequest {
        careful: true,
        item: 0,
        charm: None,
        stones: vec![(1, 18)],
    };
    let q = quote_upgrade(&cat, &p, &sure);
    assert_eq!(q.rate, 100);
    assert_eq!(q.text.last(), Some(&ql(L::Rate { rate: 100 })));
}

#[test]
fn upgrade_refusals() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 306, 1, 0, false);
    put(&mut p, 1, stone(1), 30, 0, true);
    put(&mut p, 2, 0, 5, 0, false); // Hoàn Linh Dược
    let req = |stones: &[(u8, u16)]| UpgradeRequest {
        careful: true,
        item: 0,
        charm: None,
        stones: stones.to_vec(),
    };
    let refuse = |p: &Player, s: &[(u8, u16)]| quote_upgrade(&cat, p, &req(s)).text;
    assert_eq!(refuse(&p, &[]), refused(E::NeedItemAndStones));
    assert_eq!(refuse(&p, &[(2, 1)]), refused(E::NotSuitable));
    let too_many = refused(E::TooManyStones { max: 18 });
    assert_eq!(refuse(&p, &[(1, 19)]), too_many);
    assert_eq!(refuse(&p, &[(1, 10), (1, 9)]), too_many);
    assert_eq!(refuse(&p, &[(1, 31)]), refused(E::NotEnoughQty));
    assert_eq!(refuse(&p, &[(1, 0)]), refused(E::BadQty));
    assert_eq!(
        refuse(&p, &[(9, 1)]),
        refused(crate::action::CommonError::SlotEmpty)
    );
    p.character.kim = 4;
    let q = quote_upgrade(&cat, &p, &req(&[(1, 1)]));
    assert!(!q.ready && q.text.len() == 5);
    assert_eq!(q.text.last(), Some(&E::NoKim.into()));
    assert_eq!(
        upgrade(&cat, &mut p, &req(&[(1, 1)]), 0, &mut Outcome::default()).unwrap_err(),
        err(E::NoKim)
    );
    p.character.x = 4000;
    assert_eq!(
        refuse(&p, &[(1, 1)]),
        refused(E::ComeCloser {
            npc: "Pháp sư".into()
        })
    );
}

#[test]
fn fuse_locks_unless_every_stone_is_unlocked() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, stone(1), 2, 0, false);
    put(&mut p, 1, stone(5), 4, 0, true);
    put(&mut p, 2, stone(2), 1, 0, false);
    put(&mut p, 3, stone(3), 1, 0, false);
    let req = |stones: &[(u8, u16)]| FuseRequest {
        stones: stones.to_vec(),
    };
    let q = quote_fuse(&cat, &p, &req(&[(0, 2)]));
    assert!(q.ready);
    assert_eq!(
        q.text,
        [
            ql(L::FuseTarget { level: 2 }),
            ql(L::Fee {
                fee: 2,
                currency: Currency::Xu
            }),
            ql(L::Rate { rate: 50 })
        ]
    );
    assert!(!q.preview[0].locked);
    assert_eq!(
        quote_fuse(&cat, &p, &req(&[(0, 1)])).text,
        refused(E::NeedFuseCount { min: 2, max: 24 })
    );
    // Đo J3 Y1: 31%.
    let q = quote_fuse(&cat, &p, &req(&[(2, 1), (3, 1)]));
    assert!(!q.ready);
    assert_eq!(q.text.last(), Some(&E::FuseRateTooLow { rate: 40 }.into()));
    assert_eq!(
        fuse(
            &cat,
            &mut p,
            &req(&[(2, 1), (3, 1)]),
            0,
            &mut Outcome::default()
        )
        .unwrap_err(),
        err(E::FuseRateTooLow { rate: 40 })
    );
    let q = quote_fuse(&cat, &p, &req(&[(1, 4)]));
    assert_eq!(
        q.text,
        [
            ql(L::FuseTargetLocked { level: 6 }),
            ql(L::Fee {
                fee: 410,
                currency: Currency::Xu
            }),
            ql(L::Rate { rate: 100 })
        ]
    );
    let mut out = Outcome::default();
    let d = fuse(&cat, &mut p, &req(&[(1, 4)]), 99, &mut out).unwrap();
    assert!(d.success);
    assert_eq!(
        d.text,
        SmithDone::FuseOk {
            item: "Đá cấp 6".into()
        }
    );
    assert_eq!(
        (d.items[0].item_id, d.items[0].locked, d.items[0].slot),
        (stone(6), true, 1)
    );
    assert_eq!(p.character.xu, 1_000_000 - 410);
    // Đo J3 X4: phí 2 Xu. Thất bại (MN1): mất 1 viên, viên kia ở lại ô cũ.
    let d = fuse(&cat, &mut p, &req(&[(0, 2)]), 50, &mut out).unwrap();
    assert!(!d.success);
    assert_eq!(
        d.text,
        SmithDone::FuseFail {
            lost: 1,
            kept: "Đá cấp 1".into()
        }
    );
    let kept = items::at(&p.bag, 0).unwrap();
    assert_eq!((kept.item_id, kept.qty, kept.locked), (stone(1), 1, false));
    assert_eq!(d.items, [kept]);
    assert_eq!(p.character.xu, 1_000_000 - 410 - 2);
}

#[test]
fn a_failed_fuse_gives_back_one_stone_of_the_highest_level() {
    // Đo MN1: 2 Đá 6 + 2 Đá 5 khoá (62%) thất bại: mất 2 Đá 5 và 1 Đá 6, phí 1.639; 3 Đá 5 (75%): mất 2.
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 4, stone(5), 50, 0, true);
    put(&mut p, 9, stone(6), 7, 0, true);
    let r = FuseRequest {
        stones: vec![(4, 2), (9, 2)],
    };
    assert_eq!(quote_fuse(&cat, &p, &r).rate, 62);
    let d = fuse(&cat, &mut p, &r, 99, &mut Outcome::default()).unwrap();
    assert!(!d.success);
    assert_eq!(
        (
            items::count(&p.bag, stone(5)),
            items::count(&p.bag, stone(6))
        ),
        (48, 6)
    );
    assert_eq!((d.items[0].slot, d.items[0].item_id), (9, stone(6)));
    assert_eq!(p.character.xu, 1_000_000 - 1_639);
    // Lịch sử: các viên mất thật (viên cấp cao nhất còn lại không tính), không nhận gì.
    assert_eq!(
        (d.log.kind, d.log.result, d.log.rate, d.log.roll),
        (ActionKind::Fuse, ActionResult::Failed, Some(62), Some(99))
    );
    assert_eq!(d.log.spent.xu, 1_639);
    assert_eq!(
        d.log.materials,
        [
            ActionItem::plain(stone(5), 2),
            ActionItem::plain(stone(6), 1)
        ]
    );
    assert!(d.log.received.is_empty());
    let r = FuseRequest {
        stones: vec![(4, 3)],
    };
    let d = fuse(&cat, &mut p, &r, 99, &mut Outcome::default()).unwrap();
    assert!(!d.success && d.items[0].qty == 46);
    assert_eq!(items::count(&p.bag, stone(5)), 46);
    // Một viên duy nhất ở ô cấp cao nhất: ô đó giữ nguyên.
    put(&mut p, 9, stone(6), 1, 0, true);
    let r = FuseRequest {
        stones: vec![(4, 3), (9, 1)],
    };
    fuse(&cat, &mut p, &r, 99, &mut Outcome::default()).unwrap();
    assert_eq!(items::at(&p.bag, 9).map(|b| b.qty), Some(1));
    assert_eq!(items::count(&p.bag, stone(5)), 43);
}

#[test]
fn split_and_transmute() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 179, 1, 1, true); // Giáp Đại Tướng +1
    put(&mut p, 1, 306, 1, 0, false); // Nhẫn Trơn +0
    let q = quote_split(&cat, &p, 0);
    let got = vec![(2, "Đá cấp 1".to_string())];
    assert!(q.ready);
    assert_eq!(q.text, [ql(L::Received { items: got.clone() })]);
    assert_eq!(quote_split(&cat, &p, 1).text, refused(E::NeedUpgraded));
    let mut out = Outcome::default();
    let d = split(&cat, &mut p, 0, &mut out).unwrap();
    assert_eq!(d.text, SmithDone::Split { items: got });
    assert_eq!(items::at(&p.bag, 0).unwrap().plus, 0);
    assert_eq!(
        d.items
            .iter()
            .map(|b| (b.item_id, b.qty, b.locked))
            .collect::<Vec<_>>(),
        [(179, 1, true), (stone(1), 2, true)]
    );
    put(&mut p, 0, 179, 1, 3, true);
    for s in 0..crate::items::BAG_CAPACITY {
        if items::at(&p.bag, s).is_none() {
            put(&mut p, s, 0, 1, 0, false);
        }
    }
    p.bag.retain(|b| b.item_id != stone(1));
    put(&mut p, 2, 0, 1, 0, false);
    assert_eq!(
        quote_split(&cat, &p, 0).text.last(),
        Some(&E::BagNoRoom.into())
    );

    let mut p = player(&cat);
    put(&mut p, 0, 366, 1, 1, true); // Nhẫn Quỷ +1
    put(&mut p, 1, 357, 1, 0, false); // Anh Hùng Nhẫn
    put(&mut p, 2, 616, 1, 0, false); // Chuyển hoá sơ cấp
    put(&mut p, 3, 179, 1, 0, false); // Giáp Đại Tướng
    put(&mut p, 4, 35, 1, 0, false); // Bùa
    let req = |source, target, item| TransmuteRequest {
        source,
        target,
        item,
    };
    let q = quote_transmute(&cat, &p, &req(0, 1, 2));
    assert_eq!(
        q.text,
        [ql(L::Transmute {
            source: "Nhẫn Quỷ +1".into(),
            source_tier: "II".into(),
            target: "Anh Hùng Nhẫn".into(),
            target_tier: "II".into(),
            item: "Chuyển hoá trang bị sơ cấp".into(),
            max: 10,
            plus: 1,
            source_item: "Nhẫn Quỷ".into(),
        })]
    );
    assert!(q.ready);
    assert_eq!(
        quote_transmute(&cat, &p, &req(0, 3, 2)).text,
        refused(E::TransmuteSameKind)
    );
    assert_eq!(
        quote_transmute(&cat, &p, &req(0, 1, 4)).text,
        refused(E::NeedTransmute)
    );
    let d = transmute(&cat, &mut p, &req(0, 1, 2), &mut Outcome::default()).unwrap();
    assert!(d.success);
    assert_eq!(
        d.text,
        SmithDone::Transmute {
            target: "Anh Hùng Nhẫn +1".into(),
            source: "Nhẫn Quỷ".into()
        }
    );
    assert_eq!(
        d.items
            .iter()
            .map(|b| (b.item_id, b.plus, b.locked))
            .collect::<Vec<_>>(),
        [(366, 0, true), (357, 1, true)]
    );
    assert_eq!(items::count(&p.bag, 616), 0);
    put(&mut p, 0, 366, 1, 11, true);
    put(&mut p, 1, 357, 1, 0, false);
    put(&mut p, 2, 616, 1, 0, false);
    assert_eq!(
        quote_transmute(&cat, &p, &req(0, 1, 2)).text,
        refused(E::TransmuteMax {
            item: "Chuyển hoá trang bị sơ cấp".into(),
            max: 10
        })
    );
}

#[test]
fn rules_from_the_catalog_change_rate_fee_and_limits() {
    let mut cat = Catalog::measured();
    // world.toml là bảng chủ game chọn (admin production 12/12), khác số mặc định đo từ game gốc ở vài chỗ.
    assert_eq!(owner_smith(), cat.smith);
    cat.smith.steps[0].need = 3;
    cat.smith.steps[0].fee_ring = 77;
    cat.smith.careful = (2, 1);
    cat.smith.fuse_min = 3;
    cat.smith.fuse_min_rate = 10;
    let mut p = player(&cat);
    put(&mut p, 0, 306, 1, 0, false); // Nhẫn Trơn
    put(&mut p, 1, stone(1), 3, 0, true);
    let up = |careful| UpgradeRequest {
        careful,
        item: 0,
        charm: None,
        stones: vec![(1, 1)],
    };
    let q = quote_upgrade(&cat, &p, &up(false));
    // 1 Đá cấp 1 / R 3 = 33%, phí mới.
    assert_eq!((q.rate, q.fee), (33, 77));
    assert_eq!(quote_upgrade(&cat, &p, &up(true)).rate, 66);
    let fuse = FuseRequest {
        stones: vec![(1, 2)],
    };
    assert_eq!(
        quote_fuse(&cat, &p, &fuse).text,
        refused(E::NeedFuseCount { min: 3, max: 24 })
    );
    cat.smith.plus_cap[0].plus = 0;
    assert_eq!(
        quote_upgrade(&cat, &p, &up(false)).text,
        refused(E::PlusMaxed {
            item: "Nhẫn Trơn".into(),
            cap: 0
        })
    );
}

#[test]
fn bad_rules_are_reported() {
    let mut cat = Catalog::measured();
    cat.smith.steps.pop();
    cat.smith.steps[3].cap = 0;
    cat.smith.steps[5].cap = 90;
    cat.smith.careful = (1, 2);
    cat.smith.fuse_max = 30;
    cat.smith.split.ring[2] = 0;
    let p = cat.problems();
    for want in [
        "smith: steps cần đúng 20 dòng",
        "smith: lần nâng +3→+4: trần cap cần 1–100%",
        "smith: trần % không được tăng",
        "smith: careful phải tăng tỉ lệ",
        "smith: cần 2 ≤ fuse_min ≤ fuse_max ≤ 24",
        "smith: split.ring cần không giảm",
    ] {
        assert!(p.iter().any(|x| x.starts_with(want)), "{want}: {p:#?}");
    }
}

#[test]
fn the_smith_refuses_pets() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 1, stone(1), 3, 0, true);
    put(&mut p, 0, 424, 1, 1, false);
    let req = UpgradeRequest {
        careful: false,
        item: 0,
        charm: None,
        stones: vec![(1, 1)],
    };
    let no = refused(E::NotSuitable);
    assert_eq!(quote_upgrade(&cat, &p, &req).text, no);
    assert_eq!(quote_split(&cat, &p, 0).text, no);
}

/// Nhẫn Luyện Ngục (mọi tầng) không cường hoá: Nâng cấp và đích Chuyển hoá từ chối, không mất gì. Nhẫn đã +N từ trước vẫn
/// Tách đá và làm nguồn Chuyển hoá được (chủ game đặt 16/12, docs/rules/smith.md#nâng-cấp).
#[test]
fn luyen_nguc_rings_are_not_upgraded_but_give_back_what_they_have() {
    let cat = Catalog::measured();
    let no = refused(E::NotSuitable);
    for &ring in &cat.smith.ring_tiers {
        let mut p = player(&cat);
        put(&mut p, 0, ring, 1, 0, false);
        put(&mut p, 1, stone(1), 9, 0, true);
        put(&mut p, 2, 306, 1, 1, false); // Nhẫn Trơn +1
        put(&mut p, 3, 616, 1, 0, false); // Chuyển hoá sơ cấp
        for careful in [false, true] {
            let up = UpgradeRequest {
                careful,
                item: 0,
                charm: None,
                stones: vec![(1, 6)],
            };
            let before = p.clone();
            assert_eq!(quote_upgrade(&cat, &p, &up).text, no, "{ring}");
            assert_eq!(
                upgrade(&cat, &mut p, &up, 0, &mut Outcome::default()).unwrap_err(),
                err(E::NotSuitable)
            );
            assert_eq!(p.bag, before.bag);
        }
        assert!(crate::gear::upgrade_preview(&cat, &p, 0).is_none());
        let onto_ring = TransmuteRequest {
            source: 2,
            target: 0,
            item: 3,
        };
        assert_eq!(quote_transmute(&cat, &p, &onto_ring).text, no, "{ring}");

        put(&mut p, 0, ring, 1, 4, true);
        assert!(quote_split(&cat, &p, 0).ready, "{ring}: lấy lại đá");
        split(&cat, &mut p, 0, &mut Outcome::default()).unwrap();
        assert_eq!(items::at(&p.bag, 0).unwrap().plus, 0);
    }
    // Nguồn là nhẫn Luyện Ngục +4, đích Anh Hùng Nhẫn.
    let mut p = player(&cat);
    put(&mut p, 0, 375, 1, 4, true);
    put(&mut p, 1, 357, 1, 0, false);
    put(&mut p, 2, 616, 1, 0, false);
    let from_ring = TransmuteRequest {
        source: 0,
        target: 1,
        item: 2,
    };
    assert!(quote_transmute(&cat, &p, &from_ring).ready);
}

/// Admin để mỗi cấp + cộng 0% thì cải trang không nâng, không nhận Chuyển hoá, không có bản xem trước; món đã có + vẫn Tách
/// đá lấy lại được. Cánh không đổi.
#[test]
fn costumes_whose_plus_adds_nothing_are_not_upgraded() {
    let mut cat = Catalog::measured();
    assert!(upgradable(&cat, 799, 7) && upgradable(&cat, 396, 7));
    let mut p = player(&cat);
    put(&mut p, 1, stone(5), 3, 0, true);
    put(&mut p, 0, 799, 1, 3, false);
    p.bag[0].roll = 7;
    let req = UpgradeRequest {
        careful: false,
        item: 0,
        charm: None,
        stones: vec![(1, 2)],
    };
    assert!(quote_upgrade(&cat, &p, &req).ready);
    assert!(crate::gear::upgrade_preview(&cat, &p, 0).is_some());
    cat.gear.costume.plus_percent = Some(0);
    assert!(!upgradable(&cat, 799, 7) && upgradable(&cat, 396, 7));
    assert_eq!(quote_upgrade(&cat, &p, &req).text, refused(E::NotSuitable));
    assert!(crate::gear::upgrade_preview(&cat, &p, 0).is_none());
    assert!(quote_split(&cat, &p, 0).ready);
    assert_eq!(
        crate::gear::lines(&cat, 799, 7, 0, 3),
        crate::gear::lines(&cat, 799, 7, 0, 0)
    );
}

/// Cải trang đập như cánh, trần +8, cột riêng của nó khi đặt (docs/rules/items.md#cải-trang); giữ hạn dùng.
#[test]
fn costumes_upgrade_like_wings_up_to_plus_8() {
    let mut cat = Catalog::measured();
    let quote = |cat: &Catalog, item: u32, plus: u8| {
        let mut p = player(cat);
        p.character.level = 151;
        put(&mut p, 1, stone(5), 3, 0, true);
        put(&mut p, 0, item, 1, plus, false);
        p.bag[0].roll = 7;
        let q = quote_upgrade(
            cat,
            &p,
            &UpgradeRequest {
                careful: true,
                item: 0,
                charm: None,
                stones: vec![(1, 2)],
            },
        );
        (q.ready, q.rate, q.fee, q.kim)
    };
    for plus in 0..8 {
        let costume = quote(&cat, 799, plus);
        assert!(costume.0, "+{plus}");
        assert_eq!(costume, quote(&cat, 396, plus), "+{plus}");
    }
    assert!(!quote(&cat, 799, 8).0, "+8 là trần");
    assert!(quote(&cat, 396, 8).0);
    for level in [1, 151, 300] {
        assert_eq!(item_plus_cap(&cat, cat.item(799).unwrap(), level), 8);
    }
    assert_eq!(
        split_value(&cat.smith, EquipSlot::Costume, 8),
        split_value(&cat.smith, EquipSlot::Wing, 8)
    );
    // Cột riêng của cải trang không đổi cánh.
    let wing = quote(&cat, 396, 3);
    cat.smith.steps[3].need_costume = cat.smith.steps[3].need.max(1) * 100;
    cat.smith.steps[3].fee_costume = 77;
    cat.smith.split.costume = vec![5];
    let own = quote(&cat, 799, 3);
    assert_eq!(own.2, 77);
    assert!(own.1 < wing.1);
    assert_eq!(quote(&cat, 396, 3), wing);
    assert_eq!(split_value(&cat.smith, EquipSlot::Costume, 1), 5);
    // Nâng thật: mọi dòng lên 10% gốc, hạn dùng còn nguyên.
    let mut p = player(&cat);
    put(&mut p, 1, stone(12), 3, 0, true);
    put(&mut p, 0, 799, 1, 0, false);
    p.bag[0].roll = 7;
    p.bag[0].term = Term::Days(7);
    let req = UpgradeRequest {
        careful: false,
        item: 0,
        charm: None,
        stones: vec![(1, 2)],
    };
    let d = upgrade(&cat, &mut p, &req, 0, &mut Outcome::default()).unwrap();
    assert!(d.success);
    let it = crate::items::at(&p.bag, 0).unwrap();
    assert_eq!((it.plus, it.term), (1, Term::Days(7)));
    for l in crate::gear::lines(&cat, 799, 7, 0, it.plus) {
        assert_eq!(l.plus, (l.base + 5) / 10);
    }
    assert!(!super::pair::reelement_gear(&cat, &p, &p.bag[0].clone()));
    // Hết hạn: không nâng nữa, vẫn tách lấy lại đá.
    p.bag.iter_mut().find(|b| b.slot == 0).unwrap().term = Term::Ended;
    assert_eq!(quote_upgrade(&cat, &p, &req).text, refused(E::NotSuitable));
    assert!(quote_split(&cat, &p, 0).ready);
}

/// Cánh đập như Áo cùng cấp: cùng phí, Kim, tỉ lệ và Tách đá (trần theo cấp nhân vật, nhân vật 151 tới +16); mỗi
/// cấp thêm % vào một trong 3 dòng (docs/rules/smith.md, docs/rules/items.md#cánh).
#[test]
fn wings_upgrade_and_split_like_armor() {
    let cat = Catalog::measured();
    let armor = cat
        .items
        .iter()
        .find(|i| {
            i.equip
                .as_ref()
                .is_some_and(|e| e.slot == EquipSlot::Armor && e.level == 101)
        })
        .expect("có áo cấp 101")
        .id;
    let req = |careful| UpgradeRequest {
        careful,
        item: 0,
        charm: None,
        stones: vec![(1, 2)],
    };
    for plus in [0, 5, 12, 15] {
        let quote = |item| {
            let mut p = player(&cat);
            p.character.level = 151;
            put(&mut p, 1, stone(5), 3, 0, true);
            put(&mut p, 0, item, 1, plus, false);
            p.bag[0].roll = 7;
            let q = quote_upgrade(&cat, &p, &req(true));
            (q.ready, q.rate, q.fee, q.kim)
        };
        let wing = quote(396);
        assert!(wing.0, "+{plus}");
        assert_eq!(wing, quote(armor), "+{plus}");
        assert_eq!(
            split_value(&cat.smith, EquipSlot::Wing, plus),
            split_value(&cat.smith, EquipSlot::Armor, plus)
        );
    }
    assert_eq!(plus_cap(&cat.smith, 101), 16);
    let mut p = player(&cat);
    put(&mut p, 1, stone(12), 3, 0, true);
    put(&mut p, 0, 396, 1, 0, false);
    p.bag[0].roll = 7;
    let mut out = Outcome::default();
    let before = crate::gear::lines(&cat, 396, 7, 0, 0);
    let d = upgrade(&cat, &mut p, &req(false), 0, &mut out).unwrap();
    assert!(d.success && d.items[0].plus == 1);
    let after = crate::gear::lines(&cat, 396, 7, 0, 1);
    let total = |l: &[crate::gear::Line]| l.iter().map(|l| l.total()).sum::<u32>();
    assert_eq!(after.len(), 3);
    assert!((1..=3).contains(&(total(&after) - total(&before))));
    // Cánh không có hệ: Đổi hệ vẫn trả "Vật phẩm không phù hợp".
    assert!(!super::pair::reelement_gear(&cat, &p, &p.bag[0].clone()));
}

#[test]
fn split_warnings_only_when_an_edit_makes_split_pay_more_than_default() {
    // Số đo game gốc: vũ khí vốn tách lãi đá (bù bằng phí, Kim và món mất), không cảnh báo.
    assert!(split_value(&D, EquipSlot::Weapon, 1) > upgrade_value_floor(&D, EquipSlot::Weapon, 1));
    assert!(split_warnings(&D, &D).is_empty());
    // Có Cẩn thận 3/2: R × 2 / 3 mỗi lần (6→4, 9→6, 50→33).
    assert_eq!(upgrade_value_floor(&D, EquipSlot::Ring, 3), 4 + 6 + 33);
    // R của +0→+1 còn 1: tách nhẫn +1 ra 3 Đá cấp 1, đập chỉ tốn 0 (1 × 2 / 3).
    let mut cheap = D.clone();
    cheap.steps[0].need = 1;
    let w = split_warnings(&cheap, &D);
    assert_eq!(w.len(), 3, "{w:#?}");
    assert!(
        w[0].starts_with(
            "Pháp sư: tách nhẫn, dây chuyền +1 ra 3 Đá cấp 1, đập từ +0 lên +1 tốn trung bình ít nhất 0 (có Cẩn \
             thận); lãi 3 (mặc định 0)"
        ),
        "{}",
        w[0]
    );
    // Cẩn thận mạnh hơn: đá rẻ đi mà bảng không đổi.
    let mut careful = D.clone();
    careful.careful = (4, 1);
    assert!(split_warnings(&careful, &D)
        .iter()
        .any(|w| w.contains("tách nhẫn, dây chuyền")));
    // Bỏ phí vũ khí: chỗ lãi sẵn của vũ khí mất phần bù.
    let mut free = D.clone();
    for st in &mut free.steps {
        st.fee_weapon = 0;
    }
    let w = split_warnings(&free, &D);
    assert_eq!(w.len(), 1, "{w:#?}");
    assert!(
        w[0].contains("tách vũ khí +1") && w[0].contains("phí 0 Xu (mặc định 30)"),
        "{}",
        w[0]
    );
    // Tách ít hơn thì không cảnh báo; cấp + không đạt được thì không xét.
    let mut stingy = D.clone();
    stingy.split.weapon = vec![1; 7];
    assert!(split_warnings(&stingy, &D).is_empty());
    let mut low = cheap.clone();
    for c in low.plus_cap.iter_mut().chain(&mut low.weapon_plus_cap) {
        c.plus = 0;
    }
    assert!(split_warnings(&low, &D).is_empty());
}

/// docs/rules/smith.md#vũ-khí-17-20: chỉ trang bị cấp 151 quá +16 (cánh, cải trang, nhẫn Luyện Ngục không); R nhân đôi tiếp,
/// tỉ lệ 8, 6, 5, 4%, trượt về mốc +16, +18, bùa thần cấp giữ cấp.
#[test]
fn only_tier_151_gear_goes_past_16() {
    let cat = Catalog::measured();
    let cap = |id: u32| item_plus_cap(&cat, cat.item(id).unwrap(), 200);
    for id in (738..=743).chain(750..=797) {
        assert_eq!(cap(id), 20, "món {id}");
    }
    let over: Vec<u32> = cat
        .items
        .iter()
        .filter(|d| d.equip.is_some() && upgradable(&cat, d.id, 7))
        .filter(|d| !(738..=743).contains(&d.id) && !(750..=797).contains(&d.id))
        .filter(|d| item_plus_cap(&cat, d, 200) > GEAR_PLUS_MAX)
        .map(|d| d.id)
        .collect();
    assert!(over.is_empty(), "{over:?}");
    // Admin đặt bảng cao hơn thì cánh, cải trang vẫn dừng ở +16.
    for slot in [EquipSlot::Wing, EquipSlot::Costume] {
        assert_eq!(gear_plus_cap(&cat.smith, slot, 200), GEAR_PLUS_MAX);
        assert_eq!(slot_plus_max(slot), GEAR_PLUS_MAX);
    }
    assert_eq!(slot_plus_max(EquipSlot::Armor), PLUS_MAX);

    // (viên, cấp đá) chạm trần; một viên Đá cấp 12 thì bước nào cũng chạm.
    let sm = &cat.smith;
    for (plus, rate, careful, count, stone_k) in [
        (16, 8, 12, 1, 11),
        (17, 6, 9, 1, 11),
        (18, 5, 7, 2, 11),
        (19, 4, 6, 3, 11),
    ] {
        assert_eq!(
            need_for(sm, EquipSlot::Weapon, plus),
            2 * need_for(sm, EquipSlot::Weapon, plus - 1)
        );
        let at = |v, c| upgrade_rate(sm, EquipSlot::Weapon, plus, v, c);
        let v = count * stone_value(stone_k);
        assert_eq!((at(v, false), at(v, true)), (rate, careful), "+{plus}");
        assert!(at(v - stone_value(stone_k), false) < rate, "+{plus}");
        assert_eq!(at(stone_value(12), false), rate, "+{plus}");
    }

    let mut p = player(&cat);
    p.character.xu = 100_000_000;
    put(&mut p, 0, 740, 1, 16, true);
    put(&mut p, 1, stone(12), 50, 0, true);
    put(&mut p, 2, 38, 5, 0, false);
    put(&mut p, 3, 816, 5, 0, false);
    let req = |charm| UpgradeRequest {
        careful: false,
        item: 0,
        charm,
        stones: vec![(1, 1)],
    };
    let mut out = Outcome::default();
    assert_eq!(
        quote_upgrade(&cat, &p, &req(Some(2))).text,
        refused(E::CharmTooLow {
            item: "Bùa bảo vệ siêu cấp".into(),
            max: 16
        })
    );
    let q = quote_upgrade(&cat, &p, &req(None));
    assert_eq!((q.ready, q.rate, q.fee), (true, 8, 1_025_000));
    for want in 17..=20 {
        let d = upgrade(&cat, &mut p, &req(None), 0, &mut out).unwrap();
        assert!(d.success && d.items[0].plus == want);
    }
    assert_eq!(
        quote_upgrade(&cat, &p, &req(None)).text,
        refused(E::PlusMaxed {
            item: cat.item_name(740),
            cap: 20
        })
    );
    p.bag[0].plus = 19;
    let kept = upgrade(&cat, &mut p, &req(Some(3)), 99, &mut out).unwrap();
    assert_eq!((kept.success, kept.items[0].plus), (false, 19));
    let fell = upgrade(&cat, &mut p, &req(None), 99, &mut out).unwrap();
    assert_eq!((fell.success, fell.items[0].plus), (false, 18));
    assert_eq!(items::at(&p.bag, 3).unwrap().qty, 4);

    // +18 là mốc: lần lên +19 hỏng không tụt, không cần bùa. +17 hỏng về +16, có bùa thần cấp thì giữ.
    let same = upgrade(&cat, &mut p, &req(None), 99, &mut out).unwrap();
    assert_eq!((same.success, same.items[0].plus), (false, 18));
    p.bag[0].plus = 17;
    let kept = upgrade(&cat, &mut p, &req(Some(3)), 99, &mut out).unwrap();
    assert_eq!((kept.success, kept.items[0].plus), (false, 17));
    let fell = upgrade(&cat, &mut p, &req(None), 99, &mut out).unwrap();
    assert_eq!((fell.success, fell.items[0].plus), (false, 16));
}

/// Áo cấp 151 theo cùng luật với vũ khí: lên được +20, mốc +18, phí và độ khó của áo.
#[test]
fn armor_151_climbs_to_20_with_the_same_marks() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    p.character.xu = 100_000_000;
    put(&mut p, 0, 752, 1, 16, true); // Áo Long Khải
    put(&mut p, 1, stone(12), 50, 0, true);
    let req = UpgradeRequest {
        careful: false,
        item: 0,
        charm: None,
        stones: vec![(1, 1)],
    };
    let mut out = Outcome::default();
    for (rate, fee) in [(8, 309_800), (6, 464_700), (5, 697_000), (4, 1_045_600)] {
        let q = quote_upgrade(&cat, &p, &req);
        assert_eq!((q.ready, q.rate, q.fee), (true, rate, fee));
        assert!(upgrade(&cat, &mut p, &req, 0, &mut out).unwrap().success);
    }
    assert_eq!(p.bag[0].plus, 20);
    assert_eq!(
        quote_upgrade(&cat, &p, &req).text,
        refused(E::PlusMaxed {
            item: cat.item_name(752),
            cap: 20
        })
    );
    for (from, to) in [(19, 18), (18, 18), (17, 16), (16, 16)] {
        p.bag[0].plus = from;
        let d = upgrade(&cat, &mut p, &req, 99, &mut out).unwrap();
        assert_eq!((d.success, d.items[0].plus), (false, to), "từ +{from}");
    }
}

/// Bảng admin đã lưu `plus_cap` tới +16 thì áo, nón, giày vẫn dừng ở +16 cho tới khi admin nâng bảng.
#[test]
fn a_saved_plus_cap_keeps_armor_at_16() {
    let mut s = D.clone();
    s.plus_cap.truncate(3);
    s.plus_cap.push(PlusCap {
        max_level: u16::MAX,
        plus: 16,
    });
    assert_eq!(gear_plus_cap(&s, EquipSlot::Armor, 151), 16);
    assert_eq!(gear_plus_cap(&s, EquipSlot::Weapon, 151), 20);
}

/// Trang bị +17…+20 chỉ chuyển được bằng Chuyển hoá siêu cấp, vẫn theo luật cùng loại và bậc bằng hoặc cao hơn.
#[test]
fn the_top_transmuter_moves_a_weapon_past_16() {
    let cat = Catalog::measured();
    let req = |target| TransmuteRequest {
        source: 0,
        target,
        item: 2,
    };
    for plus in 17..=PLUS_MAX {
        let mut p = player(&cat);
        put(&mut p, 0, 740, 1, plus, false);
        put(&mut p, 1, 738, 1, 0, false);
        put(&mut p, 2, 618, 1, 0, false);
        assert_eq!(
            quote_transmute(&cat, &p, &req(1)).text,
            refused(E::TransmuteMax {
                item: "Chuyển hoá trang bị cao cấp".into(),
                max: 16
            })
        );
        put(&mut p, 2, 830, 2, 0, false);
        assert!(quote_transmute(&cat, &p, &req(1)).ready, "+{plus}");
        let d = transmute(&cat, &mut p, &req(1), &mut Outcome::default()).unwrap();
        let got: Vec<_> = d
            .items
            .iter()
            .map(|b| (b.item_id, b.plus, b.locked))
            .collect();
        assert_eq!(got, [(740, 0, false), (738, plus, true)]);
        assert_eq!(items::count(&p.bag, 830), 1);
    }

    let mut p = player(&cat);
    put(&mut p, 0, 740, 1, 20, false);
    put(&mut p, 1, 282, 1, 0, false); // Lôi Kiếm, cấp 101
    put(&mut p, 2, 830, 1, 0, false);
    put(&mut p, 3, 752, 1, 0, false); // Áo Long Khải
    assert_eq!(
        quote_transmute(&cat, &p, &req(1)).text,
        refused(E::TransmuteTier)
    );
    assert_eq!(
        quote_transmute(&cat, &p, &req(3)).text,
        refused(E::TransmuteSameKind)
    );
}

/// Bảng admin lưu trước 17/12 (16 lần nâng, chưa có `weapon_plus_cap`) vẫn đọc được: nối 4 dòng mặc định, trần không cao hơn
/// dòng cuối đã lưu.
#[test]
fn a_saved_table_with_16_steps_gets_the_new_ones() {
    let mut old = D.clone();
    old.steps.truncate(16);
    old.steps[15].cap = 5;
    let mut v = serde_json::to_value(&old).unwrap();
    v.as_object_mut().unwrap().remove("weapon_plus_cap");
    let new: SmithRules = serde_json::from_value(v).unwrap();
    assert_eq!(new.steps[..16], old.steps[..]);
    assert_eq!(
        new.steps[16..].iter().map(|s| s.cap).collect::<Vec<_>>(),
        [5, 5, 5, 4]
    );
    assert_eq!(new.steps[19].fee_weapon, 3_459_000);
    assert_eq!(new.weapon_plus_cap, D.weapon_plus_cap);
    let mut bad = Vec::new();
    super::config::rule_problems(&new, &mut bad);
    assert!(bad.is_empty(), "{bad:?}");
}

fn element_of(p: &Player, slot: u8) -> (u8, bool) {
    let b = items::at(&p.bag, slot).unwrap();
    (b.element, b.locked)
}

#[test]
fn reelement_needs_linh_chau_by_tier_and_keeps_the_item() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 306, 1, 3, false); // Nhẫn Trơn +3, cấp 1: 1 viên
    p.bag[0].element = 1;
    p.bag[0].roll = 42;
    put(&mut p, 1, 19, 5, 0, true); // Lôi Linh Châu khoá
    put(&mut p, 2, 18, 5, 0, false); // Hỏa Linh Châu
    put(&mut p, 3, 357, 1, 0, false); // Anh Hùng Nhẫn, cấp 51: 3 viên
    put(&mut p, 4, 375, 1, 0, false); // Luyện Ngục Tầng 1: chỉ số cố định
    let prompt = refused(reelement_prompt(&cat));
    assert_eq!(quote_reelement(&cat, &p, &[]).text, prompt);
    assert_eq!(
        quote_reelement(&cat, &p, &[0]).text,
        refused(E::ReelementNeed {
            item: "Nhẫn Trơn +3".into(),
            element: "Hỏa".into(),
            need: 1
        })
    );
    assert_eq!(quote_reelement(&cat, &p, &[1]).text, prompt);
    assert_eq!(
        quote_reelement(&cat, &p, &[4, 1]).text,
        refused(E::NotSuitable)
    );
    assert_eq!(quote_reelement(&cat, &p, &[0, 3]).text, prompt);
    assert_eq!(
        quote_reelement(&cat, &p, &[3]).text,
        refused(E::ReelementNeedNoElement {
            item: "Anh Hùng Nhẫn".into(),
            need: 3
        })
    );
    assert_eq!(
        quote_reelement(&cat, &p, &[0, 2]).text,
        refused(E::AlreadyElement {
            item: "Nhẫn Trơn +3".into(),
            element: "Hỏa".into()
        })
    );
    put(&mut p, 5, 20, 2, 0, false);
    assert_eq!(
        quote_reelement(&cat, &p, &[3, 5]).text,
        refused(E::NeedItems {
            need: 3,
            item: "Thủy Linh Châu".into(),
            have: 2
        })
    );
    let q = quote_reelement(&cat, &p, &[1, 0]);
    assert!(q.ready, "{:?}", q.text);
    assert_eq!(
        q.text,
        [
            ql(L::Reelement {
                item: "Nhẫn Trơn +3".into(),
                from: "Hỏa".into(),
                to: "Lôi".into()
            }),
            ql(L::ItemCount {
                item: "Lôi Linh Châu".into(),
                have: 5,
                need: 1
            }),
            ql(L::Rate { rate: 100 }),
            ql(L::ReelementLockedNote)
        ]
    );
    assert_eq!((q.preview[0].element, q.preview[0].locked), (2, true));
    let d = reelement(&cat, &mut p, &[0, 1], &mut Outcome::default()).unwrap();
    assert!(d.success);
    assert_eq!(
        d.text,
        SmithDone::Reelement {
            item: "Nhẫn Trơn +3".into(),
            element: "Lôi".into()
        }
    );
    assert_eq!(element_of(&p, 0), (2, true));
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!((b.plus, b.roll), (3, 42));
    assert_eq!(items::at(&p.bag, 1).unwrap().qty, 4);
    assert_eq!(d.items.len(), 2);
    // Cấp 51: 3 Hỏa Linh Châu, không khoá thì món giữ nguyên chưa khoá. Món không hệ: dòng đầu riêng.
    assert_eq!(
        quote_reelement(&cat, &p, &[3, 2]).text[0],
        ql(L::ReelementFromNone {
            item: "Anh Hùng Nhẫn".into(),
            to: "Hỏa".into()
        })
    );
    reelement(&cat, &mut p, &[3, 2], &mut Outcome::default()).unwrap();
    assert_eq!(element_of(&p, 3), (1, false));
    assert_eq!(items::at(&p.bag, 2).unwrap().qty, 2);
    assert_eq!(reelement_need(&cat, 21), 1);
    assert_eq!(reelement_need(&cat, 101), 10);
}

/// Lời lúc trống theo `smith.reelement` đang chạy: admin đổi số viên thì cửa sổ đổi theo, bậc cùng số viên gộp lại.
#[test]
fn the_empty_reelement_window_follows_the_running_rules() {
    let mut cat = Catalog::measured();
    let rows = |r: &[(&[u16], u16)]| E::ReelementPrompt {
        needs: ReelementNeeds::new(&r.iter().map(|(t, n)| (t.to_vec(), *n)).collect::<Vec<_>>()),
    };
    assert_eq!(
        reelement_prompt(&cat),
        rows(&[(&[1, 21], 1), (&[51], 3), (&[101, 151], 10)])
    );
    cat.smith.reelement[1].stones = 5;
    cat.smith.reelement[2].min_level = 151;
    cat.smith.reelement[2].stones = 20;
    let p = player(&cat);
    assert_eq!(
        quote_reelement(&cat, &p, &[]).text,
        refused(rows(&[(&[1, 21], 1), (&[51, 101], 5), (&[151], 20)]))
    );
}

/// Luyện đá lúc trống: server trả số viên theo `fuse_min`, `fuse_max` đang chạy (client hỏi ngay khi mở cửa sổ).
#[test]
fn the_empty_fuse_window_answers_with_the_running_limits() {
    let mut cat = Catalog::measured();
    (cat.smith.fuse_min, cat.smith.fuse_max) = (3, 20);
    let p = player(&cat);
    let q = quote_fuse(&cat, &p, &FuseRequest { stones: Vec::new() });
    assert!(!q.ready);
    assert_eq!(q.text, refused(E::NeedFuseCount { min: 3, max: 20 }));
}

#[test]
fn reelement_mixes_locked_and_unlocked_linh_chau_locked_first() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 357, 1, 0, false); // Anh Hùng Nhẫn, cấp 51: 3 viên
    put(&mut p, 1, 19, 1, 0, true); // 1 Lôi Linh Châu khoá
    put(&mut p, 2, 19, 5, 0, false); // 5 Lôi Linh Châu
    put(&mut p, 3, 18, 5, 0, false); // Hỏa Linh Châu
    put(&mut p, 4, 19, 2, 0, true); // thêm 2 Lôi Linh Châu khoá

    // Một chồng không đủ, hai chồng cộng lại đủ; ô trùng, quá 3 ô là lời lúc trống; khác loại bị từ chối.
    assert_eq!(
        quote_reelement(&cat, &p, &[0, 1]).text,
        refused(E::NeedItems {
            need: 3,
            item: "Lôi Linh Châu".into(),
            have: 1
        })
    );
    assert_eq!(
        quote_reelement(&cat, &p, &[0, 1, 1]).text,
        refused(reelement_prompt(&cat))
    );
    assert_eq!(
        quote_reelement(&cat, &p, &[0, 1, 2, 4]).text,
        refused(reelement_prompt(&cat))
    );
    assert_eq!(
        quote_reelement(&cat, &p, &[0, 2, 3]).text,
        refused(E::ReelementMixed)
    );
    // Khoá trước: 1 khoá + 2 không khoá, món ra khoá giao dịch.
    let q = quote_reelement(&cat, &p, &[2, 0, 1]);
    assert!(q.ready, "{:?}", q.text);
    assert_eq!(
        q.text[1],
        ql(L::ItemCount {
            item: "Lôi Linh Châu".into(),
            have: 6,
            need: 3
        })
    );
    assert_eq!(q.text.last(), Some(&ql(L::ReelementLockedNote)));
    assert!(q.preview[0].locked);
    let d = reelement(&cat, &mut p, &[2, 0, 1], &mut Outcome::default()).unwrap();
    assert!(d.success);
    assert_eq!(element_of(&p, 0), (2, true));
    assert!(items::at(&p.bag, 1).is_none());
    assert_eq!(items::at(&p.bag, 2).unwrap().qty, 3);
    assert_eq!(
        d.log
            .materials
            .iter()
            .map(|m| (m.qty, m.locked))
            .collect::<Vec<_>>(),
        [(1, true), (2, false)]
    );
    // Chồng khoá đủ một mình: chồng không khoá không bị đụng tới.
    put(&mut p, 5, 306, 1, 0, false); // Nhẫn Trơn, cấp 1: 1 viên
    p.bag.iter_mut().find(|b| b.slot == 5).unwrap().element = 1;
    reelement(&cat, &mut p, &[5, 2, 4], &mut Outcome::default()).unwrap();
    assert_eq!(element_of(&p, 5), (2, true));
    assert_eq!(items::at(&p.bag, 2).unwrap().qty, 3);
    assert_eq!(items::at(&p.bag, 4).unwrap().qty, 1);
}

#[test]
fn ring_merge_takes_two_full_rings_of_one_tier() {
    // Chủ game chọn ghép nhẫn 70% (admin production 12/12); test đặt lại 50% mặc định để số bốc 50 / 49 ra thua / thắng.
    let mut cat = Catalog::measured();
    cat.smith.ring_rate = 50;
    let mut p = player(&cat);
    let full = |p: &mut Player, slot: u8, item: u32, locked: bool| {
        put(p, slot, item, 1, 0, locked);
        let max = cat.max_durability(item);
        p.bag
            .iter_mut()
            .find(|b| b.slot == slot)
            .unwrap()
            .durability = max;
    };
    assert_eq!(quote_ring(&cat, &p, &[]).text, refused(ring_prompt(50, 0)));
    full(&mut p, 0, 375, false);
    assert_eq!(
        quote_ring(&cat, &p, &[0]).text,
        refused(E::RingPrompt { rate: 50, n: 1 })
    );
    full(&mut p, 1, 402, false);
    assert_eq!(quote_ring(&cat, &p, &[0, 1]).text, refused(E::RingSameTier));
    put(&mut p, 2, 306, 1, 0, false);
    assert_eq!(quote_ring(&cat, &p, &[0, 2]).text, refused(E::NotSuitable));
    full(&mut p, 3, 375, true);
    p.bag.iter_mut().find(|b| b.slot == 3).unwrap().durability -= 1;
    assert_eq!(
        quote_ring(&cat, &p, &[0, 3]).text,
        refused(E::RingWorn {
            item: "Luyện Ngục Tầng 1".into()
        })
    );
    full(&mut p, 3, 375, true);
    let q = quote_ring(&cat, &p, &[0, 3]);
    assert!(q.ready, "{:?}", q.text);
    assert_eq!(q.rate, 50);
    assert_eq!(
        q.text,
        [
            E::RingPrompt { rate: 50, n: 2 }.into(),
            ql(L::RingResultLocked {
                item: "Luyện Ngục Tầng 2".into()
            })
        ]
    );
    // Thất bại: mất nhẫn khoá trước, nhẫn kia còn.
    let d = ring_merge(&cat, &mut p, &[0, 3], 50, &mut Outcome::default()).unwrap();
    assert!(!d.success);
    assert_eq!(
        d.text,
        SmithDone::RingFail {
            item: "Luyện Ngục Tầng 1".into()
        }
    );
    assert!(items::at(&p.bag, 3).is_none());
    assert!(items::at(&p.bag, 0).is_some());
    // Lịch sử: tỉ lệ cấu hình, số bốc, chỉ nhẫn mất là nguyên liệu, không nhận gì.
    assert_eq!(
        (d.log.kind, d.log.result, d.log.rate, d.log.roll),
        (
            ActionKind::RingMerge,
            ActionResult::Failed,
            Some(50),
            Some(50)
        )
    );
    assert_eq!(
        (d.log.materials.clone(), d.log.received.clone()),
        (vec![ActionItem::plain(375, 1)], vec![])
    );
    // Thành công: nhận tầng kế, đầy độ bền, không khoá khi cả hai chưa khoá.
    full(&mut p, 3, 375, false);
    let d = ring_merge(&cat, &mut p, &[0, 3], 49, &mut Outcome::default()).unwrap();
    assert!(d.success);
    assert_eq!(
        d.text,
        SmithDone::RingOk {
            item: "Luyện Ngục Tầng 2".into()
        }
    );
    assert_eq!(items::count(&p.bag, 375), 0);
    let r = p.bag.iter().find(|b| b.item_id == 402).unwrap();
    assert_eq!((r.durability, r.locked), (cat.max_durability(402), false));
    assert_eq!(d.items, vec![*r]);
    assert_eq!(
        (d.log.result, d.log.roll),
        (ActionResult::Success, Some(49))
    );
    assert_eq!(
        (d.log.materials.clone(), d.log.received.clone()),
        (vec![unlocked(375), unlocked(375)], vec![unlocked(402)])
    );
    full(&mut p, 5, 749, false);
    full(&mut p, 6, 749, false);
    assert_eq!(
        quote_ring(&cat, &p, &[5, 6]).text,
        refused(E::RingTop {
            item: "Luyện Ngục Tầng 6".into()
        })
    );
}

#[test]
fn bad_reelement_and_ring_rules_are_reported() {
    let mut cat = Catalog::measured();
    cat.smith.reelement[1].min_level = 0;
    cat.smith.linh_chau[1].element = 1;
    cat.smith.ring_tiers = vec![375, 393];
    cat.smith.ring_rate = 0;
    let p = cat.problems();
    for want in [
        "smith: reelement cần",
        "smith: linh_chau cần",
        "smith: ring_tiers 393 không phải nhẫn",
        "smith: ring_rate cần 1–100",
    ] {
        assert!(p.iter().any(|x| x.starts_with(want)), "{want}: {p:#?}");
    }
}

fn pet_lines(cat: &Catalog, p: &Player, slot: u8) -> Vec<crate::gear::Line> {
    let b = items::at(&p.bag, slot).unwrap();
    crate::gear::lines(cat, b.item_id, b.roll, b.quality, b.plus)
}

fn line(stat: crate::gear::Stat, base: u32) -> crate::gear::Line {
    crate::gear::Line {
        stat,
        base,
        plus: 0,
        gem: 0,
    }
}

#[test]
fn pets_have_two_default_percent_lines_that_do_not_grow_with_plus() {
    use crate::gear::Stat;
    let cat = Catalog::measured();
    let mut p = player(&cat);
    // Ảnh bản 1.2.0 (04/12): Slime 3% sinh lực + 2% hấp thu, Chồn 2% sức tấn công + 1% xuyên giáp, Dơi 2% chí mạng + 1% cản đòn.
    for (slot, id, want) in [
        (0, 423, [line(Stat::HpPct, 3), line(Stat::Absorb, 2)]),
        (1, 424, [line(Stat::AttackPct, 2), line(Stat::Pierce, 1)]),
        (2, 425, [line(Stat::Crit, 2), line(Stat::Block, 1)]),
    ] {
        put(&mut p, slot, id, 1, 0, false);
        let mut got = pet_lines(&cat, &p, slot);
        got.sort_by_key(|l| l.stat);
        let mut want = want.to_vec();
        want.sort_by_key(|l| l.stat);
        assert_eq!(got, want, "{id}");
        // +8 không có lần Khai Linh nào (plus sửa tay): dòng mặc định không đổi.
        assert_eq!(crate::gear::lines(&cat, id, 0, 0, 8).len(), 2);
    }
}

#[test]
fn spirit_open_adds_one_level_and_a_random_step_per_pill_up_to_eight() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 425, 1, 0, false); // Dơi nhỏ
    put(&mut p, 1, 717, 20, 0, true); // Khai Linh Đan khoá
    put(&mut p, 2, 306, 1, 0, false); // Nhẫn Trơn: không phải thú
    assert_eq!(quote_open(&cat, &p, &[]).text, refused(open_prompt(&cat)));
    assert_eq!(
        open_prompt(&cat),
        E::OpenPrompt {
            cost: 1,
            pill: "Khai Linh Đan".into(),
            max: 8,
            step: 3
        }
    );
    assert_eq!(quote_open(&cat, &p, &[2]).text, refused(E::NotSuitable));
    assert_eq!(quote_open(&cat, &p, &[1]).text, refused(open_prompt(&cat)));
    assert_eq!(
        quote_open(&cat, &p, &[0]).text,
        refused(E::OpenNeedPill {
            pet: "Thú cưng Dơi nhỏ".into(),
            cost: 1,
            pill: "Khai Linh Đan".into()
        })
    );
    let q = quote_open(&cat, &p, &[1, 0]);
    assert!(q.ready, "{:?}", q.text);
    assert_eq!(
        q.text,
        [
            ql(L::OpenHeader {
                pet: "Thú cưng Dơi nhỏ".into()
            }),
            ql(L::OpenStep {
                level: 0,
                next: 1,
                pct: 3
            }),
            ql(L::ItemCount {
                item: "Khai Linh Đan".into(),
                have: 20,
                need: 1
            }),
            ql(L::Rate { rate: 100 }),
            ql(L::PetLockedNote {
                item: "Khai Linh Đan".into()
            })
        ]
    );
    let d = spirit_open(&cat, &mut p, &[0, 1], 77, &mut Outcome::default()).unwrap();
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!((b.plus, b.locked), (1, true));
    assert_eq!(spirit_level(b.roll as u32), 1);
    // Lần đầu bốc đủ 3 chỉ số khác nhau: một dòng 3%, hai dòng 0% nằm trong mã bốc nhưng không hiện.
    assert_eq!(spirit_slots(b.roll as u32).len(), SPIRIT_LINES);
    let lines = pet_lines(&cat, &p, 0);
    assert_eq!(lines.len(), 3);
    let l = lines[2];
    assert_eq!(l.base, 3);
    assert_eq!(
        d.text,
        SmithDone::SpiritOpen {
            pet: "Thú cưng Dơi nhỏ +1".into(),
            pct: 3,
            stat: l.stat.lower()
        }
    );
    assert_eq!(items::at(&p.bag, 1).unwrap().qty, 19);
    // Tới +8: vẫn đúng 3 dòng, cộng lại 8 × 3%, mỗi chỉ số một dòng.
    for r in 1..8 {
        spirit_open(&cat, &mut p, &[0, 1], r * 7919, &mut Outcome::default()).unwrap();
    }
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!(b.plus, 8);
    assert_eq!(spirit_slots(b.roll as u32).len(), SPIRIT_LINES);
    let extra = &pet_lines(&cat, &p, 0)[2..];
    assert!((1..=SPIRIT_LINES).contains(&extra.len()), "{extra:?}");
    assert_eq!(extra.iter().map(|l| l.base).sum::<u32>(), 24);
    for (i, l) in extra.iter().enumerate() {
        assert!(extra[..i].iter().all(|o| o.stat != l.stat), "{extra:?}");
    }
    assert_eq!(items::at(&p.bag, 1).unwrap().qty, 12);
    assert_eq!(
        quote_open(&cat, &p, &[0, 1]).text,
        refused(E::SpiritMaxed {
            pet: "Thú cưng Dơi nhỏ +8".into(),
            max: 8
        })
    );
    // Thú không có phẩm chất: món mang phẩm chất Quý (dữ liệu lạ) vẫn 3% mỗi lần như mọi thú.
    put(&mut p, 3, 423, 1, 0, false);
    p.bag.iter_mut().find(|b| b.slot == 3).unwrap().quality = 2;
    spirit_open(&cat, &mut p, &[3, 1], 5, &mut Outcome::default()).unwrap();
    let b = items::at(&p.bag, 3).unwrap();
    let extra = spirit_lines(&cat, 423, b.roll as u32);
    assert_eq!(extra.iter().map(|l| l.base).sum::<u32>(), 3);
}

#[test]
fn spirit_pool_follows_the_pet() {
    use crate::gear::Stat;
    let cat = Catalog::measured();
    let pool = &cat.smith.spirit.pool;
    let pierce = pool.iter().position(|s| s.stat == Stat::Pierce).unwrap();
    // Đánh xuyên giáp chỉ cho Slime và Dơi (Chồn có sẵn xuyên giáp).
    assert!(spirit_eligible(&cat, 423).contains(&pierce));
    assert!(spirit_eligible(&cat, 425).contains(&pierce));
    assert!(!spirit_eligible(&cat, 424).contains(&pierce));
    assert_eq!(spirit_eligible(&cat, 424).len(), pool.len() - 1);
    for r in 0..500 {
        assert_ne!(spirit_pick(&cat, 424, r), Some(pierce));
    }
}

#[test]
fn spirit_lines_follow_the_pet_through_equip_and_stats() {
    use crate::gear::Stat;
    let mut cat = Catalog::measured();
    // Chỉ còn % sinh lực trong bộ chỉ số: chỉ số nhân vật tăng theo.
    cat.smith.spirit.pool = vec![SpiritStat {
        stat: Stat::HpPct,
        weight: 1,
        pets: Vec::new(),
    }];
    let mut p = player(&cat);
    put(&mut p, 0, 425, 1, 0, false);
    put(&mut p, 1, 717, 3, 0, false);
    for r in 0..2 {
        spirit_open(&cat, &mut p, &[0, 1], r, &mut Outcome::default()).unwrap();
    }
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!(&pet_lines(&cat, &p, 0)[2..], [line(Stat::HpPct, 6)]);
    let worn = crate::model::Equipped::worn(6, &b);
    assert_eq!(
        crate::gear::lines(&cat, worn.item_id, worn.roll, worn.quality, worn.plus),
        pet_lines(&cat, &p, 0)
    );
    let before = crate::stats::of(&cat, &p);
    p.equipment.push(worn);
    let after = crate::stats::of(&cat, &p);
    assert_eq!(after.max_hp, before.max_hp * 106 / 100);
    assert_eq!(after.block, 1);
    assert_eq!(after.crit, before.crit + 2);
    // Thú mang phẩm chất Sử Thi đúng hệ nhân vật: vẫn 2 lần × 3%, không có thưởng "Đúng hệ" như trang bị.
    p.equipment.pop();
    let mut epic = crate::model::Equipped::worn(6, &b);
    epic.quality = 3;
    epic.element = p.character.element;
    assert!(crate::gear::element_match_percent(&cat, 3) > 0);
    p.equipment.push(epic);
    let epic = crate::stats::of(&cat, &p);
    assert_eq!(epic.max_hp, before.max_hp * 106 / 100);
    assert_eq!(epic.crit, before.crit + 2);
    // Món không phải thú: mã bốc là chỉ số trang bị, không có dòng Khai Linh.
    assert!(spirit_lines(&cat, 306, b.roll as u32).is_empty());
}

#[test]
fn spirit_wash_takes_the_pet_back_to_plus_zero() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 423, 1, 0, false);
    put(&mut p, 1, 717, 3, 0, false);
    put(&mut p, 2, 718, 3, 0, true); // Tẩy Linh Phù khoá
    assert_eq!(
        quote_wash(&cat, &p, &[], None).text,
        refused(wash_prompt(&cat))
    );
    assert_eq!(
        wash_prompt(&cat),
        E::WashPrompt {
            item: "Tẩy Linh Phù".into(),
            keep: "Định Linh Phù".into()
        }
    );
    assert_eq!(
        quote_wash(&cat, &p, &[0, 2], None).text,
        refused(E::NeverOpened {
            pet: "Thú cưng Slime".into()
        })
    );
    for r in [11, 22, 33] {
        spirit_open(&cat, &mut p, &[0, 1], r, &mut Outcome::default()).unwrap();
    }
    let base = crate::gear::lines(&cat, 423, 0, 0, 0);
    assert_eq!(
        quote_wash(&cat, &p, &[0], None).text,
        refused(E::WashNeedItem {
            pet: "Thú cưng Slime +3".into(),
            item: "Tẩy Linh Phù".into()
        })
    );
    put(&mut p, 1, 717, 1, 0, false);
    assert_eq!(
        quote_wash(&cat, &p, &[0, 1], None).text,
        refused(E::NotSuitable)
    );
    let q = quote_wash(&cat, &p, &[2, 0], None);
    assert!(q.ready, "{:?}", q.text);
    assert_eq!(
        q.text,
        [
            ql(L::WashHeader {
                pet: "Thú cưng Slime +3".into()
            }),
            ql(L::WashStep { level: 3 }),
            ql(L::ItemCount {
                item: "Tẩy Linh Phù".into(),
                have: 3,
                need: 1
            }),
            ql(L::Rate { rate: 100 }),
            ql(L::PetLockedNote {
                item: "Tẩy Linh Phù".into()
            })
        ]
    );
    let d = spirit_wash(&cat, &mut p, &[0, 2], None, &mut Outcome::default()).unwrap();
    assert_eq!(
        d.text,
        SmithDone::SpiritWash {
            pet: "Thú cưng Slime".into()
        }
    );
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!((b.roll, b.plus, b.locked), (0, 0, true));
    assert_eq!(pet_lines(&cat, &p, 0), base);
    assert_eq!(items::at(&p.bag, 2).unwrap().qty, 2);
}

#[test]
fn spirit_release_takes_the_pet_and_returns_pills_per_level() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 423, 1, 0, true);
    put(&mut p, 1, 717, 2, 0, false);
    put(&mut p, 2, 425, 1, 0, false); // Dơi nhỏ, chưa Khai Linh
    let prompt = refused(release_prompt(&cat));
    assert_eq!(
        release_prompt(&cat),
        E::ReleasePromptRefund {
            n: 1,
            item: "Khai Linh Đan".into()
        }
    );
    assert_eq!(quote_release(&cat, &p, &[]).text, prompt);
    assert_eq!(quote_release(&cat, &p, &[0, 2]).text, prompt);
    assert_eq!(quote_release(&cat, &p, &[1]).text, refused(E::NotSuitable));
    for r in [1, 2] {
        spirit_open(&cat, &mut p, &[0, 1], r, &mut Outcome::default()).unwrap();
    }
    assert!(items::at(&p.bag, 1).is_none());
    let q = quote_release(&cat, &p, &[0]);
    assert!(q.ready);
    assert_eq!(
        q.text,
        [
            ql(L::ReleaseHeader {
                pet: "Thú cưng Slime +2".into()
            }),
            ql(L::ReleaseGone),
            ql(L::ReleaseBack {
                qty: 2,
                item: "Khai Linh Đan".into()
            })
        ]
    );
    let d = spirit_release(&cat, &mut p, &[0], &mut Outcome::default()).unwrap();
    assert_eq!(
        d.text,
        SmithDone::SpiritRelease {
            pet: "Thú cưng Slime +2".into()
        }
    );
    assert!(p.bag.iter().all(|b| b.item_id != 423));
    let back: Vec<_> = p.bag.iter().filter(|b| b.item_id == 717).collect();
    assert_eq!((back.len(), back[0].qty, back[0].locked), (1, 2, true));
    assert_eq!(
        quote_release(&cat, &p, &[2]).text,
        [
            ql(L::ReleaseHeader {
                pet: "Thú cưng Dơi nhỏ".into()
            }),
            ql(L::ReleaseGone),
            ql(L::ReleaseNothing)
        ]
    );
    spirit_release(&cat, &mut p, &[2], &mut Outcome::default()).unwrap();
    assert!(p.bag.iter().all(|b| b.item_id != 425));
}

#[test]
fn old_spirit_step_by_quality_reads_the_common_value() {
    let old: SpiritRules = toml::from_str("step = [3, 4, 5, 6]").unwrap();
    assert_eq!(old.step, 3);
    let old: SpiritRules = serde_json::from_str(r#"{"step":[2,4,5,6]}"#).unwrap();
    assert_eq!(old.step, 2);
    let one: SpiritRules = serde_json::from_str(r#"{"step":4}"#).unwrap();
    assert_eq!(one.step, 4);
    assert_eq!(serde_json::to_value(&one).unwrap()["step"], 4);
}

#[test]
fn bad_spirit_rules_are_reported() {
    let mut cat = Catalog::measured();
    cat.smith.spirit.cost = 0;
    cat.smith.spirit.max_level = 9;
    cat.smith.spirit.step = 0;
    cat.smith.spirit.pool[0].weight = 0;
    cat.smith.spirit.pool[1].pets = vec![306];
    cat.smith.spirit.release_refund = 100;
    cat.smith.spirit.pill = 423;
    cat.smith.spirit.line_max = 2;
    let p = cat.problems();
    for want in [
        "smith: spirit.cost cần",
        "smith: spirit.max_level cần",
        "smith: spirit.step cần",
        "smith: spirit.pool cần",
        "smith: spirit.pool pets 306",
        "smith: spirit.release_refund cần",
        "smith: spirit.line_max cần",
        "smith: spirit.pill 423 không có hay là trang bị",
    ] {
        assert!(p.iter().any(|x| x.starts_with(want)), "{want}: {p:#?}");
    }
    let mut cat = Catalog::measured();
    for s in &mut cat.smith.spirit.pool {
        s.pets = vec![423];
    }
    let p = cat.problems();
    assert!(
        p.iter()
            .any(|x| x.starts_with("smith: spirit.pool không có chỉ số nào cho thú 424")),
        "{p:#?}"
    );
    // Thú chỉ ra được 1 chỉ số: 1 dòng × 4 lần không đủ +8.
    let mut cat = Catalog::measured();
    for s in cat.smith.spirit.pool.iter_mut().skip(1) {
        s.pets = vec![423];
    }
    let p = cat.problems();
    assert!(
        p.iter()
            .any(|x| x.starts_with("smith: spirit.line_max 4 × 1 dòng của thú 424")),
        "{p:#?}"
    );
}

/// Món `item` +`plus`, mã bốc 7, ở ô 0 và phù `charm` ở ô 1.
fn wash_bag(cat: &Catalog, item: u32, plus: u8, charm: u32, qty: u16, locked: bool) -> Player {
    let mut p = player(cat);
    put(&mut p, 0, item, 1, plus, false);
    p.bag[0].roll = 7;
    put(&mut p, 1, charm, qty, 0, locked);
    p
}

#[test]
fn gear_wash_rolls_new_lines_and_keeps_the_plus_lock_and_term() {
    let cat = Catalog::measured();
    for (item, plus, charm) in [(396, 16, 831), (393, 0, 831), (799, 12, 832)] {
        let mut p = wash_bag(&cat, item, plus, charm, 3, false);
        p.bag[0].term = Term::Until(9_999);
        let before = p.bag[0];
        let q = quote_gear_wash(&cat, &p, &[1, 0]);
        assert!(q.ready, "{item}: {:?}", q.text);
        assert_eq!((q.rate, q.fee, q.kim), (100, 0, 0));
        assert_eq!(
            q.text,
            [
                ql(L::GearWashHeader {
                    gear: plus_name(&cat, item, plus)
                }),
                ql(L::GearWashNow {
                    stats: StatList::new(&crate::gear::lines(&cat, item, 7, 0, plus))
                }),
                ql(L::GearWashStep { plus }),
                ql(L::ItemCount {
                    item: cat.item_name(charm),
                    have: 3,
                    need: 1
                }),
            ]
        );
        let shown = q.preview[0];
        assert_eq!(
            (shown.plus, shown.roll, shown.term, shown.locked),
            (plus, 0, Term::Until(9_999), false)
        );

        let mut out = Outcome::default();
        let d = gear_wash(&cat, &mut p, &[0, 1], 99, &mut out).unwrap();
        assert!(d.success && out.bag_changed);
        // Chỉ mã bốc đổi: cấp +, khoá, hạn dùng, độ bền, phẩm chất như cũ.
        assert_eq!(
            items::at(&p.bag, 0).unwrap(),
            BagItem { roll: 99, ..before }
        );
        assert_eq!(items::at(&p.bag, 1).unwrap().qty, 2);
        let new = crate::gear::lines(&cat, item, 99, 0, plus);
        assert_ne!(new, crate::gear::lines(&cat, item, 7, 0, plus));
        assert_eq!(
            d.text,
            SmithDone::GearWash {
                gear: plus_name(&cat, item, plus),
                stats: StatList::new(&new)
            }
        );
        assert_eq!(
            (d.log.kind, d.log.item, d.log.plus_before, d.log.plus_after),
            (ActionKind::GearWash, item, plus, plus)
        );
        assert_eq!(
            (d.log.materials[0].item, d.log.materials[0].qty),
            (charm, 1)
        );
    }
}

/// Bảng dòng đã sửa: cánh cũ hiện dòng cũ, Tẩy xong theo bảng mới (docs/rules/items.md#sửa-bảng-dòng).
#[test]
fn gear_wash_moves_a_wing_to_the_running_table() {
    use crate::gear;
    let mut cat = Catalog::measured();
    let now = gear::lines(&cat, 396, 7, 0, 9);
    let mut next = cat.gear.clone();
    next.wing.lines = 2;
    gear::carry(&cat.gear, &mut next);
    cat.gear = next;
    let mut p = wash_bag(&cat, 396, 9, 831, 1, false);
    let q = quote_gear_wash(&cat, &p, &[0, 1]);
    assert_eq!(
        q.text[1],
        ql(L::GearWashNow {
            stats: StatList::new(&now)
        })
    );
    gear_wash(&cat, &mut p, &[0, 1], 99, &mut Outcome::default()).unwrap();
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!(
        (gear::roll_seed(b.roll), gear::table_version(b.roll)),
        (99, 1)
    );
    assert_eq!(gear::lines(&cat, 396, b.roll, 0, 9).len(), 2);
}

/// Cấp + tính trên các dòng mới: cải trang mỗi cấp thêm 10% gốc.
#[test]
fn gear_wash_counts_the_plus_on_the_new_lines() {
    let cat = Catalog::measured();
    let pct = cat.gear.costume.plus_percent.unwrap();
    for roll in 1..200 {
        let mut p = wash_bag(&cat, 799, 12, 832, 1, false);
        gear_wash(&cat, &mut p, &[0, 1], roll, &mut Outcome::default()).unwrap();
        let b = p.bag[0];
        for l in crate::gear::lines(&cat, b.item_id, b.roll, b.quality, b.plus) {
            assert_eq!(l.plus, (l.base * pct * 12 + 50) / 100, "{l:?}");
        }
    }
}

#[test]
fn a_locked_charm_locks_the_washed_gear() {
    let cat = Catalog::measured();
    let mut p = wash_bag(&cat, 396, 3, 831, 1, true);
    let q = quote_gear_wash(&cat, &p, &[0, 1]);
    assert!(q.text.contains(&ql(L::GearLockedNote {
        item: "Tẩy Vũ Phù".into()
    })));
    assert!(q.preview[0].locked);
    gear_wash(&cat, &mut p, &[0, 1], 99, &mut Outcome::default()).unwrap();
    assert!(items::at(&p.bag, 0).unwrap().locked);
    assert!(items::at(&p.bag, 1).is_none());

    // Món đã khoá thì không nhắc nữa và vẫn khoá, kể cả khi phù không khoá.
    let mut p = wash_bag(&cat, 396, 3, 831, 1, false);
    p.bag[0].locked = true;
    assert_eq!(quote_gear_wash(&cat, &p, &[0, 1]).text.len(), 4);
    gear_wash(&cat, &mut p, &[0, 1], 99, &mut Outcome::default()).unwrap();
    assert!(p.bag[0].locked);
}

#[test]
fn gear_wash_refusals_change_nothing() {
    let mut cat = Catalog::measured();
    cat.smith.gear_wash.costume.cost = 3;
    let prompt = gear_wash_prompt(&cat);
    assert_eq!(
        prompt,
        E::GearWashPrompt {
            wing_cost: 1,
            wing_item: "Tẩy Vũ Phù".into(),
            costume_cost: 3,
            costume_item: "Tẩy Diện Phù".into(),
        }
    );
    let mut p = player(&cat);
    p.character.level = 151;
    put(&mut p, 0, 396, 1, 5, false); // Cánh Quỷ
    put(&mut p, 1, 799, 1, 2, false); // Thuyền Trưởng Hải Tặc
    put(&mut p, 2, 831, 2, 0, false);
    put(&mut p, 3, 832, 2, 0, false);
    put(&mut p, 4, 306, 1, 0, false); // Nhẫn Trơn
    put(&mut p, 5, 423, 1, 0, false); // Thú cưng Slime
    put(&mut p, 6, 801, 1, 0, false);
    p.bag[6].term = Term::Ended;
    put(&mut p, 7, 393, 1, 0, false);
    let cases: Vec<(&[u8], SmithError)> = vec![
        (&[], prompt.clone()),
        (&[2], prompt.clone()),
        (&[2, 3], prompt.clone()),
        (&[0, 7], prompt.clone()),
        (&[0, 0], prompt.clone()),
        (&[0, 1, 2], prompt),
        (
            &[0],
            E::GearWashNeedItem {
                gear: "Cánh Quỷ +5".into(),
                cost: 1,
                item: "Tẩy Vũ Phù".into(),
            },
        ),
        (
            &[0, 3],
            E::GearWashWrongItem {
                gear: "Cánh Quỷ +5".into(),
                item: "Tẩy Vũ Phù".into(),
            },
        ),
        (
            &[1, 3],
            E::NeedItems {
                need: 3,
                item: "Tẩy Diện Phù".into(),
                have: 2,
            },
        ),
        (&[4, 2], E::NotSuitable),
        (&[5, 2], E::NotSuitable),
        (&[6, 3], E::NotSuitable),
    ];
    let before = p.bag.clone();
    for (slots, want) in cases {
        let q = quote_gear_wash(&cat, &p, slots);
        assert!(!q.ready);
        assert_eq!(q.text, refused(want.clone()), "{slots:?}");
        let mut out = Outcome::default();
        assert_eq!(
            gear_wash(&cat, &mut p, slots, 9, &mut out).unwrap_err(),
            err(want),
            "{slots:?}"
        );
        assert!(!out.bag_changed && p.bag == before, "{slots:?}");
    }
    // Xa Pháp sư.
    p.character.map = 9_999;
    assert!(gear_wash(&cat, &mut p, &[0, 2], 9, &mut Outcome::default()).is_err());
    assert_eq!(p.bag, before);
}

/// Hai loại dùng chung một phù cũng chạy.
#[test]
fn one_charm_may_wash_both_kinds() {
    let mut cat = Catalog::measured();
    cat.smith.gear_wash.costume.item = 831;
    assert!(cat.problems().is_empty(), "{:#?}", cat.problems());
    for item in [396, 799] {
        let mut p = wash_bag(&cat, item, 1, 831, 1, false);
        gear_wash(&cat, &mut p, &[0, 1], 99, &mut Outcome::default()).unwrap();
        assert_eq!(p.bag[0].roll, 99);
    }
}

#[test]
fn bad_gear_wash_rules_are_reported_and_an_old_saved_table_gets_the_defaults() {
    let mut cat = Catalog::measured();
    cat.smith.gear_wash.wing = WashCost { item: 306, cost: 0 };
    cat.smith.gear_wash.costume = WashCost {
        item: 99_999,
        cost: 100,
    };
    let p = cat.problems();
    for want in [
        "smith: gear_wash.wing.cost cần 1–99",
        "smith: gear_wash.wing.item 306 không có hay là trang bị",
        "smith: gear_wash.costume.cost cần 1–99",
        "smith: gear_wash.costume.item 99999 không có hay là trang bị",
    ] {
        assert!(p.iter().any(|x| x == want), "{want}: {p:#?}");
    }
    // Cửa sổ chỉ nhận một chồng phù: cần nhiều hơn một chồng thì không ai tẩy được.
    cat.smith.gear_wash.wing = WashCost { item: 399, cost: 2 };
    let want = "smith: gear_wash.wing.cost 2 nhiều hơn một chồng của món 399 (1)";
    assert!(cat.problems().iter().any(|x| x == want));
    // Bảng admin lưu trước khi có tính năng này.
    let mut saved = serde_json::to_value(owner_smith()).unwrap();
    saved.as_object_mut().unwrap().remove("gear_wash").unwrap();
    let r: SmithRules = serde_json::from_value(saved).unwrap();
    assert_eq!(r, owner_smith());
}

/// `[smith]` chủ game chọn (admin production 12/12): như số mặc định trong code, trừ +3→+4 … +5→+6 tính R theo loại
/// món kiểu cấp cao (`typed`, không dùng R riêng đo được của nón, áo, vũ khí) và ghép nhẫn 70% (mặc định 50%).
fn owner_smith() -> SmithRules {
    let mut s = SmithRules {
        npc: 161,
        ring_rate: 70,
        ..SmithRules::default()
    };
    for step in &mut s.steps[3..6] {
        (step.typed, step.need_armor, step.need_weapon) = (true, 0, 0);
    }
    s
}

/// `[smith]` của `data/world.toml` là bảng chủ game chọn (chép từ admin production 12/12, trước đó sinh bằng
/// `tools/smith-to-toml.py` đúng bằng số mặc định trong code); file chỉ khai `npc` (như trước 04/12) vẫn ra đúng số mặc
/// định.
#[test]
fn the_world_smith_table_equals_the_code_defaults() {
    let world = Catalog::measured().smith;
    assert_eq!(world, owner_smith());
    assert_eq!(world.steps[..3], DEFAULT_STEPS[..3]);
    assert_eq!(world.steps[6..], DEFAULT_STEPS[6..]);
    let begin = crate::data::MEASURED
        .find("# ---- Pháp sư: sinh bằng")
        .expect("có dòng đánh dấu đầu");
    let end = crate::data::MEASURED
        .find("# ---- Pháp sư: hết ----")
        .expect("có dòng đánh dấu cuối");
    let old = format!(
        "{}[smith]\nnpc = 161\n{}",
        &crate::data::MEASURED[..begin],
        &crate::data::MEASURED[end..]
    );
    assert_eq!(
        Catalog::parse(&old).unwrap().smith,
        SmithRules {
            npc: 161,
            ..SmithRules::default()
        }
    );
}

fn unlocked(item: u32) -> ActionItem {
    ActionItem {
        locked: false,
        ..ActionItem::plain(item, 1)
    }
}

/// Cánh: trần cường hoá theo cấp nhân vật (`gear.wing.plus_cap`, chủ game đặt 07/12), không theo cấp món: cấp ≤ 100 +8,
/// ≤ 150 +12, cao hơn +16. Cánh đã quá trần giữ nguyên số +, chỉ không nâng tiếp; chuyển + sang cánh khác cũng bị cắt.
#[test]
fn wing_plus_cap_follows_character_level() {
    let cat = Catalog::measured();
    let wing = cat.item(396).unwrap();
    assert_eq!(wing.equip.as_ref().unwrap().level, 51);
    let caps = [50, 51, 100, 101, 150, 151, 200].map(|l| item_plus_cap(&cat, wing, l));
    assert_eq!(caps, [8, 8, 8, 12, 12, 16, 16]);
    // Món khác vẫn theo cấp món.
    let ring = cat.item(354).unwrap();
    assert_eq!(item_plus_cap(&cat, ring, 200), plus_cap(&cat.smith, 51));

    let req = UpgradeRequest {
        careful: false,
        item: 0,
        charm: None,
        stones: vec![(1, 2)],
    };
    let mut p = player(&cat);
    p.character.level = 60;
    put(&mut p, 1, stone(12), 3, 0, true);
    put(&mut p, 0, 396, 1, 8, false);
    p.bag[0].roll = 7;
    // Chưa tới dòng cao nhất: báo cấp nhân vật cần để nâng tiếp.
    let need = |cap, level| {
        err(E::PlusLevelCap {
            item: "Cánh Quỷ".into(),
            cap,
            level,
        })
    };
    assert_eq!(plan_upgrade(&cat, &p, &req).unwrap_err(), need(8, 101));
    assert!(crate::gear::upgrade_preview(&cat, &p, 0).is_none());
    // Cánh +14 (đập trước khi đổi luật) ở cấp 60: giữ +14, không nâng được.
    p.bag[0].plus = 14;
    assert_eq!(plan_upgrade(&cat, &p, &req).unwrap_err(), need(8, 101));
    p.character.level = 100;
    assert_eq!(plan_upgrade(&cat, &p, &req).unwrap_err(), need(8, 101));
    p.character.level = 101;
    p.bag[0].plus = 11;
    assert!(plan_upgrade(&cat, &p, &req).is_ok());
    assert!(crate::gear::upgrade_preview(&cat, &p, 0).is_some());
    p.bag[0].plus = 12;
    assert_eq!(plan_upgrade(&cat, &p, &req).unwrap_err(), need(12, 151));
    p.character.level = 151;
    assert!(plan_upgrade(&cat, &p, &req).is_ok());
    // Dòng cao nhất: hết đường nâng, báo trần như mọi món.
    p.bag[0].plus = 16;
    assert_eq!(
        plan_upgrade(&cat, &p, &req).unwrap_err(),
        err(E::PlusMaxed {
            item: "Cánh Quỷ".into(),
            cap: 16
        })
    );
    // Món không phải cánh không có cấp cần.
    assert_eq!(wing_next_level(&cat, ring, 60), None);
}

/// Mã cũ của thú `picks` (lần Khai Linh nối nhau, vị trí + 1 mỗi 4 bit).
fn legacy_roll(picks: &[u8]) -> u32 {
    picks
        .iter()
        .zip(0u32..)
        .fold(0, |r, (&v, i)| r | ((v as u32 + 1) << (i * 4)))
}

#[test]
fn spirit_roll_keeps_three_lines_and_reads_old_pets() {
    let cat = Catalog::measured();
    // Thú cũ: 5 lần, 4 chỉ số (0 hai lần, 3 hai lần): đọc nguyên như trước, cấp + là số lần.
    let old = legacy_roll(&[0, 1, 0, 2, 3, 3]);
    let l = |pick, count| SpiritLine { pick, count };
    assert_eq!(spirit_slots(old), [l(0, 2), l(1, 1), l(2, 1), l(3, 2)]);
    assert_eq!(spirit_level(old), 6);
    assert_eq!(spirit_lines(&cat, 423, old).len(), 4);
    // Mã cũ tối đa vị trí 14 + 1 ở 4 bit cao: không lẫn với dấu kiểu 3 dòng.
    assert_eq!(spirit_slots(legacy_roll(&[13; 8])), [l(13, 8)]);
    // Khai Linh thú cũ: còn 3 dòng nhiều lần nhất, lần của dòng bỏ đi cộng vào dòng nhiều nhất, rồi thêm 1 lần.
    let mut p = player(&cat);
    put(&mut p, 0, 423, 1, 6, false);
    p.bag[0].roll = old as u64;
    put(&mut p, 1, 717, 5, 0, false);
    spirit_open(&cat, &mut p, &[0, 1], 9, &mut Outcome::default()).unwrap();
    let b = items::at(&p.bag, 0).unwrap();
    let now = spirit_slots(b.roll as u32);
    assert_eq!(b.plus, 7);
    assert_eq!(spirit_level(b.roll as u32), 7);
    assert_eq!(now.iter().map(|x| x.pick).collect::<Vec<_>>(), [0, 1, 3]);
    let mut counts: Vec<u8> = now.iter().map(|x| x.count).collect();
    counts.sort_unstable();
    // Trước lần mới: 0 ×3 (2 + 1 của dòng 2 bỏ đi), 1 ×1, 3 ×2.
    assert!(
        [[1, 2, 4], [2, 2, 3], [1, 3, 3]].contains(&counts.as_slice().try_into().unwrap()),
        "{now:?}"
    );
    assert_eq!(spirit_slots(b.roll as u32).len(), SPIRIT_LINES);
}

/// Mã kiểu 3 dòng của các dòng `(vị trí trong pool, số lần)`.
fn three_roll(lines: &[(u8, u8)]) -> u32 {
    lines
        .iter()
        .zip(0u32..)
        .fold(0xF000_0000, |r, (&(pick, count), i)| {
            r | (pick as u32 + 1) << (i * 4) | (count as u32) << (12 + i * 4)
        })
}

#[test]
fn spirit_line_is_capped_and_hits_move_to_the_other_lines() {
    use crate::gear::Stat;
    let mut cat = Catalog::measured();
    let pool = cat.smith.spirit.pool.clone();
    let at = |stat| pool.iter().position(|p| p.stat == stat).unwrap() as u8;
    let (atk, hp, exp) = (at(Stat::AttackPct), at(Stat::HpPct), at(Stat::ExpPct));
    // Sức tấn công gần như luôn trúng: tới dòng đủ 4 lần (12%) thì các lần sau vào dòng khác.
    for p in &mut cat.smith.spirit.pool {
        p.weight = if p.stat == Stat::AttackPct {
            1_000_000
        } else {
            1
        };
    }
    let mut p = player(&cat);
    put(&mut p, 0, 423, 1, 0, false);
    put(&mut p, 1, 717, 8, 0, false);
    p.bag[0].roll = three_roll(&[(atk, 1)]) as u64;
    p.bag[0].plus = 1;
    for r in 0..7 {
        spirit_open(&cat, &mut p, &[0, 1], r * 31 + 5, &mut Outcome::default()).unwrap();
    }
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!(b.plus, 8);
    let now = spirit_slots(b.roll as u32);
    assert_eq!(now.len(), SPIRIT_LINES);
    assert_eq!(
        now[0],
        SpiritLine {
            pick: atk,
            count: 4
        }
    );
    assert!(now.iter().all(|l| l.count <= 4), "{now:?}");
    assert_eq!(spirit_level(b.roll as u32), 8);

    // Thú đập trước khi có trần (24% sức tấn công, hai dòng 0%): phần vượt sang dòng nhiều lần kế tiếp, cấp và tổng giữ nguyên.
    let cat = Catalog::measured();
    let old = three_roll(&[(atk, 8), (hp, 0), (exp, 0)]);
    let l = |pick, count| SpiritLine { pick, count };
    assert_eq!(
        spirit_rows(&cat, 424, old),
        [l(atk, 4), l(hp, 4), l(exp, 0)]
    );
    assert_eq!(spirit_level(old), 8);
    let shown = spirit_lines(&cat, 424, old);
    assert_eq!(
        shown.iter().map(|x| (x.stat, x.base)).collect::<Vec<_>>(),
        [(Stat::AttackPct, 12), (Stat::HpPct, 12)]
    );
    // Định Linh Phù chỉ giữ được dòng đã chia lại (tối đa 12%).
    assert_eq!(spirit_keepable(&cat, 424, old), [l(atk, 4), l(hp, 4)]);
    // Còn 1 dòng (thú cũ chỉ một chỉ số): bốc thêm dòng theo mã bốc, đọc lại vẫn ra một kết quả.
    let one = three_roll(&[(atk, 8)]);
    let rows = spirit_rows(&cat, 424, one);
    assert_eq!(rows, spirit_rows(&cat, 424, one));
    assert_eq!(rows.len(), SPIRIT_LINES);
    assert_eq!(rows.iter().map(|x| x.count).collect::<Vec<_>>(), [4, 4, 0]);
    // Không dòng nào vượt trần: giữ nguyên như mã bốc.
    let fine = three_roll(&[(atk, 4), (hp, 3), (exp, 1)]);
    assert_eq!(spirit_rows(&cat, 424, fine), spirit_slots(fine));
    // Trần 3 lần: 3 dòng × 3 ≥ 8, thú 8 lần chia 3/3/2.
    let mut three_cap = cat.clone();
    three_cap.smith.spirit.line_max = 3;
    assert!(three_cap.problems().is_empty());
    assert_eq!(
        spirit_rows(&three_cap, 424, old),
        [l(atk, 3), l(hp, 3), l(exp, 2)]
    );
}

#[test]
fn spirit_wash_with_keep_charm_keeps_the_chosen_line_and_its_level() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 423, 1, 0, false); // Slime
    put(&mut p, 1, 717, 10, 0, false);
    put(&mut p, 2, 718, 3, 0, false);
    put(&mut p, 3, 719, 2, 0, true); // Định Linh Phù khoá
    for r in [11, 22, 33, 44, 55] {
        spirit_open(&cat, &mut p, &[0, 1], r, &mut Outcome::default()).unwrap();
    }
    let roll = items::at(&p.bag, 0).unwrap().roll;
    let keepable = spirit_keepable(&cat, 423, roll as u32);
    assert!(!keepable.is_empty());
    // Định Linh Phù mà thiếu Tẩy Linh Phù: như trước.
    assert_eq!(
        quote_wash(&cat, &p, &[0, 3], None).text,
        refused(E::WashNeedItem {
            pet: "Thú cưng Slime +5".into(),
            item: "Tẩy Linh Phù".into()
        })
    );
    // Chưa chọn dòng: lời nhắc và các dòng chọn được (dòng 0% không có), không sẵn sàng.
    let q = quote_wash(&cat, &p, &[0, 2, 3], None);
    assert!(!q.ready);
    assert_eq!(
        q.text.last(),
        Some(&QuoteLine::Game(
            E::WashChooseLine {
                item: "Định Linh Phù".into()
            }
            .into()
        ))
    );
    assert_eq!(q.choices.len(), keepable.len());
    let pool = &cat.smith.spirit.pool;
    for (c, l) in q.choices.iter().zip(&keepable) {
        assert_eq!(
            c,
            &[ql(L::KeepChoice {
                stat: pool[l.pick as usize].stat.lower(),
                pct: 3 * l.count as u32,
                level: l.count
            })]
        );
    }
    assert_eq!(
        spirit_wash(&cat, &mut p, &[0, 2, 3], None, &mut Outcome::default()).unwrap_err(),
        err(E::WashChooseLine {
            item: "Định Linh Phù".into()
        })
    );
    // Chọn dòng nhiều lần nhất (5 lần trên 3 dòng: ít nhất 2 lần): tốn 1 Tẩy Linh Phù và số Định Linh Phù bằng số lần
    // của dòng.
    let k = (0..keepable.len())
        .max_by_key(|&i| (keepable[i].count, std::cmp::Reverse(i)))
        .unwrap() as u8;
    let kept = keepable[k as usize];
    assert!(kept.count >= 2);
    let need = kept.count as u16;
    let stat = pool[kept.pick as usize].stat;
    p.bag.iter_mut().find(|b| b.slot == 3).unwrap().qty = need - 1;
    let short = E::NeedItems {
        need,
        item: "Định Linh Phù".into(),
        have: need - 1,
    };
    let q = quote_wash(&cat, &p, &[0, 2, 3], Some(k));
    assert!(!q.ready);
    assert_eq!(q.text.last(), Some(&QuoteLine::Game(short.clone().into())));
    assert_eq!(
        spirit_wash(&cat, &mut p, &[0, 2, 3], Some(k), &mut Outcome::default()).unwrap_err(),
        err(short)
    );
    assert_eq!(items::at(&p.bag, 2).unwrap().qty, 3);
    assert_eq!(items::at(&p.bag, 3).unwrap().qty, need - 1);
    p.bag.iter_mut().find(|b| b.slot == 3).unwrap().qty = need + 1;
    // Đủ viên: thú về cấp của dòng đó, chỉ còn dòng đó.
    let q = quote_wash(&cat, &p, &[0, 2, 3], Some(k));
    assert!(q.ready, "{:?}", q.text);
    assert!(q.choices.is_empty());
    assert_eq!(
        q.text[1],
        ql(L::WashKeepStep {
            stat: stat.lower(),
            pct: 3 * kept.count as u32,
            level: kept.count
        })
    );
    assert_eq!(
        q.text[2],
        ql(L::ItemCount {
            item: "Tẩy Linh Phù".into(),
            have: 3,
            need: 1
        })
    );
    assert_eq!(
        q.text[3],
        ql(L::ItemCount {
            item: "Định Linh Phù".into(),
            have: need + 1,
            need
        })
    );
    assert_eq!((q.preview[0].plus, q.preview[0].locked), (kept.count, true));
    // Dòng trỏ ra ngoài bộ chỉ số (admin xoá dòng của pool) không có trong lựa chọn.
    let mut small = cat.clone();
    small.smith.spirit.pool.truncate(kept.pick as usize);
    assert_eq!(
        spirit_keepable(&small, 423, roll as u32),
        keepable
            .iter()
            .copied()
            .filter(|l| l.pick < kept.pick)
            .collect::<Vec<_>>()
    );
    // Vị trí ngoài danh sách: như chưa chọn.
    assert!(!quote_wash(&cat, &p, &[0, 2, 3], Some(9)).choices.is_empty());
    let d = spirit_wash(&cat, &mut p, &[0, 2, 3], Some(k), &mut Outcome::default()).unwrap();
    assert_eq!(
        d.text,
        SmithDone::SpiritWashKeep {
            pet: format!("Thú cưng Slime +{}", kept.count),
            pct: 3 * kept.count as u32,
            stat: stat.lower()
        }
    );
    assert_eq!(d.log.plus_after, kept.count);
    assert_eq!(d.log.materials.len(), 2);
    assert_eq!(d.log.materials[0].qty, 1);
    assert_eq!(d.log.materials[1].qty, need as u32);
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!((b.plus, b.locked), (kept.count, true));
    assert_eq!(spirit_slots(b.roll as u32), [kept]);
    assert_eq!(items::at(&p.bag, 2).unwrap().qty, 2);
    assert_eq!(items::at(&p.bag, 3).unwrap().qty, 1);
    // Khai Linh tiếp: dòng giữ lại còn nguyên ở đầu, bốc thêm cho đủ 3 dòng khác chỉ số.
    spirit_open(&cat, &mut p, &[0, 1], 7, &mut Outcome::default()).unwrap();
    let b = items::at(&p.bag, 0).unwrap();
    let now = spirit_slots(b.roll as u32);
    assert_eq!(now.len(), SPIRIT_LINES);
    assert_eq!(now[0].pick, kept.pick);
    assert_eq!(b.plus, kept.count + 1);
    let stats: Vec<_> = now.iter().map(|l| pool[l.pick as usize].stat).collect();
    assert!(stats[1] != stats[0] && stats[2] != stats[0] && stats[1] != stats[2]);
    // Không đặt Định Linh Phù: byte chọn dòng bị bỏ qua, Tẩy Linh về +0 như cũ.
    spirit_wash(&cat, &mut p, &[0, 2], Some(0), &mut Outcome::default()).unwrap();
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!((b.roll, b.plus), (0, 0));
    assert_eq!(
        items::at(&p.bag, 2).unwrap().qty,
        1,
        "Tẩy Linh thường tốn 1 viên"
    );
}

/// Cánh không đặt số riêng thì nâng, phí, tách đá như áo; đặt rồi thì theo số riêng, áo không đổi. Bản lưu không có
/// số riêng thì không ghi thêm trường.
#[test]
fn wings_follow_armor_until_given_their_own_numbers() {
    for plus in [0, 3, 6, 10] {
        assert_eq!(
            need_for(&D, EquipSlot::Wing, plus),
            need_for(&D, EquipSlot::Armor, plus)
        );
        assert_eq!(
            upgrade_fee(&D, EquipSlot::Wing, plus),
            upgrade_fee(&D, EquipSlot::Armor, plus)
        );
        assert_eq!(
            split_value(&D, EquipSlot::Wing, plus),
            split_value(&D, EquipSlot::Armor, plus)
        );
    }
    let mut s = SmithRules::default();
    s.steps[6].need_wing = 5_000;
    s.steps[6].fee_wing = 9_999;
    s.split.wing = vec![1, 2, 3];
    assert_eq!(need_for(&s, EquipSlot::Wing, 6), 5_000);
    assert_eq!(
        need_for(&s, EquipSlot::Armor, 6),
        need_for(&D, EquipSlot::Armor, 6)
    );
    assert_eq!(upgrade_fee(&s, EquipSlot::Wing, 6), 9_999);
    assert_eq!(upgrade_fee(&s, EquipSlot::Armor, 6), D.steps[6].fee_armor);
    assert_eq!(upgrade_fee(&s, EquipSlot::Wing, 5), D.steps[5].fee_armor);
    assert_eq!(split_value(&s, EquipSlot::Wing, 2), 2);
    // Quá bảng 3 số: +4 = 3 + ⌈R cánh +3→+4 / 2⌉ (R cánh +3 vẫn theo áo).
    assert_eq!(
        split_value(&s, EquipSlot::Wing, 4),
        3 + need_for(&s, EquipSlot::Armor, 3).div_ceil(2)
    );
    assert_eq!(split_value(&s, EquipSlot::Armor, 2), D.split.armor[1]);

    let json = serde_json::to_value(SmithRules::default()).unwrap();
    assert!(json["steps"][0].get("need_wing").is_none());
    assert!(json["steps"][0].get("fee_wing").is_none());
    assert!(json["split"].get("wing").is_none());
    let back: SmithRules = serde_json::from_value(serde_json::to_value(&s).unwrap()).unwrap();
    assert_eq!(back, s);

    // Cảnh báo tách đá: cánh như áo thì không báo riêng; bảng cánh tách nhiều hơn số đá đập thì báo dòng "cánh".
    assert!(split_warnings(&D, &D).iter().all(|w| !w.contains("cánh")));
    let mut rich = SmithRules::default();
    rich.split.wing = vec![1_000; 7];
    let w = split_warnings(&rich, &D);
    assert_eq!(w.len(), 1, "{w:#?}");
    assert!(w[0].contains("tách cánh +1"), "{}", w[0]);

    let mut bad = SmithRules::default();
    bad.split.wing = vec![5, 1];
    let mut out = Vec::new();
    config::rule_problems(&bad, &mut out);
    assert!(out.iter().any(|p| p.contains("split.wing")), "{out:?}");
}

fn charm_pick(cat: &Catalog, p: &mut Player, picks: &[(u8, u16)], dice: u32) -> Done {
    charm_merge(cat, p, picks, dice, 1, &mut Outcome::default()).unwrap()
}

#[test]
fn charms_merge_two_to_five_of_one_kind() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    let low = "Bùa bảo vệ sơ cấp".to_string();
    let text = |p: &Player, picks: &[(u8, u16)]| quote_charm(&cat, p, picks).text;
    put(&mut p, 0, 35, 9, 0, false);
    put(&mut p, 1, 36, 4, 0, false);
    put(&mut p, 2, 616, 4, 0, false);
    put(&mut p, 3, 816, 4, 0, false);
    put(&mut p, 4, 411, 4, 0, false);
    assert_eq!(text(&p, &[]), refused(E::CharmPrompt { min: 2, max: 5 }));
    assert_eq!(
        text(&p, &[(0, 1)]),
        refused(E::CharmNeedMore {
            item: low.clone(),
            rates: CharmRates::new(2, &[40, 60, 80, 100])
        })
    );
    assert_eq!(text(&p, &[(0, 6)]), refused(E::CharmTooMany { max: 5 }));
    assert_eq!(text(&p, &[(0, 2), (1, 2)]), refused(E::CharmSameKind));
    assert_eq!(text(&p, &[(0, 2), (2, 2)]), refused(E::CharmSameKind));
    assert_eq!(text(&p, &[(4, 2)]), refused(E::NotSuitable));
    assert_eq!(text(&p, &[(0, 0)]), refused(E::BadQty));
    assert_eq!(text(&p, &[(1, 5)]), refused(E::NotEnoughQty));
    // Cùng một ô gửi nhiều lần không lấy quá số đang có.
    assert_eq!(text(&p, &[(1, 3), (1, u16::MAX)]), refused(E::NotEnoughQty));
    assert_eq!(
        text(&p, &[(3, 2)]),
        refused(E::CharmTop {
            item: "Bùa bảo vệ thần cấp".into()
        })
    );
    for (n, rate) in [(2, 40), (3, 60), (4, 80), (5, 100)] {
        let q = quote_charm(&cat, &p, &[(0, n)]);
        assert!(q.ready);
        assert_eq!((q.rate, q.fee), (rate, 0));
    }
    assert_eq!(
        text(&p, &[(0, 2), (0, 1)]),
        [
            ql(L::CharmResult {
                item: "Bùa bảo vệ trung cấp".into()
            }),
            ql(L::Rate { rate: 60 }),
            ql(L::CharmFail { lost: 2, kept: 1 }),
        ]
    );

    let d = charm_pick(&cat, &mut p, &[(0, 3)], 60);
    assert_eq!(
        (d.success, d.text),
        (false, SmithDone::CharmFail { lost: 2, item: low })
    );
    assert_eq!((items::count(&p.bag, 35), items::count(&p.bag, 36)), (7, 4));
    assert_eq!(
        (d.log.kind, d.log.result, d.log.rate, d.log.roll),
        (
            ActionKind::CharmMerge,
            ActionResult::Failed,
            Some(60),
            Some(60)
        )
    );
    assert_eq!(d.log.materials.iter().map(|m| m.qty).sum::<u32>(), 2);
    assert!(d.log.received.is_empty());

    let d = charm_pick(&cat, &mut p, &[(0, 5)], 99);
    assert!(d.success);
    assert_eq!((items::count(&p.bag, 35), items::count(&p.bag, 36)), (2, 5));
    assert!(p.bag.iter().all(|b| !b.locked));
}

/// Có bùa khoá thì bùa ra khoá; thất bại mất bùa khoá trước; mỗi bậc theo đúng thứ tự tới bùa mới của đồ 151.
#[test]
fn charm_merge_locks_and_climbs_to_the_top() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 38, 2, 0, false);
    put(&mut p, 1, 38, 1, 0, true);
    charm_pick(&cat, &mut p, &[(0, 1), (1, 1)], 99);
    assert!(items::at(&p.bag, 1).is_none());
    assert_eq!(items::at(&p.bag, 0).unwrap().qty, 2);
    put(&mut p, 1, 38, 1, 0, true);
    let q = quote_charm(&cat, &p, &[(0, 1), (1, 1)]);
    assert_eq!(
        q.text[0],
        ql(L::CharmResultLocked {
            item: "Bùa bảo vệ thần cấp".into()
        })
    );
    charm_pick(&cat, &mut p, &[(0, 1), (1, 1)], 0);
    let top = p.bag.iter().find(|b| b.item_id == 816).unwrap();
    assert_eq!((top.qty, top.locked), (1, true));

    for chain in [&[35, 36, 37, 38, 816][..], &[616, 617, 618, 830]] {
        for w in chain.windows(2) {
            let mut p = player(&cat);
            put(&mut p, 0, w[0], 5, 0, false);
            charm_pick(&cat, &mut p, &[(0, 5)], 99);
            assert_eq!(p.bag.len(), 1);
            assert_eq!((p.bag[0].item_id, p.bag[0].qty), (w[1], 1));
        }
    }
}

/// Admin đổi tỉ lệ, phí, số bùa trả lại và tắt từng bậc.
#[test]
fn charm_merge_follows_the_admin_numbers() {
    let mut cat = Catalog::measured();
    cat.smith.charm_steps[0] = CharmStep {
        rates: vec![10, 20, 30],
        fee: 5_000,
        keep: 3,
        ..cat.smith.charm_steps[0].clone()
    };
    cat.smith.charm_steps[1].open = false;
    let mut p = player(&cat);
    put(&mut p, 0, 35, 10, 0, false);
    put(&mut p, 1, 36, 4, 0, false);
    let xu = p.character.xu;
    // Trả lại 3 mà chỉ đặt 2: vẫn mất 1 bùa. Phí mất cả khi thất bại.
    let d = charm_pick(&cat, &mut p, &[(0, 2)], 10);
    assert!(!d.success);
    assert_eq!(items::count(&p.bag, 35), 9);
    assert_eq!(p.character.xu, xu - 5_000);
    assert_eq!(d.log.spent.xu, 5_000);
    charm_pick(&cat, &mut p, &[(0, 4)], 29);
    assert_eq!(items::count(&p.bag, 35), 5);
    assert_eq!(
        quote_charm(&cat, &p, &[(1, 2)]).text,
        refused(E::CharmClosed {
            item: "Bùa bảo vệ trung cấp".into()
        })
    );
    p.character.xu = 4_999;
    let q = quote_charm(&cat, &p, &[(0, 2)]);
    assert!(!q.ready);
    assert_eq!(
        q.text.last(),
        Some(&QuoteLine::Game(err(E::NoCurrency {
            currency: Currency::Xu
        })))
    );
    assert_eq!(
        charm_merge(&cat, &mut p, &[(0, 2)], 0, 1, &mut Outcome::default()),
        Err(err(E::NoCurrency {
            currency: Currency::Xu
        }))
    );
}

/// Mỗi bậc một số bùa nhiều nhất: theo số tỉ lệ admin đặt, dừng ở tỉ lệ 100% đầu tiên.
#[test]
fn charm_merge_takes_as_many_charms_as_the_tier_has_rates() {
    let mut cat = Catalog::measured();
    cat.smith.charm_steps[0].rates = vec![20, 40, 60, 80, 100];
    cat.smith.charm_steps[1].rates = vec![5; 19];
    cat.smith.charm_steps[2].rates = vec![100, 100, 100];
    cat.smith.charm_steps[3].rates = vec![30];
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert_eq!(out, Vec::<String>::new());
    let limits = charm_limits(&cat);
    assert_eq!(limits[..4], [(35, 6), (36, 20), (37, 2), (38, 2)]);
    assert_eq!(limits[4..], [(616, 5), (617, 5), (618, 5)]);

    let mut p = player(&cat);
    put(&mut p, 0, 35, 9, 0, false);
    put(&mut p, 1, 35, 9, 0, true);
    put(&mut p, 2, 36, 30, 0, false);
    put(&mut p, 3, 37, 9, 0, false);
    let rate = |p: &Player, picks: &[(u8, u16)]| {
        let q = quote_charm(&cat, p, picks);
        (q.ready, q.rate)
    };
    assert_eq!(rate(&p, &[(0, 5)]), (true, 80));
    assert_eq!(rate(&p, &[(0, 2), (1, 4)]), (true, 100));
    assert_eq!(rate(&p, &[(2, 20)]), (true, 5));
    let text = |p: &Player, picks: &[(u8, u16)]| quote_charm(&cat, p, picks).text;
    assert_eq!(text(&p, &[]), refused(E::CharmPrompt { min: 2, max: 20 }));
    for (slot, max) in [(0, 6), (2, 20), (3, 2)] {
        let max_qty = max as u16 + 1;
        assert_eq!(
            text(&p, &[(slot, max_qty)]),
            refused(E::CharmTooMany { max })
        );
    }
    let d = charm_pick(&cat, &mut p, &[(0, 2), (1, 4)], 99);
    assert!(d.success);
    assert_eq!(items::count(&p.bag, 35), 12);
    // Thua với 5 bùa: mất 4, trả lại 1.
    let d = charm_pick(&cat, &mut p, &[(0, 5)], 80);
    assert!(!d.success);
    assert_eq!(items::count(&p.bag, 35), 8);
}

/// `lock_rate`: luôn khoá, không khoá hay theo tỉ lệ, thay cho cờ khoá của bùa đặt vào.
#[test]
fn charm_merge_locks_by_the_admin_rate() {
    let mut cat = Catalog::measured();
    let item = || "Bùa bảo vệ trung cấp".to_string();
    let out_locked = |cat: &Catalog, input_locked: bool, seed: u32| {
        let mut p = player(cat);
        put(&mut p, 0, 35, 2, 0, input_locked);
        let d = charm_merge(cat, &mut p, &[(0, 2)], 0, seed, &mut Outcome::default()).unwrap();
        assert!(d.success);
        assert_eq!(d.log.received[0].locked, p.bag[0].locked);
        p.bag[0].locked
    };
    let quote = |cat: &Catalog, input_locked: bool| {
        let mut p = player(cat);
        put(&mut p, 0, 35, 2, 0, input_locked);
        let q = quote_charm(cat, &p, &[(0, 2)]);
        (q.text[0].clone(), q.preview[0].locked)
    };
    for input in [false, true] {
        cat.smith.charm_steps[0].lock_rate = Some(10_000);
        assert!(out_locked(&cat, input, 1));
        assert_eq!(
            quote(&cat, input),
            (ql(L::CharmResultLocked { item: item() }), true)
        );
        cat.smith.charm_steps[0].lock_rate = Some(0);
        assert!(!out_locked(&cat, input, 1));
        assert_eq!(
            quote(&cat, input),
            (ql(L::CharmResult { item: item() }), false)
        );
        cat.smith.charm_steps[0].lock_rate = Some(3_000);
        assert_eq!(
            quote(&cat, input),
            (
                ql(L::CharmResultMaybeLocked {
                    item: item(),
                    lock: 3_000
                }),
                false
            )
        );
        let locked = (1..=2_000).filter(|&s| out_locked(&cat, input, s)).count();
        assert!((500..=700).contains(&locked), "{locked}");
        cat.smith.charm_steps[0].lock_rate = None;
        assert_eq!(out_locked(&cat, input, 1), input);
    }

    // Tỉ lệ lưng chừng, túi đầy: chỉ có chồng khoá để dồn thì vẫn từ chối, vì bùa có thể ra không khoá.
    cat.smith.charm_steps[0].lock_rate = Some(3_000);
    let mut p = player(&cat);
    put(&mut p, 0, 35, 9, 0, false);
    for slot in 1..items::capacity(&p.character) {
        put(&mut p, slot, 1, 99, 0, false);
    }
    put(&mut p, 1, 36, 1, 0, true);
    assert!(!quote_charm(&cat, &p, &[(0, 2)]).ready);
    put(&mut p, 2, 36, 1, 0, false);
    assert!(quote_charm(&cat, &p, &[(0, 2)]).ready);
}

/// Phí bằng Xu hay Kim: chỉ trừ ví đó, báo giá ghi đúng loại tiền, thiếu thì từ chối.
#[test]
fn charm_merge_fee_uses_the_admin_currency() {
    use Currency::{Kim, Xu};
    for (cur, spent) in [(Xu, (5, 0)), (Kim, (0, 5))] {
        let mut cat = Catalog::measured();
        cat.smith.charm_steps[0].fee = 5;
        cat.smith.charm_steps[0].fee_currency = cur as u8;
        let mut p = player(&cat);
        put(&mut p, 0, 35, 4, 0, false);
        let c = &mut p.character;
        (c.xu, c.kim) = (100, 100);
        let q = quote_charm(&cat, &p, &[(0, 2)]);
        assert!(q.ready);
        assert_eq!((q.fee, q.fee_currency, q.kim), (5, cur, 0));
        assert!(q.text.contains(&fee_line(5, cur)));
        let d = charm_pick(&cat, &mut p, &[(0, 2)], 0);
        let s = &d.log.spent;
        assert_eq!((s.xu, s.kim), spent);
        let c = &mut p.character;
        assert_eq!((100 - c.xu, 100 - c.kim), spent);
        (c.xu, c.kim) = match cur {
            Xu => (4, 100),
            Kim => (100, 4),
        };
        let before = p.clone();
        assert!(!quote_charm(&cat, &p, &[(0, 2)]).ready);
        let got = charm_merge(&cat, &mut p, &[(0, 2)], 0, 1, &mut Outcome::default());
        assert!(got.is_err());
        assert_eq!(p, before);
    }
    // Mã tiền 1 (loại tiền đã bỏ) là cấu hình sai.
    let mut cat = Catalog::measured();
    cat.smith.charm_steps[0].fee_currency = 1;
    assert!(cat
        .problems()
        .iter()
        .any(|e| e.contains("fee_currency phải là 0 (Xu) hay 2 (Kim)")));
}

/// Bản admin lưu trước khi có `lock_rate`, `fee_currency` vẫn đọc được, phí là Xu; hai số mặc định không ghi ra.
#[test]
fn charm_step_new_fields_are_optional() {
    let old = r#"{"from":35,"to":36,"open":false,"rates":[50,75,100],"fee":0,"keep":1}"#;
    let step: CharmStep = serde_json::from_str(old).unwrap();
    assert_eq!((step.lock_rate, step.fee_currency), (None, 0));
    let out = serde_json::to_value(&step).unwrap();
    assert!(out.get("lock_rate").is_none() && out.get("fee_currency").is_none());
}

/// Túi đầy, đá ra không có chỗ: từ chối trước khi bốc, thắng hay thua đều không mất gì.
#[test]
fn fuse_needs_room_before_the_dice() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, stone(1), 9, 0, false);
    let cap = items::capacity(&p.character);
    for slot in 1..cap {
        put(&mut p, slot, 1, 99, 0, false);
    }
    let r = FuseRequest {
        stones: vec![(0, 2)],
    };
    let q = quote_fuse(&cat, &p, &r);
    assert!(!q.ready);
    assert_eq!(q.text.last(), Some(&SmithError::BagNoRoom.into()));
    let before = p.clone();
    for roll in [0, 99] {
        let got = fuse(&cat, &mut p, &r, roll, &mut Outcome::default());
        assert_eq!(got, Err(SmithError::BagNoRoom.into()), "{roll}");
        assert_eq!(p, before);
    }
    // Có sẵn chồng đá ra cùng khoá, hoặc đặt hết chồng nên ô trống ra: luyện được.
    put(&mut p, 1, stone(2), 1, 0, false);
    assert!(quote_fuse(&cat, &p, &r).ready);
    put(&mut p, 1, stone(2), 1, 0, true);
    assert!(!quote_fuse(&cat, &p, &r).ready);
    put(&mut p, 0, stone(1), 2, 0, false);
    assert!(quote_fuse(&cat, &p, &r).ready);
    let d = fuse(&cat, &mut p, &r, 0, &mut Outcome::default()).unwrap();
    assert!(d.success);
    assert_eq!(items::at(&p.bag, 0).map(|b| b.item_id), Some(stone(2)));
}

/// Túi đầy, bùa ra không có chỗ: từ chối trước khi bốc, thắng hay thua đều không mất gì.
#[test]
fn charm_merge_needs_room_before_the_dice() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, 35, 9, 0, false);
    let cap = items::capacity(&p.character);
    for slot in 1..cap {
        put(&mut p, slot, 1, 99, 0, false);
    }
    let q = quote_charm(&cat, &p, &[(0, 2)]);
    assert!(!q.ready);
    assert_eq!(q.text.last(), Some(&SmithError::BagNoRoom.into()));
    let before = p.clone();
    for dice in [0, 99] {
        let got = charm_merge(&cat, &mut p, &[(0, 2)], dice, 1, &mut Outcome::default());
        assert_eq!(got, Err(SmithError::BagNoRoom.into()), "{dice}");
        assert_eq!(p, before);
    }
    // Đặt hết chồng thì ô đó trống ra: ghép được.
    put(&mut p, 0, 35, 2, 0, false);
    assert!(quote_charm(&cat, &p, &[(0, 2)]).ready);
    assert!(charm_pick(&cat, &mut p, &[(0, 2)], 0).success);
}

#[test]
fn bad_charm_steps_are_rejected() {
    let cat = Catalog::measured();
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert_eq!(out, Vec::<String>::new());
    let bad = |edit: &dyn Fn(&mut CharmStep)| {
        let mut cat = cat.clone();
        edit(&mut cat.smith.charm_steps[1]);
        let mut out = Vec::new();
        problems(&cat, &mut out);
        assert!(!out.is_empty());
    };
    bad(&|s| s.rates = vec![50, 40, 100]);
    bad(&|s| s.rates = vec![0, 40, 100]);
    bad(&|s| s.rates = vec![50, 75, 101]);
    bad(&|s| s.rates = vec![]);
    bad(&|s| s.rates = vec![5; 20]);
    bad(&|s| s.keep = 5);
    bad(&|s| (s.rates, s.keep) = (vec![50], 2));
    bad(&|s| s.fee = 1_000_000_001);
    bad(&|s| s.lock_rate = Some(10_001));
    bad(&|s| s.fee_currency = 3);
    bad(&|s| s.to = 35);
    bad(&|s| s.to = 36);
    bad(&|s| s.to = 618);
    bad(&|s| s.to = 411);
    bad(&|s| s.to = 60_000);
    bad(&|s| s.from = 35);
}

#[test]
fn choose_levels_takes_the_least_value_that_reaches_the_target() {
    // Chỉ số = cấp đá; giá trị Đá k = 4^(k−1).
    let have = |list: &[(usize, u32)]| {
        let mut h = vec![0u32; STONE_MAX as usize + 1];
        for &(k, n) in list {
            h[k] = n;
        }
        h
    };
    let want = |list: &[(usize, u32)]| have(list);
    // Bằng giá trị thì nhiều viên cấp thấp hơn: 6 Đá 1 chứ không 1 Đá 2 + 2 Đá 1.
    assert_eq!(
        choose_levels(&have(&[(1, 10), (2, 5)]), 6, 18),
        want(&[(1, 6)])
    );
    // Giới hạn số viên: 3 viên thì 1 Đá 2 + 2 Đá 1.
    assert_eq!(
        choose_levels(&have(&[(1, 10), (2, 5)]), 6, 3),
        want(&[(1, 2), (2, 1)])
    );
    // Không có viên nhỏ: dư ít nhất (2 Đá 2 = 8).
    assert_eq!(choose_levels(&have(&[(2, 5)]), 6, 18), want(&[(2, 2)]));
    // 18 Đá 1 không đủ 20: 1 Đá 3 + 4 Đá 1.
    assert_eq!(
        choose_levels(&have(&[(1, 30), (3, 1)]), 20, 18),
        want(&[(1, 4), (3, 1)])
    );
    // Không đủ: lấy hết từ cấp cao xuống, không quá số viên.
    assert_eq!(choose_levels(&have(&[(1, 3)]), 10, 18), want(&[(1, 3)]));
    assert_eq!(
        choose_levels(&have(&[(1, 30), (2, 30)]), 1_000, 18),
        want(&[(2, 18)])
    );
    // Nhiều cấp, giá trị lớn: tổng đúng bằng đích khi được.
    let h = have(&[
        (1, 18),
        (2, 18),
        (3, 18),
        (4, 18),
        (5, 18),
        (6, 18),
        (7, 18),
    ]);
    let counts = choose_levels(&h, 5_000, 18);
    let sum: u64 = (1..=STONE_MAX)
        .map(|k| counts[k as usize] as u64 * stone_value(k))
        .sum();
    assert_eq!(sum, 5_000);
    assert!(counts.iter().sum::<u32>() <= 18);
}

#[test]
fn auto_stones_reach_the_top_rate_with_locked_stones_first() {
    let cat = Catalog::measured();
    let sm = &cat.smith;
    let mut p = player(&cat);
    put(&mut p, 0, 306, 1, 0, false); // Nhẫn Trơn +0
    put(&mut p, 1, stone(1), 10, 0, false);
    put(&mut p, 2, stone(1), 10, 0, true);
    put(&mut p, 3, stone(5), 2, 0, false);
    let top = upgrade_rate(sm, EquipSlot::Ring, 0, u64::MAX, false);
    // Ít Đá 1 nhất cho tỉ lệ cao nhất.
    let n = (1..=18u64)
        .find(|&n| upgrade_rate(sm, EquipSlot::Ring, 0, n, false) >= top)
        .unwrap();
    let a = auto_stones(&cat, &p, 0, false).unwrap();
    assert!(a.best);
    assert_eq!(a.rate, top);
    // Đá khoá (ô 2) trước, đủ thì không đụng ô 1.
    assert_eq!(a.picks, vec![(2, n as u16)]);
    // Báo giá với đúng các viên đó ra cùng tỉ lệ.
    let req = UpgradeRequest {
        careful: false,
        item: 0,
        charm: None,
        stones: a.picks.clone(),
    };
    let q = quote_upgrade(&cat, &p, &req);
    assert!(q.ready);
    assert_eq!(q.rate, a.rate);
    // Cẩn thận: tỉ lệ cao nhất sau khi nhân, không cần nhiều đá hơn.
    let c = auto_stones(&cat, &p, 0, true).unwrap();
    assert!(c.best);
    assert_eq!(c.rate, upgrade_rate(sm, EquipSlot::Ring, 0, u64::MAX, true));
    assert!(c.picks.iter().map(|x| x.1 as u64).sum::<u64>() <= n);
}

#[test]
fn auto_stones_take_the_best_they_can_and_refuse_without_stones() {
    let cat = Catalog::measured();
    let sm = &cat.smith;
    let mut p = player(&cat);
    put(&mut p, 0, 306, 1, 3, false); // Nhẫn Trơn +3
    assert_eq!(auto_stones(&cat, &p, 0, false), Err(err(E::NoStonesInBag)));
    put(&mut p, 1, stone(1), 1, 0, false);
    let top = upgrade_rate(sm, EquipSlot::Ring, 3, u64::MAX, false);
    let a = auto_stones(&cat, &p, 0, false).unwrap();
    assert_eq!(a.picks, vec![(1, 1)]);
    assert_eq!(a.rate, upgrade_rate(sm, EquipSlot::Ring, 3, 1, false));
    assert!(a.rate < top && !a.best);
    // Ô không phải trang bị nâng được: như Nâng cấp.
    assert_eq!(auto_stones(&cat, &p, 1, false), Err(err(E::NotSuitable)));
    // Xa Pháp sư: như mọi việc Pháp sư.
    p.character.x += 2_000;
    assert!(auto_stones(&cat, &p, 0, false).is_err());
}

fn wear(p: &mut Player, slot: EquipSlot, item_id: u32, plus: u8) {
    let at = slot.index();
    p.equipment.retain(|e| e.slot != at);
    p.equipment.push(crate::model::Equipped {
        slot: at,
        item_id,
        durability: 60,
        locked: true,
        plus,
        roll: 7,
        ..Default::default()
    });
    p.equipment.sort_by_key(|e| e.slot);
}

fn worn(p: &Player, slot: EquipSlot) -> crate::model::Equipped {
    *p.equipment.iter().find(|e| e.slot == slot.index()).unwrap()
}

/// Món đang mặc nâng được không phải cởi ra (mọi ô trừ thú cưng), cùng giá, tỉ lệ như
/// món trong túi; nâng xong ô trang bị đổi, túi chỉ mất đá (docs/rules/smith.md#đồ-đang-mặc).
#[test]
fn worn_gear_upgrades_without_taking_it_off() {
    let cat = Catalog::measured();
    // Món cấp cao nhất của ô (đồ cấp thấp như Kiếm gỗ chỉ lên tới +4).
    let first = |slot: EquipSlot| {
        cat.items
            .iter()
            .filter(|i| {
                i.equip.as_ref().is_some_and(|e| e.slot == slot)
                    && crate::smith::upgradable(&cat, i.id, 7)
            })
            .max_by_key(|i| (equip_level(i), std::cmp::Reverse(i.id)))
            .unwrap_or_else(|| panic!("{slot:?}"))
            .id
    };
    let mut cases: Vec<(EquipSlot, u32)> = [
        EquipSlot::Weapon,
        EquipSlot::Armor,
        EquipSlot::Hat,
        EquipSlot::Shoes,
        EquipSlot::Ring,
        EquipSlot::Necklace,
    ]
    .into_iter()
    .map(|s| (s, first(s)))
    .collect();
    cases.extend([(EquipSlot::Wing, 396), (EquipSlot::Costume, 799)]);
    assert_eq!(cases.len(), WORN_TAKES.len());
    for (slot, item) in cases {
        assert!(WORN_TAKES.contains(&slot));
        let code = worn_code(slot);
        assert!(code >= items::BAG_MAX);
        let req = |item| UpgradeRequest {
            careful: true,
            item,
            charm: None,
            stones: vec![(1, 2)],
        };
        let mut p = player(&cat);
        p.character.level = 151;
        put(&mut p, 1, stone(5), 3, 0, true);
        wear(&mut p, slot, item, 3);
        let mut bag = p.clone();
        put(&mut bag, 0, item, 1, 3, false);
        bag.bag[0].roll = 7;
        let q = quote_upgrade(&cat, &p, &req(code));
        let in_bag = quote_upgrade(&cat, &bag, &req(0));
        assert!(q.ready, "{slot:?} {item}: {:?}", q.text);
        assert_eq!(
            (q.rate, q.fee, q.kim),
            (in_bag.rate, in_bag.fee, in_bag.kim)
        );
        let next = crate::gear::upgrade_preview(&cat, &p, code).expect("xem trước cấp sau");
        assert_eq!((next.slot, next.plus, next.item_id), (code, 4, item));
        let auto = auto_stones(&cat, &p, code, true).unwrap();
        assert_eq!(auto.picks, auto_stones(&cat, &bag, 0, true).unwrap().picks);

        let mut out = Outcome::default();
        let r = UpgradeRequest {
            careful: false,
            ..req(code)
        };
        let d = upgrade(&cat, &mut p, &r, 0, &mut out).unwrap();
        assert!(d.success);
        assert_eq!((d.items[0].slot, d.items[0].plus), (code, 4));
        let e = worn(&p, slot);
        assert_eq!((e.item_id, e.plus, e.locked, e.roll), (item, 4, true, 7));
        assert!(out.equipment_changed && out.character_changed && out.bag_changed);
        // Túi: chỉ còn 1 viên đá, không có món nào mới.
        assert_eq!(p.bag.len(), 1);
        assert_eq!(items::at(&p.bag, 1).unwrap().qty, 1);

        // Thất bại: về mốc ngay trên ô trang bị.
        put(&mut p, 1, stone(1), 3, 0, true);
        let fail = UpgradeRequest {
            stones: vec![(1, 1)],
            ..r
        };
        let rate = plan_upgrade(&cat, &p, &fail).unwrap().rate;
        let d = upgrade(&cat, &mut p, &fail, rate, &mut Outcome::default()).unwrap();
        assert!(!d.success);
        assert_eq!(worn(&p, slot).plus, fail_level(4));
    }
}

/// Thất bại trên món đang mặc tụt cấp ngay trên ô trang bị (+5 về +4), chỉ số tính lại theo cấp mới, máu đang có không
/// vượt máu tối đa mới.
#[test]
fn a_failed_worn_upgrade_drops_the_level_and_clamps_hp() {
    let cat = Catalog::measured();
    let armor = cat
        .items
        .iter()
        .filter(|i| {
            i.equip.as_ref().is_some_and(|e| e.slot == EquipSlot::Armor)
                && crate::smith::upgradable(&cat, i.id, 7)
        })
        .max_by_key(|i| (equip_level(i), std::cmp::Reverse(i.id)))
        .unwrap()
        .id;
    let mut p = player(&cat);
    p.character.level = 151;
    put(&mut p, 1, stone(1), 3, 0, true);
    wear(&mut p, EquipSlot::Armor, armor, 5);
    crate::stats::refill(&cat, &mut p);
    let before = crate::stats::of(&cat, &p).max_hp;
    let r = UpgradeRequest {
        careful: false,
        item: worn_code(EquipSlot::Armor),
        charm: None,
        stones: vec![(1, 1)],
    };
    let rate = plan_upgrade(&cat, &p, &r).unwrap().rate;
    let mut out = Outcome::default();
    let d = upgrade(&cat, &mut p, &r, rate, &mut out).unwrap();
    assert!(!d.success);
    assert_eq!(fail_level(5), 4);
    assert_eq!(worn(&p, EquipSlot::Armor).plus, 4);
    assert!(out.equipment_changed && out.character_changed);
    let after = crate::stats::of(&cat, &p).max_hp;
    assert!(after < before, "áo +4 ít máu hơn +5: {after} / {before}");
    assert_eq!(p.character.hp, after);
}

/// Thú cưng, nhẫn Luyện Ngục đang mặc không nâng; mã ô trống, cải trang hết hạn, Tách đá, Chuyển hoá, Tẩy vũ khí đang mặc từ
/// chối không mất gì.
#[test]
fn worn_pets_and_other_jobs_are_refused() {
    let cat = Catalog::measured();
    let weapon = cat
        .items
        .iter()
        .find(|i| {
            i.equip
                .as_ref()
                .is_some_and(|e| e.slot == EquipSlot::Weapon)
        })
        .unwrap()
        .id;
    let hell_ring = cat
        .items
        .iter()
        .find(|i| crate::luyen_nguc::ring_tier(&cat, i.id).is_some())
        .unwrap()
        .id;
    let mut p = player(&cat);
    put(&mut p, 1, stone(5), 3, 0, true);
    put(&mut p, 2, 831, 3, 0, false);
    wear(&mut p, EquipSlot::Weapon, weapon, 0);
    wear(&mut p, EquipSlot::Ring, hell_ring, 0);
    wear(&mut p, EquipSlot::Pet, 424, 1);
    let req = |item| UpgradeRequest {
        careful: false,
        item,
        charm: None,
        stones: vec![(1, 1)],
    };
    let no = refused(E::NotSuitable);
    for slot in [EquipSlot::Ring, EquipSlot::Pet] {
        assert_eq!(quote_upgrade(&cat, &p, &req(worn_code(slot))).text, no);
        assert!(crate::gear::upgrade_preview(&cat, &p, worn_code(slot)).is_none());
    }
    let weapon_code = worn_code(EquipSlot::Weapon);
    assert!(quote_upgrade(&cat, &p, &req(weapon_code)).ready);
    assert!(!quote_gear_wash(&cat, &p, &[weapon_code, 2]).ready);
    assert!(gear_wash(&cat, &mut p, &[weapon_code, 2], 0, &mut Outcome::default()).is_err());
    let empty = refused(CommonError::SlotEmpty);
    assert_eq!(
        quote_upgrade(&cat, &p, &req(worn_code(EquipSlot::Wing))).text,
        empty
    );
    assert_eq!(quote_upgrade(&cat, &p, &req(255)).text, empty);

    wear(&mut p, EquipSlot::Costume, 799, 0);
    let costume = worn_code(EquipSlot::Costume);
    p.equipment.iter_mut().for_each(|e| {
        if e.slot == EquipSlot::Costume.index() {
            e.term = Term::Ended;
        }
    });
    let before = p.clone();
    assert_eq!(quote_upgrade(&cat, &p, &req(costume)).text, no);
    assert!(upgrade(&cat, &mut p, &req(costume), 0, &mut Outcome::default()).is_err());
    wear(&mut p, EquipSlot::Wing, 396, 2);
    let wing = worn_code(EquipSlot::Wing);
    assert!(!quote_split(&cat, &p, wing).ready);
    assert!(split(&cat, &mut p, wing, &mut Outcome::default()).is_err());
    let t = TransmuteRequest {
        source: wing,
        target: wing,
        item: 1,
    };
    assert!(!quote_transmute(&cat, &p, &t).ready);
    p.equipment.retain(|e| e.slot != EquipSlot::Wing.index());
    assert_eq!(p, before);
}

/// Tẩy cánh, cải trang đang mặc: mã bốc mới ghi vào ô trang bị, túi chỉ mất phù.
#[test]
fn worn_wings_and_costumes_wash_without_taking_them_off() {
    let cat = Catalog::measured();
    for (slot, item, charm) in [(EquipSlot::Wing, 396, 831), (EquipSlot::Costume, 799, 832)] {
        let code = worn_code(slot);
        let mut p = player(&cat);
        put(&mut p, 1, charm, 3, 0, false);
        wear(&mut p, slot, item, 5);
        let q = quote_gear_wash(&cat, &p, &[code, 1]);
        assert!(q.ready, "{item}: {:?}", q.text);
        let mut out = Outcome::default();
        let d = gear_wash(&cat, &mut p, &[1, code], 99, &mut out).unwrap();
        let roll = crate::gear::stamp(&cat, item, 99);
        let e = worn(&p, slot);
        assert_eq!((e.roll, e.plus, e.locked), (roll, 5, true));
        assert!(d.items.iter().any(|b| b.slot == code && b.roll == roll));
        assert!(out.equipment_changed && out.character_changed && out.bag_changed);
        assert_eq!(items::at(&p.bag, 1).unwrap().qty, 2);
        assert_eq!(p.bag.len(), 1);
    }
}
