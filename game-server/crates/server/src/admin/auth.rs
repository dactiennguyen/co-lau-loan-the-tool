//! Token (Bearer) cho script, phiên cookie cho trang quản trị, chống CSRF bằng `X-Admin: 1`, giới hạn tần suất
//! (`docs/rules/admin.md#bảo-mật`).

use std::collections::{HashMap, VecDeque};
use std::sync::Mutex;
use std::time::{Duration, Instant};

use axum::extract::{Request, State};
use axum::http::{header, HeaderMap, HeaderValue, Method, StatusCode};
use axum::middleware::Next;
use axum::response::{IntoResponse, Response};
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use sha2::{Digest, Sha256};
use subtle::ConstantTimeEq;
use utoipa::ToSchema;

use super::error::{ApiError, Body};
use super::{actions, Admin, API_PREFIX};

pub const TOKEN_MIN: usize = 32;
pub const SESSION_COOKIE: &str = "cllt_admin";
/// 8 giờ.
pub const SESSION_TTL_MS: u64 = 8 * 3_600_000;
pub const SESSION_MAX: usize = 32;
/// Đăng nhập sai chừng này lần trong `LOGIN_WINDOW` thì `POST /login` trả 429.
pub const LOGIN_FAILS: usize = 5;
pub const LOGIN_WINDOW: Duration = Duration::from_secs(60);
/// Request API mỗi giây (cả cổng; phần tĩnh không tính), cho dồn tới `RATE_BURST`.
pub const RATE_PER_SEC: f64 = 20.0;
pub const RATE_BURST: f64 = 40.0;

/// Ai gọi lệnh: `"token"` hay `"session:<8 ký tự đầu sha256 mã phiên>"` (không bao giờ là mã phiên thật).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Actor(pub String);

#[derive(Default)]
pub struct Sessions {
    /// Mã phiên → hết hạn (ms Unix).
    live: Mutex<HashMap<String, u64>>,
    fails: Mutex<VecDeque<Instant>>,
    bucket: Mutex<Option<(f64, Instant)>>,
}

impl Sessions {
    fn live(&self) -> std::sync::MutexGuard<'_, HashMap<String, u64>> {
        self.live.lock().unwrap_or_else(|e| e.into_inner())
    }

    /// Tạo phiên mới; quá `SESSION_MAX` thì bỏ phiên sắp hết hạn nhất (cũ nhất).
    pub fn open(&self, now: u64) -> Option<(String, u64)> {
        let mut raw = [0u8; 32];
        getrandom::fill(&mut raw).ok()?;
        let id: String = raw.iter().map(|b| format!("{b:02x}")).collect();
        let expires = now + SESSION_TTL_MS;
        let mut live = self.live();
        live.retain(|_, &mut t| t > now);
        while live.len() >= SESSION_MAX {
            let oldest = live
                .iter()
                .min_by_key(|(_, &t)| t)
                .map(|(k, _)| k.clone())?;
            live.remove(&oldest);
        }
        live.insert(id.clone(), expires);
        Some((id, expires))
    }

    /// Hết hạn của phiên còn sống; phiên hết hạn bị dọn khi kiểm.
    pub fn check(&self, id: &str, now: u64) -> Option<u64> {
        let mut live = self.live();
        live.retain(|_, &mut t| t > now);
        live.get(id).copied()
    }

    pub fn close(&self, id: &str) {
        self.live().remove(id);
    }

    pub fn len(&self) -> usize {
        self.live().len()
    }

    pub fn is_empty(&self) -> bool {
        self.len() == 0
    }

    /// Đang bị chặn đăng nhập thì trả số giây còn phải chờ.
    fn blocked(&self, now: Instant) -> Option<u64> {
        let mut f = self.fails.lock().unwrap_or_else(|e| e.into_inner());
        while f
            .front()
            .is_some_and(|&t| now.duration_since(t) >= LOGIN_WINDOW)
        {
            f.pop_front();
        }
        (f.len() >= LOGIN_FAILS).then(|| {
            let first = *f.front().expect("có lần sai");
            (LOGIN_WINDOW - now.duration_since(first)).as_secs().max(1)
        })
    }

    fn failed(&self, now: Instant) {
        self.fails
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .push_back(now);
    }

    fn take(&self, now: Instant) -> bool {
        let mut b = self.bucket.lock().unwrap_or_else(|e| e.into_inner());
        let (tokens, at) = b.get_or_insert((RATE_BURST, now));
        *tokens = (*tokens + now.duration_since(*at).as_secs_f64() * RATE_PER_SEC).min(RATE_BURST);
        *at = now;
        if *tokens >= 1.0 {
            *tokens -= 1.0;
            true
        } else {
            false
        }
    }
}

pub fn token_ok(expected: &str, given: &str) -> bool {
    // So cả độ dài trong thời gian hằng: băm hai bên rồi so.
    let a = Sha256::digest(expected.as_bytes());
    let b = Sha256::digest(given.as_bytes());
    a.ct_eq(&b).into()
}

fn bearer(h: &HeaderMap) -> Option<&str> {
    h.get(header::AUTHORIZATION)?
        .to_str()
        .ok()?
        .strip_prefix("Bearer ")
        .map(str::trim)
}

pub(crate) fn cookie(h: &HeaderMap) -> Option<String> {
    h.get_all(header::COOKIE)
        .iter()
        .filter_map(|v| v.to_str().ok())
        .flat_map(|v| v.split(';'))
        .filter_map(|kv| kv.trim().split_once('='))
        .find(|(k, _)| *k == SESSION_COOKIE)
        .map(|(_, v)| v.to_string())
}

