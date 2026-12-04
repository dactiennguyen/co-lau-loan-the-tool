//! Lỗi của API: handler trả `{"error": "câu tiếng Việt"}` kèm mã HTTP, rồi `envelope` bọc lại như mọi response
//! (`docs/rules/admin.md#dạng-response`); extractor đổi lỗi đọc request sang dạng đó.

use axum::extract::{FromRequest, FromRequestParts, Request};
use axum::http::request::Parts;
use axum::http::StatusCode;
use axum::response::{IntoResponse, Response};
use axum::Json;
use serde::de::DeserializeOwned;

/// Thân request quá `BODY_MAX` (413).
pub const TOO_LARGE: &str = "Thân request quá lớn (tối đa 64 KB)";

#[derive(Debug, Clone, PartialEq)]
pub struct ApiError {
    pub status: StatusCode,
    pub message: String,
    /// Thêm cho máy đọc (như `details` của ola), ví dụ `{"problems": [...]}` khi bản sửa cấu hình không qua kiểm tra.
    pub details: Option<serde_json::Value>,
}

impl ApiError {
    pub fn new(status: StatusCode, message: impl Into<String>) -> Self {
        Self {
            status,
            message: message.into(),
            details: None,
        }
    }
    pub fn with_details(mut self, details: serde_json::Value) -> Self {
        self.details = Some(details);
        self
    }
    pub fn bad(m: impl Into<String>) -> Self {
        Self::new(StatusCode::BAD_REQUEST, m)
    }
    pub fn unauthorized() -> Self {
        Self::new(StatusCode::UNAUTHORIZED, "Chưa đăng nhập")
    }
    pub fn forbidden(m: impl Into<String>) -> Self {
        Self::new(StatusCode::FORBIDDEN, m)
    }
    pub fn not_found(m: impl Into<String>) -> Self {
        Self::new(StatusCode::NOT_FOUND, m)
    }
    pub fn conflict(m: impl Into<String>) -> Self {
        Self::new(StatusCode::CONFLICT, m)
    }
    /// Dữ liệu gửi lên sai luật: 400 như ola.
    pub fn invalid(m: impl Into<String>) -> Self {
        Self::new(StatusCode::BAD_REQUEST, m)
    }
    pub fn too_many(m: impl Into<String>) -> Self {
        Self::new(StatusCode::TOO_MANY_REQUESTS, m)
    }
    pub fn server(detail: impl std::fmt::Debug) -> Self {
        eprintln!("[admin] lỗi: {detail:?}");
        Self::new(
            StatusCode::INTERNAL_SERVER_ERROR,
            game_i18n::vi(&game_core::action::CommonError::ServerError),
        )
    }
}

impl From<game_storage::StoreError> for ApiError {
    fn from(e: game_storage::StoreError) -> Self {
        Self::server(e)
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

pub type ApiResult<T> = Result<Json<T>, ApiError>;

pub async fn not_found() -> ApiError {
    ApiError::not_found("Không có đường dẫn API này")
}

pub async fn no_ui() -> ApiError {
    ApiError::not_found("Server chưa bật trang quản trị (GAME_ADMIN_UI)")
}

/// `Json` có lỗi dạng `{"error"}`.
pub struct Body<T>(pub T);

impl<S: Send + Sync, T: DeserializeOwned> FromRequest<S> for Body<T> {
    type Rejection = ApiError;

    async fn from_request(req: Request, state: &S) -> Result<Self, ApiError> {
        match Json::<T>::from_request(req, state).await {
            Ok(Json(v)) => Ok(Body(v)),
            Err(e) if e.status() == StatusCode::PAYLOAD_TOO_LARGE => {
                Err(ApiError::new(StatusCode::PAYLOAD_TOO_LARGE, TOO_LARGE))
            }
            Err(e) => Err(ApiError::bad(format!(
                "Thân request sai: {}",
                e.body_text()
            ))),
        }
    }
}

/// `Path` có lỗi dạng `{"error"}`.
pub struct PathArg<T>(pub T);

impl<S: Send + Sync, T: DeserializeOwned + Send> FromRequestParts<S> for PathArg<T> {
    type Rejection = ApiError;

    async fn from_request_parts(parts: &mut Parts, state: &S) -> Result<Self, ApiError> {
        match axum::extract::Path::<T>::from_request_parts(parts, state).await {
            Ok(axum::extract::Path(v)) => Ok(PathArg(v)),
            Err(e) => Err(ApiError::bad(format!("Đường dẫn sai: {}", e.body_text()))),
        }
    }
}

/// `Query` có lỗi dạng `{"error"}`.
pub struct QueryArg<T>(pub T);

impl<S: Send + Sync, T: DeserializeOwned> FromRequestParts<S> for QueryArg<T> {
    type Rejection = ApiError;

    async fn from_request_parts(parts: &mut Parts, state: &S) -> Result<Self, ApiError> {
        match axum::extract::Query::<T>::from_request_parts(parts, state).await {
            Ok(axum::extract::Query(v)) => Ok(QueryArg(v)),
            Err(e) => Err(ApiError::bad(format!("Tham số sai: {}", e.body_text()))),
        }
    }
}
