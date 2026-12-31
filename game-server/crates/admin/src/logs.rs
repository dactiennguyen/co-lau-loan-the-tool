//! Lịch sử đập, mở (cả server và theo người chơi, thống kê tỉ lệ thật so với cấu hình), lịch sử đăng nhập (cùng IP),
//! Nhật ký nhân vật (docs/rules/admin.md#lịch-sử-đập-mở, #lịch-sử-đăng-nhập, #nhật-ký-nhân-vật). Server ghi theo lô nên
//! dòng mới nhất có thể trễ chừng một giây.

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use serde_json::Value;
use utoipa::{IntoParams, ToSchema};

use game_core::action::Msg;
use game_core::admin::AdminError;
use game_core::data::Catalog;
use game_core::history::{
    ActionItem, ActionKind, ActionResult, JournalKind, LoginChannel, LoginResult, SessionEnd,
};
use game_core::smith::PLUS_MAX;
use game_storage::{
    ActionFilter, ActionRow, ActionStat, JournalRow, LoginFilter, LoginRow, HISTORY_PAGE_MAX,
};

use super::api::{ApiErrorBody, ApiResponse, Page};
use super::error::{ApiError, ApiResult, PathArg, QueryArg};
use super::history::{character_exists, recorder, RecorderOut, MIN_BATTLES};
use super::Admin;

const DAY_MS: u64 = 86_400_000;

/// Mã lọc `field` theo bảng `all`; rỗng là không lọc.
fn code_of<T: Copy>(
    field: &str,
    v: Option<&str>,
    all: impl Iterator<Item = T> + Clone,
    code: impl Fn(T) -> &'static str,
) -> Result<Option<T>, ApiError> {
    let Some(v) = v.map(str::trim).filter(|s| !s.is_empty()) else {
        return Ok(None);
    };
    all.clone()
        .find(|&k| code(k) == v)
        .map(Some)
        .ok_or_else(|| {
            ApiError::invalid(AdminError::BadFilter {
                field: field.to_string(),
                value: v.to_string(),
                options: all.map(&code).collect::<Vec<_>>().join(", "),
            })
        })
}

/// Chuỗi tìm, tên, IP tối đa chừng này ký tự (như `GET /players?q=`).
pub(crate) const SEARCH_MAX: usize = 50;

pub(crate) fn range(from: Option<u64>, to: Option<u64>) -> Result<(), ApiError> {
    match (from, to) {
        (Some(f), Some(t)) if f >= t => Err(ApiError::invalid(AdminError::FromBeforeTo)),
        _ => Ok(()),
    }
}

/// Số ngày 1–`GAME_LOG_DAYS` (mặc định 7) → mốc bắt đầu.
pub(crate) fn since(a: &Admin, days: Option<u64>) -> Result<(u64, u64), ApiError> {
    let keep = game_server::history_days();
    let days = days.unwrap_or(7);
    if days == 0 || days > keep {
        return Err(ApiError::invalid(AdminError::DaysRange { max: keep }));
    }
    Ok((days, a.now().saturating_sub(days * DAY_MS)))
}

pub(crate) fn limit_of(limit: Option<usize>) -> usize {
    limit.unwrap_or(20).clamp(1, HISTORY_PAGE_MAX)
}

