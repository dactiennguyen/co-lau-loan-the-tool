//! Boss bản đồ máu chung (`docs/rules/admin.md#boss-bản-đồ`, luật ở `docs/rules/boss.md#boss-bản-đồ`): xem cấu hình
//! và trạng thái sống từng con, sửa một boss (lưu như mục cấu hình `map_bosses`), cho con đang chờ ra ngay.
//! Cả bảng thì sửa qua `/config/map_bosses` (lịch sử, về mặc định, quay lại bản cũ).

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Deserializer, Serialize};
use serde_json::{json, Value};
use utoipa::ToSchema;

use game_core::admin::AdminError;
use game_core::boss::MapBossDef;
use game_core::tuning::{self, Patch};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::config::{self, ApplyOut, DryRunQ, Next};
use super::error::{ApiError, ApiResult, Body, ErrorCode, PathArg, QueryArg};
use super::Admin;

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct LiveOut {
    pub zone: u8,
    pub hp: u32,
    pub max_hp: u32,
    /// Số người đang đánh con này.
    pub fighters: u16,
    /// Chỗ đứng của lần xuất hiện này.
    pub x: u16,
    pub y: u16,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MapBossOut {
    pub spawn: u32,
    pub name: String,
    pub mob: u32,
    pub level: u16,
    pub map: u16,
    pub map_name: String,
    /// Cấu hình đang chạy (như `[[map_boss]]`).
    pub enabled: bool,
    pub zones: Vec<u8>,
    /// 0 là mọi khu của `zones`.
    pub count: u8,
    /// `null` là máu của quái (`defaultHp`).
    pub hp: Option<u32>,
    /// `null` là thời gian ra của spawn (`defaultRespawnSecs`).
    pub respawn_secs: Option<u32>,
    pub default_hp: u32,
    pub default_respawn_secs: u32,
    /// Số con sống cùng lúc theo cấu hình (đã tính `count = 0`).
    pub wanted: u16,
    /// Dòng này khác `world.toml` (hay không có trong `world.toml`).
    pub overridden: bool,
    /// Các con đang đứng, theo khu.
    pub live: Vec<LiveOut>,
    /// Số con đã chết đang chờ ra lại.
    pub pending: u16,
    /// Lúc con kế tiếp ra (ms Unix).
    pub next_spawn: Option<u64>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MapBossesOut {
    /// Phiên bản của mục `map_bosses` (gửi lại khi sửa; 0 khi chưa sửa lần nào).
    pub version: u64,
    /// Bảng đang chạy khác `world.toml`.
    pub overridden: bool,
    pub bosses: Vec<MapBossOut>,
}

fn rows(a: &Admin) -> Vec<MapBossOut> {
    let cat = a.shared.cat();
    let def = a.shared.catalog.default_catalog();
    let live = a.shared.map_bosses.lock().unwrap();
    cat.map_bosses
        .iter()
        .map(|b| {
            let (name, map, map_name) = game_server::admin_support::boss_names(&cat, b.spawn);
            let sp = cat.spawn(b.spawn);
            let mob = sp.and_then(|s| cat.mob(s.mob));
            MapBossOut {
                spawn: b.spawn,
                name,
                mob: mob.map_or(0, |m| m.id),
                level: mob.map_or(0, |m| m.level),
                map,
                map_name,
                enabled: b.enabled,
                zones: b.zones.clone(),
                count: b.count,
                hp: b.hp,
                respawn_secs: b.respawn_secs,
                default_hp: mob.map_or(1, |m| m.hp.max(1)),
                default_respawn_secs: sp.map_or(60, |s| s.respawn_secs),
                wanted: b.count() as u16,
                overridden: def.map_boss(b.spawn) != Some(b),
                live: live
                    .zones_of(b.spawn)
                    .into_iter()
                    .filter_map(|zone| {
                        let i = live.alive(b.spawn, zone)?;
                        Some(LiveOut {
                            zone,
                            hp: i.hp,
                            max_hp: i.max_hp,
                            fighters: i.fighters.len().min(u16::MAX as usize) as u16,
                            x: i.x,
                            y: i.y,
                        })
                    })
                    .collect(),
                pending: live.pending(b.spawn).min(u16::MAX as usize) as u16,
                next_spawn: live.next_spawn(b.spawn),
            }
        })
        .collect()
}

/// Mọi boss bản đồ: cấu hình, khu đang có con, máu, người đang đánh, lúc con kế tiếp ra.
#[utoipa::path(get, path = "/map-bosses", tag = "Boss và sự kiện", operation_id = "map_bosses_list",
    responses((status = 200, body = ApiResponse<MapBossesOut>)))]
