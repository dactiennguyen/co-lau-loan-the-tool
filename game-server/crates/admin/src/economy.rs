//! Dòng tiền server (docs/rules/admin.md#dòng-tiền-server): mỗi ngày bao nhiêu Xu, Xu khóa, Ken được tạo ra và mất
//! đi, theo nguồn của lịch sử đồ (`item_log`), và ai lãi, lỗ nhiều nhất. Đọc lịch sử đồ nên chỉ có `GAME_LOG_DAYS` ngày.

use std::collections::BTreeMap;

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::AdminError;
use game_core::wallet::Currency;

use super::api::{ApiErrorBody, ApiResponse};
use super::error::{ApiError, ApiResult, QueryArg};
use super::metrics::{ymd, DAY_MS, VN_MS};
use super::Admin;

pub const DAYS_DEFAULT: u64 = 14;
pub const TOP_DEFAULT: usize = 20;
pub const TOP_MAX: usize = 100;

/// `days` ngày Việt Nam kết thúc ở ngày của `now`: (ngày đầu, ms Unix lúc bắt đầu ngày đầu).
pub(crate) fn window(now: u64, days: u64) -> (i64, u64) {
    let today = game_storage::vn_day(now);
    let first = today - days as i64 + 1;
    (first, (first * DAY_MS - VN_MS).max(0) as u64)
}

/// `xu`, `xuKhoa`, `luong` (hay mã món 40, 41, 42).
pub(crate) fn currency(s: Option<&str>) -> Result<Currency, ApiError> {
    let s = s.map(str::trim).filter(|s| !s.is_empty()).unwrap_or("xu");
    let c = match s {
        "xu" | "40" => Some(Currency::Xu),
        "xuKhoa" | "41" => Some(Currency::XuKhoa),
        "luong" | "42" => Some(Currency::Luong),
        _ => None,
    };
    c.ok_or_else(|| {
        ApiError::invalid(AdminError::BadCurrency {
            value: s.chars().take(20).collect(),
        })
    })
}

pub(crate) fn currency_key(c: Currency) -> &'static str {
    match c {
        Currency::Xu => "xu",
        Currency::XuKhoa => "xuKhoa",
        Currency::Luong => "luong",
    }
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct EconomyQ {
    /// Số ngày gần nhất, tính cả hôm nay theo giờ Việt Nam (1–`GAME_LOG_DAYS`, mặc định 14).
    days: Option<u64>,
    /// `xu` (mặc định), `xuKhoa`, `luong`.
    currency: Option<String>,
    /// Số người lãi, lỗ nhiều nhất (1–100, mặc định 20).
    top: Option<usize>,
}

#[derive(Debug, Default, Clone, Copy, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct FlowTotals {
    /// Tổng được (+).
    pub created: u64,
    /// Tổng mất (-), số dương.
    pub destroyed: u64,
    pub net: i64,
}

