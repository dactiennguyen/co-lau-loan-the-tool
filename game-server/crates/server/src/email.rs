//! Gửi email qua Resend, Brevo, Mailtrap và Quên mật khẩu (docs/rules/recover.md). Cấu hình (công tắc chung, địa chỉ gửi;
//! công tắc, key, độ ưu tiên, giới hạn thư mỗi ngày / tháng của từng dịch vụ) đặt trên trang quản trị, lưu ở
//! `email_settings` và `email_providers`, dùng ngay khi đổi. Thư đi qua dịch vụ ưu tiên cao nhất còn dùng được (cùng ưu
//! tiên thì chia lần lượt), dịch vụ lỗi thì thư chuyển sang dịch vụ kế tiếp (`Email::deliver`); số thư đã gửi của từng
//! dịch vụ đếm theo ngày UTC ở `email_sends`. Luật mã, hạn, giới hạn gửi
//! lại, thứ tự thử: `core::recover`. API công khai (`crates/public`) gọi `ask_code` và `reset`; trang quản trị gọi
//! `save_settings` và `send_test`.

use std::net::IpAddr;
use std::sync::atomic::{AtomicUsize, Ordering};
use std::sync::{Arc, Mutex, RwLock};
use std::time::Duration;

use game_core::action::Msg;
use game_core::common::time::{HOUR_MS, MINUTE_MS, SECOND_MS};
use game_core::recover::{
    self, CodeLimits, Codes, LimitHit, MailProvider, RecoverError, RecoverMail, SendCounts,
};
use game_core::register_guard::ip_key;
use game_core::rules::{self, AccountError};
use game_core::verify::HourlySends;
use game_storage::{BoxFuture, EmailSettingsRow, ProviderRow, Store, StoreError};

use crate::Shared;

/// Địa chỉ API gửi thư của Resend (https://resend.com/docs/api-reference/emails/send-email).
pub const RESEND_URL: &str = "https://api.resend.com/emails";
/// Địa chỉ API gửi thư của Brevo (https://developers.brevo.com/reference/send-transac-email).
pub const BREVO_URL: &str = "https://api.brevo.com/v3/smtp/email";
/// Địa chỉ API gửi thư của Mailtrap (https://docs.mailtrap.io/email-api-smtp/send-email).
pub const MAILTRAP_URL: &str = "https://send.api.mailtrap.io/api/send";
/// Chờ một dịch vụ trả lời tối đa chừng này.
pub const SEND_TIMEOUT: Duration = Duration::from_secs(15);
/// Còn dịch vụ khác để thử thì chỉ chờ dịch vụ đang thử chừng này rồi chuyển, để người chơi không chờ lâu (xác minh
/// Gmail chờ cả lượt gửi tối đa 8 giây).
pub const FALLBACK_AFTER: Duration = Duration::from_secs(4);

/// Một thư gửi đi.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct OutMail {
    pub to: String,
    pub subject: String,
    pub text: String,
    pub html: String,
}

/// Khung HTML chung của mọi thư: `{{subject}}`, `{{preheader}}`, `{{brand}}`, `{{tagline}}`, `{{heading}}`, `{{content}}`,
/// `{{footer}}`. Màu theo bảng màu của web (web/CONCEPT.md): đầu thư xanh núi đêm chữ vàng đồng, nền giấy dó, gạch son dưới tiêu đề.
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
        let tagline = game_i18n::vi(&RecoverMail::Tagline);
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
                ("tagline", &escape(&tagline)),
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
             style=\"margin:6px 0 22px;\"><tr><td align=\"center\" bgcolor=\"#091c1e\" style=\"background-color:#091c1e;\
             border:2px solid #f2b23a;border-radius:12px;padding:18px 8px 18px 18px;\
             font-family:'Courier New',Courier,monospace;font-size:34px;line-height:40px;font-weight:bold;\
             letter-spacing:10px;color:#fbcd62;\">{}</td></tr></table>\n",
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

/// Cách gửi thư qua một dịch vụ: Resend, Brevo, Mailtrap thật, hay bản giả trong test.
pub trait MailSender: Send + Sync {
    /// `from`: địa chỉ gửi đã qua `recover::check_from`. `Err`: mã HTTP và câu dịch vụ trả (hay lỗi mạng), nguyên văn:
    /// ghi log, và trang quản trị hiện khi gửi thư thử (`details.reply`); không gửi cho người chơi.
    fn send<'a>(
        &'a self,
        api_key: &'a str,
        from: &'a str,
        mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>>;
}

