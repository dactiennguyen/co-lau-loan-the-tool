//! Đăng nhập bằng tài khoản quản trị (`accounts.rs`) theo kiểu JWT có refresh token (`docs/rules/admin.md#đăng-nhập`):
//! access token là JWT HS256 sống 15 phút, gửi bằng `Authorization: Bearer`; refresh token ngẫu nhiên sống 7 ngày, nằm
//! trong cookie HttpOnly chỉ gửi tới `/auth`, mỗi lần làm mới thì đổi token mới (dùng lại token cũ là bị lộ: huỷ cả lần
//! đăng nhập). Chặn đoán mật khẩu theo từng tên, giới hạn tần suất.

use std::collections::{HashMap, VecDeque};
use std::sync::Mutex;
use std::time::{Duration, Instant};

use axum::extract::{MatchedPath, Request, State};
use axum::http::{header, HeaderMap, HeaderValue, StatusCode};
use axum::middleware::Next;
use axum::response::{IntoResponse, Response};
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;
use sha2::{Digest, Sha256};
use utoipa::ToSchema;

use game_core::admin::perms::{effective, Perm, PermSet, Role};
use game_core::admin::AdminError;
use game_storage::{AdminAccount, AdminRefresh};

use super::accounts::{self, hashed};
use super::error::{ApiError, Body, ErrorCode};
use super::jwt::{Claims, ISSUER};
use super::{actions, perms, Admin, API_PREFIX};

/// Access token sống 15 phút.
pub const ACCESS_TTL_MS: u64 = 15 * 60_000;
/// Refresh token sống 7 ngày kể từ lần làm mới gần nhất.
pub const REFRESH_TTL_MS: u64 = 7 * 24 * 3_600_000;
/// Refresh token vừa đổi xong còn đổi lấy access token được chừng này (hai tab làm mới cùng lúc); quá thì là dùng lại.
pub const REFRESH_GRACE_MS: u64 = 30_000;
/// Mỗi tài khoản giữ tối đa chừng này lần đăng nhập; đăng nhập thêm thì bỏ lần cũ nhất.
pub const SESSIONS_PER_ACCOUNT: usize = 10;
pub const REFRESH_COOKIE: &str = "cllt_refresh";
/// Sai mật khẩu chừng này lần trong `LOGIN_WINDOW` với cùng một tên thì tên đó bị chặn đăng nhập (429) tới hết cửa sổ.
pub const LOGIN_FAILS: usize = 5;
pub const LOGIN_WINDOW: Duration = Duration::from_secs(60);
/// Request API mỗi giây (cả cổng; phần tĩnh không tính), cho dồn tới `RATE_BURST`.
pub const RATE_PER_SEC: f64 = 20.0;
pub const RATE_BURST: f64 = 40.0;
/// Giữ tối đa chừng này tên trong bảng đếm lần sai (tên lạ do đoán bừa không làm đầy bộ nhớ).
const FAIL_NAMES_MAX: usize = 10_000;

fn wrong_login() -> ApiError {
    ApiError::new(ErrorCode::WrongLogin, &AdminError::WrongLogin)
}

/// Access token sai, hết hạn, hay tài khoản đã khoá/đổi mật khẩu: trang quản trị gọi `/auth/refresh`.
fn token_expired() -> ApiError {
    ApiError::new(ErrorCode::TokenExpired, &AdminError::TokenExpired)
}

/// Refresh token không dùng được nữa: phải đăng nhập lại.
fn login_again() -> ApiError {
    ApiError::new(ErrorCode::LoginAgain, &AdminError::LoginAgain)
}

fn throttled(wait: u64) -> ApiError {
    ApiError::new(
        ErrorCode::LoginThrottled,
        &AdminError::LoginThrottled { wait },
    )
}

/// Ai gọi lệnh: tên đăng nhập của admin (ghi vào lịch sử thao tác).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Actor(pub String);

