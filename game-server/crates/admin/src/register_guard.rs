//! Chống lập nick (docs/rules/register-guard.md, docs/rules/admin.md#chống-lập-nick): captcha khi đăng ký và khi đăng
//! nhập, trong game và trên web; giới hạn nick mới theo IP, dải IP, cả server; chặn dò mật khẩu.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use utoipa::ToSchema;

use game_core::register_guard::{CaptchaWhen, GuardRules, LoginWhen};
use game_server::register_guard::{self as guard, SettingsError};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, ErrorCode};
use super::Admin;

/// Khi nào hỏi mã.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub enum CaptchaWhenDto {
    /// Mọi lần đăng ký.
    Always,
    /// Chỉ khi dải IP /24 đã lập từ `suspiciousAfter` nick trong giờ qua.
    Suspicious,
}

/// Khi nào hỏi mã lúc đăng nhập.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub enum LoginWhenDto {
    /// Mọi lần đăng nhập (trong game: trừ lần tự nối lại kèm vé còn hạn).
    Always,
    /// Chỉ khi IP đã đăng nhập sai từ `loginFailsAfter` lần trong giờ qua.
    AfterFails,
}

/// Luật chống lập nick (`core::register_guard::GuardRules`).
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize, ToSchema)]
#[serde(deny_unknown_fields, rename_all = "camelCase")]
pub struct GuardRulesDto {
    pub captcha_game: bool,
    pub captcha_web: bool,
    pub captcha_when: CaptchaWhenDto,
    pub suspicious_after: u32,
    pub captcha_length: u32,
    pub captcha_secs: u64,
    /// 0: không giới hạn.
    pub per_ip_hour: u32,
    /// 0: không giới hạn.
    pub per_subnet_hour: u32,
    /// 0: không giới hạn.
    pub total_hour: u32,
    /// Hỏi mã khi đăng nhập trong game. Bản game chưa có ô mã đăng nhập thì không đăng nhập được lúc bị hỏi.
    pub captcha_login_game: bool,
    /// Hỏi mã khi đăng nhập trên web.
    pub captcha_login_web: bool,
    pub login_when: LoginWhenDto,
    pub login_fails_after: u32,
    /// Chặn dò mật khẩu: lần sai tên hay mật khẩu mỗi IP trong `loginLockMinutes`; đủ thì IP đó bị từ chối đăng nhập tới
    /// khi lần sai cũ ra khỏi khoảng. 0: không giới hạn.
    pub login_ip_fails: u32,
    /// Như trên, theo tài khoản (mọi IP cộng lại; lần đăng nhập trong game kèm vé còn hạn vẫn được kiểm mật khẩu). 0:
    /// không giới hạn.
    pub login_account_fails: u32,
    /// Khoảng đếm của hai giới hạn trên, phút.
    pub login_lock_minutes: u32,
}

impl From<GuardRules> for GuardRulesDto {
    fn from(r: GuardRules) -> Self {
        Self {
            captcha_game: r.captcha_game,
            captcha_web: r.captcha_web,
            captcha_when: match r.captcha_when {
                CaptchaWhen::Always => CaptchaWhenDto::Always,
                CaptchaWhen::Suspicious => CaptchaWhenDto::Suspicious,
            },
            suspicious_after: r.suspicious_after,
            captcha_length: r.captcha_length,
            captcha_secs: r.captcha_secs,
            per_ip_hour: r.per_ip_hour,
            per_subnet_hour: r.per_subnet_hour,
            total_hour: r.total_hour,
            captcha_login_game: r.captcha_login_game,
            captcha_login_web: r.captcha_login_web,
            login_when: match r.login_when {
                LoginWhen::Always => LoginWhenDto::Always,
                LoginWhen::AfterFails => LoginWhenDto::AfterFails,
            },
            login_fails_after: r.login_fails_after,
            login_ip_fails: r.login_ip_fails,
            login_account_fails: r.login_account_fails,
            login_lock_minutes: r.login_lock_minutes,
        }
    }
}

