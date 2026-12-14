//! Giá Chợ trời (docs/rules/admin.md#giá-chợ-trời): món bán được mỗi ngày, giá mỗi cái (giá ÷ số lượng), số lần đăng
//! bán, và hai danh sách đáng ngờ để soi chuyển đồ giữa các nick: bán quá rẻ hay quá đắt so với trung vị, và một cặp
//! người bán, người mua giao dịch với nhau nhiều lần.

use std::collections::{BTreeMap, HashMap};

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::AdminError;
use game_storage::{Sale, SALES_MAX};

use super::api::{ApiErrorBody, ApiResponse};
use super::economy::window;
use super::error::{ApiError, ApiResult, QueryArg};
use super::metrics::ymd;
use super::view::item_name;
use super::Admin;

pub const DAYS_DEFAULT: u64 = 30;
pub const DAYS_MAX: u64 = 90;
/// Rẻ hơn `low`% hay đắt hơn `high`% trung vị là đáng ngờ.
pub const LOW_DEFAULT: u32 = 20;
pub const HIGH_DEFAULT: u32 = 500;
/// Nhóm (món, cường hoá, phẩm chất) cần ít nhất chừng này lần bán mới so trung vị.
pub const MIN_SALES_DEFAULT: u32 = 3;
/// Một cặp người bán → người mua từ chừng này lần trở lên là đáng ngờ.
pub const PAIR_MIN_DEFAULT: u32 = 3;
/// Số dòng tối đa của mỗi danh sách.
pub const RECENT_MAX: usize = 50;
pub const ITEMS_MAX: usize = 100;
pub const SUSPICIOUS_MAX: usize = 100;
pub const PAIRS_MAX: usize = 50;

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct MarketStatsQ {
    /// Số ngày gần nhất, tính cả hôm nay theo giờ Việt Nam (1–90, mặc định 30).
    days: Option<u64>,
    /// Mã món: có thì thêm giá theo ngày và các lần bán gần nhất của món đó; mọi bảng chỉ tính món này.
    item: Option<u32>,
    /// Rẻ hơn chừng này % trung vị là đáng ngờ (1–99, mặc định 20).
    low: Option<u32>,
    /// Đắt hơn chừng này % trung vị là đáng ngờ (101–100000, mặc định 500).
    high: Option<u32>,
    /// Số lần bán tối thiểu của nhóm (món, cường hoá, phẩm chất) để so trung vị (1–1000, mặc định 3).
    min_sales: Option<u32>,
    /// Số lần tối thiểu một người bán cho cùng một người mua (2–1000, mặc định 3).
    pair_min: Option<u32>,
    /// Tin bán bằng `xu` (mặc định) hay `luong` (Ken): mọi bảng chỉ tính một loại tiền, hai loại giá không trộn.
    currency: Option<String>,
}

