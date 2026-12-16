//! Lịch sử trận, nhận và mất đồ của người chơi, thống kê rơi thật so với cấu hình, xuất TOML
//! (docs/rules/admin.md#lịch-sử-trận-và-đồ). Server ghi theo lô (`game_server::history`) nên dòng mới nhất có thể trễ
//! chừng một giây.

use std::collections::BTreeMap;

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::{AdminError, AdminText};
use game_core::data::Catalog;
use game_core::ground::{self, Rates};
use game_storage::{DropStat, HISTORY_PAGE_MAX};

use super::api::{ApiErrorBody, ApiResponse, Page};
use super::error::{ApiError, ApiResult, PathArg, QueryArg};
use super::Admin;

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct BattlesQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DropOut {
    pub item: u32,
    pub name: String,
    pub qty: u32,
    pub quality: u8,
    /// Món khóa giao dịch: đồ nhặt lên không trúng dòng không khóa, và Xu khóa. Xu, Ken: `false`. Trận ghi trước 10/12/2026
    /// không lưu cờ không khóa nên đồ của các trận đó đều hiện là khóa.
    pub locked: bool,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct BattleOut {
    pub id: u64,
    pub at: u64,
    pub mob: u32,
    pub mob_name: String,
    pub mob_level: u16,
    pub spawn: u32,
    pub map: u16,
    pub map_name: String,
    pub level: u16,
    /// `won`, `lost`, `fled`.
    #[schema(example = "won")]
    pub result: &'static str,
    pub turns: u32,
    pub ms: u64,
    /// Thua: số âm là EXP mất.
    pub exp: i64,
    pub xu: u64,
    pub drops: Vec<DropOut>,
    /// Có bốc đồ rơi (không: boss, chênh cấp).
    pub rolled: bool,
    pub drop_percent: u32,
    pub xu_khoa_percent: u32,
}

/// Món rơi có khóa giao dịch không: tiền theo loại (chỉ Xu khóa), đồ thì ngược với cờ không khóa lúc rơi.
pub(crate) fn drop_locked(d: &game_storage::DropRow) -> bool {
    match game_core::wallet::Currency::of_item(d.item) {
        Some(c) => c == game_core::wallet::Currency::XuKhoa,
        None => !d.unlocked,
    }
}

fn result_name(r: u8) -> &'static str {
    match r {
        game_storage::RESULT_WON => "won",
        game_storage::RESULT_LOST => "lost",
        _ => "fled",
    }
}

pub(crate) async fn character_exists(a: &Admin, id: i64) -> Result<(), ApiError> {
    a.shared
        .store
        .player(id)
        .await?
        .map(|_| ())
        .ok_or_else(|| ApiError::not_found(AdminError::NoCharacter { id }))
}

/// Trận của một người chơi, mới nhất trước (giữ `GAME_LOG_DAYS` ngày).
#[utoipa::path(get, path = "/players/{id}/battles", tag = "Lịch sử",
    params(("id" = i64, Path, description = "Mã nhân vật"), BattlesQ),
    responses(
        (status = 200, body = ApiResponse<Page<BattleOut>>),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
    ))]
