//! Thêm đồ thẳng vào túi; xoá, khoá, mở khoá đồ trong túi hay đang mặc (`docs/rules/admin.md#túi-đồ`).
//! Sửa thẳng nhân vật nên theo luật [sửa người đang online](../../../docs/rules/admin.md#sửa-người-đang-online);
//! mỗi lệnh ghi lịch sử thao tác; thêm, xoá ghi cả lịch sử đồ (nguồn `admin`).

use axum::extract::State;
use axum::Extension;
use serde::{Deserialize, Serialize};
use utoipa::ToSchema;

use game_core::admin::AdminError;
use game_core::data::Catalog;
use game_core::items::{self, Grant};
use game_core::model::{Player, Term, DAYS_MAX};

use super::actions::{done, update_offline, update_offline_unlogged, QTY_MAX};
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, PathArg};
use super::view::{bag_out, worn_out, ItemOut};
use super::Admin;

/// Hệ hợp lệ của trang bị: 0 không hệ, 1 Hỏa, 2 Lôi, 4 Thủy.
const ELEMENTS: [u8; 4] = [0, 1, 2, 4];
/// Phẩm chất cao nhất (3 Sử Thi).
const QUALITY_MAX: u8 = 3;

fn yes() -> bool {
    true
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct GiveReq {
    /// Mã vật phẩm (`GET /items`).
    item: u32,
    /// 1–999; nhiều hơn một chồng thì sang ô khác.
    qty: u16,
    /// Khoá (không bán, không giao dịch được); mặc định có.
    #[serde(default = "yes")]
    locked: bool,
    /// Cường hoá 0–16 (vũ khí 0–20), chỉ trang bị. Bảo thạch rời: cấp 1–`smith.gem.max_level` (0 là cấp 1).
    #[serde(default)]
    plus: u8,
    /// 0 không hệ, 1 Hỏa, 2 Lôi, 4 Thủy; chỉ trang bị.
    #[serde(default)]
    element: u8,
    /// 0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi; chỉ trang bị.
    #[serde(default)]
    quality: u8,
    /// Cải trang: dùng được bấy nhiêu ngày từ lần mặc đầu; 0 là vĩnh viễn.
    #[serde(default)]
    days: u16,
    /// Đang online thì đẩy ra rồi thêm (không có thì 409).
    #[serde(default)]
    kick: bool,
}

#[derive(Serialize, ToSchema)]
pub(crate) struct Given {
    /// Các ô túi đã đổi, sau khi thêm.
    slots: Vec<ItemOut>,
    /// Ô trống còn lại.
    free: usize,
    kicked: bool,
}

/// Kiểm phần không cần đọc nhân vật; trả các món cần thêm (trang bị bốc chỉ số được: mỗi cái một mã bốc riêng).
pub(crate) fn check_give(
    cat: &Catalog,
    r: &GiveReq,
    rng: &mut game_core::rng::Rng,
) -> Result<Vec<Grant>, ApiError> {
    let Some(def) = cat.item(r.item) else {
        return Err(ApiError::invalid(AdminError::NoItem { id: r.item.into() }));
    };
    if r.qty == 0 || r.qty > QTY_MAX {
        return Err(ApiError::invalid(AdminError::QtyRange {
            max: QTY_MAX.into(),
        }));
    }
    let gear = def.equip.is_some();
    // Bảo thạch rời để cấp ở `plus` (docs/rules/smith.md#bảo-thạch); không tặng được món có sẵn lỗ, sao.
    let gem = cat.smith.gem();
    if gem.kind_of(r.item).is_some() {
        if r.plus > gem.max_level || r.element > 0 || r.quality > 0 {
            return Err(ApiError::invalid(AdminError::GemLevel {
                max: gem.max_level.into(),
            }));
        }
    } else if !gear && (r.plus > 0 || r.element > 0 || r.quality > 0) {
        return Err(ApiError::invalid(AdminError::NotGearNoStats {
            item: def.name.clone(),
        }));
    }
    if r.plus > 0 && game_core::smith::is_pet(cat, r.item) {
        return Err(ApiError::invalid(AdminError::PetPlus {
            item: def.name.clone(),
        }));
    }
    if game_core::items::is_costume(cat, r.item) {
        let max = game_core::smith::item_plus_cap(cat, def, u16::MAX);
        if r.plus > max {
            return Err(ApiError::invalid(AdminError::CostumePlus {
                item: def.name.clone(),
                max: max.into(),
            }));
        }
    }
    check_days(cat, r.item, r.days)?;
    let plus_max = match &def.equip {
        Some(e) => game_core::smith::slot_plus_max(e.slot),
        None if gem.kind_of(r.item).is_some() => gem.max_level,
        None => 0,
    };
    if r.plus > plus_max {
        return Err(ApiError::invalid(AdminError::PlusRange {
            max: plus_max.into(),
        }));
    }
    if !ELEMENTS.contains(&r.element) {
        return Err(ApiError::invalid(AdminError::BagElement));
    }
    if r.quality > QUALITY_MAX {
        return Err(ApiError::invalid(AdminError::BagQuality));
    }
    let one = Grant {
        item_id: r.item,
        qty: r.qty,
        locked: r.locked,
        plus: r.plus,
        element: r.element,
        quality: r.quality,
        roll: 0,
        term: Term::days(r.days),
        gems: Default::default(),
    };
    if game_core::gear::rollable(cat, r.item) {
        return Ok((0..r.qty)
            .map(|_| Grant {
                qty: 1,
                roll: game_core::gear::roll_for(cat, r.item, r.element, rng),
                ..one
            })
            .collect());
    }
    Ok(vec![one])
}

/// Hạn dùng `days` ngày chỉ đặt được cho cải trang (0 là vĩnh viễn).
pub(crate) fn check_days(cat: &Catalog, item: u32, days: u16) -> Result<(), ApiError> {
    if days > 0 && !game_core::costume::can_expire(cat, item) {
        return Err(ApiError::invalid(AdminError::NoTerm {
            item: cat.item_name(item),
        }));
    }
    if days > DAYS_MAX {
        return Err(ApiError::invalid(AdminError::TermDays {
            max: DAYS_MAX.into(),
        }));
    }
    Ok(())
}

/// Thêm cả hay không gì; túi không đủ ô thì 409.
pub(crate) fn apply_give(
    cat: &Catalog,
    p: &mut Player,
    grants: &[Grant],
) -> Result<Vec<u8>, ApiError> {
    let before = p.bag.clone();
    if !items::give(cat, p, grants) {
        let cap = items::capacity(&p.character);
        return Err(ApiError::conflict(AdminError::BagNoRoom {
            free: items::free_slots(&p.bag, cap) as u64,
        }));
    }
    Ok(items::changed_slots(&before, &p.bag)
        .into_iter()
        .map(|(slot, _)| slot)
        .collect())
}

/// Thêm đồ thẳng vào túi (khi offline, hay `kick: true` để đẩy ra rồi thêm).
#[utoipa::path(post, path = "/players/{id}/items", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    request_body = GiveReq,
    responses(
        (status = 200, body = ApiResponse<Given>),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
        (status = 409, description = "Đang online mà không có kick, hay túi không đủ ô", body = ApiErrorBody),
    ))]
