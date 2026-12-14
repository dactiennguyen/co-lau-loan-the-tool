//! Xác minh Gmail (docs/rules/verify.md, docs/rules/admin.md#xác-minh-gmail): trang luật riêng (bật cần phần Gửi email đang
//! chạy), xem và đổi dấu đã xác minh của từng tài khoản game.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;
use utoipa::ToSchema;

use game_core::admin::AdminError;
use game_core::model::Account;
use game_core::verify::{self as rules, VerifyRules};
use game_server::verify::{self, ChangeError, SettingsError};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, ErrorCode, PathArg};
use super::view::mask_email;
use super::Admin;

/// Luật xác minh (`core::verify::VerifyRules`).
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize, ToSchema)]
#[serde(deny_unknown_fields, rename_all = "camelCase")]
pub struct VerifyRulesDto {
    /// Công tắc xác minh.
    pub enabled: bool,
    /// `true`: chưa xác minh thì không vào được game; `false`: chỉ nhắc, có nút Để sau.
    pub required: bool,
    /// Một hòm Gmail xác minh được cho tối đa chừng này tài khoản; 0: không giới hạn.
    pub accounts_per_gmail: u32,
    pub resend_secs: u64,
    pub sends_per_hour: u32,
    /// 0: không giới hạn.
    pub sends_per_ip_hour: u32,
    pub wrong_max: u32,
    pub code_minutes: u64,
}

impl From<VerifyRules> for VerifyRulesDto {
    fn from(r: VerifyRules) -> Self {
        Self {
            enabled: r.enabled,
            required: r.required,
            accounts_per_gmail: r.accounts_per_gmail,
            resend_secs: r.resend_secs,
            sends_per_hour: r.sends_per_hour,
            sends_per_ip_hour: r.sends_per_ip_hour,
            wrong_max: r.wrong_max,
            code_minutes: r.code_minutes,
        }
    }
}

impl From<VerifyRulesDto> for VerifyRules {
    fn from(r: VerifyRulesDto) -> Self {
        Self {
            enabled: r.enabled,
            required: r.required,
            accounts_per_gmail: r.accounts_per_gmail,
            resend_secs: r.resend_secs,
            sends_per_hour: r.sends_per_hour,
            sends_per_ip_hour: r.sends_per_ip_hour,
            wrong_max: r.wrong_max,
            code_minutes: r.code_minutes,
        }
    }
}

/// Ngưỡng `[ít nhất, nhiều nhất]` của một ô số.
#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct VerifyBounds {
    pub accounts_per_gmail: [u64; 2],
    pub resend_secs: [u64; 2],
    pub sends_per_hour: [u64; 2],
    pub sends_per_ip_hour: [u64; 2],
    pub wrong_max: [u64; 2],
    pub code_minutes: [u64; 2],
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct VerifySettingsOut {
    pub rules: VerifyRulesDto,
    pub bounds: VerifyBounds,
    /// Đang hỏi người chơi thật: công tắc bật và Gửi email đang chạy.
    pub active: bool,
    /// Gửi email đang chạy (`/email-settings`); chưa chạy thì không bật được.
    pub email_active: bool,
    /// Số tài khoản đã xác minh trên tổng số.
    pub verified: u64,
    pub accounts: u64,
    /// Chưa xác minh và không tự xác minh được với giới hạn đang lưu: không có Gmail, hay chung Gmail với nick khác. Cần
    /// quản trị viên đổi Gmail hay đánh dấu tay.
    pub stuck: u64,
    pub updated_at: Option<u64>,
    pub updated_by: Option<String>,
}

