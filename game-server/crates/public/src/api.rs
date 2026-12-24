//! Dạng response giống API quản trị (`docs/rules/admin.md#dạng-response`) nhưng viết riêng cho cổng này: mọi response
//! bọc `{success, status, traceId, timestamp, path, data}` hay `{success: false, …, error, details?}`, lỗi là câu tiếng
//! Việt hiện thẳng cho người chơi.

use axum::body::Body as AxumBody;
use axum::extract::{FromRequest, Request};
use axum::http::{header, HeaderValue, StatusCode};
use axum::middleware::Next;
use axum::response::{IntoResponse, Response};
use axum::Json;
use serde::de::DeserializeOwned;
use serde::Serialize;
use serde_json::Value;

use game_core::action::{CommonError, Msg};
use game_core::rules::WebError;

/// Response lớn nhất được bọc (response của cổng này chỉ vài trăm byte).
const RESPONSE_MAX: usize = 64 * 1024;

#[derive(Debug, Clone, PartialEq)]
pub struct ApiError {
    pub status: StatusCode,
    pub message: String,
    /// Cho máy đọc, ví dụ `{"field": "email"}`: ô bị lỗi của form đăng ký.
    pub details: Option<Value>,
}

impl ApiError {
    pub fn new(status: StatusCode, message: impl Into<String>) -> Self {
        Self {
            status,
            message: message.into(),
            details: None,
        }
    }

    /// Lỗi với câu của enum lời (tiếng Việt, `game_i18n::DEFAULT_LOCALE`).
    pub fn of<M: Msg + ?Sized>(status: StatusCode, msg: &M) -> Self {
        Self::new(status, game_i18n::vi(msg))
    }

    /// Lỗi database: ghi log chi tiết, trả câu chung.
    pub fn server(detail: impl std::fmt::Debug) -> Self {
        tracing::error!("[web] lỗi: {detail:?}");
        Self::of(StatusCode::INTERNAL_SERVER_ERROR, &CommonError::ServerError)
    }

    pub fn with_details(mut self, details: Value) -> Self {
        self.details = Some(details);
        self
    }
}

impl IntoResponse for ApiError {
    fn into_response(self) -> Response {
        let body = match self.details {
            Some(d) => serde_json::json!({ "error": self.message, "details": d }),
            None => serde_json::json!({ "error": self.message }),
        };
        (self.status, Json(body)).into_response()
    }
}

pub async fn not_found() -> ApiError {
    ApiError::of(StatusCode::NOT_FOUND, &WebError::NotFound)
}

/// `Json` có lỗi dạng `{"error"}`: thân quá lớn 413, còn lại (JSON hỏng, trường lạ, sai kiểu, thiếu Content-Type) 400.
pub struct Body<T>(pub T);

impl<S: Send + Sync, T: DeserializeOwned> FromRequest<S> for Body<T> {
    type Rejection = ApiError;

    async fn from_request(req: Request, state: &S) -> Result<Self, ApiError> {
        match Json::<T>::from_request(req, state).await {
            Ok(Json(v)) => Ok(Body(v)),
            Err(e) if e.status() == StatusCode::PAYLOAD_TOO_LARGE => Err(ApiError::of(
                StatusCode::PAYLOAD_TOO_LARGE,
                &WebError::TooLarge,
            )),
            Err(e) if e.status() == StatusCode::UNSUPPORTED_MEDIA_TYPE => {
                Err(ApiError::of(StatusCode::BAD_REQUEST, &WebError::NotJson))
            }
            Err(e) => Err(ApiError::of(
                StatusCode::BAD_REQUEST,
                &WebError::BadBody {
                    detail: e.body_text(),
                },
            )),
        }
    }
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
struct Envelope<'a> {
    success: bool,
    status: u16,
    trace_id: &'a str,
    timestamp: String,
    path: &'a str,
    #[serde(skip_serializing_if = "Option::is_none")]
    error: Option<String>,
    #[serde(skip_serializing_if = "Option::is_none")]
    details: Option<Value>,
}

/// UUID v4 ngẫu nhiên.
fn trace_id() -> String {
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

/// Giờ hiện tại dạng `2026-12-04T10:00:00Z` (UTC).
fn now_iso() -> String {
    let secs = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .map_or(0, |d| d.as_secs() as i64);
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

/// Câu báo khi lỗi không do handler (không có `{"error"}`): sai method…
fn default_error(status: StatusCode) -> String {
    match status {
        StatusCode::METHOD_NOT_ALLOWED => game_i18n::vi(&WebError::WrongMethod),
        StatusCode::PAYLOAD_TOO_LARGE => game_i18n::vi(&WebError::TooLarge),
        StatusCode::NOT_FOUND => game_i18n::vi(&WebError::NotFound),
        _ => match status.canonical_reason() {
            Some(reason) => reason.to_string(),
            None => game_i18n::vi(&WebError::Other),
        },
    }
}

/// Bọc mọi response; thêm `X-Trace-Id`, `nosniff`. Không cache, trừ response thành công mà handler tự đặt `Cache-Control`
/// (`GET /site`).
pub async fn envelope(req: Request, next: Next) -> Response {
    let path = req.uri().path().to_string();
    let trace = trace_id();
    let (mut parts, body) = next.run(req).await.into_parts();
    let bytes = axum::body::to_bytes(body, RESPONSE_MAX)
        .await
        .unwrap_or_default();
    let value: Option<Value> = serde_json::from_slice(&bytes).ok();
    let status = parts.status;
    let ok = status.is_success();
    let field = |k: &str| value.as_ref().and_then(|v| v.get(k)).cloned();
    let env = Envelope {
        success: ok,
        status: status.as_u16(),
        trace_id: &trace,
        timestamp: now_iso(),
        path: &path,
        error: (!ok).then(|| {
            field("error")
                .and_then(|v| v.as_str().map(str::to_string))
                .unwrap_or_else(|| default_error(status))
        }),
        details: if ok { None } else { field("details") },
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
    let h = &mut parts.headers;
    h.remove(header::CONTENT_LENGTH);
    h.insert(
        header::CONTENT_TYPE,
        HeaderValue::from_static("application/json"),
    );
    if !(ok && h.contains_key(header::CACHE_CONTROL)) {
        h.insert(header::CACHE_CONTROL, HeaderValue::from_static("no-store"));
    }
    h.insert(
        header::X_CONTENT_TYPE_OPTIONS,
        HeaderValue::from_static("nosniff"),
    );
    if let Ok(v) = HeaderValue::from_str(&trace) {
        h.insert("x-trace-id", v);
    }
    Response::from_parts(parts, AxumBody::from(out))
}