pub(crate) async fn give(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<i64>,
    Body(req): Body<GiveReq>,
) -> ApiResult<Given> {
    let r = async {
        let cat = a.shared.cat();
        let mut rng = game_core::rng::Rng::new(super::actions::seed());
        let grants = check_give(&cat, &req, &mut rng)?;
        let ((slots, free), kicked) = update_offline(&a, id, req.kick, |p| {
            let changed = apply_give(&cat, p, &grants)?;
            let slots = p
                .bag
                .iter()
                .filter(|b| changed.contains(&b.slot))
                .map(|b| bag_out(&cat, b))
                .collect::<Vec<_>>();
            let free = items::free_slots(&p.bag, items::capacity(&p.character));
            Ok((slots, free))
        })
        .await?;
        Ok(Given {
            slots,
            free,
            kicked,
        })
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "player.items.add",
        Some(format!("character:{id}")),
        request,
        r,
    )
    .await
}

/// Chỗ của món cần xoá, khoá hay mở khoá.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "lowercase")]
pub(crate) enum Place {
    /// Ô túi (từ 0).
    Bag,
    /// Ô trang bị đang mặc.
    Worn,
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct RemoveReq {
    place: Place,
    slot: u8,
    /// Số lượng bỏ đi (ô túi); không có là cả ô. Đồ đang mặc luôn bỏ cả món.
    #[serde(default)]
    qty: Option<u16>,
    /// Mã vật phẩm đang thấy ở ô đó: khác thì 409 (túi đã đổi từ lúc xem).
    item: u32,
    #[serde(default)]
    kick: bool,
}

#[derive(Serialize, ToSchema)]
pub(crate) struct Removed {
    /// Món đã bỏ (số lượng là phần đã bỏ).
    removed: ItemOut,
    /// Số còn lại trong ô (0 là ô trống).
    left: u16,
    kicked: bool,
}

pub(crate) fn apply_remove(
    cat: &Catalog,
    p: &mut Player,
    r: &RemoveReq,
) -> Result<(ItemOut, u16), ApiError> {
    let gone = || ApiError::conflict(AdminError::SlotChanged);
    match r.place {
        Place::Bag => {
            let i = p.bag.iter().position(|b| b.slot == r.slot).ok_or_else(|| {
                ApiError::not_found(AdminError::BagSlotEmpty {
                    slot: u64::from(r.slot) + 1,
                })
            })?;
            let b = p.bag[i];
            if b.item_id != r.item {
                return Err(gone());
            }
            let qty = r.qty.unwrap_or(b.qty);
            if qty == 0 || qty > b.qty {
                return Err(ApiError::invalid(AdminError::RemoveQty {
                    qty: b.qty.into(),
                }));
            }
            let left = b.qty - qty;
            if left == 0 {
                p.bag.remove(i);
            } else {
                p.bag[i].qty = left;
            }
            Ok((bag_out(cat, &game_core::model::BagItem { qty, ..b }), left))
        }
        Place::Worn => {
            let i = p
                .equipment
                .iter()
                .position(|e| e.slot == r.slot)
                .ok_or_else(|| {
                    ApiError::not_found(AdminError::EquipSlotEmpty {
                        slot: r.slot.into(),
                    })
                })?;
            let e = p.equipment[i];
            if e.item_id != r.item {
                return Err(gone());
            }
            if r.qty.is_some_and(|q| q != 1) {
                return Err(ApiError::invalid(AdminError::EquipWhole));
            }
            p.equipment.remove(i);
            // Bỏ đồ cộng HP tối đa thì HP không vượt mức mới.
            game_core::stats::clamp(cat, p);
            Ok((worn_out(cat, &e), 0))
        }
    }
}

/// Xoá một món (hay bớt số lượng) trong túi, hay bỏ món đang mặc (khi offline, hay `kick: true`).
#[utoipa::path(post, path = "/players/{id}/items/remove", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    request_body = RemoveReq,
    responses(
        (status = 200, body = ApiResponse<Removed>),
        (status = 404, description = "Không có nhân vật, hay ô trống", body = ApiErrorBody),
        (status = 409, description = "Đang online mà không có kick, hay ô đã đổi", body = ApiErrorBody),
    ))]