async fn out(a: &Admin) -> Result<VerifySettingsOut, ApiError> {
    let row = a.shared.verify.row();
    let per_gmail = a.shared.verify.rules().accounts_per_gmail;
    let n = a.shared.store.verify_counts(per_gmail).await?;
    let b = |(min, max)| [min, max];
    Ok(VerifySettingsOut {
        rules: a.shared.verify.rules().into(),
        bounds: VerifyBounds {
            accounts_per_gmail: b(rules::ACCOUNTS_PER_GMAIL),
            resend_secs: b(rules::RESEND_SECS),
            sends_per_hour: b(rules::SENDS_PER_HOUR),
            sends_per_ip_hour: b(rules::SENDS_PER_IP_HOUR),
            wrong_max: b(rules::WRONG_MAX),
            code_minutes: b(rules::CODE_MINUTES),
        },
        active: verify::active(&a.shared),
        email_active: a.shared.email.enabled(),
        verified: n.verified,
        accounts: n.total,
        stuck: n.stuck,
        updated_at: row.as_ref().map(|r| r.updated_at),
        updated_by: row.map(|r| r.updated_by),
    })
}

/// Luật xác minh Gmail đang dùng.
#[utoipa::path(get, path = "/email-verify", tag = "Hệ thống",
    responses((status = 200, body = ApiResponse<VerifySettingsOut>)))]
pub(crate) async fn get(State(a): State<Admin>) -> ApiResult<VerifySettingsOut> {
    Ok(Json(out(&a).await?))
}

/// Lưu luật; có hiệu lực ngay với lần đăng nhập sau, người đang chơi không bị đẩy ra.
#[utoipa::path(put, path = "/email-verify", tag = "Hệ thống",
    request_body = VerifyRulesDto,
    responses(
        (status = 200, body = ApiResponse<VerifySettingsOut>),
        (status = 400, description = "Số ngoài ngưỡng, bật khi Gửi email chưa chạy", body = ApiErrorBody),
    ))]
pub(crate) async fn set(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<VerifyRulesDto>,
) -> ApiResult<VerifySettingsOut> {
    let request = serde_json::to_value(&req).unwrap_or_default();
    let r = match verify::set_settings(&a.shared, req.into(), &actor.0).await {
        Ok(()) => out(&a).await,
        Err(SettingsError::Invalid(e)) => Err(ApiError::new(ErrorCode::Invalid, &e)),
        Err(SettingsError::Store(e)) => Err(e.into()),
    };
    done(&a, &actor, "email_verify.settings", None, request, r).await
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct AccountVerifyOut {
    pub username: String,
    pub email: String,
    /// ms Unix; `null`: chưa xác minh.
    pub email_verified_at: Option<u64>,
    /// Nhân vật của tài khoản; `null`: chưa tạo.
    pub character_id: Option<i64>,
    pub character_name: Option<String>,
}

async fn account(a: &Admin, acc: Account) -> Result<AccountVerifyOut, ApiError> {
    let c = a.shared.store.character(&acc.username).await?;
    Ok(AccountVerifyOut {
        username: acc.username,
        email: acc.email,
        email_verified_at: acc.email_verified_at,
        character_id: c.as_ref().map(|c| c.id),
        character_name: c.map(|c| c.name),
    })
}

/// Tra một tài khoản game (kể cả chưa tạo nhân vật): Gmail và dấu đã xác minh.
#[utoipa::path(get, path = "/accounts/{username}/email-verify", tag = "Tài khoản",
    params(("username" = String, Path, description = "Tên đăng nhập (không phân biệt hoa thường)")),
    responses(
        (status = 200, body = ApiResponse<AccountVerifyOut>),
        (status = 404, description = "Không có tài khoản", body = ApiErrorBody),
    ))]
pub(crate) async fn account_get(
    State(a): State<Admin>,
    PathArg(username): PathArg<String>,
) -> ApiResult<AccountVerifyOut> {
    let user = game_core::rules::normalize_username(&username);
    match a.shared.store.find_account(&user).await? {
        Some(acc) => Ok(Json(account(&a, acc).await?)),
        None => Err(ApiError::not_found(AdminError::NoAccount {
            username: user,
        })),
    }
}

