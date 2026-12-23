//! Xác minh và đổi Gmail trên trang Tài khoản (`docs/rules/public-api.md#gmail`, luật: `docs/rules/verify.md#trên-web`):
//! `POST /account/verify/send` (gửi mã tới Gmail đang dùng), `POST /account/verify` (nhập mã), `POST /account/email/send`
//! (mật khẩu + Gmail mới: gửi mã tới Gmail mới, và tới Gmail cũ đã xác minh), `POST /account/email` (nhập mã: đổi).
//! Mọi đường dẫn cần cookie phiên.
//! Mã, giới hạn, thư: `game_server::verify`.

use axum::extract::State;
use axum::http::{header, HeaderMap, HeaderValue, StatusCode};
use axum::response::{IntoResponse, Response};
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;

use game_core::common::time::HOUR_MS;
use game_core::recover::RecoverError;
use game_core::verify::VerifyError;
use game_server::verify::{self, Refused};

use super::account::{check_current, session_account};
use super::api::{ApiError, Body};
use super::ip::ClientIp;
use super::Public;

#[derive(Deserialize, Default)]
#[serde(deny_unknown_fields, default)]
pub(crate) struct CodeReq {
    code: String,
}

/// Thân của `POST /account/email/send`. Không derive `Debug`: có mật khẩu.
#[derive(Deserialize, Default)]
#[serde(deny_unknown_fields, default)]
pub(crate) struct EmailSendReq {
    /// Mật khẩu hiện tại.
    password: String,
    /// Gmail mới.
    email: String,
}