pub(crate) async fn battles(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
    QueryArg(q): QueryArg<BattlesQ>,
) -> ApiResult<Page<BattleOut>> {
    character_exists(&a, id).await?;
    let limit = q.limit.unwrap_or(20).clamp(1, HISTORY_PAGE_MAX);
    let offset = q.offset.unwrap_or(0);
    let page = a.shared.store.battle_log(id, limit, offset).await?;
    let cat = a.shared.cat();
    Ok(Json(Page {
        items: page
            .rows
            .into_iter()
            .map(|b| BattleOut {
                id: b.id,
                at: b.at,
                mob: b.mob_id,
                mob_name: cat.mob(b.mob_id).map_or_else(
                    || {
                        game_i18n::vi(&AdminText::MobNumber {
                            id: b.mob_id.into(),
                        })
                    },
                    |m| m.name.clone(),
                ),
                mob_level: b.mob_level,
                spawn: b.spawn,
                map: b.map,
                map_name: cat
                    .map(b.map)
                    .map_or_else(|| format!("M{}", b.map), |m| m.name.clone()),
                level: b.level,
                result: result_name(b.result),
                turns: b.turns,
                ms: b.ms,
                exp: b.exp,
                xu: b.xu,
                drops: b
                    .drops
                    .iter()
                    .map(|d| DropOut {
                        item: d.item,
                        name: super::view::item_name(&cat, d.item),
                        qty: d.qty,
                        quality: d.quality,
                        locked: drop_locked(d),
                    })
                    .collect(),
                rolled: b.rolled,
                drop_percent: b.drop_percent,
                xu_khoa_percent: b.xu_khoa_percent,
            })
            .collect(),
        total: page.total,
        limit,
        offset,
    }))
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct ItemsLogQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
    /// Lọc theo nguồn (`GET /history/sources`).
    source: Option<String>,
    /// Lọc theo mã món (40 Xu, 41 Xu khóa, 42 Ken).
    item: Option<u32>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ItemLogOut {
    pub id: u64,
    pub at: u64,
    pub item: u32,
    pub name: String,
    /// Được (+) hay mất (-).
    pub qty: i64,
    #[schema(example = "shop")]
    pub source: String,
    pub roll: u32,
    pub quality: u8,
    pub plus: u8,
    /// Hệ, cờ khoá (null ở dòng ghi trước migration 0046).
    pub element: Option<u8>,
    pub locked: Option<bool>,
    /// Hạn dùng (cải trang): 0 vĩnh viễn, −1 đã hết hạn, 1–65535 số ngày chưa bắt đầu đếm, lớn hơn là ms Unix hết hạn.
    pub term: i64,
    /// Tổng món này sau thao tác (tiền là số dư).
    pub balance_after: i64,
    /// Dòng mất đã được hoàn (docs/rules/admin.md#hoàn-đồ).
    pub restored: Option<super::restore::RestoredOut>,
}

/// Nhận và mất đồ, tiền của một người chơi, mới nhất trước.
#[utoipa::path(get, path = "/players/{id}/items", tag = "Lịch sử",
    params(("id" = i64, Path, description = "Mã nhân vật"), ItemsLogQ),
    responses(
        (status = 200, body = ApiResponse<Page<ItemLogOut>>),
        (status = 400, description = "Nguồn không có", body = ApiErrorBody),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
    ))]
pub(crate) async fn items(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
    QueryArg(q): QueryArg<ItemsLogQ>,
) -> ApiResult<Page<ItemLogOut>> {
    let source = q.source.as_deref().map(str::trim).filter(|s| !s.is_empty());
    if let Some(s) = source {
        if !game_server::history::SOURCES.contains(&s) {
            return Err(ApiError::invalid(AdminError::NoSource {
                source: s.to_string(),
            }));
        }
    }
    character_exists(&a, id).await?;
    let limit = q.limit.unwrap_or(20).clamp(1, HISTORY_PAGE_MAX);
    let offset = q.offset.unwrap_or(0);
    let page = a
        .shared
        .store
        .item_log(id, source, q.item, limit, offset)
        .await?;
    let cat = a.shared.cat();
    let ids: Vec<u64> = page
        .rows
        .iter()
        .filter(|r| r.qty < 0)
        .map(|r| r.id)
        .collect();
    let done =
        super::restore::restored(&a, game_core::admin::restore::RestoreSource::Item, &ids).await?;
    Ok(Json(Page {
        items: page
            .rows
            .into_iter()
            .map(|r| ItemLogOut {
                restored: done
                    .iter()
                    .find(|x| x.row_id == r.id)
                    .map(super::restore::RestoredOut::of),
                id: r.id,
                at: r.at,
                item: r.item_id,
                name: super::view::item_name(&cat, r.item_id),
                qty: r.qty,
                source: r.source,
                roll: r.roll,
                quality: r.quality,
                plus: r.plus,
                element: r.element,
                locked: r.locked,
                term: r.term.code(),
                balance_after: r.balance_after,
            })
            .collect(),
        total: page.total,
        limit,
        offset,
    }))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RecorderOut {
    /// Dòng đã ghi từ lúc server chạy.
    pub written: u64,
    /// Dòng đã bỏ (hàng đợi đầy hay database lỗi) từ lúc server chạy.
    pub dropped: u64,
    /// Dòng đang chờ ghi.
    pub queued: usize,
    /// Giữ chừng này ngày (`GAME_LOG_DAYS`).
    pub keep_days: u64,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SourcesOut {
    pub sources: Vec<&'static str>,
    pub recorder: RecorderOut,
}

pub(crate) fn recorder(a: &Admin) -> RecorderOut {
    let h = &a.shared.history;
    RecorderOut {
        written: h.written(),
        dropped: h.dropped(),
        queued: h.queued(),
        keep_days: game_server::history_days(),
    }
}

/// Các nguồn của lịch sử đồ và tình trạng bộ ghi.
#[utoipa::path(get, path = "/history/sources", tag = "Lịch sử",
    responses((status = 200, body = ApiResponse<SourcesOut>)))]