/// Tài khoản đang gọi (từ access token).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Caller {
    pub account: u64,
    pub username: String,
    /// Lần đăng nhập (`sid`, `family` của refresh token).
    pub session: String,
    /// Hết hạn access token, ms Unix.
    pub expires_at: u64,
    /// Vai trò và quyền thật, đọc lại từ database mỗi request (`perms::effective`).
    pub role: Role,
    pub perms: PermSet,
}

impl Caller {
    /// 403 khi thiếu quyền `p` (lệnh cần thêm quyền tuỳ thân request: Tặng đồ/tiền).
    pub(crate) fn require(&self, p: Perm) -> Result<(), ApiError> {
        match self.perms.contains(p) {
            true => Ok(()),
            false => Err(perms::forbidden(&[p])),
        }
    }
}

/// Đếm lần đăng nhập sai và giới hạn tần suất (trong RAM; phiên đăng nhập nằm ở token và database).
#[derive(Default)]
pub struct Limits {
    /// Tên đăng nhập → các lần sai gần đây.
    fails: Mutex<HashMap<String, VecDeque<Instant>>>,
    bucket: Mutex<Option<(f64, Instant)>>,
}

fn guard<T>(m: &Mutex<T>) -> std::sync::MutexGuard<'_, T> {
    m.lock().unwrap_or_else(|e| e.into_inner())
}

impl Limits {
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
    if let Some(wait) = a.limits.blocked(&username, now) {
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
            a.limits.passed(&username);
            Ok(if acc.locked {
                Checked::Locked
            } else {
                Checked::Ok(acc)
            })
        }
        _ => {
            a.limits.failed(&username, now);
            Ok(Checked::Wrong)
        }
    }
}

/// Đọc lại tài khoản sau khi đã tạo refresh token: khoá hay đổi mật khẩu xen vào lúc đang băm (lệnh đó huỷ phiên trước
/// khi phiên này kịp có) thì `false`, và người gọi phải huỷ lần đăng nhập vừa tạo.
async fn still_valid(a: &Admin, acc: &AdminAccount) -> Result<bool, ApiError> {
    let now = a.shared.store.admin_account(&acc.username).await?;
    Ok(now.is_some_and(|n| {
        n.id == acc.id
            && !n.locked
            && n.password_hash == acc.password_hash
            && n.token_epoch == acc.token_epoch
    }))
}

fn refused(c: Checked) -> ApiError {
    match c {
        Checked::Blocked(wait) => throttled(wait),
        Checked::Locked => ApiError::new(ErrorCode::AccountLocked, &AdminError::AccountLocked),
        _ => wrong_login(),
    }
}

/// 32 byte ngẫu nhiên, hex.
fn random_hex() -> Result<String, ApiError> {
    let mut raw = [0u8; 32];
    getrandom::fill(&mut raw).map_err(|_| ApiError::server("không tạo được số ngẫu nhiên"))?;
    Ok(raw.iter().map(|b| format!("{b:02x}")).collect())
}

/// sha256 hex: database chỉ giữ băm của refresh token.
fn token_hash(token: &str) -> String {
    Sha256::digest(token.as_bytes())
        .iter()
        .map(|b| format!("{b:02x}"))
        .collect()
}

pub(crate) fn refresh_cookie(h: &HeaderMap) -> Option<String> {
    h.get_all(header::COOKIE)
        .iter()
        .filter_map(|v| v.to_str().ok())
        .flat_map(|v| v.split(';'))
        .filter_map(|kv| kv.trim().split_once('='))
        .find(|(k, v)| *k == REFRESH_COOKIE && !v.is_empty())
        .map(|(_, v)| v.to_string())
}

/// Sau proxy HTTPS (Caddy đặt `X-Forwarded-Proto: https`) thì cookie thêm `Secure`.
fn https(h: &HeaderMap) -> bool {
    h.get("x-forwarded-proto")
        .and_then(|v| v.to_str().ok())
        .is_some_and(|v| v.eq_ignore_ascii_case("https"))
}

