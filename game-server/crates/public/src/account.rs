//! Đăng nhập, xem tài khoản, đăng xuất trên web (`docs/rules/public-api.md#đăng-nhập`): `POST /account/login`,
//! `GET /account/me`, `POST /account/logout`, đổi mật khẩu `POST /account/password`. Xác minh và đổi Gmail: `gmail.rs`. Đăng nhập dùng đúng code của gói Login (`accounts::login_checked`): cùng
//! chuẩn hoá tên, băm qua semaphore chung, cùng câu báo, từ chối tài khoản đang khoá bằng câu khoá của game.

use std::time::Instant;

use axum::extract::State;
use axum::http::{header, HeaderMap, HeaderValue, StatusCode};
use axum::response::{IntoResponse, Response};
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;

use game_core::action::Msg;
use game_core::common::Gender;
use game_core::model::Account;
use game_core::register_guard::{Channel, GuardError};
use game_core::rules::WebError;
use game_server::accounts::{self, LoginError};
use game_server::register_guard::{self, CaptchaAnswer, LoginAttempt};
use game_server::verify;

use super::api::{ApiError, Body};
use super::ip::ClientIp;
use super::session::{self, Keys};
use super::Public;

/// Không derive `Debug`: có mật khẩu.
#[derive(Deserialize, Default)]
#[serde(deny_unknown_fields, rename_all = "camelCase", default)]
pub(crate) struct LoginReq {
    username: String,
    password: String,
    /// Mã ảnh lấy từ `GET /api/v1/account/captcha?for=login` (docs/rules/register-guard.md); 0 hay thiếu: không có.
    captcha_id: u32,
    /// Chữ trong ảnh người chơi gõ.
    captcha: String,
}

/// Thân của `POST /account/password`. Không derive `Debug`: có mật khẩu.
#[derive(Deserialize, Default)]
#[serde(deny_unknown_fields, default)]
pub(crate) struct PasswordReq {
    /// Mật khẩu hiện tại.
    current: String,
    /// Mật khẩu mới.
    password: String,
    /// Nhập lại mật khẩu mới.
    confirm: String,
}

#[derive(Serialize)]
pub(crate) struct PasswordChanged {
    username: String,
    /// Nhân vật đang trong game đã bị đẩy ra để đăng nhập lại bằng mật khẩu mới.
    kicked: bool,
}

#[derive(Serialize)]
pub(crate) struct LoggedIn {
    username: String,
}

/// Nhân vật của tài khoản (mỗi tài khoản một nhân vật).
#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct CharacterOut {
    name: String,
    level: u16,
    /// Tên hệ trong world.toml ("Hỏa", "Lôi", "Thủy"); trống khi không có.
    element: String,
    /// "Nam", "Nữ" (`names.gender.*`).
    gender: String,
    xu: u64,
    kim: u64,
    /// Tên bản đồ đang đứng (trống khi không có trong dữ liệu).
    map: String,
    online: bool,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct Me {
    username: String,
    full_name: String,
    /// Gmail đầy đủ: chỉ chủ tài khoản đọc được.
    email: String,
    /// Đã xác minh Gmail (docs/rules/verify.md).
    email_verified: bool,
    /// Xác minh đang bật (công tắc + Gửi email): trang hiện nút Xác minh khi chưa xác minh.
    verify_on: bool,
    /// Đổi Gmail trên web được (Gửi email đang chạy).
    email_change_on: bool,
    /// Giờ còn phải chờ để đổi Gmail (vừa xác minh hay vừa đổi); 0: đổi được.
    email_change_wait: u64,
    /// `yyyy-MM-dd`.
    birthday: String,
    /// `null` khi chưa tạo nhân vật trong game.
    character: Option<CharacterOut>,
}

fn with_cookie(mut res: Response, value: String) -> Response {
    if let Ok(v) = HeaderValue::from_str(&value) {
        res.headers_mut().append(header::SET_COOKIE, v);
    }
    res
}

fn keys(p: &Public) -> Result<&Keys, ApiError> {
    p.keys
        .as_ref()
        .ok_or_else(|| ApiError::of(StatusCode::SERVICE_UNAVAILABLE, &WebError::SessionsOff))
}

