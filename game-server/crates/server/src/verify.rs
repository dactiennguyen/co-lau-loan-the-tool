//! Xác minh Gmail (docs/rules/verify.md): giữ luật đang dùng và mã đã gửi, gửi mã tới Gmail, kiểm mã rồi ghi tài khoản
//! đã xác minh; người chơi đổi Gmail trên web (mã gửi tới Gmail mới, và tới Gmail cũ khi Gmail cũ đã xác minh).
//! Cổng đăng nhập (`handlers::auth`, `handlers::verify`), API web (`game_public`) và trang quản trị gọi vào đây. Thư đi
//! qua cấu hình của `email` (Resend):
//! phần đó tắt thì xác minh cũng thôi, không ai bị chặn vì không nhận được mã.

use std::net::IpAddr;
use std::sync::{Mutex, RwLock};
use std::time::Duration;

use game_core::action::Msg;
use game_core::model::Account;
use game_core::pin_lock::{PinLockError, PinLockMail};
use game_core::recover::{self, Codes, RecoverError, RecoverMail};
use game_core::rules::{self, AccountError};
use game_core::verify::{
    change_wait_hours, check_gmail, gmail_key, HourlySends, VerifyError, VerifyMail, VerifyRules,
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
    /// Mã đổi Gmail trên web, riêng với mã xác minh (cùng giới hạn): xin đổi không làm mất mã xác minh đã gửi.
    change: Mutex<Codes>,
    /// Mã xác nhận đổi Gmail gửi tới Gmail cũ đã xác minh (cùng giới hạn): người biết mật khẩu mà không có hòm cũ thì không
    /// đổi được Gmail, nên không chiếm được đường Quên mật khẩu.
    change_old: Mutex<Codes>,
    /// Mã đặt lại mã khoá đồ, gửi tới Gmail đã xác minh (docs/rules/pin-lock.md#quên-mã).
    pin: Mutex<Codes>,
    ips: Mutex<HourlySends<IpAddr>>,
    /// Nhiều tài khoản chung một hòm (khi không giới hạn, hay lập từ trước) không dội thư vào hòm đó.
    boxes: Mutex<HourlySends<String>>,
}

