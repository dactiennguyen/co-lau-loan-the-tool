use super::*;
use crate::model::Character;
use crate::smith::{quote_transmute, transmute, TransmuteRequest};

use SmithError as E;

/// Giáp Đại Tướng (trang bị), Búa Đục Lỗ, Búa Đặc Biệt, Đá Tăng Sao, Kim Thạch, Huyết Thạch.
const GEAR: u32 = 179;
const HAMMER: u32 = 910;
const HAMMER_TOP: u32 = 911;
const STAR: u32 = 912;
const GOLD: u32 = 9;
const BLOOD: u32 = 10;
/// Bảo thạch Tấn Công (loại 5), Thân Pháp (loại 2).
const ATTACK: u32 = 904;
const AGILITY: u32 = 901;

fn player(cat: &Catalog) -> Player {
    let npc = cat.npc(161).unwrap();
    Player {
        character: Character {
            element: 1,
            level: 60,
            map: npc.map,
            x: npc.x,
            y: npc.y,
            xu: 10_000_000,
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

fn set_gems(p: &mut Player, slot: u8, gems: Gems) {
    p.bag.iter_mut().find(|b| b.slot == slot).unwrap().gems = gems;
}

fn at(p: &Player, slot: u8) -> BagItem {
    items::at(&p.bag, slot).unwrap()
}

/// Lấp mọi ô trống của túi bằng vật phẩm 1 (chồng khác ô nhau không được: mỗi ô một mã khác).
fn fill_bag(p: &mut Player) {
    for s in 0..items::capacity(&p.character) {
        if items::at(&p.bag, s).is_none() {
            put(p, s, 0, 1, 0, false);
        }
    }
}

fn req(job: Job) -> GemRequest {
    GemRequest {
        job,
        item: None,
        target: None,
        hole: None,
        level: 0,
        use_locked: false,
        picks: Vec::new(),
    }
}

fn on(job: Job, item: u8) -> GemRequest {
    GemRequest {
        item: Some(item),
        ..req(job)
    }
}

fn refusal(q: &Quote) -> Option<GameError> {
    match q.text.last() {
        Some(QuoteLine::Game(e)) if !q.ready => Some(e.clone()),
        _ => None,
    }
}

fn run(cat: &Catalog, p: &mut Player, r: &GemRequest, dice: u64) -> Result<Done, GameError> {
    gem(cat, p, r, dice, &mut Outcome::default())
}

#[test]
fn drilling_takes_hammers_by_hole_and_locks_the_item() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, GEAR, 1, 0, false);
    put(&mut p, 1, HAMMER, 20, 0, false);
    // Búa trong túi mà chưa đặt vào ô: chưa đục được (như game gốc), không tự lấy trong túi.
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &on(Job::Drill, 0))),
        Some(
            E::PlaceItems {
                need: 1,
                item: "Búa Đục Lỗ".into()
            }
            .into()
        )
    );
    let before = p.clone();
    assert!(run(&cat, &mut p, &on(Job::Drill, 0), 0).is_err());
    assert_eq!(p, before);
    let drill = |n: u16| GemRequest {
        picks: vec![(1, n)],
        ..on(Job::Drill, 0)
    };
    let q = quote_gem(&cat, &p, &drill(1));
    assert!(q.ready, "{:?}", q.text);
    assert_eq!((q.fee, q.kim, q.rate), (10_000, 0, 100));
    assert_eq!(q.preview[0].gems.holes, 1);
    assert!(q.preview[0].locked);
    assert!(q.text.contains(
        &SmithLine::GemGearLocks {
            item: "Giáp Đại Tướng".into()
        }
        .into()
    ));
    // Lỗ 1..5: 1, 2, 3, 4, 5 Búa Đục Lỗ đặt ở ô 1.
    let fees = [10_000, 30_000, 60_000, 120_000, 250_000];
    let mut xu = p.character.xu;
    for (i, fee) in fees.into_iter().enumerate() {
        let d = run(&cat, &mut p, &drill(i as u16 + 1), 0).unwrap();
        assert_eq!(
            d.text,
            SmithDone::Drilled {
                item: "Giáp Đại Tướng".into(),
                hole: i as u8 + 1
            }
        );
        xu -= fee;
        assert_eq!(p.character.xu, xu);
        assert_eq!(at(&p, 0).gems.holes, i as u8 + 1);
        assert!(at(&p, 0).locked);
        assert_eq!(d.log.kind, ActionKind::Drill);
    }
    assert_eq!(items::count(&p.bag, HAMMER), 20 - 15);
    // Lỗ 6 cần Búa Đặc Biệt: đặt búa thường là không hợp.
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &drill(1))),
        Some(E::NotSuitable.into())
    );
    put(&mut p, 2, HAMMER_TOP, 1, 0, true);
    let top = GemRequest {
        picks: vec![(2, 1)],
        ..on(Job::Drill, 0)
    };
    run(&cat, &mut p, &top, 0).unwrap();
    assert_eq!(at(&p, 0).gems.holes, 6);
    assert_eq!(p.character.xu, xu - 500_000);
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &on(Job::Drill, 0))),
        Some(
            E::HolesFull {
                item: "Giáp Đại Tướng".into(),
                max: 6
            }
            .into()
        )
    );
}

