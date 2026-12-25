//! Đăng ký, đăng nhập: PBKDF2-SHA256 có muối, băm trong `spawn_blocking` (`docs/rules/accounts.md`).

pub mod remember;

use std::net::IpAddr;
use std::time::Instant;

use sha2::Sha256;
use subtle::ConstantTimeEq;
use tokio::sync::Semaphore;

use game_core::action::{CommonError, Msg};
use game_core::common::Date;
use game_core::model::Account;
use game_core::register_guard::GuardError;
use game_core::rules::{self, AccountError, Field, RegisterForm};
use game_storage::{Store, StoreError};

use crate::Shared;

/// Số vòng PBKDF2 cho tài khoản mới (tài khoản cũ giữ số vòng đã lưu).
pub const ITERATIONS: u32 = 60_000;

/// Kết quả của gói Register, Login: câu báo đã dịch khi lỗi (thân gói RegisterResult, LoginResult).
pub type AuthResult = Result<Account, String>;

fn hash(password: &str, salt: &[u8], iterations: u32) -> [u8; 32] {
    let mut out = [0u8; 32];
    pbkdf2::pbkdf2_hmac::<Sha256>(password.as_bytes(), salt, iterations, &mut out);
    out
}

/// Số vòng PBKDF2 của mã khoá đồ. Mã chỉ có 10.000 khả năng nên nhiều vòng cũng không cứu được khi lộ băm, mà băm chạy trong
/// transaction của nhân vật: giữ nhỏ. Chống dò là việc của `pin_lock` (chặn khi nhập sai).
const PIN_ITERATIONS: u32 = 2_000;

pub(crate) fn pin_hash(pin: &str, salt: &[u8; 16]) -> [u8; 32] {
    hash(pin, salt, PIN_ITERATIONS)
}

pub(crate) fn pin_salt() -> [u8; 16] {
    let mut salt = [0u8; 16];
    getrandom::fill(&mut salt).expect("hệ điều hành phải cấp được số ngẫu nhiên");
    salt
}

pub fn verify(a: &Account, password: &str) -> bool {
    hash(password, &a.salt, a.iterations).ct_eq(&a.hash).into()
}

async fn hashed<T: Send + 'static>(
    hashing: &Semaphore,
    f: impl FnOnce() -> T + Send + 'static,
) -> Result<T, CommonError> {
    let _permit = hashing
        .acquire()
        .await
        .map_err(|_| CommonError::ServerError)?;
    tokio::task::spawn_blocking(f)
        .await
        .map_err(|_| CommonError::ServerError)
}

fn backend(e: StoreError) -> CommonError {
    if let StoreError::Backend(detail) = &e {
        tracing::error!("lỗi database: {detail}");
    }
    CommonError::ServerError
}

/// Đăng ký không thành, chia loại để API web trả đúng mã HTTP (docs/rules/public-api.md); cổng game chỉ dùng câu báo
/// (dịch bằng `Msg`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum RegisterError {
    /// IP đã đăng ký đủ số lần trong khoảng (`GAME_REGISTERS_PER_IP`, docs/rules/limits.md):
    /// `AccountError::TooManyRegisters`.
    Limited,
    /// Ô `Field` sai luật, kèm lời báo như trong game.
    Form(Field, AccountError),
    /// Tên đã có người dùng: `AccountError::UsernameTaken`.
    Taken,
    /// Lỗi database hay băm: `CommonError::ServerError`.
    Server,
    /// Chống lập nick (`register_guard`): mã xác nhận thiếu, sai, hết hạn; IP, dải IP hay cả server đã lập đủ nick.
    Guard(GuardError),
}

impl Msg for RegisterError {
    fn key(&self) -> &'static str {
        match self {
            Self::Limited => AccountError::TooManyRegisters.key(),
            Self::Form(_, e) => e.key(),
            Self::Taken => AccountError::UsernameTaken.key(),
            Self::Server => CommonError::ServerError.key(),
            Self::Guard(e) => e.key(),
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Form(_, e) => e.args(),
            Self::Guard(e) => e.args(),
            Self::Limited | Self::Taken | Self::Server => Vec::new(),
        }
    }
}

/// Đăng ký, chỉ trả câu báo khi lỗi (không tính giới hạn theo IP, không ghi số liệu: xem `register_from`).
pub async fn register(
    store: &dyn Store,
    hashing: &Semaphore,
    form: RegisterForm,
    today: Date,
) -> AuthResult {
    register_checked(store, hashing, form, today, None)
        .await
        .map_err(|e| crate::text::tr(&e))
}