// ---------- Lịch sử đập, mở ----------

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ActionItemOut {
    pub item: u32,
    pub name: String,
    pub qty: u32,
    pub plus: u8,
    pub quality: u8,
    /// Hạn dùng (cải trang): 0 vĩnh viễn, −1 đã hết hạn, 1–65535 số ngày chưa bắt đầu đếm, lớn hơn là ms Unix hết hạn.
    pub term: i64,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ActionOut {
    pub id: u64,
    pub at: u64,
    pub character_id: i64,
    /// Rỗng khi nhân vật không còn.
    pub character_name: String,
    /// `upgrade`, `fuse`, `split`, `transmute`, `reelement`, `ring_merge`, `charm_merge`, `spirit_open`, `spirit_wash`,
    /// `spirit_release`, `gear_wash`, `open`, `craft`, `lucky`.
    #[schema(example = "upgrade")]
    pub kind: &'static str,
    pub kind_name: String,
    /// `success`, `fail`, `downgrade`.
    #[schema(example = "success")]
    pub result: &'static str,
    pub result_name: String,
    /// Món làm (0: công thức ra trang bị ngẫu nhiên mà thất bại).
    pub item: u32,
    pub item_name: String,
    pub slot: Option<u8>,
    pub quality: u8,
    pub element_before: u8,
    pub element_after: u8,
    pub plus_before: u8,
    pub plus_after: u8,
    /// % thành công thật đã dùng; null: việc không bốc tỉ lệ (mở, Lật hình).
    pub rate: Option<u32>,
    /// Số đã bốc 0..100 (thành công khi nhỏ hơn `rate`).
    pub roll: Option<u32>,
    pub xu: u64,
    pub kim: u64,
    pub materials: Vec<ActionItemOut>,
    pub received: Vec<ActionItemOut>,
    pub recipe: Option<u16>,
    pub recipe_name: Option<String>,
    /// Dòng thất bại đã được hoàn (docs/rules/admin.md#hoàn-đồ).
    pub restored: Option<super::restore::RestoredOut>,
}

fn items_out(cat: &Catalog, v: &[ActionItem]) -> Vec<ActionItemOut> {
    v.iter()
        .map(|i| ActionItemOut {
            item: i.item,
            name: super::view::item_name(cat, i.item),
            qty: i.qty,
            plus: i.plus,
            quality: i.quality,
            term: i.term.code(),
        })
        .collect()
}

fn action_out(cat: &Catalog, r: ActionRow) -> ActionOut {
    let a = r.action;
    ActionOut {
        id: r.id,
        at: r.at,
        character_id: r.character_id,
        character_name: r.name,
        kind: a.kind.code(),
        kind_name: game_i18n::vi(&a.kind),
        result: a.result.code(),
        result_name: game_i18n::vi(&a.result),
        item: a.item,
        item_name: if a.item == 0 {
            String::new()
        } else {
            super::view::item_name(cat, a.item)
        },
        slot: a.slot,
        quality: a.quality,
        element_before: a.element_before,
        element_after: a.element_after,
        plus_before: a.plus_before,
        plus_after: a.plus_after,
        rate: a.rate,
        roll: a.roll,
        xu: a.spent.xu,
        kim: a.spent.kim,
        materials: items_out(cat, &a.materials),
        received: items_out(cat, &a.received),
        recipe: a.recipe,
        recipe_name: a
            .recipe
            .and_then(|id| game_core::craft::def(cat, id).map(|c| c.name.clone())),
        restored: None,
    }
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct PlayerActionsQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
    /// Loại việc (`kind` của dòng).
    kind: Option<String>,
    /// `success`, `fail`, `downgrade`.
    result: Option<String>,
    /// ms Unix, `from ≤ at < to`.
    from: Option<u64>,
    to: Option<u64>,
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ActionsQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
    kind: Option<String>,
    result: Option<String>,
    /// Mã nhân vật.
    character_id: Option<i64>,
    /// Tiền tố tên nhân vật, không phân biệt hoa thường.
    name: Option<String>,
    /// Mã món làm.
    item: Option<u32>,
    /// Cấp + sau ≥ số này (0–20).
    min_plus: Option<u8>,
    from: Option<u64>,
    to: Option<u64>,
}

fn action_filter(
    kind: Option<&str>,
    result: Option<&str>,
    from: Option<u64>,
    to: Option<u64>,
) -> Result<ActionFilter, ApiError> {
    range(from, to)?;
    Ok(ActionFilter {
        kind: code_of("kind", kind, ActionKind::all(), ActionKind::code)?,
        result: code_of("result", result, ActionResult::all(), ActionResult::code)?,
        from,
        to,
        ..Default::default()
    })
}

async fn action_page(
    a: &Admin,
    f: ActionFilter,
    limit: usize,
    offset: usize,
) -> ApiResult<Page<ActionOut>> {
    let page = a.shared.store.action_log(&f, limit, offset).await?;
    let cat = a.shared.cat();
    let ids: Vec<u64> = page
        .rows
        .iter()
        .filter(|r| r.action.result != ActionResult::Success)
        .map(|r| r.id)
        .collect();
    let done =
        super::restore::restored(a, game_core::admin::restore::RestoreSource::Action, &ids).await?;
    Ok(Json(Page {
        items: page
            .rows
            .into_iter()
            .map(|r| {
                let id = r.id;
                ActionOut {
                    restored: done
                        .iter()
                        .find(|x| x.row_id == id)
                        .map(super::restore::RestoredOut::of),
                    ..action_out(&cat, r)
                }
            })
            .collect(),
        total: page.total,
        limit,
        offset,
    }))
}

/// Lịch sử đập, mở của một người chơi, mới nhất trước: mỗi việc ở Pháp sư, đập trứng / mở rương, Chế tạo, Lật hình
/// là một dòng.
#[utoipa::path(get, path = "/players/{id}/actions", tag = "Lịch sử",
    params(("id" = i64, Path, description = "Mã nhân vật"), PlayerActionsQ),
    responses(
        (status = 200, body = ApiResponse<Page<ActionOut>>),
        (status = 400, description = "Loại, kết quả hay khoảng giờ sai", body = ApiErrorBody),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
    ))]
