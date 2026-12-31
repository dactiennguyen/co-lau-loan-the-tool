//! API quản trị HTTP + JSON ở cổng riêng, cùng tiến trình với game (`docs/rules/admin.md`): đường dẫn
//! `/api/v1/admin/*`, response bọc như ola (`api.rs`), Swagger UI ở `/swagger`, còn lại là trang quản trị
//! (`admin/dist`).

mod accounts;
mod actions;
mod alerts;
mod announcements;
pub mod api;
mod auth;
mod bag;
mod boss_history;
mod clan_war;
mod clans;
mod config;
mod donate;
mod drops;
mod earnings;
mod economy;
mod email;
mod error;
mod events;
mod gift_batches;
mod gift_stats;
mod gold_bar;
mod history;
pub mod jwt;
mod logs;
mod map_bosses;
mod market_stats;
mod metrics;
mod mob_ai;
mod package_hits;
mod perms;
mod pvp;
mod referral;
mod register_guard;
mod restore;
mod server_events;
mod shops;
mod snow_stats;
mod social;
mod spend_stats;
mod trials;
mod verify;
mod view;

use std::net::SocketAddr;
use std::path::{Path, PathBuf};
use std::sync::Arc;
use std::time::Instant;

use axum::extract::DefaultBodyLimit;
use axum::http::{header, HeaderValue, Request};
use axum::middleware::{self, Next};
use axum::response::{IntoResponse, Response};
use axum::Router;
use tokio::net::TcpListener;
use tower_http::services::{ServeDir, ServeFile};
use tower_http::set_header::SetResponseHeaderLayer;
use utoipa::OpenApi;
use utoipa_axum::router::OpenApiRouter;
use utoipa_axum::routes;
use utoipa_swagger_ui::SwaggerUi;

use api::Common;
use game_server::Shared;

pub use accounts::{
    check_password, check_username, hash_password, normalize, verify_password, ITERATIONS,
    PASSWORD_MIN,
};
pub use api::API_PREFIX;
pub use auth::{
    Limits, ACCESS_TTL_MS, RATE_BURST, RATE_PER_SEC, REFRESH_COOKIE, REFRESH_GRACE_MS,
    REFRESH_TTL_MS, SESSIONS_PER_ACCOUNT,
};
pub use error::ApiError;
pub use events::Events;

/// Thân request tối đa. Bảng cấu hình gửi nguyên cả bảng: `quests` 104 nhiệm vụ đã quá 64 KB, `spawns` cũng sát mức đó.
pub const BODY_MAX: usize = 256 * 1024;

pub const CSP: &str = "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'";

/// Swagger UI và file OpenAPI.
pub const SWAGGER_PATH: &str = "/swagger";
pub const OPENAPI_PATH: &str = "/swagger/doc.json";

/// Chuỗi bí mật: `Debug` không in giá trị.
#[derive(Clone, PartialEq, Eq)]
pub struct Secret(pub String);

impl std::fmt::Debug for Secret {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        f.write_str("Secret(***)")
    }
}

/// Cấu hình cổng admin, từ `GAME_ADMIN_*` (README.md, mục "Chạy").
#[derive(Debug, Clone)]
pub struct Config {
    pub addr: SocketAddr,
    /// `GAME_ADMIN_USER`, `GAME_ADMIN_PASSWORD`: tạo tài khoản quản trị đầu tiên khi bảng còn trống (`Admin::bootstrap`).
    pub first: Option<(String, Secret)>,
    pub ui: Option<PathBuf>,
    /// `GAME_ADMIN_SWAGGER=0` tắt Swagger UI (mặc định bật; cổng chỉ nghe loopback).
    pub swagger: bool,
    /// `GAME_ADMIN_JWT_SECRET`: khoá ký access token (ít nhất 32 ký tự). Không đặt thì mỗi lần khởi động sinh khoá ngẫu
    /// nhiên (access token cũ hết dùng, trang quản trị tự làm mới bằng refresh token).
    pub jwt_secret: Option<Secret>,
}

