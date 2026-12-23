//! Ủng hộ (docs/rules/donate.md#trang-quản-trị): danh sách giao dịch, thống kê, gửi quà tay cho giao dịch chưa khớp
//! tài khoản, gửi lại giao dịch dở, bỏ qua, khoá webhook SieuThiCode. Cài đặt (ngân hàng, tỉ lệ Kim) là mục cấu hình
//! `donate` (`/config/donate`); khoá webhook không nằm trong đó (cấu hình có lịch sử và Xuất TOML). Ghi dòng và gửi
//! thư: `game_server::donate`.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::perms::Perm;
use game_core::common::Date;
use game_core::donate::{self, DonateError, Donation, DonationStatus, KIM_MAIL_MAX, NOTE_MAX};
use game_storage::{vn_day_of, DonationFilter, DonationSet, DonationTotals, MilestoneGrant};

use super::actions::done;
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::{Actor, Caller};
use super::error::{ApiError, ApiResult, Body, ErrorCode, PathArg, QueryArg};
use super::Admin;

/// Danh sách tối đa chừng này dòng một trang.
const PAGE_MAX: usize = 200;
/// Một ngày, ms.
const DAY_MS: u64 = 86_400_000;
/// Giờ Việt Nam đi trước UTC, ms.
const VN_OFFSET_MS: u64 = 7 * 3_600_000;
/// Khoảng thống kê mặc định: 30 ngày gần nhất.
const RANGE_DAYS: u64 = 30;
/// Khoảng dài hơn chừng này ngày thì biểu đồ gom theo tháng.
const DAY_BUCKET_MAX: i64 = 62;
/// Số người ủng hộ nhiều nhất trả về.
const TOP_MAX: usize = 20;

fn err(code: ErrorCode, m: DonateError) -> ApiError {
    ApiError::new(code, &m)
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DonationOut {
    pub id: u64,
    pub tx_id: String,
    pub description: String,
    /// Đồng.
    pub amount: u64,
    pub incoming: bool,
    #[schema(example = "credited")]
    pub status: &'static str,
    pub status_name: String,
    pub username: Option<String>,
    pub character_id: Option<i64>,
    /// Kim đã gửi (hay sẽ gửi), gồm thưởng.
    pub kim: u64,
    pub bonus_percent: u32,
    /// Đợt khuyến mại cho `bonusPercent` (null: bậc thưởng hay không thưởng).
    pub promo: Option<String>,
    pub note: Option<String>,
    /// Quản trị viên đã gửi tay hay bỏ qua.
    pub actor: Option<String>,
    pub created_at: u64,
    pub updated_at: u64,
    /// Chọn người nhận rồi gửi được.
    pub assignable: bool,
    /// Gửi lại được (lần trước dở hay lỗi).
    pub retryable: bool,
}

fn out(d: Donation) -> DonationOut {
    DonationOut {
        status: d.status.code(),
        status_name: game_i18n::vi(&d.status),
        assignable: d.status.assignable(),
        retryable: d.status.retryable() && d.character_id.is_some() && d.amount > 0,
        id: d.id,
        tx_id: d.tx_id,
        description: d.description,
        amount: d.amount,
        incoming: d.incoming,
        username: d.username,
        character_id: d.character_id,
        kim: d.kim,
        bonus_percent: d.bonus_percent,
        promo: d.promo,
        note: d.note,
        actor: d.actor,
        created_at: d.created_at,
        updated_at: d.updated_at,
    }
}

#[derive(Debug, Clone, Copy, Default, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct TotalsOut {
    pub count: u64,
    pub amount: u64,
    pub kim: u64,
}