#[test]
fn drilling_uses_the_placed_hammers_only() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, GEAR, 1, 0, false);
    set_gems(
        &mut p,
        0,
        Gems {
            holes: 1,
            ..Gems::NONE
        },
    );
    put(&mut p, 1, HAMMER, 1, 0, false);
    put(&mut p, 2, HAMMER, 5, 0, true);
    put(&mut p, 3, STAR, 5, 0, false);
    // Lỗ 2 cần 2 búa; chỉ đặt 1.
    let r = |picks: Vec<(u8, u16)>| GemRequest {
        picks,
        ..on(Job::Drill, 0)
    };
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &r(vec![(1, 1)]))),
        Some(
            E::NeedItems {
                need: 2,
                item: "Búa Đục Lỗ".into(),
                have: 1
            }
            .into()
        )
    );
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &r(vec![(3, 2)]))),
        Some(E::NotSuitable.into())
    );
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &r(vec![(1, 2)]))),
        Some(E::NotEnoughQty.into())
    );
    run(&cat, &mut p, &r(vec![(1, 1), (2, 1)]), 0).unwrap();
    assert!(items::at(&p.bag, 1).is_none());
    assert_eq!(at(&p, 2).qty, 4);
    // Pet, cải trang và món không phải trang bị không đục được; không đặt món là "cần trang bị".
    put(&mut p, 4, 423, 1, 0, false);
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &on(Job::Drill, 4))),
        Some(E::NotSuitable.into())
    );
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &on(Job::Drill, 3))),
        Some(E::NotSuitable.into())
    );
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &req(Job::Drill))),
        Some(E::NeedGemGear.into())
    );
}

#[test]
fn ten_stars_take_35_star_stones() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, GEAR, 1, 3, false);
    put(&mut p, 1, STAR, 40, 0, false);
    let counts = [1, 1, 2, 2, 3, 3, 4, 5, 6, 8];
    let fees = [
        10_000, 20_000, 40_000, 60_000, 90_000, 130_000, 180_000, 250_000, 350_000, 500_000,
    ];
    let mut left = 40;
    // Đá trong túi mà chưa đặt vào ô: chưa nâng được.
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &on(Job::StarUp, 0))),
        Some(
            E::PlaceItems {
                need: 1,
                item: "Đá Tăng Sao".into()
            }
            .into()
        )
    );
    for i in 0..10 {
        let star = GemRequest {
            picks: vec![(1, counts[i] as u16)],
            ..on(Job::StarUp, 0)
        };
        let q = quote_gem(&cat, &p, &star);
        assert!(q.ready);
        assert_eq!(q.fee, fees[i]);
        let xu = p.character.xu;
        let d = run(&cat, &mut p, &star, 0).unwrap();
        left -= counts[i];
        assert_eq!(items::count(&p.bag, STAR), left);
        assert_eq!(p.character.xu, xu - fees[i]);
        assert_eq!(
            d.text,
            SmithDone::StarUp {
                item: "Giáp Đại Tướng +3".into(),
                stars: i as u8 + 1
            }
        );
        assert!(at(&p, 0).locked);
    }
    assert_eq!(left, 5);
    assert_eq!(cat.smith.gem().star_percent(10), 10);
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &on(Job::StarUp, 0))),
        Some(
            E::StarsFull {
                item: "Giáp Đại Tướng".into(),
                max: 10
            }
            .into()
        )
    );
}

