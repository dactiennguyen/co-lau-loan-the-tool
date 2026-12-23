//! Đăng nhập bằng tài khoản quản trị (`accounts.rs`) theo kiểu JWT có refresh token (`docs/rules/admin.md#đăng-nhập`):
//! access token là JWT HS256 sống 15 phút, gửi bằng `Authorization: Bearer`; refresh token ngẫu nhiên sống 7 ngày, nằm
//! trong cookie HttpOnly chỉ gửi tới `/auth`, mỗi lần làm mới thì đổi token mới (dùng lại token cũ là bị lộ: huỷ cả lần
//! đăng nhập). Chặn đoán mật khẩu theo từng tên trên từng IP, giới hạn tần suất theo từng IP.

use std::collections::{HashMap, VecDeque};
use std::hash::Hash;
use std::net::{IpAddr, Ipv4Addr, SocketAddr};
use std::sync::Mutex;
use std::time::{Duration, Instant};

use axum::extract::{ConnectInfo, MatchedPath, Request, State};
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
use game_core::register_guard::ip_key;
use game_server::limits::{forwarded_ip, is_local_peer};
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
/// Sai mật khẩu chừng này lần trong `LOGIN_WINDOW` với cùng một tên từ cùng một IP thì tên đó bị chặn đăng nhập từ IP đó
/// (429) tới hết cửa sổ. Đếm theo từng IP để kẻ biết tên quản trị viên không khoá được chính quản trị viên đó.
pub const LOGIN_FAILS: usize = 5;
/// Một tên bị sai chừng này lần trong `LOGIN_WINDOW` từ mọi IP cộng lại thì bị chặn từ mọi IP tới hết cửa sổ: kẻ dò
/// bằng nhiều IP vẫn bị ghìm ở mức này.
pub const LOGIN_NAME_FAILS: usize = 30;
pub const LOGIN_WINDOW: Duration = Duration::from_secs(60);
/// Request API mỗi giây của một IP (phần tĩnh không tính), cho dồn tới `RATE_BURST`. Mỗi IP một thùng riêng, nên một
/// người gọi dồn dập không làm quản trị viên khác bị 429.
pub const RATE_PER_SEC: f64 = 20.0;
pub const RATE_BURST: f64 = 40.0;
/// Giữ tối đa chừng này dòng trong mỗi bảng đếm lần sai (tên lạ do đoán bừa không làm đầy bộ nhớ).
const FAIL_NAMES_MAX: usize = 10_000;
/// Giữ tối đa chừng này thùng request (IP); đầy thì bỏ các thùng đã hồi đầy, vẫn đầy thì bỏ hết.
const RATE_IPS_MAX: usize = 10_000;

/// IP của người gọi, lớp `rate` gắn vào request (`client_ip`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(crate) struct ClientIp(pub IpAddr);

/// IP thật của người gọi: cổng quản trị chỉ nghe loopback (hay trong Docker), nên kết nối tới từ chính máy này hay mạng
/// riêng là proxy phía trước (Caddy, vite) và `X-Forwarded-For` của nó tin được; kết nối từ địa chỉ khác thì bỏ qua
/// header (ai cũng tự gửi được). Cùng cách đọc header với API công khai (`limits::forwarded_ip`). IPv6 tính theo /64.
pub(crate) fn client_ip(peer: IpAddr, headers: &HeaderMap) -> IpAddr {
    let last = headers
        .get_all("x-forwarded-for")
        .iter()
        .next_back()
        .and_then(|v| v.to_str().ok());
    ip_key(forwarded_ip(peer, last, is_local_peer(peer)))
}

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

/// Lần đăng nhập sai gần đây và lần kiểm mật khẩu đang chạy, chung một khoá để "còn lượt không" và "giữ một lượt" là
/// một bước.
#[derive(Default)]
struct LoginFails {
    /// (tên đăng nhập, IP) → các lần sai gần đây, cũ trước.
    here: HashMap<(String, IpAddr), VecDeque<Instant>>,
    /// Tên đăng nhập → các lần sai gần đây từ mọi IP, cũ trước.
    everywhere: HashMap<String, VecDeque<Instant>>,
    /// (tên đăng nhập, IP) → số lần kiểm đang băm mật khẩu (`Limits::begin` giữ, `Attempt` trả). Mỗi lần đang băm tính
    /// như một lần sai của IP đó tới khi có kết quả, nên một IP gửi dồn nhiều lần cùng lúc không góp quá `LOGIN_FAILS`
    /// lần sai vào mức của cả tên. Số dòng không quá số request đang chạy.
    checking: HashMap<(String, IpAddr), usize>,
}