/// Cookie refresh token: HttpOnly, chỉ gửi tới `/auth` (login, refresh, logout).
fn set_cookie(value: &str, max_age: u64, secure: bool) -> HeaderValue {
    let secure = if secure { "; Secure" } else { "" };
    HeaderValue::from_str(&format!(
        "{REFRESH_COOKIE}={value}; HttpOnly; SameSite=Strict; Path={API_PREFIX}/auth; Max-Age={max_age}{secure}"
    ))
    .expect("cookie là ASCII")
}

fn with_cookie(mut res: Response, cookie: HeaderValue) -> Response {
    res.headers_mut().insert(header::SET_COOKIE, cookie);
    res
}

/// Access token cho tài khoản, lần đăng nhập `sid`.
fn access(a: &Admin, acc: &AdminAccount, sid: &str) -> TokenOut {
    let now = a.now();
    let exp = (now + ACCESS_TTL_MS) / 1000;
    let token = a.keys.sign(&Claims {
        iss: ISSUER.into(),
        sub: acc.id.to_string(),
        name: acc.username.clone(),
        sid: sid.to_string(),
        pwd: acc.password_changed_at,
        ep: acc.token_epoch,
        iat: now / 1000,
        exp,
    });
    TokenOut {
        access_token: token,
        token_type: "Bearer",
        expires_in: exp.saturating_sub(now / 1000),
        expires_at: exp * 1000,
        username: acc.username.clone(),
    }
}

/// Refresh token mới cho lần đăng nhập `family`; trả token (chỉ đi vào cookie).
async fn new_refresh(a: &Admin, account: u64, family: &str) -> Result<String, ApiError> {
    let token = random_hex()?;
    let now = a.now();
    a.shared
        .store
        .admin_refresh_create(
            AdminRefresh {
                id: 0,
                account_id: account,
                family: family.to_string(),
                token_hash: token_hash(&token),
                created_at: now,
                expires_at: now + REFRESH_TTL_MS,
                used_at: None,
            },
            SESSIONS_PER_ACCOUNT,
        )
        .await?;
    Ok(token)
}

/// Mọi đường dẫn có dữ liệu: `Authorization: Bearer <access token>` đúng chữ ký, còn hạn, tài khoản còn mở và chưa đổi
/// mật khẩu từ lúc cấp token.
pub(crate) async fn require(
    State(a): State<Admin>,
    mut req: Request,
    next: Next,
) -> Result<Response, ApiError> {
    let v = req
        .headers()
        .get(header::AUTHORIZATION)
        .and_then(|v| v.to_str().ok())
        .unwrap_or("");
    // Tên cách xác thực không phân biệt hoa thường (RFC 9110 §11.1): `bearer`, `BEARER` cũng được.
    let (scheme, token) = v.trim().split_once(' ').unwrap_or((v.trim(), ""));
    if scheme.eq_ignore_ascii_case("basic") {
        return Err(ApiError::new(
            ErrorCode::BasicAuthRemoved,
            &AdminError::BasicGone,
        ));
    }
    if !scheme.eq_ignore_ascii_case("bearer") || token.trim().is_empty() {
        return Err(ApiError::unauthorized());
    }
    let c = a
        .keys
        .verify(token.trim(), a.now())
        .ok_or_else(token_expired)?;
    let acc = a
        .shared
        .store
        .admin_account(&c.name)
        .await?
        .filter(|acc| {
            acc.id.to_string() == c.sub
                && !acc.locked
                && acc.password_changed_at == c.pwd
                && acc.token_epoch == c.ep
        })
        .ok_or_else(token_expired)?;
    let have = effective(acc.role, &acc.perms);
    // Quyền của đường dẫn (`perms::ROUTES`); chưa khai là từ chối.
    let path = req.uri().path();
    let path = path.strip_prefix(API_PREFIX).unwrap_or(path);
    let template = req
        .extensions()
        .get::<MatchedPath>()
        .map(|m| m.as_str())
        .unwrap_or("");
    let template = template.strip_prefix(API_PREFIX).unwrap_or(template);
    let Some(need) = perms::need_of(req.method(), template) else {
        // Đường dẫn có trong bảng với method khác: sai method (405, như router trả khi không có lớp này).
        let allow = perms::methods_of(template);
        if !allow.is_empty() {
            let mut res = ApiError::new(ErrorCode::MethodNotAllowed, &AdminError::MethodNotAllowed)
                .into_response();
            if let Ok(v) = HeaderValue::from_str(&allow.join(",")) {
                res.headers_mut().insert(header::ALLOW, v);
            }
            return Ok(res);
        }
        tracing::error!(
            "[admin] {} {template} chưa khai quyền (perms::ROUTES): từ chối",
            req.method()
        );
        return Err(perms::forbidden(&[Perm::Accounts]));
    };
    let lack = perms::missing(need, template, path, have);
    if !lack.is_empty() {
        return Err(perms::forbidden(&lack));
    }
    let caller = Caller {
        account: acc.id,
        username: c.name,
        session: c.sid,
        expires_at: c.exp * 1000,
        role: acc.role,
        perms: have,
    };
    req.extensions_mut().insert(Actor(caller.username.clone()));
    req.extensions_mut().insert(caller);
    Ok(next.run(req).await)
}

