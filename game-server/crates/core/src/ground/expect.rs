//! Hệ số sự kiện khi bốc đồ rơi và kỳ vọng mỗi trận thắng (cho ô "Xem trước" của trang quản trị,
//! docs/rules/admin.md#cấu-hình). Kỳ vọng tính thẳng từ bảng, cùng luật với `roll_with`, không mô phỏng.

use serde::Serialize;

use super::band_of;
use crate::data::{Catalog, MobDef};
use crate::wallet::{Currency, MONEY_XU_KHOA};

/// Hệ số của sự kiện đang chạy: `xu_khoa_percent` nhân số Xu khóa mỗi đống của bảng nhóm cấp quái, `drop_percent`
/// nhân tỉ lệ ra của mỗi dòng rơi (chặn ở 100%), trừ dòng chỉ có Xu khóa.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Rates {
    pub xu_khoa_percent: u32,
    pub drop_percent: u32,
}

impl Rates {
    /// Như `world.toml`, không có sự kiện.
    pub fn of(cat: &Catalog) -> Self {
        Self {
            xu_khoa_percent: cat.ground.xu_khoa_percent,
            drop_percent: 100,
        }
    }

    /// Tỉ lệ ra của một dòng. `xu_khoa_only`: dòng chỉ có Xu khóa (đã có `xu_khoa_percent` riêng).
    pub fn chance(&self, base: f64, xu_khoa_only: bool) -> f64 {
        if self.drop_percent == 100 || xu_khoa_only {
            base
        } else {
            (base * self.drop_percent as f64 / 100.0).min(1.0)
        }
    }

    pub(crate) fn xu_khoa(&self, qty: u32) -> u32 {
        (qty as u64 * self.xu_khoa_percent as u64 / 100).clamp(1, u32::MAX as u64) as u32
    }
}

/// Một dòng rơi của quái: `source` là `"mob"` (rơi riêng của quái) hay `"band"` (bảng nhóm cấp quái).
#[derive(Debug, Clone, PartialEq, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ExpectRow {
    pub source: &'static str,
    /// Xác suất dòng này ra trong một trận thắng (đã nhân `drop_percent`).
    pub chance: f64,
    /// Món có thể ra khi dòng này ra, mỗi món cùng xác suất (dòng `gear_level`: trang bị thường của cấp đó lúc tính).
    pub items: Vec<u32>,
    /// Dòng bảng nhóm cấp rơi "trang bị cấp L" tự theo bảng vật phẩm (`DropRoll::gear_level`).
    #[serde(skip_serializing_if = "Option::is_none")]
    pub gear_level: Option<u16>,
    pub min: u32,
    pub max: u32,
    /// Số lượng trung bình khi ra (Xu khóa đã nhân `xu_khoa_percent`).
    pub avg_qty: f64,
    /// Phẩm chất của dòng (trang bị, khi không có bảng phẩm chất theo cấp).
    pub quality: u8,
    /// Phần Thường, Hiếm, Quý, Sử Thi riêng của nhóm trong rương (`ChestGroup::qualities`); có thì thay `quality` và bảng
    /// theo cấp.
    #[serde(skip_serializing_if = "Option::is_none")]
    pub qualities: Option<[u32; 4]>,
    /// Phần món (không tính tiền) của dòng ra không khóa giao dịch.
    pub unlocked: f64,
    /// Nhóm của rương thứ mấy (từ 0) trong nhóm cấp (`DropBand::chests`): các dòng cùng rương loại trừ nhau (mỗi rương
    /// ra tối đa một món); không có là dòng bốc độc lập.
    #[serde(skip_serializing_if = "Option::is_none")]
    pub chest: Option<u8>,
}

#[derive(Debug, Clone, PartialEq, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct Expect {
    pub mob: u32,
    pub mob_level: u16,
    /// Nhóm cấp quái dùng (`None` khi không có nhóm nào chứa cấp này).
    pub band: Option<(u16, u16)>,
    pub rows: Vec<ExpectRow>,
    /// Xu khóa trung bình mỗi trận thắng.
    pub xu_khoa: f64,
    /// Xu trung bình mỗi trận thắng.
    pub xu: f64,
    /// Số món (không tính tiền) trung bình mỗi trận thắng.
    pub items: f64,
    /// Xác suất trận có ít nhất một món (không tính tiền).
    pub any_item: f64,
    /// Xác suất trận không rơi gì cả, kể cả tiền.
    pub nothing: f64,
    /// Quái `drop_one`: xác suất ra dòng "không rơi gì" (`drop_none`); quái khác 0.
    pub none: f64,
    /// Số món không khóa giao dịch trung bình mỗi trận thắng (không tính tiền).
    pub unlocked_items: f64,
    /// Số trang bị trung bình mỗi trận theo phẩm chất (Thường, Hiếm, Quý, Sử Thi).
    pub gear_by_quality: [f64; 4],
}

