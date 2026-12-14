//! Xác minh Gmail (docs/rules/verify.md): giữ luật đang dùng và mã đã gửi, gửi mã tới Gmail, kiểm mã rồi ghi tài khoản
//! đã xác minh. Cổng đăng nhập (`handlers::auth`, `handlers::verify`) và trang quản trị gọi vào đây. Thư đi qua cấu hình
//! của `email` (Resend): phần đó tắt thì xác minh cũng thôi, không ai bị chặn vì không nhận được mã.

use std::net::IpAddr;
use std::sync::{Mutex, RwLock};
use std::time::Duration;

use game_core::action::Msg;
use game_core::model::Account;
use game_core::recover::{self, Codes, RecoverError, RecoverMail};
use game_core::rules::{self, AccountError};
use game_core::verify::{
    check_gmail, gmail_key, HourlySends, VerifyError, VerifyMail, VerifyRules,
};
use game_storage::{StoreError, VerifiedGmail, VerifySaved, VerifySettingsRow};

use crate::email::{code_hash, random_u32, Block, Letter, OutMail};
use crate::Shared;

/// Chờ Resend tối đa chừng này: client chỉ chờ trả lời 10 giây rồi tự ngắt. Quá thì báo lỗi, nhưng mã vẫn dùng được nếu
/// thư tới muộn.
const SEND_WAIT: Duration = Duration::from_secs(8);

/// Luật, mã đang chờ và số thư mỗi IP, mỗi hòm Gmail của cả server. Mã chỉ ở bộ nhớ: server khởi động lại thì gửi mã mới.
#[derive(Default)]
pub struct Verify {
    row: RwLock<Option<VerifySettingsRow>>,
    codes: Mutex<Codes>,
    ips: Mutex<HourlySends<IpAddr>>,
    /// Nhiều tài khoản chung một hòm (khi không giới hạn, hay lập từ trước) không dội thư vào hòm đó.
    boxes: Mutex<HourlySends<String>>,
}

impl Verify {
    fn codes(&self) -> std::sync::MutexGuard<'_, Codes> {
        self.codes.lock().unwrap_or_else(|e| e.into_inner())
    }

    fn set_row(&self, row: Option<VerifySettingsRow>) {
        let rules = row.as_ref().map(|r| r.rules.clone()).unwrap_or_default();
        self.codes().set_limits(rules.limits());
        *self.row.write().unwrap_or_else(|e| e.into_inner()) = row;
    }

    /// Dòng đã lưu; `None`: chưa cấu hình.
    pub fn row(&self) -> Option<VerifySettingsRow> {
        self.row.read().unwrap_or_else(|e| e.into_inner()).clone()
    }

    pub fn rules(&self) -> VerifyRules {
        self.row().map(|r| r.rules).unwrap_or_default()
    }

    /// Giây phải chờ tới lúc tài khoản xin được mã mới; 0: xin được ngay.
    pub fn wait(&self, username: &str, now: u64) -> u64 {
        self.codes().wait(username, now).unwrap_or(0)
    }

    /// Còn mã chưa dùng (đã gửi trước đó, kể cả ở kết nối khác).
    pub fn has_code(&self, username: &str, now: u64) -> bool {
        self.codes().expires(username).is_some_and(|t| now < t)
    }

    /// Bỏ mã đang chờ (quản trị viên vừa đổi dấu xác minh).
    pub fn forget(&self, username: &str) {
        self.codes().forget(username);
    }
}

/// Nạp luật đã lưu (lúc khởi động).
pub async fn load_settings(shared: &Shared) -> Result<(), StoreError> {
    let row = shared.store.verify_settings().await?;
    shared.verify.set_row(row);
    Ok(())
}

/// Đang hỏi xác minh: công tắc bật và phần Gửi email đang chạy.
pub fn active(shared: &Shared) -> bool {
    shared.verify.rules().enabled && shared.email.enabled()
}

/// Tài khoản phải được hỏi xác minh lúc đăng nhập. `None`: không hỏi; `Some(true)`: chưa xác minh thì không vào game.
pub fn needed(shared: &Shared, account: &Account) -> Option<bool> {
    (account.email_verified_at.is_none() && active(shared)).then(|| shared.verify.rules().required)
}