pub(crate) async fn rate(State(a): State<Admin>, req: Request, next: Next) -> Response {
    if !a.limits.take(Instant::now()) {
        return ApiError::new(ErrorCode::TooManyRequests, &AdminError::TooManyRequests)
            .into_response();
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

/// Access token (refresh token nằm trong cookie HttpOnly `cllt_refresh`, không trả trong thân).
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct TokenOut {
    /// JWT HS256, gửi bằng `Authorization: Bearer <accessToken>`.
    access_token: String,
    #[schema(example = "Bearer")]
    token_type: &'static str,
    /// Số giây còn sống (900).
    expires_in: u64,
    /// Hết hạn, ms Unix.
    expires_at: u64,
    username: String,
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
    /// Hết hạn access token đang dùng, ms Unix.
    expires_at: u64,
    /// Loại tài khoản: `super` Super admin, `admin` Admin thường.
    #[schema(example = "super")]
    role: &'static str,
    #[schema(example = "Super admin")]
    role_name: String,
    /// Quyền thật (Super admin: mọi quyền; Admin thường: các quyền đã tích): mã như `world.edit`, `gift`, `accounts`.
    perms: Vec<&'static str>,
}

/// Tên đăng nhập ghi vào lịch sử khi đăng nhập sai (cắt ngắn: có người gõ nhầm mật khẩu vào ô tên).
fn attempted(u: &str) -> String {
    accounts::normalize(u).chars().take(40).collect()
}

/// Đăng nhập bằng tên + mật khẩu: nhận access token (15 phút) trong thân và refresh token (7 ngày) trong cookie.
#[utoipa::path(
    post,
    path = "/auth/login",
    tag = "Đăng nhập",
    security(()),
    request_body = LoginReq,
    responses(
        (status = 200, description = "Đúng; header Set-Cookie có refresh token (HttpOnly)", body = super::api::ApiResponse<TokenOut>),
        (status = 401, description = "Sai tên hay mật khẩu, hay tài khoản bị khoá", body = super::api::ApiErrorBody),
        (status = 429, description = "Sai 5 lần trong 1 phút với cùng tên", body = super::api::ApiErrorBody),
    )
)]
pub(crate) async fn login(
    State(a): State<Admin>,
    headers: HeaderMap,
    Body(r): Body<LoginReq>,
) -> Result<Response, ApiError> {
    let acc = match check_login(&a, &r.username, &r.password).await? {
        Checked::Ok(acc) => acc,
        other => {
            let e = refused(other);
            if e.status() == StatusCode::UNAUTHORIZED {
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
    let family = random_hex()?;
    let refresh = new_refresh(&a, acc.id, &family).await?;
    if !still_valid(&a, &acc).await? {
        a.shared.store.admin_refresh_revoke(&family).await?;
        return Err(wrong_login());
    }
    if let Err(e) = a.shared.store.admin_account_login(acc.id, a.now()).await {
        tracing::error!(
            "[admin] không ghi được lần đăng nhập của {}: {e:?}",
            acc.username
        );
    }
    let out = access(&a, &acc, &family);
    let ok = Ok(json!({ "expiresAt": out.expires_at }));
    actions::record(&a, &acc.username, "admin.login", None, &json!({}), &ok).await;
    Ok(with_cookie(
        Json(out).into_response(),
        set_cookie(&refresh, REFRESH_TTL_MS / 1000, https(&headers)),
    ))
}

/// Đổi refresh token trong cookie lấy access token mới; refresh token cũng đổi mới (cookie mới).
#[utoipa::path(
    post,
    path = "/auth/refresh",
    tag = "Đăng nhập",
    security(()),
    responses(
        (status = 200, description = "Access token mới; header Set-Cookie có refresh token mới", body = super::api::ApiResponse<TokenOut>),
        (status = 401, description = "Không có, hết hạn, đã huỷ hay đã dùng refresh token: đăng nhập lại", body = super::api::ApiErrorBody),
    )
)]
pub(crate) async fn refresh(
    State(a): State<Admin>,
    headers: HeaderMap,
) -> Result<Response, ApiError> {
    let secure = https(&headers);
    let again = || {
        let e = login_again();
        with_cookie(e.into_response(), set_cookie("", 0, secure))
    };
    let Some(token) = refresh_cookie(&headers) else {
        return Ok(again());
    };
    let now = a.now();
    let Some(t) = a
        .shared
        .store
        .admin_refresh_get(&token_hash(&token))
        .await?
    else {
        return Ok(again());
    };
    if t.expires_at <= now {
        return Ok(again());
    }
    let acc = a
        .shared
        .store
        .admin_accounts()
        .await?
        .into_iter()
        .find(|x| x.id == t.account_id && !x.locked);
    let Some(acc) = acc else {
        a.shared.store.admin_refresh_revoke(&t.family).await?;
        return Ok(again());
    };
    let fresh = match t.used_at {
        None => a.shared.store.admin_refresh_use(t.id, now).await?,
        // Tab khác vừa đổi token này: trình duyệt đã có cookie mới, chỉ cấp access token.
        Some(at) if now.saturating_sub(at) <= REFRESH_GRACE_MS => false,
        Some(_) => {
            // Token đã đổi từ lâu mà có người dùng lại: coi như bị lộ, huỷ cả lần đăng nhập.
            a.shared.store.admin_refresh_revoke(&t.family).await?;
            let fail: Result<serde_json::Value, ApiError> = Err(login_again());
            actions::record(
                &a,
                &acc.username,
                "admin.refresh.reuse",
                None,
                &json!({}),
                &fail,
            )
            .await;
            return Ok(again());
        }
    };
    let next = match fresh {
        true => Some(new_refresh(&a, acc.id, &t.family).await?),
        false => None,
    };
    // Khoá, đổi mật khẩu hay đăng xuất xen vào lúc đang làm mới: lệnh đó đã huỷ lần đăng nhập trước khi token mới kịp
    // ghi, nên token mới sẽ làm lần đăng nhập sống lại. Đọc lại sau khi ghi: token cũ không còn hay tài khoản đã khác thì
    // huỷ cả lần đăng nhập.
    let alive = a
        .shared
        .store
        .admin_refresh_get(&t.token_hash)
        .await?
        .is_some();
    if !alive || !still_valid(&a, &acc).await? {
        a.shared.store.admin_refresh_revoke(&t.family).await?;
        return Ok(again());
    }
    let res = Json(access(&a, &acc, &t.family)).into_response();
    Ok(match next {
        Some(token) => with_cookie(res, set_cookie(&token, REFRESH_TTL_MS / 1000, secure)),
        None => res,
    })
}

/// Huỷ lần đăng nhập của refresh token trong cookie và xoá cookie (không có cookie cũng trả 200). Access token đang có
/// còn dùng được tới hết hạn (tối đa 15 phút): trang quản trị bỏ nó ngay.
#[utoipa::path(
    post,
    path = "/auth/logout",
    tag = "Đăng nhập",
    security(()),
    responses((status = 200, description = "Đã huỷ lần đăng nhập", body = super::api::ApiResponse<Done>))
)]
pub(crate) async fn logout(
    State(a): State<Admin>,
    headers: HeaderMap,
) -> Result<Response, ApiError> {
    if let Some(token) = refresh_cookie(&headers) {
        if let Some(t) = a
            .shared
            .store
            .admin_refresh_get(&token_hash(&token))
            .await?
        {
            a.shared.store.admin_refresh_revoke(&t.family).await?;
        }
    }
    Ok(with_cookie(
        Json(Done { ok: true }).into_response(),
        set_cookie("", 0, https(&headers)),
    ))
}

