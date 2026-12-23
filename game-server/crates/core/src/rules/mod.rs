//! Luật form đăng ký, giống `games/Assets/Games/Core/Auth/AccountRules.cs`: đổi thì đổi cả hai. Luật: docs/rules/accounts.md

mod messages;

use unicode_normalization::UnicodeNormalization;

use crate::common::Date;
pub use messages::{AccountError, AccountNotice, WebError};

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

pub fn normalize_username(u: &str) -> String {
    u.trim().to_lowercase()
}

/// Tên (đã chuẩn hoá) không thể là tên của tài khoản nào: dài hơn `USERNAME_MAX` hay có ký tự điều khiển. Gói Login,
/// LoginToken và JSON của web cho gửi chuỗi bất kỳ; tên như thế được trả lời "không có tài khoản" mà không hỏi database
/// (PostgreSQL không nhận byte 0 trong TEXT: câu truy vấn lỗi, thành "lỗi máy chủ" không ai đếm).
pub fn impossible_username(u: &str) -> bool {
    u.chars().count() > USERNAME_MAX || u.chars().any(char::is_control)
}

pub fn normalize_full_name(s: &str) -> String {
    let nfc: String = s.nfc().collect();
    nfc.split_whitespace().collect::<Vec<_>>().join(" ")
}

pub fn check_username(u: &str) -> Option<AccountError> {
    let u = normalize_username(u);
    let n = u.chars().count();
    if !(USERNAME_MIN..=USERNAME_MAX).contains(&n) {
        return Some(AccountError::UsernameLength);
    }
    if !u
        .bytes()
        .all(|c| c.is_ascii_lowercase() || c.is_ascii_digit() || c == b'_')
    {
        return Some(AccountError::UsernameChars);
    }
    None
}

pub fn check_password(p: &str) -> Option<AccountError> {
    // C# đếm theo UTF-16; với mật khẩu ASCII hai cách đếm như nhau.
    let n = p.encode_utf16().count();
    if !(PASSWORD_MIN..=PASSWORD_MAX).contains(&n) {
        return Some(AccountError::PasswordLength);
    }
    None
}

pub fn check_confirm(p: &str, c: &str) -> Option<AccountError> {
    (p != c).then_some(AccountError::ConfirmMismatch)
}

pub fn check_full_name(s: &str) -> Option<AccountError> {
    let n = normalize_full_name(s);
    let len = n.encode_utf16().count();
    if len == 0 {
        return Some(AccountError::FullNameEmpty);
    }
    if !(FULL_NAME_MIN..=FULL_NAME_MAX).contains(&len) {
        return Some(AccountError::FullNameLength);
    }
    None
}

pub fn check_birth_date(s: &str, today: Date) -> Option<AccountError> {
    if s.trim().is_empty() {
        return Some(AccountError::BirthDateEmpty);
    }
    let Some(d) = Date::parse(s.trim()) else {
        return Some(AccountError::BirthDateInvalid);
    };
    if d > today {
        return Some(AccountError::BirthDateFuture);
    }
    if d.year <= today.year - BIRTH_YEARS {
        return Some(AccountError::BirthDateInvalid);
    }
    None
}

/// Bỏ khoảng trắng hai đầu, chữ thường, như `AccountRules.NormalizeEmail`.
pub fn normalize_email(s: &str) -> String {
    s.trim().to_lowercase()
}

/// Chỉ nhận Gmail: phần trước `@gmail.com` dài 6–30, chỉ chữ thường không dấu, số và dấu chấm, không bắt đầu,
/// kết thúc bằng dấu chấm hay có hai dấu chấm liền nhau (như `AccountSpec.GmailLocalPattern`).
pub fn check_email(s: &str) -> Option<AccountError> {
    let e = normalize_email(s);
    if e.is_empty() {
        return Some(AccountError::EmailEmpty);
    }
    let Some(local) = e.strip_suffix(GMAIL_DOMAIN) else {
        return Some(AccountError::EmailNotGmail);
    };
    let ok = (GMAIL_LOCAL_MIN..=GMAIL_LOCAL_MAX).contains(&local.len())
        && local
            .bytes()
            .all(|c| c.is_ascii_lowercase() || c.is_ascii_digit() || c == b'.')
        && !local.starts_with('.')
        && !local.ends_with('.')
        && !local.contains("..");
    if !ok {
        return Some(AccountError::EmailInvalid);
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
pub fn check_register(f: &RegisterForm, today: Date) -> Option<AccountError> {
    check_register_field(f, today).map(|(_, m)| m)
}

/// Như `check_register`, kèm ô bị lỗi.
pub fn check_register_field(f: &RegisterForm, today: Date) -> Option<(Field, AccountError)> {
    let at = |field: Field| move |m: AccountError| (field, m);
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
