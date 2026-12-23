//! Gửi email qua Resend và Quên mật khẩu (docs/rules/recover.md). Cấu hình (công tắc, key Resend, địa chỉ gửi) đặt trên
//! trang quản trị, lưu một dòng `email_settings`, dùng ngay khi đổi. Luật mã, hạn, giới hạn gửi lại: `core::recover`.
//! API công khai (`crates/public`) gọi `ask_code` và `reset`; trang quản trị gọi `set_settings` và `send_test`.

use std::net::IpAddr;
use std::sync::{Arc, Mutex, RwLock};
use std::time::Duration;

use game_core::action::Msg;
use game_core::common::time::{HOUR_MS, MINUTE_MS, SECOND_MS};
use game_core::recover::{self, CodeLimits, Codes, RecoverError, RecoverMail};
use game_core::register_guard::ip_key;
use game_core::rules::{self, AccountError};
use game_core::verify::HourlySends;
use game_storage::{BoxFuture, EmailSettingsRow, StoreError};

use crate::Shared;

/// Địa chỉ API gửi thư của Resend (https://resend.com/docs/api-reference/emails/send-email).
pub const RESEND_URL: &str = "https://api.resend.com/emails";
/// Chờ Resend trả lời tối đa chừng này.
pub const SEND_TIMEOUT: Duration = Duration::from_secs(15);

/// Một thư gửi đi.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct OutMail {
    pub to: String,
    pub subject: String,
    pub text: String,
    pub html: String,
}

/// Khung HTML chung của mọi thư: `{{subject}}`, `{{preheader}}`, `{{brand}}`, `{{heading}}`, `{{content}}`, `{{footer}}`.
const MAIL_HTML: &str = include_str!("email/mail.html");

/// Một khối trong thân thư.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Block {
    /// Một đoạn chữ; `\n` là xuống dòng.
    Text(String),
    /// Mã to trong ô nổi bật.
    Code(String),
}

/// Nội dung một thư, dùng cho cả bản HTML lẫn bản chữ thường.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Letter {
    pub subject: String,
    /// Dòng hộp thư hiện ngay sau tiêu đề (ẩn trong thư).
    pub preheader: String,
    pub heading: String,
    pub blocks: Vec<Block>,
}

impl OutMail {
    /// Dựng thư theo khung `mail.html`; mọi chữ đều thoát ký tự HTML. Bản chữ thường là các khối cách một dòng trống,
    /// rồi tên game và dòng cuối thư.
    pub fn letter(to: &str, letter: Letter) -> Self {
        let brand = game_i18n::vi(&RecoverMail::Brand);
        let footer = game_i18n::vi(&RecoverMail::Footer);
        let mut text: Vec<String> = letter
            .blocks
            .iter()
            .map(|b| match b {
                Block::Text(s) | Block::Code(s) => s.clone(),
            })
            .collect();
        text.push(format!("{brand}\n{footer}"));
        let content: String = letter.blocks.iter().map(block_html).collect();
        let html = fill(
            MAIL_HTML,
            &[
                ("subject", &escape(&letter.subject)),
                ("preheader", &escape(&letter.preheader)),
                ("brand", &escape(&brand)),
                ("heading", &escape(&letter.heading)),
                ("content", &content),
                ("footer", &escape(&footer)),
            ],
        );
        Self {
            to: to.to_string(),
            subject: letter.subject,
            text: text.join("\n\n"),
            html,
        }
    }
}

fn block_html(b: &Block) -> String {
    match b {
        Block::Text(s) => format!(
            "<p style=\"margin:0 0 16px;\">{}</p>\n",
            escape(s).replace('\n', "<br>\n")
        ),
        Block::Code(code) => format!(
            "<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" \
             style=\"margin:4px 0 20px;\"><tr><td align=\"center\" bgcolor=\"#fff6dc\" style=\"background-color:#fff6dc;\
             border:2px dashed #f5b942;border-radius:12px;padding:16px 8px 16px 18px;\
             font-family:'Courier New',Courier,monospace;font-size:34px;line-height:40px;font-weight:bold;\
             letter-spacing:10px;color:#1b1530;\">{}</td></tr></table>\n",
            escape(code)
        ),
    }
}