impl Verify {
    fn codes(&self) -> std::sync::MutexGuard<'_, Codes> {
        self.codes.lock().unwrap_or_else(|e| e.into_inner())
    }

    fn change_codes(&self) -> std::sync::MutexGuard<'_, Codes> {
        self.change.lock().unwrap_or_else(|e| e.into_inner())
    }

    fn change_old_codes(&self) -> std::sync::MutexGuard<'_, Codes> {
        self.change_old.lock().unwrap_or_else(|e| e.into_inner())
    }

    fn pin_codes(&self) -> std::sync::MutexGuard<'_, Codes> {
        self.pin.lock().unwrap_or_else(|e| e.into_inner())
    }

    fn set_row(&self, row: Option<VerifySettingsRow>) {
        let rules = row.as_ref().map(|r| r.rules.clone()).unwrap_or_default();
        self.codes().set_limits(rules.limits());
        self.change_codes().set_limits(rules.limits());
        self.change_old_codes().set_limits(rules.limits());
        self.pin_codes().set_limits(rules.limits());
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

    /// Như `wait`, cho mã đặt lại mã khoá đồ.
    pub fn pin_wait(&self, username: &str, now: u64) -> u64 {
        self.pin_codes().wait(username, now).unwrap_or(0)
    }

    /// Còn mã chưa dùng (đã gửi trước đó, kể cả ở kết nối khác).
    pub fn has_code(&self, username: &str, now: u64) -> bool {
        self.codes().expires(username).is_some_and(|t| now < t)
    }

    /// Bỏ mã đang chờ (quản trị viên vừa đổi dấu xác minh hay Gmail), cả mã đổi Gmail.
    pub fn forget(&self, username: &str) {
        self.codes().forget(username);
        self.change_codes().forget(username);
        self.change_old_codes().forget(username);
        self.pin_codes().forget(username);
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

/// IP để đếm thư của một lần xin mã trong game; loopback không tính, như các giới hạn khác (docs/rules/limits.md).
pub(crate) fn counted_ip(shared: &Shared, peer: std::net::SocketAddr) -> Option<IpAddr> {
    Some(peer.ip().to_canonical())
        .filter(|ip| !ip.is_loopback() || shared.limits.limits.limit_loopback)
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

/// Lỗi báo cho người chơi trong hộp xác minh, hay ở trang Tài khoản trên web.
#[derive(Debug)]
pub enum Refused {
    Verify(VerifyError),
    /// Đổi Gmail trên web: Gmail mới sai dạng, hay nick khác đang dùng (lỗi của ô Gmail).
    Email(AccountError),
    /// Đặt lại mã khoá đồ: Gmail chưa xác minh, chưa gửi được thư.
    PinLock(PinLockError),
    /// Lỗi của mã: gửi lại quá sớm, sai, hết hạn, Resend từ chối.
    Code(RecoverError),
    /// Đổi Gmail trên web: lỗi của mã gửi tới Gmail cũ (trống, sai, hết hạn; lỗi của ô mã Gmail cũ).
    OldCode(RecoverError),
    Store(StoreError),
}

impl Refused {
    pub fn text(&self) -> String {
        match self {
            Self::Verify(e) => crate::text::tr(e),
            Self::PinLock(e) => crate::text::tr(e),
            Self::Email(e) => crate::text::tr(e),
            Self::Code(e) | Self::OldCode(e) => crate::text::tr(e),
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

impl From<VerifyError> for Refused {
    fn from(e: VerifyError) -> Self {
        Self::Verify(e)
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

/// Gmail cần xác minh: luôn là Gmail của tài khoản. Trong game không đổi được; người chơi đổi trên web (`send_change_code`),
/// quản trị viên đổi ở trang quản trị (`change_email`).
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
    let code = issue(shared, &shared.verify.codes, username, &email, ip, now)?;
    let mail = code_mail(&email, username, &code, shared.verify.rules().code_minutes);
    if let Err(e) = deliver(shared, &mail).await {
        tracing::warn!("[xác minh Gmail] không gửi được mã cho {username}: {e}");
        return Err(RecoverError::SendFailed.into());
    }
    tracing::info!("[xác minh Gmail] đã gửi mã cho {username}");
    Ok(recover::mask_email(&email))
}

/// Cấp mã mới cho `username` trong bảng `table`, gửi tới hòm `email`. Xem đủ mọi mức rồi mới ghi: lần bị từ chối không trừ
/// lượt của IP hay của hòm. Hòm và IP đếm chung cho thư xác minh và thư đổi Gmail.
fn issue(
    shared: &Shared,
    table: &Mutex<Codes>,
    username: &str,
    email: &str,
    ip: Option<IpAddr>,
    now: u64,
) -> Result<String, Refused> {
    let rules = shared.verify.rules();
    let code = recover::new_code(random_u32);
    let v = &shared.verify;
    let mut codes = table.lock().unwrap_or_else(|e| e.into_inner());
    let mut ips = v.ips.lock().unwrap_or_else(|e| e.into_inner());
    let mut boxes = v.boxes.lock().unwrap_or_else(|e| e.into_inner());
    if let Some(secs) = codes.wait(username, now) {
        return Err(RecoverError::TooSoon { secs }.into());
    }
    let key = gmail_key(email);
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
    codes.issue(username, hash_for(email, &code), now)?;
    boxes.add(key, now);
    if let Some(ip) = ip {
        ips.add(ip, now);
    }
    Ok(code)
}

/// Gửi thư, chờ các dịch vụ gửi thư tối đa `SEND_WAIT` (tính cả lúc chuyển sang dịch vụ thứ hai).
async fn deliver(shared: &Shared, mail: &OutMail) -> Result<(), String> {
    tokio::time::timeout(SEND_WAIT, shared.email.deliver(mail, (shared.clock)()))
        .await
        .unwrap_or_else(|_| Err("dịch vụ gửi thư trả lời quá chậm".into()))
        .map(|_| ())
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

/// Thư mã đổi Gmail, gửi tới Gmail mới.
pub fn change_mail(to: &str, username: &str, code: &str, minutes: u64) -> OutMail {
    let vi = |m: &dyn Msg| game_i18n::vi(m);
    OutMail::letter(
        to,
        Letter {
            subject: vi(&VerifyMail::ChangeSubject),
            preheader: vi(&RecoverMail::Preheader {
                code: code.to_string(),
                minutes,
            }),
            heading: vi(&VerifyMail::ChangeHeading),
            blocks: vec![
                Block::Text(vi(&RecoverMail::Greeting {
                    username: username.to_string(),
                })),
                Block::Text(vi(&VerifyMail::ChangeIntro)),
                Block::Code(code.to_string()),
                Block::Text(vi(&VerifyMail::ChangeExpires { minutes })),
                Block::Text(vi(&VerifyMail::ChangeIgnore)),
            ],
        },
    )
}

/// Thư mã xác nhận đổi Gmail, gửi tới Gmail cũ đã xác minh. `new_email`: Gmail mới (thư ghi bản đã che).
pub fn change_old_mail(
    to: &str,
    username: &str,
    new_email: &str,
    code: &str,
    minutes: u64,
) -> OutMail {
    let vi = |m: &dyn Msg| game_i18n::vi(m);
    OutMail::letter(
        to,
        Letter {
            subject: vi(&VerifyMail::ChangeOldSubject),
            preheader: vi(&RecoverMail::Preheader {
                code: code.to_string(),
                minutes,
            }),
            heading: vi(&VerifyMail::ChangeOldHeading),
            blocks: vec![
                Block::Text(vi(&RecoverMail::Greeting {
                    username: username.to_string(),
                })),
                Block::Text(vi(&VerifyMail::ChangeOldIntro {
                    email: recover::mask_email(new_email),
                })),
                Block::Code(code.to_string()),
                Block::Text(vi(&VerifyMail::ChangeExpires { minutes })),
                Block::Text(vi(&VerifyMail::ChangeOldIgnore)),
            ],
        },
    )
}

/// Thư báo Gmail đã đổi, gửi tới Gmail cũ: người bị chiếm nick biết ngay.
pub fn changed_mail(to: &str, username: &str, new_email: &str) -> OutMail {
    let vi = |m: &dyn Msg| game_i18n::vi(m);
    let body = vi(&VerifyMail::ChangedBody {
        email: recover::mask_email(new_email),
    });
    OutMail::letter(
        to,
        Letter {
            subject: vi(&VerifyMail::ChangedSubject),
            preheader: body.clone(),
            heading: vi(&VerifyMail::ChangedHeading),
            blocks: vec![
                Block::Text(vi(&RecoverMail::Greeting {
                    username: username.to_string(),
                })),
                Block::Text(body),
                Block::Text(vi(&VerifyMail::ChangedHelp)),
            ],
        },
    )
}

/// Đổi Gmail trên web được không lúc này (Gửi email đang chạy). Không xét công tắc xác minh: mã đổi chứng minh người chơi
/// có hòm mới.
pub fn change_on(shared: &Shared) -> bool {
    shared.email.enabled()
}

/// Gmail mới gõ trên web, đã kiểm: đúng dạng, khác hòm đang dùng, chưa nick nào khác dùng đủ giới hạn.
async fn new_gmail(shared: &Shared, account: &Account, typed: &str) -> Result<String, Refused> {
    let email = check_gmail(typed).map_err(Refused::Email)?;
    if gmail_key(&email) == gmail_key(&account.email) {
        return Err(VerifyError::SameGmail.into());
    }
    let max = shared.verify.rules().accounts_per_gmail;
    if max > 0
        && shared
            .store
            .registered_with(&gmail_key(&email), &account.username)
            .await?
            >= u64::from(max)
    {
        return Err(Refused::Email(AccountError::EmailUsed));
    }
    Ok(email)
}

/// Gmail cũ phải xác nhận việc đổi: tài khoản đã xác minh Gmail (đúng dạng) thì cần thêm mã gửi tới Gmail đó. Tài khoản
/// chưa xác minh thì không: Gmail cũ chưa chắc là của người chơi.
pub fn old_gmail(account: &Account) -> Option<String> {
    account
        .email_verified_at
        .and_then(|_| check_gmail(&account.email).ok())
}

/// Đã gửi mã đổi Gmail: Gmail mới đã che, và Gmail cũ đã che khi cũng gửi mã tới đó (`old_gmail`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ChangeSent {
    pub email: String,
    pub old_email: Option<String>,
}

fn check_change(shared: &Shared, account: &Account, now: u64) -> Result<(), Refused> {
    if !change_on(shared) {
        return Err(VerifyError::ChangeOff.into());
    }
    match change_wait_hours(account.email_verified_at, now) {
        0 => Ok(()),
        hours => Err(VerifyError::ChangeTooSoon { hours }.into()),
    }
}

/// Người chơi xin đổi Gmail trên web (mật khẩu đã kiểm ở biên): gửi mã tới Gmail mới, và tới Gmail cũ khi Gmail cũ đã xác
/// minh (`old_gmail`). Giới hạn gửi như mã xác minh; hòm và IP đếm chung (hai thư là hai lần).
pub async fn send_change_code(
    shared: &Shared,
    account: &Account,
    typed: &str,
    ip: Option<IpAddr>,
    now: u64,
) -> Result<ChangeSent, Refused> {
    check_change(shared, account, now)?;
    let email = new_gmail(shared, account, typed).await?;
    let user = &account.username;
    let minutes = shared.verify.rules().code_minutes;
    let code = issue(shared, &shared.verify.change, user, &email, ip, now)?;
    let mut mails = vec![change_mail(&email, user, &code, minutes)];
    let old = old_gmail(account);
    if let Some(old) = &old {
        match issue(shared, &shared.verify.change_old, user, old, ip, now) {
            Ok(old_code) => mails.push(change_old_mail(old, user, &email, &old_code, minutes)),
            Err(e) => {
                // Không gửi được mã cho Gmail cũ: mã Gmail mới vừa cấp cũng bỏ, để hai mã luôn đi cùng nhau. Giữ các
                // lần gửi (không `forget`): chờ gửi lại và số lần gửi mỗi giờ vẫn tính.
                shared.verify.change_codes().drop_code(user);
                return Err(e);
            }
        }
    }
    for mail in &mails {
        if let Err(e) = deliver(shared, mail).await {
            tracing::warn!("[đổi Gmail] không gửi được mã cho {user}: {e}");
            return Err(RecoverError::SendFailed.into());
        }
    }
    tracing::info!(
        "[đổi Gmail] đã gửi mã cho {user}{}",
        if old.is_some() {
            " (cả Gmail cũ)"
        } else {
            ""
        }
    );
    Ok(ChangeSent {
        email: recover::mask_email(&email),
        old_email: old.as_deref().map(recover::mask_email),
    })
}

/// Nhập mã đổi Gmail (và mã gửi tới Gmail cũ, `old_code`, khi Gmail cũ đã xác minh): đúng thì đổi sang Gmail mới và coi như
/// đã xác minh (người chơi vừa chứng minh có hòm đó). Mã xác minh, mã Quên mật khẩu đã gửi tới hòm cũ hết dùng; Gmail cũ
/// nhận thư báo. Trả tài khoản sau khi đổi.
pub async fn confirm_change(
    shared: &Shared,
    username: &str,
    typed: &str,
    code: &str,
    old_code: &str,
    now: u64,
) -> Result<Account, Refused> {
    let Some(account) = shared.store.find_account(username).await? else {
        return Err(VerifyError::LoginAgain.into());
    };
    check_change(shared, &account, now)?;
    let email = new_gmail(shared, &account, typed).await?;
    let code = recover::normalize_code(code);
    if code.is_empty() {
        return Err(RecoverError::CodeEmpty.into());
    }
    let old = old_gmail(&account);
    let old_code = recover::normalize_code(old_code);
    if old.is_some() && old_code.is_empty() {
        return Err(Refused::OldCode(RecoverError::CodeEmpty));
    }
    let hash = hash_for(&email, &code);
    let expires = shared.verify.change_codes().expires(username);
    shared.verify.change_codes().check(username, hash, now)?;
    if let Some(old) = &old {
        let checked =
            shared
                .verify
                .change_old_codes()
                .check(username, hash_for(old, &old_code), now);
        if let Err(e) = checked {
            // Mã Gmail mới đã đúng: trả lại để người chơi chỉ phải gõ lại mã Gmail cũ.
            if let Some(expires) = expires {
                shared
                    .verify
                    .change_codes()
                    .restore(username, hash, expires);
            }
            return Err(Refused::OldCode(e));
        }
    }
    // Mã đã dùng: lỗi database từ đây thì người chơi xin mã mới (hiếm, đổi Gmail không vội).
    if !shared.store.set_email(username, &email).await? {
        return Err(VerifyError::LoginAgain.into());
    }
    // Số nick của hòm đã kiểm ở `new_gmail` (tính cả nick chưa xác minh), không xét lại.
    if let Err(e) = save(shared, username, &email, 0, now).await {
        tracing::error!(
            "[đổi Gmail] {username} đã đổi Gmail nhưng không ghi được dấu xác minh: {e:?}"
        );
    }
    shared.verify.forget(username);
    shared.email.forget_codes(username);
    tracing::info!("[đổi Gmail] {username} đã đổi Gmail");
    if let Ok(old) = check_gmail(&account.email) {
        if let Err(e) = deliver(shared, &changed_mail(&old, username, &email)).await {
            tracing::warn!("[đổi Gmail] không gửi được thư báo tới Gmail cũ của {username}: {e}");
        }
    }
    match shared.store.find_account(username).await? {
        Some(a) => Ok(a),
        None => Err(VerifyError::LoginAgain.into()),
    }
}

/// Gmail nhận mã đặt lại mã khoá đồ: chỉ Gmail đã xác minh. Gmail chưa xác minh có thể là của người khác, nên không dùng.
pub fn pin_gmail(shared: &Shared, account: &Account) -> Result<String, PinLockError> {
    let email = old_gmail(account).ok_or(PinLockError::NoGmail)?;
    if shared.email.enabled() {
        Ok(email)
    } else {
        Err(PinLockError::EmailOff)
    }
}

/// Thư mã đặt lại mã khoá đồ của nhân vật `character`.
pub fn pin_mail(to: &str, username: &str, character: &str, code: &str, minutes: u64) -> OutMail {
    let vi = |m: &dyn Msg| game_i18n::vi(m);
    OutMail::letter(
        to,
        Letter {
            subject: vi(&PinLockMail::Subject),
            preheader: vi(&RecoverMail::Preheader {
                code: code.to_string(),
                minutes,
            }),
            heading: vi(&PinLockMail::Heading),
            blocks: vec![
                Block::Text(vi(&RecoverMail::Greeting {
                    username: username.to_string(),
                })),
                Block::Text(vi(&PinLockMail::Intro {
                    character: character.to_string(),
                })),
                Block::Code(code.to_string()),
                Block::Text(vi(&PinLockMail::Expires { minutes })),
                Block::Text(vi(&PinLockMail::Ignore)),
            ],
        },
    )
}

/// Quên mã khoá đồ: gửi mã tới Gmail đã xác minh. Giới hạn gửi như mã xác minh; hòm và IP đếm chung. Trả Gmail đã che.
pub async fn send_pin_code(
    shared: &Shared,
    account: &Account,
    character: &str,
    ip: Option<IpAddr>,
    now: u64,
) -> Result<String, Refused> {
    let email = pin_gmail(shared, account).map_err(Refused::PinLock)?;
    let user = &account.username;
    let code = issue(shared, &shared.verify.pin, user, &email, ip, now)?;
    let minutes = shared.verify.rules().code_minutes;
    if let Err(e) = deliver(shared, &pin_mail(&email, user, character, &code, minutes)).await {
        tracing::warn!("[mã khoá đồ] không gửi được mã cho {user}: {e}");
        return Err(RecoverError::SendFailed.into());
    }
    tracing::info!("[mã khoá đồ] đã gửi mã cho {user}");
    Ok(recover::mask_email(&email))
}

/// Kiểm mã đặt lại mã khoá đồ; đúng thì mã hết dùng.
pub fn check_pin_code(
    shared: &Shared,
    account: &Account,
    code: &str,
    now: u64,
) -> Result<(), Refused> {
    let email = pin_gmail(shared, account).map_err(Refused::PinLock)?;
    let code = recover::normalize_code(code);
    if code.is_empty() {
        return Err(RecoverError::CodeEmpty.into());
    }
    shared
        .verify
        .pin_codes()
        .check(&account.username, hash_for(&email, &code), now)?;
    Ok(())
}

/// Giới hạn số nick mỗi hòm Gmail lúc đăng ký; `None`: không giới hạn. Áp dụng cả khi xác minh đang tắt (chủ game 14/12: mỗi
/// nick một Gmail, không trùng), tính cả nick chưa xác minh, vì Gmail chỉ đổi được bằng mã gửi tới hòm mới (web) hay nhờ
/// quản trị viên.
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
