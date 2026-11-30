//! Đăng ký, đăng nhập: PBKDF2-SHA256 có muối, băm trong `spawn_blocking` (`docs/rules/accounts.md`).

use sha2::Sha256;
use subtle::ConstantTimeEq;
use tokio::sync::Semaphore;

use game_core::model::Account;
use game_core::rules::{self, Date, RegisterForm};
use game_storage::{Store, StoreError};

/// Số vòng PBKDF2 cho tài khoản mới (tài khoản cũ giữ số vòng đã lưu).
pub const ITERATIONS: u32 = 60_000;
pub const SERVER_ERROR: &str = "Lỗi máy chủ, thử lại sau";
pub const USERNAME_TAKEN: &str = "Tên tài khoản đã có người dùng";
pub const WRONG_LOGIN: &str = "Sai tên tài khoản hoặc mật khẩu";

pub type AuthResult = Result<Account, String>;

fn hash(password: &str, salt: &[u8], iterations: u32) -> [u8; 32] {
    let mut out = [0u8; 32];
    pbkdf2::pbkdf2_hmac::<Sha256>(password.as_bytes(), salt, iterations, &mut out);
    out
}

pub fn verify(a: &Account, password: &str) -> bool {
    hash(password, &a.salt, a.iterations).ct_eq(&a.hash).into()
}

async fn hashed<T: Send + 'static>(
    hashing: &Semaphore,
    f: impl FnOnce() -> T + Send + 'static,
) -> Result<T, String> {
    let _permit = hashing
        .acquire()
        .await
        .map_err(|_| SERVER_ERROR.to_string())?;
    tokio::task::spawn_blocking(f)
        .await
        .map_err(|_| SERVER_ERROR.to_string())
}

fn backend(e: StoreError) -> String {
    if let StoreError::Backend(detail) = &e {
        eprintln!("lỗi database: {detail}");
    }
    SERVER_ERROR.to_string()
}

pub async fn register(
    store: &dyn Store,
    hashing: &Semaphore,
    form: RegisterForm,
    today: Date,
) -> AuthResult {
    if let Some(e) = rules::check_register(&form, today) {
        return Err(e);
    }
    let username = rules::normalize_username(&form.username);
    if store
        .find_account(&username)
        .await
        .map_err(backend)?
        .is_some()
    {
        return Err(USERNAME_TAKEN.into());
    }
    let mut salt = [0u8; 16];
    getrandom::fill(&mut salt).map_err(|_| SERVER_ERROR.to_string())?;
    let password = form.password.clone();
    let digest = hashed(hashing, move || hash(&password, &salt, ITERATIONS)).await?;
    let account = Account {
        username,
        full_name: rules::normalize_full_name(&form.full_name),
        birth_date: form.birth_date.trim().to_string(),
        phone: form.phone.trim().to_string(),
        salt,
        hash: digest,
        iterations: ITERATIONS,
    };
    match store.insert_account(account.clone()).await {
        Ok(()) => Ok(account),
        Err(StoreError::UsernameTaken) => Err(USERNAME_TAKEN.into()),
        Err(e) => Err(backend(e)),
    }
}

pub async fn login(
    store: &dyn Store,
    hashing: &Semaphore,
    username: &str,
    password: &str,
) -> AuthResult {
    let u = rules::normalize_username(username);
    if u.is_empty() || password.is_empty() {
        return Err("Chưa nhập tài khoản và mật khẩu!".into());
    }
    let Some(account) = store.find_account(&u).await.map_err(backend)? else {
        return Err(WRONG_LOGIN.into());
    };
    let (a, p) = (account.clone(), password.to_string());
    if hashed(hashing, move || verify(&a, &p)).await? {
        Ok(account)
    } else {
        Err(WRONG_LOGIN.into())
    }
}

#[cfg(test)]
mod tests;
