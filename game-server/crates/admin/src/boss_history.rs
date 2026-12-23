//! Lịch sử phiên boss thế giới (docs/rules/admin.md#lịch-sử-boss-thế-giới, luật ở docs/rules/boss.md#lịch-sử-phiên;
//! khác game gốc, chủ game chọn 08/12): danh sách phiên đã hết, mới trước, và cả bảng của một phiên.

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::AdminError;
use game_core::boss::{End, Killer, Record, Summary};
use game_storage::BOSS_PAGE_MAX;

use super::api::{ApiErrorBody, ApiResponse, Page};
use super::error::{ApiError, ApiResult, PathArg, QueryArg};
use super::Admin;

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct HistoryQ {
    /// Chỉ phiên của boss ở spawn này.
    spawn: Option<u32>,
    /// Số dòng tối đa (mặc định 20, tối đa 100).
    limit: Option<usize>,
    offset: Option<usize>,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct KillerOut {
    id: i64,
    name: String,
    tier: u8,
    damage: u64,
}

/// Người đứng đầu một bậc.
#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct LeaderOut {
    tier: u8,
    min_level: u16,
    /// 0: không giới hạn trên.
    max_level: u16,
    id: i64,
    name: String,
    level: u16,
    damage: u64,
}

/// Một phiên đã hết.
#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct BossSessionOut {
    /// Mã lịch sử (dùng cho `GET /bosses/history/{id}`).
    id: u64,
    spawn: u32,
    boss_name: String,
    map_name: String,
    /// Số phiên của lần chạy server (đếm lại sau khi khởi động lại).
    session: u32,
    started: u64,
    ended: u64,
    /// "killed", "escaped".
    #[schema(example = "killed")]
    outcome: &'static str,
    /// Máu còn lúc hết (0 khi bị tiêu diệt).
    hp: u32,
    max_hp: u32,
    /// Mọi người đã vào đánh, kể cả chưa gây sát thương.
    participants: u32,
    killer: Option<KillerOut>,
    /// Người đứng đầu mỗi bậc có người gây sát thương, bậc thấp trước.
    leaders: Vec<LeaderOut>,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct RowOut {
    rank: u32,
    id: i64,
    name: String,
    level: u16,
    damage: u64,
    /// Đủ ngưỡng quà tham gia.
    reached: bool,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct TierOut {
    tier: u8,
    min_level: u16,
    /// 0: không giới hạn trên.
    max_level: u16,
    threshold: u64,
    /// Số người đã gây sát thương (bằng số dòng).
    count: u32,
    /// Số người đủ ngưỡng và tổng sát thương của bậc.
    reached: u32,
    total_damage: u64,
    rows: Vec<RowOut>,
}

/// Một phiên với mọi bậc, mọi dòng.
#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct BossSessionDetailOut {
    #[serde(flatten)]
    session: BossSessionOut,
    tiers: Vec<TierOut>,
}

fn outcome(e: End) -> &'static str {
    match e {
        End::Killed => "killed",
        End::Escaped => "escaped",
    }
}

fn killer(k: Option<Killer>) -> Option<KillerOut> {
    k.map(|k| KillerOut {
        id: k.id,
        name: k.name,
        tier: k.tier,
        damage: k.damage,
    })
}

fn summary(a: &Admin, s: Summary) -> BossSessionOut {
    let (boss_name, _, map_name) = game_server::admin_support::boss_names(&a.shared.cat(), s.spawn);
    BossSessionOut {
        id: s.id,
        spawn: s.spawn,
        boss_name,
        map_name,
        session: s.session,
        started: s.started,
        ended: s.ended,
        outcome: outcome(s.end),
        hp: s.hp,
        max_hp: s.max_hp,
        participants: s.participants,
        killer: killer(s.killer),
        leaders: s
            .leaders
            .into_iter()
            .map(|l| LeaderOut {
                tier: l.tier,
                min_level: l.min_level,
                max_level: l.max_level,
                id: l.row.id,
                name: l.row.name,
                level: l.row.level,
                damage: l.row.damage,
            })
            .collect(),
    }
}

/// Các phiên boss thế giới đã hết (bị tiêu diệt hay tẩu thoát), mới trước; giữ mãi.
#[utoipa::path(get, path = "/bosses/history", tag = "Boss và sự kiện",
    params(HistoryQ),
    responses((status = 200, body = ApiResponse<Page<BossSessionOut>>)))]
pub(crate) async fn list(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<HistoryQ>,
) -> ApiResult<Page<BossSessionOut>> {
    let limit = q.limit.unwrap_or(20).clamp(1, BOSS_PAGE_MAX);
    let offset = q.offset.unwrap_or(0);
    let page = a.shared.store.boss_sessions(q.spawn, limit, offset).await?;
    Ok(Json(Page {
        items: page.rows.into_iter().map(|s| summary(&a, s)).collect(),
        total: page.total,
        limit,
        offset,
    }))
}

/// Cả bảng của một phiên: mọi bậc, mọi dòng (không cắt ở 64 như bảng đang mở).
#[utoipa::path(get, path = "/bosses/history/{id}", tag = "Boss và sự kiện",
    params(("id" = u64, Path, description = "Mã lịch sử (`GET /bosses/history`)")),
    responses(
        (status = 200, body = ApiResponse<BossSessionDetailOut>),
        (status = 404, description = "Không có phiên này", body = ApiErrorBody),
    ))]
pub(crate) async fn detail(
    State(a): State<Admin>,
    PathArg(id): PathArg<u64>,
) -> ApiResult<BossSessionDetailOut> {
    let Some(r): Option<Record> = a.shared.store.boss_session(id).await? else {
        return Err(ApiError::not_found(AdminError::NoBossSession { id }));
    };
    let tiers = r
        .tiers
        .iter()
        .map(|t| TierOut {
            tier: t.tier,
            min_level: t.min_level,
            max_level: t.max_level,
            threshold: t.threshold,
            count: t.count,
            reached: t.rows.iter().filter(|x| t.reached(x)).count() as u32,
            total_damage: t.rows.iter().map(|x| x.damage).sum(),
            rows: t
                .rows
                .iter()
                .map(|x| RowOut {
                    rank: x.rank,
                    id: x.id,
                    name: x.name.clone(),
                    level: x.level,
                    damage: x.damage,
                    reached: t.reached(x),
                })
                .collect(),
        })
        .collect();
    Ok(Json(BossSessionDetailOut {
        session: summary(&a, r.summary()),
        tiers,
    }))
}
