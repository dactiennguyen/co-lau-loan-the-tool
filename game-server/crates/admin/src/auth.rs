//! Đăng nhập bằng tài khoản quản trị (`accounts.rs`): phiên cookie cho trang quản trị, HTTP Basic cho script và
//! Swagger, chống CSRF bằng `X-Admin: 1`, chặn đoán mật khẩu theo từng tên, giới hạn tần suất
//! (`docs/rules/admin.md#bảo-mật`).

use std::collections::{HashMap, VecDeque};
use std::sync::Mutex;
use std::time::{Duration, Instant};

use axum::extract::{Request, State};
use axum::http::{header, HeaderMap, HeaderValue, Method, StatusCode};
use axum::middleware::Next;
use axum::response::{IntoResponse, Response};
use axum::{Extension, Json};
use base64::Engine;
use serde::{Deserialize, Serialize};
use serde_json::json;
use sha2::{Digest, Sha256};
use utoipa::ToSchema;

use game_storage::AdminAccount;

use super::accounts::{self, hashed};
use super::error::{ApiError, Body};
use super::{actions, Admin, API_PREFIX};

pub const SESSION_COOKIE: &str = "cllt_admin";
/// 8 giờ.
pub const SESSION_TTL_MS: u64 = 8 * 3_600_000;
pub const SESSION_MAX: usize = 32;
/// Sai mật khẩu chừng này lần trong `LOGIN_WINDOW` với cùng một tên thì tên đó bị chặn đăng nhập (429) tới hết cửa sổ.
pub const LOGIN_FAILS: usize = 5;
pub const LOGIN_WINDOW: Duration = Duration::from_secs(60);
/// Basic đúng thì nhớ chừng này (không băm lại mỗi request); đổi mật khẩu hay khoá thì quên hết.
pub const BASIC_CACHE: Duration = Duration::from_secs(300);
/// Request API mỗi giây (cả cổng; phần tĩnh không tính), cho dồn tới `RATE_BURST`.
pub const RATE_PER_SEC: f64 = 20.0;
pub const RATE_BURST: f64 = 40.0;
/// Giữ tối đa chừng này tên trong bảng đếm lần sai (tên lạ do đoán bừa không làm đầy bộ nhớ).
const FAIL_NAMES_MAX: usize = 10_000;

pub const WRONG_LOGIN: &str = "Sai tên đăng nhập hoặc mật khẩu";
pub const LOCKED_LOGIN: &str = "Tài khoản quản trị đã bị khoá";

/// Ai gọi lệnh: tên đăng nhập của admin (ghi vào lịch sử thao tác).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Actor(pub String);

/// Tài khoản đang gọi và phiên cookie (khi gọi bằng cookie).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Caller {
    pub account: u64,
    pub username: String,
    pub session: Option<String>,
}

#[derive(Debug, Clone)]
struct Sess {
    account: u64,
    username: String,
    expires: u64,
}

#[derive(Default)]
pub struct Sessions {
    /// Mã phiên → tài khoản, hết hạn (ms Unix).
    live: Mutex<HashMap<String, Sess>>,
    /// Tên đăng nhập → các lần sai gần đây.
    fails: Mutex<HashMap<String, VecDeque<Instant>>>,
    /// sha256(tên, mật khẩu) của Basic đã đúng → (tài khoản, tên, nhớ tới).
    basic: Mutex<HashMap<[u8; 32], (u64, String, Instant)>>,
    bucket: Mutex<Option<(f64, Instant)>>,
}

fn guard<T>(m: &Mutex<T>) -> std::sync::MutexGuard<'_, T> {
    m.lock().unwrap_or_else(|e| e.into_inner())
}