/// Tỉ lệ phẩm chất của trang bị rơi từ quái cấp `mob_level`: theo `own` (phần riêng của nhóm) nếu có, không thì
/// `[[gear.drop_quality]]`, không có bảng thì `fallback` (như `gear::drop_quality`).
pub fn quality_odds(
    cat: &Catalog,
    mob_level: u16,
    fallback: u8,
    own: Option<&[u32; 4]>,
) -> [f64; 4] {
    let mut out = [0.0; 4];
    let band = || {
        cat.gear
            .drop_quality
            .iter()
            .rev()
            .find(|b| b.level <= mob_level)
            .map(|b| &b.weights)
    };
    match own.or_else(band) {
        Some(weights) => {
            let total: u64 = weights.iter().map(|&w| w as u64).sum();
            for (q, &w) in weights.iter().enumerate() {
                out[q] = w as f64 / total.max(1) as f64;
            }
        }
        None => out[(fallback as usize).min(3)] = 1.0,
    }
    out
}

/// Trung bình của `clamp(q × xu_khoa_percent / 100, 1)` với `q` đều trong `min..=max` (đoạn lớn: xấp xỉ trung điểm).
fn xu_khoa_avg(rates: Rates, min: u32, max: u32) -> f64 {
    let span = max.saturating_sub(min) as u64 + 1;
    if span <= 10_000 {
        (min..=max).map(|q| rates.xu_khoa(q) as f64).sum::<f64>() / span as f64
    } else {
        rates.xu_khoa((min / 2).saturating_add(max / 2)) as f64
    }
}