#[test]
fn inlay_fills_the_first_free_hole_and_unsocket_costs_kim_by_level() {
    let mut cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, GEAR, 1, 0, false);
    put(&mut p, 1, ATTACK, 3, 3, false);
    let inlay = GemRequest {
        target: Some(1),
        ..on(Job::Inlay, 0)
    };
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &inlay)),
        Some(
            E::NoHoles {
                item: "Giáp Đại Tướng".into()
            }
            .into()
        )
    );
    set_gems(
        &mut p,
        0,
        Gems {
            holes: 2,
            ..Gems::NONE
        },
    );
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &on(Job::Inlay, 0))),
        Some(E::NeedGem.into())
    );
    let q = quote_gem(&cat, &p, &inlay);
    assert!(q.ready);
    assert_eq!(q.fee, 15_000);
    let xu = p.character.xu;
    let d = run(&cat, &mut p, &inlay, 0).unwrap();
    assert_eq!(
        d.text,
        SmithDone::Inlaid {
            item: "Giáp Đại Tướng".into(),
            gem: "Bảo Thạch Tấn Công".into(),
            level: 3
        }
    );
    assert_eq!(p.character.xu, xu - 15_000);
    assert_eq!(at(&p, 0).gems.at(0), Some((5, 3)));
    assert!(at(&p, 0).locked);
    assert_eq!(at(&p, 1).qty, 2);
    // Trùng loại: cho khảm (mặc định); tắt ở admin thì chặn.
    cat.smith.gem = Some(GemRules {
        allow_same_kind: false,
        ..GemRules::default()
    });
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &inlay)),
        Some(E::GemSameKind.into())
    );
    cat.smith.gem = None;
    run(&cat, &mut p, &inlay, 0).unwrap();
    assert_eq!(at(&p, 0).gems.at(1), Some((5, 3)));
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &inlay)),
        Some(E::HolesFilled.into())
    );
    // Tháo lỗ 1: 3 Kim (cấp 3), viên đá về túi, luôn khoá.
    let unsocket = GemRequest {
        hole: Some(0),
        ..on(Job::Unsocket, 0)
    };
    let q = quote_gem(&cat, &p, &unsocket);
    assert!(q.ready);
    assert_eq!((q.fee, q.kim), (0, 3));
    let kim = p.character.kim;
    let d = run(&cat, &mut p, &unsocket, 0).unwrap();
    assert_eq!(p.character.kim, kim - 3);
    assert_eq!(at(&p, 0).gems.at(0), None);
    assert_eq!(at(&p, 0).gems.at(1), Some((5, 3)));
    let back: Vec<_> = p
        .bag
        .iter()
        .filter(|b| b.item_id == ATTACK && b.locked)
        .map(|b| (b.qty, b.plus))
        .collect();
    assert_eq!(back, [(1, 3)]);
    assert_eq!(d.items[0].slot, 0);
    assert_eq!(d.log.kind, ActionKind::Unsocket);
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &unsocket)),
        Some(E::HoleEmpty.into())
    );
    // Lỗ trống vừa tháo: lần khảm sau vào lỗ 1.
    run(&cat, &mut p, &inlay, 0).unwrap();
    assert_eq!(at(&p, 0).gems.at(0), Some((5, 3)));
}

#[test]
fn unsocket_and_craft_refuse_a_full_bag_before_paying() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, GEAR, 1, 0, true);
    set_gems(
        &mut p,
        0,
        Gems {
            holes: 1,
            stars: 0,
            sockets: [Gems::socket(2, 4), 0, 0, 0, 0, 0],
        },
    );
    put(&mut p, 1, BLOOD, 5, 0, false);
    put(&mut p, 2, GOLD, 5, 0, false);
    fill_bag(&mut p);
    let unsocket = GemRequest {
        hole: Some(0),
        ..on(Job::Unsocket, 0)
    };
    let kim = p.character.kim;
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &unsocket)),
        Some(E::BagNoRoom.into())
    );
    assert_eq!(
        run(&cat, &mut p, &unsocket, 0).unwrap_err(),
        GameError::from(E::BagNoRoom)
    );
    assert_eq!(p.character.kim, kim);
    let craft = GemRequest {
        level: 1,
        ..req(Job::GemCraft)
    };
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &craft)),
        Some(E::BagNoRoom.into())
    );
    // Nguyên liệu dùng hết thì ô của nó trống ra: đủ chỗ.
    put(&mut p, 1, BLOOD, 1, 0, false);
    assert!(quote_gem(&cat, &p, &craft).ready);
}

