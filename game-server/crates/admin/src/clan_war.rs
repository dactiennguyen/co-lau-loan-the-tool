//! Tranh Bá Sứ Quân (`docs/rules/admin.md#tranh-bá-sứ-quân`, luật ở `docs/rules/clan.md#tranh-bá-sứ-quân`): buổi đang
//! chạy (từng khu, hai bảng trực tiếp), kết quả các tuần đã chốt, thư quà đã gửi. Lịch, điểm, quà là mục cấu hình
//! `clan_war` (`/config/clan_war`).

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::clan::war::{BoardRow, WarResult};
use game_server::admin_support::{clan_war_live, ClanWarLive};

use super::api::ApiResponse;
use super::error::{ApiResult, PathArg, QueryArg};
use super::Admin;

/// Số tuần tối đa một lần hỏi.
const WEEKS_MAX: usize = 52;

/// Một dòng bảng xếp hạng (một sứ quân).
#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct WarBoardRowOut {
    pub rank: u16,
    pub clan: u32,
    pub name: String,
    pub flag: u8,
    /// Sát thương (bảng boss) hay điểm PK (bảng PK).
    pub value: u64,
    /// Lúc đạt số này (ms Unix).
    pub at: u64,
}

impl From<&BoardRow> for WarBoardRowOut {
    fn from(r: &BoardRow) -> Self {
        WarBoardRowOut {
            rank: r.rank,
            clan: r.clan,
            name: r.name.clone(),
            flag: r.flag,
            value: r.value,
            at: r.at,
        }
    }
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct WarLiveClanOut {
    pub clan: u32,
    pub name: String,
    pub people: u32,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct WarLiveZoneOut {
    pub zone: u8,
    pub people: u32,
    pub clans: Vec<WarLiveClanOut>,
    /// Máu chung của Đại Thú Vương ở khu; `null` khi không có con nào.
    pub boss_hp: Option<u64>,
    pub boss_max_hp: u64,
}

/// Buổi đang chạy.
#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct WarLiveOut {
    pub enabled: bool,
    /// 0 đóng, 1 mở cửa, 2 săn boss, 3 Tàn Sát, 4 đã hết.
    pub phase: u8,
    /// Lúc giai đoạn hiện tại hết (ms Unix).
    pub phase_end: u64,
    pub week: i64,
    pub open_at: u64,
    pub start_at: u64,
    pub switch_at: u64,
    pub end_at: u64,
    /// Tuần của sổ đang giữ (`null`: không có buổi đang chạy).
    pub book_week: Option<i64>,
    /// Số người đang ở chiến trường, số trận Tàn Sát đang đánh.
    pub people: u32,
    pub duels: u32,
    pub zones: Vec<WarLiveZoneOut>,
    pub boss: Vec<WarBoardRowOut>,
    pub pk: Vec<WarBoardRowOut>,
}

impl From<ClanWarLive> for WarLiveOut {
    fn from(l: ClanWarLive) -> Self {
        WarLiveOut {
            enabled: l.enabled,
            phase: l.phase,
            phase_end: l.phase_end,
            week: l.week,
            open_at: l.open_at,
            start_at: l.start_at,
            switch_at: l.switch_at,
            end_at: l.end_at,
            book_week: l.book_week,
            people: l.people,
            duels: l.duels,
            zones: l
                .zones
                .into_iter()
                .map(|z| WarLiveZoneOut {
                    zone: z.zone,
                    people: z.people,
                    clans: z
                        .clans
                        .into_iter()
                        .map(|c| WarLiveClanOut {
                            clan: c.clan,
                            name: c.name,
                            people: c.people,
                        })
                        .collect(),
                    boss_hp: z.boss_hp,
                    boss_max_hp: z.boss_max_hp,
                })
                .collect(),
            boss: l.boss.iter().map(Into::into).collect(),
            pk: l.pk.iter().map(Into::into).collect(),
        }
    }
}

/// Buổi Tranh Bá đang chạy: giai đoạn, giờ, từng khu (người, sứ quân, máu boss), hai bảng trực tiếp.
#[utoipa::path(get, path = "/clan-war/live", tag = "Boss và sự kiện", operation_id = "clan_war_live",
    responses((status = 200, body = ApiResponse<WarLiveOut>)))]
