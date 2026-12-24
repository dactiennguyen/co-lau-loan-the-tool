//! `POST /api/v1/account/register`: đăng ký tài khoản game từ trang web, cùng code với gói Register của cổng game
//! (`game_server::accounts::register_from`): cùng luật, câu báo, chuẩn hoá, băm mật khẩu, giới hạn theo IP, số liệu
//! ngày đăng ký (`docs/rules/public-api.md`).

use axum::extract::{Query, State};
use axum::http::StatusCode;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;

use game_core::register_guard::{Channel, GuardError};
use game_core::rules::{Field, RegisterForm};
use game_server::accounts::{self, RegisterError};
use game_server::register_guard::{Attempt, CaptchaAnswer};

use super::api::{ApiError, Body};
use super::ip::ClientIp;
use super::Public;

/// Thân request. Thiếu trường nào thì coi như ô đó để trống (nhận câu báo của ô đó). Không derive `Debug`: có mật
/// khẩu.
#[derive(Deserialize, Default)]
#[serde(deny_unknown_fields, rename_all = "camelCase", default)]
pub(crate) struct RegisterReq {
    username: String,
    password: String,
    confirm: String,
    full_name: String,
    /// `yyyy-MM-dd`.
    birthday: String,
    email: String,
    /// Mã ảnh lấy từ `GET /api/v1/account/captcha` (docs/rules/register-guard.md); 0 hay thiếu: không có.
    captcha_id: u32,
    /// Chữ trong ảnh người chơi gõ.
    captcha: String,
}

#[derive(Serialize)]
pub(crate) struct Registered {
    /// Tên đăng nhập đã chuẩn hoá (chữ thường, bỏ khoảng trắng hai đầu).
    username: String,
}

fn field(f: Field) -> serde_json::Value {
    json!({ "field": f.key() })
}

pub(crate) async fn register(
    State(p): State<Public>,
    Extension(ClientIp(ip, _)): Extension<ClientIp>,
    Body(req): Body<RegisterReq>,
) -> Result<Json<Registered>, ApiError> {
    super::site::register_open(&p)?;
    let form = RegisterForm {
        username: req.username,
        password: req.password,
        confirm: req.confirm,
        full_name: req.full_name,
        birth_date: req.birthday,
        email: req.email,
    };
    let attempt = Attempt {
        channel: Channel::Web,
        captcha: (req.captcha_id != 0).then_some(CaptchaAnswer {
            id: req.captcha_id,
            text: req.captcha,
        }),
        knows_captcha: true,
        free_image: false,
    };
    match accounts::register_from(&p.shared, ip, form, &attempt).await {
        Ok(a) => {
            tracing::info!("[web {ip}] đăng ký {}", a.username);
            Ok(Json(Registered {
                username: a.username,
            }))
        }
        Err(e) => Err(match e {
            RegisterError::Form(f, _) => {
                ApiError::of(StatusCode::BAD_REQUEST, &e).with_details(field(f))
            }
            RegisterError::Taken => {
                ApiError::of(StatusCode::CONFLICT, &e).with_details(field(Field::Username))
            }
            RegisterError::Limited
            | RegisterError::Guard(
                GuardError::IpLimited | GuardError::TotalLimited | GuardError::CaptchaTooMany,
            ) => ApiError::of(StatusCode::TOO_MANY_REQUESTS, &e),
            RegisterError::Guard(_) => ApiError::of(StatusCode::BAD_REQUEST, &e)
                .with_details(json!({ "field": "captcha" })),
            RegisterError::Server => ApiError::of(StatusCode::INTERNAL_SERVER_ERROR, &e),
        }),
    }
}

/// Trả lời `GET /api/v1/account/captcha`.
#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct CaptchaOut {
    /// Lần đăng ký sắp tới phải nhập mã.
    required: bool,
    id: Option<u32>,
    /// Số ký tự của mã (0 khi không cần).
    length: u8,
    /// `data:image/png;base64,...`.
    image: Option<String>,
    /// Ảnh cho việc gì: `register` hay `login`. Trang web chỉ hiện ô mã đăng nhập khi thấy `login` (server cũ không có ô
    /// này và bỏ qua `?for=login`).
    r#for: &'static str,
}

/// Tham số của `GET /api/v1/account/captcha`.
#[derive(Deserialize, Default)]
#[serde(default)]
pub(crate) struct CaptchaQuery {
    /// `login`: ảnh cho lần đăng nhập sắp tới. Khác hay thiếu: cho đăng ký.
    r#for: String,
    /// Với `for=login`: tên đăng nhập đang gõ (lần sai đếm theo từng tài khoản trên từng IP). Thiếu: chỉ xét cả IP.
    username: String,
}

/// `GET /api/v1/account/captcha`: ảnh mã cho lần đăng ký sắp tới từ IP này (docs/rules/register-guard.md); `?for=login`:
/// cho lần đăng nhập sắp tới. Mỗi lần gọi là một mã mới; mã dùng một lần.
pub(crate) async fn captcha(
    State(p): State<Public>,
    Extension(ClientIp(ip, _)): Extension<ClientIp>,
    Query(q): Query<CaptchaQuery>,
) -> Result<Json<CaptchaOut>, ApiError> {
    use base64::Engine as _;
    let login = q.r#for == "login";
    let r#for = if login { "login" } else { "register" };
    let issued = if login {
        let user = Some(q.username.as_str()).filter(|u| !u.trim().is_empty());
        game_server::register_guard::login_image_for(&p.shared, Channel::Web, ip, user)
    } else {
        game_server::register_guard::image_for(&p.shared, Channel::Web, ip).await
    };
    match issued {
        Ok(Some(i)) => Ok(Json(CaptchaOut {
            r#for,
            required: true,
            id: Some(i.id),
            length: i.length,
            image: Some(format!(
                "data:image/png;base64,{}",
                base64::engine::general_purpose::STANDARD.encode(&i.png)
            )),
        })),
        Ok(None) => Ok(Json(CaptchaOut {
            r#for,
            required: false,
            id: None,
            length: 0,
            image: None,
        })),
        Err(e) => Err(ApiError::of(StatusCode::TOO_MANY_REQUESTS, &e)),
    }
}