pub(crate) async fn list(State(a): State<Admin>) -> ApiResult<MapBossesOut> {
    let version = a
        .shared
        .store
        .config_latest()
        .await?
        .into_iter()
        .find(|v| v.key == tuning::MAP_BOSSES)
        .map_or(0, |v| v.id);
    let (cat, def) = (a.shared.cat(), a.shared.catalog.default_catalog());
    Ok(Json(MapBossesOut {
        version,
        overridden: cat.map_bosses != def.map_bosses,
        bosses: rows(&a),
    }))
}

/// Trường có mặt với giá trị `null` là `Some(None)` (về mặc định); thiếu trường là `None` (giữ nguyên).
fn present<'de, D: Deserializer<'de>, T: Deserialize<'de>>(
    d: D,
) -> Result<Option<Option<T>>, D::Error> {
    Option::<T>::deserialize(d).map(Some)
}

/// Các trường được đổi của một boss (ghi vào lịch sử thao tác).
#[derive(Debug, Clone, Default, Serialize)]
#[serde(rename_all = "camelCase")]
struct MapBossPatch {
    #[serde(skip_serializing_if = "Option::is_none")]
    enabled: Option<bool>,
    #[serde(skip_serializing_if = "Option::is_none")]
    zones: Option<Vec<u8>>,
    #[serde(skip_serializing_if = "Option::is_none")]
    count: Option<u8>,
    #[serde(skip_serializing_if = "Option::is_none")]
    hp: Option<Option<u32>>,
    #[serde(skip_serializing_if = "Option::is_none")]
    respawn_secs: Option<Option<u32>>,
}

impl MapBossPatch {
    fn is_empty(&self) -> bool {
        self.enabled.is_none()
            && self.zones.is_none()
            && self.count.is_none()
            && self.hp.is_none()
            && self.respawn_secs.is_none()
    }

    fn apply_to(&self, b: &mut MapBossDef) {
        if let Some(v) = self.enabled {
            b.enabled = v;
        }
        if let Some(v) = &self.zones {
            b.zones = v.clone();
        }
        if let Some(v) = self.count {
            b.count = v;
        }
        if let Some(v) = self.hp {
            b.hp = v;
        }
        if let Some(v) = self.respawn_secs {
            b.respawn_secs = v;
        }
    }
}

/// Chỉ gửi trường muốn đổi.
#[derive(Debug, Deserialize, ToSchema)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub(crate) struct EditReq {
    /// Tắt: không con nào xuất hiện, các con đang đứng biến mất (vẫn là boss bản đồ).
    enabled: Option<bool>,
    /// Khu được xuất hiện (0–99, không trùng).
    zones: Option<Vec<u8>>,
    /// Số con cùng lúc; 0 là mọi khu của `zones`.
    count: Option<u8>,
    /// Máu chung mỗi con; `null` là máu của quái.
    #[serde(default, deserialize_with = "present")]
    #[schema(value_type = Option<u32>, nullable)]
    hp: Option<Option<u32>>,
    /// Giây từ lúc một con chết tới lúc con mới ra (1 – 604800); `null` là của spawn.
    #[serde(default, deserialize_with = "present")]
    #[schema(value_type = Option<u32>, nullable)]
    respawn_secs: Option<Option<u32>>,
    /// `version` của `GET /map-bosses`; khác bản mới nhất thì 409. Bỏ trống thì không kiểm (vẫn không ghi đè lần sửa
    /// khác vì đọc bảng đang chạy trong khoá).
    version: Option<u64>,
    /// Ghi chú cho lịch sử cấu hình.
    #[serde(default)]
    note: String,
}

/// Đổi một boss (lưu thành phiên bản mới của mục `map_bosses`, có hiệu lực ngay). `dryRun=true` chỉ kiểm và trả khác biệt.
#[utoipa::path(patch, path = "/map-bosses/{spawn}", tag = "Boss và sự kiện", operation_id = "map_boss_edit",
    params(("spawn" = u32, Path, description = "Mã spawn của boss (`GET /map-bosses`)"), DryRunQ),
    request_body = EditReq,
    responses(
        (status = 200, body = ApiResponse<ApplyOut>),
        (status = 400, description = "Không qua kiểm tra (khu ≥ 100, count > số khu…); `details.problems`", body = ApiErrorBody),
        (status = 404, description = "Spawn không phải boss bản đồ", body = ApiErrorBody),
        (status = 409, description = "Có người vừa sửa (version cũ)", body = ApiErrorBody),
    ))]
