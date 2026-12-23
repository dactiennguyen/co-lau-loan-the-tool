//! Thống kê Sự kiện Noel (docs/rules/admin.md#sự-kiện-noel, luật ở docs/rules/snow.md): bao nhiêu người tham gia, đạt và nhận
//! từng mốc của hai bảng, ai mở nhiều hộp nhất. Cấu hình sửa bằng khoá `snow_event`.

use axum::extract::State;
use axum::Json;
use serde::Serialize;
use utoipa::ToSchema;

use game_core::lucky::Milestone;

use super::api::ApiResponse;
use super::error::ApiResult;
use super::Admin;

/// Số người trong bảng mở nhiều hộp nhất.
const TOP: u32 = 20;

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct SnowMilestoneOut {
    id: u32,
    /// Số hộp hay số khối cần.
    need: u32,
    /// Mốc hộp: hộp mốc này đếm (0 mọi hộp); mốc đắp luôn 0.
    item: u32,
    /// Số người đã đạt.
    reached: u64,
    /// Số người đã nhận (bấm Nhận hay nhận qua thư lúc hết đợt).
    claimed: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct SnowPlayerOut {
    character_id: i64,
    name: String,
    boxes: u32,
    built: u32,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct SnowStatsOut {
    /// Mã đợt đang thống kê: đợt đang đặt giờ, không có thì đợt đóng gần nhất; 0 là chưa có đợt nào.
    event_id: u64,
    /// Số người đã nhặt, nhận, chế hay mở món nào của sự kiện.
    players: u64,
    /// Tổng hộp đã mở và tổng Khối Tuyết đã đắp.
    boxes: u64,
    built: u64,
    /// Theo hộp rồi số cần tăng dần.
    box_milestones: Vec<SnowMilestoneOut>,
    build_milestones: Vec<SnowMilestoneOut>,
    /// Mở nhiều hộp nhất trước, tối đa 20 người.
    top: Vec<SnowPlayerOut>,
}

fn sorted(rows: &[Milestone], counts: Vec<(u64, u64)>) -> Vec<SnowMilestoneOut> {
    let mut out: Vec<SnowMilestoneOut> = rows
        .iter()
        .zip(counts)
        .map(|(m, (reached, claimed))| SnowMilestoneOut {
            id: m.id,
            need: m.need,
            item: m.item,
            reached,
            claimed,
        })
        .collect();
    out.sort_by_key(|m| (m.item, m.need));
    out
}

/// Thống kê đợt Sự kiện Noel đang đặt giờ, hay đợt đóng gần nhất.
#[utoipa::path(get, path = "/snow/stats", tag = "Thống kê",
    responses((status = 200, body = ApiResponse<SnowStatsOut>)))]
pub(crate) async fn stats(State(a): State<Admin>) -> ApiResult<SnowStatsOut> {
    let cat = a.shared.cat();
    let (event_id, tables) = cat.snow_event.latest().unwrap_or((0, [&[], &[]]));
    let s = if event_id > 0 {
        let needs = game_server::snow_needs(tables);
        a.shared.store.snow_stats(event_id, &needs, TOP).await?
    } else {
        Default::default()
    };
    Ok(Json(SnowStatsOut {
        event_id,
        players: s.players,
        boxes: s.boxes,
        built: s.built,
        box_milestones: sorted(tables[0], s.box_milestones),
        build_milestones: sorted(tables[1], s.build_milestones),
        top: s
            .top
            .into_iter()
            .map(|(character_id, name, boxes, built)| SnowPlayerOut {
                character_id,
                name,
                boxes,
                built,
            })
            .collect(),
    }))
}
