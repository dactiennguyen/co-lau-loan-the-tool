//! Thống kê Mốc tiêu Ken (docs/rules/admin.md#mốc-tiêu-ken, luật ở docs/rules/spend.md): bao nhiêu người đã tiêu, đạt và nhận
//! từng mốc, ai tiêu nhiều nhất. Cấu hình của đợt sửa bằng khoá `spend_event`.

use axum::extract::State;
use axum::Json;
use serde::Serialize;
use utoipa::ToSchema;

use game_core::lucky::Milestone;
use game_storage::SpendNeed;

use super::api::ApiResponse;
use super::error::ApiResult;
use super::Admin;

/// Số người trong bảng tiêu nhiều nhất.
const TOP: u32 = 20;

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct SpendMilestoneOut {
    id: u32,
    /// Số Ken cần.
    need: u32,
    /// Số người đã tiêu đủ.
    reached: u64,
    /// Số người đã nhận (bấm Nhận hay nhận qua thư lúc hết đợt).
    claimed: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct SpenderOut {
    character_id: i64,
    name: String,
    /// Ken đã tiêu trong đợt.
    total: u64,
    /// Số mốc đã nhận.
    claimed: u32,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct SpendStatsOut {
    /// Mã đợt đang thống kê: đợt đang đặt giờ, không có thì đợt đóng gần nhất; 0 là chưa có đợt nào.
    event_id: u64,
    /// Số người đã tiêu Ken trong đợt và tổng số Ken.
    players: u64,
    total: u64,
    /// Số Ken cần tăng dần.
    milestones: Vec<SpendMilestoneOut>,
    /// Tiêu nhiều nhất trước, tối đa 20 người.
    top: Vec<SpenderOut>,
}

/// Thống kê đợt Mốc tiêu Ken đang đặt giờ, hay đợt đóng gần nhất. Người đã tiêu sang đợt sau không còn trong số của đợt trước.
#[utoipa::path(get, path = "/spend/stats", tag = "Thống kê",
    responses((status = 200, body = ApiResponse<SpendStatsOut>)))]
pub(crate) async fn stats(State(a): State<Admin>) -> ApiResult<SpendStatsOut> {
    let cat = a.shared.cat();
    let r = &cat.spend_event;
    let (event_id, rows): (u64, &[Milestone]) = if r.events_on() {
        (r.event_key(), &r.milestones)
    } else if let Some(c) = r.closed.last() {
        (c.event_id, &c.milestones)
    } else {
        (0, &[])
    };
    let mut rows: Vec<&Milestone> = rows.iter().collect();
    rows.sort_by_key(|m| m.need);
    let needs: Vec<SpendNeed> = rows.iter().map(|m| (m.id, m.need as u64)).collect();
    let s = if event_id > 0 {
        a.shared.store.spend_stats(event_id, &needs, TOP).await?
    } else {
        Default::default()
    };
    Ok(Json(SpendStatsOut {
        event_id,
        players: s.players,
        total: s.total,
        milestones: rows
            .iter()
            .zip(s.milestones)
            .map(|(m, (reached, claimed))| SpendMilestoneOut {
                id: m.id,
                need: m.need,
                reached,
                claimed,
            })
            .collect(),
        top: s
            .top
            .into_iter()
            .map(|(character_id, name, total, claimed)| SpenderOut {
                character_id,
                name,
                total,
                claimed,
            })
            .collect(),
    }))
}
