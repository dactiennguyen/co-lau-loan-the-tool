//! Cảnh báo bất thường (docs/rules/admin.md#cảnh-báo-bất-thường): danh sách, đổi trạng thái và ghi chú, quét ngay.
//! Server quét định kỳ (`game_server::alerts`, task `tasks::alerts`); luật và ngưỡng ở `core::alerts` (`[alerts]`).

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::{json, Value};
use utoipa::{IntoParams, ToSchema};

use game_core::action::Msg;
use game_core::admin::AdminError;
use game_core::alerts::{Alert, AlertRule, AlertStatus, Severity, NOTE_MAX};
use game_server::alerts::ScanReport;
use game_storage::AlertFilter;

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, PathArg, QueryArg};
use super::Admin;

/// Danh sách tối đa chừng này dòng một trang.
const PAGE_MAX: usize = 200;

fn pick<T: Copy + Msg>(
    field: &str,
    v: Option<&str>,
    all: impl Iterator<Item = T> + Clone,
    code: impl Fn(T) -> &'static str,
) -> Result<Option<T>, ApiError> {
    let Some(v) = v.map(str::trim).filter(|s| !s.is_empty()) else {
        return Ok(None);
    };
    all.clone()
        .find(|&k| code(k) == v)
        .map(Some)
        .ok_or_else(|| {
            ApiError::invalid(AdminError::BadFilter {
                field: field.to_string(),
                value: v.to_string(),
                options: all.map(&code).collect::<Vec<_>>().join(", "),
            })
        })
}

