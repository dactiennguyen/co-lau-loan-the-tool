//! API HTTP + JSON công khai cho người chơi (`docs/rules/public-api.md`): đăng ký, đăng nhập, xem tài khoản, đổi mật
//! khẩu từ trang web. Cổng riêng (`GAME_PUBLIC_ADDR`), router riêng, không dùng chung đường dẫn, cổng hay đăng nhập với
//! API quản trị (`crates/admin`); cùng tiến trình và cùng `Shared` với cổng game, nên luật đăng ký, băm mật khẩu và giới
//! hạn đăng ký theo IP là một.

mod account;
mod api;
mod donate;
mod gmail;
mod ip;
mod recover;
mod referral;
mod register;
pub mod session;
mod site;

use std::net::SocketAddr;
use std::sync::Arc;

use axum::extract::DefaultBodyLimit;
use axum::middleware;
use axum::routing::{get, post};
use axum::{Json, Router};
use serde_json::{json, Value};
use tokio::net::TcpListener;

use game_server::Shared;

pub use api::ApiError;
pub use ip::{client_ip, Fails, Rate};
pub use session::{Keys, Secret};

/// Thân request tối đa: form đăng ký chỉ vài trăm byte.
pub const BODY_MAX: usize = 4 * 1024;
/// `POST` đăng ký, đăng nhập, đổi mật khẩu, xin mã, đặt lại mật khẩu, xác minh và đổi Gmail mỗi phút mỗi IP mặc định
/// (`GAME_PUBLIC_REQUESTS_PER_MIN`; đường dẫn khác không tính).
pub const REQUESTS_PER_MIN: u32 = 10;

/// Lần đăng nhập sai mỗi IP trong 15 phút mặc định (`GAME_PUBLIC_LOGIN_FAILS`).
pub const LOGIN_FAILS: u32 = 10;

pub const HEALTH_PATH: &str = "/api/v1/health";
pub const REGISTER_PATH: &str = "/api/v1/account/register";
pub const CAPTCHA_PATH: &str = "/api/v1/account/captcha";
pub const LOGIN_PATH: &str = "/api/v1/account/login";
pub const ME_PATH: &str = "/api/v1/account/me";
pub const LOGOUT_PATH: &str = "/api/v1/account/logout";
pub const PASSWORD_PATH: &str = "/api/v1/account/password";
/// `GET`: quên mật khẩu bật hay tắt; `POST`: gửi mã tới Gmail (docs/rules/recover.md).
pub const FORGOT_PATH: &str = "/api/v1/account/forgot";
pub const RESET_PATH: &str = "/api/v1/account/reset";
/// Gửi mã xác minh tới Gmail đang dùng; nhập mã (docs/rules/verify.md#trên-web).
pub const VERIFY_SEND_PATH: &str = "/api/v1/account/verify/send";
pub const VERIFY_PATH: &str = "/api/v1/account/verify";
/// Đổi Gmail: mật khẩu + Gmail mới (gửi mã tới Gmail mới); nhập mã.
pub const EMAIL_SEND_PATH: &str = "/api/v1/account/email/send";
pub const EMAIL_PATH: &str = "/api/v1/account/email";
pub const DONATE_CONFIG_PATH: &str = "/api/v1/donate/config";
pub const DONATE_MINE_PATH: &str = "/api/v1/donate/mine";
pub const DONATE_WEBHOOK_PATH: &str = "/api/v1/donate/webhook/sieuthicode";
/// `GET`: mã giới thiệu của mình; `POST`: nhập mã (docs/rules/referral.md#trên-web).
pub const REFERRAL_PATH: &str = "/api/v1/referral";
/// Cài đặt trang web do quản trị đặt (docs/rules/site.md).
pub const SITE_PATH: &str = "/api/v1/site";
pub use donate::{WEBHOOK_BODY_MAX, WEBHOOK_TX_MAX};
pub use site::SITE_CACHE_SECS;

/// Biến môi trường của cổng này (README.md, mục "Biến môi trường").
pub const ENV: [&str; 7] = [
    "GAME_PUBLIC_ADDR",
    "GAME_PUBLIC_TRUST_PROXY",
    "GAME_PUBLIC_REQUESTS_PER_MIN",
    "GAME_PUBLIC_SESSION_SECRET",
    "GAME_PUBLIC_COOKIE_SECURE",
    "GAME_PUBLIC_LOGIN_FAILS",
    "GAME_PUBLIC_DONATE_SECRET",
];

