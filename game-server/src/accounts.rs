//! Tài khoản: băm mật khẩu PBKDF2-SHA256 có muối (như `LocalAuthService` bên Unity) và nơi lưu.
//! Bản đầu lưu trong bộ nhớ (mất khi tắt server); PostgreSQL thay vào sau qua trait `AccountStore`.

use std::collections::HashMap;
use std::sync::Mutex;

use sha2::Sha256;
use subtle::ConstantTimeEq;

use crate::rules::{self, Date, RegisterForm};

pub const ITERATIONS: u32 = 60_000;

#[derive(Debug, Clone)]
pub struct Account {
    pub username: String,
    pub full_name: String,
    pub birth_date: String,
    pub phone: String,
    pub salt: [u8; 16],
    pub hash: [u8; 32],
    pub iterations: u32,
}

pub trait AccountStore: Send + Sync {
    fn find(&self, username: &str) -> Option<Account>;
    /// Thêm nếu chưa có tên đó; trả false khi tên đã có người dùng (kiểm và thêm trong một bước).
    fn insert(&self, account: Account) -> bool;
}

#[derive(Default)]
pub struct MemoryStore {
    accounts: Mutex<HashMap<String, Account>>,
}

impl AccountStore for MemoryStore {
    fn find(&self, username: &str) -> Option<Account> {
        self.accounts.lock().unwrap().get(username).cloned()
    }
    fn insert(&self, account: Account) -> bool {
        let mut map = self.accounts.lock().unwrap();
        if map.contains_key(&account.username) {
            return false;
        }
        map.insert(account.username.clone(), account);
        true
    }
}

fn hash(password: &str, salt: &[u8], iterations: u32) -> [u8; 32] {
    let mut out = [0u8; 32];
    pbkdf2::pbkdf2_hmac::<Sha256>(password.as_bytes(), salt, iterations, &mut out);
    out
}

pub fn verify(a: &Account, password: &str) -> bool {
    hash(password, &a.salt, a.iterations).ct_eq(&a.hash).into()
}

/// Kết quả đăng ký/đăng nhập: tài khoản, hoặc câu báo lỗi cho người chơi.
pub type AuthResult = Result<Account, String>;

/// Đăng ký. Băm mật khẩu tốn ~vài chục ms nên server gọi hàm này trong `spawn_blocking`.
pub fn register(store: &dyn AccountStore, form: &RegisterForm, today: Date) -> AuthResult {
    if let Some(e) = rules::check_register(form, today) {
        return Err(e);
    }
    let username = rules::normalize_username(&form.username);
    if store.find(&username).is_some() {
        return Err("Tên tài khoản đã có người dùng".into());
    }
    let mut salt = [0u8; 16];
    getrandom::fill(&mut salt).map_err(|_| "Lỗi máy chủ, thử lại sau".to_string())?;
    let account = Account {
        username,
        full_name: rules::normalize_full_name(&form.full_name),
        birth_date: form.birth_date.trim().to_string(),
        phone: form.phone.trim().to_string(),
        salt,
        hash: hash(&form.password, &salt, ITERATIONS),
        iterations: ITERATIONS,
    };
    if !store.insert(account.clone()) {
        return Err("Tên tài khoản đã có người dùng".into());
    }
    Ok(account)
}

pub fn login(store: &dyn AccountStore, username: &str, password: &str) -> AuthResult {
    let u = rules::normalize_username(username);
    if u.is_empty() || password.is_empty() {
        return Err("Chưa nhập tài khoản và mật khẩu!".into());
    }
    match store.find(&u) {
        Some(a) if verify(&a, password) => Ok(a),
        _ => Err("Sai tên tài khoản hoặc mật khẩu".into()),
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    const TODAY: Date = Date {
        year: 2026,
        month: 11,
        day: 29,
    };

    fn form(u: &str) -> RegisterForm {
        RegisterForm {
            username: u.into(),
            password: "secret1".into(),
            confirm: "secret1".into(),
            full_name: "  Nguyễn   Văn An ".into(),
            birth_date: "2000-01-15".into(),
            phone: "0385123456".into(),
        }
    }

    #[test]
    fn register_then_login_with_the_right_password_only() {
        let store = MemoryStore::default();
        let a = register(&store, &form("Tester_01"), TODAY).unwrap();
        assert_eq!(a.username, "tester_01");
        assert_eq!(a.full_name, "Nguyễn Văn An");
        assert!(login(&store, "TESTER_01", "secret1").is_ok());
        assert_eq!(
            login(&store, "tester_01", "wrong!!").unwrap_err(),
            "Sai tên tài khoản hoặc mật khẩu"
        );
        assert_eq!(
            login(&store, "", "").unwrap_err(),
            "Chưa nhập tài khoản và mật khẩu!"
        );
    }

    #[test]
    fn the_same_username_cannot_register_twice() {
        let store = MemoryStore::default();
        assert!(register(&store, &form("abcdef"), TODAY).is_ok());
        assert_eq!(
            register(&store, &form("ABCDEF"), TODAY).unwrap_err(),
            "Tên tài khoản đã có người dùng"
        );
    }
}