/// Kỳ vọng mỗi trận thắng `mob` (đã được phép rơi đồ), cùng luật với `roll_with`.
pub fn expect(cat: &Catalog, mob: &MobDef, rates: Rates) -> Expect {
    let mut rows = Vec::new();
    // `drop_one`: đúng một món theo trọng số (hay không gì, `drop_none`), không nhân tỉ lệ sự kiện, không bốc bảng nhóm
    // cấp (như `roll_with`).
    let none_weight = if mob.drop_one {
        mob.drop_none.max(0.0)
    } else {
        0.0
    };
    let total: f64 = mob.drops.iter().map(|d| d.chance.max(0.0)).sum::<f64>() + none_weight;
    for d in &mob.drops {
        let only_xk = d.item == MONEY_XU_KHOA;
        rows.push(ExpectRow {
            source: "mob",
            chance: if !mob.drop_one {
                rates.chance(d.chance, only_xk)
            } else if total > 0.0 {
                d.chance.max(0.0) / total
            } else {
                0.0
            },
            items: vec![d.item],
            gear_level: None,
            min: d.qty as u32,
            max: d.qty as u32,
            avg_qty: d.qty as f64,
            quality: 1,
            qualities: None,
            unlocked: d.unlocked,
            chest: None,
        });
    }
    // Quái Luyện Ngục: % riêng cho bảng cấp, 0 là không bốc (như `roll_with`).
    let band_pct = crate::luyen_nguc::band_drop_percent(cat, mob.id);
    let b = band_of(cat, mob).filter(|_| !mob.drop_one && band_pct > 0);
    if let Some(b) = b {
        for r in &b.rolls {
            // Như `roll_with`: dòng không có món nào (kể cả cấp `gear_level` không còn trang bị) thì bỏ qua.
            let pool = r.pool(cat);
            if pool.is_empty() {
                continue;
            }
            let only_xk = pool.iter().all(|&i| i == MONEY_XU_KHOA);
            rows.push(ExpectRow {
                source: "band",
                chance: crate::luyen_nguc::scale_chance(rates.chance(r.chance, only_xk), band_pct),
                items: pool.into_owned(),
                gear_level: r.gear_level,
                min: r.min,
                max: r.max,
                avg_qty: if only_xk {
                    xu_khoa_avg(rates, r.min, r.max)
                } else {
                    (r.min as f64 + r.max as f64) / 2.0
                },
                quality: r.quality,
                qualities: None,
                unlocked: r.unlocked,
                chest: None,
            });
        }
        // Rương: mỗi nhóm một dòng, tỉ lệ = tỉ lệ rương × phần của nhóm (như `roll_with`, không tính quyền lợi đá).
        for (ci, c) in b.chests.iter().enumerate() {
            let odds = super::chest_odds(cat, c, rates, band_pct, 0);
            for (g, share) in c.groups.iter().zip(&odds.shares) {
                if *share <= 0.0 {
                    continue;
                }
                // `entries`: mỗi món một dòng với phần, số lượng, phần không khóa riêng.
                if !g.entries.is_empty() {
                    for o in g.outcomes(cat) {
                        rows.push(ExpectRow {
                            source: "band",
                            chance: odds.chance * share * o.share,
                            items: vec![o.item],
                            gear_level: None,
                            min: o.min,
                            max: o.max,
                            avg_qty: if o.item == MONEY_XU_KHOA {
                                xu_khoa_avg(rates, o.min, o.max)
                            } else {
                                (o.min as f64 + o.max as f64) / 2.0
                            },
                            quality: g.quality,
                            qualities: g.qualities,
                            unlocked: o.unlocked,
                            chest: Some(ci.min(u8::MAX as usize) as u8),
                        });
                    }
                    continue;
                }
                let pool = g.pool(cat);
                if pool.is_empty() {
                    continue;
                }
                let only_xk = pool.iter().all(|&i| i == MONEY_XU_KHOA);
                rows.push(ExpectRow {
                    source: "band",
                    chance: odds.chance * share,
                    items: pool.into_owned(),
                    gear_level: g.gear_level,
                    min: g.min,
                    max: g.max,
                    avg_qty: if only_xk {
                        xu_khoa_avg(rates, g.min, g.max)
                    } else {
                        (g.min as f64 + g.max as f64) / 2.0
                    },
                    quality: g.quality,
                    qualities: g.qualities,
                    unlocked: g.unlocked,
                    chest: Some(ci.min(u8::MAX as usize) as u8),
                });
            }
        }
    }
    let mut out = Expect {
        mob: mob.id,
        mob_level: mob.level,
        band: b.map(|b| (b.min_level, b.max_level)),
        rows: Vec::new(),
        xu_khoa: 0.0,
        xu: 0.0,
        items: 0.0,
        any_item: 0.0,
        nothing: 0.0,
        none: 0.0,
        unlocked_items: 0.0,
        gear_by_quality: [0.0; 4],
    };
    let mut none = 1.0;
    let mut one_item = 0.0;
    // Dòng độc lập: không dòng nào ra.
    let mut silent = 1.0;
    // Dòng của cùng một rương loại trừ nhau: cộng xác suất trong rương, rồi nhân giữa các rương.
    let mut chest_item: std::collections::BTreeMap<u8, f64> = Default::default();
    let mut chest_any: std::collections::BTreeMap<u8, f64> = Default::default();
    for row in &rows {
        let n = row.items.len() as f64;
        let mut p_item = 0.0;
        for &id in &row.items {
            let share = row.chance / n;
            let plain = (row.min as f64 + row.max as f64) / 2.0;
            match Currency::of_item(id) {
                Some(Currency::XuKhoa) => {
                    // Bảng nhóm cấp nhân % sự kiện; rơi riêng của quái thì không (như `roll_with`).
                    out.xu_khoa += share
                        * if row.source == "band" {
                            xu_khoa_avg(rates, row.min, row.max)
                        } else {
                            plain
                        };
                }
                Some(Currency::Xu) => out.xu += share * plain,
                Some(_) => {}
                None => {
                    p_item += share;
                    out.items += share * plain;
                    out.unlocked_items += share * plain * row.unlocked;
                    if cat.item(id).is_some_and(|i| i.equip.is_some()) {
                        let q = quality_odds(cat, mob.level, row.quality, row.qualities.as_ref());
                        for (k, v) in q.iter().enumerate() {
                            out.gear_by_quality[k] += share * plain * v;
                        }
                    }
                }
            }
        }
        one_item += p_item;
        match row.chest {
            Some(c) => {
                *chest_item.entry(c).or_insert(0.0) += p_item;
                *chest_any.entry(c).or_insert(0.0) += row.chance;
            }
            None => {
                none *= 1.0 - p_item;
                silent *= 1.0 - row.chance;
            }
        }
    }
    for p in chest_item.values() {
        none *= 1.0 - p.min(1.0);
    }
    for p in chest_any.values() {
        silent *= 1.0 - p.min(1.0);
    }
    // Các dòng `drop_one` loại trừ nhau: xác suất có vật phẩm là tổng, không phải 1 − tích.
    out.any_item = if mob.drop_one { one_item } else { 1.0 - none };
    if mob.drop_one {
        out.none = if total > 0.0 {
            none_weight / total
        } else {
            0.0
        };
        out.nothing = if total > 0.0 { out.none } else { 1.0 };
    } else {
        out.nothing = silent;
    }
    out.rows = rows;
    out
}

/// Số lượng trung bình mỗi trận thắng của từng món (kể cả tiền), cùng luật với `expect`: dùng để so với số rơi thật
/// (màn Thống kê rơi, docs/rules/admin.md#thống-kê-rơi).
pub fn per_item(e: &Expect, rates: Rates) -> std::collections::BTreeMap<u32, f64> {
    let mut out = std::collections::BTreeMap::new();
    for row in &e.rows {
        let share = row.chance / row.items.len().max(1) as f64;
        for &id in &row.items {
            let qty = if id == MONEY_XU_KHOA && row.source == "band" {
                xu_khoa_avg(rates, row.min, row.max)
            } else {
                (row.min as f64 + row.max as f64) / 2.0
            };
            *out.entry(id).or_insert(0.0) += share * qty;
        }
    }
    out
}