/// Thay `{{tên}}` trong khung bằng giá trị, một lượt từ trái sang phải (chữ đã thay không bị thay tiếp). Tên lạ giữ nguyên.
fn fill(template: &str, vars: &[(&str, &str)]) -> String {
    let mut out = String::with_capacity(template.len() + 2048);
    let mut rest = template;
    while let Some(i) = rest.find("{{") {
        out.push_str(&rest[..i]);
        let after = &rest[i + 2..];
        let hit = after.find("}}").and_then(|j| {
            vars.iter()
                .find(|(k, _)| *k == &after[..j])
                .map(|(_, v)| (j, *v))
        });
        match hit {
            Some((j, v)) => {
                out.push_str(v);
                rest = &after[j + 2..];
            }
            None => {
                out.push_str("{{");
                rest = after;
            }
        }
    }
    out.push_str(rest);
    out
}

fn escape(s: &str) -> String {
    s.replace('&', "&amp;")
        .replace('<', "&lt;")
        .replace('>', "&gt;")
        .replace('"', "&quot;")
        .replace('\'', "&#39;")
}

/// Cách gửi thư: Resend thật, hay bản giả trong test.
pub trait MailSender: Send + Sync {
    /// `Err`: mã HTTP và câu Resend trả (hay lỗi mạng), nguyên văn: ghi log, và trang quản trị hiện khi gửi thư thử
    /// (`details.resend`); không gửi cho người chơi.
    fn send<'a>(
        &'a self,
        api_key: &'a str,
        from: &'a str,
        mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>>;
}

/// Gửi qua API HTTP của Resend.
pub struct Resend {
    client: reqwest::Client,
}

impl Default for Resend {
    fn default() -> Self {
        Self {
            client: reqwest::Client::builder()
                .timeout(SEND_TIMEOUT)
                .build()
                .unwrap_or_default(),
        }
    }
}

impl MailSender for Resend {
    fn send<'a>(
        &'a self,
        api_key: &'a str,
        from: &'a str,
        mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>> {
        Box::pin(async move {
            let body = serde_json::json!({
                "from": from,
                "to": [mail.to],
                "subject": mail.subject,
                "text": mail.text,
                "html": mail.html,
            });
            let res = self
                .client
                .post(RESEND_URL)
                .bearer_auth(api_key)
                .json(&body)
                .send()
                .await
                .map_err(|e| e.to_string())?;
            let status = res.status();
            if status.is_success() {
                return Ok(());
            }
            let text = res.text().await.unwrap_or_default();
            let text: String = text.chars().take(300).collect();
            Err(format!("{status} {text}"))
        })
    }
}

/// Cấu hình đang dùng, để trang quản trị hiện (không có key gốc).
#[derive(Debug, Clone, PartialEq, Eq, Default)]
pub struct EmailStatus {
    pub enabled: bool,
    pub sender: String,
    pub has_key: bool,
    /// Vài ký tự cuối của key.
    pub key_hint: Option<String>,
    pub updated_at: Option<u64>,
    pub updated_by: Option<String>,
}

/// Key đổi thế nào khi lưu trên trang quản trị.
#[derive(Clone, PartialEq, Eq)]
pub enum KeyChange {
    Keep,
    Clear,
    Set(String),
}

/// Cấu hình, mã đặt lại và cách gửi của cả server.
pub struct Email {
    settings: RwLock<Option<EmailSettingsRow>>,
    codes: Mutex<Codes>,
    /// Lần xin mã đặt lại trong giờ qua theo IP (`ip_key`), tên nào cũng tính (`recover::SENDS_PER_IP_HOUR`).
    ip_asks: Mutex<HourlySends<IpAddr>>,
    sender: RwLock<Arc<dyn MailSender>>,
}

impl Default for Email {
    fn default() -> Self {
        let mut codes = Codes::default();
        codes.set_limits(CodeLimits::recover());
        Self {
            settings: RwLock::new(None),
            codes: Mutex::new(codes),
            ip_asks: Mutex::default(),
            sender: RwLock::new(Arc::new(Resend::default())),
        }
    }
}