impl Sessions {
    /// Tạo phiên mới; quá `SESSION_MAX` thì bỏ phiên sắp hết hạn nhất (cũ nhất).
    pub fn open(&self, account: u64, username: &str, now: u64) -> Option<(String, u64)> {
        let mut raw = [0u8; 32];
        getrandom::fill(&mut raw).ok()?;
        let id: String = raw.iter().map(|b| format!("{b:02x}")).collect();
        let expires = now + SESSION_TTL_MS;
        let mut live = guard(&self.live);
        live.retain(|_, s| s.expires > now);
        while live.len() >= SESSION_MAX {
            let oldest = live
                .iter()
                .min_by_key(|(_, s)| s.expires)
                .map(|(k, _)| k.clone())?;
            live.remove(&oldest);
        }
        live.insert(
            id.clone(),
            Sess {
                account,
                username: username.to_string(),
                expires,
            },
        );
        Some((id, expires))
    }

    fn check(&self, id: &str, now: u64) -> Option<Sess> {
        let mut live = guard(&self.live);
        live.retain(|_, s| s.expires > now);
        live.get(id).cloned()
    }

    /// Hết hạn của phiên còn sống.
    pub fn expires(&self, id: &str, now: u64) -> Option<u64> {
        self.check(id, now).map(|s| s.expires)
    }

    pub fn close(&self, id: &str) {
        guard(&self.live).remove(id);
    }

    /// Huỷ mọi phiên của một tài khoản (trừ `keep`); trả số phiên đã huỷ.
    pub fn close_account(&self, account: u64, keep: Option<&str>) -> usize {
        let mut live = guard(&self.live);
        let before = live.len();
        live.retain(|id, s| s.account != account || keep == Some(id.as_str()));
        before - live.len()
    }

    pub fn count_for(&self, account: u64) -> usize {
        guard(&self.live)
            .values()
            .filter(|s| s.account == account)
            .count()
    }

    pub fn len(&self) -> usize {
        guard(&self.live).len()
    }

    pub fn is_empty(&self) -> bool {
        self.len() == 0
    }

    /// Tên này đang bị chặn đăng nhập thì trả số giây còn phải chờ.
    fn blocked(&self, username: &str, now: Instant) -> Option<u64> {
        let mut f = guard(&self.fails);
        let q = f.get_mut(username)?;
        while q
            .front()
            .is_some_and(|&t| now.duration_since(t) >= LOGIN_WINDOW)
        {
            q.pop_front();
        }
        if q.is_empty() {
            f.remove(username);
            return None;
        }
        (q.len() >= LOGIN_FAILS).then(|| {
            let first = *q.front().expect("có lần sai");
            (LOGIN_WINDOW - now.duration_since(first)).as_secs().max(1)
        })
    }

    fn failed(&self, username: &str, now: Instant) {
        let mut f = guard(&self.fails);
        if f.len() >= FAIL_NAMES_MAX && !f.contains_key(username) {
            f.retain(|_, q| {
                q.back()
                    .is_some_and(|&t| now.duration_since(t) < LOGIN_WINDOW)
            });
            if f.len() >= FAIL_NAMES_MAX {
                f.clear();
            }
        }
        f.entry(username.to_string()).or_default().push_back(now);
    }

    fn passed(&self, username: &str) {
        guard(&self.fails).remove(username);
    }

    fn basic_get(&self, key: &[u8; 32], now: Instant) -> Option<(u64, String)> {
        let mut b = guard(&self.basic);
        b.retain(|_, (_, _, until)| *until > now);
        b.get(key).map(|(id, name, _)| (*id, name.clone()))
    }

    fn basic_put(&self, key: [u8; 32], account: u64, username: &str, now: Instant) {
        let mut b = guard(&self.basic);
        if b.len() >= SESSION_MAX * 4 {
            b.clear();
        }
        b.insert(key, (account, username.to_string(), now + BASIC_CACHE));
    }

    /// Quên mọi Basic đã nhớ (sau khi đổi mật khẩu hay khoá tài khoản).
    pub fn basic_clear(&self) {
        guard(&self.basic).clear();
    }

