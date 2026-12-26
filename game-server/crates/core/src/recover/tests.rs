use super::*;
use crate::common::time::{DAY_MS, VN_OFFSET_MS};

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

    assert!(check_from("no-reply@thapnhisuquan.com").is_ok());
    assert!(check_from("Thập Nhị Sứ Quân <no-reply@thapnhisuquan.com>").is_ok());
    for bad in [
        "",
        "no-reply",
        "<no-reply@thapnhisuquan.com>",
        "Tên <no-reply>",
        "a@b@c.com",
        "a@thapnhisuquan.",
        "Tên no-reply@thapnhisuquan.com",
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

/// Bảng có giới hạn theo ngày giữ dòng của tài khoản sau `forget` (số đếm của hôm đó còn). Lần trả mã đến sau khi mã đã
/// bị huỷ (quản trị viên đổi mật khẩu hay Gmail lúc lần đặt lại đang băm rồi lỗi) không được làm mã đó sống lại.
#[test]
fn a_code_killed_after_it_was_used_is_not_given_back() {
    let used = |c: &mut Codes, now: u64| {
        let exp = c.expires("a").unwrap();
        assert_eq!(c.check("a", H1, now), Ok(()));
        exp
    };
    // Quên tài khoản xen vào giữa: không trả.
    let mut c = recover_codes();
    c.issue("a", H1, DAY0).unwrap();
    let exp = used(&mut c, DAY0 + 1);
    c.forget("a");
    assert_eq!(c.len(), 1, "dòng còn vì số đếm của ngày");
    c.restore("a", H1, exp);
    assert_eq!(c.expires("a"), None);
    assert_eq!(c.check("a", H1, DAY0 + 2), Err(RecoverError::CodeWrong));
    // Bỏ mã xen vào giữa: không trả.
    let mut c = recover_codes();
    c.issue("a", H1, DAY0).unwrap();
    let exp = used(&mut c, DAY0 + 1);
    c.drop_code("a");
    c.restore("a", H1, exp);
    assert_eq!(c.expires("a"), None);
    // Mã mới đã gửi rồi đã dùng xen vào giữa: mã cũ không sống lại; chỉ mã vừa dùng (đúng băm, đúng hạn) mới trả được.
    let mut c = recover_codes();
    c.issue("a", H1, DAY0).unwrap();
    let old = used(&mut c, DAY0 + 1);
    c.issue("a", H2, DAY0 + RESEND_MS).unwrap();
    let new = c.expires("a").unwrap();
    assert_eq!(c.check("a", H2, DAY0 + RESEND_MS), Ok(()));
    c.restore("a", H1, old);
    assert_eq!(c.expires("a"), None);
    c.restore("a", H2, old);
    assert_eq!(c.expires("a"), None);
    c.restore("a", H2, new);
    assert_eq!(c.expires("a"), Some(new));
    // Trả một lần: gọi lại sau khi mã đã dùng tiếp thì phải là lần dùng mới.
    assert_eq!(c.check("a", H2, DAY0 + RESEND_MS + 1), Ok(()));
    c.forget("a");
    c.restore("a", H2, new);
    assert_eq!(c.expires("a"), None);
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

/// 00:00 giờ Việt Nam của một ngày bất kỳ (17:00 UTC hôm trước).
const DAY0: u64 = 20_000 * DAY_MS - VN_OFFSET_MS;

fn recover_codes() -> Codes {
    let mut c = Codes::default();
    c.set_limits(CodeLimits::recover());
    c
}

#[test]
fn plain_limits_have_no_daily_cap_and_recover_limits_do() {
    let d = CodeLimits::default();
    assert_eq!((d.sends_per_day, d.wrong_per_day), (0, 0));
    let r = CodeLimits::recover();
    assert_eq!(
        (r.sends_per_day, r.wrong_per_day),
        (SENDS_PER_DAY, WRONG_PER_DAY)
    );
    assert_eq!(
        (r.ttl_ms, r.resend_ms, r.sends_per_hour, r.wrong_max),
        (d.ttl_ms, d.resend_ms, d.sends_per_hour, d.wrong_max)
    );
    // Không có giới hạn theo ngày (bảng mã xác minh Gmail): gửi bao nhiêu mã, sai bao nhiêu lần trong ngày cũng không khoá.
    let mut c = Codes::default();
    for i in 0..3 * u64::from(SENDS_PER_DAY) {
        let at = DAY0 + i * 13 * MINUTE_MS;
        assert_eq!(c.wait("a", at), None, "{i}");
        c.issue("a", H1, at).unwrap();
        for _ in 1..WRONG_MAX {
            assert_eq!(c.check("a", H2, at), Err(RecoverError::CodeWrong));
        }
    }
}

#[test]
fn an_account_gets_ten_codes_a_day_and_more_the_next_day() {
    let mut c = recover_codes();
    // 13 phút một mã: không chạm giới hạn 5 mã mỗi giờ.
    let at = |i: u64| DAY0 + i * 13 * MINUTE_MS;
    for i in 0..u64::from(SENDS_PER_DAY) {
        assert_eq!(c.wait("a", at(i)), None, "{i}");
        c.issue("a", H1, at(i)).unwrap();
    }
    let later = at(u64::from(SENDS_PER_DAY));
    assert_eq!(c.wait("a", later), None);
    assert_eq!(c.issue("a", H2, later), Err(RecoverError::DayLimit));
    // Mã thứ mười vẫn dùng được; tài khoản khác không bị ảnh hưởng.
    assert_eq!(c.check("a", H1, later), Ok(()));
    c.issue("b", H1, later).unwrap();
    // Cuối ngày vẫn hết lượt; 00:00 giờ Việt Nam hôm sau thì có lại.
    assert_eq!(
        c.issue("a", H2, DAY0 + DAY_MS - 1),
        Err(RecoverError::DayLimit)
    );
    c.issue("a", H2, DAY0 + DAY_MS).unwrap();
    assert_eq!(c.check("a", H2, DAY0 + DAY_MS), Ok(()));
}

#[test]
fn twenty_wrong_codes_in_a_day_lock_reset_until_the_next_day() {
    let mut c = recover_codes();
    let at = |i: u64| DAY0 + i * 13 * MINUTE_MS;
    // Bốn mã, mỗi mã sai 4 lần (chưa tới 5 lần của một mã): 16 lần sai.
    for i in 0..4 {
        c.issue("a", H1, at(i)).unwrap();
        for _ in 1..WRONG_MAX {
            assert_eq!(c.check("a", H2, at(i)), Err(RecoverError::CodeWrong));
        }
    }
    // Mã thứ năm: sai lần 17–19 còn là sai mã, lần 20 khoá cả ngày và bỏ mã.
    c.issue("a", H1, at(4)).unwrap();
    for _ in 0..3 {
        assert_eq!(c.check("a", H2, at(4)), Err(RecoverError::CodeWrong));
    }
    assert_eq!(c.check("a", H2, at(4)), Err(RecoverError::DayLimit));
    // Gõ đúng cũng không được nữa, không xin được mã mới, tới hết ngày.
    assert_eq!(c.check("a", H1, at(4)), Err(RecoverError::DayLimit));
    assert_eq!(c.expires("a"), None);
    assert_eq!(c.issue("a", H1, at(6)), Err(RecoverError::DayLimit));
    assert_eq!(
        c.check("a", H1, DAY0 + DAY_MS - 1),
        Err(RecoverError::DayLimit)
    );
    // Đổi mật khẩu (bỏ mã, bỏ lần gửi trong giờ) không cho thêm lượt của hôm đó.
    c.forget("a");
    assert_eq!(c.len(), 1);
    assert_eq!(c.issue("a", H1, at(7)), Err(RecoverError::DayLimit));
    // Hôm sau: đếm lại từ 0.
    c.issue("a", H1, DAY0 + DAY_MS).unwrap();
    assert_eq!(
        c.check("a", H2, DAY0 + DAY_MS),
        Err(RecoverError::CodeWrong)
    );
    assert_eq!(c.check("a", H1, DAY0 + DAY_MS), Ok(()));
    // Gõ sai lúc không có mã chờ không tính vào số lần của ngày.
    for _ in 0..2 * WRONG_PER_DAY {
        assert_eq!(
            c.check("a", H2, DAY0 + DAY_MS),
            Err(RecoverError::CodeWrong)
        );
    }
    c.issue("a", H2, DAY0 + DAY_MS + RESEND_MS).unwrap();
    assert_eq!(c.check("a", H2, DAY0 + DAY_MS + RESEND_MS), Ok(()));
}

#[test]
fn accounts_with_todays_counts_stay_in_a_full_table() {
    let mut c = recover_codes();
    for i in 0..CODES_MAX {
        c.issue(&format!("u{i}"), H1, DAY0).unwrap();
    }
    // Một giờ sau mã và lần gửi trong giờ đã hết, nhưng số đếm của hôm nay còn: không xoá ai để nhận tài khoản mới.
    assert_eq!(c.issue("new", H1, DAY0 + HOUR_MS), Err(RecoverError::Busy));
    // Sang ngày: dọn hết.
    c.issue("new", H1, DAY0 + DAY_MS).unwrap();
    assert_eq!(c.len(), 1);
    // Quên một tài khoản chưa có số đếm nào của hôm nay: xoá hẳn dòng.
    let mut plain = Codes::default();
    plain.issue("a", H1, 0).unwrap();
    plain.forget("a");
    plain.forget("nobody");
    assert!(plain.is_empty());
}

#[test]
fn providers_have_stable_codes_and_names() {
    for p in MailProvider::ALL {
        assert_eq!(MailProvider::from_code(p.code()), Some(p));
        assert_eq!(MailProvider::ALL[p.index()], p);
    }
    assert_eq!(MailProvider::Resend.code(), "resend");
    assert_eq!(MailProvider::Brevo.name(), "Brevo");
    assert_eq!(MailProvider::Mailtrap.code(), "mailtrap");
    assert_eq!(MailProvider::from_code("sendgrid"), None);
}

#[test]
fn mails_go_by_priority_rotate_within_a_level_and_a_failing_one_goes_last() {
    use MailProvider::{Brevo, Mailtrap, Resend};
    let none = |_: MailProvider| false;
    assert_eq!(send_order(&[], 3, none), vec![]);
    // Một dịch vụ: thư nào cũng qua nó, kể cả khi nó đang bị xếp sau.
    assert_eq!(send_order(&[(Brevo, 1)], 0, none), vec![Brevo]);
    assert_eq!(send_order(&[(Brevo, 4)], 7, |_| true), vec![Brevo]);
    // Cùng ưu tiên: thư chẵn bắt đầu từ Resend, thư lẻ từ Brevo; dịch vụ kia là đường dự phòng.
    let same = [(Resend, 1), (Brevo, 1)];
    assert_eq!(send_order(&same, 0, none), vec![Resend, Brevo]);
    assert_eq!(send_order(&same, 1, none), vec![Brevo, Resend]);
    assert_eq!(send_order(&same, 2, none), vec![Resend, Brevo]);
    // Khác ưu tiên: số nhỏ luôn trước, không xoay vòng; Mailtrap 1 trước Resend 2 trước Brevo 3.
    let ranked = [(Resend, 2), (Brevo, 3), (Mailtrap, 1)];
    for turn in 0..4 {
        assert_eq!(
            send_order(&ranked, turn, none),
            vec![Mailtrap, Resend, Brevo]
        );
    }
    // Hai bên cùng ưu tiên 1 chia nhau, bên ưu tiên 2 chỉ là dự phòng.
    let mixed = [(Resend, 1), (Brevo, 2), (Mailtrap, 1)];
    assert_eq!(send_order(&mixed, 0, none), vec![Resend, Mailtrap, Brevo]);
    assert_eq!(send_order(&mixed, 1, none), vec![Mailtrap, Resend, Brevo]);
    // Resend vừa lỗi: mọi thư thử bên khác trước, Resend vẫn còn đó làm dự phòng.
    let resend_down = |p: MailProvider| p == Resend;
    assert_eq!(send_order(&same, 0, resend_down), vec![Brevo, Resend]);
    assert_eq!(send_order(&same, 1, resend_down), vec![Brevo, Resend]);
    assert_eq!(
        send_order(&ranked, 0, |p| p == Mailtrap),
        vec![Resend, Brevo, Mailtrap]
    );
    // Mọi bên cùng lỗi: lại theo ưu tiên như thường.
    assert_eq!(send_order(&same, 1, |_| true), vec![Brevo, Resend]);
    assert_eq!(
        send_order(&ranked, 1, |_| true),
        vec![Mailtrap, Resend, Brevo]
    );
}

#[test]
fn priorities_and_send_limits_stay_in_range() {
    assert_eq!(check_priority(1), Ok(()));
    assert_eq!(check_priority(PRIORITY_MAX), Ok(()));
    assert_eq!(
        check_priority(0),
        Err(RecoverError::PriorityRange { max: PRIORITY_MAX })
    );
    assert_eq!(
        check_priority(PRIORITY_MAX + 1),
        Err(RecoverError::PriorityRange { max: PRIORITY_MAX })
    );
    assert_eq!(check_send_limit(0), Ok(()));
    assert_eq!(check_send_limit(SEND_LIMIT_MAX), Ok(()));
    assert_eq!(
        check_send_limit(SEND_LIMIT_MAX + 1),
        Err(RecoverError::SendLimitRange {
            max: SEND_LIMIT_MAX
        })
    );
}

#[test]
fn send_counts_reset_each_utc_day_and_month() {
    use crate::common::time::{DAY_MS, HOUR_MS};
    use MailProvider::{Brevo, Resend};
    // 2026-12-30 23:00 UTC (06:00 ngày 31 giờ Việt Nam).
    let dec30 = Date {
        year: 2026,
        month: 12,
        day: 30,
    }
    .days() as u64
        * DAY_MS;
    let now = dec30 + 23 * HOUR_MS;
    let mut c = SendCounts::default();
    c.add(Resend, now);
    c.add(Resend, now);
    c.add(Brevo, now);
    assert_eq!(c.sent(Resend, now), (2, 2));
    assert_eq!(c.sent(Brevo, now), (1, 1));
    assert_eq!(c.full(Resend, now, 2, 0), Some(LimitHit::Day));
    assert_eq!(c.full(Resend, now, 3, 2), Some(LimitHit::Month));
    assert_eq!(c.full(Resend, now, 3, 3), None);
    assert_eq!(c.full(Resend, now, 0, 0), None);
    // 7 giờ sáng giờ Việt Nam là ngày UTC mới: đếm ngày lại, đếm tháng giữ.
    let dec31 = dec30 + DAY_MS + HOUR_MS;
    assert_eq!(c.sent(Resend, dec31), (0, 2));
    c.add(Resend, dec31);
    assert_eq!(c.sent(Resend, dec31), (1, 3));
    // Sang tháng 1: đếm tháng cũng lại từ 0.
    let jan1 = dec31 + DAY_MS;
    assert_eq!(c.sent(Resend, jan1), (0, 0));
    assert_eq!(c.full(Resend, jan1, 1, 1), None);
}

#[test]
fn send_counts_load_only_the_current_month() {
    use crate::common::time::DAY_MS;
    use MailProvider::{Brevo, Mailtrap, Resend};
    let day = |y: i32, m: u32, d: u32| {
        Date {
            year: y,
            month: m,
            day: d,
        }
        .days()
    };
    let now = day(2026, 12, 26) as u64 * DAY_MS + 5_000;
    let mut c = SendCounts::load(
        now,
        [
            (Resend, day(2026, 12, 26), 7),
            (Resend, day(2026, 12, 1), 30),
            (Brevo, day(2026, 12, 25), 4),
            (Mailtrap, day(2026, 11, 30), 99),
        ],
    );
    assert_eq!(c.sent(Resend, now), (7, 37));
    assert_eq!(c.sent(Brevo, now), (0, 4));
    assert_eq!(c.sent(Mailtrap, now), (0, 0));
    assert_eq!(
        utc_month_start(utc_day(now)),
        Date {
            year: 2026,
            month: 12,
            day: 1
        }
    );
}

#[test]
fn the_sender_splits_into_name_and_address() {
    assert_eq!(
        split_from("Thập Nhị Sứ Quân <no-reply@thapnhisuquan.com>"),
        (Some("Thập Nhị Sứ Quân"), "no-reply@thapnhisuquan.com")
    );
    assert_eq!(
        split_from(" no-reply@thapnhisuquan.com "),
        (None, "no-reply@thapnhisuquan.com")
    );
}
