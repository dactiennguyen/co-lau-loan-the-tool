use super::*;
use crate::action::{GameError, Notice, Outcome};
use crate::common::time::DAY_MS;
use crate::inventory::{use_item_at, InventoryNotice as N};
use crate::items;
use crate::model::{BagItem, OwnedTitle, Player};

const NOW: u64 = 1_800_000_000_000;

fn row(title: u32, until: u64) -> OwnedTitle {
    OwnedTitle { title, until }
}

/// Nhân vật có sẵn các dòng trong sổ, đang đeo `worn` (0 không đeo).
fn with_book(rows: &[(u32, u64)], worn: u32) -> Player {
    let mut p = holding(&[]);
    p.titles = rows.iter().map(|&(t, u)| row(t, u)).collect();
    if worn != 0 {
        let until = rows.iter().find(|r| r.0 == worn).unwrap().1;
        (p.character.title, p.character.title_until) = (worn, until);
    }
    p
}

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
    assert_eq!(card(&cat, 427), None, "danh hiệu của game gốc đã bỏ");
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
    assert_eq!(p.titles, [row(726, NOW + 30 * DAY_MS)], "vào sổ");
    assert_eq!(
        out.notices,
        [Notice::from(N::TitleWorn {
            item: "Dũng Sĩ Lôi Đài".into(),
            title: "Dũng Sĩ Lôi Đài".into(),
            days: 30
        })]
    );
    assert!(out.character_changed && out.bag_changed && out.titles_changed);
    assert_eq!(items::look_of(&cat, &p, NOW).title, 726);
    assert_eq!(
        items::look_of(&cat, &p, NOW + 30 * DAY_MS).title,
        0,
        "hết hạn"
    );
}

#[test]
fn the_same_title_adds_days_and_another_title_keeps_the_old_one_in_the_book() {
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
    assert_eq!(
        p.titles,
        [row(726, NOW + 37 * DAY_MS)],
        "một dòng, hạn cộng dồn"
    );
    let mut out = Outcome::default();
    use_item_at(&cat, &mut p, 2, later, &mut out).unwrap();
    assert_eq!(
        (p.character.title, p.character.title_until),
        (723, later + 7 * DAY_MS)
    );
    assert_eq!(
        p.titles,
        [row(723, later + 7 * DAY_MS), row(726, NOW + 37 * DAY_MS)],
        "danh hiệu cũ ở lại trong sổ với hạn của nó"
    );
    assert_eq!(
        out.notices,
        [Notice::from(N::TitleSwitched {
            item: "Đấu Trường Vô Song".into(),
            before: "Dũng Sĩ Lôi Đài".into(),
            title: "Đấu Trường Vô Song".into(),
            days: 7
        })]
    );
}

#[test]
fn a_card_extends_an_owned_title_that_is_not_worn_and_wears_it() {
    let cat = Catalog::builtin();
    // Sổ có 726 (không đeo, còn 3 ngày) và 723 đang đeo.
    let mut p = with_book(&[(723, NOW + 5 * DAY_MS), (726, NOW + 3 * DAY_MS)], 723);
    p.bag = holding(&[(0, 737)]).bag;
    let mut out = Outcome::default();
    use_item_at(&cat, &mut p, 0, NOW, &mut out).unwrap();
    assert_eq!(
        (p.character.title, p.character.title_until),
        (726, NOW + 10 * DAY_MS)
    );
    assert_eq!(
        p.titles,
        [row(723, NOW + 5 * DAY_MS), row(726, NOW + 10 * DAY_MS)]
    );
    assert_eq!(
        out.notices,
        [Notice::from(N::TitleSwitched {
            item: "Dũng Sĩ Lôi Đài (7 ngày)".into(),
            before: "Đấu Trường Vô Song".into(),
            title: "Dũng Sĩ Lôi Đài".into(),
            days: 10
        })]
    );
}

