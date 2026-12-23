//! Màn Đồ rơi (`docs/rules/admin.md#đồ-rơi`): quái kèm đồ rơi đang chạy và mặc định, kỳ vọng mỗi trận thắng của
//! bản đang chạy so với bản nháp. Sửa thì đi qua `PUT /config/{drop_bands|mob_drops|drop_quality}` (`config.rs`).

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use serde_json::{json, Value};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::AdminError;
use game_core::data::Catalog;
use game_core::ground::{self, Expect, Rates};
use game_core::tuning::{self, Patch};

use super::api::{ApiErrorBody, ApiResponse};
use super::error::{ApiError, ApiResult, Body, ErrorCode, QueryArg};
use super::Admin;

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MobDropOut {
    pub item: u32,
    pub name: String,
    pub qty: u16,
    pub chance: f64,
    /// Phần 0..1 số lần ra mà món không khóa giao dịch (0 là luôn khóa; tiền luôn 0).
    pub unlocked: f64,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MobDropsOut {
    pub id: u32,
    pub name: String,
    pub level: u16,
    pub boss: bool,
    /// Đồ rơi riêng đang chạy.
    pub drops: Vec<MobDropOut>,
    /// Đồ rơi riêng trong `world.toml`.
    pub default_drops: Vec<MobDropOut>,
    pub overridden: bool,
    /// Rớt đúng một món của `drops`, bốc theo trọng số `chance` (world.toml `drop_one`, không sửa ở admin); không
    /// bốc bảng nhóm cấp.
    pub drop_one: bool,
    /// Quái `drop_one`: trọng số "không rơi gì" đang chạy (`drop_none`, cùng đơn vị `chance`).
    pub none: f64,
    /// `drop_none` trong `world.toml`.
    pub default_none: f64,
    /// Nhóm cấp quái chứa cấp này (bản đang chạy), `[từ, tới]`.
    pub band: Option<[u16; 2]>,
}

fn drop_rows(cat: &Catalog, d: &[game_core::data::Drop]) -> Vec<MobDropOut> {
    d.iter()
        .map(|x| MobDropOut {
            item: x.item,
            name: super::view::item_name(cat, x.item),
            qty: x.qty,
            chance: x.chance,
            unlocked: x.unlocked,
        })
        .collect()
}

/// Mọi quái kèm đồ rơi riêng (đang chạy và mặc định) và nhóm cấp quái.
#[utoipa::path(get, path = "/config/drops/mobs", tag = "Cấu hình",
    responses((status = 200, body = ApiResponse<Vec<MobDropsOut>>)))]
