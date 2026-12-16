use super::*;

fn gift(id: u64, xu_khoa: u64, items: Vec<MailItem>) -> Mail {
    Mail {
        id,
        title: format!("Thư {id}"),
        sender: "Hệ Thống".into(),
        xu_khoa,
        items,
        ..Default::default()
    }
}

fn full_bag(cat: &Catalog) -> Vec<BagItem> {
    (0..items::BAG_CAPACITY)
        .map(|slot| BagItem {
            slot,
            item_id: 3,
            qty: 1,
            durability: cat.max_durability(3),
            ..Default::default()
        })
        .collect()
}

#[test]
fn a_mail_is_claimed_whole_or_not_at_all() {
    let cat = Catalog::sample();
    let mut c = Character::default();
    let mut bag = full_bag(&cat);
    let sword = MailItem::grant(&cat, Grant::locked(3, 1));
    let mut mails = vec![gift(1, 5_000, vec![sword])];
    let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(1), 0);
    assert_eq!(r.refused, Some(crate::action::CommonError::FullBag.into()));
    assert!(r.claimed.is_empty() && !r.money_changed);
    assert_eq!(
        (c.xu_khoa, mails[0].claimed),
        (0, false),
        "không lấy cả tiền"
    );
    bag.pop();
    let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(1), 0);
    assert_eq!(
        (r.claimed.clone(), r.refused.clone(), r.notice.clone()),
        (vec![1], None, None)
    );
    assert_eq!(c.xu_khoa, 5_000);
    let last = bag.last().unwrap();
    assert_eq!((last.slot, last.item_id, last.locked), (41, 3, true));
    assert_eq!(r.bag, bag);
    let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(1), 0);
    assert_eq!(r.refused, Some(MailError::AlreadyClaimed.into()));
    let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(9), 0);
    assert_eq!(r.refused, Some(MailError::NotFound.into()));
}

#[test]
fn money_only_mails_claim_with_a_full_bag() {
    let cat = Catalog::sample();
    let mut c = Character::default();
    let mut bag = full_bag(&cat);
    let mut mails = vec![Mail {
        id: 4,
        xu: 19_000,
        luong: 3,
        ..Default::default()
    }];
    let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(4), 0);
    assert_eq!(r.claimed, [4]);
    assert_eq!((c.xu, c.luong), (19_000, 3));
    assert_eq!(r.bag, r.bag_before);
}

#[test]
fn claim_all_takes_what_fits_and_says_so() {
    let cat = Catalog::sample();
    let mut c = Character::default();
    let mut bag = full_bag(&cat);
    bag.pop();
    let potion = |n| MailItem::grant(&cat, Grant::locked(1, n));
    let sword = MailItem::grant(&cat, Grant::locked(3, 1));
    let mut mails = vec![
        gift(1, 100, vec![sword]),
        gift(2, 0, vec![sword, sword]),
        gift(3, 0, Vec::new()),
        gift(4, 50, vec![potion(5)]),
        Mail {
            expires_at: Some(10),
            ..gift(5, 999, Vec::new())
        },
    ];
    let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::All, 10);
    assert_eq!(r.claimed, [4]);
    assert_eq!(
        mails.iter().map(|m| m.read).collect::<Vec<_>>(),
        [false, false, false, true, false],
        "chỉ thư vừa nhận thành đã đọc"
    );
    assert_eq!(r.notice, Some(MailNotice::ClaimedBagFull { count: 1 }));
    assert_eq!(c.xu_khoa, 50);
    bag.retain(|b| b.slot < 38);
    let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::All, 10);
    assert_eq!(r.claimed, [2, 1]);
    assert_eq!(r.notice, Some(MailNotice::Claimed { count: 2 }));
    let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::All, 10);
    assert_eq!(r.refused, Some(MailError::NothingToClaim.into()));
    let r = claim(&cat, &mut c, &mut bag, &mut mails, Pick::One(5), 10);
    assert_eq!(r.refused, Some(MailError::Expired.into()));
    assert!(mails[4].spent(10) && mails[2].spent(10) && mails[0].spent(10));
    assert!(!mails[4].spent(9), "chưa hết hạn thì còn quà");
    let mut bag = full_bag(&cat);
    let mut more = vec![gift(7, 0, vec![sword])];
    let r = claim(&cat, &mut c, &mut bag, &mut more, Pick::All, 0);
    assert_eq!(r.refused, Some(crate::action::CommonError::FullBag.into()));
}

#[test]
fn items_keep_their_durability_and_traits() {
    let cat = Catalog::sample();
    let mut bag = Vec::new();
    let worn = MailItem {
        item_id: 3,
        qty: 1,
        durability: 17,
        plus: 4,
        element: 2,
        quality: 3,
        ..Default::default()
    };
    assert!(add_items(
        &cat,
        &mut bag,
        items::BAG_CAPACITY,
        &[worn, MailItem::grant(&cat, Grant::new(1, 3))]
    ));
    assert_eq!(
        (
            bag[0].durability,
            bag[0].plus,
            bag[0].element,
            bag[0].quality
        ),
        (17, 4, 2, 3)
    );
    assert_eq!((bag[1].item_id, bag[1].qty, bag[1].durability), (1, 3, 0));
}

#[test]
fn a_wing_from_mail_gets_its_lines() {
    let cat = Catalog::builtin();
    let wing = MailItem {
        item_id: 393,
        qty: 1,
        durability: cat.max_durability(393),
        plus: 2,
        ..Default::default()
    };
    let mut bag = Vec::new();
    assert!(add_items(&cat, &mut bag, items::BAG_CAPACITY, &[wing]));
    assert_ne!(bag[0].roll, 0);
    assert_eq!(bag[0].plus, 2);
    let lines = crate::gear::lines(&cat, 393, bag[0].roll, bag[0].quality, bag[0].plus);
    assert_eq!(lines.len(), 3);
}
