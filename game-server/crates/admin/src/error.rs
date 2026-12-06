//! Lỗi của API: handler trả `{"error": "câu", "code": "mã"}` kèm mã HTTP, rồi `envelope` bọc lại như mọi response
//! (`docs/rules/admin.md#dạng-response`); extractor đổi lỗi đọc request sang dạng đó.
//!
//! `code` (`ErrorCode`) là mã cố định cho máy đọc, quyết định mã HTTP; `error` là câu dịch từ i18n (`AdminError`, hay lời
//! của core như `CommonError::ServerError`), hiện thẳng cho người dùng. Bảng mã: `docs/rules/admin.md#lỗi`.

use axum::extract::{FromRequest, FromRequestParts, Request};
use axum::http::request::Parts;
use axum::http::StatusCode;
use axum::response::{IntoResponse, Response};
use axum::Json;
use serde::de::DeserializeOwned;

use game_core::action::{CommonError, Msg};
use game_core::admin::AdminError;

/// Thân request quá `BODY_MAX` (413).
pub fn too_large() -> AdminError {
    AdminError::BodyTooLarge {
        kb: (super::BODY_MAX / 1024) as u64,
    }
}

/// Mã lỗi cho máy đọc (`code` trong JSON). Không đổi tên mã đã có: trang quản trị và công cụ khác dựa vào nó.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ErrorCode {
    /// Thân request, tham số hay đường dẫn sai kiểu (JSON sai, trường lạ).
    BadRequest,
    /// Đúng kiểu nhưng sai luật (cấp ngoài bảng, món không có, tiêu đề rỗng…).
    Invalid,
    /// Bản sửa cấu hình, sự kiện, bản nháp, lô mã không qua kiểm dữ liệu; có `details.problems` khi có nhiều lỗi.
    ConfigInvalid,
    /// Đổi mật khẩu của mình: mật khẩu đang dùng gõ sai.
    WrongPassword,
    /// Không gửi access token, hay sai dạng.
    Unauthorized,
    /// Đăng nhập sai tên hay mật khẩu.
    WrongLogin,
    /// Đăng nhập vào tài khoản quản trị đã khoá.
    AccountLocked,
    /// Access token sai, hết hạn, hay đã thu hồi: gọi `/auth/refresh`.
    TokenExpired,
    /// Refresh token không dùng được: đăng nhập lại.
    LoginAgain,
    /// Còn gửi `Authorization: Basic`.
    BasicAuthRemoved,
    /// Tài khoản không có quyền cần cho đường dẫn hay lệnh này (`details.need`: mã các quyền còn thiếu).
    Forbidden,
    /// Không có nhân vật, tài khoản, lô, sự kiện, phiên bản… theo mã trong đường dẫn.
    NotFound,
    /// Không có đường dẫn API này (hay server chưa bật trang quản trị).
    RouteNotFound,
    MethodNotAllowed,
    /// Trạng thái không cho làm (boss đang mở, tài khoản quản trị cuối cùng…).
    Conflict,
    /// Sửa thẳng nhân vật đang online mà không gửi `kick`.
    PlayerOnline,
    /// Đẩy ra người không online.
    PlayerOffline,
    /// Đã đẩy ra nhưng kết nối chưa rời game kịp: thử lại.
    KickPending,
    /// Nhân vật đang thoát ở nơi khác (`presence::BUSY`): thử lại.
    PlayerBusy,
    /// `version` cũ: có người vừa sửa; tải lại rồi sửa.
    StaleVersion,
    PayloadTooLarge,
    UnsupportedMediaType,
    /// Quá tần suất request của cả cổng.
    TooManyRequests,
    /// Sai mật khẩu quá nhiều lần với cùng tên.
    LoginThrottled,
    /// Đang chạy một mô phỏng khác.
    SimBusy,
    /// Lỗi database hay lỗi trong server; chi tiết chỉ ghi log.
    ServerError,
}

