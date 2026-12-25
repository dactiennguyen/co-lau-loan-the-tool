//! Lô mã quà tặng dùng một lần (`docs/rules/giftcode.md#lô-mã`, `docs/rules/admin.md#lô-mã-quà-tặng`): tạo hàng loạt
//! mã ngẫu nhiên cùng một phần quà, xem mã đã dùng, xuất danh sách, ngừng lô.

use std::collections::HashSet;

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::perms::Perm;
use game_core::admin::{AdminError, AdminText};
use game_core::giftcode::{self as gc, GiftCode, GiftItem};
use game_storage::{BatchCode, GiftBatch};

use super::actions::{done, seed};
use super::api::{ApiErrorBody, ApiResponse, Page, PageQ};
use super::auth::{Actor, Caller};
use super::error::{ApiError, ApiResult, Body, ErrorCode, PathArg, QueryArg};
use super::Admin;

pub const NAME_MAX: usize = 100;
/// Độ dài phần ngẫu nhiên mặc định: 31¹⁰ mã, đoán mò không ra.
pub const LENGTH_DEFAULT: usize = 10;
/// Số lần sinh lại phần mã bị trùng.
const TRIES: usize = 5;

/// Phần quà của lô: như một mã dùng chung (snake_case như `[[gift_code]]`), không có `code`, `max_uses`.
#[derive(Debug, Clone, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct TemplateIn {
    title: String,
    #[serde(default)]
    body: String,
    #[serde(default)]
    xu: u64,
    #[serde(default)]
    kim: u64,
    /// `[mã vật phẩm, số lượng]` là món khoá, `[mã, số lượng, false]` là món không khoá.
    #[serde(default)]
    #[schema(value_type = Vec<Vec<serde_json::Value>>)]
    items: Vec<GiftItem>,
    /// Lúc bắt đầu, `yyyy-MM-dd HH:mm` giờ Việt Nam (hay `yyyy-MM-dd`: từ 00:00); trống là dùng được ngay.
    #[serde(default)]
    from: Option<String>,
    /// Lúc kết thúc, `yyyy-MM-dd HH:mm` (hay `yyyy-MM-dd`: hết ngày đó); trống là vĩnh viễn.
    #[serde(default)]
    until: Option<String>,
    #[serde(default)]
    min_level: u16,
    /// Chỉ các nhân vật này dùng được; trống là mọi người.
    #[serde(default)]
    characters: Vec<i64>,
    /// Tài khoản đánh dấu clone không dùng được mã của lô.
    #[serde(default)]
    no_clone: bool,
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct CreateReq {
    /// Tên để quản lý (người chơi không thấy), 1–100 ký tự.
    #[schema(example = "Phát ở fanpage Tết 2027")]
    name: String,
    /// Tiền tố của mọi mã trong lô: 0–12 ký tự A–Z 0–9 - (gửi chữ thường thì đổi thành hoa).
    #[serde(default)]
    #[schema(example = "TET-")]
    prefix: String,
    /// Số ký tự ngẫu nhiên sau tiền tố, 6–20 (mặc định 10).
    #[serde(default)]
    length: Option<usize>,
    /// Số mã, 1–10.000.
    count: u32,
    /// Mỗi nhân vật chỉ dùng một mã của lô (mặc định có); không thì dùng được nhiều mã, mỗi mã một lần.
    #[serde(default = "yes")]
    per_character: bool,
    template: TemplateIn,
}