pub(crate) async fn player_actions(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
    QueryArg(q): QueryArg<PlayerActionsQ>,
) -> ApiResult<Page<ActionOut>> {
    let f = ActionFilter {
        character_id: Some(id),
        ..action_filter(q.kind.as_deref(), q.result.as_deref(), q.from, q.to)?
    };
    character_exists(&a, id).await?;
    action_page(&a, f, limit_of(q.limit), q.offset.unwrap_or(0)).await
}

/// Lịch sử đập, mở cả server, mới nhất trước. Ví dụ "ai đập lên +10 trở lên hôm nay":
/// `kind=upgrade&result=success&minPlus=10&from=<0 giờ hôm nay>`.
#[utoipa::path(get, path = "/actions", tag = "Lịch sử", params(ActionsQ),
    responses(
        (status = 200, body = ApiResponse<Page<ActionOut>>),
        (status = 400, description = "Tham số sai", body = ApiErrorBody),
    ))]
pub(crate) async fn actions(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<ActionsQ>,
) -> ApiResult<Page<ActionOut>> {
    if q.min_plus.is_some_and(|p| p > PLUS_MAX) {
        return Err(ApiError::invalid(AdminError::PlusRange {
            max: PLUS_MAX.into(),
        }));
    }
    let name = q
        .name
        .as_deref()
        .map(str::trim)
        .filter(|s| !s.is_empty())
        .map(str::to_string);
    if name
        .as_ref()
        .is_some_and(|n| n.chars().count() > SEARCH_MAX)
    {
        return Err(ApiError::invalid(AdminError::SearchTooLong {
            max: SEARCH_MAX as u64,
        }));
    }
    let f = ActionFilter {
        character_id: q.character_id,
        name,
        item: q.item,
        min_plus: q.min_plus,
        ..action_filter(q.kind.as_deref(), q.result.as_deref(), q.from, q.to)?
    };
    action_page(&a, f, limit_of(q.limit), q.offset.unwrap_or(0)).await
}

#[derive(Debug, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct ActionStatsQ {
    /// Số ngày gần nhất (1–`GAME_LOG_DAYS`, mặc định 7).
    days: Option<u64>,
}