#[test]
fn craft_levels_cost_powers_of_four_and_pick_the_kind_by_weight() {
    let cat = Catalog::measured();
    let fees = [5_000, 20_000, 60_000, 200_000, 600_000, 1_500_000];
    for level in 1..=6u8 {
        let need = 4u16.pow(level as u32 - 1);
        let mut p = player(&cat);
        put(&mut p, 0, BLOOD, need, 0, false);
        put(&mut p, 1, GOLD, need, 0, false);
        let r = GemRequest {
            level,
            ..req(Job::GemCraft)
        };
        let q = quote_gem(&cat, &p, &r);
        assert!(q.ready, "cấp {level}: {:?}", q.text);
        assert_eq!(q.fee, fees[level as usize - 1]);
        assert!(q.preview.is_empty());
        let xu = p.character.xu;
        // Trọng số đều: số 4 ra loại thứ 5 (Tấn Công).
        let d = run(&cat, &mut p, &r, 4).unwrap();
        assert_eq!(
            d.text,
            SmithDone::GemCrafted {
                gem: "Bảo Thạch Tấn Công".into(),
                level
            }
        );
        assert_eq!(p.character.xu, xu - fees[level as usize - 1]);
        assert_eq!(items::count(&p.bag, BLOOD), 0);
        assert_eq!(items::count(&p.bag, GOLD), 0);
        let got: Vec<_> = p
            .bag
            .iter()
            .map(|b| (b.item_id, b.plus, b.locked))
            .collect();
        assert_eq!(got, [(ATTACK, level, false)]);
        assert_eq!(d.log.kind, ActionKind::GemCraft);
    }
    for level in [0, 7] {
        let p = player(&cat);
        let r = GemRequest {
            level,
            ..req(Job::GemCraft)
        };
        assert_eq!(
            refusal(&quote_gem(&cat, &p, &r)),
            Some(E::GemCraftLevel { max: 6 }.into())
        );
    }
    // 10 số liền nhau ra đủ 10 loại.
    let kinds: Vec<_> = (0..10u64)
        .map(|d| pick_kind(cat.smith.gem(), d).id())
        .collect();
    assert_eq!(kinds, (1..=10).collect::<Vec<u8>>());
}

#[test]
fn craft_uses_locked_materials_only_when_asked_and_then_locks_the_gem() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, BLOOD, 4, 0, true);
    put(&mut p, 1, GOLD, 4, 0, false);
    let r = |use_locked| GemRequest {
        level: 2,
        use_locked,
        ..req(Job::GemCraft)
    };
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &r(false))),
        Some(
            E::NeedItems {
                need: 4,
                item: "Huyết Thạch".into(),
                have: 0
            }
            .into()
        )
    );
    let q = quote_gem(&cat, &p, &r(true));
    assert!(q.ready);
    assert!(q.text.contains(&SmithLine::GemLockedResult.into()));
    run(&cat, &mut p, &r(true), 0).unwrap();
    let got: Vec<_> = p
        .bag
        .iter()
        .map(|b| (b.item_id, b.plus, b.locked))
        .collect();
    assert_eq!(got, [(900, 2, true)]);
    // Có cả khoá lẫn không: được dùng khoá thì lấy khoá trước.
    let mut p = player(&cat);
    put(&mut p, 0, BLOOD, 1, 0, false);
    put(&mut p, 1, BLOOD, 1, 0, true);
    put(&mut p, 2, GOLD, 1, 0, false);
    let one = GemRequest {
        level: 1,
        use_locked: true,
        ..req(Job::GemCraft)
    };
    run(&cat, &mut p, &one, 0).unwrap();
    assert_eq!(at(&p, 0).item_id, BLOOD);
    assert!(!at(&p, 0).locked);
}