/// Cấu hình từ `GAME_PUBLIC_*`.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Config {
    pub addr: SocketAddr,
    /// `GAME_PUBLIC_TRUST_PROXY=1`: IP người chơi lấy từ `X-Forwarded-For` (chỉ bật khi cổng chỉ mở cho proxy, ví dụ
    /// Caddy trên cùng máy).
    pub trust_proxy: bool,
    /// `GAME_PUBLIC_REQUESTS_PER_MIN`, 0 là không giới hạn.
    pub requests_per_min: u32,
    /// `GAME_PUBLIC_SESSION_SECRET` (≥ 32 ký tự): khoá ký phiên đăng nhập; không đặt thì đăng nhập, xem tài khoản trả
    /// 503, đăng ký vẫn chạy.
    pub session_secret: Option<Secret>,
    /// `GAME_PUBLIC_COOKIE_SECURE` (mặc định 1): cookie phiên có `Secure`. Chỉ tắt khi thử trên máy bằng http.
    pub cookie_secure: bool,
    /// `GAME_PUBLIC_LOGIN_FAILS`: lần đăng nhập sai mỗi IP trong 15 phút, 0 là không giới hạn.
    pub login_fails: u32,
    /// `GAME_PUBLIC_DONATE_SECRET`: khoá SieuThiCode gửi ở header `signature` của webhook ủng hộ, dùng khi trang quản trị
    /// chưa đặt khoá; không có khoá nào thì webhook trả 503 (docs/rules/donate.md#webhook).
    pub donate_secret: Option<Secret>,
}

fn parse_bool(v: &str) -> Option<bool> {
    match v.trim().to_lowercase().as_str() {
        "1" | "true" | "on" | "yes" => Some(true),
        "0" | "false" | "off" | "no" => Some(false),
        _ => None,
    }
}

impl Config {
    /// `Ok(None)` khi không đặt `GAME_PUBLIC_ADDR` (không mở cổng).
    pub fn from_vars(get: impl Fn(&str) -> Option<String>) -> Result<Option<Self>, String> {
        let set = |k: &str| {
            get(k)
                .map(|v| v.trim().to_string())
                .filter(|v| !v.is_empty())
        };
        let Some(addr) = set("GAME_PUBLIC_ADDR") else {
            return Ok(None);
        };
        let addr: SocketAddr = addr
            .parse()
            .map_err(|_| format!("GAME_PUBLIC_ADDR sai: {addr:?} (ví dụ 127.0.0.1:7781)"))?;
        let bind_any = set("GAME_BIND_ANY").and_then(|v| parse_bool(&v)) == Some(true);
        if !addr.ip().is_loopback() && !bind_any {
            return Err(
                "GAME_PUBLIC_ADDR chỉ nghe được trên 127.0.0.1 hoặc ::1 (chưa có TLS: đặt proxy HTTPS như Caddy phía \
                 trước; trong Docker: GAME_BIND_ANY=1)"
                    .into(),
            );
        }
        let trust_proxy = match set("GAME_PUBLIC_TRUST_PROXY") {
            None => false,
            Some(v) => parse_bool(&v).ok_or_else(|| {
                format!("GAME_PUBLIC_TRUST_PROXY phải là 0 hoặc 1, không phải {v:?}")
            })?,
        };
        let num = |k: &str, default: u32| -> Result<u32, String> {
            match set(k) {
                None => Ok(default),
                Some(v) => v
                    .parse()
                    .map_err(|_| format!("{k} phải là số nguyên không âm, không phải {v:?}")),
            }
        };
        let requests_per_min = num("GAME_PUBLIC_REQUESTS_PER_MIN", REQUESTS_PER_MIN)?;
        let login_fails = num("GAME_PUBLIC_LOGIN_FAILS", LOGIN_FAILS)?;
        // Không in giá trị khoá trong câu báo.
        let session_secret = match set("GAME_PUBLIC_SESSION_SECRET") {
            None => None,
            Some(k) if k.len() < session::SECRET_MIN => {
                return Err(format!(
                    "GAME_PUBLIC_SESSION_SECRET phải dài ít nhất {} ký tự (sinh bằng `openssl rand -hex 32`)",
                    session::SECRET_MIN
                ))
            }
            Some(k) => Some(Secret(k)),
        };
        let cookie_secure = match set("GAME_PUBLIC_COOKIE_SECURE") {
            None => true,
            Some(v) => parse_bool(&v).ok_or_else(|| {
                format!("GAME_PUBLIC_COOKIE_SECURE phải là 0 hoặc 1, không phải {v:?}")
            })?,
        };
        let donate_secret = set("GAME_PUBLIC_DONATE_SECRET").map(Secret);
        Ok(Some(Self {
            addr,
            trust_proxy,
            requests_per_min,
            session_secret,
            cookie_secure,
            login_fails,
            donate_secret,
        }))
    }

    pub fn describe(&self) -> String {
        let rate = match self.requests_per_min {
            0 => "không giới hạn request".to_string(),
            n => format!("{n} request/phút mỗi IP"),
        };
        let ip = if self.trust_proxy {
            "IP lấy từ X-Forwarded-For"
        } else {
            "IP của kết nối"
        };
        let login = if self.session_secret.is_some() {
            format!(
                "đăng nhập web bật (cookie{}; {} lần sai/15 phút mỗi IP)",
                if self.cookie_secure {
                    " Secure"
                } else {
                    " không Secure"
                },
                self.login_fails
            )
        } else {
            "đăng nhập web tắt (chưa đặt GAME_PUBLIC_SESSION_SECRET)".to_string()
        };
        let donate = if self.donate_secret.is_some() {
            "khoá webhook ủng hộ từ GAME_PUBLIC_DONATE_SECRET (khoá đặt trên trang quản trị dùng trước)"
        } else {
            "khoá webhook ủng hộ: chỉ khoá đặt trên trang quản trị (chưa đặt GAME_PUBLIC_DONATE_SECRET)"
        };
        format!("{rate}; {ip}; {login}; {donate}")
    }
}