/// Lỗi khi lưu luật trên trang quản trị.
#[derive(Debug)]
pub enum SettingsError {
    Invalid(VerifyError),
    Store(StoreError),
}

/// Lưu luật rồi dùng ngay. Bật thì phần Gửi email phải đang chạy.
pub async fn set_settings(
    shared: &Shared,
    rules: VerifyRules,
    by: &str,
) -> Result<(), SettingsError> {
    rules.check().map_err(SettingsError::Invalid)?;
    if rules.enabled && !shared.email.enabled() {
        return Err(SettingsError::Invalid(VerifyError::EmailOff));
    }
    let row = VerifySettingsRow {
        rules,
        updated_at: (shared.clock)(),
        updated_by: by.to_string(),
    };
    shared
        .store
        .verify_settings_set(row.clone())
        .await
        .map_err(SettingsError::Store)?;
    shared.verify.set_row(Some(row));
    Ok(())
}

/// Lỗi báo cho người chơi trong hộp xác minh.
#[derive(Debug)]
pub enum Refused {
    Verify(VerifyError),
    /// Lỗi của mã: gửi lại quá sớm, sai, hết hạn, Resend từ chối.
    Code(RecoverError),
    Store(StoreError),
}

impl Refused {
    pub fn text(&self) -> String {
        match self {
            Self::Verify(e) => crate::text::tr(e),
            Self::Code(e) => crate::text::tr(e),
            Self::Store(_) => crate::text::tr(&game_core::action::CommonError::ServerError),
        }
    }
}

impl From<RecoverError> for Refused {
    fn from(e: RecoverError) -> Self {
        Self::Code(e)
    }
}

impl From<StoreError> for Refused {
    fn from(e: StoreError) -> Self {
        Self::Store(e)
    }
}

/// Băm của mã gắn với Gmail nhận mã: quản trị viên đổi Gmail sau khi gửi thì mã cũ không dùng được.
fn hash_for(email: &str, code: &str) -> [u8; 32] {
    code_hash(&format!("{email}\n{code}"))
}

async fn unverified(shared: &Shared, username: &str) -> Result<Account, Refused> {
    if !active(shared) {
        return Err(Refused::Verify(VerifyError::Off));
    }
    match shared.store.find_account(username).await? {
        Some(a) if a.email_verified_at.is_none() => Ok(a),
        Some(_) => Err(Refused::Verify(VerifyError::Off)),
        None => Err(Refused::Verify(VerifyError::LoginAgain)),
    }
}

/// Gmail cần xác minh: luôn là Gmail của tài khoản. Trong game không đổi được, chỉ quản trị viên đổi (`change_email`).
fn target(account: &Account) -> Result<String, Refused> {
    check_gmail(&account.email).map_err(|_| Refused::Verify(VerifyError::NoGmail))
}

/// Gmail của tài khoản đã che để gửi cho client; rỗng khi tài khoản cũ không có Gmail.
pub fn masked(account: &Account) -> String {
    check_gmail(&account.email).map_or_else(|_| String::new(), |e| recover::mask_email(&e))
}

/// Hòm `email` còn xác minh được cho `username` không (chỉ tính tài khoản đã xác minh).
async fn check_free(shared: &Shared, username: &str, email: &str) -> Result<(), Refused> {
    let max = shared.verify.rules().accounts_per_gmail;
    if max > 0
        && shared
            .store
            .verified_with(&gmail_key(email), username)
            .await?
            >= u64::from(max)
    {
        return Err(Refused::Verify(VerifyError::GmailUsed));
    }
    Ok(())
}

/// Thư mã xác minh.
pub fn code_mail(to: &str, username: &str, code: &str, minutes: u64) -> OutMail {
    let vi = |m: &dyn Msg| game_i18n::vi(m);
    OutMail::letter(
        to,
        Letter {
            subject: vi(&VerifyMail::Subject),
            preheader: vi(&RecoverMail::Preheader {
                code: code.to_string(),
                minutes,
            }),
            heading: vi(&VerifyMail::Heading),
            blocks: vec![
                Block::Text(vi(&RecoverMail::Greeting {
                    username: username.to_string(),
                })),
                Block::Text(vi(&VerifyMail::Intro)),
                Block::Code(code.to_string()),
                Block::Text(vi(&VerifyMail::Expires { minutes })),
                Block::Text(vi(&VerifyMail::Ignore)),
            ],
        },
    )
}

