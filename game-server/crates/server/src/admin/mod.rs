//! API quản trị HTTP + JSON và phát trang quản trị (`admin/dist`) ở cổng riêng, cùng tiến trình với game
//! (`docs/rules/admin.md`).

mod actions;
mod auth;
mod error;
mod events;
mod view;

use std::net::SocketAddr;
use std::path::{Path, PathBuf};
use std::sync::Arc;
use std::time::Instant;

use axum::extract::DefaultBodyLimit;
use axum::http::{header, HeaderValue, Request};
use axum::middleware::{self, Next};
use axum::response::Response;
use axum::routing::{delete, get, post};
use axum::Router;
use tokio::net::TcpListener;
use tower_http::services::{ServeDir, ServeFile};
use tower_http::set_header::SetResponseHeaderLayer;

use crate::Shared;

pub use auth::{Sessions, SESSION_COOKIE, SESSION_MAX, SESSION_TTL_MS, TOKEN_MIN};
pub use error::ApiError;
pub use events::Events;

/// Thân request tối đa.
pub const BODY_MAX: usize = 64 * 1024;

pub const CSP: &str = "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'";

/// Cấu hình cổng admin, từ `GAME_ADMIN_*` (README.md, mục "Chạy").
#[derive(Debug, Clone)]
pub struct Config {
    pub addr: SocketAddr,
    pub token: String,
    pub ui: Option<PathBuf>,
}

impl Config {
    /// `Ok(None)` khi không đặt `GAME_ADMIN_ADDR` (không mở API).
    pub fn from_vars(get: impl Fn(&str) -> Option<String>) -> Result<Option<Self>, String> {
        let Some(addr) = get("GAME_ADMIN_ADDR").filter(|s| !s.trim().is_empty()) else {
            return Ok(None);
        };
        let addr: SocketAddr = addr
            .trim()
            .parse()
            .map_err(|_| format!("GAME_ADMIN_ADDR sai: {addr}"))?;
        if !addr.ip().is_loopback() {
            return Err(
                "Chưa có TLS: GAME_ADMIN_ADDR chỉ nghe được trên 127.0.0.1 hoặc ::1 (dùng đường hầm SSH từ máy khác)"
                    .into(),
            );
        }
        let token = get("GAME_ADMIN_TOKEN").unwrap_or_default();
        if token.trim().chars().count() < TOKEN_MIN {
            return Err(format!(
                "Có GAME_ADMIN_ADDR thì cần GAME_ADMIN_TOKEN dài ít nhất {TOKEN_MIN} ký tự"
            ));
        }
        let ui = match get("GAME_ADMIN_UI").filter(|s| !s.trim().is_empty()) {
            None => None,
            Some(dir) => {
                let dir = PathBuf::from(dir.trim());
                if !dir.join("index.html").is_file() {
                    return Err(format!(
                        "GAME_ADMIN_UI={} không có index.html (chạy `npm run build` trong admin/ trước)",
                        dir.display()
                    ));
                }
                Some(dir)
            }
        };
        Ok(Some(Self {
            addr,
            token: token.trim().to_string(),
            ui,
        }))
    }

    pub fn from_env() -> Result<Option<Self>, String> {
        Self::from_vars(|k| std::env::var(k).ok())
    }
}

/// State của router admin.
#[derive(Clone)]
pub struct Admin {
    pub(crate) shared: Shared,
    pub(crate) token: Arc<str>,
    pub(crate) sessions: Arc<Sessions>,
    pub(crate) started: Instant,
    /// "PostgreSQL" hay "bộ nhớ".
    pub(crate) store_kind: &'static str,
    /// Đường dẫn `world.toml` server đang dùng (cho `POST /world/validate`).
    pub(crate) data_path: Option<Arc<str>>,
    pub(crate) sim: Arc<tokio::sync::Semaphore>,
}

impl Admin {
    pub fn new(shared: Shared, token: &str, store_kind: &'static str) -> Self {
        Self {
            shared,
            token: token.into(),
            sessions: Arc::new(Sessions::default()),
            started: Instant::now(),
            store_kind,
            data_path: None,
            sim: Arc::new(tokio::sync::Semaphore::new(1)),
        }
    }

    pub fn with_data_path(mut self, path: &str) -> Self {
        self.data_path = Some(path.into());
        self
    }

    pub(crate) fn now(&self) -> u64 {
        (self.shared.clock)()
    }
}

/// Router đầy đủ: `/admin/v1/*` là API, còn lại là trang quản trị (khi có `ui`).
pub fn router(admin: Admin, ui: Option<&Path>) -> Router {
    let protected = Router::new()
        .route("/session", get(auth::session))
        .route("/status", get(view::status))
        .route("/maps", get(view::maps))
        .route("/players", get(view::players))
        .route("/players/{id}", get(view::player))
        .route("/players/{id}/kick", post(actions::kick))
        .route("/players/{id}/edit", post(actions::edit))
        .route("/accounts/{username}/lock", post(actions::lock))
        .route("/accounts/{username}/unlock", post(actions::unlock))
        .route("/quests/stuck", get(view::stuck))
        .route("/audit", get(view::audit))
        .route("/items", get(view::items))
        .route("/mobs", get(view::mobs))
        .route("/mail", post(actions::mail))
        .route("/announce", post(actions::announce))
        .route("/market", get(view::market))
        .route("/market/{id}", delete(actions::market_remove))
        .route("/bosses", get(events::bosses))
        .route("/bosses/{spawn}/start", post(events::boss_start))
        .route("/events", get(events::get_events).put(events::put_events))
        .route("/world/validate", post(events::validate))
        .route("/sim/battle", post(events::sim))
        .route_layer(middleware::from_fn_with_state(admin.clone(), auth::require));
    let api = Router::new()
        .route("/login", post(auth::login))
        .route("/logout", post(auth::logout))
        .merge(protected)
        .fallback(error::not_found)
        .layer(middleware::from_fn_with_state(admin.clone(), auth::rate))
        .layer(DefaultBodyLimit::max(BODY_MAX))
        .with_state(admin);
    let mut app = Router::new().nest("/admin/v1", api);
    app = match ui {
        Some(dir) => app
            .fallback_service(ServeDir::new(dir).fallback(ServeFile::new(dir.join("index.html")))),
        None => app.fallback(error::no_ui),
    };
    app.layer(middleware::from_fn(cache))
        .layer(SetResponseHeaderLayer::overriding(
            header::CONTENT_SECURITY_POLICY,
            HeaderValue::from_static(CSP),
        ))
        .layer(SetResponseHeaderLayer::overriding(
            header::X_FRAME_OPTIONS,
            HeaderValue::from_static("DENY"),
        ))
        .layer(SetResponseHeaderLayer::overriding(
            header::X_CONTENT_TYPE_OPTIONS,
            HeaderValue::from_static("nosniff"),
        ))
}

/// File trong `assets/` có hash trong tên nên cache lâu; mọi thứ khác (index.html, API) không cache.
async fn cache(req: Request<axum::body::Body>, next: Next) -> Response {
    let long = req.uri().path().starts_with("/assets/");
    let mut res = next.run(req).await;
    let v = if long {
        "public, max-age=31536000, immutable"
    } else {
        "no-cache"
    };
    res.headers_mut()
        .insert(header::CACHE_CONTROL, HeaderValue::from_static(v));
    res
}

pub async fn serve(
    listener: TcpListener,
    admin: Admin,
    ui: Option<PathBuf>,
) -> std::io::Result<()> {
    let app = router(admin, ui.as_deref());
    axum::serve(listener, app).await
}

#[cfg(test)]
mod tests;
