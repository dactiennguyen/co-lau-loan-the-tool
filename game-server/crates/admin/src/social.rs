//! Xem bạn bè, thư, bảng xếp hạng, mã quà đã nhận, danh sách kỹ năng (docs/rules/admin.md). Chỉ đọc.

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::AdminError;
use game_core::giftcode;
use game_core::mail::MailItem;
use game_core::ranking;

use super::api::{ApiErrorBody, ApiResponse, Page, PageQ};
use super::error::{ApiError, ApiResult, PathArg, QueryArg};
use super::view::{item_out, ItemOut};
use super::Admin;

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct FriendOut {
    pub id: i64,
    pub name: String,
    pub level: u16,
    pub online: bool,
}

async fn check_player(a: &Admin, id: i64) -> Result<(), ApiError> {
    match a.shared.store.character_name(id).await? {
        Some(_) => Ok(()),
        None => Err(ApiError::not_found(AdminError::NoCharacter { id })),
    }
}

/// Danh sách bạn của một nhân vật (kết bạn một chiều như game gốc), cấp cao trước.
#[utoipa::path(get, path = "/players/{id}/friends", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    responses(
        (status = 200, body = ApiResponse<Vec<FriendOut>>),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
    ))]
pub(crate) async fn friends(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
) -> ApiResult<Vec<FriendOut>> {
    check_player(&a, id).await?;
    let mut list: Vec<FriendOut> = a
        .shared
        .store
        .friends(id)
        .await?
        .into_iter()
        .map(|f| FriendOut {
            online: a.shared.presence.is_online(f.id),
            id: f.id,
            name: f.name,
            level: f.level,
        })
        .collect();
    list.sort_by(|x, y| y.level.cmp(&x.level).then(x.name.cmp(&y.name)));
    Ok(Json(list))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MailOut {
    pub id: u64,
    pub title: String,
    pub body: String,
    pub sender: String,
    pub sent_at: u64,
    pub expires_at: Option<u64>,
    pub read: bool,
    pub claimed: bool,
    pub xu: u64,
    pub xu_khoa: u64,
    pub luong: u64,
    pub items: Vec<ItemOut>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SentOut {
    pub id: u64,
    pub to: String,
    pub title: String,
    pub body: String,
    pub sent_at: u64,
    /// Người nhận đã nhận quà.
    pub claimed: bool,
    pub items: Vec<ItemOut>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MailsOut {
    /// Hòm thư, mới trước (tối đa 50 như game).
    pub inbox: Vec<MailOut>,
    /// Thư người này gửi cho người khác, mới trước (tối đa 50).
    pub sent: Vec<SentOut>,
}

fn items(cat: &game_core::data::Catalog, list: &[MailItem]) -> Vec<ItemOut> {
    list.iter()
        .enumerate()
        .map(|(i, it)| {
            item_out(
                cat,
                i as u8,
                it.item_id,
                it.qty,
                it.durability,
                (it.locked, it.term),
                (it.plus, it.element, it.quality, it.roll),
            )
        })
        .collect()
}

/// Hòm thư và Thư đã gửi của một nhân vật.
#[utoipa::path(get, path = "/players/{id}/mails", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    responses(
        (status = 200, body = ApiResponse<MailsOut>),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
    ))]
