//! Thông báo hẹn giờ (docs/rules/admin.md#thông-báo-hẹn-giờ): tạo, sửa, bật, tắt, xoá, gửi ngay. Lịch và kiểm dữ liệu:
//! `core::announce`; server gửi khi tới mốc (`game_server::fire_announcements`, mỗi 10 giây). Mọi lệnh ghi lịch sử
//! thao tác với đối tượng `announcement:<mã>`; server ghi `announcement.fire`, `announcement.mail` với người làm `system`.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;
use utoipa::ToSchema;

use game_core::announce::{self, AnnounceError, Announcement, Repeat};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, ErrorCode, PathArg};
use super::Admin;

#[derive(Debug, Clone, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub(crate) struct AnnouncementReq {
    /// Làm sạch như tin của server; tối đa 500 ký tự.
    #[schema(example = "Bảo trì lúc 22:00, các bạn chú ý thoát game")]
    text: String,
    /// Lúc gửi (một lần) hay lúc bắt đầu lặp, ms Unix.
    start_ms: u64,
    /// Chỉ khi lặp; không có là không hết.
    #[serde(default)]
    end_ms: Option<u64>,
    /// `once`, `every` (cần `everyMins`), `daily` (cần `dailyAt`).
    #[schema(example = "daily")]
    repeat: String,
    #[serde(default)]
    every_mins: Option<u32>,
    /// `HH:MM` giờ Việt Nam.
    #[serde(default)]
    #[schema(example = "20:30")]
    daily_at: Option<String>,
    /// Có thì gửi thêm thư tới mọi nhân vật một lần (lần gửi đầu tiên), tiêu đề này, nội dung là `text`.
    #[serde(default)]
    mail_title: Option<String>,
    #[serde(default = "yes")]
    enabled: bool,
}

