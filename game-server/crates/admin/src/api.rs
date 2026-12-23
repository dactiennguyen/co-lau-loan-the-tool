//! Dạng response giống API của ola (`docs/rules/admin.md#dạng-response`): mọi response dưới `API_PREFIX` được bọc
//! `{success, status, traceId, timestamp, path, data}` hay `{success: false, …, error}`; danh sách có trang là
//! `{items, total, limit, offset}`. Thêm các kiểu chỉ dùng cho tài liệu OpenAPI.

use axum::body::Body;
use axum::extract::Request;
use axum::http::{header, HeaderValue, Method, StatusCode};
use axum::middleware::Next;
use axum::response::Response;
use serde::{Deserialize, Serialize};
use serde_json::Value;
use utoipa::openapi::path::Operation;
use utoipa::openapi::security::{HttpAuthScheme, HttpBuilder, SecurityScheme};
use utoipa::openapi::{Ref, ResponseBuilder};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::AdminError;

use super::error::ErrorCode;
use super::perms;

/// Tiền tố mọi đường dẫn API, như `/api/v1/admin` của ola.
pub const API_PREFIX: &str = "/api/v1/admin";
/// Response API lớn nhất được bọc (chi tiết nhân vật, danh sách vật phẩm vài chục KB).
const RESPONSE_MAX: usize = 16 << 20;

/// `limit` mặc định của danh sách có trang (như ola).
pub const LIMIT_DEFAULT: usize = 20;

/// Tham số trang: `limit` (mặc định 20) và `offset` (mặc định 0).
#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub struct PageQ {
    /// Số dòng tối đa (mặc định 20, tối đa 100; lịch sử tối đa 200).
    pub limit: Option<usize>,
    /// Bỏ chừng này dòng đầu (mặc định 0).
    pub offset: Option<usize>,
}

impl PageQ {
    pub fn limit(&self, max: usize) -> usize {
        self.limit.unwrap_or(LIMIT_DEFAULT).clamp(1, max)
    }
    pub fn offset(&self) -> usize {
        self.offset.unwrap_or(0)
    }
}

/// Một trang của danh sách.
#[derive(Debug, Serialize, ToSchema)]
pub struct Page<T> {
    pub items: Vec<T>,
    pub total: u64,
    pub limit: usize,
    pub offset: usize,
}

/// Response thành công (tài liệu; `envelope` dựng response thật).
#[derive(ToSchema)]
#[allow(dead_code)]
#[schema(rename_all = "camelCase")]
pub struct ApiResponse<T> {
    #[schema(example = true)]
    success: bool,
    #[schema(example = 200)]
    status: u16,
    #[schema(example = "550e8400-e29b-41d4-a716-446655440000")]
    trace_id: String,
    #[schema(example = "2026-11-30T10:00:00Z")]
    timestamp: String,
    #[schema(example = "/api/v1/admin/players")]
    path: String,
    data: T,
}

/// Response lỗi.
#[derive(ToSchema)]
#[allow(dead_code)]
#[schema(rename_all = "camelCase")]
pub struct ApiErrorBody {
    #[schema(example = false)]
    success: bool,
    #[schema(example = 400)]
    status: u16,
    #[schema(example = "550e8400-e29b-41d4-a716-446655440000")]
    trace_id: String,
    #[schema(example = "2026-11-30T10:00:00Z")]
    timestamp: String,
    #[schema(example = "/api/v1/admin/players")]
    path: String,
    /// Mã lỗi cố định cho máy đọc (`docs/rules/admin.md#lỗi`): `invalid`, `not_found`, `player_online`, `stale_version`…
    #[schema(example = "invalid")]
    code: String,
    /// Câu báo tiếng Việt, hiện thẳng cho người dùng.
    #[schema(example = "Cần lý do khoá")]
    error: String,
    /// Chi tiết cho máy đọc, khi có: `{"problems": ["..."]}` (bản sửa cấu hình không qua kiểm tra).
    #[schema(value_type = Option<Object>)]
    details: Option<Value>,
}

/// Phần đầu của envelope; `data` (JSON gốc của handler) được nối thẳng vào sau để giữ thứ tự trường.
#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
struct Envelope<'a> {
    success: bool,
    status: u16,
    trace_id: &'a str,
    timestamp: String,
    path: &'a str,
    #[serde(skip_serializing_if = "Option::is_none")]
    code: Option<String>,
    #[serde(skip_serializing_if = "Option::is_none")]
    error: Option<String>,
    #[serde(skip_serializing_if = "Option::is_none")]
    details: Option<Value>,
}

/// UUID v4 ngẫu nhiên.
pub fn trace_id() -> String {
    let mut b = [0u8; 16];
    let _ = getrandom::fill(&mut b);
    b[6] = (b[6] & 0x0f) | 0x40;
    b[8] = (b[8] & 0x3f) | 0x80;
    let h: String = b.iter().map(|x| format!("{x:02x}")).collect();
    format!(
        "{}-{}-{}-{}-{}",
        &h[0..8],
        &h[8..12],
        &h[12..16],
        &h[16..20],
        &h[20..32]
    )
}

/// `2026-11-30T10:00:00Z` (UTC, RFC 3339).
pub fn iso_utc(ms: u64) -> String {
    let secs = (ms / 1000) as i64;
    let d = game_core::common::Date::from_days(secs.div_euclid(86_400));
    let t = secs.rem_euclid(86_400);
    format!(
        "{:04}-{:02}-{:02}T{:02}:{:02}:{:02}Z",
        d.year,
        d.month,
        d.day,
        t / 3600,
        t % 3600 / 60,
        t % 60
    )
}

fn now_ms() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .map_or(0, |d| d.as_millis() as u64)
}