fn http_client() -> reqwest::Client {
    reqwest::Client::builder()
        .timeout(SEND_TIMEOUT)
        .build()
        .unwrap_or_default()
}

/// 2xx là đã nhận thư; còn lại trả mã HTTP và tối đa 300 ký tự đầu của lời dịch vụ.
async fn reply(res: Result<reqwest::Response, reqwest::Error>) -> Result<(), String> {
    let res = res.map_err(|e| e.to_string())?;
    let status = res.status();
    if status.is_success() {
        return Ok(());
    }
    let text = res.text().await.unwrap_or_default();
    let text: String = text.chars().take(300).collect();
    Err(format!("{status} {text}"))
}

/// Gửi qua API HTTP của Resend.
pub struct Resend {
    client: reqwest::Client,
}

impl Default for Resend {
    fn default() -> Self {
        Self {
            client: http_client(),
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
            reply(
                self.client
                    .post(RESEND_URL)
                    .bearer_auth(api_key)
                    .json(&body)
                    .send()
                    .await,
            )
            .await
        })
    }
}

/// Thân yêu cầu gửi thư của Brevo: người gửi tách thành tên và địa chỉ (`recover::split_from`).
pub fn brevo_body(from: &str, mail: &OutMail) -> serde_json::Value {
    let (name, address) = recover::split_from(from);
    let mut sender = serde_json::json!({ "email": address });
    if let Some(name) = name {
        sender["name"] = name.into();
    }
    serde_json::json!({
        "sender": sender,
        "to": [{ "email": mail.to }],
        "subject": mail.subject,
        "textContent": mail.text,
        "htmlContent": mail.html,
    })
}

/// Gửi qua API HTTP của Brevo (key nằm ở header `api-key`).
pub struct Brevo {
    client: reqwest::Client,
}

impl Default for Brevo {
    fn default() -> Self {
        Self {
            client: http_client(),
        }
    }
}

impl MailSender for Brevo {
    fn send<'a>(
        &'a self,
        api_key: &'a str,
        from: &'a str,
        mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>> {
        Box::pin(async move {
            reply(
                self.client
                    .post(BREVO_URL)
                    .header("api-key", api_key)
                    .header("accept", "application/json")
                    .json(&brevo_body(from, mail))
                    .send()
                    .await,
            )
            .await
        })
    }
}

/// Thân yêu cầu gửi thư của Mailtrap: người gửi tách thành tên và địa chỉ như Brevo.
pub fn mailtrap_body(from: &str, mail: &OutMail) -> serde_json::Value {
    let (name, address) = recover::split_from(from);
    let mut sender = serde_json::json!({ "email": address });
    if let Some(name) = name {
        sender["name"] = name.into();
    }
    serde_json::json!({
        "from": sender,
        "to": [{ "email": mail.to }],
        "subject": mail.subject,
        "text": mail.text,
        "html": mail.html,
    })
}

/// Gửi qua API HTTP của Mailtrap (key là token gửi thư, ở header `Authorization: Bearer`).
pub struct Mailtrap {
    client: reqwest::Client,
}

impl Default for Mailtrap {
    fn default() -> Self {
        Self {
            client: http_client(),
        }
    }
}

impl MailSender for Mailtrap {
    fn send<'a>(
        &'a self,
        api_key: &'a str,
        from: &'a str,
        mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>> {
        Box::pin(async move {
            reply(
                self.client
                    .post(MAILTRAP_URL)
                    .bearer_auth(api_key)
                    .json(&mailtrap_body(from, mail))
                    .send()
                    .await,
            )
            .await
        })
    }
}

/// Dịch vụ đang ở trạng thái nào, theo thứ tự xét: tắt, chưa có key, hết lượt hôm nay, hết lượt tháng này, vừa lỗi (xếp
/// sau), sẵn sàng.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ProviderState {
    Off,
    NoKey,
    DayFull,
    MonthFull,
    Paused,
    Ready,
}

