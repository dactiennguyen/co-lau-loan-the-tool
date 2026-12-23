//! Số liệu vận hành (`docs/rules/admin.md#số-liệu-vận-hành`): người online theo giờ, người vào game và đăng ký mỗi ngày,
//! giữ chân người chơi sau 1, 7, 30 ngày.

use std::collections::BTreeMap;

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::common::Date;

use super::api::ApiResponse;
use super::error::{ApiError, ApiResult, QueryArg};
use super::Admin;

pub const DAYS_DEFAULT: u32 = 30;
pub const DAYS_MAX: u32 = 90;
/// Số giờ của biểu đồ online theo giờ.
pub const HOURS: u64 = 48;
use game_core::common::time::HOUR_MS;
pub(crate) const DAY_MS: i64 = 86_400_000;
/// Giờ Việt Nam lệch UTC (ms).
pub(crate) const VN_MS: i64 = 7 * 3_600_000;

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub struct MetricsQ {
    /// Số ngày gần nhất (mặc định 30, 1–90), tính cả hôm nay (giờ Việt Nam).
    pub days: Option<u32>,
}

#[derive(Debug, Serialize, ToSchema, PartialEq)]
pub struct HourOut {
    /// Đầu giờ, ms Unix.
    pub at: u64,
    /// Số người online lớn nhất và trung bình của các mẫu trong giờ (mẫu mỗi 5 phút).
    pub max: u32,
    pub avg: f64,
}

#[derive(Debug, Serialize, ToSchema, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct DayOut {
    /// `yyyy-MM-dd` giờ Việt Nam.
    pub day: String,
    /// Số tài khoản đăng nhập trong ngày.
    pub active: u32,
    /// Số tài khoản đăng ký trong ngày.
    pub signups: u32,
    /// Số người online lớn nhất trong ngày (mẫu 5 phút; hôm nay tính cả số đang online); `null` khi không có mẫu.
    pub peak_online: Option<u32>,
}

#[derive(Debug, Serialize, ToSchema, PartialEq)]
pub struct CohortOut {
    /// Ngày đăng ký, `yyyy-MM-dd`.
    pub day: String,
    /// Số tài khoản đăng ký ngày đó.
    pub size: u32,
    /// Bao nhiêu người trong số đó vào game đúng 1, 7, 30 ngày sau; `null` khi ngày đó chưa hết (hôm nay hay sau nữa).
    pub d1: Option<u32>,
    pub d7: Option<u32>,
    pub d30: Option<u32>,
}

#[derive(Debug, Serialize, ToSchema)]
pub struct MetricsOut {
    /// ms Unix lúc đọc.
    pub now: u64,
    /// Số người đang online.
    pub online: u32,
    /// 48 giờ gần nhất, cũ trước; giờ không có mẫu thì không có dòng.
    pub hourly: Vec<HourOut>,
    /// Đúng `days` ngày, kết thúc hôm nay, cũ trước.
    pub daily: Vec<DayOut>,
    /// Cùng các ngày của `daily`.
    pub retention: Vec<CohortOut>,
}

pub(crate) fn ymd(day: i64) -> String {
    let d = Date::from_days(day);
    format!("{:04}-{:02}-{:02}", d.year, d.month, d.day)
}

/// Ngày Việt Nam của mốc `at` (ms).
fn vn_day(at: u64) -> i64 {
    (at as i64 + VN_MS).div_euclid(DAY_MS)
}

/// Số liệu vận hành.
#[utoipa::path(get, path = "/metrics", tag = "Tổng quan", params(MetricsQ),
    responses((status = 200, body = ApiResponse<MetricsOut>)))]
pub(crate) async fn metrics(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<MetricsQ>,
) -> ApiResult<MetricsOut> {
    Ok(Json(build(&a, q.days.unwrap_or(DAYS_DEFAULT)).await?))
}

pub(crate) async fn build(a: &Admin, days: u32) -> Result<MetricsOut, ApiError> {
    let now = a.now();
    let today = (a.shared.today)().days();
    let days = days.clamp(1, DAYS_MAX) as i64;
    let first = today - days + 1;
    let store = &a.shared.store;

    // Mẫu từ đầu ngày đầu tiên (giờ Việt Nam) hay từ 48 giờ trước, lấy mốc sớm hơn.
    let hour_from = (now - now % HOUR_MS).saturating_sub((HOURS - 1) * HOUR_MS);
    let day_from = (first * DAY_MS - VN_MS).max(0) as u64;
    let samples = store.online_samples(day_from.min(hour_from), now).await?;

    let mut hours: BTreeMap<u64, (u32, u64, u32)> = BTreeMap::new(); // giờ → (max, tổng, số mẫu)
    let mut peaks: BTreeMap<i64, u32> = BTreeMap::new();
    for &(at, n) in &samples {
        if at >= hour_from {
            let h = hours.entry(at - at % HOUR_MS).or_default();
            h.0 = h.0.max(n);
            h.1 += n as u64;
            h.2 += 1;
        }
        let p = peaks.entry(vn_day(at)).or_default();
        *p = (*p).max(n);
    }
    let hourly = hours
        .into_iter()
        .map(|(at, (max, sum, count))| HourOut {
            at,
            max,
            avg: (sum as f64 / count as f64 * 10.0).round() / 10.0,
        })
        .collect();

    let counts: BTreeMap<i64, _> = store
        .day_counts(first, today)
        .await?
        .into_iter()
        .map(|c| (c.day, c))
        .collect();
    let cohorts: BTreeMap<i64, _> = store
        .cohorts(first, today)
        .await?
        .into_iter()
        .map(|c| (c.day, c))
        .collect();

    let online = a.shared.presence.online().min(u32::MAX as usize) as u32;
    let p = peaks.entry(today).or_default();
    *p = (*p).max(online);

    let mut daily = Vec::new();
    let mut retention = Vec::new();
    for day in first..=today {
        let c = counts.get(&day).copied().unwrap_or_default();
        daily.push(DayOut {
            day: ymd(day),
            active: c.active,
            signups: c.signups,
            peak_online: peaks.get(&day).copied(),
        });
        let k = cohorts.get(&day).copied().unwrap_or_default();
        let after = |n: i64, v: u32| (day + n < today).then_some(v);
        retention.push(CohortOut {
            day: ymd(day),
            size: k.size,
            d1: after(1, k.d1),
            d7: after(7, k.d7),
            d30: after(30, k.d30),
        });
    }

    Ok(MetricsOut {
        now,
        online,
        hourly,
        daily,
        retention,
    })
}
