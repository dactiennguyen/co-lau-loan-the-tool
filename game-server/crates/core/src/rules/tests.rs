use super::*;

const TODAY: Date = Date {
    year: 2026,
    month: 11,
    day: 29,
};

fn form(u: &str, p: &str, c: &str, name: &str, email: &str) -> RegisterForm {
    RegisterForm {
        username: u.into(),
        password: p.into(),
        confirm: c.into(),
        full_name: name.into(),
        birth_date: "2000-01-15".into(),
        email: email.into(),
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
            "nguyenvanan@gmail.com",
            "Tên tài khoản từ 6 đến 50 ký tự!",
        ),
        (
            "có dấu ạ",
            "123456",
            "123456",
            "Nguyễn An",
            "nguyenvanan@gmail.com",
            "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!",
        ),
        (
            "abcdef",
            "12345",
            "12345",
            "Nguyễn An",
            "nguyenvanan@gmail.com",
            "Mật khẩu từ 6 đến 50 ký tự!",
        ),
        (
            "abcdef",
            "123456",
            "654321",
            "Nguyễn An",
            "nguyenvanan@gmail.com",
            "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!",
        ),
        (
            "abcdef",
            "123456",
            "123456",
            "   ",
            "nguyenvanan@gmail.com",
            "Vui lòng nhập họ và tên!",
        ),
        (
            "abcdef",
            "123456",
            "123456",
            "An",
            "nguyenvanan@gmail.com",
            "Họ và tên từ 3 đến 100 ký tự!",
        ),
        (
            "abcdef",
            "123456",
            "123456",
            "Nguyễn An",
            "",
            "Vui lòng nhập email!",
        ),
        (
            "abcdef",
            "123456",
            "123456",
            "Nguyễn An",
            "0385123456",
            "Chỉ nhận email Gmail (đuôi @gmail.com)!",
        ),
    ];
    for (u, p, c, name, email, msg) in cases {
        assert_eq!(
            check_register(&form(u, p, c, name, email), TODAY).as_deref(),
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
                "nguyenvanan@gmail.com"
            ),
            TODAY
        ),
        None
    );
}

/// Cùng các ca Gmail với `AuthTests` bên C#.
#[test]
fn only_gmail_addresses() {
    let gmail = "Chỉ nhận email Gmail (đuôi @gmail.com)!";
    let bad = "Địa chỉ Gmail không hợp lệ!";
    for (e, msg) in [
        ("nguyenvanan@yahoo.com", gmail),
        ("nguyenvanan@googlemail.com", gmail),
        ("an@gmail.com", bad),
        ("nguyen..an@gmail.com", bad),
        (".nguyenan@gmail.com", bad),
        ("nguyenan.@gmail.com", bad),
        ("nguyen_an@gmail.com", bad),
        ("nguyen an@gmail.com", bad),
        ("nguyenan\n@gmail.com", bad),
    ] {
        assert_eq!(check_email(e).as_deref(), Some(msg), "{e:?}");
    }
    for e in [
        "nguyenvanan@gmail.com",
        "  Nguyen.Van.An@GMAIL.com ",
        "an123456@gmail.com",
    ] {
        assert_eq!(check_email(e), None, "{e}");
    }
    assert_eq!(
        normalize_email("  Nguyen.An99@Gmail.COM "),
        "nguyen.an99@gmail.com"
    );
    assert!(check_email(&format!("{}@gmail.com", "a".repeat(30))).is_none());
    assert!(check_email(&format!("{}@gmail.com", "a".repeat(31))).is_some());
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

/// Ô bị lỗi đi kèm câu báo, theo thứ tự các ô (trang web hiện dưới đúng ô).
#[test]
fn the_first_bad_field_comes_with_its_message() {
    let ok = || RegisterForm {
        username: "tester_01".into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        email: "nguyenvanan@gmail.com".into(),
    };
    type Case = (fn(&mut RegisterForm), Field, &'static str);
    let cases: [Case; 6] = [
        (|f| f.username = "ab".into(), Field::Username, "username"),
        (|f| f.password = "123".into(), Field::Password, "password"),
        (|f| f.confirm = "khac123".into(), Field::Confirm, "confirm"),
        (|f| f.full_name = " ".into(), Field::FullName, "fullName"),
        (
            |f| f.birth_date = "2030-01-01".into(),
            Field::Birthday,
            "birthday",
        ),
        (|f| f.email = "a@yahoo.com".into(), Field::Email, "email"),
    ];
    for (bad, field, key) in cases {
        let mut f = ok();
        bad(&mut f);
        let (got, msg) = check_register_field(&f, TODAY).expect("có lỗi");
        assert_eq!((got, got.key()), (field, key));
        assert_eq!(check_register(&f, TODAY), Some(msg));
    }
    // Hai ô cùng sai: báo ô đứng trước.
    let mut f = ok();
    f.email = String::new();
    f.username = String::new();
    assert_eq!(check_register_field(&f, TODAY).unwrap().0, Field::Username);
    assert_eq!(check_register_field(&ok(), TODAY), None);
}