#[test]
fn an_expired_title_is_not_extended() {
    let mut p = with_book(&[(726, NOW)], 726);
    assert_eq!(active(&p.character, NOW), 0);
    assert_eq!(days_left(&p.character, NOW), 0);
    assert_eq!(book(&p, NOW), [], "hết hạn: không hiện");
    let g = grant(&mut p, world_cards()[3], NOW + 5);
    assert_eq!(
        g,
        Granted {
            before: 0,
            extended: false,
            until: NOW + 5 + 30 * DAY_MS
        }
    );
    assert_eq!(p.character.title_until, NOW + 5 + 30 * DAY_MS);
    assert_eq!(p.titles, [row(726, NOW + 5 + 30 * DAY_MS)]);
    assert_eq!(
        days_left(&p.character, NOW + 5 + DAY_MS / 2),
        30,
        "làm tròn lên"
    );
}

#[test]
fn wearing_needs_an_owned_title_that_has_not_expired() {
    let cat = Catalog::builtin();
    let mut p = with_book(
        &[(723, NOW + DAY_MS), (724, NOW), (726, NOW + 9 * DAY_MS)],
        0,
    );
    let mut out = Outcome::default();
    wear(&cat, &mut p, 726, NOW, &mut out).unwrap();
    assert_eq!(
        (p.character.title, p.character.title_until),
        (726, NOW + 9 * DAY_MS)
    );
    assert_eq!(
        out.notices,
        [Notice::from(TitlesNotice::Worn {
            title: "Dũng Sĩ Lôi Đài".into()
        })]
    );
    assert!(out.character_changed && out.titles_changed);
    assert_eq!(
        p.titles,
        [row(723, NOW + DAY_MS), row(726, NOW + 9 * DAY_MS)],
        "724 hết hạn bị bỏ khỏi sổ"
    );
    // Đổi sang 723: 726 vẫn ở trong sổ.
    wear(&cat, &mut p, 723, NOW, &mut Outcome::default()).unwrap();
    assert_eq!(p.character.title, 723);
    assert_eq!(p.titles.len(), 2);
    // Chưa có, đã hết hạn, mã lạ, mã 0.
    let refused = |p: &mut Player, title| wear(&cat, p, title, NOW, &mut Outcome::default());
    assert_eq!(
        refused(&mut p, 725),
        Err(GameError::from(TitlesError::NotOwned {
            title: "Đấu Trường Quý Quân".into()
        }))
    );
    assert_eq!(
        refused(&mut p, 724),
        Err(TitlesError::NotOwned {
            title: "Đấu Trường Á Quân".into()
        }
        .into())
    );
    assert_eq!(refused(&mut p, 1), Err(TitlesError::Unknown.into()));
    assert_eq!(refused(&mut p, 999_999), Err(TitlesError::Unknown.into()));
    assert_eq!(refused(&mut p, 0), Err(TitlesError::Unknown.into()));
    assert_eq!(p.character.title, 723, "từ chối không đổi gì");
}

#[test]
fn unwearing_keeps_the_title_in_the_book() {
    let cat = Catalog::builtin();
    let mut p = with_book(&[(726, NOW + 9 * DAY_MS)], 726);
    let mut out = Outcome::default();
    unwear(&cat, &mut p, NOW, &mut out).unwrap();
    assert_eq!((p.character.title, p.character.title_until), (0, 0));
    assert_eq!(p.titles, [row(726, NOW + 9 * DAY_MS)]);
    assert_eq!(
        out.notices,
        [Notice::from(TitlesNotice::Unworn {
            title: "Dũng Sĩ Lôi Đài".into()
        })]
    );
    assert!(out.character_changed && out.titles_changed);
    assert_eq!(items::look_of(&cat, &p, NOW).title, 0);
    assert_eq!(
        unwear(&cat, &mut p, NOW, &mut Outcome::default()),
        Err(TitlesError::NotWearing.into())
    );
    // Đeo lại: đúng hạn cũ.
    wear(&cat, &mut p, 726, NOW + DAY_MS, &mut Outcome::default()).unwrap();
    assert_eq!(p.character.title_until, NOW + 9 * DAY_MS);
    // Danh hiệu đang đeo đã hết hạn thì coi như không đeo.
    assert_eq!(
        unwear(&cat, &mut p, NOW + 9 * DAY_MS, &mut Outcome::default()),
        Err(TitlesError::NotWearing.into())
    );
}