/// Đường dẫn thuộc API: đúng `API_PREFIX` hay bắt đầu bằng `API_PREFIX/` (cả `/api/v1/admin/`).
pub fn is_api_path(path: &str) -> bool {
    path.strip_prefix(API_PREFIX)
        .is_some_and(|rest| rest.is_empty() || rest.starts_with('/'))
}

/// Câu báo khi lỗi không do handler (không có `{"error"}`): sai method, thân quá lớn…
fn default_error(status: StatusCode) -> String {
    let msg = match status {
        StatusCode::METHOD_NOT_ALLOWED => AdminError::MethodNotAllowed,
        StatusCode::PAYLOAD_TOO_LARGE => super::error::too_large(),
        StatusCode::NOT_FOUND => AdminError::NoRoute,
        StatusCode::UNSUPPORTED_MEDIA_TYPE => AdminError::NeedJson,
        _ => match status.canonical_reason() {
            Some(r) => return r.to_string(),
            None => AdminError::Other,
        },
    };
    game_i18n::vi(&msg)
}

/// Bọc mọi response dưới `API_PREFIX`; thêm header `X-Trace-Id`.
pub async fn envelope(req: Request, next: Next) -> Response {
    let path = req.uri().path().to_string();
    if !is_api_path(&path) {
        return next.run(req).await;
    }
    let trace = trace_id();
    let (mut parts, body) = next.run(req).await.into_parts();
    let bytes = axum::body::to_bytes(body, RESPONSE_MAX)
        .await
        .unwrap_or_default();
    let value: Option<Value> = serde_json::from_slice(&bytes).ok();
    let status = parts.status;
    let ok = status.is_success();
    let field = |name: &str| {
        value
            .as_ref()
            .and_then(|v| v.get(name))
            .and_then(Value::as_str)
            .map(str::to_string)
    };
    let error = (!ok).then(|| field("error").unwrap_or_else(|| default_error(status)));
    let code = (!ok).then(|| {
        field("code").unwrap_or_else(|| ErrorCode::of_status(status).as_str().to_string())
    });
    let env = Envelope {
        success: ok,
        status: status.as_u16(),
        trace_id: &trace,
        timestamp: iso_utc(now_ms()),
        path: &path,
        code,
        error,
        details: if ok {
            None
        } else {
            value.as_ref().and_then(|v| v.get("details")).cloned()
        },
    };
    let mut out = serde_json::to_vec(&env).unwrap_or_default();
    if ok {
        // `{…}` thành `{…,"data":<JSON gốc>}`; thân không phải JSON thì `null`.
        out.pop();
        out.extend_from_slice(b",\"data\":");
        if value.is_some() {
            out.extend_from_slice(&bytes);
        } else {
            out.extend_from_slice(b"null");
        }
        out.push(b'}');
    }
    parts.headers.remove(header::CONTENT_LENGTH);
    parts.headers.insert(
        header::CONTENT_TYPE,
        HeaderValue::from_static("application/json"),
    );
    if let Ok(v) = HeaderValue::from_str(&trace) {
        parts.headers.insert("x-trace-id", v);
    }
    Response::from_parts(parts, Body::from(out))
}

/// Thêm cách đăng nhập (Bearer access token) và các lỗi chung (400, 401, 429, 500) cho mọi đường dẫn.
pub struct Common;

impl utoipa::Modify for Common {
    fn modify(&self, api: &mut utoipa::openapi::OpenApi) {
        let c = api.components.get_or_insert_with(Default::default);
        c.add_security_scheme(
            "bearerAuth",
            SecurityScheme::Http(
                HttpBuilder::new()
                    .scheme(HttpAuthScheme::Bearer)
                    .bearer_format("JWT")
                    .description(Some(
                        "Access token (JWT, 15 phút) lấy từ POST /auth/login hay POST /auth/refresh. Bấm Authorize rồi \
                         dán accessToken.",
                    ))
                    .build(),
            ),
        );
        let err = |why: &str| {
            ResponseBuilder::new()
                .description(why)
                .content(
                    "application/json",
                    utoipa::openapi::ContentBuilder::new()
                        .schema(Some(Ref::from_schema_name("ApiErrorBody")))
                        .build(),
                )
                .build()
        };
        let add = |op: &mut Operation, method: Method, path: &str| {
            let public = op
                .security
                .as_ref()
                .is_some_and(|s| s.iter().all(|r| r == &Default::default()));
            for (code, why) in [
                ("400", "Dữ liệu gửi lên sai"),
                ("429", "Quá nhiều request"),
                ("500", "Lỗi server"),
            ] {
                op.responses
                    .responses
                    .entry(code.into())
                    .or_insert_with(|| err(why).into());
            }
            if !public {
                op.responses
                    .responses
                    .entry("401".into())
                    .or_insert_with(|| err("Chưa đăng nhập hay sai tên, mật khẩu").into());
            }
            // Quyền của đường dẫn (`perms::ROUTES`): mọi đường dẫn trừ loại chỉ cần đăng nhập có thể trả 403.
            if !public && perms::need_of(&method, path) != Some(perms::Need::Login) {
                op.responses.responses.entry("403".into()).or_insert_with(|| {
                    err("Tài khoản không có quyền (`code` forbidden, `details.need`: mã quyền còn thiếu)")
                        .into()
                });
            }
        };
        for (path, item) in api.paths.paths.iter_mut() {
            for (method, op) in [
                (Method::GET, &mut item.get),
                (Method::POST, &mut item.post),
                (Method::PUT, &mut item.put),
                (Method::PATCH, &mut item.patch),
                (Method::DELETE, &mut item.delete),
            ] {
                if let Some(op) = op {
                    add(op, method, path);
                }
            }
        }
    }
}