/// Viên nhận được gộp vào chồng có sẵn: kết quả báo số vừa nhận (app hiện ở ô kết quả), túi vẫn cộng đủ (tester 27/12).
#[test]
fn results_report_the_gems_received_not_the_whole_stack() {
    let cat = Catalog::measured();
    // Chế tạo cấp 1, số 4 ra Tấn Công cấp 1; túi có sẵn 3 viên như vậy.
    let mut p = player(&cat);
    put(&mut p, 0, BLOOD, 1, 0, false);
    put(&mut p, 1, GOLD, 1, 0, false);
    put(&mut p, 2, ATTACK, 3, 1, false);
    let craft = GemRequest {
        level: 1,
        ..req(Job::GemCraft)
    };
    let d = run(&cat, &mut p, &craft, 4).unwrap();
    let got: Vec<_> = d.items.iter().map(|b| (b.slot, b.item_id, b.qty)).collect();
    assert_eq!(got, [(2, ATTACK, 1)]);
    assert_eq!(at(&p, 2).qty, 4);
    // Gỡ viên Tấn Công cấp 3 (luôn khoá) về chồng 2 viên khoá cùng cấp: món trước, rồi 1 viên.
    let mut p = player(&cat);
    put(&mut p, 0, GEAR, 1, 0, false);
    set_gems(
        &mut p,
        0,
        Gems {
            holes: 1,
            ..Gems::NONE
        },
    );
    put(&mut p, 1, ATTACK, 1, 3, false);
    run(
        &cat,
        &mut p,
        &GemRequest {
            target: Some(1),
            ..on(Job::Inlay, 0)
        },
        0,
    )
    .unwrap();
    put(&mut p, 1, ATTACK, 2, 3, true);
    let d = run(
        &cat,
        &mut p,
        &GemRequest {
            hole: Some(0),
            ..on(Job::Unsocket, 0)
        },
        0,
    )
    .unwrap();
    let got: Vec<_> = d.items.iter().map(|b| (b.slot, b.item_id, b.qty)).collect();
    assert_eq!(got, [(0, GEAR, 1), (1, ATTACK, 1)]);
    assert_eq!(at(&p, 1).qty, 3);
    // Dung hợp 2 trong chồng 5 viên cấp 2, thất bại: còn 3 + 1 viên trả lại = 4, báo 1.
    let mut p = player(&cat);
    put(&mut p, 0, AGILITY, 5, 2, false);
    let fuse = GemRequest {
        picks: vec![(0, 2)],
        ..req(Job::GemFuse)
    };
    let d = run(&cat, &mut p, &fuse, 99).unwrap();
    assert!(!d.success);
    let got: Vec<_> = d.items.iter().map(|b| (b.slot, b.item_id, b.qty)).collect();
    assert_eq!(got, [(0, AGILITY, 1)]);
    assert_eq!(at(&p, 0).qty, 4);
}