/// `GAME_BIND_ANY=1`: cho nghe ngoài loopback, chỉ dùng trong Docker (compose chỉ mở cổng ra 127.0.0.1 của máy chạy).
pub fn bind_any(get: impl Fn(&str) -> Option<String>) -> bool {
    get("GAME_BIND_ANY").is_some_and(|v| {
        matches!(
            v.trim().to_lowercase().as_str(),
            "1" | "true" | "on" | "yes"
        )
    })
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
        if !addr.ip().is_loopback() && !bind_any(&get) {
            return Err(
                "Chưa có TLS: GAME_ADMIN_ADDR chỉ nghe được trên 127.0.0.1 hoặc ::1 (dùng đường hầm SSH từ máy khác)"
                    .into(),
            );
        }
        let first = first_account(&get)?;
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
        let swagger = !matches!(
            get("GAME_ADMIN_SWAGGER")
                .unwrap_or_default()
                .trim()
                .to_lowercase()
                .as_str(),
            "0" | "false" | "off" | "no"
        );
        let jwt_secret = match get("GAME_ADMIN_JWT_SECRET").filter(|s| !s.trim().is_empty()) {
            None => None,
            Some(k) if k.trim().len() < jwt::SECRET_MIN => {
                return Err(format!(
                    "GAME_ADMIN_JWT_SECRET phải dài ít nhất {} ký tự (sinh bằng `openssl rand -hex 32`)",
                    jwt::SECRET_MIN
                ))
            }
            Some(k) => Some(Secret(k.trim().to_string())),
        };
        Ok(Some(Self {
            addr,
            first,
            ui,
            swagger,
            jwt_secret,
        }))
    }

    pub fn from_env() -> Result<Option<Self>, String> {
        Self::from_vars(|k| std::env::var(k).ok())
    }
}

/// `GAME_ADMIN_USER` + `GAME_ADMIN_PASSWORD`: đặt cả hai hay không đặt cái nào; tên và mật khẩu đúng dạng.
pub fn first_account(
    get: impl Fn(&str) -> Option<String>,
) -> Result<Option<(String, Secret)>, String> {
    let set = |k: &str| get(k).filter(|v| !v.trim().is_empty());
    match (set("GAME_ADMIN_USER"), set("GAME_ADMIN_PASSWORD")) {
        (None, None) => Ok(None),
        (Some(u), Some(p)) => {
            let u = normalize(&u);
            check_username(&u).map_err(|e| format!("GAME_ADMIN_USER: {}", game_i18n::vi(&e)))?;
            check_password(&p).map_err(|e| format!("GAME_ADMIN_PASSWORD: {}", game_i18n::vi(&e)))?;
            Ok(Some((u, Secret(p))))
        }
        _ => Err("GAME_ADMIN_USER và GAME_ADMIN_PASSWORD phải đặt cùng nhau (tài khoản quản trị đầu tiên)".into()),
    }
}

/// State của router admin.
#[derive(Clone)]
pub struct Admin {
    pub(crate) shared: Shared,
    pub(crate) limits: Arc<Limits>,
    /// Khoá ký access token (`jwt.rs`).
    pub(crate) keys: jwt::Keys,
    /// Số vòng PBKDF2 cho mật khẩu mới (`accounts::ITERATIONS`; test đặt nhỏ cho nhanh).
    pub(crate) iterations: u32,
    /// Một lần khoá/mở tài khoản mỗi lúc (`accounts.rs`).
    pub(crate) account_lock: Arc<tokio::sync::Mutex<()>>,
    pub(crate) started: Instant,
    /// "PostgreSQL" hay "bộ nhớ".
    pub(crate) store_kind: &'static str,
    /// Đường dẫn `world.toml` server đang dùng (cho `POST /world/validate`).
    pub(crate) data_path: Option<Arc<str>>,
    pub(crate) sim: Arc<tokio::sync::Semaphore>,
    pub(crate) swagger: bool,
    /// Một lần sửa cấu hình mỗi lúc (`config.rs`).
    pub(crate) config_lock: Arc<tokio::sync::Mutex<()>>,
}