fn yes() -> bool {
    true
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct AnnouncementOut {
    pub id: u64,
    pub text: String,
    pub start_ms: u64,
    pub end_ms: Option<u64>,
    /// `once`, `every`, `daily`.
    pub repeat: &'static str,
    pub every_mins: Option<u32>,
    pub daily_at: Option<String>,
    pub mail_title: Option<String>,
    pub enabled: bool,
    /// `off` (tắt), `waiting` (còn mốc sắp gửi), `done` (không còn mốc).
    #[schema(example = "waiting")]
    pub status: &'static str,
    /// Mốc sẽ gửi tiếp theo (ms Unix).
    pub next_at: Option<u64>,
    /// Mốc lịch đã gửi gần nhất.
    pub last_slot: Option<u64>,
    /// Lúc gửi thật gần nhất (cả gửi tay).
    pub sent_at: Option<u64>,
    pub sent_count: u32,
    /// Lúc bắt đầu gửi thư (đã gửi thư thì không gửi nữa).
    pub mailed_at: Option<u64>,
    pub created_by: String,
    pub created_at: u64,
    pub updated_by: String,
    pub updated_at: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct AnnouncementsOut {
    /// Theo mã.
    pub items: Vec<AnnouncementOut>,
    pub now: u64,
    pub max: usize,
    pub text_max: usize,
    pub every_min: u32,
    pub every_max: u32,
    /// Mốc trễ hơn chừng này phút (server tắt) thì bỏ, không gửi bù.
    pub late_mins: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SentOut {
    /// Số người đang online nhận ở kênh chat Hệ Thống.
    pub recipients: usize,
    /// Lần này bắt đầu gửi thư tới mọi nhân vật (chạy nền).
    pub mailing: bool,
    pub announcement: AnnouncementOut,
}

#[derive(Debug, Serialize, ToSchema)]
pub struct DeletedOut {
    deleted: bool,
}

pub(crate) fn out(a: &Announcement, now: u64) -> AnnouncementOut {
    let (repeat, every_mins, daily_at) = match a.repeat {
        Repeat::Once => ("once", None, None),
        Repeat::Every { mins } => ("every", Some(mins), None),
        Repeat::Daily { minute } => ("daily", None, Some(announce::format_time(minute))),
    };
    AnnouncementOut {
        id: a.id,
        text: a.text.clone(),
        start_ms: a.start_at,
        end_ms: a.end_at,
        repeat,
        every_mins,
        daily_at,
        mail_title: a.mail_title.clone(),
        enabled: a.enabled,
        status: announce::status(a, now).name(),
        next_at: announce::next(a, now),
        last_slot: a.last_slot,
        sent_at: a.sent_at,
        sent_count: a.sent_count,
        mailed_at: a.mailed_at,
        created_by: a.created_by.clone(),
        created_at: a.created_at,
        updated_by: a.updated_by.clone(),
        updated_at: a.updated_at,
    }
}

fn invalid(e: AnnounceError) -> ApiError {
    let code = match e {
        AnnounceError::NotFound { .. } => ErrorCode::NotFound,
        AnnounceError::TooMany { .. } => ErrorCode::Conflict,
        _ => ErrorCode::Invalid,
    };
    ApiError::new(code, &e)
}

fn repeat_of(req: &AnnouncementReq) -> Result<Repeat, ApiError> {
    match (req.repeat.trim(), req.every_mins, req.daily_at.as_deref()) {
        ("once", None, None) => Ok(Repeat::Once),
        ("every", Some(mins), None) => Ok(Repeat::Every { mins }),
        ("daily", None, Some(at)) => announce::parse_time(at)
            .map(|minute| Repeat::Daily { minute })
            .ok_or_else(|| invalid(AnnounceError::BadTime)),
        _ => Err(invalid(AnnounceError::BadRepeat)),
    }
}

/// Áp request lên `a` (thông báo mới hay bản đang có) rồi kiểm.
fn apply(a: &mut Announcement, req: &AnnouncementReq, now: u64) -> Result<(), ApiError> {
    let repeat = repeat_of(req)?;
    // Đổi giờ hay cách lặp thì tính như thông báo mới: mốc gần nhất (trễ ≤ 10 phút) lại được gửi.
    if a.start_at != req.start_ms || a.repeat != repeat {
        a.last_slot = None;
    }
    a.text = announce::clean(&req.text);
    a.start_at = req.start_ms;
    a.end_at = req.end_ms;
    a.repeat = repeat;
    // Tiêu đề toàn dấu cách thành rỗng để `check` báo thiếu tiêu đề.
    a.mail_title = req.mail_title.as_ref().map(|t| t.trim().to_string());
    a.enabled = req.enabled;
    announce::check(a, now).map_err(invalid)
}

async fn find(a: &Admin, id: u64) -> Result<Announcement, ApiError> {
    a.shared
        .store
        .announcement(id)
        .await?
        .ok_or_else(|| invalid(AnnounceError::NotFound { id }))
}

/// Danh sách thông báo hẹn giờ.
#[utoipa::path(get, path = "/scheduled-announcements", tag = "Thư và thông báo",
    responses((status = 200, body = ApiResponse<AnnouncementsOut>)))]
pub(crate) async fn list(State(a): State<Admin>) -> ApiResult<AnnouncementsOut> {
    let now = a.now();
    let rows = a.shared.store.announcements().await?;
    Ok(Json(AnnouncementsOut {
        items: rows.iter().map(|r| out(r, now)).collect(),
        now,
        max: announce::MAX,
        text_max: announce::TEXT_MAX,
        every_min: announce::EVERY_MIN,
        every_max: announce::EVERY_MAX,
        late_mins: announce::LATE_MS / 60_000,
    }))
}

/// Tạo thông báo hẹn giờ.
#[utoipa::path(post, path = "/scheduled-announcements", tag = "Thư và thông báo",
    request_body = AnnouncementReq,
    responses(
        (status = 200, body = ApiResponse<AnnouncementOut>),
        (status = 400, description = "Nội dung, giờ hay cách lặp sai", body = ApiErrorBody),
        (status = 409, description = "Đủ 100 thông báo", body = ApiErrorBody),
    ))]
pub(crate) async fn create(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<AnnouncementReq>,
) -> ApiResult<AnnouncementOut> {
    let now = a.now();
    let r = async {
        if a.shared.store.announcements().await?.len() >= announce::MAX {
            return Err(invalid(AnnounceError::TooMany { max: announce::MAX }));
        }
        let mut new = Announcement {
            id: 0,
            text: String::new(),
            start_at: req.start_ms,
            end_at: None,
            repeat: Repeat::Once,
            mail_title: None,
            enabled: true,
            last_slot: None,
            sent_at: None,
            sent_count: 0,
            mailed_at: None,
            created_by: actor.0.clone(),
            created_at: now,
            updated_by: actor.0.clone(),
            updated_at: now,
        };
        apply(&mut new, &req, now)?;
        let saved = a.shared.store.announcement_insert(new).await?;
        Ok(out(&saved, now))
    }
    .await;
    let target = r.as_ref().ok().map(|o| format!("announcement:{}", o.id));
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(&a, &actor, "announcement.create", target, request, r).await
}

/// Sửa thông báo hẹn giờ (cả nội dung). Đổi giờ hay cách lặp thì mốc gần nhất được gửi lại như thông báo mới.
#[utoipa::path(put, path = "/scheduled-announcements/{id}", tag = "Thư và thông báo",
    params(("id" = u64, Path, description = "Mã thông báo")),
    request_body = AnnouncementReq,
    responses(
        (status = 200, body = ApiResponse<AnnouncementOut>),
        (status = 400, description = "Nội dung, giờ hay cách lặp sai", body = ApiErrorBody),
        (status = 404, description = "Không có thông báo", body = ApiErrorBody),
    ))]