/// State của router công khai.
#[derive(Clone)]
pub struct Public {
    pub(crate) shared: Shared,
    pub(crate) trust_proxy: bool,
    pub(crate) rate: Arc<Rate>,
    /// `None`: đăng nhập trên web tắt.
    pub(crate) keys: Option<Keys>,
    pub(crate) cookie_secure: bool,
    pub(crate) fails: Arc<Fails>,
}

impl Public {
    pub fn new(shared: Shared) -> Self {
        Self {
            shared,
            trust_proxy: false,
            rate: Arc::new(Rate::new(REQUESTS_PER_MIN)),
            keys: None,
            cookie_secure: true,
            fails: Arc::new(Fails::new(LOGIN_FAILS)),
        }
    }

    pub fn with_config(self, cfg: &Config) -> Self {
        let p = self
            .with_trust_proxy(cfg.trust_proxy)
            .with_requests_per_min(cfg.requests_per_min)
            .with_cookie_secure(cfg.cookie_secure)
            .with_login_fails(cfg.login_fails);
        let p = match &cfg.donate_secret {
            Some(k) => p.with_donate_secret(&k.0),
            None => p,
        };
        match &cfg.session_secret {
            Some(k) => p.with_session_secret(k.0.as_bytes()),
            None => p,
        }
    }

    /// Khoá webhook ủng hộ từ biến môi trường; khoá đặt trên trang quản trị dùng trước (`Shared::donate_keys`).
    pub fn with_donate_secret(self, secret: &str) -> Self {
        self.shared.donate_keys.set_env(secret);
        self
    }

    /// Bật đăng nhập trên web với khoá ký này.
    pub fn with_session_secret(mut self, secret: &[u8]) -> Self {
        self.keys = Some(Keys::new(secret));
        self
    }

    pub fn with_cookie_secure(mut self, on: bool) -> Self {
        self.cookie_secure = on;
        self
    }

    pub fn with_login_fails(mut self, n: u32) -> Self {
        self.fails = Arc::new(Fails::new(n));
        self
    }

    pub fn with_trust_proxy(mut self, on: bool) -> Self {
        self.trust_proxy = on;
        self
    }

    pub fn with_requests_per_min(mut self, n: u32) -> Self {
        self.rate = Arc::new(Rate::new(n));
        self
    }
}

async fn health() -> Json<Value> {
    Json(json!({ "ok": true }))
}

/// Mọi đường dẫn của cổng này là API: không có thì 404 JSON, sai method 405 JSON, mọi response bọc envelope.
/// Webhook ủng hộ nằm ngoài envelope (dịch vụ ngân hàng đọc `{status, msg}`) và có giới hạn thân riêng.
pub fn router(p: Public) -> Router {
    let api = Router::new()
        .route(HEALTH_PATH, get(health))
        .route(REGISTER_PATH, post(register::register))
        .route(CAPTCHA_PATH, get(register::captcha))
        .route(LOGIN_PATH, post(account::login))
        .route(ME_PATH, get(account::me))
        .route(LOGOUT_PATH, post(account::logout))
        .route(PASSWORD_PATH, post(account::change_password))
        .route(FORGOT_PATH, get(recover::status).post(recover::forgot))
        .route(RESET_PATH, post(recover::reset))
        .route(VERIFY_SEND_PATH, post(gmail::verify_send))
        .route(VERIFY_PATH, post(gmail::verify_code))
        .route(EMAIL_SEND_PATH, post(gmail::email_send))
        .route(EMAIL_PATH, post(gmail::email_change))
        .route(DONATE_CONFIG_PATH, get(donate::config))
        .route(DONATE_MINE_PATH, get(donate::mine))
        .route(REFERRAL_PATH, get(referral::get).post(referral::enter))
        .route(SITE_PATH, get(site::get))
        .fallback(api::not_found)
        .layer(middleware::from_fn_with_state(p.clone(), ip::limit))
        .layer(DefaultBodyLimit::max(BODY_MAX))
        .with_state(p.clone())
        .layer(middleware::from_fn(api::envelope));
    Router::new()
        .route(DONATE_WEBHOOK_PATH, post(donate::webhook))
        .layer(DefaultBodyLimit::max(WEBHOOK_BODY_MAX))
        .with_state(p)
        .merge(api)
}

pub async fn serve(listener: TcpListener, p: Public) -> std::io::Result<()> {
    axum::serve(
        listener,
        router(p).into_make_service_with_connect_info::<SocketAddr>(),
    )
    .await
}

#[cfg(test)]
mod tests;
