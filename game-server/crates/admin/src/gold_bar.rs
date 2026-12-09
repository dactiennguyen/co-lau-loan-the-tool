//! Lịch sử đổi thưởng thanh vàng (docs/rules/admin.md#thanh-vàng, luật ở docs/rules/gold-bar.md#lịch-sử): mọi lần thanh
//! đầy tự đổi thưởng, mới trước; giữ mãi. Số của thanh sửa bằng khoá cấu hình `gold_bar`.

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::AdminError;
use game_storage::{GoldBarFilter, GoldBarRow};

use super::api::{ApiErrorBody, ApiResponse, Page};
use super::error::{ApiError, ApiResult, QueryArg};
use super::logs::{limit_of, range, SEARCH_MAX};
use super::Admin;

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct HistoryQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
    /// Mã nhân vật.
    character_id: Option<i64>,
    /// Tiền tố tên nhân vật, không phân biệt hoa thường.
    name: Option<String>,
    /// Tiền tố tên tài khoản, không phân biệt hoa thường.
    username: Option<String>,
    /// ms Unix; `from ≤ at < to`.
    from: Option<u64>,
    to: Option<u64>,
}

/// Một lần đổi thưởng.
#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct GoldBarExchangeOut {
    id: u64,
    /// ms Unix.
    at: u64,
    username: String,
    character_id: i64,
    /// Tên nhân vật lúc đọc; rỗng nếu nhân vật không còn.
    name: String,
    /// Ngày đầu của kỳ (thứ Hai hay ngày 1, giờ Việt Nam), `YYYY-MM-DD`.
    #[schema(example = "2026-12-07")]
    period_start: String,
    /// `first`: lần đầu của tài khoản trong kỳ; `next`: các lần sau.
    #[schema(example = "first")]
    tier: &'static str,
    /// 0 Xu, 1 Xu khóa, 2 Lượng.
    currency: u8,
    amount: u64,
    /// Mức đầy đã dùng.
    cap: u64,
    /// Điểm của thanh trước và sau lần đổi.
    before: u64,
    after: u64,
}

fn out(r: GoldBarRow) -> GoldBarExchangeOut {
    let e = r.exchange;
    GoldBarExchangeOut {
        id: r.id,
        at: r.at,
        username: r.username,
        character_id: r.character_id,
        name: r.name,
        period_start: format!(
            "{:04}-{:02}-{:02}",
            e.period.year, e.period.month, e.period.day
        ),
        tier: e.tier.code(),
        currency: e.currency as u8,
        amount: e.amount,
        cap: e.cap,
        before: e.before,
        after: e.after,
    }
}

fn prefix(field: &str, v: Option<&str>) -> Result<Option<String>, ApiError> {
    let v = v.map(str::trim).filter(|s| !s.is_empty());
    if v.is_some_and(|s| s.chars().count() > SEARCH_MAX) {
        return Err(ApiError::invalid(AdminError::FieldTooLong {
            field: field.to_string(),
            max: SEARCH_MAX as u64,
        }));
    }
    Ok(v.map(str::to_string))
}

/// Lịch sử đổi thưởng thanh vàng cả server, mới nhất trước; lọc theo nhân vật, tài khoản và khoảng thời gian.
#[utoipa::path(get, path = "/gold-bar/history", tag = "Lịch sử", params(HistoryQ),
    responses(
        (status = 200, body = ApiResponse<Page<GoldBarExchangeOut>>),
        (status = 400, description = "Tham số sai", body = ApiErrorBody),
    ))]
pub(crate) async fn history(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<HistoryQ>,
) -> ApiResult<Page<GoldBarExchangeOut>> {
    range(q.from, q.to)?;
    let f = GoldBarFilter {
        character_id: q.character_id,
        name: prefix("name", q.name.as_deref())?,
        username: prefix("username", q.username.as_deref())?,
        from: q.from,
        to: q.to,
    };
    let (limit, offset) = (limit_of(q.limit), q.offset.unwrap_or(0));
    let page = a.shared.store.gold_bar_log(&f, limit, offset).await?;
    Ok(Json(Page {
        items: page.rows.into_iter().map(out).collect(),
        total: page.total,
        limit,
        offset,
    }))
}