impl Email {
    /// Đổi cách gửi (test dùng bản giả).
    pub fn set_sender(&self, sender: Arc<dyn MailSender>) {
        *self.sender.write().unwrap_or_else(|e| e.into_inner()) = sender;
    }

    fn sender(&self) -> Arc<dyn MailSender> {
        self.sender
            .read()
            .unwrap_or_else(|e| e.into_inner())
            .clone()
    }

    fn row(&self) -> Option<EmailSettingsRow> {
        self.settings
            .read()
            .unwrap_or_else(|e| e.into_inner())
            .clone()
    }

    fn set_row(&self, row: Option<EmailSettingsRow>) {
        *self.settings.write().unwrap_or_else(|e| e.into_inner()) = row;
    }

    fn codes(&self) -> std::sync::MutexGuard<'_, Codes> {
        self.codes.lock().unwrap_or_else(|e| e.into_inner())
    }

    /// Bỏ mã đang chờ và các lần gửi của tài khoản: mật khẩu vừa được đổi (quản trị viên đặt lại, hay người chơi đổi
    /// trên web), mã gửi trước đó hết dùng.
    pub fn forget_codes(&self, username: &str) {
        self.codes().forget(username);
    }

    pub fn status(&self) -> EmailStatus {
        match self.row() {
            None => EmailStatus::default(),
            Some(r) => EmailStatus {
                enabled: r.enabled,
                has_key: !r.api_key.is_empty(),
                key_hint: (!r.api_key.is_empty()).then(|| recover::api_key_hint(&r.api_key)),
                sender: r.sender,
                updated_at: Some(r.updated_at),
                updated_by: Some(r.updated_by),
            },
        }
    }

    /// Key và địa chỉ gửi khi có đủ (không xét công tắc).
    fn credentials(&self) -> Option<(String, String)> {
        self.row()
            .filter(|r| !r.api_key.is_empty() && recover::check_from(&r.sender).is_ok())
            .map(|r| (r.api_key, r.sender))
    }

    /// Gửi một thư bằng cấu hình đang lưu. `Err`: lời Resend trả, chỉ để ghi log.
    pub(crate) async fn deliver(&self, mail: &OutMail) -> Result<(), String> {
        let Some((key, from)) = self.credentials() else {
            return Err("chưa có key hay địa chỉ gửi".into());
        };
        self.sender().send(&key, &from, mail).await
    }

    /// Gửi thư đang bật (Quên mật khẩu; xác minh Gmail cũng cần): công tắc bật và có đủ key, địa chỉ gửi.
    pub fn enabled(&self) -> bool {
        self.row().is_some_and(|r| r.enabled) && self.credentials().is_some()
    }
}

/// Nạp cấu hình đã lưu (lúc khởi động).
pub async fn load_settings(shared: &Shared) -> Result<(), StoreError> {
    let row = shared.store.email_settings().await?;
    shared.email.set_row(row);
    Ok(())
}

/// Lỗi khi lưu cấu hình trên trang quản trị.
#[derive(Debug)]
pub enum SettingsError {
    Invalid(RecoverError),
    Store(StoreError),
}

impl From<StoreError> for SettingsError {
    fn from(e: StoreError) -> Self {
        Self::Store(e)
    }
}

/// Lưu cấu hình trên trang quản trị rồi dùng ngay. Bật thì phải có key và địa chỉ gửi đúng.
pub async fn set_settings(
    shared: &Shared,
    enabled: bool,
    sender: &str,
    key: KeyChange,
    by: &str,
) -> Result<EmailStatus, SettingsError> {
    let sender = sender.trim().to_string();
    if !sender.is_empty() || enabled {
        recover::check_from(&sender).map_err(SettingsError::Invalid)?;
    }
    let old_key = shared.email.row().map(|r| r.api_key).unwrap_or_default();
    let api_key = match key {
        KeyChange::Keep => old_key,
        KeyChange::Clear => String::new(),
        KeyChange::Set(k) => {
            let k = k.trim().to_string();
            recover::check_api_key(&k).map_err(SettingsError::Invalid)?;
            k
        }
    };
    if enabled && api_key.is_empty() {
        return Err(SettingsError::Invalid(RecoverError::NoApiKey));
    }
    let row = EmailSettingsRow {
        enabled,
        api_key,
        sender,
        updated_at: (shared.clock)(),
        updated_by: by.to_string(),
    };
    shared.store.email_settings_set(row.clone()).await?;
    shared.email.set_row(Some(row));
    Ok(shared.email.status())
}