impl Admin {
    pub fn new(shared: Shared, store_kind: &'static str) -> Self {
        Self {
            shared,
            limits: Arc::new(Limits::default()),
            keys: jwt::Keys::random(),
            iterations: ITERATIONS,
            account_lock: Arc::default(),
            started: Instant::now(),
            store_kind,
            data_path: None,
            sim: Arc::new(tokio::sync::Semaphore::new(1)),
            swagger: true,
            config_lock: Arc::default(),
        }
    }

    pub fn with_data_path(mut self, path: &str) -> Self {
        self.data_path = Some(path.into());
        self
    }

    /// Số vòng PBKDF2 cho mật khẩu mới (chỉ test đặt nhỏ hơn `ITERATIONS`).
    pub fn with_iterations(mut self, n: u32) -> Self {
        self.iterations = n.max(1);
        self
    }

    /// Khoá ký access token (`GAME_ADMIN_JWT_SECRET`); mặc định là khoá ngẫu nhiên mỗi lần khởi động.
    pub fn with_jwt_secret(mut self, secret: &[u8]) -> Self {
        self.keys = jwt::Keys::new(secret);
        self
    }

    pub fn with_swagger(mut self, on: bool) -> Self {
        self.swagger = on;
        self
    }

    pub(crate) fn now(&self) -> u64 {
        (self.shared.clock)()
    }
}

#[derive(OpenApi)]
#[openapi(
    info(
        title = "Thập Nhị Sứ Quân · API quản trị",
        version = "1.0",
        description = "API quản trị của game-server (docs/rules/admin.md). Mọi response bọc dạng \
            `{success, status, traceId, timestamp, path, data}`, lỗi là `{success: false, …, error}`. \
            Danh sách có trang nhận `limit`, `offset` và trả `{items, total, limit, offset}`. \
            Thời điểm trong `data` là ms Unix."
    ),
    servers((url = "/api/v1/admin")),
    security(("bearerAuth" = [])),
    tags(
        (name = "Đăng nhập"),
        (name = "Tổng quan"),
        (name = "Người chơi"),
        (name = "Tài khoản"),
        (name = "Thư và thông báo"),
        (name = "Chợ trời"),
        (name = "Boss và sự kiện"),
        (name = "Dữ liệu"),
        (name = "Lịch sử"),
        (name = "Cảnh báo"),
        (name = "Ủng hộ"),
        (name = "Cấu hình"),
        (name = "Tài khoản quản trị"),
        (name = "Sứ quân"),
    ),
    components(schemas(api::ApiErrorBody))
)]
struct ApiDoc;