#[test]
fn expiry_drops_rows_and_tells_only_about_the_worn_title() {
    let cat = Catalog::builtin();
    let mut p = with_book(&[(723, NOW + 10), (726, NOW + 20)], 726);
    assert_eq!(next_expiry(&p), Some(NOW + 10));
    // Chưa tới hạn nào.
    let mut out = Outcome::default();
    assert_eq!(
        expire_now(&cat, &mut p, NOW + 9, &mut out),
        Expired::default()
    );
    assert_eq!(out, Outcome::default());
    // 723 (không đeo) hết hạn: chỉ sổ đổi.
    let e = expire_now(&cat, &mut p, NOW + 10, &mut out);
    assert_eq!(
        e,
        Expired {
            worn: 0,
            removed: 1
        }
    );
    assert!(out.titles_changed && !out.character_changed && out.notices.is_empty());
    assert_eq!(p.titles, [row(726, NOW + 20)]);
    assert_eq!(next_expiry(&p), Some(NOW + 20));
    // 726 đang đeo hết hạn: tháo, báo, sổ rỗng.
    let mut out = Outcome::default();
    let e = expire_now(&cat, &mut p, NOW + 20, &mut out);
    assert_eq!(
        e,
        Expired {
            worn: 726,
            removed: 1
        }
    );
    assert_eq!(
        out.notices,
        [Notice::from(TitlesNotice::Expired {
            title: "Dũng Sĩ Lôi Đài".into()
        })]
    );
    assert!(out.titles_changed && out.character_changed);
    assert_eq!((p.character.title, p.character.title_until), (0, 0));
    assert!(p.titles.is_empty());
    assert_eq!(next_expiry(&p), None);
    // Lần nữa: không còn gì để báo.
    let mut out = Outcome::default();
    assert_eq!(
        expire_now(&cat, &mut p, NOW + 30, &mut out),
        Expired::default()
    );
    assert_eq!(out, Outcome::default());
}

#[test]
fn a_worn_title_written_by_an_old_server_joins_the_book() {
    // Server trước giao thức 14 chỉ ghi `characters.title`, `title_until`: sổ chưa có dòng, hay có với hạn cũ.
    let mut p = with_book(&[(726, NOW + DAY_MS)], 0);
    (p.character.title, p.character.title_until) = (723, NOW + 2 * DAY_MS);
    assert_eq!(
        book(&p, NOW),
        [row(723, NOW + 2 * DAY_MS), row(726, NOW + DAY_MS)]
    );
    assert_eq!(owned(&p, 723, NOW), Some(NOW + 2 * DAY_MS));
    assert_eq!(next_expiry(&p), Some(NOW + DAY_MS));
    (p.character.title, p.character.title_until) = (726, NOW + 8 * DAY_MS);
    assert_eq!(
        book(&p, NOW),
        [row(726, NOW + 8 * DAY_MS)],
        "hạn theo nhân vật"
    );
    assert_eq!(expire(&mut p, NOW), Expired::default());
    assert_eq!(p.titles, [row(726, NOW + 8 * DAY_MS)], "đã chép vào sổ");
}

#[test]
fn admin_edits_keep_the_worn_title_and_the_book_in_step() {
    let mut p = with_book(&[(726, NOW + DAY_MS)], 726);
    set_until(&mut p, 726, NOW + 5 * DAY_MS);
    assert_eq!(p.character.title_until, NOW + 5 * DAY_MS);
    set_until(&mut p, 723, NOW + 2 * DAY_MS);
    assert_eq!(
        p.character.title, 726,
        "cấp danh hiệu khác không đổi danh hiệu đang đeo"
    );
    assert_eq!(
        p.titles,
        [row(723, NOW + 2 * DAY_MS), row(726, NOW + 5 * DAY_MS)]
    );
    assert!(set_worn(&mut p, 723));
    assert_eq!(
        (p.character.title, p.character.title_until),
        (723, NOW + 2 * DAY_MS)
    );
    assert!(!set_worn(&mut p, 724), "không có trong sổ");
    assert_eq!(p.character.title, 723);
    assert!(remove(&mut p, 723));
    assert_eq!((p.character.title, p.character.title_until), (0, 0));
    assert_eq!(p.titles, [row(726, NOW + 5 * DAY_MS)]);
    assert!(!remove(&mut p, 723));
    assert!(set_worn(&mut p, 726) && set_worn(&mut p, 0));
    assert_eq!((p.character.title, p.character.title_until), (0, 0));
    assert_eq!(p.titles.len(), 1, "tháo giữ sổ");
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