pub(crate) async fn live(State(a): State<Admin>) -> ApiResult<WarLiveOut> {
    Ok(Json(clan_war_live(&a.shared).into()))
}

/// Kết quả đã chốt của một tuần.
#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct WarWeekOut {
    pub week: i64,
    /// Lúc chốt (ms Unix).
    pub settled_at: u64,
    pub boss: Vec<WarBoardRowOut>,
    pub pk: Vec<WarBoardRowOut>,
    /// Đã gửi xong mọi thư quà (tuần không có thư nào để gửi cũng `true`: xem `mails`).
    pub mailed: bool,
    /// Số thư quà đã gửi của tuần (0: chưa gửi thư nào, hay tuần đó không đặt quà, không ai đủ điều kiện).
    pub mails: u32,
}

impl WarWeekOut {
    fn of(r: &WarResult, mails: u32) -> Self {
        WarWeekOut {
            week: r.week,
            settled_at: r.settled_at,
            boss: r.boss.iter().map(Into::into).collect(),
            pk: r.pk.iter().map(Into::into).collect(),
            mailed: r.mailed,
            mails,
        }
    }
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct WeeksQ {
    /// Số tuần tối đa (mặc định 10, tối đa 52), mới trước.
    limit: Option<usize>,
}

/// Kết quả các tuần đã chốt, mới trước.
#[utoipa::path(get, path = "/clan-war/weeks", tag = "Boss và sự kiện", operation_id = "clan_war_weeks",
    params(WeeksQ),
    responses((status = 200, body = ApiResponse<Vec<WarWeekOut>>)))]
pub(crate) async fn weeks(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<WeeksQ>,
) -> ApiResult<Vec<WarWeekOut>> {
    let limit = q.limit.unwrap_or(10).clamp(1, WEEKS_MAX);
    let rows = a.shared.store.clan_war_results(limit).await?;
    let weeks: Vec<i64> = rows.iter().map(|r| r.week).collect();
    let counts = a.shared.store.clan_war_mail_counts(&weeks).await?;
    let mails = |week: i64| counts.iter().find(|c| c.0 == week).map_or(0, |c| c.1);
    Ok(Json(
        rows.iter()
            .map(|r| WarWeekOut::of(r, mails(r.week)))
            .collect(),
    ))
}

/// Một thư quà đã gửi.
#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct WarMailOut {
    /// 0 Sát Thương Boss, 1 Chiến PK.
    pub board: u8,
    pub rank: u16,
    pub clan: u32,
    pub clan_name: String,
    pub character_id: i64,
    pub name: String,
    /// Lúc gửi (ms Unix).
    pub sent_at: u64,
}

/// Thư quà đã gửi của tuần `week`, theo bảng, hạng, tên.
#[utoipa::path(get, path = "/clan-war/weeks/{week}/mails", tag = "Boss và sự kiện",
    operation_id = "clan_war_mails",
    params(("week" = i64, Path, description = "Tuần (`arena::ranked::week_of`)")),
    responses((status = 200, body = ApiResponse<Vec<WarMailOut>>)))]
pub(crate) async fn mails(
    State(a): State<Admin>,
    PathArg(week): PathArg<i64>,
) -> ApiResult<Vec<WarMailOut>> {
    let rows = a.shared.store.clan_war_mails(week).await?;
    Ok(Json(
        rows.into_iter()
            .map(|r| WarMailOut {
                board: r.mail.board.id(),
                rank: r.mail.rank,
                clan: r.mail.clan,
                clan_name: r.mail.clan_name,
                character_id: r.mail.character,
                name: r.mail.name,
                sent_at: r.sent_at,
            })
            .collect(),
    ))
}