impl From<GuardRulesDto> for GuardRules {
    fn from(r: GuardRulesDto) -> Self {
        Self {
            captcha_game: r.captcha_game,
            captcha_web: r.captcha_web,
            captcha_when: match r.captcha_when {
                CaptchaWhenDto::Always => CaptchaWhen::Always,
                CaptchaWhenDto::Suspicious => CaptchaWhen::Suspicious,
            },
            suspicious_after: r.suspicious_after,
            captcha_length: r.captcha_length,
            captcha_secs: r.captcha_secs,
            per_ip_hour: r.per_ip_hour,
            per_subnet_hour: r.per_subnet_hour,
            total_hour: r.total_hour,
            captcha_login_game: r.captcha_login_game,
            captcha_login_web: r.captcha_login_web,
            login_when: match r.login_when {
                LoginWhenDto::Always => LoginWhen::Always,
                LoginWhenDto::AfterFails => LoginWhen::AfterFails,
            },
            login_fails_after: r.login_fails_after,
            login_ip_fails: r.login_ip_fails,
            login_account_fails: r.login_account_fails,
            login_lock_minutes: r.login_lock_minutes,
        }
    }
}

/// Ngưỡng `[ít nhất, nhiều nhất]` của một ô số.
#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GuardBounds {
    pub suspicious_after: [u64; 2],
    pub captcha_length: [u64; 2],
    pub captcha_secs: [u64; 2],
    pub per_ip_hour: [u64; 2],
    pub per_subnet_hour: [u64; 2],
    pub total_hour: [u64; 2],
    pub login_fails_after: [u64; 2],
    pub login_ip_fails: [u64; 2],
    pub login_account_fails: [u64; 2],
    pub login_lock_minutes: [u64; 2],
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GuardSettingsOut {
    pub rules: GuardRulesDto,
    pub bounds: GuardBounds,
    /// Nick lập trong 1 giờ qua (trong game và trên web).
    pub signups_last_hour: u64,
    pub updated_at: Option<u64>,
    pub updated_by: Option<String>,
}

async fn out(a: &Admin) -> Result<GuardSettingsOut, ApiError> {
    let row = a.shared.guard.row();
    let [s, l, c, i, n, t, f, li, la, lm] = guard::bounds().map(|(_, (min, max))| [min, max]);
    Ok(GuardSettingsOut {
        rules: a.shared.guard.rules().into(),
        bounds: GuardBounds {
            suspicious_after: s,
            captcha_length: l,
            captcha_secs: c,
            per_ip_hour: i,
            per_subnet_hour: n,
            total_hour: t,
            login_fails_after: f,
            login_ip_fails: li,
            login_account_fails: la,
            login_lock_minutes: lm,
        },
        signups_last_hour: guard::signups_last_hour(&a.shared).await?,
        updated_at: row.as_ref().map(|r| r.updated_at),
        updated_by: row.map(|r| r.updated_by),
    })
}

/// Luật chống lập nick đang dùng.
#[utoipa::path(get, path = "/register-guard", tag = "Hệ thống",
    responses((status = 200, body = ApiResponse<GuardSettingsOut>)))]
pub(crate) async fn get(State(a): State<Admin>) -> ApiResult<GuardSettingsOut> {
    Ok(Json(out(&a).await?))
}

/// Lưu luật; có hiệu lực ngay với lần đăng ký, đăng nhập sau (bật captcha trong game: kết nối mới mới thấy ô mã).
#[utoipa::path(put, path = "/register-guard", tag = "Hệ thống",
    request_body = GuardRulesDto,
    responses(
        (status = 200, body = ApiResponse<GuardSettingsOut>),
        (status = 400, description = "Số ngoài ngưỡng", body = ApiErrorBody),
    ))]
pub(crate) async fn set(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<GuardRulesDto>,
) -> ApiResult<GuardSettingsOut> {
    let request = serde_json::to_value(&req).unwrap_or_default();
    let r = match guard::set_settings(&a.shared, req.into(), &actor.0).await {
        Ok(()) => out(&a).await,
        Err(SettingsError::Invalid(e)) => Err(ApiError::new(ErrorCode::Invalid, &e)),
        Err(SettingsError::Store(e)) => Err(e.into()),
    };
    done(&a, &actor, "register_guard.settings", None, request, r).await
}
