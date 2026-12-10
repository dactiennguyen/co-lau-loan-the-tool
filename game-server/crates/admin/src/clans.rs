//! Sứ quân (`docs/rules/admin.md#sứ-quân`, luật ở `docs/rules/clan.md`): danh sách và tìm, chi tiết (thành viên, chức, Quân
//! lương, Thanh thế, cấp, nhật ký, Binh pháp, Tiễu phỉ, kênh sứ quân), sửa cáo thị, đổi tên vi phạm, giải tán ngay, mời
//! thành viên ra, trao chức Chủ soái, chỉnh Thanh thế / quân lương / cấp, xoá lịch sử kênh sứ quân, trả lại lượt Tiễu
//! phỉ / Phỉ tướng tuần này, huỷ giải tán đang chờ, đặt cấp Binh pháp. Đọc sổ sứ quân trong bộ nhớ của server
//! (`admin_support::clan_list`); lệnh ghi qua `admin_support::clan_admin` (ghi database rồi đổi sổ, báo thành viên
//! online), mỗi lệnh một dòng lịch sử thao tác (`clan.notice`, `clan.rename`, `clan.disband`, `clan.kick`, `clan.leader`,
//! `clan.adjust`, `clan.chat_clear`, `clan.raid_refund`, `clan.disband_cancel`, `clan.tactic`, đích `clan:<mã>`).

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::action::GameError;
use game_core::admin::AdminError;
use game_core::clan::{self as gc, Adjust, ChatText, Clan};
use game_core::data::Catalog;
use game_server::admin_support::{clan_admin, clan_get, clan_list, clan_ranking, ClanAdminAct};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse, Page, PageQ};
use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, ErrorCode, PathArg, QueryArg};
use super::Admin;

/// Chữ tìm dài nhất.
const QUERY_MAX: usize = 50;

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ClansQ {
    /// Tên chứa chữ này (không phân biệt hoa thường), hay đúng mã sứ quân.
    #[serde(default)]
    q: String,
    limit: Option<usize>,
    offset: Option<usize>,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ClanRow {
    id: u32,
    name: String,
    /// Cờ 0–7.
    flag: u8,
    level: u8,
    /// Thanh thế.
    prestige: u64,
    /// Quân lương (Xu).
    fund: u64,
    members: usize,
    capacity: usize,
    leader_id: i64,
    leader_name: String,
    /// Đơn xin đang chờ.
    applications: usize,
    created_at: u64,
    /// Lúc giải tán xong (ms), 0 khi không giải tán.
    disband_at: u64,
}

fn row(core: &gc::ClanCore, c: &Clan) -> ClanRow {
    let leader = c.leader();
    ClanRow {
        id: c.id,
        name: c.name.clone(),
        flag: c.flag,
        level: c.level,
        prestige: c.prestige,
        fund: c.fund,
        members: c.members.len(),
        capacity: c.capacity(core),
        leader_id: leader.map_or(0, |m| m.id),
        leader_name: leader.map(|m| m.name.clone()).unwrap_or_default(),
        applications: c.applications.len(),
        created_at: c.created_at,
        disband_at: c.disband_at,
    }
}

/// Danh sách sứ quân (cả đang giải tán), cấp giảm, Thanh thế giảm, mã tăng như danh sách trong game.
#[utoipa::path(get, path = "/clans", tag = "Sứ quân", params(ClansQ),
    responses(
        (status = 200, body = ApiResponse<Page<ClanRow>>),
        (status = 400, description = "Chữ tìm quá dài", body = ApiErrorBody),
    ))]