/// Đếm lần đăng nhập sai và giới hạn tần suất (trong RAM; phiên đăng nhập nằm ở token và database).
#[derive(Default)]
pub struct Limits {
    logins: Mutex<LoginFails>,
    /// IP → thùng token `(số lượt còn, lúc tính)`.
    buckets: Mutex<HashMap<IpAddr, (f64, Instant)>>,
}

fn guard<T>(m: &Mutex<T>) -> std::sync::MutexGuard<'_, T> {
    m.lock().unwrap_or_else(|e| e.into_inner())
}

/// Bỏ các lần sai của `key` đã ra khỏi `LOGIN_WINDOW`, trả số lần còn tính. Dòng hết lần sai thì xoá.
fn fails_fresh<K: Eq + Hash>(
    fails: &mut HashMap<K, VecDeque<Instant>>,
    key: &K,
    now: Instant,
) -> usize {
    let Some(q) = fails.get_mut(key) else {
        return 0;
    };
    while q
        .front()
        .is_some_and(|&t| now.saturating_duration_since(t) >= LOGIN_WINDOW)
    {
        q.pop_front();
    }
    if q.is_empty() {
        fails.remove(key);
        return 0;
    }
    q.len()
}

/// Giây `key` còn bị chặn: đã sai đủ `max` lần trong `LOGIN_WINDOW`.
fn fails_wait<K: Eq + Hash>(
    fails: &mut HashMap<K, VecDeque<Instant>>,
    key: &K,
    max: usize,
    now: Instant,
) -> Option<u64> {
    let n = fails_fresh(fails, key, now);
    // Lần sai thứ `max` tính từ cuối ra khỏi cửa sổ thì còn dưới `max` lần.
    let first = *fails.get(key)?.get(n.checked_sub(max)?)?;
    Some(
        LOGIN_WINDOW
            .saturating_sub(now.saturating_duration_since(first))
            .as_secs()
            .max(1),
    )
}

/// Ghi một lần sai của `key`. Bảng đầy mà `key` chưa có: bỏ các dòng đã hết lần sai trong cửa sổ, vẫn đầy thì bỏ hết.
/// Mốc giờ ghi vào không bao giờ lùi so với lần sai trước của cùng `key` (hai request xong gần như cùng lúc có thể đưa
/// `now` lệch thứ tự): hàng luôn cũ trước, `fails_wait` dựa vào thứ tự đó.
fn fails_add<K: Eq + Hash>(fails: &mut HashMap<K, VecDeque<Instant>>, key: K, now: Instant) {
    if fails.len() >= FAIL_NAMES_MAX && !fails.contains_key(&key) {
        fails.retain(|_, q| {
            q.back()
                .is_some_and(|&t| now.saturating_duration_since(t) < LOGIN_WINDOW)
        });
        if fails.len() >= FAIL_NAMES_MAX {
            fails.clear();
        }
    }
    let q = fails.entry(key).or_default();
    let at = q.back().map_or(now, |&last| last.max(now));
    q.push_back(at);
}

impl LoginFails {
    fn blocked(&mut self, key: &(String, IpAddr), now: Instant) -> Option<u64> {
        let here = fails_wait(&mut self.here, key, LOGIN_FAILS, now);
        let everywhere = fails_wait(&mut self.everywhere, &key.0, LOGIN_NAME_FAILS, now);
        here.max(everywhere)
    }

    fn failed(&mut self, key: (String, IpAddr), now: Instant) {
        fails_add(&mut self.everywhere, key.0.clone(), now);
        fails_add(&mut self.here, key, now);
    }

    /// Trả một lượt đang giữ của `key`.
    fn release(&mut self, key: &(String, IpAddr)) {
        if let Some(n) = self.checking.get_mut(key) {
            *n = n.saturating_sub(1);
            if *n == 0 {
                self.checking.remove(key);
            }
        }
    }
}