pub(crate) async fn edit(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u64>,
    Body(req): Body<AnnouncementReq>,
) -> ApiResult<AnnouncementOut> {
    let now = a.now();
    let r = async {
        let mut row = find(&a, id).await?;
        apply(&mut row, &req, now)?;
        (row.updated_by, row.updated_at) = (actor.0.clone(), now);
        if !a.shared.store.announcement_update(&row).await? {
            return Err(invalid(AnnounceError::NotFound { id }));
        }
        Ok(out(&row, now))
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "announcement.edit",
        Some(format!("announcement:{id}")),
        request,
        r,
    )
    .await
}

/// Xoá thông báo hẹn giờ (lịch sử gửi vẫn còn trong lịch sử thao tác).
#[utoipa::path(delete, path = "/scheduled-announcements/{id}", tag = "Thư và thông báo",
    params(("id" = u64, Path, description = "Mã thông báo")),
    responses(
        (status = 200, body = ApiResponse<DeletedOut>),
        (status = 404, description = "Không có thông báo", body = ApiErrorBody),
    ))]
pub(crate) async fn remove(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u64>,
) -> ApiResult<DeletedOut> {
    let r = async {
        if a.shared.store.announcement_delete(id).await? {
            Ok(DeletedOut { deleted: true })
        } else {
            Err(invalid(AnnounceError::NotFound { id }))
        }
    }
    .await;
    done(
        &a,
        &actor,
        "announcement.delete",
        Some(format!("announcement:{id}")),
        json!({}),
        r,
    )
    .await
}

async fn set_enabled(a: Admin, actor: Actor, id: u64, on: bool) -> ApiResult<AnnouncementOut> {
    let now = a.now();
    let r = async {
        let mut row = find(&a, id).await?;
        row.enabled = on;
        if on {
            announce::check(&row, now).map_err(invalid)?;
        }
        (row.updated_by, row.updated_at) = (actor.0.clone(), now);
        a.shared.store.announcement_update(&row).await?;
        Ok(out(&row, now))
    }
    .await;
    let action = if on {
        "announcement.enable"
    } else {
        "announcement.disable"
    };
    done(
        &a,
        &actor,
        action,
        Some(format!("announcement:{id}")),
        json!({}),
        r,
    )
    .await
}

/// Bật lại (kiểm như lúc tạo: thông báo một lần đã qua giờ thì 400).
#[utoipa::path(post, path = "/scheduled-announcements/{id}/enable", tag = "Thư và thông báo",
    params(("id" = u64, Path, description = "Mã thông báo")),
    responses(
        (status = 200, body = ApiResponse<AnnouncementOut>),
        (status = 400, description = "Đã qua giờ", body = ApiErrorBody),
        (status = 404, description = "Không có thông báo", body = ApiErrorBody),
    ))]
pub(crate) async fn enable(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u64>,
) -> ApiResult<AnnouncementOut> {
    set_enabled(a, actor, id, true).await
}

/// Tắt: không gửi nữa cho tới khi bật lại.
#[utoipa::path(post, path = "/scheduled-announcements/{id}/disable", tag = "Thư và thông báo",
    params(("id" = u64, Path, description = "Mã thông báo")),
    responses(
        (status = 200, body = ApiResponse<AnnouncementOut>),
        (status = 404, description = "Không có thông báo", body = ApiErrorBody),
    ))]
pub(crate) async fn disable(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u64>,
) -> ApiResult<AnnouncementOut> {
    set_enabled(a, actor, id, false).await
}

/// Gửi ngay một lần (kể cả khi đang tắt), không đổi lịch. Có thư mà chưa gửi thư thì gửi thư luôn.
#[utoipa::path(post, path = "/scheduled-announcements/{id}/send", tag = "Thư và thông báo",
    params(("id" = u64, Path, description = "Mã thông báo")),
    responses(
        (status = 200, body = ApiResponse<SentOut>),
        (status = 404, description = "Không có thông báo", body = ApiErrorBody),
    ))]
pub(crate) async fn send_now(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u64>,
) -> ApiResult<SentOut> {
    let now = a.now();
    let r = async {
        let row = find(&a, id).await?;
        let sent = game_server::admin_support::send_announcement(&a.shared, &row, now).await;
        a.shared.store.announcement_sent(id, now).await?;
        let row = find(&a, id).await?;
        Ok(SentOut {
            recipients: sent.recipients,
            mailing: sent.mailing,
            announcement: out(&row, now),
        })
    }
    .await;
    done(
        &a,
        &actor,
        "announcement.send",
        Some(format!("announcement:{id}")),
        json!({}),
        r,
    )
    .await
}