pub(crate) async fn list(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<ClansQ>,
) -> ApiResult<Page<ClanRow>> {
    let query = q.q.trim().to_lowercase();
    if query.chars().count() > QUERY_MAX {
        return Err(ApiError::invalid(AdminError::SearchTooLong {
            max: QUERY_MAX as u64,
        }));
    }
    let pq = PageQ {
        limit: q.limit,
        offset: q.offset,
    };
    let (limit, offset) = (pq.limit(game_storage::LIST_MAX), pq.offset());
    let by_id: Option<u32> = query.parse().ok();
    let mut found: Vec<Clan> = clan_list(&a.shared)
        .await
        .into_iter()
        .filter(|c| {
            query.is_empty() || Some(c.id) == by_id || c.name.to_lowercase().contains(&query)
        })
        .collect();
    found.sort_by(|x, y| {
        y.level
            .cmp(&x.level)
            .then(y.prestige.cmp(&x.prestige))
            .then(x.id.cmp(&y.id))
    });
    let cat = a.shared.cat();
    Ok(Json(Page {
        total: found.len() as u64,
        items: found
            .iter()
            .skip(offset)
            .take(limit)
            .map(|c| row(&cat.clan_core, c))
            .collect(),
        limit,
        offset,
    }))
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct MemberOut {
    id: i64,
    name: String,
    level: u16,
    /// 0 Quân sĩ, 1 Tinh binh, 2 Thống lĩnh, 3 Quân sư, 4 Chủ soái.
    role: u8,
    role_name: String,
    joined_at: u64,
    merit_week: u32,
    merit_total: u64,
    /// Trận thắng, Điểm năng động tuần này (cột "Bạn góp" của mục tiêu tuần).
    wins_week: u64,
    activity_week: u64,
    /// Quân công còn dùng được ở Quân nhu (tổng − đã tiêu).
    merit_left: u64,
    /// Lượt Tiễu phỉ phá hết tuần này có người này đánh.
    raid_week: u64,
    online: bool,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct TacticOut {
    id: u8,
    name: String,
    level: u8,
    max: u8,
    /// Chữ hiệu ứng của cấp đang có (rỗng ở cấp 0).
    effect: String,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct RaidNowOut {
    /// 0 Tiễu phỉ, 1 Phỉ tướng.
    kind: u8,
    /// Ải đang đánh, từ 1; `stages + 1` là sào huyệt (Phỉ tướng: 1 / 0).
    stage: u8,
    stages: u8,
    /// Quái còn lại và quái của ải đang đánh (Phỉ tướng: khí lực còn / tổng).
    left: u32,
    total: u32,
    started_at: u64,
    ends_at: u64,
    starter: String,
    /// Số người đã đánh ít nhất một trận.
    fighters: usize,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct RaidOut {
    /// Lượt đã khởi binh, còn, tổng tuần này (tổng có Binh pháp).
    started: u8,
    left: u8,
    total: u8,
    /// Lượt phá hết tuần này.
    cleared: u64,
    /// Lượt Phỉ tướng đã khởi binh, còn, tổng tuần này (tổng có Hiệu triệu; 0 khi sứ quân chưa đủ cấp).
    warlord_started: u8,
    warlord_left: u8,
    warlord_total: u8,
    /// Thư thưởng chờ gửi.
    unpaid: usize,
    /// Lượt đang đánh, không có thì `null`.
    current: Option<RaidNowOut>,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ChatOut {
    at: u64,
    /// Mã người nói, 0 là dòng hệ thống.
    from: i64,
    name: String,
    text: String,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ApplicationOut {
    id: i64,
    name: String,
    level: u16,
    at: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct LogOut {
    at: u64,
    text: String,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ClanOut {
    #[serde(flatten)]
    row: ClanRow,
    notice: String,
    /// 0 Tự duyệt, 1 Xét duyệt, 2 Đóng.
    admission: u8,
    min_level: u16,
    level_at: u64,
    /// Thanh thế, Quân lương lên cấp kế (0 ở cấp tối đa); duy trì mỗi tuần.
    prestige_next: u64,
    upgrade_cost: u64,
    upkeep: u64,
    unpaid_weeks: u8,
    /// Hạng ở tab Sứ quân của BXH, 0 ngoài top.
    rank: u32,
    /// Mục tiêu tuần: trận thắng, Điểm năng động cả sứ quân và đã thưởng chưa.
    wins_week: u64,
    goal_done: bool,
    activity_week: u64,
    activity_done: bool,
    /// Thành viên: chức cao trước, quân công tuần giảm (`members` của dòng là số người).
    roster: Vec<MemberOut>,
    /// Đơn xin đang chờ (`applications` của dòng là số đơn).
    pending: Vec<ApplicationOut>,
    /// Mới nhất trước (tối đa 100).
    logs: Vec<LogOut>,
    /// Mọi Binh pháp theo dữ liệu, cấp của sứ quân.
    tactics: Vec<TacticOut>,
    raid: RaidOut,
    /// Kênh sứ quân server giữ (cũ trước, tối đa 30 dòng).
    chat: Vec<ChatOut>,
}

pub(crate) fn tactics(cat: &Catalog, c: &Clan) -> Vec<TacticOut> {
    cat.clan_camp
        .tactics
        .iter()
        .map(|t| {
            // Dữ liệu ít cấp hơn cấp đã nghiên cứu: tính như cấp tối đa (`camp::tactic_bonus`).
            let level = c.tactics.get(&t.id).copied().unwrap_or(0).min(t.max());
            TacticOut {
                id: t.id,
                name: t.name.clone(),
                level,
                max: t.max(),
                effect: level
                    .checked_sub(1)
                    .and_then(|i| t.effects.get(i as usize).cloned())
                    .unwrap_or_default(),
            }
        })
        .collect()
}

fn raid(cat: &Catalog, c: &Clan) -> RaidOut {
    let turns = c.raid_turns(cat);
    RaidOut {
        started: c.raid.started,
        left: turns.left,
        total: turns.total,
        cleared: c.raid.cleared,
        warlord_started: c.raid.warlord_started,
        warlord_left: turns.warlord_left,
        warlord_total: turns.warlord_total,
        unpaid: c.raid.unpaid.len(),
        current: c.raid_running().map(|x| RaidNowOut {
            kind: x.kind.id(),
            stage: x.stage,
            stages: match x.kind {
                gc::RaidKind::Bandits => cat.clan_raid.stage_count(),
                gc::RaidKind::Warlord => 0,
            },
            left: x.left,
            total: x.total,
            started_at: x.started_at,
            ends_at: x.ends_at,
            starter: x.starter.clone(),
            fighters: x.fights.len(),
        }),
    }
}

async fn out(a: &Admin, c: &Clan) -> ClanOut {
    let cat = a.shared.cat();
    let (prestige_next, upgrade_cost) = cat.clan_core.next_level(c.level).unwrap_or((0, 0));
    let rank = clan_ranking(&a.shared)
        .await
        .iter()
        .find(|r| r.id == c.id as i64)
        .map_or(0, |r| r.rank);
    ClanOut {
        row: row(&cat.clan_core, c),
        notice: c.notice.clone(),
        admission: c.admission.id(),
        min_level: c.min_level,
        level_at: c.level_at,
        prestige_next,
        upgrade_cost,
        upkeep: cat.clan_core.upkeep(c.level),
        unpaid_weeks: c.unpaid_weeks,
        rank,
        wins_week: c.wins_week,
        goal_done: c.goal_done,
        activity_week: c.activity_week,
        activity_done: c.activity_done,
        roster: c
            .sorted_members()
            .into_iter()
            .map(|m| MemberOut {
                id: m.id,
                name: m.name.clone(),
                level: m.level,
                role: m.role.id(),
                role_name: game_i18n::vi(&m.role),
                joined_at: m.joined_at,
                merit_week: m.merit_week,
                merit_total: m.merit_total,
                wins_week: m.wins_week,
                activity_week: m.activity_week,
                merit_left: m.merit_total.saturating_sub(m.merit_spent),
                raid_week: m.raid_week,
                online: a.shared.presence.is_online(m.id),
            })
            .collect(),
        pending: c
            .sorted_applications()
            .into_iter()
            .map(|x| ApplicationOut {
                id: x.id,
                name: x.name.clone(),
                level: x.level,
                at: x.at,
            })
            .collect(),
        logs: c
            .logs
            .iter()
            .map(|l| LogOut {
                at: l.at,
                text: game_i18n::vi(&l.line),
            })
            .collect(),
        tactics: tactics(&cat, c),
        raid: raid(&cat, c),
        chat: c
            .chat
            .iter()
            .map(|l| ChatOut {
                at: l.at,
                from: l.from,
                name: l.name.clone(),
                text: match &l.text {
                    ChatText::Said(t) => t.clone(),
                    ChatText::System(say) => game_i18n::vi(say),
                },
            })
            .collect(),
    }
}

async fn find(a: &Admin, id: u32) -> Result<Clan, ApiError> {
    clan_get(&a.shared, id)
        .await
        .ok_or_else(|| ApiError::not_found(AdminError::NoClan { id: id as u64 }))
}

/// Một sứ quân.
#[utoipa::path(get, path = "/clans/{id}", tag = "Sứ quân",
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<ClanOut>),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn get(State(a): State<Admin>, PathArg(id): PathArg<u32>) -> ApiResult<ClanOut> {
    let c = find(&a, id).await?;
    Ok(Json(out(&a, &c).await))
}

/// Làm `act`; luật từ chối (tên trùng, sai luật tên, cáo thị quá dài) là 400 với câu của game.
async fn run(a: &Admin, id: u32, act: ClanAdminAct) -> Result<Option<Clan>, ApiError> {
    find(a, id).await?;
    match clan_admin(&a.shared, id, act).await? {
        Ok(c) => Ok(c),
        Err(GameError::Clan(gc::ClanError::NoSuchClan)) => {
            Err(ApiError::not_found(AdminError::NoClan { id: id as u64 }))
        }
        Err(e) => Err(ApiError::new(ErrorCode::Invalid, &e)),
    }
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct NoticeReq {
    /// Cáo thị mới (rỗng là xoá), tối đa 150 ký tự sau khi bỏ khoảng trắng thừa.
    #[schema(example = "Tối nay 21h đánh Bạch Hổ")]
    notice: String,
}

/// Sửa cáo thị: nhật ký sứ quân "Quản trị sửa cáo thị", kênh sứ quân "Sứ quân có cáo thị mới".
#[utoipa::path(post, path = "/clans/{id}/notice", tag = "Sứ quân", request_body = NoticeReq,
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<ClanOut>),
        (status = 400, description = "Cáo thị quá dài", body = ApiErrorBody),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn notice(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
    Body(req): Body<NoticeReq>,
) -> ApiResult<ClanOut> {
    let r = async {
        let c = run(&a, id, ClanAdminAct::Notice(req.notice.clone())).await?;
        let c = c.ok_or_else(|| ApiError::not_found(AdminError::NoClan { id: id as u64 }))?;
        Ok(out(&a, &c).await)
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "clan.notice",
        Some(format!("clan:{id}")),
        request,
        r,
    )
    .await
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct RenameReq {
    /// Tên mới: luật tên như lúc lập (4–14 chữ hay số, một dấu cách giữa hai từ), không trùng sứ quân khác.
    #[schema(example = "Long Hổ")]
    name: String,
}

/// Đổi tên (tên vi phạm): thẻ trên đầu mọi thành viên đổi theo, nhật ký sứ quân ghi tên cũ và mới.
#[utoipa::path(post, path = "/clans/{id}/rename", tag = "Sứ quân", request_body = RenameReq,
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<ClanOut>),
        (status = 400, description = "Tên sai luật hay đã có", body = ApiErrorBody),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn rename(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
    Body(req): Body<RenameReq>,
) -> ApiResult<ClanOut> {
    let r = async {
        let c = run(&a, id, ClanAdminAct::Rename(req.name.clone())).await?;
        let c = c.ok_or_else(|| ApiError::not_found(AdminError::NoClan { id: id as u64 }))?;
        Ok(out(&a, &c).await)
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "clan.rename",
        Some(format!("clan:{id}")),
        request,
        r,
    )
    .await
}

#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct Disbanded {
    /// Tên sứ quân vừa giải tán.
    name: String,
    /// Số thành viên lúc giải tán.
    members: usize,
}

/// Giải tán ngay (không chờ 24 giờ): thành viên rời sứ quân, không phải chờ để vào sứ quân khác; đơn xin bỏ theo.
#[utoipa::path(post, path = "/clans/{id}/disband", tag = "Sứ quân",
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<Disbanded>),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn disband(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
) -> ApiResult<Disbanded> {
    let r = async {
        let c = find(&a, id).await?;
        run(&a, id, ClanAdminAct::Disband).await?;
        Ok(Disbanded {
            name: c.name,
            members: c.members.len(),
        })
    }
    .await;
    done(
        &a,
        &actor,
        "clan.disband",
        Some(format!("clan:{id}")),
        serde_json::Value::Null,
        r,
    )
    .await
}

/// Lệnh sửa trả chi tiết mới: chạy `act`, ghi lịch sử thao tác `action` với thân `request`.
async fn edit(
    a: &Admin,
    actor: &Actor,
    id: u32,
    action: &str,
    act: Result<ClanAdminAct, ApiError>,
    request: serde_json::Value,
) -> ApiResult<ClanOut> {
    let r = async {
        let c = run(a, id, act?).await?;
        let c = c.ok_or_else(|| ApiError::not_found(AdminError::NoClan { id: id as u64 }))?;
        Ok(out(a, &c).await)
    }
    .await;
    done(a, actor, action, Some(format!("clan:{id}")), request, r).await
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields, rename_all = "camelCase")]
pub(crate) struct MemberReq {
    /// Mã nhân vật (thành viên của sứ quân).
    character_id: i64,
}

/// Mời một thành viên ra (vi phạm, nick bị khoá): không phải chờ để vào sứ quân khác. Chủ soái thì trao chức trước.
#[utoipa::path(post, path = "/clans/{id}/kick", tag = "Sứ quân", request_body = MemberReq,
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<ClanOut>),
        (status = 400, description = "Không ở sứ quân, là Chủ soái", body = ApiErrorBody),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn kick(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
    Body(req): Body<MemberReq>,
) -> ApiResult<ClanOut> {
    let request = serde_json::to_value(&req).unwrap_or_default();
    let act = Ok(ClanAdminAct::Kick(req.character_id));
    edit(&a, &actor, id, "clan.kick", act, request).await
}

/// Trao chức Chủ soái cho một thành viên (Chủ soái bỏ game): không cần ở đủ 3 ngày, Chủ soái cũ về Quân sĩ.
#[utoipa::path(post, path = "/clans/{id}/leader", tag = "Sứ quân", request_body = MemberReq,
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<ClanOut>),
        (status = 400, description = "Không ở sứ quân, đã là Chủ soái", body = ApiErrorBody),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn leader(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
    Body(req): Body<MemberReq>,
) -> ApiResult<ClanOut> {
    let request = serde_json::to_value(&req).unwrap_or_default();
    let act = Ok(ClanAdminAct::Leader(req.character_id));
    edit(&a, &actor, id, "clan.leader", act, request).await
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields, rename_all = "camelCase")]
pub(crate) struct AdjustReq {
    /// Cộng Thanh thế (âm là trừ, không được xuống dưới 0).
    #[serde(default)]
    prestige: i64,
    /// Cộng quân lương (Xu, âm là trừ).
    #[serde(default)]
    fund: i64,
    /// Cấp mới 1–10 (bỏ trống là giữ); phải đủ chỗ cho số người đang có.
    #[serde(default)]
    level: Option<u8>,
    /// Lý do (chỉ ghi vào lịch sử thao tác), tối đa 200 ký tự.
    #[serde(default)]
    note: String,
}

/// Bù hay phạt: cộng Thanh thế, quân lương, đặt cấp. Không trả tiền nâng cấp, không đổi Binh pháp đã nghiên cứu.
#[utoipa::path(post, path = "/clans/{id}/adjust", tag = "Sứ quân", request_body = AdjustReq,
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<ClanOut>),
        (status = 400, description = "Âm, cấp sai, không đủ chỗ, không đổi gì, lý do quá dài", body = ApiErrorBody),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn adjust(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
    Body(req): Body<AdjustReq>,
) -> ApiResult<ClanOut> {
    let request = serde_json::to_value(&req).unwrap_or_default();
    let act = noted(
        &req.note,
        ClanAdminAct::Adjust(Adjust {
            prestige: req.prestige,
            fund: req.fund,
            level: req.level,
        }),
    );
    edit(&a, &actor, id, "clan.adjust", act, request).await
}