/// Gửi mã tới Gmail của tài khoản. Trả Gmail đã che. Lần gửi tính vào giới hạn cả khi Resend lỗi.
pub async fn send_code(
    shared: &Shared,
    username: &str,
    ip: Option<IpAddr>,
    now: u64,
) -> Result<String, Refused> {
    let account = unverified(shared, username).await?;
    let email = target(&account)?;
    check_free(shared, username, &email).await?;
    let rules = shared.verify.rules();
    let code = recover::new_code(random_u32);
    {
        // Xem đủ mọi mức rồi mới ghi: lần bị từ chối không trừ lượt của IP hay của hòm.
        let v = &shared.verify;
        let mut codes = v.codes();
        let mut ips = v.ips.lock().unwrap_or_else(|e| e.into_inner());
        let mut boxes = v.boxes.lock().unwrap_or_else(|e| e.into_inner());
        if let Some(secs) = codes.wait(username, now) {
            return Err(RecoverError::TooSoon { secs }.into());
        }
        let key = gmail_key(&email);
        let wait = boxes
            .wait(&key, rules.sends_per_hour, now)
            .max(ip.map_or(0, |ip| ips.wait(&ip, rules.sends_per_ip_hour, now)));
        if wait > 0 {
            return Err(Refused::Verify(VerifyError::TooManySends {
                minutes: wait.div_ceil(60),
            }));
        }
        if !boxes.room(&key, now) || ip.is_some_and(|ip| !ips.room(&ip, now)) {
            return Err(RecoverError::Busy.into());
        }
        codes.issue(username, hash_for(&email, &code), now)?;
        boxes.add(key, now);
        if let Some(ip) = ip {
            ips.add(ip, now);
        }
    }
    let mail = code_mail(&email, username, &code, rules.code_minutes);
    let sent = tokio::time::timeout(SEND_WAIT, shared.email.deliver(&mail))
        .await
        .unwrap_or_else(|_| Err("Resend trả lời quá chậm".into()));
    if let Err(e) = sent {
        tracing::warn!("[xác minh Gmail] không gửi được mã cho {username}: {e}");
        return Err(RecoverError::SendFailed.into());
    }
    tracing::info!("[xác minh Gmail] đã gửi mã cho {username}");
    Ok(recover::mask_email(&email))
}

/// Nhập mã: đúng thì ghi dấu đã xác minh. Lỗi database sau khi mã đã đúng thì trả mã lại để gõ lại được.
pub async fn confirm(shared: &Shared, username: &str, code: &str, now: u64) -> Result<(), Refused> {
    let account = unverified(shared, username).await?;
    let email = target(&account)?;
    let code = recover::normalize_code(code);
    if code.is_empty() {
        return Err(RecoverError::CodeEmpty.into());
    }
    let hash = hash_for(&email, &code);
    let expires = shared.verify.codes().expires(username);
    shared.verify.codes().check(username, hash, now)?;
    let saved = save(
        shared,
        username,
        &account.email,
        shared.verify.rules().accounts_per_gmail,
        now,
    )
    .await;
    let refused = match saved {
        Ok(VerifySaved::Done) => {
            tracing::info!("[xác minh Gmail] {username} đã xác minh");
            shared.verify.forget(username);
            return Ok(());
        }
        Ok(VerifySaved::KeyFull) => Refused::Verify(VerifyError::GmailUsed),
        Ok(VerifySaved::NoAccount) => Refused::Verify(VerifyError::LoginAgain),
        Err(e) => {
            tracing::error!("[xác minh Gmail] không ghi được {username}: {e:?}");
            if let Some(exp) = expires {
                shared.verify.codes().restore(username, hash, exp);
            }
            Refused::Store(e)
        }
    };
    Err(refused)
}