impl ProviderState {
    /// Mã trong API quản trị.
    pub fn code(self) -> &'static str {
        match self {
            Self::Off => "off",
            Self::NoKey => "noKey",
            Self::DayFull => "dayFull",
            Self::MonthFull => "monthFull",
            Self::Paused => "paused",
            Self::Ready => "ready",
        }
    }
}

/// Một dịch vụ gửi thư trong cấu hình đang dùng (không có key gốc).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ProviderStatus {
    pub provider: MailProvider,
    pub enabled: bool,
    pub has_key: bool,
    /// Vài ký tự cuối của key.
    pub key_hint: Option<String>,
    /// Giây còn bị xếp sau vì vừa lỗi; 0: đang gửi bình thường.
    pub paused_secs: u64,
    /// Lời dịch vụ trả ở lần lỗi gần nhất; gửi được một thư thì xoá.
    pub last_error: Option<String>,
    /// Lúc gửi được thư gần nhất (ms), từ khi server chạy.
    pub last_ok_at: Option<u64>,
    pub priority: u8,
    pub day_limit: u32,
    pub month_limit: u32,
    /// Thư đã gửi được hôm nay và tháng này (giờ UTC).
    pub sent_today: u32,
    pub sent_month: u32,
    pub state: ProviderState,
}

/// Cấu hình đang dùng, để trang quản trị hiện (không có key gốc).
#[derive(Debug, Clone, PartialEq, Eq, Default)]
pub struct EmailStatus {
    pub enabled: bool,
    pub sender: String,
    /// Theo thứ tự `MailProvider::ALL`.
    pub providers: Vec<ProviderStatus>,
    pub updated_at: Option<u64>,
    pub updated_by: Option<String>,
}

impl EmailStatus {
    pub fn provider(&self, p: MailProvider) -> Option<&ProviderStatus> {
        self.providers.iter().find(|s| s.provider == p)
    }
}

/// Key đổi thế nào khi lưu trên trang quản trị.
#[derive(Clone, PartialEq, Eq)]
pub enum KeyChange {
    Keep,
    Clear,
    Set(String),
}

/// Sức khoẻ của một dịch vụ, chỉ trong bộ nhớ (khởi động lại thì mọi dịch vụ lại bình thường).
#[derive(Debug, Clone, Default)]
struct Health {
    /// Xếp sau các dịch vụ khác tới lúc này (`recover::PROVIDER_PAUSE_MS` sau lần lỗi gần nhất).
    paused_until: u64,
    last_error: Option<String>,
    /// Lúc gửi được thư gần nhất.
    last_ok_at: Option<u64>,
}

/// Thư đã gửi được, qua dịch vụ nào.
pub type Delivered = MailProvider;

/// Cấu hình, mã đặt lại và cách gửi của cả server.
pub struct Email {
    settings: RwLock<Option<EmailSettingsRow>>,
    codes: Mutex<Codes>,
    /// Lần xin mã đặt lại trong giờ qua theo IP (`ip_key`), tên nào cũng tính (`recover::SENDS_PER_IP_HOUR`).
    ip_asks: Mutex<HourlySends<IpAddr>>,
    /// Cách gửi của từng dịch vụ, theo `MailProvider::index`.
    senders: RwLock<[Arc<dyn MailSender>; MailProvider::COUNT]>,
    /// Số thư đã đưa đi gửi, để xoay vòng các dịch vụ cùng ưu tiên (`recover::send_order`).
    turn: AtomicUsize,
    health: Mutex<[Health; MailProvider::COUNT]>,
    /// Thư đã gửi được hôm nay / tháng này của từng dịch vụ, so với giới hạn.
    counts: Mutex<SendCounts>,
    /// Nơi ghi số thư đã gửi (`email_sends`); `None` (test dựng bằng `Email::default`): chỉ đếm trong bộ nhớ.
    store: Option<Arc<dyn Store>>,
}

impl Default for Email {
    fn default() -> Self {
        let mut codes = Codes::default();
        codes.set_limits(CodeLimits::recover());
        Self {
            settings: RwLock::new(None),
            codes: Mutex::new(codes),
            ip_asks: Mutex::default(),
            senders: RwLock::new([
                Arc::new(Resend::default()),
                Arc::new(Brevo::default()),
                Arc::new(Mailtrap::default()),
            ]),
            turn: AtomicUsize::new(0),
            health: Mutex::default(),
            counts: Mutex::default(),
            store: None,
        }
    }
}

