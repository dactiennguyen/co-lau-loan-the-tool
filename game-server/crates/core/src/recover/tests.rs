use super::*;

const H1: [u8; 32] = [1; 32];
const H2: [u8; 32] = [2; 32];

#[test]
fn codes_are_six_digits_with_leading_zeros_and_skip_biased_numbers() {
    let mut seq = [u32::MAX, 42].into_iter();
    assert_eq!(new_code(|| seq.next().unwrap()), "000042");
    assert_eq!(new_code(|| 123_456_789), "456789");
    assert_eq!(normalize_code(" 12 34\t56 "), "123456");
}

#[test]
fn email_is_masked_to_its_first_two_letters() {
    assert_eq!(mask_email("nguyenvanan@gmail.com"), "ng•••@gmail.com");
    assert_eq!(mask_email("a@gmail.com"), "a•••@gmail.com");
}

#[test]
fn api_key_and_sender_are_checked() {
    assert!(check_api_key("re_123456789abc").is_ok());
    assert_eq!(
        check_api_key("re_1"),
        Err(RecoverError::ApiKeyLength { min: 10, max: 200 })
    );
    assert_eq!(
        check_api_key("re_12345 6789"),
        Err(RecoverError::ApiKeyChars)
    );
    assert_eq!(api_key_hint("re_123456789abc"), "9abc");

    assert!(check_from("no-reply@anhhungloanthe.com").is_ok());
    assert!(check_from("Anh Hùng Loạn Thế <no-reply@anhhungloanthe.com>").is_ok());
    for bad in [
        "",
        "no-reply",
        "<no-reply@anhhungloanthe.com>",
        "Tên <no-reply>",
        "a@b@c.com",
        "a@anhhungloanthe.",
        "Tên no-reply@anhhungloanthe.com",
    ] {
        assert_eq!(check_from(bad), Err(RecoverError::FromInvalid), "{bad}");
    }
}

#[test]
fn a_new_code_waits_a_minute_and_at_most_five_per_hour() {
    let mut c = Codes::default();
    assert_eq!(c.wait("a", 0), None);
    c.issue("a", H1, 0).unwrap();
    assert_eq!(c.wait("a", 1), Some(60));
    assert_eq!(c.wait("a", 59_001), Some(1));
    assert_eq!(c.wait("a", 60_000), None);
    for i in 1..SENDS_PER_HOUR as u64 {
        c.issue("a", H1, i * 60_000).unwrap();
    }
    // Lần thứ 5 lúc phút 4: chờ tới khi lần đầu (phút 0) ra khỏi giờ.
    assert_eq!(c.wait("a", 5 * 60_000), Some(55 * 60));
    assert_eq!(c.wait("a", HOUR_MS), None);
    assert_eq!(c.wait("b", 0), None);
}

#[test]
fn a_code_works_once_and_expires() {
    let mut c = Codes::default();
    c.issue("a", H1, 0).unwrap();
    assert_eq!(c.check("a", H2, 1), Err(RecoverError::CodeWrong));
    assert_eq!(c.check("a", H1, 2), Ok(()));
    assert_eq!(c.check("a", H1, 3), Err(RecoverError::CodeWrong));

    c.issue("a", H1, 10).unwrap();
    assert_eq!(
        c.check("a", H1, 10 + CODE_TTL_MS),
        Err(RecoverError::CodeExpired)
    );
    assert_eq!(
        c.check("a", H1, 11 + CODE_TTL_MS),
        Err(RecoverError::CodeWrong)
    );
    assert_eq!(c.check("nobody", H1, 0), Err(RecoverError::CodeWrong));
}

#[test]
fn too_many_wrong_codes_drop_the_code_and_a_new_code_resets_the_count() {
    let mut c = Codes::default();
    c.issue("a", H1, 0).unwrap();
    for _ in 1..WRONG_MAX {
        assert_eq!(c.check("a", H2, 1), Err(RecoverError::CodeWrong));
    }
    assert_eq!(c.check("a", H2, 1), Err(RecoverError::TooManyWrong));
    assert_eq!(c.check("a", H1, 1), Err(RecoverError::CodeWrong));

    c.issue("a", H2, RESEND_MS).unwrap();
    assert_eq!(c.check("a", H1, RESEND_MS), Err(RecoverError::CodeWrong));
    assert_eq!(c.check("a", H2, RESEND_MS), Ok(()));
}

#[test]
fn a_used_code_can_be_given_back_when_saving_failed() {
    let mut c = Codes::default();
    c.issue("a", H1, 0).unwrap();
    let exp = c.expires("a").unwrap();
    assert_eq!(c.check("a", H1, 1), Ok(()));
    assert_eq!(c.expires("a"), None);
    c.restore("a", H1, exp);
    assert_eq!(c.check("a", H1, 2), Ok(()));
    c.forget("a");
    assert!(c.is_empty());
}

#[test]
fn dropping_a_code_keeps_the_resend_wait() {
    let mut c = Codes::default();
    c.issue("a", H1, 0).unwrap();
    c.drop_code("a");
    assert_eq!(c.expires("a"), None);
    assert_eq!(c.check("a", H1, 1), Err(RecoverError::CodeWrong));
    assert!(c.wait("a", 1).is_some());
}

#[test]
fn a_full_table_drops_idle_accounts_first() {
    let mut c = Codes::default();
    for i in 0..CODES_MAX {
        c.issue(&format!("u{i}"), H1, 0).unwrap();
    }
    assert_eq!(c.len(), CODES_MAX);
    // Một giờ sau: mọi mã hết hạn, mọi lần gửi ra khỏi giờ → dọn hết, chỉ còn tài khoản mới.
    c.issue("new", H1, HOUR_MS).unwrap();
    assert_eq!(c.len(), 1);
}

#[test]
fn a_full_table_of_live_accounts_refuses_new_ones_and_keeps_their_limits() {
    let mut c = Codes::default();
    for i in 0..CODES_MAX {
        c.issue(&format!("u{i}"), H1, 0).unwrap();
    }
    // Còn trong giờ: không xoá ai, tài khoản mới phải chờ.
    assert_eq!(c.issue("new", H1, RESEND_MS), Err(RecoverError::Busy));
    assert_eq!(c.len(), CODES_MAX);
    assert_eq!(c.expires("u0"), Some(CODE_TTL_MS));
    // Tài khoản đã có trong bảng vẫn xin lại được.
    c.issue("u0", H2, RESEND_MS).unwrap();
    assert_eq!(c.len(), CODES_MAX);
}
