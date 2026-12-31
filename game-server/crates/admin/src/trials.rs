//! Thập Nhị Ải (docs/rules/admin.md#thập-nhị-ải, luật ở docs/rules/trials.md): người chơi dừng ở ải nào, thẻ nào hay mang; cho
//! một nhân vật leo lại trong ngày. Cấu hình sửa bằng khoá `trials`.

use axum::extract::{Path as PathArg, Query, State};
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;
use utoipa::{IntoParams, ToSchema};

use game_core::admin::AdminError;

use super::actions::{done, exists};
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult};
use super::logs::since;
use super::Admin;

#[derive(Debug, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct StatsQuery {
    /// Số ngày gần nhất, 1–`GAME_LOG_DAYS`; mặc định 7.
    days: Option<u64>,
}

/// Các lượt leo cùng cấp, cùng số ải đã qua, cùng lý do hết lượt.
#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct TrialGroupOut {
    /// Cấp lúc xuất trận.
    level: u16,
    cleared: u32,
    /// `won`, `lost`, `quit`, `day`, `dropped`.
    end: String,
    runs: u64,
    /// Tổng số lần chiêu của sứ quân được Đỡ đủ, Đỡ một phần, Phản, trúng trọn.
    guarded: u64,
    partial: u64,
    countered: u64,
    hit: u64,
    /// Kim đã trả để đánh tiếp.
    kim: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct TrialCardOut {
    /// Mã thẻ Quân Lệnh, 1–12.
    card: u8,
    /// Số lượt còn mang thẻ này lúc hết.
    runs: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct TrialStatsOut {
    days: u64,
    /// Số nhân vật đã hết ít nhất một lượt.
    players: u64,
    /// Theo cấp, số ải, lý do.
    groups: Vec<TrialGroupOut>,
    cards: Vec<TrialCardOut>,
}

/// Các lượt leo đã hết trong `days` ngày qua (lượt đang leo dở chưa tính).
#[utoipa::path(get, path = "/trials/stats", tag = "Sự kiện & Boss", params(StatsQuery),
    responses(
        (status = 200, body = ApiResponse<TrialStatsOut>),
        (status = 400, description = "Sai số ngày", body = ApiErrorBody),
    ))]
pub(crate) async fn stats(
    State(a): State<Admin>,
    Query(q): Query<StatsQuery>,
) -> ApiResult<TrialStatsOut> {
    let (days, from) = since(&a, q.days)?;
    let s = a.shared.store.trial_stats(from).await?;
    Ok(Json(TrialStatsOut {
        days,
        players: s.players,
        groups: s
            .groups
            .into_iter()
            .map(|g| {
                let [guarded, partial, countered, hit, kim] = g.counts;
                TrialGroupOut {
                    level: g.level,
                    cleared: g.cleared,
                    end: g.end,
                    runs: g.runs,
                    guarded,
                    partial,
                    countered,
                    hit,
                    kim,
                }
            })
            .collect(),
        cards: s
            .cards
            .into_iter()
            .map(|(card, runs)| TrialCardOut { card, runs })
            .collect(),
    }))
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct TrialReset {
    /// Số ải lượt vừa bỏ đã qua.
    cleared: usize,
}

/// Cho nhân vật leo lại trong ngày: bỏ lượt của hôm nay. Quà chưa nhận của lượt đó thì mất, lượt mới có quà riêng. Làm được cả khi đang online, không đẩy ra.
#[utoipa::path(delete, path = "/players/{id}/trial", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    responses(
        (status = 200, body = ApiResponse<TrialReset>),
        (status = 404, description = "Không có nhân vật, hay hôm nay chưa leo", body = ApiErrorBody),
    ))]
pub(crate) async fn reset(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<i64>,
) -> ApiResult<TrialReset> {
    let now = a.now();
    let r = async {
        exists(&a, id).await?;
        let mut lost = None;
        a.shared
            .store
            .update_player(
                id,
                Box::new(|p| {
                    if game_core::trials::today(p, now).is_some() {
                        lost = p.welfare.trial.take();
                    }
                }),
            )
            .await?;
        lost.ok_or_else(|| ApiError::not_found(AdminError::NoTrialToday))
    }
    .await;
    // Đủ để trả lại khi người chơi hỏi: Kim đã trả, quà đang giữ.
    let detail = r.as_ref().map_or(json!({}), |x: &game_core::trials::Run| {
        json!({ "cleared": x.cleared, "kim": x.kim, "end": x.end, "claimed": x.claimed, "gifts": x.gifts })
    });
    let r = r.map(|x| TrialReset { cleared: x.cleared });
    done(
        &a,
        &actor,
        "player.trial_reset",
        Some(format!("character:{id}")),
        detail,
        r,
    )
    .await
}
