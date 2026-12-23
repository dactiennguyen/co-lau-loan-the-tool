use super::*;

#[test]
fn pay_refuses_without_taking_anything() {
    let mut c = Character {
        xu: 10,
        kim: 2,
        ..Default::default()
    };
    assert_eq!(
        pay(&mut c, Currency::Kim, 3),
        Err(CommonError::NoMoney {
            currency: Currency::Kim
        })
    );
    assert_eq!(c.kim, 2);
    pay(&mut c, Currency::Xu, 4).unwrap();
    assert_eq!(c.xu, 6);
    gain(&mut c, Currency::Xu, u64::MAX);
    assert_eq!(c.xu, XU_MAX);
}

#[test]
fn money_items_and_text() {
    assert_eq!(Currency::of_item(40), Some(Currency::Xu));
    assert_eq!(Currency::of_item(42), Some(Currency::Kim));
    assert_eq!(Currency::of_item(3), None);
    assert_eq!(Currency::from_u8(0), Some(Currency::Xu));
    assert_eq!(Currency::from_u8(2), Some(Currency::Kim));
    // Mã 41 và số 1 từng là loại tiền thứ ba: không còn là tiền.
    assert_eq!(Currency::of_item(MONEY_RETIRED), None);
    assert_eq!(Currency::from_u8(1), None);
    assert_eq!(Currency::from_u8(3), None);
    assert_eq!(amount_text(1639), "1.639");
    assert_eq!(amount_text(15_003_600), "15.003.600");
    assert_eq!(amount_text(7), "7");
}

/// Mọi trường `currency` thô (`u8`) của cấu hình từ chối mã 1 (loại tiền đã bỏ) lúc kiểm, với cùng câu
/// [`Currency::CODES`]: world.toml hay bản sửa của admin ghi 1 thì server không nhận.
#[test]
fn every_raw_currency_field_rejects_the_retired_code() {
    use crate::data::Catalog;
    type Set = fn(&mut Catalog);
    let cases: [(&str, Set); 9] = [
        ("cửa hàng", |c| c.shops[0].currency = 1),
        ("cửa hàng", |c| c.shops[0].rows[0].currency = Some(1)),
        ("open", |c| c.opens[0].currency = 1),
        ("snow_event", |c| c.snow_event.token.currency = 1),
        ("snow_event", |c| c.snow_event.recipes[0].currency = 1),
        ("gold_bar", |c| c.gold_bar.first.currency = 1),
        ("profile", |c| c.profile.rename_currency = 1),
        ("profile", |c| c.profile.look_currency = 1),
        ("fee_currency", |c| c.smith.charm_steps[0].fee_currency = 1),
    ];
    let clean = Catalog::builtin();
    assert_eq!(clean.problems(), Vec::<String>::new());
    for (i, (what, set)) in cases.into_iter().enumerate() {
        let mut cat = clean.clone();
        set(&mut cat);
        let p = cat.problems();
        assert!(
            p.iter()
                .any(|e| e.contains(what) && e.contains(Currency::CODES)),
            "trường thứ {i} ({what}): {p:?}"
        );
    }
}