pub(crate) async fn login(
    State(p): State<Public>,
    Extension(ClientIp(ip, counted)): Extension<ClientIp>,
    Body(req): Body<LoginReq>,
) -> Response {
    if let Err(e) = super::site::login_open(&p) {
        return e.into_response();
    }
    let keys = match keys(&p) {
        Ok(k) => k,
        Err(e) => return e.into_response(),
    };
    if counted {
        if let Some(wait) = p.fails.blocked(ip, Instant::now()) {
            let mut res = ApiError::of(StatusCode::TOO_MANY_REQUESTS, &WebError::TooManyFails)
                .into_response();
            res.headers_mut()
                .insert(header::RETRY_AFTER, HeaderValue::from(wait));
            return res;
        }
    }
    let now = (p.shared.clock)();
    // Chặn dò mật khẩu (docs/rules/register-guard.md#chặn-dò-mật-khẩu): chung bộ đếm với cổng game, kiểm trước mã xác
    // nhận và trước khi băm. Web không có vé.
    // `_hold`: chỗ của lần kiểm này trong giới hạn của tài khoản, giữ tới khi hàm trả lời (qua lúc băm và lúc ghi lần sai).
    let held = register_guard::login_gate(&p.shared, ip, &req.username, None).and_then(|gate| {
        register_guard::login_hold(&p.shared, ip, &req.username, gate).map(|h| (gate, h))
    });
    let (gate, _hold) = match held {
        Ok(held) => held,
        Err(e) => {
            p.shared.history.login(game_server::history::login_row(
                now,
                game_core::rules::normalize_username(&req.username),
                game_core::history::LoginChannel::Web,
                game_core::history::LoginResult::TooManyFails,
                ip,
                None,
                None,
            ));
            let mut res = ApiError::of(StatusCode::TOO_MANY_REQUESTS, &e).into_response();
            if let GuardError::LoginLocked { minutes } = e {
                res.headers_mut()
                    .insert(header::RETRY_AFTER, HeaderValue::from(minutes * 60));
            }
            return res;
        }
    };
    // Mã xác nhận khi đăng nhập (docs/rules/register-guard.md#mã-xác-nhận-khi-đăng-nhập): kiểm trước mật khẩu.
    let attempt = LoginAttempt {
        channel: Channel::Web,
        username: &req.username,
        captcha: (req.captcha_id != 0).then(|| CaptchaAnswer {
            id: req.captcha_id,
            text: req.captcha.clone(),
        }),
        ticket: None,
        knows_captcha: true,
        free_image: false,
    };
    if let Err(e) = register_guard::login_check(&p.shared, ip, &attempt) {
        p.shared.history.login(game_server::history::login_row(
            now,
            game_core::rules::normalize_username(&req.username),
            game_core::history::LoginChannel::Web,
            game_core::history::LoginResult::Captcha,
            ip,
            None,
            None,
        ));
        return match e {
            GuardError::CaptchaTooMany => ApiError::of(StatusCode::TOO_MANY_REQUESTS, &e),
            _ => ApiError::of(StatusCode::BAD_REQUEST, &e)
                .with_details(json!({ "field": "captcha" })),
        }
        .into_response();
    }
    let result = accounts::login_checked(
        p.shared.store.as_ref(),
        &p.shared.hashing,
        &req.username,
        &req.password,
        now,
    )
    .await;
    p.shared.history.login(game_server::history::login_row(
        now,
        game_core::rules::normalize_username(&req.username),
        game_core::history::LoginChannel::Web,
        result
            .as_ref()
            .map_or_else(|e| e.result(), |_| game_core::history::LoginResult::Ok),
        ip,
        None,
        None,
    ));
    match result {
        Ok(a) => {
            tracing::info!("[web {ip}] đăng nhập {}", a.username);
            let token = keys.issue(&a, now);
            let res = Json(LoggedIn {
                username: a.username,
            })
            .into_response();
            with_cookie(res, session::cookie(Some(&token), p.cookie_secure))
        }
        Err(e) => {
            let status = match e {
                LoginError::Empty => StatusCode::BAD_REQUEST,
                LoginError::Wrong | LoginError::NoAccount => {
                    let known = e == LoginError::Wrong;
                    register_guard::login_failed(&p.shared, ip, &req.username, known, gate);
                    if counted {
                        p.fails.failed(ip, Instant::now());
                    }
                    StatusCode::UNAUTHORIZED
                }
                LoginError::Locked(_) => StatusCode::FORBIDDEN,
                LoginError::Server => StatusCode::INTERNAL_SERVER_ERROR,
            };
            ApiError::of(status, &e).into_response()
        }
    }
}