#[derive(Deserialize, Default)]
#[serde(deny_unknown_fields, default, rename_all = "camelCase")]
pub(crate) struct EmailReq {
    /// Gmail mới, như lúc xin mã.
    email: String,
    /// Mã gửi tới Gmail mới.
    code: String,
    /// Mã gửi tới Gmail cũ; cần khi Gmail cũ đã xác minh (`oldEmail` của lần xin mã).
    old_code: String,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct CodeSent {
    /// Gmail nhận mã, đã che.
    email: String,
    /// Đổi Gmail: Gmail cũ đã che khi cũng gửi mã xác nhận tới đó (Gmail cũ đã xác minh); không có thì không cần mã đó.
    #[serde(skip_serializing_if = "Option::is_none")]
    old_email: Option<String>,
    /// Giây tới lúc được xin mã mới.
    resend_after: u64,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct EmailOut {
    /// Gmail của tài khoản (đầy đủ, chỉ chủ tài khoản đọc được).
    email: String,
    email_verified: bool,
}

/// Mã HTTP, ô sai và giây cho `Retry-After` của một lỗi.
fn status_of(r: &Refused) -> (StatusCode, Option<&'static str>, Option<u64>) {
    match r {
        Refused::Verify(e) => match e {
            VerifyError::AlreadyVerified | VerifyError::GmailUsed | VerifyError::NoGmail => {
                (StatusCode::CONFLICT, None, None)
            }
            VerifyError::Off | VerifyError::WebOff | VerifyError::ChangeOff => {
                (StatusCode::SERVICE_UNAVAILABLE, None, None)
            }
            VerifyError::LoginAgain => (StatusCode::UNAUTHORIZED, None, None),
            VerifyError::SameGmail => (StatusCode::BAD_REQUEST, Some("email"), None),
            VerifyError::TooManySends { minutes } => {
                (StatusCode::TOO_MANY_REQUESTS, None, Some(minutes * 60))
            }
            VerifyError::ChangeTooSoon { hours } => (
                StatusCode::TOO_MANY_REQUESTS,
                None,
                Some(hours * (HOUR_MS / 1000)),
            ),
            // Lỗi của trang quản trị, không có ở đây.
            VerifyError::EmailOff | VerifyError::OutOfRange { .. } => {
                (StatusCode::BAD_REQUEST, None, None)
            }
        },
        Refused::Email(_) => (StatusCode::BAD_REQUEST, Some("email"), None),
        Refused::OldCode(e) => match e {
            RecoverError::TooManyWrong => (StatusCode::TOO_MANY_REQUESTS, Some("oldCode"), None),
            _ => (StatusCode::BAD_REQUEST, Some("oldCode"), None),
        },
        Refused::Code(e) => match e {
            RecoverError::TooSoon { secs } => (StatusCode::TOO_MANY_REQUESTS, None, Some(*secs)),
            RecoverError::TooManyWrong | RecoverError::Busy => {
                (StatusCode::TOO_MANY_REQUESTS, None, None)
            }
            RecoverError::SendFailed => (StatusCode::BAD_GATEWAY, None, None),
            RecoverError::CodeEmpty | RecoverError::CodeWrong | RecoverError::CodeExpired => {
                (StatusCode::BAD_REQUEST, Some("code"), None)
            }
            _ => (StatusCode::BAD_REQUEST, None, None),
        },
        // Chỉ có trong game (đặt lại mã khoá đồ).
        Refused::PinLock(_) => (StatusCode::BAD_REQUEST, None, None),
        Refused::Store(_) => (StatusCode::INTERNAL_SERVER_ERROR, None, None),
    }
}

fn error(r: Refused) -> Response {
    let msg = match &r {
        Refused::Store(e) => return ApiError::server(e).into_response(),
        Refused::Verify(e) => e as &dyn game_core::action::Msg,
        Refused::Email(e) => e,
        Refused::PinLock(e) => e,
        Refused::Code(e) | Refused::OldCode(e) => e,
    };
    let (status, field, retry) = status_of(&r);
    let mut err = ApiError::of(status, msg);
    if let Some(f) = field {
        err = err.with_details(json!({ "field": f }));
    }
    let mut res = err.into_response();
    if let Some(secs) = retry {
        res.headers_mut()
            .insert(header::RETRY_AFTER, HeaderValue::from(secs));
    }
    res
}

/// Đã gửi mã (tới `email`, và tới `old_email` khi đổi Gmail đã xác minh): chờ `resendSecs` của luật hiện tại mới xin được
/// mã mới.
fn sent(p: &Public, email: String, old_email: Option<String>) -> Response {
    Json(CodeSent {
        email,
        old_email,
        resend_after: p.shared.verify.rules().resend_secs,
    })
    .into_response()
}

/// Gửi mã tới Gmail đang dùng để xác minh. Đã xác minh: 409; xác minh tắt: 503.
pub(crate) async fn verify_send(
    State(p): State<Public>,
    Extension(ClientIp(ip, counted)): Extension<ClientIp>,
    headers: HeaderMap,
) -> Response {
    let account = match session_account(&p, &headers).await {
        Ok(a) => a,
        Err(res) => return res,
    };
    if account.email_verified_at.is_some() {
        return error(VerifyError::AlreadyVerified.into());
    }
    if !verify::active(&p.shared) {
        return error(VerifyError::WebOff.into());
    }
    let now = (p.shared.clock)();
    let ip = counted.then_some(ip);
    match verify::send_code(&p.shared, &account.username, ip, now).await {
        Ok(email) => sent(&p, email, None),
        // Vừa tắt hay vừa xác minh ở nơi khác giữa hai lần đọc.
        Err(Refused::Verify(VerifyError::Off)) => error(VerifyError::WebOff.into()),
        Err(e) => error(e),
    }
}

/// Nhập mã xác minh.
pub(crate) async fn verify_code(
    State(p): State<Public>,
    headers: HeaderMap,
    Body(req): Body<CodeReq>,
) -> Response {
    let account = match session_account(&p, &headers).await {
        Ok(a) => a,
        Err(res) => return res,
    };
    if account.email_verified_at.is_some() {
        return error(VerifyError::AlreadyVerified.into());
    }
    if !verify::active(&p.shared) {
        return error(VerifyError::WebOff.into());
    }
    let now = (p.shared.clock)();
    match verify::confirm(&p.shared, &account.username, &req.code, now).await {
        Ok(()) => {
            tracing::info!("[web] {} xác minh Gmail", account.username);
            Json(EmailOut {
                email: account.email,
                email_verified: true,
            })
            .into_response()
        }
        Err(Refused::Verify(VerifyError::Off)) => error(VerifyError::WebOff.into()),
        Err(e) => error(e),
    }
}

/// Xin đổi Gmail: kiểm mật khẩu hiện tại rồi gửi mã tới Gmail mới (và tới Gmail cũ đã xác minh).
pub(crate) async fn email_send(
    State(p): State<Public>,
    Extension(ClientIp(ip, counted)): Extension<ClientIp>,
    headers: HeaderMap,
    Body(req): Body<EmailSendReq>,
) -> Response {
    let account = match session_account(&p, &headers).await {
        Ok(a) => a,
        Err(res) => return res,
    };
    // Gmail sai dạng thì báo trước, không tốn một lần nhập mật khẩu.
    if let Err(e) = game_core::verify::check_gmail(&req.email) {
        return error(Refused::Email(e));
    }
    if let Err(res) = check_current(
        &p,
        (ip, counted),
        &account.username,
        &req.password,
        "password",
    )
    .await
    {
        return res;
    }
    let now = (p.shared.clock)();
    let at = counted.then_some(ip);
    match verify::send_change_code(&p.shared, &account, &req.email, at, now).await {
        Ok(s) => sent(&p, s.email, s.old_email),
        Err(e) => error(e),
    }
}

/// Nhập mã đổi Gmail: đổi sang Gmail mới, coi như đã xác minh.
pub(crate) async fn email_change(
    State(p): State<Public>,
    Extension(ClientIp(ip, _)): Extension<ClientIp>,
    headers: HeaderMap,
    Body(req): Body<EmailReq>,
) -> Response {
    let account = match session_account(&p, &headers).await {
        Ok(a) => a,
        Err(res) => return res,
    };
    let now = (p.shared.clock)();
    let user = &account.username;
    match verify::confirm_change(&p.shared, user, &req.email, &req.code, &req.old_code, now).await {
        Ok(a) => {
            tracing::info!("[web {ip}] {} đổi Gmail", a.username);
            Json(EmailOut {
                email: a.email,
                email_verified: a.email_verified_at.is_some(),
            })
            .into_response()
        }
        Err(e) => error(e),
    }
}