impl From<DonationTotals> for TotalsOut {
    fn from(t: DonationTotals) -> Self {
        TotalsOut {
            count: t.count,
            amount: t.amount,
            kim: t.kim,
        }
    }
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct StatusName {
    pub code: &'static str,
    pub name: String,
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct DonationsQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
    /// Một trạng thái: `processing`, `credited`, `no_match`, `no_character`, `below_min`, `disabled`, `outgoing`,
    /// `failed`, `ignored`.
    status: Option<String>,
    /// `true`: chỉ giao dịch cần xem (chưa khớp, dưới mức, lúc tắt, dở, lỗi).
    pending: Option<bool>,
    /// `true`: chỉ tiền vào; `false`: chỉ tiền ra.
    incoming: Option<bool>,
    /// Chỉ giao dịch đã gửi quà: `true` là quản trị viên gửi, `false` là server tự gửi.
    manual: Option<bool>,
    /// Chuỗi con của mã giao dịch, nội dung hay tên tài khoản.
    search: Option<String>,
    /// ms Unix, `from ≤ thời gian < to`.
    from: Option<u64>,
    to: Option<u64>,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DonationsPage {
    pub items: Vec<DonationOut>,
    pub total: u64,
    pub limit: usize,
    pub offset: usize,
    pub statuses: Vec<StatusName>,
    /// Tổng các giao dịch cần xem (cả bảng).
    pub pending: TotalsOut,
    /// Có khoá webhook (trang quản trị hay `GAME_PUBLIC_DONATE_SECRET`).
    pub webhook: bool,
    /// Đường dẫn webhook để dán vào SieuThiCode (sau tên miền của trang web).
    pub webhook_path: &'static str,
    /// Giờ giao dịch mới nhất (ms), null khi chưa có.
    pub last_at: Option<u64>,
}

fn status_of(v: Option<&str>) -> Result<Option<DonationStatus>, ApiError> {
    use strum::IntoEnumIterator;
    let Some(v) = v.map(str::trim).filter(|s| !s.is_empty()) else {
        return Ok(None);
    };
    DonationStatus::from_code(v).map(Some).ok_or_else(|| {
        ApiError::invalid(game_core::admin::AdminError::BadFilter {
            field: "status".into(),
            value: v.to_string(),
            options: DonationStatus::iter()
                .map(|s| s.code())
                .collect::<Vec<_>>()
                .join(", "),
        })
    })
}

fn statuses() -> Vec<StatusName> {
    use strum::IntoEnumIterator;
    DonationStatus::iter()
        .map(|s| StatusName {
            code: s.code(),
            name: game_i18n::vi(&s),
        })
        .collect()
}

/// Giao dịch ủng hộ, mới trước.
#[utoipa::path(get, path = "/donations", tag = "Ủng hộ",
    params(DonationsQ),
    responses(
        (status = 200, body = ApiResponse<DonationsPage>),
        (status = 400, description = "Trạng thái lạ", body = ApiErrorBody),
    ))]
pub(crate) async fn list(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<DonationsQ>,
) -> ApiResult<DonationsPage> {
    let f = DonationFilter {
        status: status_of(q.status.as_deref())?,
        pending: q.pending.unwrap_or(false),
        incoming: q.incoming,
        manual: q.manual,
        search: q
            .search
            .map(|s| s.trim().to_string())
            .filter(|s| !s.is_empty()),
        from: q.from,
        to: q.to,
    };
    let limit = q.limit.unwrap_or(20).clamp(1, PAGE_MAX);
    let offset = q.offset.unwrap_or(0);
    let store = &a.shared.store;
    let page = store.donations(&f, limit, offset).await?;
    Ok(Json(DonationsPage {
        items: page.rows.into_iter().map(out).collect(),
        total: page.total,
        limit,
        offset,
        statuses: statuses(),
        pending: store.donation_pending().await?.into(),
        webhook: a.shared.donate_keys.active(),
        webhook_path: game_public_path(),
        last_at: store.donation_last().await?,
    }))
}