    fn take(&self, now: Instant) -> bool {
        let mut b = guard(&self.bucket);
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

/// Kết quả kiểm tên + mật khẩu.
pub(crate) enum Checked {
    Ok(AdminAccount),
    Wrong,
    Locked,
    /// Bị chặn vì sai nhiều lần: số giây còn phải chờ.
    Blocked(u64),
}

/// Kiểm tên + mật khẩu (đăng nhập, Basic, đổi mật khẩu). Sai thì đếm vào lần sai của tên đó.
pub(crate) async fn check_login(
    a: &Admin,
    username: &str,
    password: &str,
) -> Result<Checked, ApiError> {
    let username = accounts::normalize(username);
    let now = Instant::now();
    if let Some(wait) = a.sessions.blocked(&username, now) {
        return Ok(Checked::Blocked(wait));
    }
    let acc = a.shared.store.admin_account(&username).await?;
    let stored = acc.as_ref().map_or_else(
        || accounts::dummy_hash(a.iterations),
        |x| x.password_hash.clone(),
    );
    let pw = password.to_string();
    let ok = hashed(a, move || accounts::verify_password(&stored, &pw)).await?;
    match acc {
        Some(acc) if ok => {
            a.sessions.passed(&username);
            Ok(if acc.locked {
                Checked::Locked
            } else {
                Checked::Ok(acc)
            })
        }
        _ => {
            a.sessions.failed(&username, now);
            Ok(Checked::Wrong)
        }
    }
}

/// Đọc lại tài khoản sau khi đã tạo phiên hay nhớ Basic: khoá hay đổi mật khẩu xen vào lúc đang băm (lệnh đó huỷ
/// phiên trước khi phiên này kịp có) thì `false`, và người gọi phải huỷ phiên hay quên Basic vừa tạo.
async fn still_valid(a: &Admin, acc: &AdminAccount) -> Result<bool, ApiError> {
    let now = a.shared.store.admin_account(&acc.username).await?;
    Ok(now.is_some_and(|n| n.id == acc.id && !n.locked && n.password_hash == acc.password_hash))
}

fn refused(c: Checked) -> ApiError {
    match c {
        Checked::Blocked(wait) => {
            ApiError::too_many(format!("Sai quá nhiều lần, thử lại sau {wait} giây"))
        }
        Checked::Locked => ApiError::new(StatusCode::UNAUTHORIZED, LOCKED_LOGIN),
        _ => ApiError::new(StatusCode::UNAUTHORIZED, WRONG_LOGIN),
    }
}

/// `Authorization: Basic base64(tên:mật khẩu)`.
fn basic(h: &HeaderMap) -> Option<(String, String)> {
    let v = h.get(header::AUTHORIZATION)?.to_str().ok()?;
    let b64 = v.strip_prefix("Basic ")?.trim();
    let raw = base64::engine::general_purpose::STANDARD.decode(b64).ok()?;
    let text = String::from_utf8(raw).ok()?;
    let (u, p) = text.split_once(':')?;
    Some((u.to_string(), p.to_string()))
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

fn writes(m: &Method) -> bool {
    !matches!(*m, Method::GET | Method::HEAD | Method::OPTIONS)
}

/// Mọi đường dẫn có dữ liệu: Basic đúng tên + mật khẩu, hay cookie phiên còn sống (request ghi cần thêm `X-Admin: 1`).
pub(crate) async fn require(
    State(a): State<Admin>,
    mut req: Request,
    next: Next,
) -> Result<Response, ApiError> {
    let h = req.headers();
    let caller = if let Some((user, password)) = basic(h) {
        let key: [u8; 32] = Sha256::new()
            .chain_update(accounts::normalize(&user).as_bytes())
            .chain_update([0])
            .chain_update(password.as_bytes())
            .finalize()
            .into();
        let now = Instant::now();
        match a.sessions.basic_get(&key, now) {
            Some((account, username)) => Caller {
                account,
                username,
                session: None,
            },
            None => match check_login(&a, &user, &password).await? {
                Checked::Ok(acc) => {
                    a.sessions.basic_put(key, acc.id, &acc.username, now);
                    if !still_valid(&a, &acc).await? {
                        a.sessions.basic_clear();
                        return Err(ApiError::new(StatusCode::UNAUTHORIZED, WRONG_LOGIN));
                    }
                    Caller {
                        account: acc.id,
                        username: acc.username,
                        session: None,
                    }
                }
                other => return Err(refused(other)),
            },
        }
    } else if let Some(id) = cookie(h) {
        let Some(s) = a.sessions.check(&id, a.now()) else {
            return Err(ApiError::unauthorized());
        };
        if writes(req.method()) && h.get("x-admin").and_then(|v| v.to_str().ok()) != Some("1") {
            return Err(ApiError::forbidden("Thiếu header X-Admin"));
        }
        Caller {
            account: s.account,
            username: s.username,
            session: Some(id),
        }
    } else if h
        .get(header::AUTHORIZATION)
        .and_then(|v| v.to_str().ok())
        .is_some_and(|v| v.starts_with("Bearer "))
    {
        return Err(ApiError::new(
            StatusCode::UNAUTHORIZED,
            "Token quản trị đã bỏ: dùng tên đăng nhập và mật khẩu (Authorization: Basic)",
        ));
    } else {
        return Err(ApiError::unauthorized());
    };
    req.extensions_mut().insert(Actor(caller.username.clone()));
    req.extensions_mut().insert(caller);
    Ok(next.run(req).await)
}

pub(crate) async fn rate(State(a): State<Admin>, req: Request, next: Next) -> Response {
    if !a.sessions.take(Instant::now()) {
        return ApiError::too_many("Quá nhiều request, thử lại sau").into_response();
    }
    next.run(req).await
}

#[derive(Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct LoginReq {
    /// Tên đăng nhập (không phân biệt hoa thường).
    username: String,
    password: String,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct SessionInfo {
    username: String,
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
    /// Tên đăng nhập (như `actor` trong lịch sử thao tác).
    #[schema(example = "phong")]
    actor: String,
    #[schema(example = "phong")]
    username: String,
    /// Hết hạn phiên (ms Unix); `null` khi gọi bằng Basic.
    expires_at: Option<u64>,
}

fn set_cookie(value: &str, max_age: u64) -> HeaderValue {
    HeaderValue::from_str(&format!(
        "{SESSION_COOKIE}={value}; HttpOnly; SameSite=Strict; Path={API_PREFIX}; Max-Age={max_age}"
    ))
    .expect("cookie là ASCII")
}

/// Tên đăng nhập ghi vào lịch sử khi đăng nhập sai (cắt ngắn: có người gõ nhầm mật khẩu vào ô tên).
fn attempted(u: &str) -> String {
    accounts::normalize(u).chars().take(40).collect()
}

/// Đăng nhập bằng tên + mật khẩu, nhận cookie phiên 8 giờ.
#[utoipa::path(
    post,
    path = "/auth/login",
    tag = "Đăng nhập",
    security(()),
    request_body = LoginReq,
    responses(
        (status = 200, description = "Đúng; header Set-Cookie có phiên (HttpOnly)", body = super::api::ApiResponse<SessionInfo>),
        (status = 401, description = "Sai tên hay mật khẩu, hay tài khoản bị khoá", body = super::api::ApiErrorBody),
        (status = 429, description = "Sai 5 lần trong 1 phút với cùng tên", body = super::api::ApiErrorBody),
    )
)]
pub(crate) async fn login(
    State(a): State<Admin>,
    Body(r): Body<LoginReq>,
) -> Result<Response, ApiError> {
    let acc = match check_login(&a, &r.username, &r.password).await? {
        Checked::Ok(acc) => acc,
        other => {
            let e = refused(other);
            if e.status == StatusCode::UNAUTHORIZED {
                let fail = Err(e.clone());
                actions::record(
                    &a,
                    &attempted(&r.username),
                    "admin.login",
                    None,
                    &json!({}),
                    &fail,
                )
                .await;
            }
            return Err(e);
        }
    };
    let Some((id, expires_at)) = a.sessions.open(acc.id, &acc.username, a.now()) else {
        return Err(ApiError::server("không tạo được mã phiên"));
    };
    if !still_valid(&a, &acc).await? {
        a.sessions.close(&id);
        return Err(ApiError::new(StatusCode::UNAUTHORIZED, WRONG_LOGIN));
    }
    if let Err(e) = a.shared.store.admin_account_login(acc.id, a.now()).await {
        eprintln!(
            "[admin] không ghi được lần đăng nhập của {}: {e:?}",
            acc.username
        );
    }
    let ok = Ok(json!({ "expiresAt": expires_at }));
    actions::record(&a, &acc.username, "admin.login", None, &json!({}), &ok).await;
    let mut res = Json(SessionInfo {
        username: acc.username,
        expires_at,
    })
    .into_response();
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
pub(crate) async fn me(State(a): State<Admin>, Extension(caller): Extension<Caller>) -> Json<Me> {
    let expires_at = caller
        .session
        .as_deref()
        .and_then(|id| a.sessions.expires(id, a.now()));
    Json(Me {
        actor: caller.username.clone(),
        username: caller.username,
        expires_at,
    })
}

#[derive(Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct PasswordReq {
    /// Mật khẩu đang dùng.
    current: String,
    /// Mật khẩu mới, 12–128 ký tự, khác mật khẩu cũ.
    new: String,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct PasswordOut {
    /// Số phiên khác của tài khoản vừa bị huỷ (phiên đang dùng giữ nguyên).
    closed_sessions: usize,
}

/// Đổi mật khẩu của mình; xong thì huỷ mọi phiên khác của tài khoản.
#[utoipa::path(
    post,
    path = "/auth/password",
    tag = "Đăng nhập",
    request_body = PasswordReq,
    responses(
        (status = 200, body = super::api::ApiResponse<PasswordOut>),
        (status = 400, description = "Sai mật khẩu đang dùng, hay mật khẩu mới sai dạng", body = super::api::ApiErrorBody),
        (status = 429, description = "Sai 5 lần trong 1 phút", body = super::api::ApiErrorBody),
    )
)]
pub(crate) async fn change_password(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    Body(r): Body<PasswordReq>,
) -> Result<Json<PasswordOut>, ApiError> {
    let res = async {
        accounts::check_password(&r.new).map_err(ApiError::invalid)?;
        if r.new == r.current {
            return Err(ApiError::invalid("Mật khẩu mới phải khác mật khẩu cũ"));
        }
        match check_login(&a, &caller.username, &r.current).await? {
            Checked::Ok(acc) if acc.id == caller.account => {}
            Checked::Blocked(wait) => {
                return Err(ApiError::too_many(format!(
                    "Sai quá nhiều lần, thử lại sau {wait} giây"
                )))
            }
            _ => return Err(ApiError::invalid("Mật khẩu đang dùng không đúng")),
        }
        let (pw, iterations) = (r.new.clone(), a.iterations);
        let hash = hashed(&a, move || accounts::hash_password(&pw, iterations)).await?;
        a.shared
            .store
            .admin_account_password(caller.account, &hash, a.now())
            .await?;
        let closed = a
            .sessions
            .close_account(caller.account, caller.session.as_deref());
        a.sessions.basic_clear();
        Ok(PasswordOut {
            closed_sessions: closed,
        })
    }
    .await;
    actions::done(
        &a,
        &actor,
        "admin.password",
        Some(format!("admin:{}", caller.username)),
        json!({}),
        res,
    )
    .await
}
