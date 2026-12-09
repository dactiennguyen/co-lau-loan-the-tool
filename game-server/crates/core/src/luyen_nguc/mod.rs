//! Luyện Ngục 1–4 (M18–M21): đánh quái cần Nhẫn Luyện Ngục đủ tầng còn độ bền, mỗi trận nhẫn mất đúng 1 độ bền, EXP
//! thắng trận x2. Luật: docs/rules/luyen-nguc.md. Số đo của game gốc: docs/app/events/19-luyen-nguc.md.
//!
//! Nhẫn là `smith.ring_tiers` (tầng N là phần tử thứ N, như Ghép Nhẫn Luyện Ngục); nhẫn tầng cao dùng được ở tầng thấp.

use serde::{Deserialize, Serialize};

use crate::action::GameError;
use crate::data::Catalog;
use crate::model::Player;

mod messages;
pub use messages::{LuyenNgucError, LuyenNgucNotice};

/// `[luyen_nguc]` của `data/world.toml`.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct LuyenNgucRules {
    /// `[bản đồ, tầng]`: đánh quái ở bản đồ này cần Nhẫn Luyện Ngục tầng ≥ tầng, còn độ bền
    /// (game gốc: M18–M21 là tầng 1–4, HB1 02/12).
    pub floors: Vec<(u16, u8)>,
    /// % EXP thắng trận với quái ở các bản đồ trên, trước Tăng Kinh Nghiệm và sự kiện. [project đặt] 200 = x2 so với
    /// quái ngoài (người dùng 04/12).
    pub exp_percent: u32,
    /// % Xu thắng trận với quái ở các bản đồ trên (Xu của quái và viên vàng). 100 = như quái ngoài (chủ game 08/12).
    pub xu_percent: u32,
    /// % tỉ lệ ra của mỗi dòng bảng rơi theo cấp (`[[drop_band]]`) với quái Luyện Ngục ([`floor_mob`]), sau % sự kiện,
    /// không quá 100 %; 0 là không bốc bảng cấp, chỉ rơi đồ riêng của quái. Đồ riêng của quái không đổi (chủ game 08/12).
    pub band_drop_percent: u32,
    /// Bảng rơi theo cấp riêng của quái Luyện Ngục ([`floor_mob`]), cùng dạng `[[drop_band]]`. Rỗng: dùng chung
    /// `[[drop_band]]` với quái ngoài. Có ít nhất một bậc: quái Luyện Ngục chỉ bốc bảng này (cấp không nằm trong bậc nào
    /// thì không bốc), `[[drop_band]]` không còn áp cho chúng; `band_drop_percent` vẫn nhân tỉ lệ mỗi dòng. Rỗng thì không
    /// ghi ra: JSON, TOML và dấu mặc định của bản sửa cũ giữ y như trước khi có trường.
    #[serde(skip_serializing_if = "Vec::is_empty")]
    pub drop_bands: Vec<crate::ground::DropBand>,
}

impl Default for LuyenNgucRules {
    fn default() -> Self {
        LuyenNgucRules {
            floors: vec![(18, 1), (19, 2), (20, 3), (21, 4)],
            exp_percent: 200,
            xu_percent: 100,
            band_drop_percent: 100,
            drop_bands: Vec::new(),
        }
    }
}

const EXP_PERCENT_MAX: u32 = 10_000;
/// Trần của `xu_percent`, `band_drop_percent`.
const PERCENT_MAX: u32 = 10_000;

/// Tầng Luyện Ngục của bản đồ `map`, nếu có.
pub fn floor(cat: &Catalog, map: u16) -> Option<u8> {
    cat.luyen_nguc
        .floors
        .iter()
        .find(|(m, _)| *m == map)
        .map(|&(_, f)| f)
}

/// Tầng của Nhẫn Luyện Ngục `item_id` (1 là `ring_tiers[0]`), nếu là nhẫn Luyện Ngục.
pub fn ring_tier(cat: &Catalog, item_id: u32) -> Option<u8> {
    let i = cat.smith.ring_tiers.iter().position(|&r| r == item_id)?;
    u8::try_from(i + 1).ok()
}

/// Tầng còn thiếu nhẫn ở bản đồ `map`: bản đồ Luyện Ngục mà không đeo Nhẫn Luyện Ngục tầng đủ cao còn độ bền.
fn missing_ring(cat: &Catalog, p: &Player, map: u16) -> Option<u8> {
    let need = floor(cat, map)?;
    let ok = p.equipment.iter().any(|e| {
        ring_tier(cat, e.item_id).is_some_and(|t| t >= need)
            && !crate::items::broken(cat, e.item_id, e.durability)
    });
    (!ok).then_some(need)
}

/// Đánh quái ở bản đồ `map` được không: bản đồ không phải Luyện Ngục, hay đang đeo Nhẫn Luyện Ngục tầng đủ cao còn
/// độ bền. Lời từ chối như game gốc lúc thách đấu mà thiếu nhẫn (`s2c/1256`, HB1 02/12); game gốc mở trận rồi thua
/// ngay ở nước 0, bản làm lại chặn trước khi mở trận (người dùng 04/12).
pub fn check(cat: &Catalog, p: &Player, map: u16) -> Result<(), GameError> {
    match missing_ring(cat, p, map) {
        Some(floor) => Err(LuyenNgucError::NeedRing { floor }.into()),
        None => Ok(()),
    }
}

