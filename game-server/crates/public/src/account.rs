//! Đăng nhập, xem tài khoản, đăng xuất trên web (`docs/rules/public-api.md#đăng-nhập`): `POST /account/login`,
//! `GET /account/me`, `POST /account/logout`. Đăng nhập dùng đúng code của gói Login (`accounts::login_checked`): cùng
//! chuẩn hoá tên, băm qua semaphore chung, cùng câu báo, từ chối tài khoản đang khoá bằng câu khoá của game.

use std::time::Instant;

use axum::extract::State;
use axum::http::{header, HeaderMap, HeaderValue, StatusCode};
use axum::response::{IntoResponse, Response};
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;

use game_core::action::Msg;
use game_core::common::Gender;
use game_core::model::Account;
use game_core::rules::WebError;
use game_server::accounts::{self, LoginError};

use super::api::{ApiError, Body};
use super::ip::ClientIp;
use super::session::{self, Keys};
use super::Public;

/// Không derive `Debug`: có mật khẩu.
#[derive(Deserialize, Default)]
#[serde(deny_unknown_fields, default)]
pub(crate) struct LoginReq {
    username: String,
    password: String,
}

#[derive(Serialize)]
pub(crate) struct LoggedIn {
    username: String,
}

/// Nhân vật của tài khoản (mỗi tài khoản một nhân vật).
#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct CharacterOut {
    name: String,
    level: u16,
    /// Tên hệ trong world.toml ("Hỏa", "Lôi", "Thủy"); trống khi không có.
    element: String,
    /// "Nam", "Nữ" (`names.gender.*`).
    gender: String,
    xu: u64,
    xu_khoa: u64,
    luong: u64,
    /// Tên bản đồ đang đứng (trống khi không có trong dữ liệu).
    map: String,
    online: bool,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct Me {
    username: String,
    full_name: String,
    /// Gmail đầy đủ: chỉ chủ tài khoản đọc được.
    email: String,
    /// `yyyy-MM-dd`.
    birthday: String,
    /// `null` khi chưa tạo nhân vật trong game.
    character: Option<CharacterOut>,
}

fn with_cookie(mut res: Response, value: String) -> Response {
    if let Ok(v) = HeaderValue::from_str(&value) {
        res.headers_mut().append(header::SET_COOKIE, v);
    }
    res
}

fn keys(p: &Public) -> Result<&Keys, ApiError> {
    p.keys
        .as_ref()
        .ok_or_else(|| ApiError::of(StatusCode::SERVICE_UNAVAILABLE, &WebError::SessionsOff))
}

pub(crate) async fn login(
    State(p): State<Public>,
    Extension(ClientIp(ip, counted)): Extension<ClientIp>,
    Body(req): Body<LoginReq>,
) -> Response {
    let keys = match keys(&p) {
        Ok(k) => k,
        Err(e) => return e.into_response(),
    };
    if counted {
        if let Some(wait) = p.fails.blocked(ip, Instant::now()) {
            let mut res = ApiError::of(StatusCode::TOO_MANY_REQUESTS, &WebError::TooManyFails)
                .into_response();
            res.headers_mut()
                .insert(header::RETRY_AFTER, HeaderValue::from(wait));
            return res;
        }
    }
    let now = (p.shared.clock)();
    let result = accounts::login_checked(
        p.shared.store.as_ref(),
        &p.shared.hashing,
        &req.username,
        &req.password,
        now,
    )
    .await;
    p.shared.history.login(game_server::history::login_row(
        now,
        game_core::rules::normalize_username(&req.username),
        game_core::history::LoginChannel::Web,
        result
            .as_ref()
            .map_or_else(|e| e.result(), |_| game_core::history::LoginResult::Ok),
        ip,
        None,
        None,
    ));
    match result {
        Ok(a) => {
            tracing::info!("[web {ip}] đăng nhập {}", a.username);
            let token = keys.issue(&a, now);
            let res = Json(LoggedIn {
                username: a.username,
            })
            .into_response();
            with_cookie(res, session::cookie(Some(&token), p.cookie_secure))
        }
        Err(e) => {
            let status = match e {
                LoginError::Empty => StatusCode::BAD_REQUEST,
                LoginError::Wrong => {
                    if counted {
                        p.fails.failed(ip, Instant::now());
                    }
                    StatusCode::UNAUTHORIZED
                }
                LoginError::Locked(_) => StatusCode::FORBIDDEN,
                LoginError::Server => StatusCode::INTERNAL_SERVER_ERROR,
            };
            ApiError::of(status, &e).into_response()
        }
    }
}

/// Tài khoản của cookie phiên, đọc lại từ database. Lỗi kèm cookie xoá phiên khi token không còn dùng được.
pub(crate) async fn session_account(p: &Public, headers: &HeaderMap) -> Result<Account, Response> {
    let keys = keys(p).map_err(IntoResponse::into_response)?;
    let clear = |status, msg: &dyn Msg| {
        with_cookie(
            ApiError::of(status, msg).into_response(),
            session::cookie(None, p.cookie_secure),
        )
    };
    let Some(token) = session::from_headers(headers) else {
        return Err(ApiError::of(StatusCode::UNAUTHORIZED, &WebError::NotLoggedIn).into_response());
    };
    let now = (p.shared.clock)();
    let Some(claims) = keys.verify(&token, now) else {
        return Err(clear(StatusCode::UNAUTHORIZED, &WebError::SessionEnded));
    };
    let found = p
        .shared
        .store
        .find_account(&claims.sub)
        .await
        .map_err(|e| ApiError::server(e).into_response())?;
    let Some(account) = found.filter(|a| keys.matches(&claims, a)) else {
        // Tài khoản đã xoá hay mật khẩu đã đổi.
        return Err(clear(StatusCode::UNAUTHORIZED, &WebError::SessionEnded));
    };
    if account.locked_at(now) {
        return Err(clear(StatusCode::FORBIDDEN, &accounts::locked(&account)));
    }
    Ok(account)
}

pub(crate) async fn me(State(p): State<Public>, headers: HeaderMap) -> Response {
    let a = match session_account(&p, &headers).await {
        Ok(a) => a,
        Err(res) => return res,
    };
    let character = match p.shared.store.character(&a.username).await {
        Ok(c) => c,
        Err(e) => return ApiError::server(e).into_response(),
    };
    let cat = p.shared.cat();
    let character = character.map(|c| CharacterOut {
        online: p.shared.presence.is_online(c.id),
        map: cat.map(c.map).map(|m| m.name.clone()).unwrap_or_default(),
        element: cat.element_name(c.element).unwrap_or_default().to_string(),
        // Mã lạ tính là nam như trước.
        gender: game_i18n::vi(&Gender::from_id(c.appearance[0]).unwrap_or(Gender::Male)),
        name: c.name,
        level: c.level,
        xu: c.xu,
        xu_khoa: c.xu_khoa,
        luong: c.luong,
    });
    Json(Me {
        username: a.username,
        full_name: a.full_name,
        email: a.email,
        birthday: a.birth_date,
        character,
    })
    .into_response()
}

/// Luôn thành công và xoá cookie (kể cả khi chưa đăng nhập hay chưa bật đăng nhập).
pub(crate) async fn logout(State(p): State<Public>) -> Response {
    with_cookie(
        Json(json!({ "ok": true })).into_response(),
        session::cookie(None, p.cookie_secure),
    )
}