#[test]
fn fuse_rates_are_50_75_100_and_a_failure_keeps_one_gem() {
    let cat = Catalog::measured();
    let fuse = |picks: Vec<(u8, u16)>| GemRequest {
        picks,
        ..req(Job::GemFuse)
    };
    for (n, rate) in [(2u16, 50u32), (3, 75), (4, 100)] {
        let mut p = player(&cat);
        put(&mut p, 0, AGILITY, n, 2, false);
        let q = quote_gem(&cat, &p, &fuse(vec![(0, n)]));
        assert!(q.ready);
        assert_eq!((q.rate, q.fee, q.kim), (rate, 0, 0));
        // Số bốc < tỉ lệ là thành công.
        let d = run(&cat, &mut p, &fuse(vec![(0, n)]), rate as u64 - 1).unwrap();
        assert!(d.success);
        let got: Vec<_> = p
            .bag
            .iter()
            .map(|b| (b.item_id, b.qty, b.plus, b.locked))
            .collect();
        assert_eq!(got, [(AGILITY, 1, 3, false)]);
        if rate < 100 {
            let mut p = player(&cat);
            put(&mut p, 0, AGILITY, n, 2, false);
            let d = run(&cat, &mut p, &fuse(vec![(0, n)]), rate as u64).unwrap();
            assert!(!d.success);
            assert_eq!(
                d.text,
                SmithDone::GemFuseFail {
                    lost: n as u32 - 1,
                    gem: "Bảo Thạch Thân Pháp".into(),
                    level: 2
                }
            );
            let got: Vec<_> = p.bag.iter().map(|b| (b.item_id, b.qty, b.plus)).collect();
            assert_eq!(got, [(AGILITY, 1, 2)]);
            assert_eq!(d.log.kind, ActionKind::GemFuse);
        }
    }
    let mut p = player(&cat);
    put(&mut p, 0, AGILITY, 5, 2, false);
    put(&mut p, 1, AGILITY, 1, 3, false);
    put(&mut p, 2, ATTACK, 1, 2, false);
    put(&mut p, 3, AGILITY, 2, 6, false);
    put(&mut p, 4, AGILITY, 1, 2, true);
    let count = Some(E::GemFuseCount { min: 2, max: 4 }.into());
    assert_eq!(refusal(&quote_gem(&cat, &p, &fuse(vec![(0, 1)]))), count);
    assert_eq!(refusal(&quote_gem(&cat, &p, &fuse(vec![(0, 5)]))), count);
    assert_eq!(refusal(&quote_gem(&cat, &p, &fuse(vec![]))), count);
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &fuse(vec![(0, 1), (1, 1)]))),
        Some(E::GemFuseMixed.into())
    );
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &fuse(vec![(0, 1), (2, 1)]))),
        Some(E::GemFuseMixed.into())
    );
    assert_eq!(
        refusal(&quote_gem(&cat, &p, &fuse(vec![(3, 2)]))),
        Some(E::GemMaxLevel { max: 6 }.into())
    );
    // Một viên khoá: viên ra khoá.
    let q = quote_gem(&cat, &p, &fuse(vec![(0, 1), (4, 1)]));
    assert!(q.text.contains(&SmithLine::GemLockedResult.into()));
    run(&cat, &mut p, &fuse(vec![(0, 1), (4, 1)]), 0).unwrap();
    assert!(p
        .bag
        .iter()
        .any(|b| b.item_id == AGILITY && b.plus == 3 && b.locked));
}

#[test]
fn gems_add_flat_stats_and_stars_scale_the_whole_line() {
    let cat = Catalog::measured();
    let plain = crate::gear::lines(&cat, GEAR, 0, 0, 2);
    let def = plain.iter().find(|l| l.stat == Stat::Defense).unwrap();
    let raw = def.base + def.plus;
    // Hai viên Phòng Thủ cấp 6 (+18 mỗi viên), một viên Chí Mạng cấp 6 (+6, món không có dòng chí mạng: thêm dòng).
    let mut gems = Gems {
        holes: 4,
        stars: 0,
        sockets: [
            Gems::socket(6, 6),
            Gems::socket(6, 6),
            Gems::socket(8, 6),
            0,
            0,
            0,
        ],
    };
    let lines = crate::gear::item_lines(&cat, GEAR, 0, 0, 2, &gems);
    let d = lines.iter().find(|l| l.stat == Stat::Defense).unwrap();
    assert_eq!((d.base + d.plus, d.gem, d.total()), (raw, 36, raw + 36));
    let crit = lines.iter().find(|l| l.stat == Stat::Crit).unwrap();
    assert_eq!((crit.base, crit.plus, crit.gem), (0, 0, 6));
    assert_eq!(lines.len(), plain.len() + 1);
    // 7 sao: +7% cả dòng (gốc + +N + đá), làm tròn xuống.
    gems.stars = 7;
    let lines = crate::gear::item_lines(&cat, GEAR, 0, 0, 2, &gems);
    let d = lines.iter().find(|l| l.stat == Stat::Defense).unwrap();
    assert_eq!(d.total(), (raw + 36) * 107 / 100);
    let crit = lines.iter().find(|l| l.stat == Stat::Crit).unwrap();
    assert_eq!(crit.total(), 6);
    // Món không có đá, không sao: như `lines`.
    assert_eq!(
        crate::gear::item_lines(&cat, GEAR, 0, 0, 2, &Gems::NONE),
        plain
    );
}

