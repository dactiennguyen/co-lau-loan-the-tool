//! Mã giới thiệu trên trang Tài khoản (`docs/rules/referral.md#trên-web`), cần cookie phiên. Không nói Kim hay tỉ lệ, như
//! trang Donate:
//! - `GET /referral`: mã của mình, người đã giới thiệu mình, số người đã nhập mã.
//! - `POST /referral {code}`: nhập mã; trả như `GET`.

use axum::extract::State;
use axum::http::{HeaderMap, StatusCode};
use axum::response::{IntoResponse, Response};
use axum::Json;
use serde::{Deserialize, Serialize};
use serde_json::json;

use game_core::referral::ReferralError;
use game_server::referral;

use super::account::session_account;
use super::api::{ApiError, Body};
use super::Public;

#[derive(Serialize, Default)]
#[serde(rename_all = "camelCase")]
struct ReferralOut {
    enabled: bool,
    /// `null` khi chưa có nhân vật.
    code: Option<String>,
    /// Tên người giới thiệu mình.
    inviter: Option<String>,
    can_enter: bool,
    /// Vì sao không nhập được mã; `null` khi nhập được hay đã nhập rồi.
    refused: Option<String>,
    invited: u64,
}

#[derive(Deserialize, Default)]
#[serde(deny_unknown_fields, default)]
pub(crate) struct EnterReq {
    code: String,
}

async fn show(p: &Public, id: Option<i64>) -> Response {
    if !p.shared.cat().referral.enabled {
        return Json(ReferralOut::default()).into_response();
    }
    let Some(id) = id else {
        return Json(ReferralOut {
            enabled: true,
            refused: Some(game_i18n::vi(&ReferralError::NoCharacter)),
            ..ReferralOut::default()
        })
        .into_response();
    };
    match referral::view(&p.shared, id).await {
        Ok(v) => Json(ReferralOut {
            enabled: true,
            code: Some(v.code),
            can_enter: v.entry.is_ok(),
            refused: match &v.entry {
                Err(e) if v.inviter.is_none() => Some(game_i18n::vi(e)),
                _ => None,
            },
            inviter: v.inviter,
            invited: v.invited.total,
        })
        .into_response(),
        Err(e) => ApiError::server(e).into_response(),
    }
}

/// Mã nhân vật của tài khoản đang đăng nhập (`None`: chưa có nhân vật).
async fn character(p: &Public, headers: &HeaderMap) -> Result<Option<i64>, Response> {
    let a = session_account(p, headers).await?;
    match p.shared.store.character(&a.username).await {
        Ok(c) => Ok(c.map(|c| c.id)),
        Err(e) => Err(ApiError::server(e).into_response()),
    }
}

pub(crate) async fn get(State(p): State<Public>, headers: HeaderMap) -> Response {
    match character(&p, &headers).await {
        Ok(id) => show(&p, id).await,
        Err(res) => res,
    }
}

pub(crate) async fn enter(
    State(p): State<Public>,
    headers: HeaderMap,
    Body(req): Body<EnterReq>,
) -> Response {
    let id = match character(&p, &headers).await {
        Ok(id) => id,
        Err(res) => return res,
    };
    let entered = match id {
        Some(id) => referral::enter(&p.shared, id, &req.code).await,
        None => Ok(Err(ReferralError::NoCharacter)),
    };
    match entered {
        Ok(Ok(_)) => show(&p, id).await,
        Ok(Err(e)) => ApiError::of(StatusCode::BAD_REQUEST, &e)
            .with_details(json!({ "field": "code" }))
            .into_response(),
        Err(e) => ApiError::server(e).into_response(),
    }
}