fn yes() -> bool {
    true
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct BatchOut {
    id: i64,
    name: String,
    prefix: String,
    per_character: bool,
    disabled: bool,
    created_by: String,
    created_at: u64,
    total: u64,
    used: u64,
    template: TemplateIn,
}

fn batch_out(b: GiftBatch) -> BatchOut {
    let t = b.template;
    BatchOut {
        id: b.id,
        name: b.name,
        prefix: t.code,
        per_character: b.per_character,
        disabled: b.disabled,
        created_by: b.created_by,
        created_at: b.created_at,
        total: b.total,
        used: b.used,
        template: TemplateIn {
            title: t.title,
            body: t.body,
            xu: t.xu,
            kim: t.kim,
            items: t.items,
            from: t.from,
            until: t.until,
            min_level: t.min_level,
            characters: t.characters,
            no_clone: t.no_clone,
        },
    }
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct CodeOut {
    code: String,
    used_by: Option<i64>,
    used_name: Option<String>,
    used_at: Option<u64>,
}

fn code_out(c: BatchCode) -> CodeOut {
    CodeOut {
        code: c.code,
        used_by: c.used_by,
        used_name: c.used_name,
        used_at: c.used_at,
    }
}

/// Chuỗi trống là không đặt.
fn blank(s: Option<String>) -> Option<String> {
    s.map(|d| d.trim().to_string()).filter(|d| !d.is_empty())
}

/// Kiểm request; trả lô (chưa có mã) và độ dài phần ngẫu nhiên.
pub(crate) fn check_create(
    cat: &game_core::data::Catalog,
    r: &CreateReq,
) -> Result<(GiftCode, usize), ApiError> {
    let name = r.name.trim();
    if name.is_empty() || name.chars().count() > NAME_MAX {
        return Err(ApiError::invalid(AdminError::BatchName {
            max: NAME_MAX as u64,
        }));
    }
    let prefix = gc::normalize(&r.prefix);
    let length = r.length.unwrap_or(LENGTH_DEFAULT);
    if let Some(p) = gc::batch_shape_problem(&prefix, length) {
        return Err(ApiError::text(ErrorCode::Invalid, p));
    }
    if r.count == 0 || r.count > gc::BATCH_MAX {
        return Err(ApiError::invalid(AdminError::BatchCount {
            max: gc::BATCH_MAX as u64,
        }));
    }
    let t = r.template.clone();
    let g = GiftCode {
        code: prefix,
        title: t.title.trim().to_string(),
        body: t.body.trim().to_string(),
        xu: t.xu,
        kim: t.kim,
        items: t.items,
        until: blank(t.until),
        min_level: t.min_level,
        from: blank(t.from),
        max_uses: 0,
        characters: t.characters,
        no_clone: t.no_clone,
    };
    let mut problems = Vec::new();
    gc::gift_problems(cat, &game_i18n::vi(&AdminText::Batch), &g, &mut problems);
    if !problems.is_empty() {
        return Err(ApiError::text(
            ErrorCode::ConfigInvalid,
            problems.join("; "),
        ));
    }
    Ok((g, length))
}

/// Mọi lô mã, mới trước.
#[utoipa::path(get, path = "/gift-batches", tag = "Thư và thông báo",
    responses((status = 200, body = ApiResponse<Vec<BatchOut>>)))]
pub(crate) async fn list(State(a): State<Admin>) -> ApiResult<Vec<BatchOut>> {
    let rows = a.shared.store.gift_batches().await?;
    Ok(Json(rows.into_iter().map(batch_out).collect()))
}

/// Tạo lô: sinh `count` mã ngẫu nhiên không trùng mã nào đã có (cả mã dùng chung).
#[utoipa::path(post, path = "/gift-batches", tag = "Thư và thông báo", request_body = CreateReq,
    responses(
        (status = 200, body = ApiResponse<BatchOut>),
        (status = 400, description = "Request sai", body = ApiErrorBody),
    ))]
