//! Gửi email (Resend, Brevo, Mailtrap) cho Quên mật khẩu và xác minh Gmail (docs/rules/recover.md,
//! docs/rules/admin.md#gửi-email): công tắc chung, địa chỉ gửi; công tắc, key, độ ưu tiên, giới hạn thư mỗi ngày / tháng
//! và số thư đã gửi của từng dịch vụ; gửi thử. Key không bao giờ trả về (chỉ vài ký tự cuối),
//! lịch sử thao tác cũng chỉ ghi vài ký tự cuối.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use utoipa::ToSchema;

use game_core::common::time::MINUTE_MS;
use game_core::recover::{self, MailProvider, RecoverError};
use game_server::email::{
    self, EmailStatus, KeyChange, ProviderChange, SettingsChange, SettingsError,
};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, ErrorCode};
use super::Admin;

fn err(e: RecoverError) -> ApiError {
    ApiError::new(ErrorCode::Invalid, &e)
}

/// Mã dịch vụ gửi thư trong API (`core::recover::MailProvider`).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, ToSchema)]
#[serde(rename_all = "lowercase")]
pub enum ProviderCode {
    Resend,
    Brevo,
    Mailtrap,
}

impl From<ProviderCode> for MailProvider {
    fn from(c: ProviderCode) -> Self {
        match c {
            ProviderCode::Resend => Self::Resend,
            ProviderCode::Brevo => Self::Brevo,
            ProviderCode::Mailtrap => Self::Mailtrap,
        }
    }
}

impl From<MailProvider> for ProviderCode {
    fn from(p: MailProvider) -> Self {
        match p {
            MailProvider::Resend => Self::Resend,
            MailProvider::Brevo => Self::Brevo,
            MailProvider::Mailtrap => Self::Mailtrap,
        }
    }
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct EmailProviderOut {
    pub provider: ProviderCode,
    /// Tên riêng của dịch vụ.
    #[schema(example = "Resend")]
    pub name: String,
    /// Công tắc của dịch vụ.
    pub enabled: bool,
    pub has_key: bool,
    /// Vài ký tự cuối của key (server không trả key).
    pub key_hint: Option<String>,
    /// Giây còn bị xếp sau các dịch vụ khác vì vừa lỗi; 0: đang gửi bình thường.
    pub paused_secs: u64,
    /// Lời dịch vụ trả ở lần lỗi gần nhất (không có key); gửi được một thư thì hết.
    pub last_error: Option<String>,
    /// Lúc gửi được thư gần nhất (ms), từ khi server chạy.
    pub last_ok_at: Option<u64>,
    /// 1 gửi trước; cùng số thì chia lần lượt.
    pub priority: u8,
    /// Thư mỗi ngày / mỗi tháng (giờ UTC) tối đa; 0: không giới hạn.
    pub day_limit: u32,
    pub month_limit: u32,
    /// Thư đã gửi được hôm nay và tháng này (giờ UTC).
    pub sent_today: u32,
    pub sent_month: u32,
    /// `off` tắt, `noKey` chưa có key, `dayFull` / `monthFull` đủ giới hạn, `paused` vừa lỗi (xếp sau), `ready` sẵn sàng.
    #[schema(example = "ready")]
    pub state: String,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct EmailSettingsOut {
    /// Công tắc chung của gửi thư.
    pub enabled: bool,
    /// Gửi thư đang chạy thật: công tắc chung bật, có địa chỉ gửi và ít nhất một dịch vụ đang bật có key.
    pub active: bool,
    #[schema(example = "Thập Nhị Sứ Quân <no-reply@thapnhisuquan.com>")]
    pub sender: String,
    /// Mọi dịch vụ, theo thứ tự cố định. Thư đi qua dịch vụ ưu tiên cao nhất còn dùng được, cùng ưu tiên thì chia lần
    /// lượt; dịch vụ lỗi thì chuyển sang dịch vụ kế tiếp.
    pub providers: Vec<EmailProviderOut>,
    pub priority_max: u8,
    pub send_limit_max: u32,
    /// Dịch vụ vừa lỗi bị xếp sau trong chừng này phút.
    pub pause_minutes: u64,
    pub updated_at: Option<u64>,
    pub updated_by: Option<String>,
    pub key_min: usize,
    pub key_max: usize,
    /// Mã dùng được trong chừng này phút; gửi lại sau chừng này giây; tối đa chừng này thư mỗi giờ mỗi tài khoản.
    pub code_minutes: u64,
    pub resend_secs: u64,
    pub sends_per_hour: usize,
}

fn out(a: &Admin, s: EmailStatus) -> EmailSettingsOut {
    EmailSettingsOut {
        active: a.shared.email.enabled(),
        enabled: s.enabled,
        sender: s.sender,
        providers: s
            .providers
            .into_iter()
            .map(|p| EmailProviderOut {
                provider: p.provider.into(),
                name: p.provider.name().to_string(),
                enabled: p.enabled,
                has_key: p.has_key,
                key_hint: p.key_hint,
                paused_secs: p.paused_secs,
                last_error: p.last_error,
                last_ok_at: p.last_ok_at,
                priority: p.priority,
                day_limit: p.day_limit,
                month_limit: p.month_limit,
                sent_today: p.sent_today,
                sent_month: p.sent_month,
                state: p.state.code().to_string(),
            })
            .collect(),
        priority_max: recover::PRIORITY_MAX,
        send_limit_max: recover::SEND_LIMIT_MAX,
        pause_minutes: recover::PROVIDER_PAUSE_MS / MINUTE_MS,
        updated_at: s.updated_at,
        updated_by: s.updated_by,
        key_min: recover::API_KEY_MIN,
        key_max: recover::API_KEY_MAX,
        code_minutes: recover::code_minutes(),
        resend_secs: recover::RESEND_MS / 1000,
        sends_per_hour: recover::SENDS_PER_HOUR,
    }
}

/// Cấu hình gửi email đang dùng (không có key).
#[utoipa::path(get, path = "/email-settings", tag = "Hệ thống",
    responses((status = 200, body = ApiResponse<EmailSettingsOut>)))]
