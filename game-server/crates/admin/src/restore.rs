//! Hoàn đồ từ lịch sử (docs/rules/admin.md#hoàn-đồ): từ một dòng mất đồ của "Nhận, mất đồ" hay một dòng thất bại của
//! "Đập, mở", gửi lại đúng món, tiền đã mất bằng thư Hệ Thống (người online nhận MailNew ngay, offline nhận lúc vào
//! game; nhận vào túi theo luật hòm thư). Mỗi dòng hoàn được một lần (bảng `restores`, khoá thư
//! `restore:<source>:<id>`); lần thứ hai 409.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;
use utoipa::ToSchema;

use game_core::admin::perms::Perm;
use game_core::admin::restore::{self, Plan, RestoreSource};
use game_core::admin::{AdminError, AdminText};
use game_core::data::Catalog;
use game_core::history::ActionResult;
use game_core::mail::{MailText, NewMail};
use game_storage::RestoreRecord;

use super::actions::{done, REASON_MAX};
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::{Actor, Caller};
use super::error::{ApiError, ApiResult, Body, PathArg};
use super::Admin;

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct RestoreReq {
    /// `item` (dòng "Nhận, mất đồ") hay `action` (dòng "Đập, mở").
    #[schema(example = "action")]
    source: String,
    /// Mã dòng (`id` của dòng trong lịch sử).
    row_id: u64,
    /// 1–200 ký tự, ghi vào thư và lịch sử thao tác; thử trước không cần.
    #[serde(default)]
    #[schema(example = "Lỗi server lúc nâng cấp")]
    reason: String,
    /// Dòng "Đập, mở": hoàn cả tiền đã trả.
    #[serde(default)]
    refund_cost: bool,
    /// Chỉ xem sẽ gửi gì, không gửi, không ghi lịch sử.
    #[serde(default)]
    dry_run: bool,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RestoreItemOut {
    pub item: u32,
    pub name: String,
    pub qty: u16,
    pub plus: u8,
    pub quality: u8,
    pub element: u8,
    pub roll: u64,
    pub locked: bool,
    pub durability: u32,
    /// Hạn dùng (cải trang): 0 vĩnh viễn, −1 đã hết hạn, 1–65535 số ngày chưa bắt đầu đếm, lớn hơn là ms Unix hết hạn.
    pub term: i64,
    /// Số lỗ, số sao, các lỗ đã khảm của món hoàn (như `ItemOut`).
    pub holes: u8,
    pub stars: u8,
    pub gems: Vec<super::view::GemOut>,
}

/// Món tụt cấp còn trong túi hay đang mặc (cùng mã, mã bốc, cấp + sau): thư không đổi món đó; muốn bỏ thì xoá ở tab
/// Túi đồ.
#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct StillHeld {
    /// `bag`, `stash` hay `worn`.
    pub place: &'static str,
    pub slot: u8,
    pub plus: u8,
}

/// Đã hoàn: ai, lúc nào, lý do, thư nào.
#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RestoredOut {
    pub at: u64,
    pub actor: String,
    pub reason: String,
    pub mail_id: Option<u64>,
}