/// Xoá lịch sử kênh sứ quân (lời vi phạm): kênh trên máy thành viên đang online xoá ngay, người vào game sau thấy kênh rỗng.
#[utoipa::path(post, path = "/clans/{id}/clear-chat", tag = "Sứ quân",
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<ClanOut>),
        (status = 400, description = "Kênh đang rỗng", body = ApiErrorBody),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn clear_chat(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
) -> ApiResult<ClanOut> {
    let act = Ok(ClanAdminAct::ClearChat);
    edit(
        &a,
        &actor,
        id,
        "clan.chat_clear",
        act,
        serde_json::Value::Null,
    )
    .await
}

/// Loại lượt trả lại.
#[derive(Debug, Clone, Copy, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "snake_case")]
pub(crate) enum RaidKindReq {
    /// Tiễu phỉ.
    Bandits,
    /// Phỉ tướng.
    Warlord,
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields, rename_all = "camelCase")]
pub(crate) struct RefundReq {
    kind: RaidKindReq,
    /// Lý do (chỉ ghi vào lịch sử thao tác), tối đa 200 ký tự.
    #[serde(default)]
    note: String,
}

/// Lý do quá dài thì lỗi, không thì `act`.
fn noted(note: &str, act: ClanAdminAct) -> Result<ClanAdminAct, ApiError> {
    if note.chars().count() > super::config::NOTE_MAX {
        return Err(ApiError::invalid(AdminError::NoteTooLong {
            max: super::config::NOTE_MAX as u64,
        }));
    }
    Ok(act)
}

