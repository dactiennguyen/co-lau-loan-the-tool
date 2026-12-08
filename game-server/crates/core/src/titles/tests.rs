use super::*;
use crate::action::{Notice, Outcome};
use crate::common::time::DAY_MS;
use crate::inventory::{use_item_at, InventoryNotice as N};
use crate::items;
use crate::model::{BagItem, Player};

const NOW: u64 = 1_800_000_000_000;

fn holding(cards: &[(u8, u32)]) -> Player {
    Player {
        character: Character {
            level: 40,
            map: 1,
            ..Default::default()
        },
        bag: cards
            .iter()
            .map(|&(slot, item_id)| BagItem {
                slot,
                item_id,
                qty: 1,
                locked: true,
                ..Default::default()
            })
            .collect(),
        ..Default::default()
    }
}

#[test]
fn world_toml_has_the_arena_title_cards() {
    let cat = Catalog::builtin();
    assert_eq!(cat.arena.titles, world_cards());
    assert!(is_title(&cat, 726) && !is_title(&cat, 737));
    assert_eq!(card(&cat, 737).map(|c| (c.title, c.days)), Some((726, 7)));
    assert_eq!(card(&cat, 427), None, "danh hiệu khác chưa có thẻ");
}

#[test]
fn a_title_card_is_used_up_and_wears_the_title_for_its_days() {
    let cat = Catalog::builtin();
    let mut p = holding(&[(0, 726)]);
    let mut out = Outcome::default();
    use_item_at(&cat, &mut p, 0, NOW, &mut out).unwrap();
    assert_eq!(items::count(&p.bag, 726), 0);
    assert_eq!(
        (p.character.title, p.character.title_until),
        (726, NOW + 30 * DAY_MS)
    );
    assert_eq!(
        out.notices,
        [Notice::from(N::TitleWorn {
            item: "Võ sĩ Lôi Đài".into(),
            title: "Võ sĩ Lôi Đài".into(),
            days: 30
        })]
    );
    assert!(out.character_changed && out.bag_changed);
    assert_eq!(items::look_of(&cat, &p, NOW).title, 726);
    assert_eq!(
        items::look_of(&cat, &p, NOW + 30 * DAY_MS).title,
        0,
        "hết hạn"
    );
}

#[test]
fn the_same_title_adds_days_and_another_title_replaces_it() {
    let cat = Catalog::builtin();
    let mut p = holding(&[(0, 737), (1, 726), (2, 723)]);
    use_item_at(&cat, &mut p, 0, NOW, &mut Outcome::default()).unwrap();
    assert_eq!(p.character.title_until, NOW + 7 * DAY_MS);
    let later = NOW + DAY_MS;
    let mut out = Outcome::default();
    use_item_at(&cat, &mut p, 1, later, &mut out).unwrap();
    assert_eq!(
        (p.character.title, p.character.title_until),
        (726, NOW + 37 * DAY_MS)
    );
    assert_eq!(days_left(&p.character, later), 36);
    let mut out = Outcome::default();
    use_item_at(&cat, &mut p, 2, later, &mut out).unwrap();
    assert_eq!(
        (p.character.title, p.character.title_until),
        (723, later + 7 * DAY_MS)
    );
    assert_eq!(
        out.notices,
        [Notice::from(N::TitleReplaced {
            item: "Vô địch Đấu trường".into(),
            before: "Võ sĩ Lôi Đài".into(),
            title: "Vô địch Đấu trường".into(),
            days: 7
        })]
    );
}

#[test]
fn an_expired_title_is_not_extended() {
    let mut c = Character {
        title: 726,
        title_until: NOW,
        ..Default::default()
    };
    assert_eq!(active(&c, NOW), 0);
    assert_eq!(days_left(&c, NOW), 0);
    let w = wear(&mut c, world_cards()[3], NOW + 5);
    assert_eq!(
        w,
        Worn {
            before: 0,
            extended: false
        }
    );
    assert_eq!(c.title_until, NOW + 5 + 30 * DAY_MS);
    assert_eq!(days_left(&c, NOW + 5 + DAY_MS / 2), 30, "làm tròn lên");
}

#[test]
fn fame_stops_at_the_cap() {
    let mut c = Character::default();
    add_fame(&mut c, 10);
    add_fame(&mut c, 100);
    assert_eq!(c.fame, 110);
    c.fame = FAME_MAX - 5;
    add_fame(&mut c, 100);
    assert_eq!(c.fame, FAME_MAX);
}

#[test]
fn bad_title_cards_are_reported() {
    let mut cat = Catalog::builtin();
    cat.arena.titles.push(TitleCard {
        item: 723,
        title: 999_999,
        days: 0,
    });
    let mut out = Vec::new();
    problems(&cat, &mut out);
    // vật phẩm không có, title quá u16, days 0, trùng thẻ 723.
    assert_eq!(out.len(), 4, "{out:?}");
    assert!(out.iter().any(|x| x.contains("u16")), "{out:?}");
}