/// Ai đang gọi, access token hết hạn lúc nào, vai trò và quyền thật (mọi tài khoản đã đăng nhập).
#[utoipa::path(
    get,
    path = "/auth/me",
    tag = "Đăng nhập",
    responses((status = 200, body = super::api::ApiResponse<Me>))
)]
pub(crate) async fn me(Extension(caller): Extension<Caller>) -> Json<Me> {
    Json(Me {
        actor: caller.username.clone(),
        username: caller.username,
        expires_at: caller.expires_at,
        role: caller.role.code(),
        role_name: game_i18n::vi(&caller.role),
        perms: caller.perms.codes(),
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
    /// Số lần đăng nhập khác của tài khoản vừa bị huỷ (lần đang dùng giữ nguyên).
    closed_sessions: u64,
    /// Access token mới (token cũ hết dùng vì đã đổi mật khẩu).
    token: TokenOut,
}

/// Đổi mật khẩu của mình; xong thì huỷ mọi lần đăng nhập khác của tài khoản và trả access token mới.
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
            return Err(ApiError::invalid(AdminError::SamePassword));
        }
        match check_login(&a, &caller.username, &r.current).await? {
            Checked::Ok(acc) if acc.id == caller.account => {}
            Checked::Blocked(wait) => return Err(throttled(wait)),
            _ => {
                return Err(ApiError::new(
                    ErrorCode::WrongPassword,
                    &AdminError::WrongCurrentPassword,
                ))
            }
        }
        let (pw, iterations) = (r.new.clone(), a.iterations);
        let hash = hashed(&a, move || accounts::hash_password(&pw, iterations)).await?;
        a.shared
            .store
            .admin_account_password(caller.account, &hash, a.now())
            .await?;
        let closed = a
            .shared
            .store
            .admin_refresh_revoke_account(caller.account, Some(&caller.session))
            .await?;
        let acc = a
            .shared
            .store
            .admin_account(&caller.username)
            .await?
            .ok_or_else(token_expired)?;
        Ok(PasswordOut {
            closed_sessions: closed,
            token: access(&a, &acc, &caller.session),
        })
    }
    .await;
    // Lịch sử không ghi token.
    let logged = res
        .as_ref()
        .map(|o| json!({ "closedSessions": o.closed_sessions }))
        .map_err(Clone::clone);
    actions::record(
        &a,
        &actor.0,
        "admin.password",
        Some(format!("admin:{}", caller.username)),
        &json!({}),
        &logged,
    )
    .await;
    res.map(Json)
}