pub(crate) async fn create(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<CreateReq>,
) -> ApiResult<BatchOut> {
    let r = async {
        let cat = a.shared.cat();
        let (template, length) = check_create(&cat, &req)?;
        let shared: HashSet<&str> = cat.gift_codes.iter().map(|g| g.code.as_str()).collect();
        let prefix = template.code.clone();
        let batch = a
            .shared
            .store
            .gift_batch_insert(GiftBatch {
                id: 0,
                name: req.name.trim().to_string(),
                template,
                per_character: req.per_character,
                disabled: false,
                created_by: actor.0.clone(),
                created_at: a.now(),
                total: 0,
                used: 0,
            })
            .await?;
        let mut rng = game_core::rng::Rng::new(seed());
        let mut made = 0usize;
        for _ in 0..TRIES {
            let need = req.count as usize - made;
            if need == 0 {
                break;
            }
            let mut fresh = HashSet::with_capacity(need);
            while fresh.len() < need {
                let c = gc::random_code(&prefix, length, &mut rng);
                if !shared.contains(c.as_str()) {
                    fresh.insert(c);
                }
            }
            made += a
                .shared
                .store
                .gift_batch_add_codes(batch.id, fresh.into_iter().collect())
                .await?
                .len();
        }
        let b = a
            .shared
            .store
            .gift_batch(batch.id)
            .await?
            .ok_or_else(|| ApiError::not_found(AdminError::BatchGone))?;
        if (b.total as usize) < req.count as usize {
            return Err(ApiError::conflict(AdminError::BatchShort {
                count: b.total,
                id: b.id,
            }));
        }
        Ok(batch_out(b))
    }
    .await;
    let target = r.as_ref().ok().map(|b| format!("gift_batch:{}", b.id));
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(&a, &actor, "gift_batch.create", target, request, r).await
}

async fn find(a: &Admin, id: i64) -> Result<GiftBatch, ApiError> {
    a.shared
        .store
        .gift_batch(id)
        .await?
        .ok_or_else(|| ApiError::not_found(AdminError::NoBatch { id }))
}

/// Một lô.
#[utoipa::path(get, path = "/gift-batches/{id}", tag = "Thư và thông báo",
    params(("id" = i64, Path, description = "Mã lô")),
    responses(
        (status = 200, body = ApiResponse<BatchOut>),
        (status = 404, description = "Không có lô", body = ApiErrorBody),
    ))]
pub(crate) async fn get(State(a): State<Admin>, PathArg(id): PathArg<i64>) -> ApiResult<BatchOut> {
    Ok(Json(batch_out(find(&a, id).await?)))
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct EditReq {
    /// Ngừng lô: mã chưa dùng nhận "Mã đã ngừng sử dụng". Mở lại được.
    disabled: bool,
}

/// Ngừng hay mở lại một lô.
#[utoipa::path(patch, path = "/gift-batches/{id}", tag = "Thư và thông báo",
    params(("id" = i64, Path, description = "Mã lô")),
    request_body = EditReq,
    responses(
        (status = 200, body = ApiResponse<BatchOut>),
        (status = 404, description = "Không có lô", body = ApiErrorBody),
    ))]
pub(crate) async fn edit(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    PathArg(id): PathArg<i64>,
    Body(req): Body<EditReq>,
) -> ApiResult<BatchOut> {
    let r = async {
        // Mở lại lô làm mã chưa dùng nhận quà được lại: Tặng đồ/tiền; ngừng lô thì không cần. Bị từ chối cũng vào
        // lịch sử thao tác.
        if !req.disabled {
            caller.require(Perm::Gift)?;
        }
        let b = a
            .shared
            .store
            .gift_batch_set_disabled(id, req.disabled)
            .await?
            .ok_or_else(|| ApiError::not_found(AdminError::NoBatch { id }))?;
        Ok(batch_out(b))
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "gift_batch.edit",
        Some(format!("gift_batch:{id}")),
        request,
        r,
    )
    .await
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct TimeReq {
    /// Lúc bắt đầu, như `template.from`; không gửi, `null` hay trống là dùng được ngay.
    #[serde(default)]
    #[schema(example = "2026-12-14 20:00")]
    from: Option<String>,
    /// Lúc kết thúc, như `template.until`; không gửi, `null` hay trống là vĩnh viễn.
    #[serde(default)]
    #[schema(example = "2026-12-31 23:59")]
    until: Option<String>,
}

/// Đổi lúc bắt đầu, kết thúc của một lô; mã, quà và người đã nhận giữ nguyên.
#[utoipa::path(put, path = "/gift-batches/{id}/time", tag = "Thư và thông báo",
    params(("id" = i64, Path, description = "Mã lô")),
    request_body = TimeReq,
    responses(
        (status = 200, body = ApiResponse<BatchOut>),
        (status = 400, description = "Sai dạng, hay bắt đầu không trước kết thúc", body = ApiErrorBody),
        (status = 404, description = "Không có lô", body = ApiErrorBody),
    ))]
