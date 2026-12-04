use super::*;

#[test]
fn pay_refuses_without_taking_anything() {
    let mut c = Character {
        xu: 10,
        xu_khoa: 5,
        luong: 2,
        ..Default::default()
    };
    assert_eq!(
        pay(&mut c, Currency::Luong, 3),
        Err(CommonError::NoMoney {
            currency: Currency::Luong
        })
    );
    assert_eq!(c.luong, 2);
    pay(&mut c, Currency::XuKhoa, 5).unwrap();
    assert_eq!(c.xu_khoa, 0);
    gain(&mut c, Currency::Xu, u64::MAX);
    assert_eq!(c.xu, XU_MAX);
}

#[test]
fn the_fee_takes_xu_khoa_first_then_xu() {
    let mut c = Character {
        xu: 100,
        xu_khoa: 30,
        ..Default::default()
    };
    assert_eq!(pay_fee(&mut c, 20), Ok((20, 0)));
    assert_eq!(pay_fee(&mut c, 50), Ok((10, 40)));
    assert_eq!((c.xu_khoa, c.xu), (0, 60));
    assert_eq!(pay_fee(&mut c, 61), Err(CommonError::NoFee));
    assert_eq!(c.xu, 60);
}

#[test]
fn money_items_and_text() {
    assert_eq!(Currency::of_item(41), Some(Currency::XuKhoa));
    assert_eq!(Currency::of_item(3), None);
    assert_eq!(Currency::from_u8(2), Some(Currency::Luong));
    assert_eq!(amount_text(1639), "1.639");
    assert_eq!(amount_text(15_003_600), "15.003.600");
    assert_eq!(amount_text(7), "7");
}
