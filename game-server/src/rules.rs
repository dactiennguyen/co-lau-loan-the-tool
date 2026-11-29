//! Luật đăng ký, cùng độ dài và câu báo lỗi với `games/Assets/Games/Core/Auth/AccountRules.cs`
//! (lấy từ form đăng ký trong game, bản 1.1.1). Đổi ở đây thì đổi cả bên C#.

use unicode_normalization::UnicodeNormalization;

pub const USERNAME_MIN: usize = 6;
pub const USERNAME_MAX: usize = 50;
pub const PASSWORD_MIN: usize = 6;
pub const PASSWORD_MAX: usize = 50;
pub const FULL_NAME_MIN: usize = 3;
pub const FULL_NAME_MAX: usize = 100;
pub const PHONE_MAX: usize = 15;
pub const BIRTH_YEARS: i32 = 100;

/// Các ô của form đăng ký. Ngày sinh dạng `yyyy-MM-dd`.
#[derive(Debug, Clone, Default)]
pub struct RegisterForm {
    pub username: String,
    pub password: String,
    pub confirm: String,
    pub full_name: String,
    pub birth_date: String,
    pub phone: String,
}

/// Năm, tháng, ngày.
#[derive(Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord)]
pub struct Date {
    pub year: i32,
    pub month: u32,
    pub day: u32,
}

impl Date {
    /// Hôm nay theo giờ UTC+7.
    pub fn today_vn() -> Date {
        let secs = std::time::SystemTime::now()
            .duration_since(std::time::UNIX_EPOCH)
            .map(|d| d.as_secs() as i64)
            .unwrap_or(0);
        Date::from_days((secs + 7 * 3600).div_euclid(86_400))
    }

    /// Ngày dương lịch từ số ngày kể từ 1970-01-01 (thuật toán civil_from_days của Howard Hinnant).
    pub fn from_days(z: i64) -> Date {
        let z = z + 719_468;
        let era = z.div_euclid(146_097);
        let doe = z - era * 146_097;
        let yoe = (doe - doe / 1460 + doe / 36_524 - doe / 146_096) / 365;
        let doy = doe - (365 * yoe + yoe / 4 - yoe / 100);
        let mp = (5 * doy + 2) / 153;
        let day = (doy - (153 * mp + 2) / 5 + 1) as u32;
        let month = if mp < 10 { mp + 3 } else { mp - 9 } as u32;
        let year = (yoe + era * 400 + if month <= 2 { 1 } else { 0 }) as i32;
        Date { year, month, day }
    }

    /// Đọc đúng dạng `yyyy-MM-dd` và kiểm ngày có thật (tháng 2 năm nhuận có 29 ngày).
    pub fn parse(s: &str) -> Option<Date> {
        let b = s.as_bytes();
        if b.len() != 10 || b[4] != b'-' || b[7] != b'-' {
            return None;
        }
        let num = |r: std::ops::Range<usize>| -> Option<u32> {
            let part = &s[r];
            if part.bytes().all(|c| c.is_ascii_digit()) {
                part.parse().ok()
            } else {
                None
            }
        };
        let (year, month, day) = (num(0..4)? as i32, num(5..7)?, num(8..10)?);
        if !(1..=12).contains(&month) || day < 1 || day > days_in_month(year, month) {
            return None;
        }
        Some(Date { year, month, day })
    }
}

pub fn days_in_month(year: i32, month: u32) -> u32 {
    match month {
        2 if (year % 4 == 0 && year % 100 != 0) || year % 400 == 0 => 29,
        2 => 28,
        4 | 6 | 9 | 11 => 30,
        _ => 31,
    }
}

pub fn normalize_username(u: &str) -> String {
    u.trim().to_lowercase()
}

/// Bỏ khoảng trắng hai đầu, gộp dấu cách liền nhau, đưa chữ có dấu về dạng dựng sẵn (NFC).
pub fn normalize_full_name(s: &str) -> String {
    let nfc: String = s.nfc().collect();
    nfc.split_whitespace().collect::<Vec<_>>().join(" ")
}

pub fn check_username(u: &str) -> Option<String> {
    let u = normalize_username(u);
    let n = u.chars().count();
    if !(USERNAME_MIN..=USERNAME_MAX).contains(&n) {
        return Some(format!(
            "Tên tài khoản từ {USERNAME_MIN} đến {USERNAME_MAX} ký tự!"
        ));
    }
    // Game chỉ kiểm độ dài; giới hạn ký tự là của project này.
    if !u
        .bytes()
        .all(|c| c.is_ascii_lowercase() || c.is_ascii_digit() || c == b'_')
    {
        return Some("Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!".into());
    }
    None
}

pub fn check_password(p: &str) -> Option<String> {
    // C# đếm theo UTF-16; với mật khẩu ASCII hai cách đếm như nhau.
    let n = p.encode_utf16().count();
    if !(PASSWORD_MIN..=PASSWORD_MAX).contains(&n) {
        return Some(format!(
            "Mật khẩu từ {PASSWORD_MIN} đến {PASSWORD_MAX} ký tự!"
        ));
    }
    None
}

pub fn check_confirm(p: &str, c: &str) -> Option<String> {
    (p != c).then(|| "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!".into())
}

pub fn check_full_name(s: &str) -> Option<String> {
    let n = normalize_full_name(s);
    let len = n.encode_utf16().count();
    if len == 0 {
        return Some("Vui lòng nhập họ và tên!".into());
    }
    if !(FULL_NAME_MIN..=FULL_NAME_MAX).contains(&len) {
        return Some(format!(
            "Họ và tên từ {FULL_NAME_MIN} đến {FULL_NAME_MAX} ký tự!"
        ));
    }
    None
}

pub fn check_birth_date(s: &str, today: Date) -> Option<String> {
    if s.trim().is_empty() {
        return Some("Vui lòng chọn ngày sinh!".into());
    }
    let Some(d) = Date::parse(s.trim()) else {
        return Some("Ngày sinh không hợp lệ!".into());
    };
    if d > today {
        return Some("Ngày sinh không được sau hôm nay!".into());
    }
    if d.year <= today.year - BIRTH_YEARS {
        return Some("Ngày sinh không hợp lệ!".into());
    }
    None
}

pub fn check_phone(s: &str) -> Option<String> {
    let p = s.trim();
    if p.is_empty() {
        return Some("Vui lòng nhập số điện thoại!".into());
    }
    if p.len() > PHONE_MAX {
        return Some(format!("Số điện thoại nhiều nhất {PHONE_MAX} chữ số!"));
    }
    if !p.bytes().all(|c| c.is_ascii_digit()) {
        return Some("Số điện thoại chỉ gồm chữ số!".into());
    }
    None
}

/// Lỗi đầu tiên theo thứ tự các ô trên form, như `AccountRules.CheckRegister`.
pub fn check_register(f: &RegisterForm, today: Date) -> Option<String> {
    check_username(&f.username)
        .or_else(|| check_password(&f.password))
        .or_else(|| check_confirm(&f.password, &f.confirm))
        .or_else(|| check_full_name(&f.full_name))
        .or_else(|| check_birth_date(&f.birth_date, today))
        .or_else(|| check_phone(&f.phone))
}

#[cfg(test)]
mod tests {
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
}