pub(crate) async fn set_time(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<i64>,
    Body(req): Body<TimeReq>,
) -> ApiResult<BatchOut> {
    let req = TimeReq {
        from: blank(req.from),
        until: blank(req.until),
    };
    let mut request = serde_json::to_value(&req).unwrap_or_default();
    let r = async {
        let mut problems = Vec::new();
        gc::time_problems(
            &game_i18n::vi(&AdminText::Batch),
            req.from.as_deref(),
            req.until.as_deref(),
            &mut problems,
        );
        if !problems.is_empty() {
            return Err(ApiError::text(
                ErrorCode::ConfigInvalid,
                problems.join("; "),
            ));
        }
        // Lịch sử thao tác giữ cả giờ cũ.
        let old = find(&a, id).await?.template;
        request["before"] = serde_json::json!({ "from": old.from, "until": old.until });
        let b = a
            .shared
            .store
            .gift_batch_set_time(id, req.from, req.until)
            .await?
            .ok_or_else(|| ApiError::not_found(AdminError::NoBatch { id }))?;
        Ok(batch_out(b))
    }
    .await;
    done(
        &a,
        &actor,
        "gift_batch.time",
        Some(format!("gift_batch:{id}")),
        request,
        r,
    )
    .await
}

#[derive(Debug, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct CodesQ {
    /// `true` chỉ mã đã dùng, `false` chỉ mã chưa dùng; bỏ trống là cả hai.
    used: Option<bool>,
    limit: Option<usize>,
    offset: Option<usize>,
}

/// Mã của lô theo thứ tự chữ, kèm người đã dùng.
#[utoipa::path(get, path = "/gift-batches/{id}/codes", tag = "Thư và thông báo",
    params(("id" = i64, Path, description = "Mã lô"), CodesQ),
    responses(
        (status = 200, body = ApiResponse<Page<CodeOut>>),
        (status = 404, description = "Không có lô", body = ApiErrorBody),
    ))]
pub(crate) async fn codes(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
    QueryArg(q): QueryArg<CodesQ>,
) -> ApiResult<Page<CodeOut>> {
    find(&a, id).await?;
    let pq = PageQ {
        limit: q.limit,
        offset: q.offset,
    };
    let (limit, offset) = (pq.limit(200), pq.offset());
    let (rows, total) = a
        .shared
        .store
        .gift_batch_codes(id, q.used, limit, offset)
        .await?;
    Ok(Json(Page {
        items: rows.into_iter().map(code_out).collect(),
        total,
        limit,
        offset,
    }))
}

#[derive(Debug, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct ExportQ {
    /// Như `/codes`; thường là `false` (mã còn phát được).
    used: Option<bool>,
}

#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct Exported {
    codes: Vec<String>,
}

/// Cả danh sách mã của lô (để tải về rồi phát).
#[utoipa::path(get, path = "/gift-batches/{id}/export", tag = "Thư và thông báo",
    params(("id" = i64, Path, description = "Mã lô"), ExportQ),
    responses(
        (status = 200, body = ApiResponse<Exported>),
        (status = 404, description = "Không có lô", body = ApiErrorBody),
    ))]
pub(crate) async fn export(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
    QueryArg(q): QueryArg<ExportQ>,
) -> ApiResult<Exported> {
    find(&a, id).await?;
    let (rows, _) = a
        .shared
        .store
        .gift_batch_codes(id, q.used, gc::BATCH_MAX as usize, 0)
        .await?;
    Ok(Json(Exported {
        codes: rows.into_iter().map(|c| c.code).collect(),
    }))
}
