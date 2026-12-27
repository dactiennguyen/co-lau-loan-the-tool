//! App nguy hiểm (docs/rules/package-guard.md#trang-quản-trị): danh sách máy có gói khớp nhóm. Nhóm, lời nhắn, cho vào hay
//! không là mục cấu hình `package_guard` (`/config/package_guard`).

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::package_guard::{HitGroup, PackageHit};
use game_storage::{PackageHitFilter, PACKAGE_HITS_PAGE_MAX};

use super::api::ApiResponse;
use super::error::{ApiResult, QueryArg};
use super::Admin;

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct HitGroupOut {
    pub name: String,
    /// Nhóm cho vào game.
    pub allow: bool,
    /// Các gói khớp trong nhóm.
    pub packages: Vec<String>,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PackageHitOut {
    /// Mã máy đã băm, hay `ip:<IP>` khi client không có mã máy.
    pub device_key: String,
    /// `android`, `ios`, …
    pub platform: String,
    pub model: String,
    pub os: String,
    /// Mã máy đã băm (rỗng: client không có).
    pub device_id: String,
    /// IP của lần gần nhất.
    pub ip: String,
    /// Tài khoản gần nhất đăng nhập trên máy khi có gói khớp; rỗng khi chưa ai đăng nhập (bị chặn từ màn Đăng nhập).
    pub username: String,
    /// Nhóm khớp ở lần gần nhất.
    pub groups: Vec<HitGroupOut>,
    /// Lần gần nhất có nhóm không cho vào game.
    pub blocked: bool,
    /// ms Unix.
    pub first_at: u64,
    pub at: u64,
    /// Số lần vào game (kết nối) thấy gói khớp.
    pub hits: u32,
}

impl From<HitGroup> for HitGroupOut {
    fn from(g: HitGroup) -> Self {
        HitGroupOut {
            name: g.name,
            allow: g.allow,
            packages: g.packages,
        }
    }
}

impl From<PackageHit> for PackageHitOut {
    fn from(h: PackageHit) -> Self {
        PackageHitOut {
            device_key: h.device_key,
            platform: h.platform.code().into(),
            model: h.model,
            os: h.os,
            device_id: h.device_id,
            ip: h.ip,
            username: h.username,
            groups: h.groups.into_iter().map(Into::into).collect(),
            blocked: h.blocked,
            first_at: h.first_at,
            at: h.at,
            hits: h.hits,
        }
    }
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PackageHitsPage {
    pub items: Vec<PackageHitOut>,
    pub total: u64,
    pub limit: u32,
    pub offset: u32,
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct PackageHitsQ {
    /// Số dòng tối đa (mặc định 50, tối đa 200).
    limit: Option<u32>,
    offset: Option<u32>,
    /// `true`: chỉ máy bị chặn; `false`: chỉ máy vẫn được vào; bỏ trống: mọi máy.
    blocked: Option<bool>,
    /// Chuỗi con của tài khoản, tên máy, mã máy, IP, tên gói hay tên nhóm (không phân biệt hoa thường).
    search: Option<String>,
}

/// Máy có gói khớp nhóm App nguy hiểm, mới thấy trước.
#[utoipa::path(get, path = "/package-hits", tag = "Cảnh báo",
    params(PackageHitsQ),
    responses((status = 200, body = ApiResponse<PackageHitsPage>)))]
pub(crate) async fn list(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<PackageHitsQ>,
) -> ApiResult<PackageHitsPage> {
    let filter = PackageHitFilter {
        blocked: q.blocked,
        query: q.search.unwrap_or_default(),
        limit: q.limit.unwrap_or(50).clamp(1, PACKAGE_HITS_PAGE_MAX),
        offset: q.offset.unwrap_or(0),
    };
    let (rows, total) = a.shared.store.package_hits(&filter).await?;
    Ok(Json(PackageHitsPage {
        items: rows.into_iter().map(Into::into).collect(),
        total,
        limit: filter.limit,
        offset: filter.offset,
    }))
}