/// Router API (đường dẫn tương đối, chưa gắn `API_PREFIX`) và tài liệu OpenAPI của nó.
fn api_parts(admin: &Admin) -> (Router<Admin>, utoipa::openapi::OpenApi) {
    let protected = OpenApiRouter::new()
        .routes(routes!(auth::me))
        .routes(routes!(auth::change_password))
        .routes(routes!(accounts::list, accounts::create))
        .routes(routes!(accounts::patch))
        .routes(routes!(accounts::reset_password))
        .routes(routes!(accounts::permissions))
        .routes(routes!(accounts::roles))
        .routes(routes!(view::overview))
        .routes(routes!(view::maps))
        .routes(routes!(view::players))
        .routes(routes!(view::player, actions::edit))
        .routes(routes!(bag::give))
        .routes(routes!(bag::remove))
        .routes(routes!(bag::lock))
        .routes(routes!(restore::restore))
        .routes(routes!(alerts::list))
        .routes(routes!(package_hits::list))
        .routes(routes!(alerts::patch))
        .routes(routes!(alerts::scan))
        .routes(routes!(alerts::seen))
        .routes(routes!(donate::list))
        .routes(routes!(donate::stats))
        .routes(routes!(donate::milestones))
        .routes(routes!(donate::assign))
        .routes(routes!(donate::retry))
        .routes(routes!(donate::ignore))
        .routes(routes!(donate::webhook_key, donate::set_webhook_key))
        .routes(routes!(referral::list))
        .routes(routes!(referral::stats))
        .routes(routes!(referral::remove))
        .routes(routes!(email::get, email::set))
        .routes(routes!(email::test))
        .routes(routes!(verify::get, verify::set))
        .routes(routes!(register_guard::get, register_guard::set))
        .routes(routes!(verify::account_get, verify::account_set))
        .routes(routes!(verify::account_email))
        .routes(routes!(social::friends))
        .routes(routes!(social::mails))
        .routes(routes!(social::ranking))
        .routes(routes!(clans::list))
        .routes(routes!(clans::get))
        .routes(routes!(clans::notice))
        .routes(routes!(clans::rename))
        .routes(routes!(clans::disband))
        .routes(routes!(clans::kick))
        .routes(routes!(clans::leader))
        .routes(routes!(clans::adjust))
        .routes(routes!(clans::clear_chat))
        .routes(routes!(clans::refund_raid))
        .routes(routes!(clans::cancel_disband))
        .routes(routes!(clans::tactic))
        .routes(routes!(social::gift_usage))
        .routes(routes!(social::gift_players))
        .routes(routes!(gift_stats::stats))
        .routes(routes!(gift_batches::list, gift_batches::create))
        .routes(routes!(gift_batches::get, gift_batches::edit))
        .routes(routes!(gift_batches::set_time))
        .routes(routes!(gift_batches::codes))
        .routes(routes!(gift_batches::export))
        .routes(routes!(gold_bar::history))
        .routes(routes!(spend_stats::stats))
        .routes(routes!(snow_stats::stats))
        .routes(routes!(trials::stats))
        .routes(routes!(trials::reset))
        .routes(routes!(social::skills))
        .routes(routes!(social::reports))
        .routes(routes!(actions::kick))
        .routes(routes!(actions::remove_pin_lock))
        .routes(routes!(actions::lock))
        .routes(routes!(actions::unlock))
        .routes(routes!(actions::set_clone))
        .routes(routes!(actions::reset_password))
        .routes(routes!(metrics::metrics))
        .routes(routes!(view::stuck))
        .routes(routes!(view::logs))
        .routes(routes!(view::items))
        .routes(routes!(view::items_all))
        .routes(routes!(view::item_groups))
        .routes(routes!(view::mobs))
        .routes(routes!(actions::mail))
        .routes(routes!(actions::announce))
        .routes(routes!(announcements::list, announcements::create))
        .routes(routes!(announcements::edit, announcements::remove))
        .routes(routes!(announcements::enable))
        .routes(routes!(announcements::disable))
        .routes(routes!(announcements::send_now))
        .routes(routes!(view::market))
        .routes(routes!(actions::market_remove))
        .routes(routes!(events::bosses))
        .routes(routes!(events::boss_start))
        .routes(routes!(events::boss_board))
        .routes(routes!(boss_history::list))
        .routes(routes!(boss_history::detail))
        .routes(routes!(map_bosses::list))
        .routes(routes!(map_bosses::edit))
        .routes(routes!(map_bosses::respawn))
        .routes(routes!(clan_war::live))
        .routes(routes!(clan_war::weeks))
        .routes(routes!(clan_war::mails))
        .routes(routes!(
            server_events::get_events,
            server_events::put_events
        ))
        .routes(routes!(server_events::add))
        .routes(routes!(server_events::edit, server_events::remove))
        .routes(routes!(events::validate))
        .routes(routes!(events::sim))
        .routes(routes!(pvp::preview))
        .routes(routes!(config::list))
        .routes(routes!(config::get, config::set, config::reset))
        .routes(routes!(config::history))
        .routes(routes!(config::restore))
        .routes(routes!(config::keep))
        .routes(routes!(drops::mobs))
        .routes(routes!(drops::preview, drops::preview_draft))
        .routes(routes!(shops::npcs))
        .routes(routes!(drops::curve))
        .routes(routes!(mob_ai::smartness))
        .routes(routes!(mob_ai::weights))
        .routes(routes!(history::battles))
        .routes(routes!(history::items))
        .routes(routes!(history::sources))
        .routes(routes!(history::drop_stats))
        .routes(routes!(economy::economy))
        .routes(routes!(earnings::earnings))
        .routes(routes!(market_stats::market_stats))
        .routes(routes!(history::export))
        .routes(routes!(logs::player_actions))
        .routes(routes!(logs::actions))
        .routes(routes!(logs::action_stats))
        .routes(routes!(logs::logins))
        .routes(routes!(logs::player_logins))
        .routes(routes!(logs::login_ips))
        .routes(routes!(logs::login_devices))
        .routes(routes!(logs::journal))
        .routes(routes!(logs::history_labels))
        .route_layer(middleware::from_fn_with_state(admin.clone(), auth::require));
    let (router, mut spec) = OpenApiRouter::with_openapi(ApiDoc::openapi())
        .routes(routes!(auth::login))
        .routes(routes!(auth::refresh))
        .routes(routes!(auth::logout))
        .merge(protected)
        .split_for_parts();
    // Sau khi đã có mọi đường dẫn (modifiers của derive chạy trước khi `routes!` thêm vào).
    utoipa::Modify::modify(&Common, &mut spec);
    (router, spec)
}

