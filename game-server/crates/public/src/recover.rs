//! Quên mật khẩu trên web (`docs/rules/public-api.md#quên-mật-khẩu`, luật: `docs/rules/recover.md`):
//! `GET /account/forgot` (bật hay tắt), `POST /account/forgot` (gửi mã tới Gmail), `POST /account/reset` (đặt lại bằng mã).
//! Gửi thư, mã, giới hạn: `game_server::email`.

use axum::extract::State;
use axum::http::{header, HeaderValue, StatusCode};
use axum::response::{IntoResponse, Response};
use axum::Json;
use serde::{Deserialize, Serialize};
use serde_json::json;

use game_core::action::Msg;
use game_core::recover::RecoverError;
use game_server::email::{self, ForgotError, ResetError, ResetField};

use super::api::{ApiError, Body};
use super::Public;

#[derive(Serialize)]
pub(crate) struct ForgotStatus {
    enabled: bool,
}

#[derive(Deserialize, Default)]
#[serde(deny_unknown_fields, default)]
pub(crate) struct ForgotReq {
    username: String,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct CodeSentOut {
    username: String,
    /// Gmail đã che.
    email: String,
    resend_after: u64,
}

/// Không derive `Debug`: có mật khẩu.
#[derive(Deserialize, Default)]
#[serde(deny_unknown_fields, default)]
pub(crate) struct ResetReq {
    username: String,
    code: String,
    password: String,
    confirm: String,
}

#[derive(Serialize)]
pub(crate) struct ResetDone {
    username: String,
}

fn field(f: ResetField) -> serde_json::Value {
    json!({ "field": f.name() })
}

/// Mã HTTP và ô sai của một lỗi.
fn status_of(e: &RecoverError) -> (StatusCode, Option<ResetField>) {
    match e {
        RecoverError::Off => (StatusCode::SERVICE_UNAVAILABLE, None),
        RecoverError::UsernameEmpty | RecoverError::NoEmail => {
            (StatusCode::BAD_REQUEST, Some(ResetField::Username))
        }
        RecoverError::NoAccount => (StatusCode::NOT_FOUND, Some(ResetField::Username)),
        RecoverError::TooSoon { .. } | RecoverError::TooManyWrong | RecoverError::Busy => {
            (StatusCode::TOO_MANY_REQUESTS, None)
        }
        RecoverError::SendFailed => (StatusCode::BAD_GATEWAY, None),
        RecoverError::CodeEmpty | RecoverError::CodeWrong | RecoverError::CodeExpired => {
            (StatusCode::BAD_REQUEST, Some(ResetField::Code))
        }
        // Lỗi của trang quản trị, không có ở đây.
        RecoverError::ApiKeyLength { .. }
        | RecoverError::ApiKeyChars
        | RecoverError::NoApiKey
        | RecoverError::FromInvalid
        | RecoverError::TestToInvalid => (StatusCode::BAD_REQUEST, None),
    }
}

fn error(e: &RecoverError) -> Response {
    let (status, f) = status_of(e);
    let mut err = ApiError::of(status, e);
    if let Some(f) = f {
        err = err.with_details(field(f));
    }
    let mut res = err.into_response();
    if let RecoverError::TooSoon { secs } = e {
        res.headers_mut()
            .insert(header::RETRY_AFTER, HeaderValue::from(*secs));
    }
    res
}

pub(crate) async fn status(State(p): State<Public>) -> Json<ForgotStatus> {
    Json(ForgotStatus {
        enabled: p.shared.email.enabled(),
    })
}

pub(crate) async fn forgot(State(p): State<Public>, Body(req): Body<ForgotReq>) -> Response {
    let now = (p.shared.clock)();
    match email::request_code(&p.shared, &req.username, now).await {
        Ok(s) => Json(CodeSentOut {
            username: s.username,
            email: s.email,
            resend_after: s.resend_after,
        })
        .into_response(),
        Err(ForgotError::Recover(e)) => error(&e),
        Err(ForgotError::Store(e)) => ApiError::server(e).into_response(),
    }
}

pub(crate) async fn reset(State(p): State<Public>, Body(req): Body<ResetReq>) -> Response {
    let now = (p.shared.clock)();
    let r = email::reset(
        &p.shared,
        &req.username,
        &req.code,
        &req.password,
        &req.confirm,
        now,
    )
    .await;
    match r {
        Ok(username) => Json(ResetDone { username }).into_response(),
        Err(ResetError::Code(e)) => error(&e),
        Err(ResetError::Field(f, msg)) => {
            let msg: &dyn Msg = &*msg;
            let status = if f == ResetField::Username && msg.key() == RecoverError::NoAccount.key()
            {
                StatusCode::NOT_FOUND
            } else {
                StatusCode::BAD_REQUEST
            };
            ApiError::of(status, msg)
                .with_details(field(f))
                .into_response()
        }
        Err(ResetError::Store(e)) => ApiError::server(e).into_response(),
    }
}
