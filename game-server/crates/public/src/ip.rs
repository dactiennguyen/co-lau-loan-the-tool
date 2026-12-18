//! IP thật của người gọi và giới hạn request mỗi IP (`docs/rules/public-api.md#ip-thật`, `#giới-hạn`).

use std::collections::{HashMap, VecDeque};
use std::net::{IpAddr, Ipv4Addr, SocketAddr};
use std::sync::Mutex;
use std::time::{Duration, Instant};

use axum::extract::{ConnectInfo, Request, State};
use axum::http::{header, HeaderMap, HeaderValue, StatusCode};
use axum::middleware::Next;
use axum::response::{IntoResponse, Response};

use game_core::rules::WebError;

use super::api::ApiError;
use super::{
    Public, EMAIL_PATH, EMAIL_SEND_PATH, FORGOT_PATH, LOGIN_PATH, PASSWORD_PATH, REGISTER_PATH,
    RESET_PATH, VERIFY_PATH, VERIFY_SEND_PATH,
};

/// Đường dẫn tính vào `GAME_PUBLIC_REQUESTS_PER_MIN` (chỉ `POST`: `GET /account/forgot` chỉ hỏi bật hay tắt).
pub const RATED: [&str; 9] = [
    REGISTER_PATH,
    LOGIN_PATH,
    PASSWORD_PATH,
    FORGOT_PATH,
    RESET_PATH,
    VERIFY_SEND_PATH,
    VERIFY_PATH,
    EMAIL_SEND_PATH,
    EMAIL_PATH,
];

/// Bảng IP lớn hơn chừng này thì dọn các IP đã hồi đầy lượt; vẫn đầy thì xoá hết (IP giả không làm đầy bộ nhớ).
const IPS_MAX: usize = 10_000;

/// IP người gọi, middleware `limit` gắn vào request cho handler. `counted` là IP này có bị giới hạn không (loopback
/// không, trừ khi `GAME_LIMIT_LOOPBACK=1`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct ClientIp(pub IpAddr, pub bool);

/// IP của kết nối `peer`; khi `trust_proxy` thì lấy địa chỉ cuối cùng của `X-Forwarded-For` (địa chỉ proxy trước mặt
/// ghi vào: Caddy không có `trusted_proxies` bỏ giá trị người gọi gửi và ghi IP của kết nối tới nó). Header không có
/// hay không đọc được thì dùng IP của kết nối. IPv4 gói trong IPv6 tính như IPv4.
pub fn client_ip(peer: IpAddr, headers: &HeaderMap, trust_proxy: bool) -> IpAddr {
    let forwarded = || {
        let last = headers
            .get_all("x-forwarded-for")
            .iter()
            .next_back()?
            .to_str()
            .ok()?;
        last.rsplit(',').next()?.trim().parse::<IpAddr>().ok()
    };
    let ip = if trust_proxy { forwarded() } else { None };
    ip.unwrap_or(peer).to_canonical()
}

/// Thùng token mỗi IP: đầy `per_min` lượt, hồi `per_min` lượt mỗi phút; `per_min` = 0 là không giới hạn.
pub struct Rate {
    per_min: u32,
    ips: Mutex<HashMap<IpAddr, (f64, Instant)>>,
}

impl Rate {
    pub fn new(per_min: u32) -> Self {
        Self {
            per_min,
            ips: Mutex::new(HashMap::new()),
        }
    }

    /// `Err(giây)` khi hết lượt: số giây tới lúc có lại một lượt.
    pub fn take(&self, ip: IpAddr, now: Instant) -> Result<(), u64> {
        if self.per_min == 0 {
            return Ok(());
        }
        let cap = self.per_min as f64;
        let per_sec = cap / 60.0;
        let fill = |(tokens, at): (f64, Instant)| {
            (tokens + now.saturating_duration_since(at).as_secs_f64() * per_sec).min(cap)
        };
        let mut ips = self.ips.lock().unwrap_or_else(|e| e.into_inner());
        if ips.len() >= IPS_MAX && !ips.contains_key(&ip) {
            ips.retain(|_, e| fill(*e) < cap);
            if ips.len() >= IPS_MAX {
                ips.clear();
            }
        }
        let e = ips.entry(ip).or_insert((cap, now));
        let tokens = fill(*e);
        if tokens < 1.0 {
            *e = (tokens, now);
            return Err(((1.0 - tokens) / per_sec).ceil().max(1.0) as u64);
        }
        *e = (tokens - 1.0, now);
        Ok(())
    }
}