/// Tài liệu OpenAPI của API quản trị (cũng phát ở `OPENAPI_PATH`).
pub fn openapi() -> utoipa::openapi::OpenApi {
    let shared = Shared::new(Arc::new(game_storage::MemoryStore::default()));
    api_parts(&Admin::new(shared, "bộ nhớ")).1
}

/// Router đầy đủ: `API_PREFIX/*` là API, `/swagger` là Swagger UI, còn lại là trang quản trị (khi có `ui`).
pub fn router(admin: Admin, ui: Option<&Path>) -> Router {
    let (api, spec) = api_parts(&admin);
    let swagger = admin.swagger;
    let api = api
        .fallback(error::not_found)
        .layer(middleware::from_fn_with_state(admin.clone(), auth::rate))
        .layer(DefaultBodyLimit::max(BODY_MAX))
        .layer(middleware::from_fn(api_handled))
        .with_state(admin);
    let mut app = Router::new().nest(API_PREFIX, api);
    if swagger {
        app = app.merge(SwaggerUi::new(SWAGGER_PATH).url(OPENAPI_PATH, spec));
    }
    app = match ui {
        Some(dir) => app
            .fallback_service(ServeDir::new(dir).fallback(ServeFile::new(dir.join("index.html")))),
        None => app.fallback(error::no_ui),
    };
    app.layer(middleware::from_fn(api_only))
        .layer(middleware::from_fn(api::envelope))
        .layer(middleware::from_fn(cache))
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

/// Đánh dấu response do router API trả (cả 404, 405, 429 của nó).
#[derive(Clone, Copy)]
struct ApiHandled;

async fn api_handled(req: Request<axum::body::Body>, next: Next) -> Response {
    let mut res = next.run(req).await;
    res.extensions_mut().insert(ApiHandled);
    res
}

/// Đường dẫn dưới `API_PREFIX` mà router API không nhận (ví dụ `/api/v1/admin/` có dấu `/` cuối, axum không đưa vào
/// `nest`) thì 404 JSON, không bao giờ rơi xuống trang quản trị.
async fn api_only(req: Request<axum::body::Body>, next: Next) -> Response {
    let api = api::is_api_path(req.uri().path());
    let res = next.run(req).await;
    if api && res.extensions().get::<ApiHandled>().is_none() {
        return error::not_found().await.into_response();
    }
    res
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
    // Lớp `auth::rate` cần IP của kết nối để giới hạn theo từng IP.
    axum::serve(
        listener,
        app.into_make_service_with_connect_info::<SocketAddr>(),
    )
    .await
}

#[cfg(test)]
mod tests;