/// Kiểm form, kiểm trùng tên, băm mật khẩu (qua `hashing`), lưu tài khoản. `per_gmail`: số nick tối đa một hòm Gmail
/// (`verify::register_cap`); kiểm trước khi băm, rồi kiểm lại lúc lưu vì hai người có thể đăng ký cùng lúc.
pub async fn register_checked(
    store: &dyn Store,
    hashing: &Semaphore,
    form: RegisterForm,
    today: Date,
    per_gmail: Option<u32>,
) -> Result<Account, RegisterError> {
    let server = |_| RegisterError::Server;
    if let Some((field, e)) = rules::check_register_field(&form, today) {
        return Err(RegisterError::Form(field, e));
    }
    let username = rules::normalize_username(&form.username);
    if store
        .find_account(&username)
        .await
        .map_err(backend)
        .map_err(server)?
        .is_some()
    {
        return Err(RegisterError::Taken);
    }
    let email_used = || RegisterError::Form(rules::Field::Email, rules::AccountError::EmailUsed);
    let gmail = per_gmail.map(|max| (game_core::verify::gmail_key(&form.email), max));
    if let Some((key, max)) = &gmail {
        let used = store.registered_with(key, "").await.map_err(backend);
        if used.map_err(server)? >= u64::from(*max) {
            return Err(email_used());
        }
    }
    let mut salt = [0u8; 16];
    getrandom::fill(&mut salt).map_err(|_| RegisterError::Server)?;
    let password = form.password.clone();
    let digest = hashed(hashing, move || hash(&password, &salt, ITERATIONS))
        .await
        .map_err(server)?;
    let account = Account {
        username,
        full_name: rules::normalize_full_name(&form.full_name),
        birth_date: form.birth_date.trim().to_string(),
        email: game_core::rules::normalize_email(&form.email),
        salt,
        hash: digest,
        iterations: ITERATIONS,
        locked_until: None,
        lock_reason: None,
        clone: false,
        email_verified_at: None,
    };
    let saved = match &gmail {
        Some((key, max)) => store.register_account(account.clone(), key, *max).await,
        None => store.insert_account(account.clone()).await.map(|()| true),
    };
    match saved {
        Ok(true) => Ok(account),
        Ok(false) => Err(email_used()),
        Err(StoreError::UsernameTaken) => Err(RegisterError::Taken),
        Err(e) => Err(server(backend(e))),
    }
}

/// Đăng ký từ địa chỉ `ip`, dùng chung cho cổng game (Register) và API web (`crates/public`): giữ lượt đăng ký của IP
/// trước khi băm (`GAME_REGISTERS_PER_IP`, một bộ đếm cho cả hai đường), trả lượt khi không thành, thành công thì ghi
/// ngày đăng ký (`player_days.signup`). Không ghi ngày vào game: đó là việc của người gọi (cổng game ghi ngay vì đăng
/// ký xong là đã đăng nhập). Trước hết kiểm chống lập nick (`register_guard::check`), thành công thì ghi lần lập nick để
/// đếm.
pub async fn register_from(
    shared: &Shared,
    ip: IpAddr,
    form: RegisterForm,
    attempt: &crate::register_guard::Attempt,
) -> Result<Account, RegisterError> {
    // Chống lập nick (docs/rules/register-guard.md): giới hạn đếm trong database, mã xác nhận khi cần.
    crate::register_guard::check(shared, ip, attempt)
        .await
        .map_err(RegisterError::Guard)?;
    let Some(ticket) = shared.limits.reserve_register(ip, Instant::now()) else {
        return Err(RegisterError::Limited);
    };
    let result = register_checked(
        shared.store.as_ref(),
        &shared.hashing,
        form,
        (shared.today)(),
        crate::verify::register_cap(shared),
    )
    .await;
    match &result {
        Ok(a) => {
            drop(ticket);
            crate::register_guard::record(shared, ip).await;
            let day = (shared.today)().days();
            if let Err(e) = shared.store.mark_signup(&a.username, day).await {
                tracing::error!("không ghi được ngày đăng ký của {}: {e:?}", a.username);
            }
        }
        Err(_) => shared.limits.release_register(ticket),
    }
    result
}

/// Muối mới và băm của `password` (số vòng `ITERATIONS`), cho quản trị viên đặt lại mật khẩu (docs/rules/admin.md).
/// Không kiểm độ dài: người gọi kiểm bằng `rules::check_password`.
pub async fn new_password(
    hashing: &Semaphore,
    password: &str,
) -> Result<([u8; 16], [u8; 32], u32), CommonError> {
    let mut salt = [0u8; 16];
    getrandom::fill(&mut salt).map_err(|_| CommonError::ServerError)?;
    let p = password.to_string();
    let digest = hashed(hashing, move || hash(&p, &salt, ITERATIONS)).await?;
    Ok((salt, digest, ITERATIONS))
}