#[test]
fn transmute_moves_plus_holes_gems_and_stars_together() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    let gems = Gems {
        holes: 3,
        stars: 4,
        sockets: [Gems::socket(5, 2), 0, Gems::socket(1, 6), 0, 0, 0],
    };
    put(&mut p, 0, 366, 1, 1, true); // Nhẫn Quỷ +1
    set_gems(&mut p, 0, gems);
    put(&mut p, 1, 357, 1, 0, false); // Anh Hùng Nhẫn
    put(&mut p, 2, 616, 1, 0, false); // Chuyển hoá sơ cấp
    let r = TransmuteRequest {
        source: 0,
        target: 1,
        item: 2,
    };
    let q = quote_transmute(&cat, &p, &r);
    assert!(q.ready);
    assert_eq!(q.preview[0].gems, gems);
    transmute(&cat, &mut p, &r, &mut Outcome::default()).unwrap();
    assert_eq!((at(&p, 0).plus, at(&p, 0).gems), (0, Gems::NONE));
    assert_eq!((at(&p, 1).plus, at(&p, 1).gems), (1, gems));
    // Nguồn +0 có lỗ, đá, sao: không chuyển được (A5a).
    let mut p = player(&cat);
    put(&mut p, 0, 366, 1, 0, true);
    set_gems(&mut p, 0, gems);
    put(&mut p, 1, 357, 1, 0, false);
    put(&mut p, 2, 616, 1, 0, false);
    assert_eq!(
        quote_transmute(&cat, &p, &r).text,
        [QuoteLine::Game(E::NeedTransmute.into())]
    );
    // Đích đã đục lỗ hay nâng sao: không chuyển.
    put(&mut p, 0, 366, 1, 1, true);
    set_gems(
        &mut p,
        1,
        Gems {
            stars: 1,
            ..Gems::NONE
        },
    );
    assert_eq!(
        quote_transmute(&cat, &p, &r).text,
        [QuoteLine::Game(E::TransmuteTargetGems.into())]
    );
    set_gems(
        &mut p,
        1,
        Gems {
            holes: 1,
            ..Gems::NONE
        },
    );
    assert_eq!(
        quote_transmute(&cat, &p, &r).text,
        [QuoteLine::Game(E::TransmuteTargetGems.into())]
    );
    // Trần của bùa chỉ xét +N (A5b): +10 với 6 lỗ đầy và 10 sao vẫn chuyển bằng bùa sơ cấp (tối đa +10).
    let full = Gems {
        holes: 6,
        stars: 10,
        sockets: [Gems::socket(5, 6); 6],
    };
    put(&mut p, 0, 366, 1, 10, true);
    set_gems(&mut p, 0, full);
    set_gems(&mut p, 1, Gems::NONE);
    assert!(quote_transmute(&cat, &p, &r).ready);
}

#[test]
fn loose_gems_from_outside_sources_come_as_level_1() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    assert!(items::give(&cat, &mut p, &[Grant::new(ATTACK, 2)]));
    assert!(items::give(
        &cat,
        &mut p,
        &[Grant {
            plus: 3,
            ..Grant::new(ATTACK, 1)
        }]
    ));
    let got: Vec<_> = p.bag.iter().map(|b| (b.item_id, b.qty, b.plus)).collect();
    assert_eq!(got, [(ATTACK, 2, 1), (ATTACK, 1, 3)]);
}

#[test]
fn bad_gem_rules_are_reported() {
    let mut cat = Catalog::measured();
    let mut out = Vec::new();
    gem_rule_problems(&GemRules::default(), &mut out);
    assert!(out.is_empty(), "{out:?}");
    // Một bước cần nhiều búa / Đá Tăng Sao hơn số ô của app thì không đặt đủ được.
    let mut big = GemRules::default();
    big.holes[0].count = GEAR_STEP_SLOTS;
    big.stars[0].count = GEAR_STEP_SLOTS;
    gem_rule_problems(&big, &mut out);
    assert!(out.is_empty(), "{out:?}");
    big.holes[0].count = GEAR_STEP_SLOTS + 1;
    big.stars[0].count = GEAR_STEP_SLOTS + 1;
    gem_rule_problems(&big, &mut out);
    assert_eq!(out.len(), 2, "{out:?}");
    assert!(out[0].contains("gem.holes cần count 1–12"), "{out:?}");
    assert!(out[1].contains("gem.stars cần count 1–12"), "{out:?}");
    out.clear();
    let bad = GemRules {
        max_level: 7,
        craft_weights: vec![0; GEM_KINDS],
        fuse_rates: [0, 75, 100],
        ..GemRules::default()
    };
    gem_rule_problems(&bad, &mut out);
    assert!(out.iter().any(|s| s.contains("gem.stats")), "{out:?}");
    assert!(
        out.iter().any(|s| s.contains("gem.craft cần đúng 7")),
        "{out:?}"
    );
    assert!(out.iter().any(|s| s.contains("craft_weights")), "{out:?}");
    assert!(out.iter().any(|s| s.contains("fuse_rates")), "{out:?}");
    let mut items = Vec::new();
    gem_problems(&cat, &mut items);
    assert!(items.is_empty(), "{items:?}");
    cat.smith.gem = Some(GemRules {
        items: GemItems {
            star_stone: 179,
            ..GemRules::default().items
        },
        ..GemRules::default()
    });
    gem_problems(&cat, &mut items);
    assert_eq!(items.len(), 1, "{items:?}");
}