/// Đường dẫn webhook của API công khai (crate admin không phụ thuộc crate public).
fn game_public_path() -> &'static str {
    "/api/v1/donate/webhook/sieuthicode"
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct StatsQ {
    /// ms Unix; mặc định 30 ngày gần nhất.
    from: Option<u64>,
    to: Option<u64>,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SeriesOut {
    /// `yyyy-MM-dd` (theo ngày) hay `yyyy-MM` (theo tháng), giờ Việt Nam.
    pub date: String,
    pub count: u64,
    pub amount: u64,
    pub kim: u64,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DonorOut {
    pub username: String,
    /// Tên nhân vật hiện tại (trống khi không còn).
    pub name: String,
    pub count: u64,
    pub amount: u64,
    pub kim: u64,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DonationStats {
    /// `day` hay `month`.
    pub bucket: &'static str,
    pub from: u64,
    pub to: u64,
    /// Đã gửi quà, hôm nay và tháng này (giờ Việt Nam), và trong khoảng.
    pub today: TotalsOut,
    pub this_month: TotalsOut,
    pub range: TotalsOut,
    pub pending: TotalsOut,
    pub series: Vec<SeriesOut>,
    pub top: Vec<DonorOut>,
}

/// ms Unix lúc 0 giờ (giờ Việt Nam) của ngày `day` (`vn_day_of`).
fn day_start(day: i64) -> u64 {
    (day.max(0) as u64 * DAY_MS).saturating_sub(VN_OFFSET_MS)
}

fn sum(days: &[game_storage::DonationDay], from_day: i64, to_day: i64) -> TotalsOut {
    let mut t = TotalsOut::default();
    for d in days.iter().filter(|d| d.day >= from_day && d.day < to_day) {
        t.count += d.totals.count;
        t.amount += d.totals.amount;
        t.kim += d.totals.kim;
    }
    t
}

/// Thống kê ủng hộ đã gửi quà: hôm nay, tháng này, khoảng chọn (biểu đồ theo ngày hay tháng), người ủng hộ nhiều nhất.
#[utoipa::path(get, path = "/donations/stats", tag = "Ủng hộ",
    params(StatsQ),
    responses((status = 200, body = ApiResponse<DonationStats>)))]
pub(crate) async fn stats(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<StatsQ>,
) -> ApiResult<DonationStats> {
    let now = a.now();
    let to = q.to.unwrap_or(now);
    let from = q
        .from
        .unwrap_or(to.saturating_sub(RANGE_DAYS * DAY_MS))
        .min(to);
    let today = vn_day_of(now);
    let t = Date::from_days(today);
    let month_day = Date { day: 1, ..t }.days();
    // Một lần đọc đủ cả khoảng chọn, tháng này và hôm nay.
    let read_from = from.min(day_start(month_day));
    let read_to = to.max(now + 1);
    let store = &a.shared.store;
    let days = store.donation_days(read_from, read_to).await?;
    let (from_day, to_day) = (vn_day_of(from), vn_day_of(to.saturating_sub(1)) + 1);
    let month = to_day - from_day > DAY_BUCKET_MAX;
    let mut series: Vec<SeriesOut> = Vec::new();
    for d in days.iter().filter(|d| {
        d.totals.count > 0 && d.day >= vn_day_of(from) && d.day <= vn_day_of(to.saturating_sub(1))
    }) {
        let date = Date::from_days(d.day);
        let label = if month {
            format!("{:04}-{:02}", date.year, date.month)
        } else {
            format!("{:04}-{:02}-{:02}", date.year, date.month, date.day)
        };
        match series.last_mut() {
            Some(s) if s.date == label => {
                s.count += d.totals.count;
                s.amount += d.totals.amount;
                s.kim += d.totals.kim;
            }
            _ => series.push(SeriesOut {
                date: label,
                count: d.totals.count,
                amount: d.totals.amount,
                kim: d.totals.kim,
            }),
        }
    }
    let top = store
        .donation_top(from, to, TOP_MAX)
        .await?
        .into_iter()
        .map(|d| DonorOut {
            username: d.username,
            name: d.name,
            count: d.totals.count,
            amount: d.totals.amount,
            kim: d.totals.kim,
        })
        .collect();
    // Khoảng chọn cắt theo giờ thật (không theo ngày) như danh sách.
    let range = {
        let page_days = store.donation_days(from, to).await?;
        sum(&page_days, i64::MIN, i64::MAX)
    };
    Ok(Json(DonationStats {
        bucket: if month { "month" } else { "day" },
        from,
        to,
        today: sum(&days, today, today + 1),
        this_month: sum(&days, month_day, today + 1),
        range,
        pending: store.donation_pending().await?.into(),
        series,
        top,
    }))
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct AssignReq {
    /// Tên đăng nhập của người nhận.
    #[schema(example = "tieuho_99")]
    username: String,
    /// Kim gửi; không có thì tính theo cài đặt đang chạy (tỉ lệ, bậc thưởng, đợt khuyến mại theo giờ của giao dịch).
    #[serde(default)]
    kim: Option<u64>,
    #[serde(default)]
    note: Option<String>,
}

fn check_note(note: Option<&str>) -> Result<Option<String>, ApiError> {
    let note = note.map(str::trim).filter(|n| !n.is_empty());
    if note.is_some_and(|n| n.chars().count() > NOTE_MAX) {
        return Err(err(
            ErrorCode::Invalid,
            DonateError::NoteTooLong { max: NOTE_MAX },
        ));
    }
    Ok(note.map(str::to_string))
}

async fn find(a: &Admin, id: u64) -> Result<Donation, ApiError> {
    a.shared
        .store
        .donation(id)
        .await?
        .ok_or_else(|| err(ErrorCode::NotFound, DonateError::NoDonation { id }))
}

/// Gửi quà cho giao dịch chưa có người nhận (không khớp tài khoản, chưa có nhân vật, dưới mức, lúc tắt): chọn tài khoản,
/// Kim (mặc định theo cài đặt), rồi gửi thư cảm ơn như webhook.
#[utoipa::path(post, path = "/donations/{id}/assign", tag = "Ủng hộ",
    params(("id" = u64, Path, description = "Mã giao dịch")),
    request_body = AssignReq,
    responses(
        (status = 200, body = ApiResponse<DonationOut>),
        (status = 404, description = "Không có giao dịch", body = ApiErrorBody),
        (status = 409, description = "Giao dịch đã có người nhận hay đã gửi", body = ApiErrorBody),
        (status = 400, description = "Không có tài khoản, chưa có nhân vật, Kim quá nhiều, ghi chú quá dài", body = ApiErrorBody),
    ))]