/// Trả lại một lượt Tiễu phỉ / Phỉ tướng đã khởi binh tuần này (lỗi server làm hỏng lượt): lượt đã khởi binh của tuần
/// giảm 1, nhật ký sứ quân "Quản trị trả lại một lượt …". Lượt đang đánh (nếu có) vẫn đánh tiếp.
#[utoipa::path(post, path = "/clans/{id}/refund-raid", tag = "Sứ quân", request_body = RefundReq,
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<ClanOut>),
        (status = 400, description = "Tuần này chưa khởi binh lượt nào, lý do quá dài", body = ApiErrorBody),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn refund_raid(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
    Body(req): Body<RefundReq>,
) -> ApiResult<ClanOut> {
    let request = serde_json::to_value(&req).unwrap_or_default();
    let kind = match req.kind {
        RaidKindReq::Bandits => gc::RaidKind::Bandits,
        RaidKindReq::Warlord => gc::RaidKind::Warlord,
    };
    let act = noted(&req.note, ClanAdminAct::Refund(kind));
    edit(&a, &actor, id, "clan.raid_refund", act, request).await
}

/// Huỷ giải tán đang chờ (Chủ soái lỡ tay): như Chủ soái bấm huỷ, nhật ký "Quản trị huỷ giải tán sứ quân".
#[utoipa::path(post, path = "/clans/{id}/cancel-disband", tag = "Sứ quân",
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<ClanOut>),
        (status = 400, description = "Sứ quân không đang chờ giải tán", body = ApiErrorBody),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn cancel_disband(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
) -> ApiResult<ClanOut> {
    let act = Ok(ClanAdminAct::CancelDisband);
    edit(
        &a,
        &actor,
        id,
        "clan.disband_cancel",
        act,
        serde_json::Value::Null,
    )
    .await
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields, rename_all = "camelCase")]
pub(crate) struct TacticReq {
    /// Mã Binh pháp (`[clan_camp] tactics`).
    tactic: u8,
    /// Cấp mới, 0 tới cấp tối đa của Binh pháp đó (0 là bỏ).
    level: u8,
    /// Lý do (chỉ ghi vào lịch sử thao tác), tối đa 200 ký tự.
    #[serde(default)]
    note: String,
}

/// Đặt cấp một Binh pháp (bù, phạt, sửa lỗi): không trừ hay trả quân lương, không cần cấp sứ quân; nhật ký "Quản trị đặt
/// … từ cấp … thành cấp …". Uy danh đổi thì thẻ trên đầu thành viên đổi theo.
#[utoipa::path(post, path = "/clans/{id}/tactic", tag = "Sứ quân", request_body = TacticReq,
    params(("id" = u32, Path, description = "Mã sứ quân")),
    responses(
        (status = 200, body = ApiResponse<ClanOut>),
        (status = 400, description = "Không có Binh pháp, cấp quá tối đa, không đổi gì, lý do quá dài", body = ApiErrorBody),
        (status = 404, description = "Không có sứ quân", body = ApiErrorBody),
    ))]
pub(crate) async fn tactic(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u32>,
    Body(req): Body<TacticReq>,
) -> ApiResult<ClanOut> {
    let request = serde_json::to_value(&req).unwrap_or_default();
    let act = noted(
        &req.note,
        ClanAdminAct::Tactic {
            tactic: req.tactic,
            level: req.level,
        },
    );
    edit(&a, &actor, id, "clan.tactic", act, request).await
}