pub(crate) async fn edit(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(spawn): PathArg<u32>,
    QueryArg(q): QueryArg<DryRunQ>,
    Body(req): Body<EditReq>,
) -> ApiResult<ApplyOut> {
    if a.shared.cat().map_boss(spawn).is_none() {
        return Err(ApiError::not_found(AdminError::NotMapBoss {
            spawn: spawn.into(),
        }));
    }
    let patch = MapBossPatch {
        enabled: req.enabled,
        zones: req.zones.clone(),
        count: req.count,
        hp: req.hp,
        respawn_secs: req.respawn_secs,
    };
    if patch.is_empty() {
        return Err(ApiError::invalid(AdminError::NothingToChange));
    }
    let detail = json!({ "spawn": spawn, "set": patch });
    let next = Next::Edit(Box::new(move |cat| {
        let mut list = cat.map_bosses.clone();
        let Some(b) = list.iter_mut().find(|b| b.spawn == spawn) else {
            return Err(ApiError::new(
                ErrorCode::StaleVersion,
                &AdminError::MapBossRemoved {
                    spawn: spawn.into(),
                },
            ));
        };
        patch.apply_to(b);
        Ok(Patch::MapBosses(list).to_json())
    }));
    config::apply(
        &a,
        &actor,
        tuning::MAP_BOSSES,
        next,
        req.version,
        &req.note,
        q.dry_run,
        "map_boss.edit",
        Some(detail),
    )
    .await
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct RespawnOut {
    /// Spawn vừa có con mới (boss lang thang: có thể khác spawn được bấm).
    spawn: u32,
    /// Khu vừa có con mới.
    zones: Vec<u8>,
}

/// Cho các con đã chết đang chờ ra ngay (ở khu còn trống của `zones`), báo cả server như lúc tới giờ.
#[utoipa::path(post, path = "/map-bosses/{spawn}/respawn", tag = "Boss và sự kiện", operation_id = "map_boss_respawn",
    params(("spawn" = u32, Path, description = "Mã spawn của boss (`GET /map-bosses`)")),
    responses(
        (status = 200, body = ApiResponse<RespawnOut>),
        (status = 404, description = "Spawn không phải boss bản đồ", body = ApiErrorBody),
        (status = 409, description = "Boss đang tắt, hay đủ con rồi (không con nào chờ)", body = ApiErrorBody),
    ))]
pub(crate) async fn respawn(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(spawn): PathArg<u32>,
) -> ApiResult<RespawnOut> {
    let r = (|| {
        let cat = a.shared.cat();
        let Some(def) = cat.map_boss(spawn) else {
            return Err(ApiError::not_found(AdminError::NotMapBoss {
                spawn: spawn.into(),
            }));
        };
        if !def.enabled {
            return Err(ApiError::conflict(AdminError::BossDisabled));
        }
        let before = {
            let mut m = a.shared.map_bosses.lock().unwrap();
            if m.respawn_now(spawn) == 0 {
                return Err(ApiError::conflict(AdminError::BossFull));
            }
            m.live_in_group(spawn)
        };
        game_server::admin_support::map_boss_refresh(&a.shared);
        // So con sống trước và sau (không dựa vào thay đổi `refresh` trả: đồng hồ 0,5 s có thể đồng bộ xen vào trước).
        // Boss lang thang có thể ra ở spawn khác trong nhóm: trả spawn nơi nó ra.
        let fresh: Vec<(u32, u8)> = a
            .shared
            .map_bosses
            .lock()
            .unwrap()
            .live_in_group(spawn)
            .into_iter()
            .filter(|c| !before.contains(c))
            .collect();
        let spawn = fresh.first().map_or(spawn, |c| c.0);
        let zones = fresh.iter().filter(|c| c.0 == spawn).map(|c| c.1).collect();
        Ok(RespawnOut { spawn, zones })
    })();
    done(
        &a,
        &actor,
        "map_boss.respawn",
        Some(format!("spawn:{spawn}")),
        Value::Object(Default::default()),
        r,
    )
    .await
}
