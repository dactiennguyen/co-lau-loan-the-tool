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
            xu_khoa: 1_000_000,
            luong: 1_000,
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
fn fees_and_luong_match_the_measured_numbers() {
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
    let luong: Vec<u64> = DEFAULT_STEPS[..7].iter().map(|s| s.luong).collect();
    assert_eq!(luong, [5, 5, 5, 5, 5, 10, 15]);
    for w in DEFAULT_STEPS.windows(2) {
        assert!(w[0].need < w[1].need && w[0].cap >= w[1].cap);
        assert!(
            w[0].fee_ring < w[1].fee_ring
                && w[0].fee_armor < w[1].fee_armor
                && w[0].fee_weapon < w[1].fee_weapon
        );
        assert!(w[0].luong <= w[1].luong);
    }
    assert!(DEFAULT_STEPS
        .iter()
        .all(|s| s.fee_armor < s.fee_ring && s.fee_ring < s.fee_weapon));
}

#[test]
fn caps_failures_and_tiers() {
    assert_eq!(
        [1, 20, 21, 50, 51, 100, 101, 200].map(|l| plus_cap(&D, l)),
        [4, 4, 8, 8, 12, 12, 16, 16]
    );
    // Đo O1: +7 thất bại về +4.
    let got: Vec<u8> = (0..16).map(fail_level).collect();
    assert_eq!(got, [0, 1, 2, 3, 4, 4, 4, 4, 8, 8, 8, 8, 12, 12, 14, 14]);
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
    let cat = Catalog::builtin();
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
            ql(L::FeeXuKhoa { fee: 10 }),
            ql(L::Luong { luong: 0 }),
            ql(L::Rate { rate: 16 })
        ]
    );
    assert_eq!((q.rate, q.fee, q.luong), (16, 10, 0));
    assert_eq!(q.preview[0].plus, 1);
    // Đo J3 X1: 16%.
    let mut out = Outcome::default();
    let d = upgrade(&cat, &mut p, &req(false, &[(1, 1)]), 16, &mut out).unwrap();
    assert!(!d.success);
    assert_eq!((d.items[0].plus, d.items[0].locked), (0, false));
    assert_eq!(items::at(&p.bag, 1).unwrap().qty, 2);
    assert_eq!(p.character.xu_khoa, 1_000_000 - 10);
    // Lịch sử: đúng tỉ lệ, số bốc, phí và đá đã dùng; dưới +4 thất bại không tụt.
    let want = Action {
        result: ActionResult::Failed,
        slot: Some(0),
        item_locked: false,
        rate: Some(16),
        roll: Some(16),
        spent: Spent {
            xu_khoa: 10,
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
    assert_eq!(p.character.luong, 1_000 - 5);
    assert_eq!(
        (d.log.rate, d.log.roll, d.log.spent.luong),
        (Some(100), Some(99), 5),
        "Cẩn thận: tỉ lệ thật đã dùng, Ken đã trả"
    );
    assert_eq!(d.log.materials, [ActionItem::plain(stone(5), 2)]);
    assert!(items::at(&p.bag, 2).is_none());
}

#[test]
fn a_charm_keeps_the_level_and_is_used_up_either_way() {
    let cat = Catalog::builtin();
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
fn upgrade_refusals() {
    let cat = Catalog::builtin();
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
    p.character.luong = 4;
    let q = quote_upgrade(&cat, &p, &req(&[(1, 1)]));
    assert!(!q.ready && q.text.len() == 4);
    assert_eq!(q.text.last(), Some(&E::NoLuong.into()));
    assert_eq!(
        upgrade(&cat, &mut p, &req(&[(1, 1)]), 0, &mut Outcome::default()).unwrap_err(),
        err(E::NoLuong)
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
fn fuse_locks_unless_xu_mode_with_unlocked_stones() {
    let cat = Catalog::builtin();
    let mut p = player(&cat);
    put(&mut p, 0, stone(1), 2, 0, false);
    put(&mut p, 1, stone(5), 4, 0, true);
    put(&mut p, 2, stone(2), 1, 0, false);
    put(&mut p, 3, stone(3), 1, 0, false);
    let req = |xu_mode, stones: &[(u8, u16)]| FuseRequest {
        xu_mode,
        stones: stones.to_vec(),
    };
    let q = quote_fuse(&cat, &p, &req(true, &[(0, 2)]));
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
        quote_fuse(&cat, &p, &req(false, &[(0, 1)])).text,
        refused(E::NeedFuseCount { min: 2, max: 24 })
    );
    // Đo J3 Y1: 31%.
    let q = quote_fuse(&cat, &p, &req(true, &[(2, 1), (3, 1)]));
    assert!(!q.ready);
    assert_eq!(q.text.last(), Some(&E::FuseRateTooLow { rate: 40 }.into()));
    assert_eq!(
        fuse(
            &cat,
            &mut p,
            &req(true, &[(2, 1), (3, 1)]),
            0,
            &mut Outcome::default()
        )
        .unwrap_err(),
        err(E::FuseRateTooLow { rate: 40 })
    );
    let q = quote_fuse(&cat, &p, &req(true, &[(1, 4)]));
    assert_eq!(
        q.text,
        [
            ql(L::FuseTargetLocked { level: 6 }),
            ql(L::FeeXuKhoa { fee: 410 }),
            ql(L::Rate { rate: 100 })
        ]
    );
    let mut out = Outcome::default();
    let d = fuse(&cat, &mut p, &req(true, &[(1, 4)]), 99, &mut out).unwrap();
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
    assert_eq!(p.character.xu_khoa, 1_000_000 - 410);
    // Đo J3 X4: phí 2 Xu. Thất bại (MN1): mất 1 viên, viên kia ở lại ô cũ.
    let d = fuse(&cat, &mut p, &req(true, &[(0, 2)]), 50, &mut out).unwrap();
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
    assert_eq!(p.character.xu, 1_000_000 - 2);
}

#[test]
fn a_failed_fuse_gives_back_one_stone_of_the_highest_level() {
    // Đo MN1: 2 Đá 6 + 2 Đá 5 khoá (62%) thất bại: mất 2 Đá 5 và 1 Đá 6, phí 1.639; 3 Đá 5 (75%): mất 2.
    let cat = Catalog::builtin();
    let mut p = player(&cat);
    put(&mut p, 4, stone(5), 50, 0, true);
    put(&mut p, 9, stone(6), 7, 0, true);
    let r = FuseRequest {
        xu_mode: false,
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
    assert_eq!(p.character.xu_khoa, 1_000_000 - 1_639);
    // Lịch sử: các viên mất thật (viên cấp cao nhất còn lại không tính), không nhận gì.
    assert_eq!(
        (d.log.kind, d.log.result, d.log.rate, d.log.roll),
        (ActionKind::Fuse, ActionResult::Failed, Some(62), Some(99))
    );
    assert_eq!(d.log.spent.xu_khoa, 1_639);
    assert_eq!(
        d.log.materials,
        [
            ActionItem::plain(stone(5), 2),
            ActionItem::plain(stone(6), 1)
        ]
    );
    assert!(d.log.received.is_empty());
    let r = FuseRequest {
        xu_mode: false,
        stones: vec![(4, 3)],
    };
    let d = fuse(&cat, &mut p, &r, 99, &mut Outcome::default()).unwrap();
    assert!(!d.success && d.items[0].qty == 46);
    assert_eq!(items::count(&p.bag, stone(5)), 46);
    // Một viên duy nhất ở ô cấp cao nhất: ô đó giữ nguyên.
    put(&mut p, 9, stone(6), 1, 0, true);
    let r = FuseRequest {
        xu_mode: false,
        stones: vec![(4, 3), (9, 1)],
    };
    fuse(&cat, &mut p, &r, 99, &mut Outcome::default()).unwrap();
    assert_eq!(items::at(&p.bag, 9).map(|b| b.qty), Some(1));
    assert_eq!(items::count(&p.bag, stone(5)), 43);
}

#[test]
fn split_and_transmute() {
    let cat = Catalog::builtin();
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
    let mut cat = Catalog::builtin();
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
        xu_mode: false,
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
    let mut cat = Catalog::builtin();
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
    let cat = Catalog::builtin();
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
    let cat = Catalog::builtin();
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
    let mut cat = Catalog::builtin();
    assert!(upgradable(&cat, 799) && upgradable(&cat, 396));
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
    assert!(!upgradable(&cat, 799) && upgradable(&cat, 396));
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
    let mut cat = Catalog::builtin();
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
        (q.ready, q.rate, q.fee, q.luong)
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

/// Cánh đập như Áo cùng cấp: cùng phí, Ken, tỉ lệ và Tách đá (trần theo cấp nhân vật, nhân vật 151 tới +16); mỗi
/// cấp thêm % vào một trong 3 dòng (docs/rules/smith.md, docs/rules/items.md#cánh).
#[test]
fn wings_upgrade_and_split_like_armor() {
    let cat = Catalog::builtin();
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
            (q.ready, q.rate, q.fee, q.luong)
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
    // Số đo game gốc: vũ khí vốn tách lãi đá (bù bằng phí, Ken và món mất), không cảnh báo.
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
        w[0].contains("tách vũ khí +1") && w[0].contains("phí 0 Xu khóa (mặc định 30)"),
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

/// docs/rules/smith.md#vũ-khí-17-20: chỉ vũ khí cấp 151 quá +16; R nhân đôi tiếp, tỉ lệ 8, 6, 5, 4%, trượt về +16, bùa thần cấp
/// giữ cấp.
#[test]
fn only_tier_151_weapons_go_past_16() {
    let cat = Catalog::builtin();
    let cap = |id: u32| item_plus_cap(&cat, cat.item(id).unwrap(), 200);
    for id in 738..=743 {
        assert_eq!(cap(id), 20, "món {id}");
    }
    let over: Vec<u32> = cat
        .items
        .iter()
        .filter(|d| {
            d.equip
                .as_ref()
                .is_some_and(|e| !(e.slot == EquipSlot::Weapon && e.level >= 151))
        })
        .filter(|d| item_plus_cap(&cat, d, 200) > GEAR_PLUS_MAX)
        .map(|d| d.id)
        .collect();
    assert!(over.is_empty(), "{over:?}");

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
    p.character.xu_khoa = 100_000_000;
    put(&mut p, 0, 740, 1, 16, true);
    put(&mut p, 1, stone(12), 50, 0, true);
    put(&mut p, 2, 38, 5, 0, false);
    put(&mut p, 3, 816, 5, 0, false);
    put(&mut p, 4, 829, 5, 0, false);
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
    assert_eq!((fell.success, fell.items[0].plus), (false, 16));
    assert_eq!(items::at(&p.bag, 3).unwrap().qty, 4);

    // Bùa thánh cấp giữ +17 ở lần nâng lên +18, không nhận cho lần lên +19.
    p.bag[0].plus = 17;
    let kept = upgrade(&cat, &mut p, &req(Some(4)), 99, &mut out).unwrap();
    assert_eq!((kept.success, kept.items[0].plus), (false, 17));
    assert_eq!(items::at(&p.bag, 4).unwrap().qty, 4);
    p.bag[0].plus = 18;
    assert_eq!(
        quote_upgrade(&cat, &p, &req(Some(4))).text,
        refused(E::CharmTooLow {
            item: "Bùa bảo vệ thánh cấp".into(),
            max: 18
        })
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
    let cat = Catalog::builtin();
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
    let mut cat = Catalog::builtin();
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
    let mut cat = Catalog::builtin();
    (cat.smith.fuse_min, cat.smith.fuse_max) = (3, 20);
    let p = player(&cat);
    let q = quote_fuse(
        &cat,
        &p,
        &FuseRequest {
            xu_mode: false,
            stones: Vec::new(),
        },
    );
    assert!(!q.ready);
    assert_eq!(q.text, refused(E::NeedFuseCount { min: 3, max: 20 }));
}

#[test]
fn reelement_mixes_locked_and_unlocked_linh_chau_locked_first() {
    let cat = Catalog::builtin();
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
    let mut cat = Catalog::builtin();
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
    let mut cat = Catalog::builtin();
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
    }
}

#[test]
fn pets_have_two_default_percent_lines_that_do_not_grow_with_plus() {
    use crate::gear::Stat;
    let cat = Catalog::builtin();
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
    let cat = Catalog::builtin();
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
    assert_eq!(spirit_level(b.roll), 1);
    // Lần đầu bốc đủ 3 chỉ số khác nhau: một dòng 3%, hai dòng 0% nằm trong mã bốc nhưng không hiện.
    assert_eq!(spirit_slots(b.roll).len(), SPIRIT_LINES);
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
    assert_eq!(spirit_slots(b.roll).len(), SPIRIT_LINES);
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
    let extra = spirit_lines(&cat, 423, b.roll);
    assert_eq!(extra.iter().map(|l| l.base).sum::<u32>(), 3);
}

#[test]
fn spirit_pool_follows_the_pet() {
    use crate::gear::Stat;
    let cat = Catalog::builtin();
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
    let mut cat = Catalog::builtin();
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
    assert!(spirit_lines(&cat, 306, b.roll).is_empty());
}

#[test]
fn spirit_wash_takes_the_pet_back_to_plus_zero() {
    let cat = Catalog::builtin();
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
    let cat = Catalog::builtin();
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
    let mut cat = Catalog::builtin();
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
    let mut cat = Catalog::builtin();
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
    let mut cat = Catalog::builtin();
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
    let world = Catalog::builtin().smith;
    assert_eq!(world, owner_smith());
    assert_eq!(world.steps[..3], DEFAULT_STEPS[..3]);
    assert_eq!(world.steps[6..], DEFAULT_STEPS[6..]);
    let begin = crate::data::BUILTIN
        .find("# ---- Pháp sư: sinh bằng")
        .expect("có dòng đánh dấu đầu");
    let end = crate::data::BUILTIN
        .find("# ---- Pháp sư: hết ----")
        .expect("có dòng đánh dấu cuối");
    let old = format!(
        "{}[smith]\nnpc = 161\n{}",
        &crate::data::BUILTIN[..begin],
        &crate::data::BUILTIN[end..]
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
    let cat = Catalog::builtin();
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
    let cat = Catalog::builtin();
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
    p.bag[0].roll = old;
    put(&mut p, 1, 717, 5, 0, false);
    spirit_open(&cat, &mut p, &[0, 1], 9, &mut Outcome::default()).unwrap();
    let b = items::at(&p.bag, 0).unwrap();
    let now = spirit_slots(b.roll);
    assert_eq!(b.plus, 7);
    assert_eq!(spirit_level(b.roll), 7);
    assert_eq!(now.iter().map(|x| x.pick).collect::<Vec<_>>(), [0, 1, 3]);
    let mut counts: Vec<u8> = now.iter().map(|x| x.count).collect();
    counts.sort_unstable();
    // Trước lần mới: 0 ×3 (2 + 1 của dòng 2 bỏ đi), 1 ×1, 3 ×2.
    assert!(
        [[1, 2, 4], [2, 2, 3], [1, 3, 3]].contains(&counts.as_slice().try_into().unwrap()),
        "{now:?}"
    );
    assert_eq!(spirit_slots(b.roll).len(), SPIRIT_LINES);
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
    let mut cat = Catalog::builtin();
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
    p.bag[0].roll = three_roll(&[(atk, 1)]);
    p.bag[0].plus = 1;
    for r in 0..7 {
        spirit_open(&cat, &mut p, &[0, 1], r * 31 + 5, &mut Outcome::default()).unwrap();
    }
    let b = items::at(&p.bag, 0).unwrap();
    assert_eq!(b.plus, 8);
    let now = spirit_slots(b.roll);
    assert_eq!(now.len(), SPIRIT_LINES);
    assert_eq!(
        now[0],
        SpiritLine {
            pick: atk,
            count: 4
        }
    );
    assert!(now.iter().all(|l| l.count <= 4), "{now:?}");
    assert_eq!(spirit_level(b.roll), 8);

    // Thú đập trước khi có trần (24% sức tấn công, hai dòng 0%): phần vượt sang dòng nhiều lần kế tiếp, cấp và tổng giữ nguyên.
    let cat = Catalog::builtin();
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
    let cat = Catalog::builtin();
    let mut p = player(&cat);
    put(&mut p, 0, 423, 1, 0, false); // Slime
    put(&mut p, 1, 717, 10, 0, false);
    put(&mut p, 2, 718, 3, 0, false);
    put(&mut p, 3, 719, 2, 0, true); // Định Linh Phù khoá
    for r in [11, 22, 33, 44, 55] {
        spirit_open(&cat, &mut p, &[0, 1], r, &mut Outcome::default()).unwrap();
    }
    let roll = items::at(&p.bag, 0).unwrap().roll;
    let keepable = spirit_keepable(&cat, 423, roll);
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
        spirit_keepable(&small, 423, roll),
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
    assert_eq!(spirit_slots(b.roll), [kept]);
    assert_eq!(items::at(&p.bag, 2).unwrap().qty, 2);
    assert_eq!(items::at(&p.bag, 3).unwrap().qty, 1);
    // Khai Linh tiếp: dòng giữ lại còn nguyên ở đầu, bốc thêm cho đủ 3 dòng khác chỉ số.
    spirit_open(&cat, &mut p, &[0, 1], 7, &mut Outcome::default()).unwrap();
    let b = items::at(&p.bag, 0).unwrap();
    let now = spirit_slots(b.roll);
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