/// Admin tăng phí / số búa lúc người chơi đang xem báo giá cũ: làm theo giá đã thấy bị từ chối, không trừ gì; giá mới thì làm được.
#[test]
fn a_changed_price_is_refused_until_the_player_sees_it() {
    let mut cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, GEAR, 1, 0, false);
    put(&mut p, 1, HAMMER, 20, 0, false);
    let drill = GemRequest {
        picks: vec![(1, 2)],
        ..on(Job::Drill, 0)
    };
    let seen = gem_price(&cat, &p, &drill).unwrap();
    assert_eq!((seen.fee, seen.kim, seen.rate), (10_000, 0, 100));
    assert_eq!(seen.materials, vec![(HAMMER, 0, 1)]);
    let mut rules = cat.smith.gem().clone();
    rules.holes[0].fee = 20_000;
    cat.smith.gem = Some(rules.clone());
    let before = p.clone();
    let mut out = Outcome::default();
    assert_eq!(
        gem_at_price(&cat, &mut p, &drill, seen.clone(), 0, &mut out),
        Err(E::GemPriceChanged.into())
    );
    assert_eq!(p, before);
    assert!(!out.bag_changed);
    // Phí như cũ mà số búa tăng: cũng từ chối.
    rules.holes[0].fee = 10_000;
    rules.holes[0].count = 2;
    cat.smith.gem = Some(rules);
    assert_eq!(
        gem_at_price(&cat, &mut p, &drill, seen.clone(), 0, &mut out),
        Err(E::GemPriceChanged.into())
    );
    assert_eq!(p, before);
    let now = gem_price(&cat, &p, &drill).unwrap();
    assert_eq!(now.fee, 10_000);
    assert_ne!(now.materials, seen.materials);
    gem_at_price(&cat, &mut p, &drill, now, 0, &mut out).unwrap();
    assert_eq!(at(&p, 0).gems.holes, 1);
    assert_eq!(p.character.xu, before.character.xu - 10_000);
}

/// Cùng phí, cùng tổng số mà khác loại hay cơ cấu nguyên liệu: danh sách khác (so từng dòng, không băm nên không thể trùng).
/// Tháo không nguyên liệu: rỗng.
#[test]
fn the_materials_list_sees_kind_and_mix_not_just_the_total() {
    let cat = Catalog::measured();
    let mut p = player(&cat);
    put(&mut p, 0, GEAR, 1, 0, false);
    put(&mut p, 1, HAMMER, 5, 0, false);
    put(&mut p, 2, ATTACK, 5, 2, false);
    put(&mut p, 3, ATTACK, 5, 3, false);
    assert_eq!(gem_takes(&p, &[(1, 1)]), vec![(HAMMER, 0, 1)]);
    assert_eq!(gem_takes(&p, &[(2, 1)]), vec![(ATTACK, 2, 1)]);
    assert_eq!(gem_takes(&p, &[(3, 1)]), vec![(ATTACK, 3, 1)]);
    let mut mix = vec![(HAMMER, 0, 3), (ATTACK, 2, 1)];
    mix.sort_unstable();
    assert_eq!(gem_takes(&p, &[(1, 3), (2, 1)]), mix);
    assert_ne!(
        gem_takes(&p, &[(1, 3), (2, 1)]),
        gem_takes(&p, &[(1, 1), (2, 3)])
    );
    // Cùng loại chia ở hai lượt lấy: như một.
    assert_eq!(gem_takes(&p, &[(1, 1), (1, 1)]), gem_takes(&p, &[(1, 2)]));
    assert!(gem_takes(&p, &[]).is_empty());
}