pub(crate) async fn assign(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    PathArg(id): PathArg<u64>,
    Body(req): Body<AssignReq>,
) -> ApiResult<DonationOut> {
    let r = async {
        caller.require(Perm::Gift)?;
        let note = check_note(req.note.as_deref())?;
        let username = game_core::rules::normalize_username(&req.username);
        let d = find(&a, id).await?;
        if !d.status.assignable() {
            return Err(err(
                ErrorCode::Conflict,
                DonateError::NotAssignable {
                    status: game_i18n::vi(&d.status),
                },
            ));
        }
        if a.shared.store.find_account(&username).await?.is_none() {
            return Err(err(ErrorCode::Invalid, DonateError::NoAccount { username }));
        }
        let Some(c) = a.shared.store.character(&username).await? else {
            return Err(err(
                ErrorCode::Invalid,
                DonateError::NoCharacter { username },
            ));
        };
        // Tới lượt rồi mới tính: webhook hay quản trị viên khác đang gửi quà cho cùng tài khoản thì chờ.
        let gate = game_server::donate::gate().await;
        // Bỏ trống: tính như webhook lúc giao dịch tới (đợt khuyến mại theo giờ giao dịch), ghi cả mức thưởng.
        let (kim, bonus) = match req.kim {
            // Kim nhập tay: không có thưởng tự tính (xoá mức xem trước của dòng chưa khớp).
            Some(v) => (v, Some((0, None))),
            None => {
                let rules = a.shared.cat().donate.clone();
                let q = game_server::donate::quote_for(
                    &gate,
                    &a.shared,
                    &rules,
                    &username,
                    d.amount,
                    d.created_at,
                )
                .await?;
                (q.kim, Some((q.bonus_percent, q.promo)))
            }
        };
        if kim > KIM_MAIL_MAX {
            return Err(err(
                ErrorCode::Invalid,
                DonateError::KimTooMuch { max: KIM_MAIL_MAX },
            ));
        }
        let set = DonationSet {
            username: Some(username),
            character_id: Some(c.id),
            kim: Some(kim),
            bonus,
            note,
            actor: Some(actor.0.clone()),
            ..DonationSet::status(DonationStatus::Processing, a.now())
        };
        let from: Vec<DonationStatus> = {
            use strum::IntoEnumIterator;
            DonationStatus::iter().filter(|s| s.assignable()).collect()
        };
        // Một câu: hai quản trị viên bấm cùng lúc thì chỉ một người đổi được.
        let Some(moved) = a.shared.store.donation_move(id, &from, set).await? else {
            let now = find(&a, id).await?;
            return Err(err(
                ErrorCode::Conflict,
                DonateError::NotAssignable {
                    status: game_i18n::vi(&now.status),
                },
            ));
        };
        let sent =
            game_server::donate::credit(&gate, &a.shared, moved, Some(actor.0.clone())).await?;
        Ok(out(sent))
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "donation.assign",
        Some(format!("donation:{id}")),
        request,
        r,
    )
    .await
}

/// Gửi lại giao dịch dở hay lỗi cho đúng nhân vật đã ghi (thư có khoá chống trùng, không gửi hai lần).
#[utoipa::path(post, path = "/donations/{id}/retry", tag = "Ủng hộ",
    params(("id" = u64, Path, description = "Mã giao dịch")),
    responses(
        (status = 200, body = ApiResponse<DonationOut>),
        (status = 404, description = "Không có giao dịch", body = ApiErrorBody),
        (status = 409, description = "Giao dịch không ở trạng thái gửi lại được", body = ApiErrorBody),
    ))]