/// Một lần kiểm mật khẩu đang chạy (`Limits::begin`): giữ một lượt của (tên, IP) tới khi có kết quả. Bỏ đi mà chưa gọi
/// `failed` hay `passed` (lỗi database, người gọi ngắt kết nối giữa chừng) thì chỉ trả lượt, không tính lần sai.
pub(crate) struct Attempt<'a> {
    limits: &'a Limits,
    key: (String, IpAddr),
    /// Lượt đã trả (`failed`, `passed`): `Drop` không trả lần nữa.
    settled: bool,
}

impl Attempt<'_> {
    /// Sai tên hay mật khẩu: lượt đang giữ thành một lần sai lúc `now` (lúc có kết quả, không phải lúc bắt đầu băm).
    pub(crate) fn failed(mut self, now: Instant) {
        let mut l = guard(&self.limits.logins);
        l.release(&self.key);
        l.failed(self.key.clone(), now);
        self.settled = true;
    }

    /// Đúng mật khẩu: trả lượt và xoá lần sai của tên này từ IP đó. Số đếm mọi IP để tự hết hạn (người đăng nhập đúng
    /// không xoá hộ lần sai của kẻ đang dò từ IP khác).
    pub(crate) fn passed(mut self) {
        let mut l = guard(&self.limits.logins);
        l.release(&self.key);
        l.here.remove(&self.key);
        self.settled = true;
    }
}

impl Drop for Attempt<'_> {
    fn drop(&mut self) {
        if !self.settled {
            guard(&self.limits.logins).release(&self.key);
        }
    }
}

impl Limits {
    /// Tên này đang bị chặn đăng nhập từ `ip` thì trả số giây còn phải chờ: sai đủ `LOGIN_FAILS` lần từ chính IP đó, hay
    /// đủ `LOGIN_NAME_FAILS` lần từ mọi IP.
    #[cfg(test)]
    pub(crate) fn blocked(&self, username: &str, ip: IpAddr, now: Instant) -> Option<u64> {
        guard(&self.logins).blocked(&(username.to_string(), ip), now)
    }

    /// Bắt đầu một lần kiểm mật khẩu của tên này từ `ip`, trước khi băm: đang bị chặn (`blocked`), hay số lần sai còn
    /// tính của IP đó cộng số lần đang băm đã đủ `LOGIN_FAILS`, thì `Err(giây phải chờ)`. Không thì giữ một lượt tới khi
    /// `Attempt` có kết quả. Kiểm và giữ trong cùng một lần khoá: nhiều request cùng lúc từ một IP không cùng lọt qua.
    pub(crate) fn begin(
        &self,
        username: &str,
        ip: IpAddr,
        now: Instant,
    ) -> Result<Attempt<'_>, u64> {
        let key = (username.to_string(), ip);
        let mut l = guard(&self.logins);
        if let Some(wait) = l.blocked(&key, now) {
            return Err(wait);
        }
        let failed = fails_fresh(&mut l.here, &key, now);
        let checking = l.checking.get(&key).copied().unwrap_or(0);
        if failed + checking >= LOGIN_FAILS {
            // Các lần đang băm sắp có kết quả: thử lại ngay sau đó.
            return Err(1);
        }
        *l.checking.entry(key.clone()).or_default() += 1;
        Ok(Attempt {
            limits: self,
            key,
            settled: false,
        })
    }

    /// Ghi một lần sai tên hay mật khẩu lúc `now`.
    #[cfg(test)]
    pub(crate) fn failed(&self, username: &str, ip: IpAddr, now: Instant) {
        guard(&self.logins).failed((username.to_string(), ip), now);
    }

    /// Đăng nhập đúng từ `ip`: xoá lần sai của tên này từ IP đó.
    #[cfg(test)]
    pub(crate) fn passed(&self, username: &str, ip: IpAddr) {
        guard(&self.logins).here.remove(&(username.to_string(), ip));
    }

    /// Lấy một lượt request của `ip`; `false`: IP này hết lượt.
    pub(crate) fn take(&self, ip: IpAddr, now: Instant) -> bool {
        let fill = |(tokens, at): (f64, Instant)| {
            (tokens + now.saturating_duration_since(at).as_secs_f64() * RATE_PER_SEC)
                .min(RATE_BURST)
        };
        let mut b = guard(&self.buckets);
        if b.len() >= RATE_IPS_MAX && !b.contains_key(&ip) {
            b.retain(|_, e| fill(*e) < RATE_BURST);
            if b.len() >= RATE_IPS_MAX {
                b.clear();
            }
        }
        let e = b.entry(ip).or_insert((RATE_BURST, now));
        let tokens = fill(*e);
        if tokens >= 1.0 {
            *e = (tokens - 1.0, now);
            true
        } else {
            *e = (tokens, now);
            false
        }
    }
}