pub(crate) async fn mails(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
) -> ApiResult<MailsOut> {
    check_player(&a, id).await?;
    let cat = a.shared.cat();
    let inbox = a.shared.store.mails(id, game_core::mail::LIST_MAX).await?;
    let sent = a
        .shared
        .store
        .sent_mails(id, game_core::mail::send::SENT_LIST_MAX)
        .await?;
    Ok(Json(MailsOut {
        inbox: inbox
            .into_iter()
            .map(|m| MailOut {
                items: items(&cat, &m.items),
                id: m.id,
                title: m.title,
                body: m.body,
                sender: m.sender,
                sent_at: m.sent_at,
                expires_at: m.expires_at,
                read: m.read,
                claimed: m.claimed,
                xu: m.xu,
                xu_khoa: m.xu_khoa,
                luong: m.luong,
            })
            .collect(),
        sent: sent
            .into_iter()
            .map(|s| SentOut {
                items: items(&cat, &s.items),
                id: s.id,
                to: s.to,
                title: s.title,
                body: s.body,
                sent_at: s.sent_at,
                claimed: s.claimed,
            })
            .collect(),
    }))
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct RankingQ {
    /// Mã tab (0 Cao thủ, 1 Sứ quân, 2 12 châu, 3 Cường hoá, 4 Hỏa, 5 Lôi, 6 Thủy, 11 Danh vọng). Mặc định 0.
    #[serde(default)]
    tab: u8,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RankTabOut {
    pub id: u8,
    pub name: String,
    /// Tên cột số.
    pub column: String,
    /// Server chưa có dữ liệu cho tab này (bảng luôn rỗng).
    pub empty: bool,
    /// Dòng là sứ quân (mã dòng là mã sứ quân, mở màn Sứ quân), không phải nhân vật.
    pub clans: bool,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RankRowOut {
    pub rank: u32,
    pub id: i64,
    pub name: String,
    pub value: u32,
    /// Lúc đạt giá trị này (hoà điểm thì ai đạt trước xếp trên).
    pub at: u64,
    pub online: bool,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RankingOut {
    pub tabs: Vec<RankTabOut>,
    pub tab: u8,
    /// Top 100 như trong game.
    pub rows: Vec<RankRowOut>,
}

/// Bảng xếp hạng của một tab, cùng thứ tự người chơi thấy trong game.
#[utoipa::path(get, path = "/ranking", tag = "Người chơi", params(RankingQ),
    responses(
        (status = 200, body = ApiResponse<RankingOut>),
        (status = 400, description = "Không có tab này", body = ApiErrorBody),
    ))]
pub(crate) async fn ranking(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<RankingQ>,
) -> ApiResult<RankingOut> {
    let Some(src) = ranking::source(q.tab) else {
        return Err(ApiError::invalid(AdminError::NoTab { tab: q.tab.into() }));
    };
    // Tab Sứ quân: sổ sứ quân trong bộ nhớ, như game (docs/rules/clan.md#bảng-xếp-hạng).
    let clans = q.tab == ranking::LORDS;
    let rows = if clans {
        game_server::admin_support::clan_ranking(&a.shared).await
    } else {
        a.shared.store.ranking_top(src, ranking::TOP).await?
    };
    Ok(Json(RankingOut {
        tabs: ranking::TABS
            .iter()
            .map(|&(id, name, column)| RankTabOut {
                id,
                name: game_i18n::vi(&name),
                column: game_i18n::vi(&column),
                empty: id != ranking::LORDS && ranking::source(id) == Some(ranking::Source::Empty),
                clans: id == ranking::LORDS,
            })
            .collect(),
        tab: q.tab,
        rows: rows
            .into_iter()
            .map(|r| RankRowOut {
                online: !clans && a.shared.presence.is_online(r.id),
                rank: r.rank,
                id: r.id,
                name: r.name,
                value: r.value,
                at: r.at,
            })
            .collect(),
    }))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GiftUsageOut {
    pub code: String,
    /// Số nhân vật đã nhận (cả người đã xoá thư quà).
    pub used: u64,
}

/// Số nhân vật đã nhận mỗi mã quà tặng, cả mã đã bị bỏ khỏi cấu hình.
#[utoipa::path(get, path = "/gift-codes/usage", tag = "Thư và thông báo",
    responses((status = 200, body = ApiResponse<Vec<GiftUsageOut>>)))]
pub(crate) async fn gift_usage(State(a): State<Admin>) -> ApiResult<Vec<GiftUsageOut>> {
    let prefix = giftcode::mail_key("");
    let rows = a.shared.store.mail_key_counts(&prefix).await?;
    Ok(Json(
        rows.into_iter()
            .map(|(k, used)| GiftUsageOut {
                code: k[prefix.len()..].to_string(),
                used,
            })
            .collect(),
    ))
}

/// Các nhân vật đã nhận một mã quà tặng, theo mã nhân vật.
#[utoipa::path(get, path = "/gift-codes/{code}/players", tag = "Thư và thông báo",
    params(("code" = String, Path, description = "Mã quà (không phân biệt hoa thường)"), PageQ),
    responses((status = 200, body = ApiResponse<Page<FriendOut>>)))]