/// Tài khoản của cookie phiên, đọc lại từ database. Lỗi kèm cookie xoá phiên khi token không còn dùng được.
pub(crate) async fn session_account(p: &Public, headers: &HeaderMap) -> Result<Account, Response> {
    let keys = keys(p).map_err(IntoResponse::into_response)?;
    let clear = |status, msg: &dyn Msg| {
        with_cookie(
            ApiError::of(status, msg).into_response(),
            session::cookie(None, p.cookie_secure),
        )
    };
    let Some(token) = session::from_headers(headers) else {
        return Err(ApiError::of(StatusCode::UNAUTHORIZED, &WebError::NotLoggedIn).into_response());
    };
    let now = (p.shared.clock)();
    let Some(claims) = keys.verify(&token, now) else {
        return Err(clear(StatusCode::UNAUTHORIZED, &WebError::SessionEnded));
    };
    let found = p
        .shared
        .store
        .find_account(&claims.sub)
        .await
        .map_err(|e| ApiError::server(e).into_response())?;
    let Some(account) = found.filter(|a| keys.matches(&claims, a)) else {
        // Tài khoản đã xoá hay mật khẩu đã đổi.
        return Err(clear(StatusCode::UNAUTHORIZED, &WebError::SessionEnded));
    };
    if account.locked_at(now) {
        return Err(clear(StatusCode::FORBIDDEN, &accounts::locked(&account)));
    }
    Ok(account)
}

pub(crate) async fn me(State(p): State<Public>, headers: HeaderMap) -> Response {
    let a = match session_account(&p, &headers).await {
        Ok(a) => a,
        Err(res) => return res,
    };
    let character = match p.shared.store.character(&a.username).await {
        Ok(c) => c,
        Err(e) => return ApiError::server(e).into_response(),
    };
    let cat = p.shared.cat();
    let character = character.map(|c| CharacterOut {
        online: p.shared.presence.is_online(c.id),
        map: cat.map(c.map).map(|m| m.name.clone()).unwrap_or_default(),
        element: cat.element_name(c.element).unwrap_or_default().to_string(),
        // Mã lạ tính là nam như trước.
        gender: game_i18n::vi(&Gender::from_id(c.appearance[0]).unwrap_or(Gender::Male)),
        name: c.name,
        level: c.level,
        xu: c.xu,
        kim: c.kim,
    });
    let now = (p.shared.clock)();
    Json(Me {
        email_verified: a.email_verified_at.is_some(),
        verify_on: verify::active(&p.shared),
        email_change_on: verify::change_on(&p.shared),
        email_change_wait: game_core::verify::change_wait_hours(a.email_verified_at, now),
        username: a.username,
        full_name: a.full_name,
        email: a.email,
        birthday: a.birth_date,
        character,
    })
    .into_response()
}

pub(crate) fn field_error(status: StatusCode, msg: &dyn Msg, field: &str) -> Response {
    ApiError::of(status, msg)
        .with_details(json!({ "field": field }))
        .into_response()
}

/// Kiểm mật khẩu hiện tại của tài khoản đang đăng nhập (đổi mật khẩu, đổi Gmail). Sai tính như một lần đăng nhập sai của IP;
/// IP đang bị chặn thì 429, không băm. Lỗi của ô `field`.
pub(crate) async fn check_current(
    p: &Public,
    (ip, counted): (std::net::IpAddr, bool),
    user: &str,
    password: &str,
    field: &str,
) -> Result<(), Response> {
    if password.is_empty() {
        return Err(field_error(
            StatusCode::BAD_REQUEST,
            &WebError::CurrentEmpty,
            field,
        ));
    }
    if counted {
        if let Some(wait) = p.fails.blocked(ip, Instant::now()) {
            let mut res = ApiError::of(StatusCode::TOO_MANY_REQUESTS, &WebError::TooManyFails)
                .into_response();
            res.headers_mut()
                .insert(header::RETRY_AFTER, HeaderValue::from(wait));
            return Err(res);
        }
    }
    let now = (p.shared.clock)();
    match accounts::login_checked(
        p.shared.store.as_ref(),
        &p.shared.hashing,
        user,
        password,
        now,
    )
    .await
    {
        Ok(_) => Ok(()),
        Err(LoginError::Wrong | LoginError::NoAccount | LoginError::Empty) => {
            if counted {
                p.fails.failed(ip, Instant::now());
            }
            Err(field_error(
                StatusCode::BAD_REQUEST,
                &WebError::CurrentWrong,
                field,
            ))
        }
        Err(e @ LoginError::Locked(_)) => {
            Err(ApiError::of(StatusCode::FORBIDDEN, &e).into_response())
        }
        Err(LoginError::Server) => Err(ApiError::server("kiểm mật khẩu hiện tại").into_response()),
    }
}

