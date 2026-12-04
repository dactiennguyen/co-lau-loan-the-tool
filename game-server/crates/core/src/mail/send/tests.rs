use super::*;
use crate::action::Msg;
use crate::mail::MailNotice;

fn bag(cat: &Catalog) -> Vec<BagItem> {
    vec![
        BagItem {
            slot: 0,
            item_id: 1,
            qty: 10,
            ..Default::default()
        },
        BagItem {
            slot: 2,
            item_id: 3,
            qty: 1,
            durability: cat.max_durability(3) - 7,
            plus: 4,
            element: 2,
            quality: 1,
            roll: 99,
            ..Default::default()
        },
        BagItem {
            slot: 5,
            item_id: 7,
            qty: 5,
            locked: true,
            ..Default::default()
        },
    ]
}

fn draft(items: &[(u8, u16)]) -> Draft {
    Draft {
        to: "Lão Ngư".into(),
        title: "Gửi ít đồ".into(),
        body: String::new(),
        items: items
            .iter()
            .map(|&(slot, qty)| Attach { slot, qty })
            .collect(),
    }
}

fn rich() -> Character {
    Character {
        xu: 5_000,
        ..Default::default()
    }
}

#[test]
fn texts_of_the_original() {
    assert_eq!(FEE, 1_000);
    assert_eq!(ATTACH_MAX, 6);
    let confirm = MailNotice::ConfirmSend {
        to: "Lão Ngư".into(),
        attachments: 1,
        fee: FEE,
    };
    assert_eq!(confirm.args()[2], ("fee", "1.000".to_string()));
    assert_eq!((STATUS_WAITING, STATUS_CLAIMED), (0, 2));
}

#[test]
fn draft_is_cleaned_and_checked() {
    let d = Draft {
        to: "  Lão\u{200B}  Ngư ".into(),
        title: " Gửi   ít đồ ".into(),
        body: "\ndòng một  \n\n  dòng ba\n".into(),
        items: vec![Attach { slot: 0, qty: 1 }],
    }
    .checked()
    .unwrap();
    assert_eq!(
        (d.to.as_str(), d.title.as_str(), d.body.as_str()),
        ("Lão  Ngư", "Gửi ít đồ", "dòng một\n\ndòng ba")
    );
    let long = Draft {
        title: "a".repeat(500),
        body: format!("{}\n", "b".repeat(400)).repeat(5),
        ..draft(&[(0, 1)])
    }
    .checked()
    .unwrap();
    assert_eq!(
        (long.title.chars().count(), long.body.chars().count()),
        (TITLE_MAX, BODY_MAX)
    );
    assert!(Draft {
        body: String::new(),
        ..draft(&[(0, 1)])
    }
    .checked()
    .is_ok());

    assert_eq!(
        draft(&[]).checked().map(|_| ()),
        Err(MailError::NoItems.into())
    );
    let seven: Vec<(u8, u16)> = (0..7).map(|s| (s, 1)).collect();
    assert_eq!(
        draft(&seven).checked().map(|_| ()),
        Err(MailError::TooManyItems { max: 6 }.into())
    );
    assert!(draft(&seven[..6]).checked().is_ok());
    assert_eq!(
        draft(&[(2, 1), (2, 1)]).checked().map(|_| ()),
        Err(MailError::SameSlot.into())
    );
    let no_name = Draft {
        to: " \u{200B} ".into(),
        ..draft(&[(0, 1)])
    };
    assert_eq!(no_name.checked().map(|_| ()), Err(MailError::NoName.into()));
    let no_title = Draft {
        title: "   ".into(),
        ..draft(&[(0, 1)])
    };
    assert_eq!(
        no_title.checked().map(|_| ()),
        Err(MailError::NoTitle.into())
    );
}

#[test]
fn take_moves_items_and_one_fee() {
    let cat = Catalog::sample();
    let mut c = rich();
    let mut b = bag(&cat);
    let sword = b[1];
    let items = take(&cat, &mut c, &mut b, &draft(&[(0, 4), (2, 1)]), 0).unwrap();
    assert_eq!(c.xu, 4_000, "một thư một phí, không theo số món");
    assert_eq!(b.len(), 2);
    assert_eq!((b[0].slot, b[0].qty), (0, 6));
    assert!(b.iter().all(|i| i.slot != 2));
    assert_eq!(items.len(), 2);
    assert_eq!((items[0].item_id, items[0].qty), (1, 4));
    assert_eq!(
        items[1],
        MailItem::of_bag(&sword, 1),
        "giữ độ bền, cấp, hệ, phẩm chất"
    );
    assert!(!items[1].locked);

    let letter = letter("Tiểu Muội", &draft(&[(0, 4)]), items.clone());
    assert_eq!(
        (
            letter.sender.as_str(),
            letter.title.as_str(),
            letter.expires_at
        ),
        ("Tiểu Muội", "Gửi ít đồ", None)
    );
    assert_eq!(letter.items, items);
}

#[test]
fn refusals_change_nothing() {
    let cat = Catalog::sample();
    let cases: [(Draft, Character, usize, GameError); 6] = [
        (draft(&[(5, 1)]), rich(), 0, MailError::Locked.into()),
        (draft(&[(9, 1)]), rich(), 0, MailError::EmptySlot.into()),
        (draft(&[(0, 11)]), rich(), 0, MailError::NotEnough.into()),
        (draft(&[(0, 0)]), rich(), 0, MailError::NotEnough.into()),
        (
            draft(&[(0, 1)]),
            Character {
                xu: 999,
                xu_khoa: 50_000,
                ..Default::default()
            },
            0,
            crate::action::CommonError::NoMoney {
                currency: crate::wallet::Currency::Xu,
            }
            .into(),
        ),
        (
            draft(&[(0, 1)]),
            rich(),
            PER_DAY,
            MailError::DailyLimit { max: PER_DAY }.into(),
        ),
    ];
    for (d, who, recent, want) in cases {
        let mut c = who.clone();
        let mut b = bag(&cat);
        let r = take(&cat, &mut c, &mut b, &d, recent);
        assert_eq!(r.unwrap_err(), want);
        assert_eq!((c, b), (who, bag(&cat)), "{want:?}");
    }
    let mut c = rich();
    let mut b = bag(&cat);
    assert!(take(&cat, &mut c, &mut b, &draft(&[(0, 1)]), PER_DAY - 1).is_ok());

    // Một món khoá trong thư thì cả thư không gửi, kể cả các món khác.
    let mut c = rich();
    let mut b = bag(&cat);
    let r = take(&cat, &mut c, &mut b, &draft(&[(0, 1), (5, 1)]), 0);
    assert_eq!(r.map(|_| ()), Err(MailError::Locked.into()));
    assert_eq!((c.xu, b), (5_000, bag(&cat)));
}

#[test]
fn sent_status_follows_claim() {
    let m = Mail {
        id: 41,
        title: "Gửi ít đồ".into(),
        sent_at: 7,
        ..Default::default()
    };
    let mut s = Sent::of("Lão Ngư", &m);
    assert_eq!((s.id, s.to.as_str(), s.status()), (41, "Lão Ngư", 0));
    s.claimed = true;
    assert_eq!(s.status(), 2);
}