pub(crate) async fn sources(State(a): State<Admin>) -> Json<SourcesOut> {
    Json(SourcesOut {
        sources: game_server::history::SOURCES.to_vec(),
        recorder: recorder(&a),
    })
}

#[derive(Debug, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct StatsQ {
    /// Số ngày gần nhất (1–`GAME_LOG_DAYS`, mặc định 7).
    days: Option<u64>,
    /// Chỉ tính các quái này (mã cách nhau dấu phẩy).
    mobs: Option<String>,
}

/// So một món: trung bình mỗi trận thật so với kỳ vọng của cấu hình đang chạy.
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ItemCompare {
    pub item: u32,
    pub name: String,
    /// Số lượng trung bình mỗi trận thắng, thật.
    pub actual: f64,
    /// Khoảng tin cậy 95% của `actual` (xấp xỉ chuẩn).
    pub low: f64,
    pub high: f64,
    /// Kỳ vọng theo cấu hình đang chạy, tính với % sự kiện lúc từng trận diễn ra.
    pub expected: f64,
    /// Số trận có món này.
    pub hits: u64,
    /// `expected` nằm trong khoảng tin cậy (hay chưa đủ trận để kết luận).
    pub ok: bool,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GroupStats {
    /// Nhóm cấp quái `[từ, tới]` (bảng `byBand`) hay cấp của quái (bảng `byMob`, `[cấp, cấp]`).
    pub levels: [u16; 2],
    /// Có ở bảng `byMob`.
    pub mob: Option<u32>,
    pub name: String,
    pub battles: u64,
    pub items: Vec<ItemCompare>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DropStatsOut {
    pub days: u64,
    /// ms Unix bắt đầu tính.
    pub since: u64,
    /// Số trận thắng có bốc đồ rơi đã tính.
    pub battles: u64,
    pub by_band: Vec<GroupStats>,
    pub by_mob: Vec<GroupStats>,
    pub recorder: RecorderOut,
}

/// Dưới chừng này trận thì không kết luận lệch (`ok` luôn đúng).
pub const MIN_BATTLES: u64 = 30;

/// Gom các nhóm (quái, % sự kiện) thành một dòng so sánh.
#[derive(Default)]
struct Acc {
    battles: u64,
    /// món → (tổng, tổng bình phương, số trận có)
    sums: BTreeMap<u32, (u64, u64, u64)>,
    /// món → tổng kỳ vọng (kỳ vọng mỗi trận × số trận)
    expected: BTreeMap<u32, f64>,
}

impl Acc {
    fn add(&mut self, cat: &Catalog, s: &DropStat) {
        self.battles += s.battles;
        for i in &s.items {
            let e = self.sums.entry(i.item_id).or_default();
            e.0 += i.sum;
            e.1 += i.sum_sq;
            e.2 += i.hits;
        }
        if let Some(m) = cat.mob(s.mob_id) {
            let rates = Rates {
                xu_khoa_percent: s.xu_khoa_percent,
                drop_percent: s.drop_percent,
            };
            for (item, per) in ground::per_item(&ground::expect(cat, m, rates), rates) {
                *self.expected.entry(item).or_insert(0.0) += per * s.battles as f64;
            }
        }
    }

    fn items(&self, cat: &Catalog) -> Vec<ItemCompare> {
        let n = self.battles.max(1) as f64;
        let mut ids: Vec<u32> = self
            .sums
            .keys()
            .chain(self.expected.keys())
            .copied()
            .collect();
        ids.sort_unstable();
        ids.dedup();
        ids.into_iter()
            .map(|item| {
                let (sum, sum_sq, hits) = self.sums.get(&item).copied().unwrap_or_default();
                let mean = sum as f64 / n;
                let var = (sum_sq as f64 / n - mean * mean).max(0.0);
                let half = 1.96 * (var / n).sqrt();
                let expected = self.expected.get(&item).copied().unwrap_or(0.0) / n;
                let (low, high) = ((mean - half).max(0.0), mean + half);
                // Không có trận nào ra món mà kỳ vọng > 0: "quy tắc 3" (khoảng trên ≈ 3/n lần số lượng trung bình).
                let ok = self.battles < MIN_BATTLES
                    || (expected >= low - 1e-9 && expected <= high + 1e-9)
                    || (hits == 0 && expected * n <= 3.0);
                ItemCompare {
                    item,
                    name: super::view::item_name(cat, item),
                    actual: mean,
                    low,
                    high,
                    expected,
                    hits,
                    ok,
                }
            })
            .collect()
    }
}

/// Tỉ lệ rơi thật trong N ngày (trận thắng có bốc đồ rơi) so với kỳ vọng của cấu hình đang chạy, theo nhóm cấp quái và
/// theo từng quái. Kỳ vọng tính với % sự kiện lúc từng trận diễn ra.
#[utoipa::path(get, path = "/stats/drops", tag = "Lịch sử", params(StatsQ),
    responses(
        (status = 200, body = ApiResponse<DropStatsOut>),
        (status = 400, description = "Tham số sai", body = ApiErrorBody),
    ))]
