//! Sự kiện của cả server (`docs/rules/admin.md#sự-kiện`): mức gốc % Xu khóa, % EXP, % tỉ lệ rơi và lịch bật, tắt.
//! Mỗi lần đổi lưu cả cấu hình vào `config_versions` (`key = "events"`) và ghi lịch sử thao tác.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;
use utoipa::ToSchema;

use game_core::admin::AdminError;
use game_server::events::{self as ev, EventsConfig, Percents, Scheduled, EVENTS_KEY};
use game_storage::ConfigVersion;

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, ErrorCode, PathArg};
use super::Admin;

#[derive(Debug, Clone, Copy, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PercentsOut {
    pub xu_khoa_percent: u32,
    pub exp_percent: u32,
    pub drop_percent: u32,
}

impl From<Percents> for PercentsOut {
    fn from(p: Percents) -> Self {
        Self {
            xu_khoa_percent: p.xu_khoa_percent,
            exp_percent: p.exp_percent,
            drop_percent: p.drop_percent,
        }
    }
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ScheduledOut {
    pub id: u32,
    pub name: String,
    pub start_ms: u64,
    pub end_ms: u64,
    pub xu_khoa_percent: Option<u32>,
    pub exp_percent: Option<u32>,
    pub drop_percent: Option<u32>,
    /// `active` (đang trong giờ), `upcoming`, `past`.
    #[schema(example = "upcoming")]
    pub status: &'static str,
    /// "Xu khóa ×2, EXP ×1,5".
    pub summary: String,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct EventsOut {
    /// Mức gốc (khi không có sự kiện nào trong giờ).
    pub base: PercentsOut,
    /// Đang áp dụng: lớn nhất của mức gốc và các sự kiện trong giờ.
    pub effective: PercentsOut,
    /// Lịch, theo lúc bắt đầu.
    pub schedule: Vec<ScheduledOut>,
    /// % Xu khóa của world.toml.
    pub xu_khoa_default: u32,
    pub min: u32,
    pub max: u32,
    /// Mã dòng mới nhất trong `config_versions` (0 khi chưa lưu lần nào); gửi lại khi sửa.
    pub version: u64,
    pub now: u64,
}

async fn events_out(a: &Admin) -> Result<EventsOut, ApiError> {
    let now = a.now();
    let cfg = a.shared.events.config();
    let version = a
        .shared
        .store
        .config_latest()
        .await?
        .into_iter()
        .find(|r| r.key == EVENTS_KEY)
        .map_or(0, |r| r.id);
    let mut schedule: Vec<ScheduledOut> = cfg
        .schedule
        .iter()
        .map(|e| ScheduledOut {
            id: e.id,
            name: e.name.clone(),
            start_ms: e.start_ms,
            end_ms: e.end_ms,
            xu_khoa_percent: e.xu_khoa_percent,
            exp_percent: e.exp_percent,
            drop_percent: e.drop_percent,
            status: if e.active(now) {
                "active"
            } else if e.start_ms > now {
                "upcoming"
            } else {
                "past"
            },
            summary: ev::describe(e),
        })
        .collect();
    schedule.sort_by_key(|e| (e.start_ms, e.id));
    Ok(EventsOut {
        base: cfg.base.into(),
        effective: a.shared.events.effective_at(now).into(),
        schedule,
        xu_khoa_default: a.shared.cat().ground.xu_khoa_percent,
        min: *ev::PERCENT.start(),
        max: *ev::PERCENT.end(),
        version,
        now,
    })
}

/// Sự kiện: mức gốc, đang áp dụng, lịch.
#[utoipa::path(get, path = "/events", tag = "Boss và sự kiện",
    responses((status = 200, body = ApiResponse<EventsOut>)))]
pub(crate) async fn get_events(State(a): State<Admin>) -> ApiResult<EventsOut> {
    events_out(&a).await.map(Json)
}

/// Kiểm, lưu, áp dụng một cấu hình sự kiện mới, rồi báo ngay sự kiện vừa vào giờ (nếu có).
async fn save(
    a: &Admin,
    actor: &Actor,
    action: &str,
    target: Option<String>,
    request: serde_json::Value,
    version: Option<u64>,
    change: impl FnOnce(&mut EventsConfig) -> Result<(), ApiError>,
) -> ApiResult<EventsOut> {
    let _guard = a.config_lock.lock().await;
    let r = async {
        let current = a
            .shared
            .store
            .config_latest()
            .await?
            .into_iter()
            .find(|r| r.key == EVENTS_KEY)
            .map_or(0, |r| r.id);
        if let Some(v) = version.filter(|v| *v != current) {
            return Err(ApiError::new(
                ErrorCode::StaleVersion,
                &AdminError::StaleEvents { current, yours: v },
            ));
        }
        let mut cfg = a.shared.events.config();
        change(&mut cfg)?;
        let p = ev::problems(&cfg);
        if !p.is_empty() {
            return Err(ApiError::text(ErrorCode::ConfigInvalid, p[0].clone())
                .with_details(json!({ "problems": p })));
        }
        a.shared
            .store
            .config_save(ConfigVersion {
                id: 0,
                key: EVENTS_KEY.into(),
                value: Some(serde_json::to_string(&cfg).map_err(ApiError::server)?),
                at: a.now(),
                actor: actor.0.clone(),
                note: None,
                // Sự kiện không có mục trong world.toml: không báo lệch.
                base_hash: None,
            })
            .await?;
        a.shared.events.set_config(cfg);
        game_server::announce_events(&a.shared, a.now());
        events_out(a).await
    }
    .await;
    done(a, actor, action, target, request, r).await
}