impl RestoredOut {
    pub fn of(r: &RestoreRecord) -> Self {
        Self {
            at: r.at,
            actor: r.actor.clone(),
            reason: r.reason.clone(),
            mail_id: r.mail_id,
        }
    }
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RestoreOut {
    pub source: &'static str,
    pub row_id: u64,
    pub character_id: i64,
    pub dry_run: bool,
    pub items: Vec<RestoreItemOut>,
    pub xu: u64,
    pub kim: u64,
    pub refund_cost: bool,
    /// Có đủ hệ, cờ khoá như lúc mất (dòng ghi trước migration 0046 thì không: hoàn không hệ, khoá).
    pub exact: bool,
    pub still_held: Option<StillHeld>,
    /// Thư đã gửi (null khi thử trước).
    pub mail_id: Option<u64>,
    /// Người chơi đang online, đã nhận MailNew.
    pub online: bool,
}

fn items_out(cat: &Catalog, p: &Plan) -> Vec<RestoreItemOut> {
    p.items
        .iter()
        .map(|i| RestoreItemOut {
            item: i.item_id,
            name: super::view::item_name(cat, i.item_id),
            qty: i.qty,
            plus: i.plus,
            quality: i.quality,
            element: i.element,
            roll: i.roll,
            locked: i.locked,
            durability: i.durability,
            term: i.term.code(),
            holes: i.gems.holes,
            stars: i.gems.stars,
            gems: super::view::gems_out(cat, &i.gems),
        })
        .collect()
}

/// Các lần hoàn của những dòng `ids` (bảng lịch sử hiện "đã hoàn").
pub(crate) async fn restored(
    a: &Admin,
    source: RestoreSource,
    ids: &[u64],
) -> Result<Vec<RestoreRecord>, ApiError> {
    Ok(a.shared.store.restores_of(source, ids).await?)
}

fn already(r: &RestoreRecord) -> ApiError {
    ApiError::conflict(AdminError::RestoreDone {
        at: game_server::accounts::vn_time(r.at),
        actor: r.actor.clone(),
    })
}

/// Hoàn đồ đã mất từ một dòng lịch sử, bằng thư (`dryRun` chỉ xem trước).
#[utoipa::path(post, path = "/players/{id}/restore", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    request_body = RestoreReq,
    responses(
        (status = 200, body = ApiResponse<RestoreOut>),
        (status = 400, description = "source lạ, thiếu lý do, dòng là nhận đồ hay việc thành công, quá 20 món", body = ApiErrorBody),
        (status = 404, description = "Không có nhân vật, hay dòng không phải của nhân vật này", body = ApiErrorBody),
        (status = 409, description = "Dòng đã hoàn rồi", body = ApiErrorBody),
    ))]
pub(crate) async fn restore(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    PathArg(id): PathArg<i64>,
    Body(req): Body<RestoreReq>,
) -> ApiResult<RestoreOut> {
    // Hoàn thật gửi thư có món, tiền: Tặng đồ/tiền; xem trước thì không cần. Bị từ chối cũng vào lịch sử thao tác.
    let r = match (req.dry_run, caller.require(Perm::Gift)) {
        (false, Err(e)) => Err(e),
        _ => run(&a, &actor, id, &req).await,
    };
    if req.dry_run {
        return r.map(Json);
    }
    let request = json!({
        "source": req.source, "rowId": req.row_id, "reason": req.reason.trim(), "refundCost": req.refund_cost,
    });
    done(
        &a,
        &actor,
        "player.restore",
        Some(format!("character:{id}")),
        request,
        r,
    )
    .await
}

