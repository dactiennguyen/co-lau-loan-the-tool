//! Thống kê mã quà tặng (docs/rules/admin.md#thống-kê-mã-quà-tặng): lượt nhập theo ngày, từng mã dùng chung, từng lô,
//! thư quà chưa bấm nhận, tiền đã phát theo quà hiện tại của mã. Chỉ đọc.

use std::collections::HashMap;

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::common::Date;
use game_core::giftcode::GiftCode;
use game_storage::{vn_day, GiftKeyStat};

use super::api::ApiResponse;
use super::error::{ApiResult, QueryArg};
use super::Admin;

/// Số ngày của biểu đồ: mặc định 30, tối đa 90.
pub const DAYS_DEFAULT: u32 = 30;
pub const DAYS_MAX: u32 = 90;

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub struct StatsQ {
    /// Số ngày gần nhất của biểu đồ (mặc định 30, 1–90), tính cả hôm nay (giờ Việt Nam).
    pub days: Option<u32>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GiftDayOut {
    /// `yyyy-MM-dd` giờ Việt Nam.
    pub day: String,
    /// Lượt nhập mã dùng chung.
    pub shared: u64,
    /// Lượt nhập mã của lô.
    pub batch: u64,
}

/// Tiền và số món một lần nhập được (theo quà hiện tại của mã hay lô).
#[derive(Serialize, ToSchema, Default, Clone, Copy)]
#[serde(rename_all = "camelCase")]
pub struct GiftMoneyOut {
    pub xu: u64,
    pub xu_khoa: u64,
    pub luong: u64,
    /// Tổng số lượng vật phẩm.
    pub items: u64,
}

impl GiftMoneyOut {
    fn of(g: &GiftCode) -> Self {
        GiftMoneyOut {
            xu: g.xu,
            xu_khoa: g.xu_khoa,
            luong: g.luong,
            items: g.items.iter().map(|i| i.qty as u64).sum(),
        }
    }

    fn times(self, n: u64) -> Self {
        GiftMoneyOut {
            xu: self.xu.saturating_mul(n),
            xu_khoa: self.xu_khoa.saturating_mul(n),
            luong: self.luong.saturating_mul(n),
            items: self.items.saturating_mul(n),
        }
    }

    fn add(self, o: Self) -> Self {
        GiftMoneyOut {
            xu: self.xu.saturating_add(o.xu),
            xu_khoa: self.xu_khoa.saturating_add(o.xu_khoa),
            luong: self.luong.saturating_add(o.luong),
            items: self.items.saturating_add(o.items),
        }
    }
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GiftCodeStatOut {
    pub code: String,
    /// Còn trong cấu hình đang chạy (mã đã bỏ thì `false`, quà không tính được).
    pub active: bool,
    /// Số nhân vật đã nhập được, cả người đã xoá thư.
    pub used: u64,
    /// Tổng lượt của mã; 0 là không giới hạn.
    pub max_uses: u32,
    /// Thư quà còn trong hòm thư mà chưa bấm nhận.
    pub unclaimed: u64,
    /// Lần nhập gần nhất có giờ, ms Unix.
    pub last_at: Option<u64>,
    /// Quà đã phát = lượt × quà hiện tại của mã.
    pub given: GiftMoneyOut,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GiftBatchStatOut {
    pub id: i64,
    pub name: String,
    pub disabled: bool,
    pub total: u64,
    pub used: u64,
    pub unclaimed: u64,
    pub last_at: Option<u64>,
    pub given: GiftMoneyOut,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GiftTotalsOut {
    /// Lượt nhập mã dùng chung (cả mã đã bỏ).
    pub shared: u64,
    /// Lượt nhập mã của lô.
    pub batch: u64,
    pub today: u64,
    /// 7 ngày gần nhất, tính cả hôm nay.
    pub week: u64,
    pub unclaimed: u64,
    /// Mã dùng chung đang chạy (chưa hết hạn, còn lượt).
    pub active_codes: u64,
    pub given: GiftMoneyOut,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GiftStatsOut {
    pub totals: GiftTotalsOut,
    /// Mỗi ngày một dòng (cả ngày không có lượt nào), cũ trước.
    pub days: Vec<GiftDayOut>,
    /// Mã dùng chung: mã đang có trong cấu hình rồi mã đã bỏ mà có người nhận; nhiều lượt trước.
    pub codes: Vec<GiftCodeStatOut>,
    /// Lô mã, mới trước.
    pub batches: Vec<GiftBatchStatOut>,
}

fn ymd(d: Date) -> String {
    format!("{:04}-{:02}-{:02}", d.year, d.month, d.day)
}

/// Thống kê mã quà tặng.
#[utoipa::path(get, path = "/gift-codes/stats", tag = "Thư và thông báo", params(StatsQ),
    responses((status = 200, body = ApiResponse<GiftStatsOut>)))]
pub(crate) async fn stats(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<StatsQ>,
) -> ApiResult<GiftStatsOut> {
    let now = game_core::common::time::now_ms();
    Ok(Json(build(&a, q.days.unwrap_or(DAYS_DEFAULT), now).await?))
}

pub(crate) async fn build(
    a: &Admin,
    days: u32,
    now: u64,
) -> Result<GiftStatsOut, super::error::ApiError> {
    let days = days.clamp(1, DAYS_MAX) as i64;
    let today = vn_day(now);
    let first = today - days + 1;
    // Đầu ngày giờ Việt Nam, ms Unix; đọc ít nhất 7 ngày cho ô "7 ngày".
    let since = (first.min(today - 6) * 86_400_000 - 7 * 3_600_000).max(0) as u64;
    let st = a.shared.store.gift_stats(since).await?;
    let batches = a.shared.store.gift_batches().await?;
    let cat = a.shared.cat();
    let td = Date::from_days(today);

    let by_key: HashMap<&str, &GiftKeyStat> = st.keys.iter().map(|k| (k.key.as_str(), k)).collect();
    let mut totals = GiftTotalsOut {
        shared: 0,
        batch: 0,
        today: 0,
        week: 0,
        unclaimed: 0,
        active_codes: 0,
        given: GiftMoneyOut::default(),
    };

    let mut codes = Vec::new();
    for g in &cat.gift_codes {
        let key = game_core::giftcode::mail_key(&g.code);
        let s = by_key.get(key.as_str());
        let used = s.map_or(0, |s| s.used);
        let expired = g
            .until
            .as_deref()
            .and_then(Date::parse)
            .is_some_and(|end| td > end);
        if !expired && (g.max_uses == 0 || used < g.max_uses as u64) {
            totals.active_codes += 1;
        }
        codes.push(GiftCodeStatOut {
            code: g.code.clone(),
            active: true,
            used,
            max_uses: g.max_uses,
            unclaimed: s.map_or(0, |s| s.unclaimed),
            last_at: s.and_then(|s| s.last_at),
            given: GiftMoneyOut::of(g).times(used),
        });
    }
    for k in &st.keys {
        let Some(code) = k.key.strip_prefix(game_storage::GIFT_KEY) else {
            continue;
        };
        if cat.gift_codes.iter().any(|g| g.code == code) {
            continue;
        }
        codes.push(GiftCodeStatOut {
            code: code.to_string(),
            active: false,
            used: k.used,
            max_uses: 0,
            unclaimed: k.unclaimed,
            last_at: k.last_at,
            given: GiftMoneyOut::default(),
        });
    }
    codes.sort_by(|x, y| y.used.cmp(&x.used).then_with(|| x.code.cmp(&y.code)));
    for c in &codes {
        totals.shared += c.used;
        totals.unclaimed += c.unclaimed;
        totals.given = totals.given.add(c.given);
    }

    let batches: Vec<GiftBatchStatOut> = batches
        .into_iter()
        .map(|b| {
            let key = format!("{}{}", game_storage::BATCH_KEY, b.id);
            let s = by_key.get(key.as_str());
            // Lượt của lô là số mã đã dùng (mỗi mã một lần cả server).
            GiftBatchStatOut {
                given: GiftMoneyOut::of(&b.template).times(b.used),
                id: b.id,
                name: b.name,
                disabled: b.disabled,
                total: b.total,
                used: b.used,
                unclaimed: s.map_or(0, |s| s.unclaimed),
                last_at: s.and_then(|s| s.last_at),
            }
        })
        .collect();
    for b in &batches {
        totals.batch += b.used;
        totals.unclaimed += b.unclaimed;
        totals.given = totals.given.add(b.given);
    }

    let mut per_day: HashMap<i64, (u64, u64)> = HashMap::new();
    for &(d, batch, n) in &st.daily {
        let e = per_day.entry(d).or_default();
        if batch {
            e.1 += n;
        } else {
            e.0 += n;
        }
    }
    for (&d, &(shared, batch)) in &per_day {
        if d == today {
            totals.today += shared + batch;
        }
        if d > today - 7 && d <= today {
            totals.week += shared + batch;
        }
    }
    let days_out: Vec<GiftDayOut> = (first..=today)
        .map(|d| {
            let (shared, batch) = per_day.get(&d).copied().unwrap_or_default();
            GiftDayOut {
                day: ymd(Date::from_days(d)),
                shared,
                batch,
            }
        })
        .collect();

    Ok(GiftStatsOut {
        totals,
        days: days_out,
        codes,
        batches,
    })
}