impl ErrorCode {
    /// Mọi mã (test so với bảng trong docs/rules/admin.md).
    pub const ALL: [ErrorCode; 26] = [
        Self::BadRequest,
        Self::Invalid,
        Self::ConfigInvalid,
        Self::WrongPassword,
        Self::Unauthorized,
        Self::WrongLogin,
        Self::AccountLocked,
        Self::TokenExpired,
        Self::LoginAgain,
        Self::BasicAuthRemoved,
        Self::Forbidden,
        Self::NotFound,
        Self::RouteNotFound,
        Self::MethodNotAllowed,
        Self::Conflict,
        Self::PlayerOnline,
        Self::PlayerOffline,
        Self::KickPending,
        Self::PlayerBusy,
        Self::StaleVersion,
        Self::PayloadTooLarge,
        Self::UnsupportedMediaType,
        Self::TooManyRequests,
        Self::LoginThrottled,
        Self::SimBusy,
        Self::ServerError,
    ];

    pub fn as_str(self) -> &'static str {
        match self {
            Self::BadRequest => "bad_request",
            Self::Invalid => "invalid",
            Self::ConfigInvalid => "config_invalid",
            Self::WrongPassword => "wrong_password",
            Self::Unauthorized => "unauthorized",
            Self::WrongLogin => "wrong_login",
            Self::AccountLocked => "account_locked",
            Self::TokenExpired => "token_expired",
            Self::LoginAgain => "login_again",
            Self::BasicAuthRemoved => "basic_auth_removed",
            Self::Forbidden => "forbidden",
            Self::NotFound => "not_found",
            Self::RouteNotFound => "route_not_found",
            Self::MethodNotAllowed => "method_not_allowed",
            Self::Conflict => "conflict",
            Self::PlayerOnline => "player_online",
            Self::PlayerOffline => "player_offline",
            Self::KickPending => "kick_pending",
            Self::PlayerBusy => "player_busy",
            Self::StaleVersion => "stale_version",
            Self::PayloadTooLarge => "payload_too_large",
            Self::UnsupportedMediaType => "unsupported_media_type",
            Self::TooManyRequests => "too_many_requests",
            Self::LoginThrottled => "login_throttled",
            Self::SimBusy => "sim_busy",
            Self::ServerError => "server_error",
        }
    }

    pub fn status(self) -> StatusCode {
        match self {
            Self::BadRequest | Self::Invalid | Self::ConfigInvalid | Self::WrongPassword => {
                StatusCode::BAD_REQUEST
            }
            Self::Unauthorized
            | Self::WrongLogin
            | Self::AccountLocked
            | Self::TokenExpired
            | Self::LoginAgain
            | Self::BasicAuthRemoved => StatusCode::UNAUTHORIZED,
            Self::Forbidden => StatusCode::FORBIDDEN,
            Self::NotFound | Self::RouteNotFound => StatusCode::NOT_FOUND,
            Self::MethodNotAllowed => StatusCode::METHOD_NOT_ALLOWED,
            Self::Conflict
            | Self::PlayerOnline
            | Self::PlayerOffline
            | Self::KickPending
            | Self::PlayerBusy
            | Self::StaleVersion => StatusCode::CONFLICT,
            Self::PayloadTooLarge => StatusCode::PAYLOAD_TOO_LARGE,
            Self::UnsupportedMediaType => StatusCode::UNSUPPORTED_MEDIA_TYPE,
            Self::TooManyRequests | Self::LoginThrottled | Self::SimBusy => {
                StatusCode::TOO_MANY_REQUESTS
            }
            Self::ServerError => StatusCode::INTERNAL_SERVER_ERROR,
        }
    }

    /// Mã của lỗi không do handler (không có `code` trong thân): theo mã HTTP.
    pub fn of_status(status: StatusCode) -> Self {
        match status {
            StatusCode::UNAUTHORIZED => Self::Unauthorized,
            StatusCode::FORBIDDEN => Self::Forbidden,
            StatusCode::NOT_FOUND => Self::RouteNotFound,
            StatusCode::METHOD_NOT_ALLOWED => Self::MethodNotAllowed,
            StatusCode::CONFLICT => Self::Conflict,
            StatusCode::PAYLOAD_TOO_LARGE => Self::PayloadTooLarge,
            StatusCode::UNSUPPORTED_MEDIA_TYPE => Self::UnsupportedMediaType,
            StatusCode::TOO_MANY_REQUESTS => Self::TooManyRequests,
            s if s.is_server_error() => Self::ServerError,
            _ => Self::BadRequest,
        }
    }
}

