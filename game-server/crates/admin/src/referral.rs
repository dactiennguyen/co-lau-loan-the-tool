//! Mã giới thiệu (docs/rules/referral.md#trang-quản-trị): số liệu, ai giới thiệu ai, gỡ một quan hệ. Tỉ lệ và điều kiện là
//! mục cấu hình `referral` (`/config/referral`).

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::AdminError;
use game_storage::{ReferralRow, ReferralTop};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, PathArg, QueryArg};
use super::Admin;

/// Danh sách tối đa chừng này dòng một trang.
const PAGE_MAX: usize = 200;
/// Số người giới thiệu nhiều nhất trả về.
const TOP_MAX: usize = 20;

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ReferralOut {
    pub invitee_id: i64,
    pub invitee_name: String,
    pub inviter_id: i64,
    pub inviter_name: String,
    /// Mã đã nhập (mã của người giới thiệu).
    pub code: String,
    /// Lúc nhập mã, ms Unix.
    pub at: u64,
    /// Số lần ủng hộ được thưởng.
    pub donations: u64,
    /// Tổng tiền của các lần đó (đồng).
    pub amount: u64,
    pub inviter_kim: u64,
    pub invitee_kim: u64,
}

impl From<ReferralRow> for ReferralOut {
    fn from(r: ReferralRow) -> Self {
        ReferralOut {
            invitee_id: r.invitee,
            invitee_name: r.invitee_name,
            inviter_id: r.inviter,
            inviter_name: r.inviter_name,
            code: r.code,
            at: r.at,
            donations: r.donations,
            amount: r.amount,
            inviter_kim: r.inviter_kim,
            invitee_kim: r.invitee_kim,
        }
    }
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ReferralsPage {
    pub items: Vec<ReferralOut>,
    pub total: u64,
    pub limit: usize,
    pub offset: usize,
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct ReferralsQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
    /// Mã giới thiệu đã nhập, hay đầu tên (không phân biệt dấu), ID, mã nhân vật của một trong hai người.
    search: Option<String>,
}

/// Mã nhân vật trong ô tìm: ID trong game (`100000051`) hay mã trong database (`51`).
fn id_of(q: &str) -> Option<i64> {
    let n: u64 = q.parse().ok()?;
    game_core::characters::id_from_code(n).or_else(|| i64::try_from(n).ok())
}

/// Ai nhập mã của ai, mới nhập trước.
#[utoipa::path(get, path = "/referrals", tag = "Ủng hộ",
    params(ReferralsQ),
    responses((status = 200, body = ApiResponse<ReferralsPage>)))]
pub(crate) async fn list(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<ReferralsQ>,
) -> ApiResult<ReferralsPage> {
    let limit = q.limit.unwrap_or(20).clamp(1, PAGE_MAX);
    let offset = q.offset.unwrap_or(0);
    let search = q.search.as_deref().map(str::trim).filter(|s| !s.is_empty());
    let page = a
        .shared
        .store
        .referral_rows(search, search.and_then(id_of), limit, offset)
        .await?;
    Ok(Json(ReferralsPage {
        items: page.rows.into_iter().map(Into::into).collect(),
        total: page.total,
        limit,
        offset,
    }))
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ReferralTopOut {
    pub inviter_id: i64,
    pub name: String,
    /// Số người đang giữ mã của người này.
    pub invited: u64,
    pub amount: u64,
    pub kim: u64,
}

impl From<ReferralTop> for ReferralTopOut {
    fn from(t: ReferralTop) -> Self {
        ReferralTopOut {
            inviter_id: t.inviter,
            name: t.name,
            invited: t.invited,
            amount: t.amount,
            kim: t.kim,
        }
    }
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ReferralStatsOut {
    /// Số người đã nhập mã, số người có người khác nhập mã.
    pub links: u64,
    pub inviters: u64,
    /// Số lần ủng hộ được thưởng và tổng tiền (đồng).
    pub donations: u64,
    pub amount: u64,
    pub inviter_kim: u64,
    pub invitee_kim: u64,
    /// Kim gốc cho mỗi 1.000 đồng đang chạy, để trang quản trị tính thử.
    pub kim_per_thousand: u64,
    /// Người giới thiệu nhận nhiều Kim nhất, tối đa 20.
    pub top: Vec<ReferralTopOut>,
}

#[utoipa::path(get, path = "/referrals/stats", tag = "Ủng hộ",
    responses((status = 200, body = ApiResponse<ReferralStatsOut>)))]
pub(crate) async fn stats(State(a): State<Admin>) -> ApiResult<ReferralStatsOut> {
    let store = &a.shared.store;
    let s = store.referral_stats().await?;
    Ok(Json(ReferralStatsOut {
        links: s.links,
        inviters: s.inviters,
        donations: s.donations,
        amount: s.amount,
        inviter_kim: s.inviter_kim,
        invitee_kim: s.invitee_kim,
        kim_per_thousand: a.shared.cat().donate.kim_per_thousand,
        top: store
            .referral_top(TOP_MAX)
            .await?
            .into_iter()
            .map(Into::into)
            .collect(),
    }))
}

#[derive(Debug, Clone, Serialize, ToSchema)]
pub(crate) struct ReferralRemoved {
    removed: bool,
}

/// Gỡ người giới thiệu của một nhân vật: các lần ủng hộ sau không thưởng nữa, Kim đã tặng giữ nguyên, người đó nhập lại mã
/// được nếu còn đủ điều kiện.
#[utoipa::path(delete, path = "/referrals/{id}", tag = "Ủng hộ",
    params(("id" = i64, Path, description = "Mã nhân vật của người đã nhập mã")),
    responses(
        (status = 200, body = ApiResponse<ReferralRemoved>),
        (status = 404, description = "Nhân vật chưa nhập mã của ai", body = ApiErrorBody),
    ))]
pub(crate) async fn remove(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<i64>,
) -> ApiResult<ReferralRemoved> {
    let mut before = serde_json::Value::Null;
    let r = async {
        if let Some(l) = a.shared.store.referral_of(id).await? {
            before = serde_json::json!({ "inviter": l.inviter, "name": l.name, "at": l.at });
        }
        if !a.shared.store.referral_remove(id).await? {
            return Err(ApiError::not_found(AdminError::NoReferral));
        }
        Ok(ReferralRemoved { removed: true })
    }
    .await;
    done(
        &a,
        &actor,
        "referral.remove",
        Some(format!("character:{id}")),
        before,
        r,
    )
    .await
}