impl Email {
    /// Ghi số thư đã gửi xuống `store` (server thật).
    pub fn with_store(store: Arc<dyn Store>) -> Self {
        Self {
            store: Some(store),
            ..Self::default()
        }
    }

    /// Đổi cách gửi của mọi dịch vụ (test dùng bản giả; bản giả phân biệt dịch vụ bằng key nhận được).
    pub fn set_sender(&self, sender: Arc<dyn MailSender>) {
        *self.senders.write().unwrap_or_else(|e| e.into_inner()) =
            std::array::from_fn(|_| sender.clone());
    }

    /// Đổi cách gửi của một dịch vụ.
    pub fn set_provider_sender(&self, provider: MailProvider, sender: Arc<dyn MailSender>) {
        self.senders.write().unwrap_or_else(|e| e.into_inner())[provider.index()] = sender;
    }

    fn sender(&self, provider: MailProvider) -> Arc<dyn MailSender> {
        self.senders.read().unwrap_or_else(|e| e.into_inner())[provider.index()].clone()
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

    fn health(&self) -> std::sync::MutexGuard<'_, [Health; MailProvider::COUNT]> {
        self.health.lock().unwrap_or_else(|e| e.into_inner())
    }

    fn counts(&self) -> std::sync::MutexGuard<'_, SendCounts> {
        self.counts.lock().unwrap_or_else(|e| e.into_inner())
    }

    /// `p` đã đủ giới hạn ngày hay tháng (giờ UTC) chưa.
    fn limit_hit(&self, p: MailProvider, row: &ProviderRow, now: u64) -> Option<LimitHit> {
        self.counts().full(p, now, row.day_limit, row.month_limit)
    }

    /// Bỏ mã đang chờ và các lần gửi của tài khoản: mật khẩu vừa được đổi (quản trị viên đặt lại, hay người chơi đổi
    /// trên web), mã gửi trước đó hết dùng.
    pub fn forget_codes(&self, username: &str) {
        self.codes().forget(username);
    }

    pub fn status(&self, now: u64) -> EmailStatus {
        let row = self.row();
        let health = self.health().clone();
        let providers = MailProvider::ALL
            .into_iter()
            .map(|p| {
                let r = row
                    .as_ref()
                    .map(|r| r.provider(p).clone())
                    .unwrap_or_default();
                let h = &health[p.index()];
                let (sent_today, sent_month) = self.counts().sent(p, now);
                let paused_secs = h.paused_until.saturating_sub(now).div_ceil(SECOND_MS);
                let state = if !r.enabled {
                    ProviderState::Off
                } else if r.api_key.is_empty() {
                    ProviderState::NoKey
                } else {
                    match self.limit_hit(p, &r, now) {
                        Some(LimitHit::Day) => ProviderState::DayFull,
                        Some(LimitHit::Month) => ProviderState::MonthFull,
                        None if paused_secs > 0 => ProviderState::Paused,
                        None => ProviderState::Ready,
                    }
                };
                ProviderStatus {
                    provider: p,
                    enabled: r.enabled,
                    has_key: !r.api_key.is_empty(),
                    key_hint: (!r.api_key.is_empty()).then(|| recover::api_key_hint(&r.api_key)),
                    paused_secs,
                    last_error: h.last_error.clone(),
                    last_ok_at: h.last_ok_at,
                    priority: r.priority,
                    day_limit: r.day_limit,
                    month_limit: r.month_limit,
                    sent_today,
                    sent_month,
                    state,
                }
            })
            .collect();
        match row {
            None => EmailStatus {
                providers,
                ..EmailStatus::default()
            },
            Some(r) => EmailStatus {
                enabled: r.enabled,
                sender: r.sender,
                providers,
                updated_at: Some(r.updated_at),
                updated_by: Some(r.updated_by),
            },
        }
    }

    /// Địa chỉ gửi khi đã đặt đúng (không xét công tắc).
    fn from(&self) -> Option<String> {
        self.row()
            .map(|r| r.sender)
            .filter(|s| recover::check_from(s).is_ok())
    }

    /// Key của một dịch vụ khi đã đặt (không xét công tắc nào).
    fn key(&self, provider: MailProvider) -> Option<String> {
        self.row()
            .map(|r| r.provider(provider).api_key.clone())
            .filter(|k| !k.is_empty())
    }

    /// Các dịch vụ đang bật và có key (chưa xét giới hạn thư), theo thứ tự `MailProvider::ALL`.
    fn usable(&self) -> Vec<(MailProvider, ProviderRow)> {
        let Some(row) = self.row() else {
            return Vec::new();
        };
        MailProvider::ALL
            .into_iter()
            .map(|p| (p, row.provider(p).clone()))
            .filter(|(_, r)| r.enabled && !r.api_key.is_empty())
            .collect()
    }

    /// Gửi qua đúng một dịch vụ, chờ tối đa `wait`, và ghi sức khoẻ của nó: lỗi hay không trả lời kịp thì xếp sau
    /// `PROVIDER_PAUSE_MS`, được thì về bình thường.
    async fn send_via(
        &self,
        provider: MailProvider,
        route: (&str, &str),
        mail: &OutMail,
        wait: Duration,
        now: u64,
    ) -> Result<(), String> {
        let (key, from) = route;
        let r = tokio::time::timeout(wait, self.sender(provider).send(key, from, mail))
            .await
            .unwrap_or_else(|_| Err(format!("không trả lời trong {} giây", wait.as_secs())));
        {
            let mut health = self.health();
            let h = &mut health[provider.index()];
            match &r {
                Ok(()) => {
                    *h = Health {
                        last_ok_at: Some(now),
                        ..Health::default()
                    }
                }
                Err(e) => {
                    h.paused_until = now + recover::PROVIDER_PAUSE_MS;
                    h.last_error = Some(e.clone());
                }
            }
        }
        if r.is_ok() {
            self.counts().add(provider, now);
            if let Some(store) = &self.store {
                if let Err(e) = store.email_sent(provider, recover::utc_day(now)).await {
                    tracing::warn!(
                        "[email] không ghi được số thư đã gửi qua {}: {e:?}",
                        provider.name()
                    );
                }
            }
        }
        r
    }

    /// Gửi một thư bằng cấu hình đang lưu (không xét công tắc chung): thử lần lượt các dịch vụ đang bật, có key và chưa
    /// đủ giới hạn thư theo `recover::send_order` (ưu tiên, rồi chia lần lượt), dịch vụ đầu tiên nhận thư là xong.
    /// `Err`: lời từng dịch vụ đã thử, chỉ để ghi log và hiện cho quản trị viên.
    pub(crate) async fn deliver(&self, mail: &OutMail, now: u64) -> Result<Delivered, String> {
        let Some(from) = self.from() else {
            return Err("chưa có địa chỉ gửi".into());
        };
        let on = self.usable();
        if on.is_empty() {
            return Err("chưa bật dịch vụ gửi thư nào có key".into());
        }
        let usable: Vec<(MailProvider, ProviderRow)> = on
            .into_iter()
            .filter(|(p, r)| self.limit_hit(*p, r, now).is_none())
            .collect();
        if usable.is_empty() {
            return Err(
                "mọi dịch vụ đang bật đều đã đủ giới hạn thư hôm nay hoặc tháng này".into(),
            );
        }
        let providers: Vec<(MailProvider, u8)> =
            usable.iter().map(|(p, r)| (*p, r.priority)).collect();
        let paused: Vec<bool> = {
            let health = self.health();
            MailProvider::ALL
                .iter()
                .map(|p| health[p.index()].paused_until > now)
                .collect()
        };
        let turn = self.turn.fetch_add(1, Ordering::Relaxed);
        let order = recover::send_order(&providers, turn, |p| paused[p.index()]);
        let mut errors = Vec::new();
        for (i, p) in order.iter().copied().enumerate() {
            let Some((_, row)) = usable.iter().find(|(u, _)| *u == p) else {
                continue;
            };
            let key = &row.api_key;
            let wait = if i + 1 < order.len() {
                FALLBACK_AFTER
            } else {
                SEND_TIMEOUT
            };
            match self.send_via(p, (key, &from), mail, wait, now).await {
                Ok(()) => return Ok(p),
                Err(e) => {
                    tracing::warn!(
                        "[email] {} không gửi được thư, thử dịch vụ khác nếu có: {e}",
                        p.name()
                    );
                    errors.push(format!("{}: {e}", p.name()));
                }
            }
        }
        Err(errors.join(" | "))
    }

    /// Gửi thư đang bật (Quên mật khẩu; xác minh Gmail cũng cần): công tắc chung bật, có địa chỉ gửi đúng và ít nhất
    /// một dịch vụ đang bật có key.
    pub fn enabled(&self) -> bool {
        self.row().is_some_and(|r| r.enabled) && self.from().is_some() && !self.usable().is_empty()
    }
}

