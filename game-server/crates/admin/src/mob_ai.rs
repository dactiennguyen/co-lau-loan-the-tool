//! Độ khôn quái (docs/rules/admin.md#độ-khôn-quái): đổi qua lại giữa bộ trọng số chọn nước và một số % cho màn Độ khôn
//! quái và ô độ khôn riêng của màn Quái. Chỉ tính, không lưu; lưu bằng `PUT /config/mob_ai` hay `PUT /config/mobs`.
//! JSON không có số vô hạn hay NaN nên trọng số đọc được luôn hữu hạn.

use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::ToSchema;

use game_core::admin::AdminError;
use game_core::match3::{self, AiWeights};

use super::api::{ApiErrorBody, ApiResponse};
use super::error::{ApiError, ApiResult, Body};

/// Số bộ trọng số tối đa mỗi lần hỏi độ khôn.
const WEIGHTS_MAX: usize = 64;

#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct SmartnessReq {
    /// Các bộ trọng số (dạng `ai` của `[[ai_tier]]`: `piece`, `cascade`, `extra_turn`, `first_found`), tối đa 64.
    #[schema(value_type = Vec<Object>)]
    weights: Vec<AiWeights>,
}

/// Độ khôn từng bộ, cùng thứ tự: % 0–100, một số lẻ.
#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct SmartnessOut {
    smart: Vec<f64>,
}

#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct WeightsReq {
    /// Bộ đang có: giữ tính cách của nó, chỉ nhân lên hay nhỏ lại. Toàn 0 thì không có tính cách: trả lại y nguyên.
    #[schema(value_type = Object)]
    base: AiWeights,
    /// Độ khôn muốn có, % 0–100.
    smart: f64,
}

/// Bộ trọng số mới và độ khôn thật của nó (có khi thấp hơn số xin nếu bộ gốc không lên được tới đó).
#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct WeightsOut {
    #[schema(value_type = Object)]
    ai: AiWeights,
    smart: f64,
}

fn pct(x: f64) -> f64 {
    (x * 1000.0).round() / 10.0
}

fn range(field: &str, min: u64, max: u64) -> ApiError {
    ApiError::invalid(AdminError::StatRange {
        field: field.to_string(),
        min,
        max,
    })
}

/// Độ khôn (% 0–100) của từng bộ trọng số: 0% chọn bừa, 100% luôn chọn nước điểm cao nhất (đo như quái game gốc,
/// `match3::smartness`).
#[utoipa::path(post, path = "/config/mob-ai/smartness", tag = "Cấu hình", request_body = SmartnessReq,
    responses(
        (status = 200, body = ApiResponse<SmartnessOut>),
        (status = 400, description = "Không có bộ nào hay quá 64 bộ", body = ApiErrorBody),
    ))]
pub(crate) async fn smartness(Body(req): Body<SmartnessReq>) -> ApiResult<SmartnessOut> {
    if req.weights.is_empty() || req.weights.len() > WEIGHTS_MAX {
        return Err(range("weights", 1, WEIGHTS_MAX as u64));
    }
    let smart = tokio::task::spawn_blocking(move || {
        req.weights
            .iter()
            .map(|w| pct(match3::smartness(w)))
            .collect()
    })
    .await
    .map_err(ApiError::server)?;
    Ok(Json(SmartnessOut { smart }))
}

/// Bộ trọng số cùng tính cách với `base` có độ khôn gần `smart` nhất (cho thanh kéo %).
#[utoipa::path(post, path = "/config/mob-ai/weights", tag = "Cấu hình", request_body = WeightsReq,
    responses(
        (status = 200, body = ApiResponse<WeightsOut>),
        (status = 400, description = "Độ khôn ngoài 0–100", body = ApiErrorBody),
    ))]
pub(crate) async fn weights(Body(req): Body<WeightsReq>) -> ApiResult<WeightsOut> {
    if !(0.0..=100.0).contains(&req.smart) {
        return Err(range("smart", 0, 100));
    }
    let out = tokio::task::spawn_blocking(move || {
        let ai = match3::with_smartness(&req.base, req.smart / 100.0);
        let smart = pct(match3::smartness(&ai));
        WeightsOut { ai, smart }
    })
    .await
    .map_err(ApiError::server)?;
    Ok(Json(out))
}