/// Một nhóm: tỉ lệ thành công thật so với tỉ lệ đã dùng (trung bình `rate` của các dòng).
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ActionGroupOut {
    #[schema(example = "upgrade")]
    pub kind: &'static str,
    pub kind_name: String,
    /// Cấp + đích (Nâng cấp từ +N−1 lên +N); null với việc khác.
    pub plus: Option<u8>,
    pub count: u64,
    pub success: u64,
    /// Thất bại tụt cấp (Nâng cấp).
    pub downgraded: u64,
    /// % thành công thật trên mọi dòng.
    pub actual: f64,
    /// Số dòng có tỉ lệ; % thật và % đã dùng (trung bình) trên các dòng đó; null khi không dòng nào có tỉ lệ.
    pub rated: u64,
    pub rated_actual: Option<f64>,
    pub configured: Option<f64>,
    /// Khoảng 95% mà % thật nên rơi vào nếu luật đúng (`configured ± 1,96·√(Σp(1−p))/n`).
    pub low: Option<f64>,
    pub high: Option<f64>,
    /// % thật nằm trong khoảng, hay chưa đủ `MIN_BATTLES` dòng để kết luận.
    pub ok: bool,
    pub xu: u64,
    pub kim: u64,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ActionStatsOut {
    pub days: u64,
    pub since: u64,
    pub total: u64,
    pub groups: Vec<ActionGroupOut>,
    pub recorder: RecorderOut,
}

fn group_out(s: &ActionStat) -> ActionGroupOut {
    let pct = |num: u64, den: u64| num as f64 * 100.0 / den.max(1) as f64;
    let n = s.rated as f64;
    let (rated_actual, configured, low, high, ok) = if s.rated == 0 {
        (None, None, None, None, true)
    } else {
        let mean = s.rate_sum as f64 / n;
        // Σp(1−p) với p = rate/100: Σp − Σp².
        let var = (s.rate_sum as f64 / 100.0 - s.rate_sq_sum as f64 / 10_000.0).max(0.0);
        let half = 1.96 * var.sqrt() / n * 100.0;
        let actual = pct(s.rated_success, s.rated);
        let (lo, hi) = ((mean - half).max(0.0), (mean + half).min(100.0));
        let ok = s.rated < MIN_BATTLES || (actual >= lo - 1e-9 && actual <= hi + 1e-9);
        (Some(actual), Some(mean), Some(lo), Some(hi), ok)
    };
    ActionGroupOut {
        kind: s.kind.code(),
        kind_name: game_i18n::vi(&s.kind),
        plus: s.kind.by_plus().then_some(s.plus),
        count: s.count,
        success: s.success,
        downgraded: s.downgraded,
        actual: pct(s.success, s.count),
        rated: s.rated,
        rated_actual,
        configured,
        low,
        high,
        ok,
        xu: s.xu,
        kim: s.kim,
    }
}

/// Tỉ lệ thành công thật trong N ngày so với tỉ lệ đã dùng lúc đập, theo loại việc (Nâng cấp theo từng cấp + đích).
#[utoipa::path(get, path = "/stats/actions", tag = "Lịch sử", params(ActionStatsQ),
    responses(
        (status = 200, body = ApiResponse<ActionStatsOut>),
        (status = 400, description = "Tham số sai", body = ApiErrorBody),
    ))]
pub(crate) async fn action_stats(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<ActionStatsQ>,
) -> ApiResult<ActionStatsOut> {
    let (days, since) = since(&a, q.days)?;
    let stats = a.shared.store.action_stats(since).await?;
    Ok(Json(ActionStatsOut {
        days,
        since,
        total: stats.iter().map(|s| s.count).sum(),
        groups: stats.iter().map(group_out).collect(),
        recorder: recorder(&a),
    }))
}

// ---------- Đăng nhập ----------

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct LoginOut {
    pub id: u64,
    pub at: u64,
    /// Rỗng: Hello bị từ chối (chưa có tài khoản).
    pub username: String,
    #[schema(example = "game")]
    pub channel: &'static str,
    pub channel_name: String,
    /// `ok`, `token`, `bad_token`, `register`, `empty`, `wrong`, `locked`, `unverified`, `captcha`, `server_error`, `old_client`, `bad_protocol`.
    #[schema(example = "ok")]
    pub result: &'static str,
    pub result_name: String,
    pub ip: String,
    /// Giao thức client gửi trong Hello (cổng game).
    pub protocol: Option<u16>,
    pub character_id: Option<i64>,
    pub character_name: Option<String>,
    pub entered_at: Option<u64>,
    pub ended_at: Option<u64>,
    /// `ended_at − at`.
    pub duration_ms: Option<u64>,
    /// `quit`, `disconnected`, `timeout`, `idle`, `refused`, `kicked`, `relogin`.
    pub end_reason: Option<&'static str>,
    pub end_reason_name: Option<String>,
    /// Câu đã gửi client lúc từ chối hay đẩy ra.
    pub end_note: Option<String>,
    /// Máy đã vào game (client báo); `null`: client cũ, chưa vào nhân vật.
    pub device: Option<LoginDeviceOut>,
}

/// Máy của một lần vào game (client tự báo, không tin tuyệt đối).
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct LoginDeviceOut {
    #[schema(example = "android")]
    pub platform: &'static str,
    pub platform_name: String,
    pub model: String,
    pub os: String,
    /// Mã máy đã băm (32 hex); rỗng: client không đọc được.
    pub id: String,
}