/// Tìm IP người gọi, gắn `ClientIp`; `POST` tới đường dẫn băm mật khẩu hay gửi thư (đăng ký, đăng nhập, đổi mật khẩu, xin
/// mã, đặt lại mật khẩu, xác minh và đổi Gmail: `RATED`) trừ một lượt.
/// Các đường dẫn khác rẻ (không băm) nên không tính: trang web gọi `/me` mỗi lần mở trang, nhiều người sau cùng một NAT
/// không chặn nhau. Loopback không tính, như giới hạn theo IP của cổng game (`GAME_LIMIT_LOOPBACK=1` thì tính).
pub(crate) async fn limit(State(p): State<Public>, mut req: Request, next: Next) -> Response {
    let peer = req
        .extensions()
        .get::<ConnectInfo<SocketAddr>>()
        .map_or(IpAddr::V4(Ipv4Addr::UNSPECIFIED), |c| c.0.ip());
    let ip = client_ip(peer, req.headers(), p.trust_proxy);
    let counted = p.shared.limits.limits.limit_loopback || !ip.is_loopback();
    req.extensions_mut().insert(ClientIp(ip, counted));
    if counted && req.method() == axum::http::Method::POST && RATED.contains(&req.uri().path()) {
        if let Err(wait) = p.rate.take(ip, Instant::now()) {
            let mut res = ApiError::of(StatusCode::TOO_MANY_REQUESTS, &WebError::TooManyRequests)
                .into_response();
            res.headers_mut()
                .insert(header::RETRY_AFTER, HeaderValue::from(wait));
            return res;
        }
    }
    next.run(req).await
}

/// Khoảng đếm lần đăng nhập sai mỗi IP.
pub const LOGIN_WINDOW: Duration = Duration::from_secs(15 * 60);

/// Lần đăng nhập sai (sai tên hay mật khẩu) mỗi IP trong `LOGIN_WINDOW`; đủ `max` lần thì chặn tới khi lần sai cũ nhất
/// ra khỏi khoảng. `max` = 0 là không giới hạn.
pub struct Fails {
    max: u32,
    ips: Mutex<HashMap<IpAddr, VecDeque<Instant>>>,
}

impl Fails {
    pub fn new(max: u32) -> Self {
        Self {
            max,
            ips: Mutex::new(HashMap::new()),
        }
    }

    fn prune(q: &mut VecDeque<Instant>, now: Instant) {
        while q
            .front()
            .is_some_and(|&t| now.saturating_duration_since(t) >= LOGIN_WINDOW)
        {
            q.pop_front();
        }
    }

    /// `Some(giây)` khi IP đang bị chặn: số giây tới lúc được thử lại.
    pub fn blocked(&self, ip: IpAddr, now: Instant) -> Option<u64> {
        if self.max == 0 {
            return None;
        }
        let mut ips = self.ips.lock().unwrap_or_else(|e| e.into_inner());
        let q = ips.get_mut(&ip)?;
        Self::prune(q, now);
        if q.is_empty() {
            ips.remove(&ip);
            return None;
        }
        (q.len() as u32 >= self.max).then(|| {
            let first = *q.front().expect("có lần sai");
            (LOGIN_WINDOW - now.saturating_duration_since(first))
                .as_secs()
                .max(1)
        })
    }

    pub fn failed(&self, ip: IpAddr, now: Instant) {
        if self.max == 0 {
            return;
        }
        let mut ips = self.ips.lock().unwrap_or_else(|e| e.into_inner());
        if ips.len() >= IPS_MAX && !ips.contains_key(&ip) {
            ips.retain(|_, q| {
                Self::prune(q, now);
                !q.is_empty()
            });
            if ips.len() >= IPS_MAX {
                ips.clear();
            }
        }
        ips.entry(ip).or_default().push_back(now);
    }
}