/// Nạp cấu hình đã lưu (lúc khởi động).
pub async fn load_settings(shared: &Shared) -> Result<(), StoreError> {
    let row = shared.store.email_settings().await?;
    shared.email.set_row(row);
    let now = (shared.clock)();
    let from = recover::utc_month_start(recover::utc_day(now)).days();
    let rows = shared.store.email_sends_since(from).await?;
    *shared.email.counts() = SendCounts::load(now, rows);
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

/// Công tắc, key, độ ưu tiên và giới hạn thư của một dịch vụ khi lưu. `None`: giữ như đang lưu.
#[derive(Clone, PartialEq, Eq)]
pub struct ProviderChange {
    pub enabled: bool,
    pub key: KeyChange,
    pub priority: Option<u8>,
    pub day_limit: Option<u32>,
    pub month_limit: Option<u32>,
}

impl ProviderChange {
    /// Chỉ đổi công tắc và key, giữ ưu tiên và giới hạn.
    pub fn switch(enabled: bool, key: KeyChange) -> Self {
        Self {
            enabled,
            key,
            priority: None,
            day_limit: None,
            month_limit: None,
        }
    }
}

/// Một lần lưu trên trang quản trị. `providers`: dịch vụ không có trong danh sách thì giữ nguyên.
#[derive(Clone, PartialEq, Eq)]
pub struct SettingsChange {
    pub enabled: bool,
    pub sender: String,
    pub providers: Vec<(MailProvider, ProviderChange)>,
}

/// Lưu cấu hình trên trang quản trị rồi dùng ngay. Dịch vụ bật thì phải có key; độ ưu tiên 1..=`PRIORITY_MAX`, giới hạn
/// thư 0..=`SEND_LIMIT_MAX`; công tắc chung bật thì phải có địa chỉ gửi đúng và ít nhất một dịch vụ bật. Dịch vụ vừa đổi
/// công tắc hay key thì hết bị xếp sau (đổi riêng ưu tiên, giới hạn thì không).
pub async fn save_settings(
    shared: &Shared,
    change: SettingsChange,
    by: &str,
) -> Result<EmailStatus, SettingsError> {
    let sender = change.sender.trim().to_string();
    if !sender.is_empty() || change.enabled {
        recover::check_from(&sender).map_err(SettingsError::Invalid)?;
    }
    let old = shared.email.row().unwrap_or_default();
    let mut row = EmailSettingsRow {
        enabled: change.enabled,
        sender,
        updated_at: (shared.clock)(),
        updated_by: by.to_string(),
        ..old.clone()
    };
    for (p, c) in change.providers {
        let api_key = match c.key {
            KeyChange::Keep => old.provider(p).api_key.clone(),
            KeyChange::Clear => String::new(),
            KeyChange::Set(k) => {
                let k = k.trim().to_string();
                recover::check_api_key(&k).map_err(SettingsError::Invalid)?;
                k
            }
        };
        let was = old.provider(p);
        let priority = c.priority.unwrap_or(was.priority);
        let day_limit = c.day_limit.unwrap_or(was.day_limit);
        let month_limit = c.month_limit.unwrap_or(was.month_limit);
        recover::check_priority(priority).map_err(SettingsError::Invalid)?;
        recover::check_send_limit(day_limit).map_err(SettingsError::Invalid)?;
        recover::check_send_limit(month_limit).map_err(SettingsError::Invalid)?;
        *row.provider_mut(p) = ProviderRow {
            enabled: c.enabled,
            api_key,
            priority,
            day_limit,
            month_limit,
        };
    }
    for p in MailProvider::ALL {
        let r = row.provider(p);
        if r.enabled && r.api_key.is_empty() {
            return Err(SettingsError::Invalid(RecoverError::NoApiKey {
                provider: p,
            }));
        }
    }
    if row.enabled && !MailProvider::ALL.iter().any(|p| row.provider(*p).enabled) {
        return Err(SettingsError::Invalid(RecoverError::NoProvider));
    }
    shared.store.email_settings_set(row.clone()).await?;
    {
        let mut health = shared.email.health();
        for p in MailProvider::ALL {
            let (r, o) = (row.provider(p), old.provider(p));
            if r.enabled != o.enabled || r.api_key != o.api_key {
                health[p.index()] = Health {
                    last_ok_at: health[p.index()].last_ok_at,
                    ..Health::default()
                };
            }
        }
    }
    shared.email.set_row(Some(row));
    Ok(shared.email.status((shared.clock)()))
}

/// Lưu cấu hình chỉ dùng Resend (Resend bật, Brevo giữ nguyên): cách gọi gọn của test và các chỗ chỉ cần một dịch vụ.
pub async fn set_settings(
    shared: &Shared,
    enabled: bool,
    sender: &str,
    key: KeyChange,
    by: &str,
) -> Result<EmailStatus, SettingsError> {
    let change = SettingsChange {
        enabled,
        sender: sender.to_string(),
        providers: vec![(MailProvider::Resend, ProviderChange::switch(true, key))],
    };
    save_settings(shared, change, by).await
}

/// Thư thử không gửi được.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct TestFailed {
    pub error: RecoverError,
    /// Lời dịch vụ trả (mã HTTP, câu báo), để quản trị viên sửa key hay tên miền; không có key trong đó.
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

/// Gửi một thư thử tới `to` bằng cấu hình đang lưu (không xét công tắc chung), để quản trị viên kiểm key và tên miền.
/// `provider`: gửi qua đúng dịch vụ đó (có key là được, không cần đang bật); `None`: đi như thư thật, qua các dịch vụ
/// đang bật. Trả dịch vụ đã nhận thư.
pub async fn send_test(
    shared: &Shared,
    to: &str,
    provider: Option<MailProvider>,
) -> Result<Delivered, TestFailed> {
    let to = to.trim();
    if !recover::is_address(to) {
        return Err(RecoverError::TestToInvalid.into());
    }
    let email = &shared.email;
    let mail = test_mail(to);
    let now = (shared.clock)();
    let sent = match provider {
        Some(p) => {
            let Some(key) = email.key(p) else {
                return Err(RecoverError::NoApiKey { provider: p }.into());
            };
            let Some(from) = email.from() else {
                return Err(RecoverError::FromInvalid.into());
            };
            email
                .send_via(p, (&key, &from), &mail, SEND_TIMEOUT, now)
                .await
                .map(|()| p)
        }
        None => {
            if email.usable().is_empty() {
                return Err(RecoverError::NoProvider.into());
            }
            if email.from().is_none() {
                return Err(RecoverError::FromInvalid.into());
            }
            email.deliver(&mail, now).await
        }
    };
    let via = sent.map_err(|e| {
        tracing::warn!("[email] thư thử tới {to} không gửi được: {e}");
        TestFailed {
            error: RecoverError::SendFailed,
            detail: Some(e),
        }
    })?;
    tracing::info!("[email] đã gửi thư thử tới {to} qua {}", via.name());
    Ok(via)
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
            // `request_code` đã ghi log khi các dịch vụ gửi thư lỗi.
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

/// Gửi mã mới tới Gmail của tài khoản. Lần gửi tính vào giới hạn cả khi gửi lỗi (không cho gọi dồn). Trang web gọi
/// qua `ask_code` (không trả kết quả này cho người gọi).
pub async fn request_code(
    shared: &Shared,
    username: &str,
    now: u64,
) -> Result<CodeSent, ForgotError> {
    if !shared.email.enabled() {
        return Err(RecoverError::Off.into());
    }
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
    match shared.email.deliver(&mail, now).await {
        Ok(via) => tracing::info!("[quên mật khẩu] đã gửi mã cho {user} qua {}", via.name()),
        Err(e) => {
            tracing::warn!("[quên mật khẩu] không gửi được mã cho {user}: {e}");
            return Err(RecoverError::SendFailed.into());
        }
    }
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