fn login_out(r: LoginRow) -> LoginOut {
    LoginOut {
        id: r.id,
        at: r.at,
        username: r.username,
        channel: r.channel.code(),
        channel_name: game_i18n::vi(&r.channel),
        result: r.result.code(),
        result_name: game_i18n::vi(&r.result),
        ip: r.ip,
        protocol: r.protocol,
        character_id: r.character_id,
        character_name: r.character_name,
        entered_at: r.entered_at,
        ended_at: r.ended_at,
        duration_ms: r.ended_at.map(|e| e.saturating_sub(r.at)),
        end_reason: r.end_reason.map(SessionEnd::code),
        end_reason_name: r.end_reason.map(|e| game_i18n::vi(&e)),
        end_note: r.end_note,
        device: r.device.map(|d| LoginDeviceOut {
            platform: d.platform.code(),
            platform_name: game_i18n::vi(&d.platform),
            model: d.model,
            os: d.os,
            id: d.id,
        }),
    }
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct LoginsQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
    /// Tiền tố tên tài khoản hay tên nhân vật đã vào, không phân biệt hoa thường.
    q: Option<String>,
    /// Đúng tên tài khoản.
    username: Option<String>,
    /// Đúng IP.
    ip: Option<String>,
    /// Đúng mã máy đã băm (32 hex).
    device: Option<String>,
    /// `ok`, `token`, `bad_token`, `register`, `empty`, `wrong`, `locked`, `unverified`, `captcha`, `server_error`, `old_client`, `bad_protocol`.
    result: Option<String>,
    /// `game`, `web`.
    channel: Option<String>,
    from: Option<u64>,
    to: Option<u64>,
}

fn trimmed(v: Option<&str>) -> Option<String> {
    v.map(str::trim)
        .filter(|s| !s.is_empty())
        .map(str::to_string)
}

fn login_filter(q: &LoginsQ) -> Result<LoginFilter, ApiError> {
    range(q.from, q.to)?;
    for (field, v) in [
        ("q", &q.q),
        ("username", &q.username),
        ("ip", &q.ip),
        ("device", &q.device),
    ] {
        if v.as_ref().is_some_and(|s| s.chars().count() > SEARCH_MAX) {
            return Err(ApiError::invalid(AdminError::FieldTooLong {
                field: field.to_string(),
                max: SEARCH_MAX as u64,
            }));
        }
    }
    Ok(LoginFilter {
        username: trimmed(q.username.as_deref()).map(|u| game_core::rules::normalize_username(&u)),
        query: trimmed(q.q.as_deref()),
        ip: trimmed(q.ip.as_deref()),
        device_id: trimmed(q.device.as_deref()).map(|d| d.to_ascii_lowercase()),
        result: code_of(
            "result",
            q.result.as_deref(),
            LoginResult::all(),
            LoginResult::code,
        )?,
        channel: code_of(
            "channel",
            q.channel.as_deref(),
            LoginChannel::all(),
            LoginChannel::code,
        )?,
        from: q.from,
        to: q.to,
    })
}

async fn login_page(
    a: &Admin,
    f: LoginFilter,
    limit: usize,
    offset: usize,
) -> ApiResult<Page<LoginOut>> {
    let page = a.shared.store.login_log(&f, limit, offset).await?;
    Ok(Json(Page {
        items: page.rows.into_iter().map(login_out).collect(),
        total: page.total,
        limit,
        offset,
    }))
}

/// Lịch sử đăng nhập cả server, mới nhất trước: mỗi lần đăng nhập (game, web) tới bước kiểm tài khoản, và Hello bị từ
/// chối vì bản game cũ (tên rỗng). Không có mật khẩu.
#[utoipa::path(get, path = "/logins", tag = "Lịch sử", params(LoginsQ),
    responses(
        (status = 200, body = ApiResponse<Page<LoginOut>>),
        (status = 400, description = "Tham số sai", body = ApiErrorBody),
    ))]
pub(crate) async fn logins(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<LoginsQ>,
) -> ApiResult<Page<LoginOut>> {
    let f = login_filter(&q)?;
    login_page(&a, f, limit_of(q.limit), q.offset.unwrap_or(0)).await
}