/// Đổi mật khẩu của tài khoản đang đăng nhập (`docs/rules/public-api.md#đổi-mật-khẩu`). Mật khẩu mới theo luật đăng ký;
/// sai mật khẩu hiện tại tính như một lần đăng nhập sai của IP. Xong thì mọi phiên web khác hết dùng (token mang dấu
/// băm mật khẩu), trình duyệt này nhận cookie mới; nhân vật đang trong game bị đẩy ra như khi quản trị viên đặt lại.
pub(crate) async fn change_password(
    State(p): State<Public>,
    Extension(ClientIp(ip, counted)): Extension<ClientIp>,
    headers: HeaderMap,
    Body(req): Body<PasswordReq>,
) -> Response {
    let account = match session_account(&p, &headers).await {
        Ok(a) => a,
        Err(res) => return res,
    };
    let keys = match keys(&p) {
        Ok(k) => k,
        Err(e) => return e.into_response(),
    };
    if req.current.is_empty() {
        return field_error(StatusCode::BAD_REQUEST, &WebError::CurrentEmpty, "current");
    }
    if let Some(e) = game_core::rules::check_password(&req.password) {
        return field_error(StatusCode::BAD_REQUEST, &e, "password");
    }
    if let Some(e) = game_core::rules::check_confirm(&req.password, &req.confirm) {
        return field_error(StatusCode::BAD_REQUEST, &e, "confirm");
    }
    if req.password == req.current {
        return field_error(StatusCode::BAD_REQUEST, &WebError::SamePassword, "password");
    }
    if let Err(res) = check_current(
        &p,
        (ip, counted),
        &account.username,
        &req.current,
        "current",
    )
    .await
    {
        return res;
    }
    let now = (p.shared.clock)();
    let user = account.username;
    let (salt, hash, iterations) =
        match accounts::new_password(&p.shared.hashing, &req.password).await {
            Ok(v) => v,
            Err(e) => return ApiError::server(e).into_response(),
        };
    match p
        .shared
        .store
        .set_password(&user, salt, hash, iterations)
        .await
    {
        Ok(true) => {}
        Ok(false) => {
            return with_cookie(
                ApiError::of(StatusCode::UNAUTHORIZED, &WebError::SessionEnded).into_response(),
                session::cookie(None, p.cookie_secure),
            )
        }
        Err(e) => return ApiError::server(e).into_response(),
    }
    register_guard::password_changed(&p.shared, &user);
    // Như khi quản trị viên đặt lại: mã Quên mật khẩu gửi trước đó không đặt lại lần nữa được.
    p.shared.email.forget_codes(&user);
    // Phiên mới cho trình duyệt này, ký theo băm mới (đọc lại từ database).
    let fresh = match p.shared.store.find_account(&user).await {
        Ok(Some(a)) => a,
        Ok(None) => {
            return with_cookie(
                ApiError::of(StatusCode::UNAUTHORIZED, &WebError::SessionEnded).into_response(),
                session::cookie(None, p.cookie_secure),
            )
        }
        Err(e) => return ApiError::server(e).into_response(),
    };
    let mut kicked = false;
    match p.shared.store.character(&user).await {
        Ok(Some(c)) => {
            let msg = game_i18n::vi(&game_core::rules::AccountError::PasswordChanged);
            kicked = p.shared.presence.kick(c.id, &msg).await == Some(true);
        }
        Ok(None) => {}
        // Mật khẩu đã đổi: không đẩy ra được thì EnterGame sau vẫn chặn phiên cũ.
        Err(e) => tracing::error!("[web {ip}] đổi mật khẩu {user}: không đọc được nhân vật: {e:?}"),
    }
    tracing::info!("[web {ip}] đổi mật khẩu {user}");
    let token = keys.issue(&fresh, now);
    with_cookie(
        Json(PasswordChanged {
            username: user,
            kicked,
        })
        .into_response(),
        session::cookie(Some(&token), p.cookie_secure),
    )
}

/// Luôn thành công và xoá cookie (kể cả khi chưa đăng nhập hay chưa bật đăng nhập).
pub(crate) async fn logout(State(p): State<Public>) -> Response {
    with_cookie(
        Json(json!({ "ok": true })).into_response(),
        session::cookie(None, p.cookie_secure),
    )
}