/// Thư thử không gửi được.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct TestFailed {
    pub error: RecoverError,
    /// Lời Resend trả (mã HTTP, câu báo), để quản trị viên sửa key hay tên miền; không có key trong đó.
    pub detail: Option<String>,
}

impl From<RecoverError> for TestFailed {
    fn from(error: RecoverError) -> Self {
        Self {
            error,
            detail: None,
        }
    }
}

/// Thư mã đặt lại mật khẩu.
pub fn code_mail(to: &str, username: &str, code: &str) -> OutMail {
    let minutes = recover::code_minutes();
    OutMail::letter(
        to,
        Letter {
            subject: game_i18n::vi(&RecoverMail::Subject),
            preheader: game_i18n::vi(&RecoverMail::Preheader {
                code: code.to_string(),
                minutes,
            }),
            heading: game_i18n::vi(&RecoverMail::Heading),
            blocks: vec![
                Block::Text(game_i18n::vi(&RecoverMail::Greeting {
                    username: username.to_string(),
                })),
                Block::Text(game_i18n::vi(&RecoverMail::Intro)),
                Block::Code(code.to_string()),
                Block::Text(game_i18n::vi(&RecoverMail::Expires { minutes })),
                Block::Text(game_i18n::vi(&RecoverMail::Ignore)),
            ],
        },
    )
}

/// Thư thử của trang quản trị.
pub fn test_mail(to: &str) -> OutMail {
    let body = game_i18n::vi(&RecoverMail::TestBody);
    OutMail::letter(
        to,
        Letter {
            subject: game_i18n::vi(&RecoverMail::TestSubject),
            preheader: body.clone(),
            heading: game_i18n::vi(&RecoverMail::TestHeading),
            blocks: vec![Block::Text(body)],
        },
    )
}

/// Gửi một thư thử tới `to` bằng cấu hình đang lưu (không xét công tắc), để quản trị viên kiểm key và tên miền.
pub async fn send_test(shared: &Shared, to: &str) -> Result<(), TestFailed> {
    let to = to.trim();
    if !recover::is_address(to) {
        return Err(RecoverError::TestToInvalid.into());
    }
    let Some((key, from)) = shared.email.credentials() else {
        let has_key = shared.email.status().has_key;
        return Err(if has_key {
            RecoverError::FromInvalid
        } else {
            RecoverError::NoApiKey
        }
        .into());
    };
    let mail = test_mail(to);
    shared
        .email
        .sender()
        .send(&key, &from, &mail)
        .await
        .map_err(|e| {
            tracing::warn!("[email] thư thử tới {to} không gửi được: {e}");
            TestFailed {
                error: RecoverError::SendFailed,
                detail: Some(e),
            }
        })?;
    tracing::info!("[email] đã gửi thư thử tới {to}");
    Ok(())
}

/// Đã gửi mã.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct CodeSent {
    pub username: String,
    /// Gmail đã che (`recover::mask_email`).
    pub email: String,
    /// Giây tới lúc xin được mã mới.
    pub resend_after: u64,
}

pub(crate) fn code_hash(code: &str) -> [u8; 32] {
    use sha2::Digest;
    sha2::Sha256::digest(code.as_bytes()).into()
}

pub(crate) fn random_u32() -> u32 {
    let mut b = [0u8; 4];
    getrandom::fill(&mut b).expect("hệ điều hành phải cấp được số ngẫu nhiên");
    u32::from_le_bytes(b)
}

/// Đã nhận lời xin mã từ trang web (`ask_code`). Không nói tài khoản có thật không, thư có gửi được không.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct CodeAsked {
    /// Tên đã chuẩn hoá.
    pub username: String,
    /// Giây tới lúc xin được mã mới.
    pub resend_after: u64,
}