pub fn session_actor(id: &str) -> String {
    let h = Sha256::digest(id.as_bytes());
    let hex: String = h.iter().take(4).map(|b| format!("{b:02x}")).collect();
    format!("session:{hex}")
}

fn writes(m: &Method) -> bool {
    !matches!(*m, Method::GET | Method::HEAD | Method::OPTIONS)
}

/// Mọi đường dẫn có dữ liệu: Bearer đúng token, hay cookie phiên còn sống (request ghi cần thêm `X-Admin: 1`).
pub(crate) async fn require(
    State(a): State<Admin>,
    mut req: Request,
    next: Next,
) -> Result<Response, ApiError> {
    let h = req.headers();
    let actor = if let Some(t) = bearer(h) {
        if !token_ok(&a.token, t) {
            return Err(ApiError::unauthorized());
        }
        "token".to_string()
    } else if let Some(id) = cookie(h) {
        if a.sessions.check(&id, a.now()).is_none() {
            return Err(ApiError::unauthorized());
        }
        if writes(req.method()) && h.get("x-admin").and_then(|v| v.to_str().ok()) != Some("1") {
            return Err(ApiError::forbidden("Thiếu header X-Admin"));
        }
        session_actor(&id)
    } else {
        return Err(ApiError::unauthorized());
    };
    req.extensions_mut().insert(Actor(actor));
    Ok(next.run(req).await)
}

pub(crate) async fn rate(State(a): State<Admin>, req: Request, next: Next) -> Response {
    if !a.sessions.take(Instant::now()) {
        return ApiError::too_many("Quá nhiều request, thử lại sau").into_response();
    }
    next.run(req).await
}

#[derive(Deserialize, ToSchema)]
pub(crate) struct LoginReq {
    /// `GAME_ADMIN_TOKEN`.
    token: String,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct SessionInfo {
    /// Hết hạn phiên, ms Unix.
    expires_at: u64,
}

#[derive(Serialize, ToSchema)]
pub(crate) struct Done {
    #[schema(example = true)]
    ok: bool,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct Me {
    /// `"token"` hay `"session:<8 ký tự>"`.
    #[schema(example = "session:1a2b3c4d")]
    actor: String,
    /// Hết hạn phiên (ms Unix); `null` khi gọi bằng Bearer token.
    expires_at: Option<u64>,
}

fn set_cookie(value: &str, max_age: u64) -> HeaderValue {
    HeaderValue::from_str(&format!(
        "{SESSION_COOKIE}={value}; HttpOnly; SameSite=Strict; Path={API_PREFIX}; Max-Age={max_age}"
    ))
    .expect("cookie là ASCII")
}

/// Đăng nhập bằng token, nhận cookie phiên 8 giờ.
#[utoipa::path(
    post,
    path = "/auth/login",
    tag = "Đăng nhập",
    security(()),
    request_body = LoginReq,
    responses(
        (status = 200, description = "Đúng token; header Set-Cookie có phiên (HttpOnly)", body = super::api::ApiResponse<SessionInfo>),
        (status = 401, description = "Sai token", body = super::api::ApiErrorBody),
        (status = 429, description = "Sai 5 lần trong 1 phút", body = super::api::ApiErrorBody),
    )
)]
pub(crate) async fn login(
    State(a): State<Admin>,
    Body(r): Body<LoginReq>,
) -> Result<Response, ApiError> {
    let now = Instant::now();
    if let Some(wait) = a.sessions.blocked(now) {
        return Err(ApiError::too_many(format!(
            "Sai quá nhiều lần, thử lại sau {wait} giây"
        )));
    }
    if !token_ok(&a.token, r.token.trim()) {
        a.sessions.failed(now);
        actions::record(
            &a,
            "token?",
            "admin.login",
            None,
            &serde_json::json!({}),
            &Err(ApiError::unauthorized()),
        )
        .await;
        return Err(ApiError::new(StatusCode::UNAUTHORIZED, "Sai token"));
    }
    let Some((id, expires_at)) = a.sessions.open(a.now()) else {
        return Err(ApiError::server("không tạo được mã phiên"));
    };
    let actor = session_actor(&id);
    let ok = Ok(serde_json::json!({ "expiresAt": expires_at }));
    actions::record(&a, &actor, "admin.login", None, &serde_json::json!({}), &ok).await;
    let mut res = Json(SessionInfo { expires_at }).into_response();
    res.headers_mut()
        .insert(header::SET_COOKIE, set_cookie(&id, SESSION_TTL_MS / 1000));
    Ok(res)
}

/// Xoá phiên của cookie (không có cookie cũng trả 200).
#[utoipa::path(
    post,
    path = "/auth/logout",
    tag = "Đăng nhập",
    security(()),
    responses((status = 200, description = "Đã xoá phiên", body = super::api::ApiResponse<Done>))
)]
pub(crate) async fn logout(State(a): State<Admin>, headers: HeaderMap) -> Response {
    if let Some(id) = cookie(&headers) {
        a.sessions.close(&id);
    }
    let mut res = Json(Done { ok: true }).into_response();
    res.headers_mut()
        .insert(header::SET_COOKIE, set_cookie("", 0));
    res
}

/// Ai đang gọi và phiên hết hạn lúc nào.
#[utoipa::path(
    get,
    path = "/auth/me",
    tag = "Đăng nhập",
    responses((status = 200, body = super::api::ApiResponse<Me>))
)]
pub(crate) async fn me(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    headers: HeaderMap,
) -> Json<Me> {
    let expires_at = cookie(&headers).and_then(|id| a.sessions.check(&id, a.now()));
    Json(Me {
        actor: actor.0,
        expires_at,
    })
}