/// Lời báo lúc vừa tới bản đồ `map` (game gốc gửi `s2c/1256` ngay khi vào tầng): chỉ khi đánh quái ở đây sẽ bị chặn.
pub fn arrival_notice(cat: &Catalog, p: &Player, map: u16) -> Option<LuyenNgucNotice> {
    missing_ring(cat, p, map).map(|floor| LuyenNgucNotice::NeedRing { floor })
}

/// % EXP thắng trận với quái đứng ở bản đồ `map` (100 ngoài Luyện Ngục).
pub fn exp_percent(cat: &Catalog, map: u16) -> u32 {
    if floor(cat, map).is_some() {
        cat.luyen_nguc.exp_percent
    } else {
        100
    }
}

/// % Xu thắng trận với quái đứng ở bản đồ `map` (100 ngoài Luyện Ngục).
pub fn xu_percent(cat: &Catalog, map: u16) -> u32 {
    if floor(cat, map).is_some() {
        cat.luyen_nguc.xu_percent
    } else {
        100
    }
}

/// Quái Luyện Ngục: có chỗ đứng (`[[spawn]]`) ở một tầng. Bốc đồ chỉ biết loại quái, nên bảng rơi theo cấp xét loại quái
/// thay vì chỗ đứng (quái Luyện Ngục chỉ đứng ở M18–M21).
pub fn floor_mob(cat: &Catalog, mob: u32) -> bool {
    cat.spawns
        .iter()
        .any(|s| s.mob == mob && floor(cat, s.map).is_some())
}

/// Quái `mob` bốc bảng rơi theo cấp riêng của Luyện Ngục (`drop_bands` có bậc và `mob` là quái Luyện Ngục).
pub fn own_bands(cat: &Catalog, mob: u32) -> bool {
    !cat.luyen_nguc.drop_bands.is_empty() && floor_mob(cat, mob)
}

/// Cảnh báo (không chặn) khi lưu `luyen_nguc`: bảng riêng có bậc mà một quái Luyện Ngục không rơi được gì từ nó (cấp
/// không nằm trong nhóm nào, hay nhóm của nó không có lần bốc). Quái đó không quay về bảng chung.
pub fn warnings(cat: &Catalog) -> Vec<String> {
    if cat.luyen_nguc.drop_bands.is_empty() {
        return Vec::new();
    }
    cat.mobs
        .iter()
        .filter(|m| floor_mob(cat, m.id))
        .filter(|m| crate::ground::band_of(cat, m).is_none_or(|b| b.rolls.is_empty()))
        .map(|m| {
            format!(
                "luyen_nguc.drop_bands: quái {} {} (cấp {}) không có lần bốc nào trong bảng riêng: không rơi đồ theo cấp",
                m.id, m.name, m.level
            )
        })
        .collect()
}

/// % tỉ lệ ra của bảng rơi theo cấp cho quái `mob` (100 với quái ngoài Luyện Ngục).
pub fn band_drop_percent(cat: &Catalog, mob: u32) -> u32 {
    if cat.luyen_nguc.band_drop_percent != 100 && floor_mob(cat, mob) {
        cat.luyen_nguc.band_drop_percent
    } else {
        100
    }
}

/// Nhân tỉ lệ `chance` với `percent`%, không quá 1 (100 thì giữ nguyên số).
pub fn scale_chance(chance: f64, percent: u32) -> f64 {
    if percent == 100 {
        chance
    } else {
        (chance * percent as f64 / 100.0).min(1.0)
    }
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.luyen_nguc;
    if r.exp_percent == 0 || r.exp_percent > EXP_PERCENT_MAX {
        out.push(format!("luyen_nguc: exp_percent cần 1–{EXP_PERCENT_MAX}"));
    }
    if r.xu_percent > PERCENT_MAX {
        out.push(format!("luyen_nguc: xu_percent cần 0–{PERCENT_MAX}"));
    }
    if r.band_drop_percent > PERCENT_MAX {
        out.push(format!("luyen_nguc: band_drop_percent cần 0–{PERCENT_MAX}"));
    }
    crate::ground::bands_problems(cat, &r.drop_bands, "luyen_nguc.drop_bands", out);
    let tiers = cat.smith.ring_tiers.len();
    // Không đòi bản đồ phải có: dữ liệu mẫu của test không có M18–M21, khai thừa thì không chặn gì.
    for (i, &(map, f)) in r.floors.iter().enumerate() {
        if f == 0 || f as usize > tiers {
            out.push(format!(
                "luyen_nguc: tầng {f} của bản đồ {map} cần 1–{tiers} (số nhẫn trong smith.ring_tiers)"
            ));
        }
        if r.floors[..i].iter().any(|(m, _)| *m == map) {
            out.push(format!("luyen_nguc: bản đồ {map} khai hai lần"));
        }
    }
}

#[cfg(test)]
mod tests;