#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct AccountVerifyReq {
    /// `true`: coi như đã xác minh; `false`: bỏ dấu, lần đăng nhập sau bị hỏi lại.
    verified: bool,
}

/// Đánh dấu tài khoản đã hay chưa xác minh Gmail. Không xét giới hạn số tài khoản mỗi hòm; không đẩy người chơi ra.
#[utoipa::path(post, path = "/accounts/{username}/email-verify", tag = "Tài khoản",
    params(("username" = String, Path, description = "Tên đăng nhập (không phân biệt hoa thường)")),
    request_body = AccountVerifyReq,
    responses(
        (status = 200, body = ApiResponse<AccountVerifyOut>),
        (status = 404, description = "Không có tài khoản", body = ApiErrorBody),
    ))]
pub(crate) async fn account_set(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(username): PathArg<String>,
    Body(req): Body<AccountVerifyReq>,
) -> ApiResult<AccountVerifyOut> {
    let user = game_core::rules::normalize_username(&username);
    let r = async {
        match verify::set_by_admin(&a.shared, &user, req.verified, a.now()).await? {
            Some(acc) => account(&a, acc).await,
            None => Err(ApiError::not_found(AdminError::NoAccount {
                username: user.clone(),
            })),
        }
    }
    .await;
    // Không dùng `done`: kết quả có Gmail đầy đủ, lịch sử thao tác chỉ ghi dấu xác minh.
    let logged = r
        .as_ref()
        .map(|v| json!({"username": v.username, "emailVerifiedAt": v.email_verified_at}))
        .map_err(Clone::clone);
    super::actions::record(
        &a,
        &actor.0,
        "account.email_verify",
        Some(format!("account:{user}")),
        &json!({ "verified": req.verified }),
        &logged,
    )
    .await;
    r.map(Json)
}

#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct AccountEmailReq {
    #[schema(example = "nguyenvanan@gmail.com")]
    email: String,
}

/// Đổi Gmail của tài khoản (người chơi không tự đổi được). Dấu đã xác minh bị bỏ, mã đã gửi tới Gmail cũ hết dùng.
#[utoipa::path(post, path = "/accounts/{username}/email", tag = "Tài khoản",
    params(("username" = String, Path, description = "Tên đăng nhập (không phân biệt hoa thường)")),
    request_body = AccountEmailReq,
    responses(
        (status = 200, body = ApiResponse<AccountVerifyOut>),
        (status = 400, description = "Không phải Gmail hợp lệ, Gmail nick khác đang dùng", body = ApiErrorBody),
        (status = 404, description = "Không có tài khoản", body = ApiErrorBody),
    ))]
pub(crate) async fn account_email(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(username): PathArg<String>,
    Body(req): Body<AccountEmailReq>,
) -> ApiResult<AccountVerifyOut> {
    let user = game_core::rules::normalize_username(&username);
    let old = a.shared.store.find_account(&user).await?;
    let r = async {
        match verify::change_email(&a.shared, &user, &req.email).await {
            Ok(Some(acc)) => account(&a, acc).await,
            Ok(None) => Err(ApiError::not_found(AdminError::NoAccount {
                username: user.clone(),
            })),
            Err(ChangeError::Email(e)) => Err(ApiError::new(ErrorCode::Invalid, &e)),
            Err(ChangeError::Store(e)) => Err(e.into()),
        }
    }
    .await;
    // Lịch sử thao tác chỉ ghi Gmail đã che.
    let logged = r
        .as_ref()
        .map(|v| json!({"username": v.username, "email": mask_email(&v.email)}))
        .map_err(Clone::clone);
    super::actions::record(
        &a,
        &actor.0,
        "account.email",
        Some(format!("account:{user}")),
        &json!({
            "from": old.map(|o| mask_email(&o.email)),
            "to": mask_email(req.email.trim()),
        }),
        &logged,
    )
    .await;
    r.map(Json)
}