/// Xin mã từ trang web (docs/rules/recover.md#xin-mã): trả lời như nhau dù tên có tài khoản hay không, có Gmail hay
/// không, đang phải chờ hay gửi lỗi, nên không dò được tài khoản và Gmail qua đường này. Chỉ từ chối vì việc không phụ
/// thuộc tài khoản: đang tắt, chưa nhập tên, `ip` đã xin đủ `SENDS_PER_IP_HOUR` lần trong giờ hay bảng đếm theo IP đã
/// đầy mà `ip` chưa có dòng (`None`: IP không tính, loopback). Tìm tài khoản và gửi thư chạy ở task riêng (`request_code`), lỗi chỉ ghi log, nên thời gian trả lời cũng
/// không lộ gì.
pub fn ask_code(
    shared: &Shared,
    username: &str,
    ip: Option<IpAddr>,
    now: u64,
) -> Result<CodeAsked, RecoverError> {
    if !shared.email.enabled() {
        return Err(RecoverError::Off);
    }
    let user = rules::normalize_username(username);
    if user.is_empty() {
        return Err(RecoverError::UsernameEmpty);
    }
    if let Some(ip) = ip.map(ip_key) {
        let mut asks = shared
            .email
            .ip_asks
            .lock()
            .unwrap_or_else(|e| e.into_inner());
        let wait = asks.wait(&ip, recover::SENDS_PER_IP_HOUR, now);
        if wait > 0 {
            return Err(RecoverError::IpLimited {
                minutes: wait.div_ceil(60),
            });
        }
        // Bảng đầy IP đang còn lượt trong giờ (kẻ đổi IP liên tục) mà IP này chưa có dòng: từ chối, không gửi thư mà
        // không đếm được. Mỗi lần xin là một thư của dịch vụ gửi thư, nên bảng này đóng khi đầy (các bảng chỉ để hỏi mã
        // xác nhận thì mở). Chờ tối đa một giờ: tới khi một IP trong bảng hết lượt.
        if !asks.room(&ip, now) {
            return Err(RecoverError::IpLimited {
                minutes: HOUR_MS / MINUTE_MS,
            });
        }
        asks.add(ip, now);
    }
    let (shared, name) = (shared.clone(), user.clone());
    tokio::spawn(async move {
        match request_code(&shared, &name, now).await {
            Ok(_) => {}
            // `request_code` đã ghi log khi Resend lỗi.
            Err(ForgotError::Recover(RecoverError::SendFailed)) => {}
            Err(ForgotError::Recover(e)) => {
                tracing::info!("[quên mật khẩu] không gửi mã cho {name}: {e:?}");
            }
            Err(ForgotError::Store(e)) => {
                tracing::error!("[quên mật khẩu] lỗi database khi xin mã cho {name}: {e:?}");
            }
        }
    });
    Ok(CodeAsked {
        username: user,
        resend_after: recover::RESEND_MS / SECOND_MS,
    })
}

/// Gửi mã mới tới Gmail của tài khoản. Lần gửi tính vào giới hạn cả khi Resend lỗi (không cho gọi dồn). Trang web gọi
/// qua `ask_code` (không trả kết quả này cho người gọi).
pub async fn request_code(
    shared: &Shared,
    username: &str,
    now: u64,
) -> Result<CodeSent, ForgotError> {
    let Some((key, from)) = shared
        .email
        .enabled()
        .then(|| shared.email.credentials())
        .flatten()
    else {
        return Err(RecoverError::Off.into());
    };
    let user = rules::normalize_username(username);
    if user.is_empty() {
        return Err(RecoverError::UsernameEmpty.into());
    }
    let Some(account) = shared.store.find_account(&user).await? else {
        return Err(RecoverError::NoAccount.into());
    };
    let email = rules::normalize_email(&account.email);
    if rules::check_email(&email).is_some() {
        return Err(RecoverError::NoEmail.into());
    }
    let code = recover::new_code(random_u32);
    {
        let mut codes = shared.email.codes();
        if let Some(secs) = codes.wait(&user, now) {
            return Err(RecoverError::TooSoon { secs }.into());
        }
        codes.issue(&user, code_hash(&code), now)?;
    }
    let mail = code_mail(&email, &user, &code);
    if let Err(e) = shared.email.sender().send(&key, &from, &mail).await {
        tracing::warn!("[quên mật khẩu] không gửi được mã cho {user}: {e}");
        return Err(RecoverError::SendFailed.into());
    }
    tracing::info!("[quên mật khẩu] đã gửi mã cho {user}");
    Ok(CodeSent {
        username: user,
        email: recover::mask_email(&email),
        resend_after: recover::RESEND_MS / 1000,
    })
}

