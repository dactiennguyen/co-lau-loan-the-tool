//! Màn Cửa hàng (`docs/rules/admin.md#cửa-hàng`): danh sách NPC để gắn cửa hàng. Sửa thì đi qua
//! `PUT /config/shops` và `PUT /config/luong_exchange` (`config.rs`); tên, giá mua lại của món ở `GET /items?ids=`.

use axum::extract::State;
use axum::Json;
use serde::Serialize;
use utoipa::ToSchema;

use super::api::ApiResponse;
use super::Admin;

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct NpcOut {
    pub id: u32,
    pub name: String,
    pub map: u16,
    pub map_name: String,
    /// Số cửa hàng đang chạy của NPC này.
    pub shops: usize,
}

/// Mọi NPC (để chọn khi thêm cửa hàng), kèm số cửa hàng đang có.
#[utoipa::path(get, path = "/config/shops/npcs", tag = "Cấu hình",
    responses((status = 200, body = ApiResponse<Vec<NpcOut>>)))]
pub(crate) async fn npcs(State(a): State<Admin>) -> Json<Vec<NpcOut>> {
    let cat = a.shared.cat();
    Json(
        cat.npcs
            .iter()
            .map(|n| NpcOut {
                id: n.id,
                name: n.name.clone(),
                map: n.map,
                map_name: cat.map_name(n.map),
                shops: cat.shops.iter().filter(|s| s.npc == n.id).count(),
            })
            .collect(),
    )
}
