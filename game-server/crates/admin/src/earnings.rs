//! Thu nhập một người chơi theo thời gian (docs/rules/admin.md#thu-nhập-người-chơi): Xu, Xu khóa, Ken và số món được,
//! mất theo từng ngày (hay giờ) Việt Nam, theo nguồn, món nhận nhiều nhất, cùng số trận và EXP. Đọc lịch sử đồ
//! (`item_log`) và trận (`battle_log`) nên chỉ có `GAME_LOG_DAYS` ngày.

use std::collections::BTreeMap;

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::AdminError;
use game_core::wallet::Currency;
use game_storage::{vn_bucket, PlayerBattles};

use super::api::{ApiErrorBody, ApiResponse};
use super::economy::FlowTotals;
use super::error::{ApiError, ApiResult, PathArg, QueryArg};
use super::metrics::{ymd, DAY_MS, VN_MS};
use super::Admin;

pub const HOUR_MS: u64 = 3_600_000;
/// Khoảng ngắn hơn hay bằng chừng này thì chia theo giờ, dài hơn thì theo ngày.
pub const HOURLY_MAX_MS: u64 = 2 * DAY_MS as u64;
/// Số món nhận nhiều nhất trả về.
pub const TOP_ITEMS: usize = 20;

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct EarningsQ {
    /// ms Unix lúc bắt đầu (tính cả). Không gửi cả hai: hôm nay theo giờ Việt Nam; gửi một: khoảng một ngày.
    from: Option<u64>,
    /// ms Unix lúc kết thúc (không tính).
    to: Option<u64>,
}

/// Tiền, đồ, trận trong một khoảng.
#[derive(Debug, Default, Clone, Copy, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct EarningsSum {
    pub xu: FlowTotals,
    pub xu_khoa: FlowTotals,
    /// Ken.
    pub luong: FlowTotals,
    /// Số món (không phải tiền) nhận được, cộng số lượng.
    pub items_in: u64,
    /// Số món mất đi.
    pub items_out: u64,
    pub battles: u64,
    pub won: u64,
    /// Tổng EXP được.
    pub exp_gained: u64,
    /// Tổng EXP mất khi thua, số dương.
    pub exp_lost: u64,
}

impl EarningsSum {
    fn add_flow(&mut self, item_id: u32, created: u64, destroyed: u64) {
        match Currency::of_item(item_id) {
            Some(Currency::Xu) => self.xu.add(created, destroyed),
            Some(Currency::XuKhoa) => self.xu_khoa.add(created, destroyed),
            Some(Currency::Luong) => self.luong.add(created, destroyed),
            None => {
                self.items_in += created;
                self.items_out += destroyed;
            }
        }
    }

