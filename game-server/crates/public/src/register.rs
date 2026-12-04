//! `POST /api/v1/account/register`: đăng ký tài khoản game từ trang web, cùng code với gói Register của cổng game
//! (`game_server::accounts::register_from`): cùng luật, câu báo, chuẩn hoá, băm mật khẩu, giới hạn theo IP, số liệu
//! ngày đăng ký (`docs/rules/public-api.md`).

use axum::extract::State;
use axum::http::StatusCode;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;

use game_core::rules::{Field, RegisterForm};
use game_server::accounts::{self, RegisterError};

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
    let form = RegisterForm {
        username: req.username,
        password: req.password,
        confirm: req.confirm,
        full_name: req.full_name,
        birth_date: req.birthday,
        email: req.email,
    };
    match accounts::register_from(&p.shared, ip, form).await {
        Ok(a) => {
            eprintln!("[web {ip}] đăng ký {}", a.username);
            Ok(Json(Registered {
                username: a.username,
            }))
        }
        Err(e) => {
            let message = e.message();
            Err(match e {
                RegisterError::Form(f, _) => {
                    ApiError::new(StatusCode::BAD_REQUEST, message).with_details(field(f))
                }
                RegisterError::Taken => ApiError::new(StatusCode::CONFLICT, message)
                    .with_details(field(Field::Username)),
                RegisterError::Limited => ApiError::new(StatusCode::TOO_MANY_REQUESTS, message),
                RegisterError::Server => ApiError::new(StatusCode::INTERNAL_SERVER_ERROR, message),
            })
        }
    }
}
