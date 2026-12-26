use super::*;
use crate::history::{ActionKind, Spent};
use crate::model::Term;

fn lost(item: u32) -> Lost {
    Lost {
        item,
        qty: 0,
        plus: 7,
        quality: 2,
        roll: 1234,
        element: Some(4),
        locked: Some(false),
        term: Term::Forever,
        gems: Gems::NONE,
    }
}

#[test]
fn an_item_row_gives_back_the_same_instance() {
    let cat = Catalog::builtin();
    let p = from_item(&cat, -1, lost(306)).unwrap();
    assert!(p.exact);
    assert_eq!(p.items.len(), 1);
    let it = p.items[0];
    assert_eq!(
        (it.item_id, it.qty, it.plus, it.quality, it.roll, it.element, it.locked),
        (306, 1, 7, 2, 1234, 4, false)
    );
    assert_eq!(it.durability, cat.max_durability(306));
    assert_eq!(from_item(&cat, 3, lost(306)), Err(AdminError::RestoreGain));
    // Mất do đập, mở, chế, lật thẻ: chỉ hoàn từ dòng việc đó.
    for s in ACTION_SOURCES {
        assert_eq!(check_item_source(s), Err(AdminError::RestoreUseAction));
    }
    for s in ["battle", "sell", "market", "discard", "admin"] {
        assert_eq!(check_item_source(s), Ok(()));
    }
    // Dòng cũ: không biết hệ, khoá.
    let old = Lost {
        element: None,
        locked: None,
        ..lost(306)
    };
    let p = from_item(&cat, -1, old).unwrap();
    assert!(!p.exact);
    assert_eq!((p.items[0].element, p.items[0].locked), (0, true));
}

#[test]
fn money_and_big_stacks() {
    let cat = Catalog::builtin();
    let p = from_item(&cat, -5_000, lost(MONEY_XU)).unwrap();
    assert_eq!((p.xu, p.kim, p.items.len()), (5_000, 0, 0));
    // 2.500 viên đá cấp 1 (chồng 999): ba món.
    let p = from_item(&cat, -2_500, lost(411)).unwrap();
    assert_eq!(
        p.items.iter().map(|i| i.qty).collect::<Vec<_>>(),
        [999, 999, 502]
    );
    // Quá 20 món một thư.
    assert_eq!(
        from_item(&cat, -30, lost(306)),
        Err(AdminError::RestoreTooMany { max: 20 })
    );
    assert_eq!(
        from_item(&cat, -1, lost(999_999)),
        Err(AdminError::RestoreNoItem { id: 999_999 })
    );
}

fn upgrade(result: ActionResult) -> Action {
    Action {
        result,
        plus_before: 9,
        plus_after: 8,
        quality: 1,
        element_before: 2,
        element_after: 2,
        item_roll: 77,
        item_locked: true,
        spent: Spent { xu: 30, kim: 3 },
        materials: vec![
            ActionItem::plain(411, 3),
            ActionItem::plain(411, 2),
            ActionItem {
                locked: false,
                ..ActionItem::plain(411, 1)
            },
        ],
        ..Action::new(ActionKind::Upgrade, 306)
    }
}

#[test]
fn a_downgrade_gives_the_item_at_the_old_plus_and_the_materials() {
    let cat = Catalog::builtin();
    let p = from_action(&cat, &upgrade(ActionResult::Downgraded), false).unwrap();
    let got: Vec<_> = p
        .items
        .iter()
        .map(|i| {
            (
                i.item_id, i.qty, i.plus, i.quality, i.element, i.roll, i.locked,
            )
        })
        .collect();
    assert_eq!(
        got,
        [
            (306, 1, 9, 1, 2, 77, true),
            (411, 5, 0, 0, 0, 0, true),
            (411, 1, 0, 0, 0, 0, false),
        ]
    );
    assert_eq!((p.xu, p.kim), (0, 0));
    let p = from_action(&cat, &upgrade(ActionResult::Downgraded), true).unwrap();
    assert_eq!((p.xu, p.kim), (30, 3));
    // Thất bại giữ cấp: chỉ nguyên liệu.
    let p = from_action(&cat, &upgrade(ActionResult::Failed), false).unwrap();
    assert_eq!(p.items.len(), 2);
    assert_eq!(
        from_action(&cat, &upgrade(ActionResult::Success), true),
        Err(AdminError::RestoreSucceeded)
    );
    let bare = Action {
        materials: Vec::new(),
        ..upgrade(ActionResult::Failed)
    };
    assert_eq!(
        from_action(&cat, &bare, false),
        Err(AdminError::RestoreNothing)
    );
    assert!(from_action(&cat, &bare, true).is_ok());
}

#[test]
fn source_codes_and_keys() {
    assert_eq!(RestoreSource::from_code("item"), Some(RestoreSource::Item));
    assert_eq!(RestoreSource::from_code("x"), None);
    assert_eq!(RestoreSource::Action.mail_key(5), "restore:action:5");
}

#[test]
fn a_failed_fuse_refunds_only_the_gems_really_lost() {
    let cat = Catalog::builtin();
    let gem = |qty: u32, locked: bool| ActionItem {
        plus: 2,
        locked,
        ..ActionItem::plain(904, qty)
    };
    let a = Action {
        result: ActionResult::Failed,
        materials: vec![gem(2, true), gem(1, false)],
        // Còn lại một viên (khoá vì có viên khoá): hoàn 2, không phải 3.
        received: vec![gem(1, true)],
        ..Action::new(ActionKind::GemFuse, 904)
    };
    let p = from_action(&cat, &a, false).unwrap();
    let got: Vec<_> = p
        .items
        .iter()
        .map(|i| (i.item_id, i.qty, i.plus, i.locked))
        .collect();
    assert_eq!(got, [(904, 1, 2, true), (904, 1, 2, false)]);
}