    fn add_battles(&mut self, b: &PlayerBattles) {
        self.battles += b.battles;
        self.won += b.won;
        self.exp_gained += b.exp_gained;
        self.exp_lost += b.exp_lost;
    }
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct EarningsRow {
    /// ms Unix lúc bắt đầu ô (đầu giờ hay nửa đêm giờ Việt Nam; ô đầu có thể bắt đầu trước `from`).
    pub start: u64,
    /// `yyyy-MM-dd` (theo ngày) hay `yyyy-MM-dd HH:00` (theo giờ), giờ Việt Nam.
    #[schema(example = "2026-12-11")]
    pub label: String,
    #[serde(flatten)]
    pub sum: EarningsSum,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SourceEarnings {
    #[schema(example = "battle")]
    pub source: String,
    pub xu: FlowTotals,
    pub xu_khoa: FlowTotals,
    pub luong: FlowTotals,
    pub items_in: u64,
    pub items_out: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ItemQty {
    pub item: u32,
    pub name: String,
    pub qty: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct EarningsOut {
    pub character_id: i64,
    pub from: u64,
    pub to: u64,
    /// `hour` khi `to − from` ≤ 2 ngày, không thì `day`.
    #[schema(example = "day")]
    pub bucket: &'static str,
    pub bucket_ms: u64,
    pub totals: EarningsSum,
    /// Mỗi ô một dòng, cũ trước, ô không có gì là 0.
    pub rows: Vec<EarningsRow>,
    /// Theo nguồn của lịch sử đồ, nhiều Xu và Xu khóa nhất trước (rồi Ken, rồi số món).
    pub by_source: Vec<SourceEarnings>,
    /// Món (không phải tiền) nhận nhiều nhất, tối đa 20.
    pub top_items: Vec<ItemQty>,
    /// `GAME_LOG_DAYS`.
    pub keep_days: u64,
}

/// Khoảng `[from, to)` hợp lệ: mặc định hôm nay theo giờ Việt Nam; trong `keep` ngày gần nhất.
pub(crate) fn range(
    now: u64,
    keep: u64,
    from: Option<u64>,
    to: Option<u64>,
) -> Result<(u64, u64), ApiError> {
    let day = DAY_MS as u64;
    let (from, to) = match (from, to) {
        (Some(f), Some(t)) => (f, t),
        (Some(f), None) => (f, f.saturating_add(day)),
        (None, Some(t)) => (t.saturating_sub(day), t),
        (None, None) => {
            let today = super::economy::window(now, 1).1;
            (today, today + day)
        }
    };
    if from >= to {
        return Err(ApiError::invalid(AdminError::FromBeforeTo));
    }
    let span = keep.saturating_mul(day);
    if from < now.saturating_sub(span) || to - from > span {
        return Err(ApiError::invalid(AdminError::HistoryRange { days: keep }));
    }
    Ok((from, to))
}

/// Ô `b` (chia `bucket_ms`): lúc bắt đầu và nhãn.
fn bucket_of(b: i64, bucket_ms: u64) -> (u64, String) {
    let start = (b * bucket_ms as i64 - VN_MS).max(0) as u64;
    let label = if bucket_ms == HOUR_MS {
        format!("{} {:02}:00", ymd(b.div_euclid(24)), b.rem_euclid(24))
    } else {
        ymd(b)
    };
    (start, label)
}

/// Thu nhập của một người chơi theo thời gian: tiền, đồ được mất theo ngày (hay giờ), theo nguồn, món nhận nhiều nhất,
/// trận và EXP.
#[utoipa::path(get, path = "/players/{id}/earnings", tag = "Lịch sử",
    params(("id" = i64, Path, description = "Mã nhân vật"), EarningsQ),
    responses(
        (status = 200, body = ApiResponse<EarningsOut>),
        (status = 400, description = "Khoảng thời gian sai", body = ApiErrorBody),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
    ))]
pub(crate) async fn earnings(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
    QueryArg(q): QueryArg<EarningsQ>,
) -> ApiResult<EarningsOut> {
    let keep = game_server::history_days();
    let (from, to) = range(a.now(), keep, q.from, q.to)?;
    super::history::character_exists(&a, id).await?;
    let bucket_ms = if to - from <= HOURLY_MAX_MS {
        HOUR_MS
    } else {
        DAY_MS as u64
    };
    let f = a.shared.store.player_flows(id, from, to, bucket_ms).await?;

    let first = vn_bucket(from, bucket_ms);
    let last = vn_bucket(to - 1, bucket_ms);
    let mut totals = EarningsSum::default();
    let mut per_bucket: BTreeMap<i64, EarningsSum> = BTreeMap::new();
    let mut per_source: BTreeMap<String, EarningsSum> = BTreeMap::new();
    let mut received: BTreeMap<u32, u64> = BTreeMap::new();
    for r in &f.flows {
        totals.add_flow(r.item_id, r.created, r.destroyed);
        per_bucket
            .entry(r.bucket)
            .or_default()
            .add_flow(r.item_id, r.created, r.destroyed);
        per_source
            .entry(r.source.clone())
            .or_default()
            .add_flow(r.item_id, r.created, r.destroyed);
        if Currency::of_item(r.item_id).is_none() && r.created > 0 {
            *received.entry(r.item_id).or_default() += r.created;
        }
    }
    for b in &f.battles {
        totals.add_battles(b);
        per_bucket.entry(b.bucket).or_default().add_battles(b);
    }
    let rows = (first..=last)
        .map(|b| {
            let (start, label) = bucket_of(b, bucket_ms);
            EarningsRow {
                start,
                label,
                sum: per_bucket.get(&b).copied().unwrap_or_default(),
            }
        })
        .collect();
    let mut by_source: Vec<SourceEarnings> = per_source
        .into_iter()
        .map(|(source, s)| SourceEarnings {
            source,
            xu: s.xu,
            xu_khoa: s.xu_khoa,
            luong: s.luong,
            items_in: s.items_in,
            items_out: s.items_out,
        })
        .collect();
    let volume = |t: &FlowTotals| t.created + t.destroyed;
    by_source.sort_by(|x, y| {
        let key = |s: &SourceEarnings| {
            (
                volume(&s.xu) + volume(&s.xu_khoa),
                volume(&s.luong),
                s.items_in + s.items_out,
            )
        };
        key(y).cmp(&key(x)).then_with(|| x.source.cmp(&y.source))
    });
    let cat = a.shared.cat();
    let mut top: Vec<(u32, u64)> = received.into_iter().collect();
    top.sort_by_key(|&(item, qty)| (std::cmp::Reverse(qty), item));
    let top_items = top
        .into_iter()
        .take(TOP_ITEMS)
        .map(|(item, qty)| ItemQty {
            item,
            name: super::view::item_name(&cat, item),
            qty,
        })
        .collect();
    Ok(Json(EarningsOut {
        character_id: id,
        from,
        to,
        bucket: if bucket_ms == HOUR_MS { "hour" } else { "day" },
        bucket_ms,
        totals,
        rows,
        by_source,
        top_items,
        keep_days: keep,
    }))
}