async fn run(a: &Admin, actor: &Actor, id: i64, req: &RestoreReq) -> Result<RestoreOut, ApiError> {
    let source = RestoreSource::from_code(req.source.trim()).ok_or_else(|| {
        ApiError::invalid(AdminError::RestoreSource {
            value: req.source.clone(),
        })
    })?;
    let reason = req.reason.trim();
    if !req.dry_run && reason.is_empty() {
        return Err(ApiError::invalid(AdminError::NeedRestoreReason));
    }
    if reason.chars().count() > REASON_MAX {
        return Err(ApiError::invalid(AdminError::ReasonTooLong {
            max: REASON_MAX as u64,
        }));
    }
    let (_, player) = a
        .shared
        .store
        .player(id)
        .await?
        .ok_or_else(|| ApiError::not_found(AdminError::NoCharacter { id }))?;
    let cat = a.shared.cat();
    let row_id = req.row_id;
    let (plan, lost_at, still_held) = match source {
        RestoreSource::Item => {
            let row = a
                .shared
                .store
                .item_log_row(row_id)
                .await?
                .filter(|r| r.character_id == id)
                .ok_or_else(|| ApiError::not_found(AdminError::NoItemRow { id: row_id }))?;
            restore::check_item_source(&row.source).map_err(ApiError::invalid)?;
            let lost = restore::Lost {
                item: row.item_id,
                qty: 0,
                plus: row.plus,
                quality: row.quality,
                roll: row.roll,
                element: row.element,
                locked: row.locked,
                term: row.term,
                gems: row.gems,
            };
            let plan = restore::from_item(&cat, row.qty, lost).map_err(ApiError::invalid)?;
            (plan, row.at, None)
        }
        RestoreSource::Action => {
            let row = a
                .shared
                .store
                .action_log_row(row_id)
                .await?
                .filter(|r| r.character_id == id)
                .ok_or_else(|| ApiError::not_found(AdminError::NoActionRow { id: row_id }))?;
            let act = &row.action;
            let plan =
                restore::from_action(&cat, act, req.refund_cost).map_err(ApiError::invalid)?;
            let held = (act.result == ActionResult::Downgraded)
                .then(|| {
                    let same = |item: u32, roll: u64, plus: u8| {
                        item == act.item && roll == act.item_roll && plus == act.plus_after
                    };
                    player
                        .bag
                        .iter()
                        .find(|b| same(b.item_id, b.roll, b.plus))
                        .map(|b| StillHeld {
                            place: "bag",
                            slot: b.slot,
                            plus: b.plus,
                        })
                        .or_else(|| {
                            player
                                .stash
                                .iter()
                                .find(|b| same(b.item_id, b.roll, b.plus))
                                .map(|b| StillHeld {
                                    place: "stash",
                                    slot: b.slot,
                                    plus: b.plus,
                                })
                        })
                        .or_else(|| {
                            player
                                .equipment
                                .iter()
                                .find(|e| same(e.item_id, e.roll, e.plus))
                                .map(|e| StillHeld {
                                    place: "worn",
                                    slot: e.slot,
                                    plus: e.plus,
                                })
                        })
                })
                .flatten();
            (plan, row.at, held)
        }
    };
    if let Some(r) = restored(a, source, &[row_id]).await?.first() {
        return Err(already(r));
    }
    let mut out = RestoreOut {
        source: source.code(),
        row_id,
        character_id: id,
        dry_run: req.dry_run,
        items: items_out(&cat, &plan),
        xu: plan.xu,
        kim: plan.kim,
        refund_cost: req.refund_cost && source == RestoreSource::Action,
        exact: plan.exact,
        still_held,
        mail_id: None,
        online: false,
    };
    if req.dry_run {
        return Ok(out);
    }
    let mail = NewMail {
        xu: plan.xu,
        kim: plan.kim,
        items: plan.items.clone(),
        ..NewMail::system(
            game_i18n::vi(&MailText::Sender),
            game_i18n::vi(&AdminText::RestoreTitle),
            game_i18n::vi(&AdminText::RestoreBody {
                when: game_server::accounts::vn_time(lost_at),
                reason: reason.to_string(),
            }),
        )
    }
    .with_key(source.mail_key(row_id));
    let rec = RestoreRecord {
        source,
        row_id,
        character_id: id,
        at: a.now(),
        actor: actor.0.clone(),
        reason: reason.to_string(),
        mail_id: None,
        sent: json!({
            "items": serde_json::to_value(&out.items).unwrap_or_default(),
            "xu": plan.xu, "kim": plan.kim, "refundCost": out.refund_cost,
        }),
    };
    match a.shared.store.restore_send(rec, mail).await? {
        Some((rec, m)) => {
            out.mail_id = rec.mail_id;
            out.online = a.shared.presence.is_online(id);
            game_server::admin_support::push_mail(&a.shared, id, &m);
            Ok(out)
        }
        // Vừa có người hoàn cùng dòng.
        None => match restored(a, source, &[row_id]).await?.first() {
            Some(r) => Err(already(r)),
            None => Err(ApiError::conflict(AdminError::RestoreNothing)),
        },
    }
}