impl FlowTotals {
    pub(crate) fn add(&mut self, created: u64, destroyed: u64) {
        self.created += created;
        self.destroyed += destroyed;
        self.net = self.created as i64 - self.destroyed as i64;
    }
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct EconomyDay {
    /// `yyyy-MM-dd` (giờ Việt Nam).
    pub day: String,
    pub created: u64,
    pub destroyed: u64,
    pub net: i64,
    /// Chỉ với Xu: Xu thưởng trận theo bảng trận (`battle_log.xu`), để đối chiếu nguồn `battle`.
    pub battle_xu: Option<u64>,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SourceFlow {
    #[schema(example = "shop")]
    pub source: String,
    pub created: u64,
    pub destroyed: u64,
    pub net: i64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DaySourceFlow {
    pub day: String,
    pub source: String,
    pub created: u64,
    pub destroyed: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct HolderOut {
    pub character_id: i64,
    /// Rỗng khi nhân vật đã bị xoá.
    pub name: String,
    pub created: u64,
    pub destroyed: u64,
    pub net: i64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct EconomyOut {
    pub days: u64,
    /// ms Unix lúc bắt đầu ngày đầu tiên (giờ Việt Nam).
    pub since: u64,
    /// `xu`, `xuKhoa`, `luong`.
    pub currency: &'static str,
    /// Mã món của tiền (40, 41, 42).
    pub item: u32,
    pub name: String,
    pub totals: FlowTotals,
    /// Đúng `days` ngày, cũ trước; ngày không có dòng là 0.
    pub daily: Vec<EconomyDay>,
    /// Theo nguồn, nhiều nhất (được + mất) trước.
    pub by_source: Vec<SourceFlow>,
    /// Theo (ngày, nguồn), chỉ các nhóm có số (cho biểu đồ chồng).
    pub daily_by_source: Vec<DaySourceFlow>,
    /// Lãi nhiều nhất trước (chỉ người lãi).
    pub gainers: Vec<HolderOut>,
    /// Lỗ nhiều nhất trước (chỉ người lỗ).
    pub losers: Vec<HolderOut>,
    /// `GAME_LOG_DAYS`.
    pub keep_days: u64,
}

fn holder(h: game_storage::MoneyHolder) -> HolderOut {
    HolderOut {
        net: h.net(),
        character_id: h.character_id,
        name: h.name,
        created: h.created,
        destroyed: h.destroyed,
    }
}

/// Dòng tiền server: tiền được tạo ra và mất đi mỗi ngày theo nguồn, người lãi và lỗ nhiều nhất.
#[utoipa::path(get, path = "/stats/economy", tag = "Lịch sử", params(EconomyQ),
    responses(
        (status = 200, body = ApiResponse<EconomyOut>),
        (status = 400, description = "Tham số sai", body = ApiErrorBody),
    ))]
pub(crate) async fn economy(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<EconomyQ>,
) -> ApiResult<EconomyOut> {
    let keep = game_server::history_days();
    let days = q.days.unwrap_or(DAYS_DEFAULT.min(keep));
    if days == 0 || days > keep {
        return Err(ApiError::invalid(AdminError::DaysRange { max: keep }));
    }
    let top = q.top.unwrap_or(TOP_DEFAULT);
    if !(1..=TOP_MAX).contains(&top) {
        return Err(ApiError::invalid(AdminError::StatRange {
            field: "top".into(),
            min: 1,
            max: TOP_MAX as u64,
        }));
    }
    let c = currency(q.currency.as_deref())?;
    let (first, since) = window(a.now(), days);
    let e = a.shared.store.economy(c.item_id(), since, top).await?;

    let mut totals = FlowTotals::default();
    let mut per_day: BTreeMap<i64, FlowTotals> = BTreeMap::new();
    let mut per_source: BTreeMap<String, FlowTotals> = BTreeMap::new();
    let mut daily_by_source = Vec::new();
    for f in e.flows.iter().filter(|f| f.day >= first) {
        totals.add(f.created, f.destroyed);
        per_day
            .entry(f.day)
            .or_default()
            .add(f.created, f.destroyed);
        per_source
            .entry(f.source.clone())
            .or_default()
            .add(f.created, f.destroyed);
        daily_by_source.push(DaySourceFlow {
            day: ymd(f.day),
            source: f.source.clone(),
            created: f.created,
            destroyed: f.destroyed,
        });
    }
    let battle: BTreeMap<i64, u64> = e.battle_xu.into_iter().collect();
    let daily = (first..first + days as i64)
        .map(|d| {
            let t = per_day.get(&d).copied().unwrap_or_default();
            EconomyDay {
                day: ymd(d),
                created: t.created,
                destroyed: t.destroyed,
                net: t.net,
                battle_xu: (c == Currency::Xu).then(|| battle.get(&d).copied().unwrap_or(0)),
            }
        })
        .collect();
    let mut by_source: Vec<SourceFlow> = per_source
        .into_iter()
        .map(|(source, t)| SourceFlow {
            source,
            created: t.created,
            destroyed: t.destroyed,
            net: t.net,
        })
        .collect();
    by_source.sort_by(|x, y| {
        (y.created + y.destroyed)
            .cmp(&(x.created + x.destroyed))
            .then_with(|| x.source.cmp(&y.source))
    });
    Ok(Json(EconomyOut {
        days,
        since,
        currency: currency_key(c),
        item: c.item_id(),
        name: game_i18n::vi(&c),
        totals,
        daily,
        by_source,
        daily_by_source,
        gainers: e.gainers.into_iter().map(holder).collect(),
        losers: e.losers.into_iter().map(holder).collect(),
        keep_days: keep,
    }))
}