#[derive(Debug, Default, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct BaseReq {
    /// % Xu khóa mỗi đống (1–1000; 200 = gấp đôi). Bỏ trống thì giữ.
    #[schema(example = 200)]
    xu_khoa_percent: Option<u32>,
    /// % EXP thắng trận (1–1000).
    exp_percent: Option<u32>,
    /// % tỉ lệ rơi của mỗi dòng rơi (1–1000, chặn ở 100%; trừ dòng chỉ có Xu khóa).
    drop_percent: Option<u32>,
    /// `version` lúc đọc; khác bản mới nhất thì 409.
    version: Option<u64>,
}

/// Đổi mức gốc (lưu, còn sau khi khởi động lại).
#[utoipa::path(put, path = "/events", tag = "Boss và sự kiện", request_body = BaseReq,
    responses(
        (status = 200, body = ApiResponse<EventsOut>),
        (status = 400, description = "Ngoài 1–1000", body = ApiErrorBody),
        (status = 409, description = "Có người vừa sửa", body = ApiErrorBody),
    ))]
pub(crate) async fn put_events(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<BaseReq>,
) -> ApiResult<EventsOut> {
    let request = serde_json::to_value(&req).unwrap_or_default();
    save(&a, &actor, "events.set", None, request, req.version, |c| {
        if let Some(v) = req.xu_khoa_percent {
            c.base.xu_khoa_percent = v;
        }
        if let Some(v) = req.exp_percent {
            c.base.exp_percent = v;
        }
        if let Some(v) = req.drop_percent {
            c.base.drop_percent = v;
        }
        Ok(())
    })
    .await
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct ScheduleReq {
    #[schema(example = "Cuối tuần x2 Xu khóa")]
    name: String,
    /// ms Unix.
    start_ms: u64,
    /// ms Unix, sau `startMs`, dài tối đa 31 ngày.
    end_ms: u64,
    xu_khoa_percent: Option<u32>,
    exp_percent: Option<u32>,
    drop_percent: Option<u32>,
    /// `version` lúc đọc; khác bản mới nhất thì 409.
    version: Option<u64>,
}

impl ScheduleReq {
    fn to(&self, id: u32) -> Scheduled {
        Scheduled {
            id,
            name: self.name.trim().to_string(),
            start_ms: self.start_ms,
            end_ms: self.end_ms,
            xu_khoa_percent: self.xu_khoa_percent,
            exp_percent: self.exp_percent,
            drop_percent: self.drop_percent,
        }
    }
}

/// Thêm một sự kiện vào lịch.
#[utoipa::path(post, path = "/events/schedule", tag = "Boss và sự kiện", request_body = ScheduleReq,
    responses(
        (status = 200, body = ApiResponse<EventsOut>),
        (status = 400, description = "Giờ hay hệ số sai; `details.problems`", body = ApiErrorBody),
        (status = 409, description = "Có người vừa sửa", body = ApiErrorBody),
    ))]
pub(crate) async fn add(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<ScheduleReq>,
) -> ApiResult<EventsOut> {
    let request = serde_json::to_value(&req).unwrap_or_default();
    save(
        &a,
        &actor,
        "events.schedule.add",
        None,
        request,
        req.version,
        |c| {
            let id = c.schedule.iter().map(|e| e.id).max().unwrap_or(0) + 1;
            c.schedule.push(req.to(id));
            Ok(())
        },
    )
    .await
}

/// Sửa một sự kiện trong lịch.
#[utoipa::path(put, path = "/events/schedule/{id}", tag = "Boss và sự kiện",
    params(("id" = u32, Path, description = "Mã sự kiện")),
    request_body = ScheduleReq,
    responses(
        (status = 200, body = ApiResponse<EventsOut>),
        (status = 400, description = "Giờ hay hệ số sai", body = ApiErrorBody),
        (status = 404, description = "Không có sự kiện", body = ApiErrorBody),
        (status = 409, description = "Có người vừa sửa", body = ApiErrorBody),
    ))]
pub(crate) async fn edit(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
    Body(req): Body<ScheduleReq>,
) -> ApiResult<EventsOut> {
    let request = serde_json::to_value(&req).unwrap_or_default();
    let target = Some(format!("event:{id}"));
    save(
        &a,
        &actor,
        "events.schedule.edit",
        target,
        request,
        req.version,
        |c| {
            let Some(e) = c.schedule.iter_mut().find(|e| e.id == id) else {
                return Err(ApiError::not_found(AdminError::NoEvent { id: id.into() }));
            };
            *e = req.to(id);
            Ok(())
        },
    )
    .await
}

#[derive(Debug, Default, Deserialize, utoipa::IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct VersionQ {
    /// `version` lúc đọc; khác bản mới nhất thì 409.
    version: Option<u64>,
}

/// Xoá một sự kiện khỏi lịch (đang chạy thì kết thúc ngay).
#[utoipa::path(delete, path = "/events/schedule/{id}", tag = "Boss và sự kiện",
    params(("id" = u32, Path, description = "Mã sự kiện"), VersionQ),
    responses(
        (status = 200, body = ApiResponse<EventsOut>),
        (status = 404, description = "Không có sự kiện", body = ApiErrorBody),
        (status = 409, description = "Có người vừa sửa", body = ApiErrorBody),
    ))]
pub(crate) async fn remove(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
    super::error::QueryArg(q): super::error::QueryArg<VersionQ>,
) -> ApiResult<EventsOut> {
    let target = Some(format!("event:{id}"));
    save(
        &a,
        &actor,
        "events.schedule.delete",
        target,
        json!({}),
        q.version,
        |c| {
            let before = c.schedule.len();
            c.schedule.retain(|e| e.id != id);
            if c.schedule.len() == before {
                return Err(ApiError::not_found(AdminError::NoEvent { id: id.into() }));
            }
            Ok(())
        },
    )
    .await
}