pub(crate) async fn get(State(a): State<Admin>) -> ApiResult<EmailSettingsOut> {
    let now = (a.shared.clock)();
    Ok(Json(out(&a, a.shared.email.status(now))))
}

#[derive(Deserialize, ToSchema)]
#[serde(deny_unknown_fields, rename_all = "camelCase")]
pub(crate) struct EmailProviderReq {
    provider: ProviderCode,
    enabled: bool,
    /// Key mới; không gửi hay null: giữ key cũ; chuỗi rỗng: xoá key.
    #[serde(default)]
    api_key: Option<String>,
    /// 1..=`priorityMax`; không gửi: giữ như cũ.
    #[serde(default)]
    priority: Option<u8>,
    /// 0..=`sendLimitMax` (0: không giới hạn); không gửi: giữ như cũ.
    #[serde(default)]
    day_limit: Option<u32>,
    #[serde(default)]
    month_limit: Option<u32>,
}

#[derive(Deserialize, ToSchema)]
#[serde(deny_unknown_fields, rename_all = "camelCase")]
pub(crate) struct EmailSettingsReq {
    enabled: bool,
    /// `no-reply@tên-miền` hay `Tên <no-reply@tên-miền>`; tên miền phải đã xác minh trên mọi dịch vụ đang bật.
    #[serde(default)]
    sender: String,
    /// Dịch vụ không có trong danh sách thì giữ nguyên công tắc và key.
    #[serde(default)]
    providers: Vec<EmailProviderReq>,
}

/// Lưu cấu hình; có hiệu lực ngay. Dịch vụ bật cần có key; ưu tiên 1..=`priorityMax`, giới hạn 0..=`sendLimitMax`; công
/// tắc chung bật cần địa chỉ gửi đúng và ít nhất một dịch vụ bật.
#[utoipa::path(put, path = "/email-settings", tag = "Hệ thống",
    request_body = EmailSettingsReq,
    responses(
        (status = 200, body = ApiResponse<EmailSettingsOut>),
        (status = 400, description = "Key hay địa chỉ gửi sai, bật dịch vụ chưa có key, ưu tiên hay giới hạn ngoài khoảng, bật gửi thư khi chưa bật dịch vụ nào", body = ApiErrorBody),
    ))]