pub(crate) async fn retry(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    PathArg(id): PathArg<u64>,
) -> ApiResult<DonationOut> {
    let r = async {
        caller.require(Perm::Gift)?;
        let gate = game_server::donate::gate().await;
        let d = find(&a, id).await?;
        if !d.status.retryable() || d.character_id.is_none() || d.amount == 0 {
            return Err(err(
                ErrorCode::Conflict,
                DonateError::NotRetryable {
                    status: game_i18n::vi(&d.status),
                },
            ));
        }
        let sent = game_server::donate::credit(&gate, &a.shared, d, Some(actor.0.clone())).await?;
        Ok(out(sent))
    }
    .await;
    done(
        &a,
        &actor,
        "donation.retry",
        Some(format!("donation:{id}")),
        serde_json::Value::Null,
        r,
    )
    .await
}

#[derive(Debug, Default, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct IgnoreReq {
    #[serde(default)]
    note: Option<String>,
}

/// Bỏ qua giao dịch chưa gửi quà (chuyển nhầm, đã hoàn tiền…): không gửi gì, không tính là đang chờ.
#[utoipa::path(post, path = "/donations/{id}/ignore", tag = "Ủng hộ",
    params(("id" = u64, Path, description = "Mã giao dịch")),
    request_body = IgnoreReq,
    responses(
        (status = 200, body = ApiResponse<DonationOut>),
        (status = 404, description = "Không có giao dịch", body = ApiErrorBody),
        (status = 409, description = "Giao dịch đã gửi quà hay đã bỏ qua", body = ApiErrorBody),
    ))]
pub(crate) async fn ignore(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u64>,
    Body(req): Body<IgnoreReq>,
) -> ApiResult<DonationOut> {
    let r = async {
        let note = check_note(req.note.as_deref())?;
        let d = find(&a, id).await?;
        // Lỗi khi đã có nhân vật: thư có thể đã tới (lỗi sau khi gửi, hay một lần gửi lại đang chạy), không bỏ qua.
        if d.status == DonationStatus::Failed && d.character_id.is_some() {
            return Err(err(ErrorCode::Conflict, DonateError::MaybeSent));
        }
        // Dở (`processing`) có thể đã gửi thư: chỉ bỏ qua giao dịch chưa gửi.
        let from: Vec<DonationStatus> = {
            use strum::IntoEnumIterator;
            DonationStatus::iter()
                // `failed` chỉ khi đọc được dòng lỗi không nhân vật (không ai gửi thư cho dòng đó được).
                .filter(|s| s.assignable() || (*s == DonationStatus::Failed && d.status == *s))
                .collect()
        };
        let set = DonationSet {
            note,
            actor: Some(actor.0.clone()),
            ..DonationSet::status(DonationStatus::Ignored, a.now())
        };
        match a.shared.store.donation_move(id, &from, set).await? {
            Some(moved) => Ok(out(moved)),
            None => Err(err(
                ErrorCode::Conflict,
                DonateError::NotIgnorable {
                    status: game_i18n::vi(&d.status),
                },
            )),
        }
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "donation.ignore",
        Some(format!("donation:{id}")),
        request,
        r,
    )
    .await
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MilestoneOut {
    pub id: u64,
    pub username: String,
    pub character_id: i64,
    /// Kỳ: `all`, `w2026-12-07` (tuần từ thứ Hai), `m2026-12`.
    pub period: String,
    /// Mốc (đồng).
    pub amount: u64,
    pub kim: u64,
    /// `[mã, số lượng]` hay `[mã, số lượng, false]` (không khoá).
    #[schema(value_type = Vec<Vec<serde_json::Value>>)]
    pub items: Vec<game_core::items::RewardItem>,
    /// Giao dịch làm vượt mốc.
    pub tx_id: String,
    pub at: u64,
}

impl From<MilestoneGrant> for MilestoneOut {
    fn from(m: MilestoneGrant) -> Self {
        MilestoneOut {
            id: m.id,
            username: m.username,
            character_id: m.character_id,
            period: m.window,
            amount: m.amount,
            kim: m.kim,
            items: m.items,
            tx_id: m.tx_id,
            at: m.at,
        }
    }
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MilestonesPage {
    pub items: Vec<MilestoneOut>,
    pub total: u64,
    pub limit: usize,
    pub offset: usize,
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct MilestonesQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
}

/// Quà mốc tích luỹ đã gửi, mới trước (docs/rules/donate.md#mốc-tích-luỹ).
#[utoipa::path(get, path = "/donations/milestones", tag = "Ủng hộ",
    params(MilestonesQ),
    responses((status = 200, body = ApiResponse<MilestonesPage>)))]