pub(crate) async fn mobs(State(a): State<Admin>) -> Json<Vec<MobDropsOut>> {
    let (cat, def) = (a.shared.cat(), a.shared.catalog.default_catalog());
    Json(
        cat.mobs
            .iter()
            .map(|m| {
                let dm = def.mob(m.id);
                let d = dm.map(|x| x.drops.as_slice()).unwrap_or(&[]);
                let default_none = dm.map_or(0.0, |x| x.drop_none);
                MobDropsOut {
                    id: m.id,
                    name: m.name.clone(),
                    level: m.level,
                    boss: m.boss,
                    drops: drop_rows(&cat, &m.drops),
                    default_drops: drop_rows(&def, d),
                    overridden: m.drops != d || m.drop_none != default_none,
                    drop_one: m.drop_one,
                    none: m.drop_none,
                    default_none,
                    band: ground::band_of(&cat, m).map(|b| [b.min_level, b.max_level]),
                }
            })
            .collect(),
    )
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct NamedItem {
    pub id: u32,
    pub name: String,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ExpectRowOut {
    /// `mob` (rơi riêng của quái) hay `band` (bảng nhóm cấp quái).
    #[schema(example = "band")]
    pub source: &'static str,
    /// Xác suất dòng này ra mỗi trận thắng (đã nhân % tỉ lệ rơi của sự kiện).
    pub chance: f64,
    /// Món có thể ra, mỗi món cùng xác suất.
    pub items: Vec<NamedItem>,
    /// Dòng "trang bị cấp L" tự theo bảng vật phẩm (`gear_level` của dòng rơi): `items` là trang bị thường cấp đó lúc tính.
    #[serde(skip_serializing_if = "Option::is_none")]
    pub gear_level: Option<u16>,
    pub min: u32,
    pub max: u32,
    /// Số lượng trung bình khi ra (Xu khóa đã nhân % sự kiện).
    pub avg_qty: f64,
    pub quality: u8,
    /// Phần món (không tính tiền) của dòng ra không khóa giao dịch.
    pub unlocked: f64,
    /// Nhóm của rương thứ mấy (từ 0) của nhóm cấp: các dòng cùng rương loại trừ nhau (mỗi rương tối đa một món).
    #[serde(skip_serializing_if = "Option::is_none")]
    pub chest: Option<u8>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ExpectOut {
    /// Nhóm cấp quái dùng, `[từ, tới]`.
    pub band: Option<[u16; 2]>,
    pub rows: Vec<ExpectRowOut>,
    /// Xu khóa trung bình mỗi trận thắng.
    pub xu_khoa: f64,
    pub xu: f64,
    /// Số món (không tính tiền) trung bình mỗi trận.
    pub items: f64,
    /// Xác suất có ít nhất một món (không tính tiền).
    pub any_item: f64,
    /// Xác suất trận thắng không rơi gì cả, kể cả tiền.
    pub nothing: f64,
    /// Quái `drop_one`: xác suất ra dòng "không rơi gì" (`drop_none`); quái khác 0.
    pub none: f64,
    /// Số món không khóa giao dịch trung bình mỗi trận (không tính tiền).
    pub unlocked_items: f64,
    /// Số trang bị trung bình mỗi trận theo phẩm chất (Thường, Hiếm, Quý, Sử Thi).
    pub gear_by_quality: [f64; 4],
}

fn expect_out(cat: &Catalog, e: Expect) -> ExpectOut {
    ExpectOut {
        band: e.band.map(|(a, b)| [a, b]),
        rows: e
            .rows
            .into_iter()
            .map(|r| ExpectRowOut {
                source: r.source,
                chance: r.chance,
                items: r
                    .items
                    .iter()
                    .map(|&id| NamedItem {
                        id,
                        name: super::view::item_name(cat, id),
                    })
                    .collect(),
                gear_level: r.gear_level,
                min: r.min,
                max: r.max,
                avg_qty: r.avg_qty,
                quality: r.quality,
                unlocked: r.unlocked,
                chest: r.chest,
            })
            .collect(),
        xu_khoa: e.xu_khoa,
        xu: e.xu,
        items: e.items,
        any_item: e.any_item,
        nothing: e.nothing,
        none: e.none,
        unlocked_items: e.unlocked_items,
        gear_by_quality: e.gear_by_quality,
    }
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RatesOut {
    pub xu_khoa_percent: u32,
    pub drop_percent: u32,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PreviewOut {
    pub mob: u32,
    pub name: String,
    pub level: u16,
    /// Hệ số sự kiện đang chạy, đã tính vào kỳ vọng.
    pub rates: RatesOut,
    /// `[battle] reward_max_gap`: người chơi cao hơn quái quá số cấp này thì trận thắng không rơi gì (kỳ vọng chỉ tính
    /// trận được rơi đồ; boss thế giới cũng không rơi).
    pub reward_max_gap: u16,
    pub current: ExpectOut,
    /// Kỳ vọng với bản nháp (khi gửi `draft`).
    pub draft: Option<ExpectOut>,
}

#[derive(Debug, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct PreviewQ {
    /// Mã quái.
    mob: u32,
}

/// Bản nháp: mục nào có thì thay mục đó của bản đang chạy (cùng dạng `PUT /config/{key}`).
#[derive(Debug, Default, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct DropsDraft {
    #[schema(value_type = Option<Object>)]
    drop_bands: Option<Value>,
    #[schema(value_type = Option<Object>)]
    mob_drops: Option<Value>,
    #[schema(value_type = Option<Object>)]
    drop_quality: Option<Value>,
    /// Luyện Ngục (bảng rơi riêng, % bảng cấp): cho xem trước quái Luyện Ngục.
    #[schema(value_type = Option<Object>)]
    luyen_nguc: Option<Value>,
}

#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct PreviewReq {
    mob: u32,
    #[serde(default)]
    draft: Option<DropsDraft>,
}

/// Bản đang chạy thay các mục của bản nháp; lỗi thì 400 kèm `problems`.
fn draft_catalog(a: &Admin, d: &DropsDraft) -> Result<Catalog, ApiError> {
    let (cat, def) = (a.shared.cat(), a.shared.catalog.default_catalog());
    let mut next = (*cat).clone();
    let mut problems = Vec::new();
    for (key, v) in [
        (tuning::DROP_BANDS, &d.drop_bands),
        (tuning::MOB_DROPS, &d.mob_drops),
        (tuning::DROP_QUALITY, &d.drop_quality),
        (tuning::LUYEN_NGUC, &d.luyen_nguc),
    ] {
        let Some(v) = v else { continue };
        match Patch::from_json(key, v)
            .and_then(|p| tuning::patched(&next, &def, &p).map_err(|e| e.join("; ")))
        {
            Ok(n) => next = n,
            Err(e) => problems.push(format!("{key}: {e}")),
        }
    }
    if !problems.is_empty() {
        return Err(ApiError::new(
            ErrorCode::ConfigInvalid,
            &AdminError::DraftProblems {
                first: problems[0].clone(),
            },
        )
        .with_details(json!({ "problems": problems })));
    }
    Ok(next)
}

fn preview_of(a: &Admin, mob: u32, draft: Option<&DropsDraft>) -> Result<PreviewOut, ApiError> {
    let cat = a.shared.cat();
    let Some(m) = cat.mob(mob) else {
        return Err(ApiError::not_found(AdminError::NoMob { id: mob.into() }));
    };
    let rates: Rates = a.shared.events.rates();
    let current = expect_out(&cat, ground::expect(&cat, m, rates));
    let draft = match draft {
        None => None,
        Some(d) => {
            let next = draft_catalog(a, d)?;
            let m = next.mob(mob).cloned().unwrap_or_else(|| m.clone());
            Some(expect_out(&next, ground::expect(&next, &m, rates)))
        }
    };
    Ok(PreviewOut {
        mob,
        name: m.name.clone(),
        level: m.level,
        rates: RatesOut {
            xu_khoa_percent: rates.xu_khoa_percent,
            drop_percent: rates.drop_percent,
        },
        reward_max_gap: cat.battle.reward_max_gap,
        current,
        draft,
    })
}

/// Kỳ vọng mỗi trận thắng một quái với bản đang chạy (đã tính sự kiện đang chạy).
#[utoipa::path(get, path = "/config/drops/preview", tag = "Cấu hình", params(PreviewQ),
    responses(
        (status = 200, body = ApiResponse<PreviewOut>),
        (status = 404, description = "Không có quái", body = ApiErrorBody),
    ))]