#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SaleOut {
    pub id: u64,
    /// Lúc bán (ms Unix).
    pub at: u64,
    pub listed_at: u64,
    pub item: u32,
    pub name: String,
    pub qty: u32,
    /// Giá cả lần đăng, bằng `currency` của kết quả.
    pub price: u64,
    /// Giá mỗi cái = `price` ÷ `qty`.
    pub unit: f64,
    pub plus: u8,
    pub quality: u8,
    pub element: u8,
    pub seller_id: i64,
    pub seller: String,
    pub buyer_id: Option<i64>,
    pub buyer: Option<String>,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ItemPrices {
    pub item: u32,
    pub name: String,
    /// Số lần bán.
    pub sales: u64,
    /// Tổng số cái đã bán.
    pub qty: u64,
    /// Số lần đăng bán (mọi trạng thái, theo lúc đăng).
    pub listings: u64,
    /// Tổng tiền (`currency` của kết quả) đã trả.
    pub volume: u64,
    /// Giá mỗi cái: trung vị, trung bình (tổng giá ÷ tổng số cái), thấp nhất, cao nhất. `null` khi chưa bán lần nào.
    pub median: Option<f64>,
    pub avg: Option<f64>,
    pub min: Option<f64>,
    pub max: Option<f64>,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PriceDay {
    pub day: String,
    pub sold: u64,
    pub qty: u64,
    pub listings: u64,
    pub avg: Option<f64>,
    pub min: Option<f64>,
    pub max: Option<f64>,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ItemDetail {
    pub item: u32,
    pub name: String,
    /// Trung vị giá mỗi cái của mọi lần bán trong khoảng.
    pub median: Option<f64>,
    /// Đúng `days` ngày, cũ trước.
    pub daily: Vec<PriceDay>,
    /// Mới nhất trước, tối đa 50.
    pub recent: Vec<SaleOut>,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SuspiciousSale {
    #[serde(flatten)]
    pub sale: SaleOut,
    /// Trung vị giá mỗi cái của nhóm (món, cường hoá, phẩm chất).
    pub median: f64,
    /// `unit` ÷ `median`.
    pub ratio: f64,
    /// Số lần bán của nhóm.
    pub group_sales: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct TradePair {
    pub seller_id: i64,
    pub seller: String,
    pub buyer_id: i64,
    pub buyer: Option<String>,
    pub trades: u64,
    /// Tổng tiền (`currency` của kết quả) người mua đã trả cho người bán.
    pub total: u64,
    /// Tên các món (tối đa 5, khác nhau).
    pub items: Vec<String>,
    pub last_at: u64,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MarketStatsOut {
    pub days: u64,
    /// `xu` hay `luong` (Ken): tiền của mọi giá trong kết quả.
    pub currency: String,
    pub since: u64,
    pub low: u32,
    pub high: u32,
    pub min_sales: u32,
    pub pair_min: u32,
    /// Số lần bán đã tính.
    pub sales: u64,
    /// Có hơn 20.000 lần bán: chỉ tính 20.000 lần mới nhất.
    pub truncated: bool,
    /// Theo món, bán nhiều nhất trước (tối đa 100).
    pub items: Vec<ItemPrices>,
    /// Có khi hỏi `item`.
    pub detail: Option<ItemDetail>,
    /// Lệch trung vị nhiều nhất trước (tối đa 100).
    pub suspicious: Vec<SuspiciousSale>,
    /// Nhiều lần nhất trước (tối đa 50).
    pub pairs: Vec<TradePair>,
}

fn unit(s: &Sale) -> f64 {
    s.price as f64 / s.qty.max(1) as f64
}

fn median(mut v: Vec<f64>) -> Option<f64> {
    if v.is_empty() {
        return None;
    }
    v.sort_by(f64::total_cmp);
    let n = v.len();
    Some(if n % 2 == 1 {
        v[n / 2]
    } else {
        (v[n / 2 - 1] + v[n / 2]) / 2.0
    })
}

fn sale_out(cat: &game_core::data::Catalog, s: &Sale) -> SaleOut {
    SaleOut {
        id: s.id,
        at: s.sold_at,
        listed_at: s.listed_at,
        item: s.item_id,
        name: item_name(cat, s.item_id),
        qty: s.qty,
        price: s.price,
        unit: unit(s),
        plus: s.plus,
        quality: s.quality,
        element: s.element,
        seller_id: s.seller_id,
        seller: s.seller.clone(),
        buyer_id: s.buyer_id,
        buyer: s.buyer.clone(),
    }
}

fn range(field: &str, v: Option<u32>, default: u32, min: u32, max: u32) -> Result<u32, ApiError> {
    let v = v.unwrap_or(default);
    if (min..=max).contains(&v) {
        Ok(v)
    } else {
        Err(ApiError::invalid(AdminError::StatRange {
            field: field.into(),
            min: min.into(),
            max: max.into(),
        }))
    }
}

/// Thống kê giá: (thấp, cao, trung bình theo tổng) của một nhóm lần bán.
#[derive(Default)]
struct Acc {
    sold: u64,
    qty: u64,
    volume: u64,
    min: Option<f64>,
    max: Option<f64>,
    units: Vec<f64>,
}

impl Acc {
    fn add(&mut self, s: &Sale) {
        let u = unit(s);
        self.sold += 1;
        self.qty += s.qty as u64;
        self.volume += s.price;
        self.min = Some(self.min.map_or(u, |m| m.min(u)));
        self.max = Some(self.max.map_or(u, |m| m.max(u)));
        self.units.push(u);
    }

    fn avg(&self) -> Option<f64> {
        (self.qty > 0).then(|| self.volume as f64 / self.qty as f64)
    }
}

/// Giá Chợ trời theo món và theo ngày, các lần bán lệch trung vị và các cặp mua bán lặp lại.
#[utoipa::path(get, path = "/stats/market", tag = "Chợ trời", params(MarketStatsQ),
    responses(
        (status = 200, body = ApiResponse<MarketStatsOut>),
        (status = 400, description = "Tham số sai", body = ApiErrorBody),
    ))]
pub(crate) async fn market_stats(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<MarketStatsQ>,
) -> ApiResult<MarketStatsOut> {
    let days = q.days.unwrap_or(DAYS_DEFAULT);
    if !(1..=DAYS_MAX).contains(&days) {
        return Err(ApiError::invalid(AdminError::DaysRange { max: DAYS_MAX }));
    }
    let low = range("low", q.low, LOW_DEFAULT, 1, 99)?;
    let high = range("high", q.high, HIGH_DEFAULT, 101, 100_000)?;
    let min_sales = range("minSales", q.min_sales, MIN_SALES_DEFAULT, 1, 1000)?;
    let pair_min = range("pairMin", q.pair_min, PAIR_MIN_DEFAULT, 2, 1000)?;
    let currency = super::economy::currency(q.currency.as_deref())?;
    if !game_core::market::sellable(currency) {
        return Err(ApiError::invalid(AdminError::BadCurrency {
            value: super::economy::currency_key(currency).into(),
        }));
    }
    let cat = a.shared.cat();
    if let Some(id) = q.item {
        if cat.item(id).is_none() {
            return Err(ApiError::invalid(AdminError::NoItem { id: id.into() }));
        }
    }
    let (first, since) = window(a.now(), days);
    let store = &a.shared.store;
    let sales = store
        .market_sales(since, q.item, currency, SALES_MAX)
        .await?;
    let listed = store.market_listed(since, q.item, currency).await?;
    let truncated = sales.len() >= SALES_MAX;

    // Theo món.
    let mut by_item: BTreeMap<u32, Acc> = BTreeMap::new();
    for s in &sales {
        by_item.entry(s.item_id).or_default().add(s);
    }
    let mut listings: BTreeMap<u32, u64> = BTreeMap::new();
    for l in &listed {
        *listings.entry(l.item_id).or_default() += l.listings;
    }
    let mut ids: Vec<u32> = by_item.keys().chain(listings.keys()).copied().collect();
    ids.sort_unstable();
    ids.dedup();
    let mut items: Vec<ItemPrices> = ids
        .into_iter()
        .map(|id| {
            let acc = by_item.remove(&id).unwrap_or_default();
            ItemPrices {
                item: id,
                name: item_name(&cat, id),
                sales: acc.sold,
                qty: acc.qty,
                listings: listings.get(&id).copied().unwrap_or(0),
                volume: acc.volume,
                avg: acc.avg(),
                min: acc.min,
                max: acc.max,
                median: median(acc.units),
            }
        })
        .collect();
    items.sort_by(|x, y| {
        y.sales
            .cmp(&x.sales)
            .then(y.listings.cmp(&x.listings))
            .then(x.item.cmp(&y.item))
    });
    items.truncate(ITEMS_MAX);

    // Một món: theo ngày và các lần bán gần nhất.
    let detail = q.item.map(|id| {
        let mut per_day: BTreeMap<i64, Acc> = BTreeMap::new();
        for s in &sales {
            per_day
                .entry(game_storage::vn_day(s.sold_at))
                .or_default()
                .add(s);
        }
        let listed_day: HashMap<i64, u64> =
            listed
                .iter()
                .map(|l| (l.day, l.listings))
                .fold(HashMap::new(), |mut m, (d, n)| {
                    *m.entry(d).or_default() += n;
                    m
                });
        ItemDetail {
            item: id,
            name: item_name(&cat, id),
            median: median(sales.iter().map(unit).collect()),
            daily: (first..first + days as i64)
                .map(|d| {
                    let acc = per_day.remove(&d).unwrap_or_default();
                    PriceDay {
                        day: ymd(d),
                        sold: acc.sold,
                        qty: acc.qty,
                        listings: listed_day.get(&d).copied().unwrap_or(0),
                        avg: acc.avg(),
                        min: acc.min,
                        max: acc.max,
                    }
                })
                .collect(),
            recent: sales
                .iter()
                .take(RECENT_MAX)
                .map(|s| sale_out(&cat, s))
                .collect(),
        }
    });

    // Lệch trung vị của nhóm (món, cường hoá, phẩm chất): đồ +10 đắt hơn +0 là thường.
    let mut groups: HashMap<(u32, u8, u8), Vec<f64>> = HashMap::new();
    for s in &sales {
        groups
            .entry((s.item_id, s.plus, s.quality))
            .or_default()
            .push(unit(s));
    }
    let medians: HashMap<(u32, u8, u8), (f64, u64)> = groups
        .into_iter()
        .filter(|(_, v)| v.len() >= min_sales as usize)
        .filter_map(|(k, v)| {
            let n = v.len() as u64;
            median(v).filter(|m| *m > 0.0).map(|m| (k, (m, n)))
        })
        .collect();
    let mut suspicious: Vec<SuspiciousSale> = sales
        .iter()
        .filter_map(|s| {
            let &(m, n) = medians.get(&(s.item_id, s.plus, s.quality))?;
            let ratio = unit(s) / m;
            let off = ratio * 100.0 < low as f64 || ratio * 100.0 > high as f64;
            off.then(|| SuspiciousSale {
                sale: sale_out(&cat, s),
                median: m,
                ratio,
                group_sales: n,
            })
        })
        .collect();
    // Lệch nhiều nhất trước: so theo log để rẻ 10 lần và đắt 10 lần ngang nhau.
    suspicious.sort_by(|x, y| {
        y.ratio
            .ln()
            .abs()
            .total_cmp(&x.ratio.ln().abs())
            .then(y.sale.at.cmp(&x.sale.at))
    });
    suspicious.truncate(SUSPICIOUS_MAX);

    // Cặp người bán → người mua.
    struct Pair<'s> {
        trades: u64,
        total: u64,
        last: &'s Sale,
        items: Vec<u32>,
    }
    let mut pairs: HashMap<(i64, i64), Pair> = HashMap::new();
    for s in &sales {
        let Some(buyer) = s.buyer_id else { continue };
        let p = pairs.entry((s.seller_id, buyer)).or_insert(Pair {
            trades: 0,
            total: 0,
            last: s,
            items: Vec::new(),
        });
        p.trades += 1;
        p.total += s.price;
        if s.sold_at > p.last.sold_at {
            p.last = s;
        }
        if !p.items.contains(&s.item_id) && p.items.len() < 5 {
            p.items.push(s.item_id);
        }
    }
    let mut pairs: Vec<TradePair> = pairs
        .into_iter()
        .filter(|(_, p)| p.trades >= pair_min as u64)
        .map(|((seller_id, buyer_id), p)| TradePair {
            seller_id,
            seller: p.last.seller.clone(),
            buyer_id,
            buyer: p.last.buyer.clone(),
            trades: p.trades,
            total: p.total,
            items: p.items.iter().map(|&i| item_name(&cat, i)).collect(),
            last_at: p.last.sold_at,
        })
        .collect();
    pairs.sort_by(|x, y| {
        y.trades
            .cmp(&x.trades)
            .then(y.total.cmp(&x.total))
            .then((x.seller_id, x.buyer_id).cmp(&(y.seller_id, y.buyer_id)))
    });
    pairs.truncate(PAIRS_MAX);

    Ok(Json(MarketStatsOut {
        days,
        currency: super::economy::currency_key(currency).into(),
        since,
        low,
        high,
        min_sales,
        pair_min,
        sales: sales.len() as u64,
        truncated,
        items,
        detail,
        suspicious,
        pairs,
    }))
}