/// Lời báo khi tài khoản đang khoá (`docs/rules/admin.md#khoá-tài-khoản`), giờ Việt Nam.
pub fn locked(a: &Account) -> AccountError {
    let reason = a.lock_reason.as_deref().unwrap_or("").trim().to_string();
    match (a.locked_until, reason.is_empty()) {
        (Some(u64::MAX) | None, true) => AccountError::LockedForever,
        (Some(u64::MAX) | None, false) => AccountError::LockedForeverReason { reason },
        (Some(t), true) => AccountError::LockedUntil { until: vn_time(t) },
        (Some(t), false) => AccountError::LockedUntilReason {
            until: vn_time(t),
            reason,
        },
    }
}

/// `HH:mm dd/MM/yyyy` giờ Việt Nam (UTC+7).
pub fn vn_time(ms: u64) -> String {
    let secs = (ms / 1000) as i64 + 7 * 3600;
    let d = Date::from_days(secs.div_euclid(86_400));
    let t = secs.rem_euclid(86_400);
    format!(
        "{:02}:{:02} {:02}/{:02}/{:04}",
        t / 3600,
        t % 3600 / 60,
        d.day,
        d.month,
        d.year
    )
}

/// Đăng nhập không thành, chia loại để API web trả đúng mã HTTP (docs/rules/public-api.md); cổng game chỉ dùng câu báo
/// (dịch bằng `Msg`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum LoginError {
    /// Thiếu tên hay mật khẩu: `AccountError::EmptyLogin`.
    Empty,
    /// Không có tên này: câu và kết quả như `Wrong` (người chơi không phân biệt được), tách riêng để chặn dò mật khẩu
    /// chỉ đếm theo tài khoản có thật (docs/rules/register-guard.md#chặn-dò-mật-khẩu).
    NoAccount,
    /// Sai mật khẩu: `AccountError::WrongLogin`.
    Wrong,
    /// Đúng mật khẩu nhưng tài khoản đang khoá: lời của `locked`.
    Locked(AccountError),
    /// Lỗi database hay băm: `CommonError::ServerError`.
    Server,
}

impl LoginError {
    /// Loại kết quả của lịch sử đăng nhập.
    pub fn result(&self) -> game_core::history::LoginResult {
        use game_core::history::LoginResult as R;
        match self {
            Self::Empty => R::Empty,
            Self::NoAccount | Self::Wrong => R::Wrong,
            Self::Locked(_) => R::Locked,
            Self::Server => R::ServerError,
        }
    }
}

impl Msg for LoginError {
    fn key(&self) -> &'static str {
        match self {
            Self::Empty => AccountError::EmptyLogin.key(),
            Self::NoAccount | Self::Wrong => AccountError::WrongLogin.key(),
            Self::Locked(e) => e.key(),
            Self::Server => CommonError::ServerError.key(),
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Locked(e) => e.args(),
            Self::Empty | Self::NoAccount | Self::Wrong | Self::Server => Vec::new(),
        }
    }
}

/// `now` là ms Unix, để biết tài khoản còn khoá không.
pub async fn login(
    store: &dyn Store,
    hashing: &Semaphore,
    username: &str,
    password: &str,
    now: u64,
) -> AuthResult {
    login_checked(store, hashing, username, password, now)
        .await
        .map_err(|e| crate::text::tr(&e))
}

/// Như `login`, chia loại lỗi. Dùng chung cho gói Login của cổng game và `POST /api/v1/account/login`.
pub async fn login_checked(
    store: &dyn Store,
    hashing: &Semaphore,
    username: &str,
    password: &str,
    now: u64,
) -> Result<Account, LoginError> {
    let u = rules::normalize_username(username);
    if u.is_empty() || password.is_empty() {
        return Err(LoginError::Empty);
    }
    if rules::impossible_username(&u) {
        return Err(LoginError::NoAccount);
    }
    let found = store
        .find_account(&u)
        .await
        .map_err(backend)
        .map_err(|_| LoginError::Server)?;
    let Some(account) = found else {
        return Err(LoginError::NoAccount);
    };
    let (a, p) = (account.clone(), password.to_string());
    let ok = hashed(hashing, move || verify(&a, &p))
        .await
        .map_err(|_| LoginError::Server)?;
    if !ok {
        return Err(LoginError::Wrong);
    }
    if account.locked_at(now) {
        return Err(LoginError::Locked(locked(&account)));
    }
    Ok(account)
}

#[cfg(test)]
mod tests;