/// `rule=money,transfer`: từng mã phải là luật có thật; trùng thì giữ một.
fn rules(v: Option<&str>) -> Result<Vec<AlertRule>, ApiError> {
    let mut out = Vec::new();
    for part in v.unwrap_or_default().split(',') {
        if let Some(r) = pick("rule", Some(part), AlertRule::all(), AlertRule::code)? {
            if !out.contains(&r) {
                out.push(r);
            }
        }
    }
    Ok(out)
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct AlertsQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
    /// `new`, `seen`, `ignored`.
    status: Option<String>,
    /// Một hay nhiều luật, cách nhau dấu phẩy: `money`, `transfer`, `exp_rate`, `lucky`, `same_ip`, `fast_actions`,
    /// `auto_fast`, `too_early`, `gap_regular`, `no_device`, `move_reject`, `nonstop`, `device_tamper`, `device_rooted`.
    rule: Option<String>,
    /// `low`, `medium`, `high`.
    severity: Option<String>,
    character_id: Option<i64>,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct AlertOut {
    pub id: u64,
    #[schema(example = "money")]
    pub rule: &'static str,
    pub rule_name: String,
    pub character_id: i64,
    /// Rỗng khi nhân vật không còn.
    pub name: String,
    #[schema(example = "medium")]
    pub severity: &'static str,
    pub severity_name: String,
    #[schema(example = "new")]
    pub status: &'static str,
    pub status_name: String,
    /// Số liệu theo luật (docs/rules/admin.md#cảnh-báo-bất-thường).
    #[schema(value_type = Object)]
    pub evidence: Value,
    pub first_seen: u64,
    pub last_seen: u64,
    /// Số lần quét thấy.
    pub hits: u32,
    pub note: String,
    pub updated_by: Option<String>,
    pub updated_at: Option<u64>,
}

fn alert_out(a: Alert) -> AlertOut {
    AlertOut {
        id: a.id,
        rule: a.rule.code(),
        rule_name: game_i18n::vi(&a.rule),
        character_id: a.character_id,
        name: a.name,
        severity: a.severity.code(),
        severity_name: game_i18n::vi(&a.severity),
        status: a.status.code(),
        status_name: game_i18n::vi(&a.status),
        evidence: a.evidence,
        first_seen: a.first_seen,
        last_seen: a.last_seen,
        hits: a.hits,
        note: a.note,
        updated_by: a.updated_by,
        updated_at: a.updated_at,
    }
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct CountsOut {
    pub new: u64,
    pub seen: u64,
    pub ignored: u64,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RuleCountOut {
    pub rule: &'static str,
    pub name: String,
    pub found: u32,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ScanOut {
    pub at: u64,
    pub created: u32,
    pub updated: u32,
    pub by_rule: Vec<RuleCountOut>,
    pub pruned: u64,
    pub ms: u64,
}

fn scan_out(r: ScanReport) -> ScanOut {
    ScanOut {
        at: r.at,
        created: r.created,
        updated: r.updated,
        by_rule: r
            .by_rule
            .into_iter()
            .map(|(k, n)| RuleCountOut {
                rule: k.code(),
                name: game_i18n::vi(&k),
                found: n,
            })
            .collect(),
        pruned: r.pruned,
        ms: r.ms,
    }
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct CodeName {
    pub code: &'static str,
    pub name: String,
}

/// Số cảnh báo của một luật theo bộ lọc đang chọn (trừ lọc luật).
#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RuleTotalOut {
    #[schema(example = "money")]
    pub rule: &'static str,
    pub count: u64,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct AlertsPage {
    pub items: Vec<AlertOut>,
    pub total: u64,
    pub limit: usize,
    pub offset: usize,
    /// Số cảnh báo theo trạng thái (cả bảng, không theo bộ lọc): `new` là số trên menu.
    pub counts: CountsOut,
    /// Lần quét gần nhất từ lúc server chạy (null khi chưa quét).
    pub last_scan: Option<ScanOut>,
    /// `[alerts]` đang chạy: quét mỗi chừng này phút, có bật không.
    pub scan_minutes: u32,
    pub enabled: bool,
    pub rules: Vec<CodeName>,
    /// Số cảnh báo từng luật theo trạng thái, mức, nhân vật đang lọc (không theo lọc luật); luật không có thì 0.
    pub rule_counts: Vec<RuleTotalOut>,
    pub severities: Vec<CodeName>,
    pub statuses: Vec<CodeName>,
}

fn names<T: Msg + Copy>(
    all: impl Iterator<Item = T>,
    code: impl Fn(T) -> &'static str,
) -> Vec<CodeName> {
    all.map(|k| CodeName {
        code: code(k),
        name: game_i18n::vi(&k),
    })
    .collect()
}

/// Cảnh báo bất thường, thấy lại gần nhất trước.
#[utoipa::path(get, path = "/alerts", tag = "Cảnh báo",
    params(AlertsQ),
    responses(
        (status = 200, body = ApiResponse<AlertsPage>),
        (status = 400, description = "Trạng thái, luật, mức lạ", body = ApiErrorBody),
    ))]
pub(crate) async fn list(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<AlertsQ>,
) -> ApiResult<AlertsPage> {
    let f = AlertFilter {
        status: pick(
            "status",
            q.status.as_deref(),
            AlertStatus::all(),
            AlertStatus::code,
        )?,
        rules: rules(q.rule.as_deref())?,
        severity: pick(
            "severity",
            q.severity.as_deref(),
            Severity::all(),
            Severity::code,
        )?,
        character_id: q.character_id,
    };
    let limit = q.limit.unwrap_or(20).clamp(1, PAGE_MAX);
    let offset = q.offset.unwrap_or(0);
    let page = a.shared.store.alerts(&f, limit, offset).await?;
    let c = a.shared.store.alert_counts().await?;
    let by_rule = a.shared.store.alert_rule_counts(&f).await?;
    let cat = a.shared.cat();
    Ok(Json(AlertsPage {
        items: page.rows.into_iter().map(alert_out).collect(),
        total: page.total,
        limit,
        offset,
        counts: CountsOut {
            new: c.new,
            seen: c.seen,
            ignored: c.ignored,
        },
        last_scan: a.shared.alerts.last().map(scan_out),
        scan_minutes: cat.alerts.scan_minutes,
        enabled: cat.alerts.enabled,
        rules: names(AlertRule::all(), AlertRule::code),
        rule_counts: AlertRule::all()
            .map(|r| RuleTotalOut {
                rule: r.code(),
                count: by_rule.iter().find(|(k, _)| *k == r).map_or(0, |(_, n)| *n),
            })
            .collect(),
        severities: names(Severity::all(), Severity::code),
        statuses: names(AlertStatus::all(), AlertStatus::code),
    }))
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct AlertPatch {
    /// `new`, `seen`, `ignored`.
    #[schema(example = "seen")]
    status: Option<String>,
    /// Ghi chú (tối đa 500 ký tự); chuỗi rỗng là xoá ghi chú.
    note: Option<String>,
}

/// Đổi trạng thái (mới, đã xem, bỏ qua) và ghi chú của một cảnh báo.
#[utoipa::path(patch, path = "/alerts/{id}", tag = "Cảnh báo",
    params(("id" = u64, Path, description = "Mã cảnh báo")),
    request_body = AlertPatch,
    responses(
        (status = 200, body = ApiResponse<AlertOut>),
        (status = 400, description = "Trạng thái lạ, ghi chú dài quá, không có gì để đổi", body = ApiErrorBody),
        (status = 404, description = "Không có cảnh báo", body = ApiErrorBody),
    ))]
pub(crate) async fn patch(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u64>,
    Body(req): Body<AlertPatch>,
) -> ApiResult<AlertOut> {
    let r = async {
        let status = pick(
            "status",
            req.status.as_deref(),
            AlertStatus::all(),
            AlertStatus::code,
        )?;
        let note = req.note.as_deref().map(str::trim);
        if status.is_none() && note.is_none() {
            return Err(ApiError::invalid(AdminError::AlertPatchEmpty));
        }
        if note.is_some_and(|n| n.chars().count() > NOTE_MAX) {
            return Err(ApiError::invalid(AdminError::NoteTooLong {
                max: NOTE_MAX as u64,
            }));
        }
        a.shared
            .store
            .alert_set(id, status, note, &actor.0, a.now())
            .await?
            .map(alert_out)
            .ok_or_else(|| ApiError::not_found(AdminError::NoAlert { id }))
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "alert.update",
        Some(format!("alert:{id}")),
        request,
        r,
    )
    .await
}

#[derive(Debug, Default, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct AlertsSeen {
    /// Một hay nhiều luật, cách nhau dấu phẩy (như `GET /alerts`); bỏ trống là mọi luật.
    #[schema(example = "fast_actions,move_reject")]
    rule: Option<String>,
    /// `low`, `medium`, `high`.
    severity: Option<String>,
    character_id: Option<i64>,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SeenOut {
    /// Số cảnh báo Mới vừa thành Đã xem.
    pub updated: u64,
}

/// Đã xem tất cả: mọi cảnh báo Mới khớp bộ lọc (luật, mức, nhân vật) thành Đã xem.
#[utoipa::path(post, path = "/alerts/seen", tag = "Cảnh báo",
    request_body = AlertsSeen,
    responses(
        (status = 200, body = ApiResponse<SeenOut>),
        (status = 400, description = "Luật, mức lạ", body = ApiErrorBody),
    ))]
pub(crate) async fn seen(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<AlertsSeen>,
) -> ApiResult<SeenOut> {
    let r = async {
        let f = AlertFilter {
            status: None,
            rules: rules(req.rule.as_deref())?,
            severity: pick(
                "severity",
                req.severity.as_deref(),
                Severity::all(),
                Severity::code,
            )?,
            character_id: req.character_id,
        };
        let updated = a.shared.store.alerts_seen(&f, &actor.0, a.now()).await?;
        Ok(SeenOut { updated })
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(&a, &actor, "alerts.seen", None, request, r).await
}

/// Quét ngay (không chờ task định kỳ); chạy cả khi `[alerts]` tắt.
#[utoipa::path(post, path = "/alerts/scan", tag = "Cảnh báo",
    responses((status = 200, body = ApiResponse<ScanOut>)))]
pub(crate) async fn scan(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
) -> ApiResult<ScanOut> {
    let r = game_server::alerts::scan(&a.shared, a.now())
        .await
        .map(scan_out)
        .map_err(ApiError::from);
    done(&a, &actor, "alerts.scan", None, json!({}), r).await
}