pub(crate) async fn drop_stats(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<StatsQ>,
) -> ApiResult<DropStatsOut> {
    let keep = game_server::history_days();
    let days = q.days.unwrap_or(7);
    if days == 0 || days > keep {
        return Err(ApiError::invalid(AdminError::DaysRange { max: keep }));
    }
    let only: Option<Vec<u32>> = match q.mobs.as_deref().map(str::trim).filter(|s| !s.is_empty()) {
        None => None,
        Some(s) => Some(
            s.split(',')
                .map(|x| x.trim().parse::<u32>())
                .collect::<Result<_, _>>()
                .map_err(|_| ApiError::invalid(AdminError::BadMobList))?,
        ),
    };
    let since = a.now().saturating_sub(days * 86_400_000);
    let stats = a.shared.store.drop_stats(since).await?;
    let cat = a.shared.cat();
    let mut bands: BTreeMap<(u16, u16), Acc> = BTreeMap::new();
    let mut mobs: BTreeMap<u32, Acc> = BTreeMap::new();
    let mut total = 0;
    for s in stats
        .iter()
        .filter(|s| only.as_ref().is_none_or(|o| o.contains(&s.mob_id)))
    {
        total += s.battles;
        mobs.entry(s.mob_id).or_default().add(&cat, s);
        let mob = cat.mob(s.mob_id);
        let level = mob.map_or(0, |m| m.level);
        let band = mob
            .and_then(|m| ground::band_of(&cat, m))
            .map_or((level, level), |b| (b.min_level, b.max_level));
        bands.entry(band).or_default().add(&cat, s);
    }
    let by_band = bands
        .into_iter()
        .map(|((lo, hi), acc)| GroupStats {
            levels: [lo, hi],
            mob: None,
            name: game_i18n::vi(&AdminText::LevelBand {
                lo: lo.into(),
                hi: hi.into(),
            }),
            battles: acc.battles,
            items: acc.items(&cat),
        })
        .collect();
    let mut by_mob: Vec<GroupStats> = mobs
        .into_iter()
        .map(|(id, acc)| {
            let m = cat.mob(id);
            let level = m.map_or(0, |m| m.level);
            GroupStats {
                levels: [level, level],
                mob: Some(id),
                name: m.map_or_else(
                    || game_i18n::vi(&AdminText::MobNumber { id: id.into() }),
                    |m| m.name.clone(),
                ),
                battles: acc.battles,
                items: acc.items(&cat),
            }
        })
        .collect();
    by_mob.sort_by_key(|g| (g.levels[0], g.mob));
    Ok(Json(DropStatsOut {
        days,
        since,
        battles: total,
        by_band,
        by_mob,
        recorder: recorder(&a),
    }))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ExportOut {
    /// TOML của các mục đang khác `world.toml`, kèm chú thích mục nào thay mục nào.
    pub toml: String,
    /// Các mục có trong `toml`.
    pub keys: Vec<&'static str>,
}

/// Xuất TOML: các mục cấu hình đang khác `world.toml`, để chép vào repo khi muốn giữ lâu dài. Không đổi gì.
#[utoipa::path(get, path = "/config/export", tag = "Cấu hình",
    responses((status = 200, body = ApiResponse<ExportOut>)))]
pub(crate) async fn export(State(a): State<Admin>) -> ApiResult<ExportOut> {
    let (cat, def) = (a.shared.cat(), a.shared.catalog.default_catalog());
    let toml = game_core::tuning::export(&cat, &def).map_err(ApiError::server)?;
    let keys = game_core::tuning::KEYS
        .into_iter()
        .filter(|k| toml.contains(&format!("===== {k}:")))
        .collect();
    Ok(Json(ExportOut { toml, keys }))
}
