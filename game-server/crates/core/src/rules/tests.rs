use super::*;
use crate::common::Date;
use AccountError as E;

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

/// Cùng các ca với `Bad_registrations_are_refused_with_the_game_message` bên C# (câu: `texts_unchanged_accounts` của
/// crate i18n).
#[test]
fn bad_registrations_get_the_game_message() {
    let cases = [
        (
            "abcde",
            "123456",
            "123456",
            "Nguyễn An",
            "nguyenvanan@gmail.com",
            E::UsernameLength,
        ),
        (
            "có dấu ạ",
            "123456",
            "123456",
            "Nguyễn An",
            "nguyenvanan@gmail.com",
            E::UsernameChars,
        ),
        (
            "abcdef",
            "12345",
            "12345",
            "Nguyễn An",
            "nguyenvanan@gmail.com",
            E::PasswordLength,
        ),
        (
            "abcdef",
            "123456",
            "654321",
            "Nguyễn An",
            "nguyenvanan@gmail.com",
            E::ConfirmMismatch,
        ),
        (
            "abcdef",
            "123456",
            "123456",
            "   ",
            "nguyenvanan@gmail.com",
            E::FullNameEmpty,
        ),
        (
            "abcdef",
            "123456",
            "123456",
            "An",
            "nguyenvanan@gmail.com",
            E::FullNameLength,
        ),
        ("abcdef", "123456", "123456", "Nguyễn An", "", E::EmailEmpty),
        (
            "abcdef",
            "123456",
            "123456",
            "Nguyễn An",
            "0385123456",
            E::EmailNotGmail,
        ),
    ];
    for (u, p, c, name, email, msg) in cases {
        assert_eq!(
            check_register(&form(u, p, c, name, email), TODAY),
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
    for (e, msg) in [
        ("nguyenvanan@yahoo.com", E::EmailNotGmail),
        ("nguyenvanan@googlemail.com", E::EmailNotGmail),
        ("an@gmail.com", E::EmailInvalid),
        ("nguyen..an@gmail.com", E::EmailInvalid),
        (".nguyenan@gmail.com", E::EmailInvalid),
        ("nguyenan.@gmail.com", E::EmailInvalid),
        ("nguyen_an@gmail.com", E::EmailInvalid),
        ("nguyen an@gmail.com", E::EmailInvalid),
        ("nguyenan\n@gmail.com", E::EmailInvalid),
    ] {
        assert_eq!(check_email(e), Some(msg), "{e:?}");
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

/// Tên không thể là tài khoản (`impossible_username`): quá dài hay có ký tự điều khiển. Mọi tên `check_username` nhận
/// đều không rơi vào đây.
#[test]
fn a_name_no_account_can_have_is_recognised_without_a_lookup() {
    let longest = "a".repeat(USERNAME_MAX);
    for ok in ["", "an", "tester_01", "tên có dấu", longest.as_str()] {
        assert!(!impossible_username(ok), "{ok}");
    }
    assert!(check_username(&longest).is_none());
    let too_long = "a".repeat(USERNAME_MAX + 1);
    for bad in ["an\0", "\0", "a\tb", "a\nb", "a\u{7f}b", too_long.as_str()] {
        assert!(impossible_username(bad), "{bad:?}");
    }
    // Đếm theo ký tự, không theo byte.
    assert!(!impossible_username(&"ế".repeat(USERNAME_MAX)));
    assert!(impossible_username(&"ế".repeat(USERNAME_MAX + 1)));
}
