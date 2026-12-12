//! Gửi email (Resend) cho Quên mật khẩu (docs/rules/recover.md, docs/rules/admin.md#gửi-email): công tắc, key, địa chỉ
//! gửi, gửi thử. Key không bao giờ trả về (chỉ vài ký tự cuối), lịch sử thao tác cũng chỉ ghi vài ký tự cuối.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use utoipa::ToSchema;

use game_core::recover::{self, RecoverError};
use game_server::email::{self, EmailStatus, KeyChange, SettingsError};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, ErrorCode};
use super::Admin;

fn err(e: RecoverError) -> ApiError {
    ApiError::new(ErrorCode::Invalid, &e)
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct EmailSettingsOut {
    /// Công tắc gửi thư.
    pub enabled: bool,
    /// Quên mật khẩu đang chạy thật: công tắc bật và có đủ key, địa chỉ gửi.
    pub active: bool,
    #[schema(example = "Anh Hùng Loạn Thế <no-reply@anhhungloanthe.com>")]
    pub sender: String,
    pub has_key: bool,
    /// Vài ký tự cuối của key (server không trả key).
    pub key_hint: Option<String>,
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
        has_key: s.has_key,
        key_hint: s.key_hint,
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
    Ok(Json(out(&a, a.shared.email.status())))
}

#[derive(Deserialize, ToSchema)]
#[serde(deny_unknown_fields, rename_all = "camelCase")]
pub(crate) struct EmailSettingsReq {
    enabled: bool,
    /// `no-reply@tên-miền` hay `Tên <no-reply@tên-miền>`; tên miền phải đã xác minh trên Resend.
    #[serde(default)]
    sender: String,
    /// Key mới; không gửi hay null: giữ key cũ; chuỗi rỗng: xoá key.
    #[serde(default)]
    api_key: Option<String>,
}

/// Lưu cấu hình; có hiệu lực ngay. Bật cần có key và địa chỉ gửi đúng.
#[utoipa::path(put, path = "/email-settings", tag = "Hệ thống",
    request_body = EmailSettingsReq,
    responses(
        (status = 200, body = ApiResponse<EmailSettingsOut>),
        (status = 400, description = "Key hay địa chỉ gửi sai, bật khi chưa có key", body = ApiErrorBody),
    ))]
pub(crate) async fn set(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<EmailSettingsReq>,
) -> ApiResult<EmailSettingsOut> {
    let key = match req.api_key.as_deref().map(str::trim) {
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
    let request = serde_json::json!({
        "enabled": req.enabled,
        "sender": req.sender.trim(),
        "apiKey": key_log,
    });
    let r = async {
        match email::set_settings(&a.shared, req.enabled, &req.sender, key, &actor.0).await {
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
}

#[derive(Debug, Clone, Serialize, ToSchema)]
pub struct EmailTestOut {
    pub to: String,
}

/// Gửi một thư thử bằng key và địa chỉ gửi đang lưu (cả khi công tắc tắt), để kiểm key và tên miền trên Resend.
#[utoipa::path(post, path = "/email-settings/test", tag = "Hệ thống",
    request_body = EmailTestReq,
    responses(
        (status = 200, body = ApiResponse<EmailTestOut>),
        (status = 400, description = "Chưa có key, địa chỉ sai, Resend từ chối (`details.resend`: lời Resend trả)", body = ApiErrorBody),
    ))]
pub(crate) async fn test(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<EmailTestReq>,
) -> ApiResult<EmailTestOut> {
    let to = req.to.trim().to_string();
    let r = match email::send_test(&a.shared, &to).await {
        Ok(()) => Ok(EmailTestOut { to: to.clone() }),
        Err(f) => {
            let e = err(f.error);
            Err(match f.detail {
                Some(d) => e.with_details(serde_json::json!({ "resend": d })),
                None => e,
            })
        }
    };
    done(
        &a,
        &actor,
        "email.test",
        None,
        serde_json::json!({ "to": to }),
        r,
    )
    .await
}