pub(crate) async fn remove(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<i64>,
    Body(req): Body<RemoveReq>,
) -> ApiResult<Removed> {
    let r = async {
        let cat = a.shared.cat();
        let ((removed, left), kicked) =
            update_offline(&a, id, req.kick, |p| apply_remove(&cat, p, &req)).await?;
        Ok(Removed {
            removed,
            left,
            kicked,
        })
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "player.items.remove",
        Some(format!("character:{id}")),
        request,
        r,
    )
    .await
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct LockReq {
    place: Place,
    slot: u8,
    /// Mã vật phẩm đang thấy ở ô đó: khác thì 409 (túi đã đổi từ lúc xem).
    item: u32,
    /// `true` khoá giao dịch, `false` mở khoá; món đã đúng như vậy rồi thì 409. Cải trang đang đếm hạn hay đã hết hạn
    /// không mở khoá được (400).
    locked: bool,
    #[serde(default)]
    kick: bool,
}

#[derive(Serialize, ToSchema)]
pub(crate) struct LockChanged {
    /// Món sau khi đổi (ô túi: cả chồng).
    item: ItemOut,
    kicked: bool,
}

/// Chỉ đổi cờ khoá của món; chỉ số, cường hoá, độ bền, hạn dùng giữ nguyên.
pub(crate) fn apply_lock(cat: &Catalog, p: &mut Player, r: &LockReq) -> Result<ItemOut, ApiError> {
    let gone = || ApiError::conflict(AdminError::SlotChanged);
    // Món đang đếm hạn không bán lại được (docs/rules/items.md#hạn-cải-trang): Chợ trời, thư không hiện hạn còn lại.
    let may_unlock = |term: Term| match term {
        Term::Until(_) | Term::Ended if !r.locked => {
            Err(ApiError::invalid(AdminError::TermKeepsLock {
                item: cat.item_name(r.item),
            }))
        }
        _ => Ok(()),
    };
    match r.place {
        Place::Bag => {
            let b = p.bag.iter_mut().find(|b| b.slot == r.slot).ok_or_else(|| {
                ApiError::not_found(AdminError::BagSlotEmpty {
                    slot: u64::from(r.slot) + 1,
                })
            })?;
            if b.item_id != r.item || b.locked == r.locked {
                return Err(gone());
            }
            may_unlock(b.term)?;
            b.locked = r.locked;
            Ok(bag_out(cat, b))
        }
        Place::Worn => {
            let e = p
                .equipment
                .iter_mut()
                .find(|e| e.slot == r.slot)
                .ok_or_else(|| {
                    ApiError::not_found(AdminError::EquipSlotEmpty {
                        slot: r.slot.into(),
                    })
                })?;
            if e.item_id != r.item || e.locked == r.locked {
                return Err(gone());
            }
            may_unlock(e.term)?;
            e.locked = r.locked;
            Ok(worn_out(cat, e))
        }
    }
}

/// Khoá hay mở khoá giao dịch một món trong túi (cả ô) hay đang mặc (khi offline, hay `kick: true`).
#[utoipa::path(post, path = "/players/{id}/items/lock", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    request_body = LockReq,
    responses(
        (status = 200, body = ApiResponse<LockChanged>),
        (status = 404, description = "Không có nhân vật, hay ô trống", body = ApiErrorBody),
        (status = 409, description = "Đang online mà không có kick, ô đã đổi, hay món đã đúng cờ khoá đó", body = ApiErrorBody),
    ))]
pub(crate) async fn lock(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<i64>,
    Body(req): Body<LockReq>,
) -> ApiResult<LockChanged> {
    let r = async {
        let cat = a.shared.cat();
        let (item, kicked) =
            update_offline_unlogged(&a, id, req.kick, |p| apply_lock(&cat, p, &req)).await?;
        Ok(LockChanged { item, kicked })
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "player.items.lock",
        Some(format!("character:{id}")),
        request,
        r,
    )
    .await
}
