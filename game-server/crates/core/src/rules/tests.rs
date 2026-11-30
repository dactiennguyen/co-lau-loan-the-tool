use super::*;

const TODAY: Date = Date {
    year: 2026,
    month: 11,
    day: 29,
};

fn form(u: &str, p: &str, c: &str, name: &str, phone: &str) -> RegisterForm {
    RegisterForm {
        username: u.into(),
        password: p.into(),
        confirm: c.into(),
        full_name: name.into(),
        birth_date: "2000-01-15".into(),
        phone: phone.into(),
    }
}

/// Cùng các ca với `Bad_registrations_are_refused_with_the_game_message` bên C#.
#[test]
fn bad_registrations_get_the_game_message() {
    let cases = [
        (
            "abcde",
            "123456",
            "123456",
            "Nguyễn An",
            "0385123456",
            "Tên tài khoản từ 6 đến 50 ký tự!",
        ),
        (
            "có dấu ạ",
            "123456",
            "123456",
            "Nguyễn An",
            "0385123456",
            "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!",
        ),
        (
            "abcdef",
            "12345",
            "12345",
            "Nguyễn An",
            "0385123456",
            "Mật khẩu từ 6 đến 50 ký tự!",
        ),
        (
            "abcdef",
            "123456",
            "654321",
            "Nguyễn An",
            "0385123456",
            "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!",
        ),
        (
            "abcdef",
            "123456",
            "123456",
            "   ",
            "0385123456",
            "Vui lòng nhập họ và tên!",
        ),
        (
            "abcdef",
            "123456",
            "123456",
            "An",
            "0385123456",
            "Họ và tên từ 3 đến 100 ký tự!",
        ),
        (
            "abcdef",
            "123456",
            "123456",
            "Nguyễn An",
            "",
            "Vui lòng nhập số điện thoại!",
        ),
        (
            "abcdef",
            "123456",
            "123456",
            "Nguyễn An",
            "0385-123",
            "Số điện thoại chỉ gồm chữ số!",
        ),
    ];
    for (u, p, c, name, phone, msg) in cases {
        assert_eq!(
            check_register(&form(u, p, c, name, phone), TODAY).as_deref(),
            Some(msg),
            "{u}"
        );
    }
    assert_eq!(
        check_register(
            &form(
                "Tester_01",
                "secret1",
                "secret1",
                "Nguyễn Văn An",
                "0385123456"
            ),
            TODAY
        ),
        None
    );
}

#[test]
fn lengths_follow_the_game() {
    assert!(check_username(&"a".repeat(50)).is_none());
    assert!(check_username(&"a".repeat(51)).is_some());
    assert!(check_password(&"x".repeat(50)).is_none());
    assert!(check_password(&"x".repeat(51)).is_some());
    assert!(check_full_name("Lê Ý").is_none());
    assert!(check_full_name(&"a".repeat(101)).is_some());
    assert_eq!(normalize_full_name("  Nguyễn   Văn An "), "Nguyễn Văn An");
}

#[test]
fn birth_dates() {
    assert!(check_birth_date("2026-11-29", TODAY).is_none());
    assert!(check_birth_date("2026-11-30", TODAY).is_some());
    assert!(check_birth_date("1926-01-01", TODAY).is_some());
    assert!(check_birth_date("1927-01-01", TODAY).is_none());
    assert!(check_birth_date("2001-02-29", TODAY).is_some());
    assert!(check_birth_date("2000-02-29", TODAY).is_none());
    assert!(check_birth_date("2000-1-5", TODAY).is_some());
    assert!(check_birth_date("", TODAY).is_some());
}

#[test]
fn civil_dates_from_days() {
    assert_eq!(
        Date::from_days(0),
        Date {
            year: 1970,
            month: 1,
            day: 1
        }
    );
    assert_eq!(
        Date::from_days(20_786),
        Date {
            year: 2026,
            month: 11,
            day: 29
        }
    );
    assert_eq!(
        Date::from_days(11_016),
        Date {
            year: 2000,
            month: 2,
            day: 29
        }
    );
}