#[derive(Debug, Clone, PartialEq)]
pub struct ApiError {
    pub code: ErrorCode,
    pub message: String,
    /// Thêm cho máy đọc (như `details` của ola), ví dụ `{"problems": [...]}` khi bản sửa cấu hình không qua kiểm tra.
    pub details: Option<serde_json::Value>,
}

impl ApiError {
    /// Lỗi có câu dịch từ lời `msg` (ngôn ngữ mặc định; sau này theo `Accept-Language`).
    pub fn new<M: Msg + ?Sized>(code: ErrorCode, msg: &M) -> Self {
        Self::text(code, game_i18n::vi(msg))
    }
    /// Lỗi có câu làm sẵn ở chỗ khác: lỗi kiểm dữ liệu `{at}: …` của core, câu của server (`presence::BUSY`).
    pub fn text(code: ErrorCode, message: impl Into<String>) -> Self {
        Self {
            code,
            message: message.into(),
            details: None,
        }
    }
    pub fn status(&self) -> StatusCode {
        self.code.status()
    }
    pub fn with_details(mut self, details: serde_json::Value) -> Self {
        self.details = Some(details);
        self
    }
    /// Thân request, tham số, đường dẫn sai kiểu.
    pub fn bad(m: AdminError) -> Self {
        Self::new(ErrorCode::BadRequest, &m)
    }
    pub fn unauthorized() -> Self {
        Self::new(ErrorCode::Unauthorized, &AdminError::NotLoggedIn)
    }
    pub fn not_found(m: AdminError) -> Self {
        Self::new(ErrorCode::NotFound, &m)
    }
    pub fn conflict(m: AdminError) -> Self {
        Self::new(ErrorCode::Conflict, &m)
    }
    /// Dữ liệu gửi lên sai luật: 400 như ola.
    pub fn invalid(m: AdminError) -> Self {
        Self::new(ErrorCode::Invalid, &m)
    }
    pub fn server(detail: impl std::fmt::Debug) -> Self {
        tracing::error!("[admin] lỗi: {detail:?}");
        Self::new(ErrorCode::ServerError, &CommonError::ServerError)
    }
}

impl From<game_storage::StoreError> for ApiError {
    fn from(e: game_storage::StoreError) -> Self {
        Self::server(e)
    }
}

impl IntoResponse for ApiError {
    fn into_response(self) -> Response {
        let mut body = serde_json::json!({ "error": self.message, "code": self.code.as_str() });
        if let Some(d) = self.details {
            body["details"] = d;
        }
        (self.code.status(), Json(body)).into_response()
    }
}

pub type ApiResult<T> = Result<Json<T>, ApiError>;

pub async fn not_found() -> ApiError {
    ApiError::new(ErrorCode::RouteNotFound, &AdminError::NoRoute)
}

pub async fn no_ui() -> ApiError {
    ApiError::new(ErrorCode::RouteNotFound, &AdminError::NoUi)
}

/// `Json` có lỗi dạng `{"error"}`.
pub struct Body<T>(pub T);

impl<S: Send + Sync, T: DeserializeOwned> FromRequest<S> for Body<T> {
    type Rejection = ApiError;

    async fn from_request(req: Request, state: &S) -> Result<Self, ApiError> {
        match Json::<T>::from_request(req, state).await {
            Ok(Json(v)) => Ok(Body(v)),
            Err(e) if e.status() == StatusCode::PAYLOAD_TOO_LARGE => {
                Err(ApiError::new(ErrorCode::PayloadTooLarge, &too_large()))
            }
            Err(e) => Err(ApiError::bad(AdminError::BadBody {
                reason: e.body_text(),
            })),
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
            Err(e) => Err(ApiError::bad(AdminError::BadPath {
                reason: e.body_text(),
            })),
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
            Err(e) => Err(ApiError::bad(AdminError::BadQuery {
                reason: e.body_text(),
            })),
        }
    }
}