pub(crate) async fn preview(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<PreviewQ>,
) -> ApiResult<PreviewOut> {
    preview_of(&a, q.mob, None).map(Json)
}

/// Như `GET`, thêm cột kỳ vọng với bản nháp (chưa lưu).
#[utoipa::path(post, path = "/config/drops/preview", tag = "Cấu hình", request_body = PreviewReq,
    responses(
        (status = 200, body = ApiResponse<PreviewOut>),
        (status = 400, description = "Bản nháp có lỗi; `details.problems`", body = ApiErrorBody),
        (status = 404, description = "Không có quái", body = ApiErrorBody),
    ))]
pub(crate) async fn preview_draft(
    State(a): State<Admin>,
    Body(req): Body<PreviewReq>,
) -> ApiResult<PreviewOut> {
    preview_of(&a, req.mob, Some(&req.draft.unwrap_or_default())).map(Json)
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct CurvePoint {
    /// Xu khóa trung bình mỗi trận thắng.
    pub xu_khoa: f64,
    /// Số món (không tính tiền) trung bình mỗi trận thắng.
    pub items: f64,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct CurveRow {
    pub mob: u32,
    pub name: String,
    pub level: u16,
    pub current: CurvePoint,
    pub draft: Option<CurvePoint>,
}

#[derive(Debug, Default, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct CurveReq {
    #[serde(default)]
    draft: Option<DropsDraft>,
}

/// Kỳ vọng mỗi trận thắng của mọi quái thường (không kể boss) theo cấp, bản đang chạy và bản nháp (biểu đồ của màn
/// Đồ rơi). Đã tính sự kiện đang chạy.
#[utoipa::path(post, path = "/config/drops/curve", tag = "Cấu hình", request_body = CurveReq,
    responses(
        (status = 200, body = ApiResponse<Vec<CurveRow>>),
        (status = 400, description = "Bản nháp có lỗi", body = ApiErrorBody),
    ))]
pub(crate) async fn curve(
    State(a): State<Admin>,
    Body(req): Body<CurveReq>,
) -> ApiResult<Vec<CurveRow>> {
    let cat = a.shared.cat();
    let next = req
        .draft
        .as_ref()
        .map(|d| draft_catalog(&a, d))
        .transpose()?;
    let rates = a.shared.events.rates();
    let point = |c: &Catalog, m: &game_core::data::MobDef| {
        let e = ground::expect(c, m, rates);
        CurvePoint {
            xu_khoa: e.xu_khoa,
            items: e.items,
        }
    };
    let mut rows: Vec<CurveRow> = cat
        .mobs
        .iter()
        .filter(|m| !m.boss)
        .map(|m| CurveRow {
            mob: m.id,
            name: m.name.clone(),
            level: m.level,
            current: point(&cat, m),
            draft: next.as_ref().and_then(|n| n.mob(m.id).map(|x| point(n, x))),
        })
        .collect();
    rows.sort_by_key(|r| (r.level, r.mob));
    Ok(Json(rows))
}