/// Lỗi của xin mã và đặt lại.
#[derive(Debug)]
pub enum ForgotError {
    Recover(RecoverError),
    Store(StoreError),
}

impl From<RecoverError> for ForgotError {
    fn from(e: RecoverError) -> Self {
        Self::Recover(e)
    }
}

impl From<StoreError> for ForgotError {
    fn from(e: StoreError) -> Self {
        Self::Store(e)
    }
}

/// Ô sai khi đặt lại.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ResetField {
    Username,
    Code,
    Password,
    Confirm,
}

impl ResetField {
    pub fn name(self) -> &'static str {
        match self {
            Self::Username => "username",
            Self::Code => "code",
            Self::Password => "password",
            Self::Confirm => "confirm",
        }
    }
}

/// Lỗi khi đặt lại mật khẩu.
#[derive(Debug)]
pub enum ResetError {
    Code(RecoverError),
    Field(ResetField, Box<dyn MsgDebug>),
    Store(String),
}

/// `Msg` có `Debug`, để giữ lỗi của nhiều enum trong `ResetError`.
pub trait MsgDebug: Msg + std::fmt::Debug + Send + Sync {}
impl<T: Msg + std::fmt::Debug + Send + Sync> MsgDebug for T {}

impl ResetError {
    fn at(field: ResetField, msg: impl MsgDebug + 'static) -> Self {
        Self::Field(field, Box::new(msg))
    }
}

/// Đặt lại mật khẩu bằng mã. Mã đúng là hết dùng; lỗi database sau đó thì trả mã lại để gõ lại được. Đang online thì bị
/// đẩy ra như khi quản trị viên đặt lại.
pub async fn reset(
    shared: &Shared,
    username: &str,
    code: &str,
    password: &str,
    confirm: &str,
    now: u64,
) -> Result<String, ResetError> {
    let user = rules::normalize_username(username);
    if user.is_empty() {
        return Err(ResetError::at(
            ResetField::Username,
            RecoverError::UsernameEmpty,
        ));
    }
    let code = recover::normalize_code(code);
    if code.is_empty() {
        return Err(ResetError::at(ResetField::Code, RecoverError::CodeEmpty));
    }
    if let Some(e) = rules::check_password(password) {
        return Err(ResetError::at(ResetField::Password, e));
    }
    if let Some(e) = rules::check_confirm(password, confirm) {
        return Err(ResetError::at(ResetField::Confirm, e));
    }
    let hash = code_hash(&code);
    let expires = shared.email.codes().expires(&user);
    shared
        .email
        .codes()
        .check(&user, hash, now)
        .map_err(ResetError::Code)?;
    let give_back = |e: String| {
        if let Some(exp) = expires {
            shared.email.codes().restore(&user, hash, exp);
        }
        ResetError::Store(e)
    };
    let (salt, digest, iterations) = crate::accounts::new_password(&shared.hashing, password)
        .await
        .map_err(|e| give_back(format!("{e:?}")))?;
    let saved = shared
        .store
        .set_password(&user, salt, digest, iterations)
        .await
        .map_err(|e| give_back(format!("{e:?}")))?;
    if !saved {
        return Err(ResetError::at(
            ResetField::Username,
            RecoverError::NoAccount,
        ));
    }
    tracing::info!("[quên mật khẩu] {user} đã đặt lại mật khẩu");
    crate::register_guard::password_changed(shared, &user);
    crate::verify::proved_by_reset(shared, &user, now).await;
    if let Ok(Some(c)) = shared.store.character(&user).await {
        let msg = game_i18n::vi(&AccountError::PasswordChanged);
        shared.presence.kick(c.id, &msg).await;
    }
    Ok(user)
}

#[cfg(test)]
mod tests;
