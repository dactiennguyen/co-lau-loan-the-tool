//! Luật form đăng ký, giống `games/Assets/Games/Core/Auth/AccountRules.cs`: đổi thì đổi cả hai. Luật: docs/rules/accounts.md

use unicode_normalization::UnicodeNormalization;

pub const USERNAME_MIN: usize = 6;
pub const USERNAME_MAX: usize = 50;
pub const PASSWORD_MIN: usize = 6;
pub const PASSWORD_MAX: usize = 50;
pub const FULL_NAME_MIN: usize = 3;
pub const FULL_NAME_MAX: usize = 100;
pub const GMAIL_DOMAIN: &str = "@gmail.com";
pub const GMAIL_LOCAL_MIN: usize = 6;
pub const GMAIL_LOCAL_MAX: usize = 30;
pub const BIRTH_YEARS: i32 = 100;

/// Ngày sinh dạng `yyyy-MM-dd`.
#[derive(Debug, Clone, Default)]
pub struct RegisterForm {
    pub username: String,
    pub password: String,
    pub confirm: String,
    pub full_name: String,
    pub birth_date: String,
    /// Chỉ nhận Gmail; lưu dạng `normalize_email`.
    pub email: String,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord)]
pub struct Date {
    pub year: i32,
    pub month: u32,
    pub day: u32,
}

impl Date {
    pub fn today_vn() -> Date {
        let secs = std::time::SystemTime::now()
            .duration_since(std::time::UNIX_EPOCH)
            .map(|d| d.as_secs() as i64)
            .unwrap_or(0);
        Date::from_days((secs + 7 * 3600).div_euclid(86_400))
    }

    /// Thuật toán civil_from_days của Howard Hinnant.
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

    /// Số ngày kể từ 1970-01-01 (ngược của `from_days`; days_from_civil của Howard Hinnant).
    pub fn days(self) -> i64 {
        let y = self.year as i64 - if self.month <= 2 { 1 } else { 0 };
        let era = y.div_euclid(400);
        let yoe = y - era * 400;
        let m = self.month as i64;
        let doy = (153 * (if m > 2 { m - 3 } else { m + 9 }) + 2) / 5 + self.day as i64 - 1;
        let doe = yoe * 365 + yoe / 4 - yoe / 100 + doy;
        era * 146_097 + doe - 719_468
    }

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

/// Bỏ khoảng trắng hai đầu, chữ thường, như `AccountRules.NormalizeEmail`.
pub fn normalize_email(s: &str) -> String {
    s.trim().to_lowercase()
}

/// Chỉ nhận Gmail: phần trước `@gmail.com` dài 6–30, chỉ chữ thường không dấu, số và dấu chấm, không bắt đầu,
/// kết thúc bằng dấu chấm hay có hai dấu chấm liền nhau (như `AccountSpec.GmailLocalPattern`).
pub fn check_email(s: &str) -> Option<String> {
    let e = normalize_email(s);
    if e.is_empty() {
        return Some("Vui lòng nhập email!".into());
    }
    let Some(local) = e.strip_suffix(GMAIL_DOMAIN) else {
        return Some("Chỉ nhận email Gmail (đuôi @gmail.com)!".into());
    };
    let ok = (GMAIL_LOCAL_MIN..=GMAIL_LOCAL_MAX).contains(&local.len())
        && local
            .bytes()
            .all(|c| c.is_ascii_lowercase() || c.is_ascii_digit() || c == b'.')
        && !local.starts_with('.')
        && !local.ends_with('.')
        && !local.contains("..");
    if !ok {
        return Some("Địa chỉ Gmail không hợp lệ!".into());
    }
    None
}

/// Ô của form đăng ký, để trang web báo lỗi dưới đúng ô (docs/rules/public-api.md).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Field {
    Username,
    Password,
    Confirm,
    FullName,
    Birthday,
    Email,
}

impl Field {
    /// Tên trường trong thân JSON của `POST /api/v1/account/register`.
    pub fn key(self) -> &'static str {
        match self {
            Field::Username => "username",
            Field::Password => "password",
            Field::Confirm => "confirm",
            Field::FullName => "fullName",
            Field::Birthday => "birthday",
            Field::Email => "email",
        }
    }
}

/// Lỗi đầu tiên theo thứ tự các ô trên form, như `AccountRules.CheckRegister`.
pub fn check_register(f: &RegisterForm, today: Date) -> Option<String> {
    check_register_field(f, today).map(|(_, m)| m)
}

/// Như `check_register`, kèm ô bị lỗi.
pub fn check_register_field(f: &RegisterForm, today: Date) -> Option<(Field, String)> {
    let at = |field: Field| move |m: String| (field, m);
    check_username(&f.username)
        .map(at(Field::Username))
        .or_else(|| check_password(&f.password).map(at(Field::Password)))
        .or_else(|| check_confirm(&f.password, &f.confirm).map(at(Field::Confirm)))
        .or_else(|| check_full_name(&f.full_name).map(at(Field::FullName)))
        .or_else(|| check_birth_date(&f.birth_date, today).map(at(Field::Birthday)))
        .or_else(|| check_email(&f.email).map(at(Field::Email)))
}

#[cfg(test)]
mod tests;