#[cfg(test)]
impl Limits {
    /// Số thùng request đang giữ.
    pub(crate) fn buckets(&self) -> usize {
        guard(&self.buckets).len()
    }

    /// Số lần sai đang giữ của một tên, mọi IP cộng lại.
    pub(crate) fn name_fails(&self, username: &str) -> usize {
        guard(&self.logins)
            .everywhere
            .get(username)
            .map_or(0, |q| q.len())
    }

    /// Số (tên, IP) đang có lần kiểm mật khẩu chưa xong.
    pub(crate) fn checking(&self) -> usize {
        guard(&self.logins).checking.len()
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

/// Kiểm tên + mật khẩu (đăng nhập, đổi mật khẩu) của người gọi từ `ip`. Sai thì đếm vào lần sai của tên đó (từ IP đó
/// và từ mọi IP). Lượt của (tên, IP) được giữ từ trước khi băm (`Limits::begin`).
pub(crate) async fn check_login(
    a: &Admin,
    username: &str,
    password: &str,
    ip: IpAddr,
) -> Result<Checked, ApiError> {
    let username = accounts::normalize(username);
    // Tên dài hơn mọi tên quản trị viên có thể có: chắc chắn không có tài khoản. Trả lời như sai tên, không băm, không
    // ghi vào bảng đếm (khoá của bảng là tên người gọi gửi: không để một "tên" vài chục KiB nằm trong bộ nhớ).
    if username.chars().count() > accounts::USERNAME_MAX {
        return Ok(Checked::Wrong);
    }
    let attempt = match a.limits.begin(&username, ip, Instant::now()) {
        Ok(attempt) => attempt,
        Err(wait) => return Ok(Checked::Blocked(wait)),
    };
    let acc = a.shared.store.admin_account(&username).await?;
    let stored = acc.as_ref().map_or_else(
        || accounts::dummy_hash(a.iterations),
        |x| x.password_hash.clone(),
    );
    let pw = password.to_string();
    let ok = hashed(a, move || accounts::verify_password(&stored, &pw)).await?;
    match acc {
        Some(acc) if ok => {
            attempt.passed();
            Ok(if acc.locked {
                Checked::Locked
            } else {
                Checked::Ok(acc)
            })
        }
        _ => {
            attempt.failed(Instant::now());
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

/// Tìm IP người gọi, gắn `ClientIp` cho handler, trừ một lượt request của IP đó.
pub(crate) async fn rate(State(a): State<Admin>, mut req: Request, next: Next) -> Response {
    let peer = req
        .extensions()
        .get::<ConnectInfo<SocketAddr>>()
        .map_or(IpAddr::V4(Ipv4Addr::UNSPECIFIED), |c| c.0.ip());
    let ip = client_ip(peer, req.headers());
    req.extensions_mut().insert(ClientIp(ip));
    if !a.limits.take(ip, Instant::now()) {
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
        (status = 429, description = "Sai 5 lần trong 1 phút với cùng tên từ cùng IP, hay 30 lần từ mọi IP", body = super::api::ApiErrorBody),
    )
)]
pub(crate) async fn login(
    State(a): State<Admin>,
    Extension(ClientIp(ip)): Extension<ClientIp>,
    headers: HeaderMap,
    Body(r): Body<LoginReq>,
) -> Result<Response, ApiError> {
    // Lịch sử ghi IP người gọi (trong `request`), để thấy ai đăng nhập hay dò mật khẩu từ đâu.
    let from = json!({ "ip": ip.to_string() });
    let acc = match check_login(&a, &r.username, &r.password, ip).await? {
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
                    &from,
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
    actions::record(&a, &acc.username, "admin.login", None, &from, &ok).await;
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
    Extension(ClientIp(ip)): Extension<ClientIp>,
    Body(r): Body<PasswordReq>,
) -> Result<Json<PasswordOut>, ApiError> {
    let res = async {
        accounts::check_password(&r.new).map_err(ApiError::invalid)?;
        if r.new == r.current {
            return Err(ApiError::invalid(AdminError::SamePassword));
        }
        match check_login(&a, &caller.username, &r.current, ip).await? {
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