async fn save(
    shared: &Shared,
    username: &str,
    email: &str,
    per_key: u32,
    at: u64,
) -> Result<VerifySaved, StoreError> {
    let key = rules::check_email(email)
        .is_none()
        .then(|| gmail_key(email));
    let gmail = VerifiedGmail {
        email,
        key: key.as_deref(),
        per_key,
        at,
    };
    shared.store.set_verified(username, gmail).await
}

/// Quản trị viên đánh dấu đã (`true`) hay chưa xác minh: giữ Gmail đang có, không xét giới hạn mỗi hòm. Trả tài khoản
/// sau khi đổi; `None`: không có tài khoản.
pub async fn set_by_admin(
    shared: &Shared,
    username: &str,
    verified: bool,
    now: u64,
) -> Result<Option<Account>, StoreError> {
    let Some(a) = shared.store.find_account(username).await? else {
        return Ok(None);
    };
    if verified != a.email_verified_at.is_some() {
        if verified {
            save(shared, username, &a.email, 0, now).await?;
        } else {
            shared.store.clear_verified(username).await?;
        }
        shared.verify.forget(username);
    }
    shared.store.find_account(username).await
}

/// Lỗi khi quản trị viên đổi email.
#[derive(Debug)]
pub enum ChangeError {
    /// Gmail sai dạng, hay nick khác đang dùng.
    Email(AccountError),
    Store(StoreError),
}

impl From<StoreError> for ChangeError {
    fn from(e: StoreError) -> Self {
        Self::Store(e)
    }
}

/// Quản trị viên đổi Gmail của tài khoản (gõ sai lúc đăng ký, mất hòm cũ): dấu xác minh bỏ, mã đã gửi tới hòm cũ (xác minh
/// và đặt lại mật khẩu) hết dùng. Hòm mà nick khác đang dùng (đủ giới hạn) thì không nhận. Trả tài khoản sau khi đổi; `None`: không có tài khoản.
pub async fn change_email(
    shared: &Shared,
    username: &str,
    typed: &str,
) -> Result<Option<Account>, ChangeError> {
    let email = check_gmail(typed).map_err(ChangeError::Email)?;
    let max = shared.verify.rules().accounts_per_gmail;
    let others = shared
        .store
        .registered_with(&gmail_key(&email), username)
        .await?;
    if max > 0 && others >= u64::from(max) {
        return Err(ChangeError::Email(AccountError::EmailUsed));
    }
    if !shared.store.set_email(username, &email).await? {
        return Ok(None);
    }
    shared.verify.forget(username);
    shared.email.forget_codes(username);
    Ok(shared.store.find_account(username).await?)
}

/// Giới hạn số nick mỗi hòm Gmail lúc đăng ký; `None`: không giới hạn. Áp dụng cả khi xác minh đang tắt (chủ game 14/12: mỗi
/// nick một Gmail, không trùng), tính cả nick chưa xác minh, vì về sau người chơi không đổi được Gmail.
pub fn register_cap(shared: &Shared) -> Option<u32> {
    Some(shared.verify.rules().accounts_per_gmail).filter(|max| *max > 0)
}

/// Vừa đặt lại mật khẩu bằng mã gửi tới Gmail của tài khoản: người chơi có hòm đó, nên coi như đã xác minh (trừ khi hòm
/// đã đủ tài khoản). Lỗi chỉ ghi log, mật khẩu đã đổi xong.
pub async fn proved_by_reset(shared: &Shared, username: &str, now: u64) {
    let r = async {
        match shared.store.find_account(username).await? {
            Some(a) if a.email_verified_at.is_none() && rules::check_email(&a.email).is_none() => {
                let max = shared.verify.rules().accounts_per_gmail;
                save(shared, username, &a.email, max, now).await.map(|_| ())
            }
            _ => Ok(()),
        }
    }
    .await;
    if let Err(e) = r {
        tracing::error!(
            "[xác minh Gmail] không ghi được {username} sau khi đặt lại mật khẩu: {e:?}"
        );
    }
}

#[cfg(test)]
mod tests;