pub(crate) async fn milestones(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<MilestonesQ>,
) -> ApiResult<MilestonesPage> {
    let limit = q.limit.unwrap_or(20).clamp(1, PAGE_MAX);
    let offset = q.offset.unwrap_or(0);
    let page = a.shared.store.donate_milestones(limit, offset).await?;
    Ok(Json(MilestonesPage {
        items: page.rows.into_iter().map(Into::into).collect(),
        total: page.total,
        limit,
        offset,
    }))
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct WebhookKeyOut {
    /// Có khoá: webhook nhận giao dịch.
    pub active: bool,
    /// Khoá đang dùng lấy từ đâu: `admin` (trang này), `env` (`GAME_PUBLIC_DONATE_SECRET`); null khi chưa có.
    #[schema(example = "admin")]
    pub source: Option<&'static str>,
    /// Vài ký tự cuối của khoá đang dùng (server không giữ khoá gốc).
    pub hint: Option<String>,
    /// Khoá đặt trên trang này: giờ đặt (ms) và người đặt.
    pub updated_at: Option<u64>,
    pub updated_by: Option<String>,
    /// Server có biến môi trường `GAME_PUBLIC_DONATE_SECRET` (dùng khi xoá khoá trên trang này).
    pub env: bool,
    /// Đường dẫn webhook để dán vào SieuThiCode (sau tên miền của trang web).
    pub path: &'static str,
    pub key_min: usize,
    pub key_max: usize,
}

fn key_out(a: &Admin) -> WebhookKeyOut {
    use game_server::donate::KeySource;
    let s = a.shared.donate_keys.status();
    WebhookKeyOut {
        active: s.source.is_some(),
        source: s.source.map(|k| match k {
            KeySource::Admin => "admin",
            KeySource::Env => "env",
        }),
        hint: s.hint,
        updated_at: s.updated_at,
        updated_by: s.updated_by,
        env: s.env,
        path: game_public_path(),
        key_min: donate::WEBHOOK_KEY_MIN,
        key_max: donate::WEBHOOK_KEY_MAX,
    }
}

/// Khoá webhook SieuThiCode đang dùng (không có khoá gốc).
#[utoipa::path(get, path = "/donations/webhook-key", tag = "Ủng hộ",
    responses((status = 200, body = ApiResponse<WebhookKeyOut>)))]
pub(crate) async fn webhook_key(State(a): State<Admin>) -> ApiResult<WebhookKeyOut> {
    Ok(Json(key_out(&a)))
}

#[derive(Debug, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct WebhookKeyReq {
    /// Khoá mới (cùng chuỗi dán vào SieuThiCode); null hay rỗng: xoá khoá trên trang này (về biến môi trường nếu có).
    #[serde(default)]
    secret: Option<String>,
}

/// Đặt hay xoá khoá webhook SieuThiCode; có hiệu lực ngay, không cần khởi động lại. Server chỉ lưu SHA-256 của khoá;
/// lịch sử thao tác chỉ ghi 4 ký tự cuối.
#[utoipa::path(put, path = "/donations/webhook-key", tag = "Ủng hộ",
    request_body = WebhookKeyReq,
    responses(
        (status = 200, body = ApiResponse<WebhookKeyOut>),
        (status = 400, description = "Khoá ngắn, dài hay có ký tự lạ", body = ApiErrorBody),
    ))]
pub(crate) async fn set_webhook_key(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<WebhookKeyReq>,
) -> ApiResult<WebhookKeyOut> {
    let secret = req
        .secret
        .as_deref()
        .map(str::trim)
        .filter(|s| !s.is_empty());
    let r = async {
        if let Some(s) = secret {
            donate::check_webhook_key(s).map_err(|e| err(ErrorCode::Invalid, e))?;
        }
        game_server::donate::set_webhook_key(&a.shared, secret, &actor.0).await?;
        Ok(key_out(&a))
    }
    .await;
    // Không ghi khoá vào lịch sử thao tác, chỉ 4 ký tự cuối khi khoá hợp lệ.
    let request = match secret {
        Some(s) if donate::check_webhook_key(s).is_ok() => {
            serde_json::json!({ "hint": donate::webhook_key_hint(s) })
        }
        Some(_) => serde_json::json!({ "invalid": true }),
        None => serde_json::json!({ "clear": true }),
    };
    done(&a, &actor, "donation.webhook_key", None, request, r).await
}