/// Tài khoản của nhân vật `id`.
async fn username_of(a: &Admin, id: i64) -> Result<String, ApiError> {
    a.shared
        .store
        .player(id)
        .await?
        .map(|(acc, _)| acc.username)
        .ok_or_else(|| ApiError::not_found(AdminError::NoCharacter { id }))
}

/// Lịch sử đăng nhập của tài khoản sở hữu nhân vật `id`.
#[utoipa::path(get, path = "/players/{id}/logins", tag = "Lịch sử",
    params(("id" = i64, Path, description = "Mã nhân vật"), LoginsQ),
    responses(
        (status = 200, body = ApiResponse<Page<LoginOut>>),
        (status = 400, description = "Tham số sai", body = ApiErrorBody),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
    ))]
pub(crate) async fn player_logins(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
    QueryArg(q): QueryArg<LoginsQ>,
) -> ApiResult<Page<LoginOut>> {
    let mut f = login_filter(&q)?;
    f.username = Some(username_of(&a, id).await?);
    login_page(&a, f, limit_of(q.limit), q.offset.unwrap_or(0)).await
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct IpsQ {
    /// Tên tài khoản.
    username: Option<String>,
    /// Số ngày gần nhất (1–`GAME_LOG_DAYS`, mặc định 7).
    days: Option<u64>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct IpAccountOut {
    pub username: String,
    pub count: u64,
    pub last_at: u64,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SharedIpOut {
    pub ip: String,
    /// Mọi tài khoản đã đăng nhập từ IP này trong khoảng (cả tài khoản đang xem), lần cuối mới trước.
    pub accounts: Vec<IpAccountOut>,
    /// Số tài khoản khác tài khoản đang xem.
    pub others: usize,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SharedIpsOut {
    pub username: String,
    pub days: u64,
    pub since: u64,
    /// Các IP tài khoản đã dùng, IP có tài khoản khác trước.
    pub ips: Vec<SharedIpOut>,
}

/// Cùng IP: các IP mà một tài khoản đã đăng nhập trong N ngày, và mọi tài khoản khác đã đăng nhập từ các IP đó.
#[utoipa::path(get, path = "/logins/ips", tag = "Lịch sử", params(IpsQ),
    responses(
        (status = 200, body = ApiResponse<SharedIpsOut>),
        (status = 400, description = "Thiếu tên, số ngày sai", body = ApiErrorBody),
    ))]
pub(crate) async fn login_ips(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<IpsQ>,
) -> ApiResult<SharedIpsOut> {
    let Some(user) = trimmed(q.username.as_deref()) else {
        return Err(ApiError::invalid(AdminError::NeedUsername));
    };
    let user = game_core::rules::normalize_username(&user);
    let (days, since) = since(&a, q.days)?;
    let rows = a.shared.store.login_ips(&user, since).await?;
    let mut ips: Vec<SharedIpOut> = Vec::new();
    for r in rows {
        if ips.last().is_none_or(|g| g.ip != r.ip) {
            ips.push(SharedIpOut {
                ip: r.ip.clone(),
                accounts: Vec::new(),
                others: 0,
            });
        }
        if let Some(g) = ips.last_mut() {
            g.others += usize::from(r.username != user);
            g.accounts.push(IpAccountOut {
                username: r.username,
                count: r.count,
                last_at: r.last_at,
            });
        }
    }
    ips.sort_by_key(|g| std::cmp::Reverse(g.others));
    Ok(Json(SharedIpsOut {
        username: user,
        days,
        since,
        ips,
    }))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DeviceAccountOut {
    pub username: String,
    /// Số lần vào được (mật khẩu, mã ghi nhớ, đăng ký) và không vào được (sai mật khẩu, mã xác nhận, khoá…) từ máy này.
    pub count: u64,
    pub fails: u64,
    pub last_at: u64,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SharedDeviceOut {
    /// Mã máy đã băm.
    pub id: String,
    /// Tên máy, hệ điều hành của lần vào game mới nhất từ máy này.
    pub model: String,
    pub os: String,
    /// Mọi tài khoản đã đăng nhập (vào được hay không) từ máy này trong khoảng (cả tài khoản đang xem), lần cuối mới trước.
    pub accounts: Vec<DeviceAccountOut>,
    /// Số tài khoản khác tài khoản đang xem.
    pub others: usize,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SharedDevicesOut {
    pub username: String,
    pub days: u64,
    pub since: u64,
    /// Các máy tài khoản đã dùng, máy có tài khoản khác trước.
    pub devices: Vec<SharedDeviceOut>,
}

/// Cùng máy: các máy (mã máy đã băm client gửi trong Hello và DeviceReport) mà một tài khoản đã dùng trong N ngày, và mọi tài
/// khoản khác đã đăng nhập từ các máy đó (kể cả lần không vào được, đếm riêng ở `fails`); mã máy đổi khi cài lại hệ điều hành, khôi phục máy,
/// và trên iOS khi gỡ hết app của nhà phát hành.
#[utoipa::path(get, path = "/logins/devices", tag = "Lịch sử", params(IpsQ),
    responses(
        (status = 200, body = ApiResponse<SharedDevicesOut>),
        (status = 400, description = "Thiếu tên, số ngày sai", body = ApiErrorBody),
    ))]
pub(crate) async fn login_devices(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<IpsQ>,
) -> ApiResult<SharedDevicesOut> {
    let Some(user) = trimmed(q.username.as_deref()) else {
        return Err(ApiError::invalid(AdminError::NeedUsername));
    };
    let user = game_core::rules::normalize_username(&user);
    let (days, since) = since(&a, q.days)?;
    let rows = a.shared.store.login_devices(&user, since).await?;
    let mut devices: Vec<SharedDeviceOut> = Vec::new();
    for r in rows {
        if devices.last().is_none_or(|g| g.id != r.device_id) {
            devices.push(SharedDeviceOut {
                id: r.device_id.clone(),
                model: String::new(),
                os: String::new(),
                accounts: Vec::new(),
                others: 0,
            });
        }
        if let Some(g) = devices.last_mut() {
            // Dòng đầu mỗi máy là lần cuối mới nhất (store xếp lần cuối mới trước).
            if g.accounts.is_empty() {
                g.model = r.model;
                g.os = r.os;
            }
            g.others += usize::from(r.username != user);
            g.accounts.push(DeviceAccountOut {
                username: r.username,
                count: r.count,
                fails: r.fails,
                last_at: r.last_at,
            });
        }
    }
    devices.sort_by_key(|g| std::cmp::Reverse(g.others));
    Ok(Json(SharedDevicesOut {
        username: user,
        days,
        since,
        devices,
    }))
}

// ---------- Nhật ký nhân vật ----------

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct JournalOut {
    pub id: u64,
    pub at: u64,
    /// `level`, `exp`, `quest_accept`, `quest_done`, `quest_remove`, `daily_accept`, `daily_done`, `daily_cancel`,
    /// `points`, `points_reset`, `skill`, `skill_reset`, `move_reject`.
    #[schema(example = "level")]
    pub kind: &'static str,
    pub kind_name: String,
    /// Như nguồn của lịch sử đồ (`GET /history/sources`).
    #[schema(example = "quest")]
    pub source: String,
    /// JSON theo `kind` (docs/rules/admin.md#nhật-ký-nhân-vật), thêm `questName`, `skillName` khi có trong dữ liệu.
    #[schema(value_type = Object)]
    pub detail: Value,
}

/// Thêm tên nhiệm vụ, kỹ năng vào `detail` để trang quản trị khỏi tra.
fn named(cat: &Catalog, kind: JournalKind, mut d: Value) -> Value {
    fn put(d: &mut Value, key: &str, name: Option<String>) {
        if let (Some(o), Some(n)) = (d.as_object_mut(), name) {
            o.insert(key.into(), Value::String(n));
        }
    }
    let id = |d: &Value, k: &str| d.get(k).and_then(Value::as_u64).map(|v| v as u32);
    match kind {
        JournalKind::QuestAccepted | JournalKind::QuestDone | JournalKind::QuestRemoved => {
            let n = id(&d, "quest").and_then(|q| cat.quest(q).map(|q| q.name.clone()));
            put(&mut d, "questName", n);
        }
        JournalKind::DailyAccepted | JournalKind::DailyDone | JournalKind::DailyCancelled => {
            let n = id(&d, "quest").and_then(|q| cat.daily.quest(q).map(|q| q.name.clone()));
            put(&mut d, "questName", n);
        }
        JournalKind::Skill => {
            let n = id(&d, "skill").and_then(|s| cat.skill(s).map(|s| s.name.clone()));
            put(&mut d, "skillName", n);
        }
        JournalKind::MoveReject => {
            let n = id(&d, "map").and_then(|m| cat.map(m as u16).map(|m| m.name.clone()));
            put(&mut d, "mapName", n);
        }
        JournalKind::SkillReset => {
            if let Some(list) = d.get_mut("skills").and_then(Value::as_array_mut) {
                for s in list {
                    let n = id(s, "skill").and_then(|x| cat.skill(x).map(|x| x.name.clone()));
                    put(s, "skillName", n);
                }
            }
        }
        _ => {}
    }
    d
}

fn journal_out(cat: &Catalog, r: JournalRow) -> JournalOut {
    JournalOut {
        id: r.id,
        at: r.at,
        kind: r.kind.code(),
        kind_name: game_i18n::vi(&r.kind),
        source: r.source,
        detail: named(cat, r.kind, r.detail),
    }
}

/// Nhật ký một nhân vật, mới nhất trước: đổi cấp, EXP ngoài trận, nhiệm vụ, nhiệm vụ ngày, điểm tiềm năng, kỹ năng,
/// Tẩy điểm (cả việc quản trị viên sửa, nguồn `admin`).
#[utoipa::path(get, path = "/players/{id}/journal", tag = "Lịch sử",
    params(("id" = i64, Path, description = "Mã nhân vật"), PlayerActionsQ),
    responses(
        (status = 200, body = ApiResponse<Page<JournalOut>>),
        (status = 400, description = "Loại hay khoảng giờ sai", body = ApiErrorBody),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
    ))]
pub(crate) async fn journal(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
    QueryArg(q): QueryArg<PlayerActionsQ>,
) -> ApiResult<Page<JournalOut>> {
    range(q.from, q.to)?;
    let kind = code_of(
        "kind",
        q.kind.as_deref(),
        JournalKind::all(),
        JournalKind::code,
    )?;
    character_exists(&a, id).await?;
    let (limit, offset) = (limit_of(q.limit), q.offset.unwrap_or(0));
    let page = a
        .shared
        .store
        .journal_log(id, kind, (q.from, q.to), limit, offset)
        .await?;
    let cat = a.shared.cat();
    Ok(Json(Page {
        items: page
            .rows
            .into_iter()
            .map(|r| journal_out(&cat, r))
            .collect(),
        total: page.total,
        limit,
        offset,
    }))
}

// ---------- Nhãn ----------

#[derive(Serialize, ToSchema)]
pub struct LabelOut {
    pub code: &'static str,
    pub name: String,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct LabelsOut {
    pub action_kinds: Vec<LabelOut>,
    pub action_results: Vec<LabelOut>,
    pub login_results: Vec<LabelOut>,
    pub login_channels: Vec<LabelOut>,
    pub session_ends: Vec<LabelOut>,
    pub journal_kinds: Vec<LabelOut>,
}

fn labels<T: Msg + Copy>(
    all: impl Iterator<Item = T>,
    code: impl Fn(T) -> &'static str,
) -> Vec<LabelOut> {
    all.map(|k| LabelOut {
        code: code(k),
        name: game_i18n::vi(&k),
    })
    .collect()
}

/// Mã và tên tiếng Việt của loại việc, kết quả, lý do… dùng trong bộ lọc các lịch sử.
#[utoipa::path(get, path = "/history/labels", tag = "Lịch sử",
    responses((status = 200, body = ApiResponse<LabelsOut>)))]
pub(crate) async fn history_labels() -> Json<LabelsOut> {
    Json(LabelsOut {
        action_kinds: labels(ActionKind::all(), ActionKind::code),
        action_results: labels(ActionResult::all(), ActionResult::code),
        login_results: labels(LoginResult::all(), LoginResult::code),
        login_channels: labels(LoginChannel::all(), LoginChannel::code),
        session_ends: labels(SessionEnd::all(), SessionEnd::code),
        journal_kinds: labels(JournalKind::all(), JournalKind::code),
    })
}