pub(crate) async fn gift_players(
    State(a): State<Admin>,
    PathArg(code): PathArg<String>,
    QueryArg(q): QueryArg<PageQ>,
) -> ApiResult<Page<FriendOut>> {
    let key = giftcode::mail_key(&giftcode::normalize(&code));
    let (limit, offset) = (q.limit(200), q.offset());
    let (rows, total) = a.shared.store.mail_key_holders(&key, limit, offset).await?;
    Ok(Json(Page {
        items: rows
            .into_iter()
            .map(|f| FriendOut {
                online: a.shared.presence.is_online(f.id),
                id: f.id,
                name: f.name,
                level: f.level,
            })
            .collect(),
        total,
        limit,
        offset,
    }))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SkillOut {
    pub id: u32,
    pub name: String,
    /// 1 Hỏa, 2 Lôi, 4 Thủy; 0 không hệ.
    pub element: u8,
}

/// Mọi kỹ năng (cho ô chọn kỹ năng của quái).
#[utoipa::path(get, path = "/skills", tag = "Dữ liệu",
    responses((status = 200, body = ApiResponse<Vec<SkillOut>>)))]
pub(crate) async fn skills(State(a): State<Admin>) -> Json<Vec<SkillOut>> {
    Json(
        a.shared
            .cat()
            .skills
            .iter()
            .map(|k| SkillOut {
                id: k.id,
                name: k.name.clone(),
                element: k.element,
            })
            .collect(),
    )
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ReportOut {
    pub reporter_id: i64,
    pub reporter: String,
    pub target_id: i64,
    pub target: String,
    /// Lý do lần báo gần nhất: 0 Khác, 1 Spam, 2 Xúc phạm, 3 Lừa đảo (mã của game gốc, `c2s/1285`).
    pub reason: u8,
    /// `other`, `spam`, `insult`, `scam`.
    pub reason_name: String,
    /// Số lần người này báo người kia.
    pub count: u32,
    /// Lần báo gần nhất, ms Unix.
    pub at: u64,
    /// Người bị báo đang trong game.
    pub target_online: bool,
}

/// Báo cáo người chơi (nút Báo cáo trong menu người chơi, `docs/rules/social.md`), lần báo gần nhất trước. Chỉ đọc.
#[utoipa::path(get, path = "/reports", tag = "Người chơi", params(PageQ),
    responses((status = 200, body = ApiResponse<Page<ReportOut>>)))]
pub(crate) async fn reports(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<PageQ>,
) -> ApiResult<Page<ReportOut>> {
    let (limit, offset) = (q.limit(game_storage::LIST_MAX), q.offset());
    let (rows, total) = a.shared.store.reports(limit, offset).await?;
    Ok(Json(Page {
        items: rows
            .into_iter()
            .map(|r| ReportOut {
                target_online: a.shared.presence.is_online(r.target_id),
                reason_name: game_core::social::ReportReason::from_code(r.reason)
                    .map_or("other", |x| x.name())
                    .to_string(),
                reporter_id: r.reporter_id,
                reporter: r.reporter,
                target_id: r.target_id,
                target: r.target,
                reason: r.reason,
                count: r.count,
                at: r.at,
            })
            .collect(),
        total,
        limit,
        offset,
    }))
}
