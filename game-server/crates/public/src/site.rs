//! `GET /api/v1/site` (`docs/rules/public-api.md#cài-đặt-trang-web`, luật: docs/rules/site.md): cài đặt trang web do quản
//! trị đặt ở mục cấu hình `site`: bật tắt đăng nhập, đăng ký, mục tải game; link tải từng nền tảng; link Zalo, Facebook,
//! Telegram, TikTok; hộp thông báo; mốc đếm ngược. Đọc thẳng catalog đang chạy trong bộ nhớ (không hỏi database), nên bản sửa ở trang quản trị có ngay
//! ở lần gọi sau. Response cho cache `SITE_CACHE_SECS` giây: trang web hỏi lại thưa hơn nhiều so với số lượt xem trang.

use axum::extract::State;
use axum::http::{header, HeaderValue, StatusCode};
use axum::response::{IntoResponse, Response};
use axum::Json;
use serde::Serialize;

use game_core::rules::WebError;
use game_core::site::SiteRules;

use super::api::ApiError;
use super::Public;

/// Trình duyệt, proxy và trang web (Next) được giữ response chừng này giây.
pub const SITE_CACHE_SECS: u32 = 30;

#[derive(Serialize)]
struct LinkOut {
    show: bool,
    /// Trống: kênh vẫn hiện trên web nhưng ghi "Sắp ra mắt", không bấm được.
    url: String,
}

#[derive(Serialize)]
struct NoticeOut {
    title: String,
    /// Trống: hộp chỉ có tiêu đề.
    text: String,
    /// Link của nút chính; trống: trang web dẫn vào nhóm Zalo (khi nhóm có link) hay chỉ có nút Đóng.
    url: String,
}

#[derive(Serialize)]
struct CountdownOut {
    title: String,
    /// Giờ mở, giây Unix.
    at: i64,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct SiteOut {
    login: bool,
    register: bool,
    downloads: bool,
    /// Link tải từng nền tảng; trống (chưa có link hay quản trị tắt nền tảng đó): nút đó trên web ghi "Sắp ra mắt".
    android_url: String,
    ios_url: String,
    pc_url: String,
    mac_url: String,
    zalo: LinkOut,
    facebook: LinkOut,
    telegram: LinkOut,
    tiktok: LinkOut,
    /// `null` khi tắt hay chưa có tiêu đề.
    notice: Option<NoticeOut>,
    /// Mốc đếm ngược đang bật, giờ mở tăng dần; mốc đã qua giờ vẫn có (trang web tự ẩn).
    countdowns: Vec<CountdownOut>,
}

fn out(r: &SiteRules) -> SiteOut {
    let [android, ios, pc, mac] = r.download_urls();
    SiteOut {
        login: r.login,
        register: r.register,
        downloads: r.downloads,
        android_url: android.to_string(),
        ios_url: ios.to_string(),
        pc_url: pc.to_string(),
        mac_url: mac.to_string(),
        zalo: LinkOut {
            show: r.zalo_show,
            url: r.zalo_url.clone(),
        },
        facebook: LinkOut {
            show: r.facebook_show,
            url: r.facebook_url.clone(),
        },
        telegram: LinkOut {
            show: r.telegram_show,
            url: r.telegram_url.clone(),
        },
        tiktok: LinkOut {
            show: r.tiktok_show,
            url: r.tiktok_url.clone(),
        },
        notice: r.notice().map(|(title, text)| NoticeOut {
            title: title.to_string(),
            text: text.to_string(),
            url: r.notice_url.clone(),
        }),
        countdowns: r
            .countdowns()
            .into_iter()
            .map(|(title, at)| CountdownOut {
                title: title.to_string(),
                at,
            })
            .collect(),
    }
}

pub(crate) async fn get(State(p): State<Public>) -> Response {
    let mut res = Json(out(&p.shared.cat().site)).into_response();
    if let Ok(v) = HeaderValue::from_str(&format!("public, max-age={SITE_CACHE_SECS}")) {
        res.headers_mut().insert(header::CACHE_CONTROL, v);
    }
    res
}

/// Đăng nhập trên web đang mở; tắt thì 403 với câu báo cho người chơi.
pub(crate) fn login_open(p: &Public) -> Result<(), ApiError> {
    match p.shared.cat().site.login {
        true => Ok(()),
        false => Err(ApiError::of(StatusCode::FORBIDDEN, &WebError::LoginClosed)),
    }
}

/// Đăng ký trên web đang mở; tắt thì 403.
pub(crate) fn register_open(p: &Public) -> Result<(), ApiError> {
    match p.shared.cat().site.register {
        true => Ok(()),
        false => Err(ApiError::of(
            StatusCode::FORBIDDEN,
            &WebError::RegisterClosed,
        )),
    }
}