pub(crate) async fn set(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<EmailSettingsReq>,
) -> ApiResult<EmailSettingsOut> {
    let mut providers = Vec::new();
    let mut log = Vec::new();
    for p in req.providers {
        let key = match p.api_key.as_deref().map(str::trim) {
            None => KeyChange::Keep,
            Some("") => KeyChange::Clear,
            Some(k) => KeyChange::Set(k.to_string()),
        };
        // Không ghi key vào lịch sử thao tác, chỉ vài ký tự cuối khi key hợp lệ.
        let key_log = match &key {
            KeyChange::Keep => serde_json::json!("keep"),
            KeyChange::Clear => serde_json::json!("clear"),
            KeyChange::Set(k) if recover::check_api_key(k).is_ok() => {
                serde_json::json!({ "hint": recover::api_key_hint(k) })
            }
            KeyChange::Set(_) => serde_json::json!("invalid"),
        };
        let provider: MailProvider = p.provider.into();
        log.push(serde_json::json!({
            "provider": provider.code(),
            "enabled": p.enabled,
            "apiKey": key_log,
            "priority": p.priority,
            "dayLimit": p.day_limit,
            "monthLimit": p.month_limit,
        }));
        providers.push((
            provider,
            ProviderChange {
                enabled: p.enabled,
                key,
                priority: p.priority,
                day_limit: p.day_limit,
                month_limit: p.month_limit,
            },
        ));
    }
    let request = serde_json::json!({
        "enabled": req.enabled,
        "sender": req.sender.trim(),
        "providers": log,
    });
    let change = SettingsChange {
        enabled: req.enabled,
        sender: req.sender,
        providers,
    };
    let r = async {
        match email::save_settings(&a.shared, change, &actor.0).await {
            Ok(s) => Ok(out(&a, s)),
            Err(SettingsError::Invalid(e)) => Err(err(e)),
            Err(SettingsError::Store(e)) => Err(e.into()),
        }
    }
    .await;
    done(&a, &actor, "email.settings", None, request, r).await
}

#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct EmailTestReq {
    /// Địa chỉ nhận thư thử.
    to: String,
    /// Gửi qua đúng dịch vụ này (có key là được, không cần đang bật); không gửi hay null: đi như thư thật.
    #[serde(default)]
    provider: Option<ProviderCode>,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
pub struct EmailTestOut {
    pub to: String,
    /// Dịch vụ đã nhận thư.
    pub provider: ProviderCode,
}

/// Gửi một thư thử bằng key và địa chỉ gửi đang lưu (cả khi công tắc chung tắt), để kiểm key và tên miền của từng dịch vụ.
#[utoipa::path(post, path = "/email-settings/test", tag = "Hệ thống",
    request_body = EmailTestReq,
    responses(
        (status = 200, body = ApiResponse<EmailTestOut>),
        (status = 400, description = "Chưa có key, chưa bật dịch vụ nào, địa chỉ sai, dịch vụ từ chối (`details.reply`: lời dịch vụ trả)", body = ApiErrorBody),
    ))]
pub(crate) async fn test(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<EmailTestReq>,
) -> ApiResult<EmailTestOut> {
    let to = req.to.trim().to_string();
    let provider: Option<MailProvider> = req.provider.map(Into::into);
    let r = match email::send_test(&a.shared, &to, provider).await {
        Ok(via) => Ok(EmailTestOut {
            to: to.clone(),
            provider: via.into(),
        }),
        Err(f) => {
            let e = err(f.error);
            Err(match f.detail {
                Some(d) => e.with_details(serde_json::json!({ "reply": d })),
                None => e,
            })
        }
    };
    done(
        &a,
        &actor,
        "email.test",
        None,
        serde_json::json!({ "to": to, "provider": provider.map(MailProvider::code) }),
        r,
    )
    .await
}
