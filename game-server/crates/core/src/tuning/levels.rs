//! Khoá `level_exp`: bảng EXP lên cấp (docs/rules/characters.md#bảng-exp, docs/rules/admin.md#bảng-exp-chợ-trời).
//!
//! world.toml lưu `level_exp` là mốc EXP **tích luỹ** (cấp 1 là 0, mốc cuối chặn trên của cấp cao nhất). Bản sửa của
//! admin là **EXP cần mỗi cấp** (`exp_to_next`): một dòng `{level, exp}` cho mỗi cấp 1..=cấp tối đa, dòng cuối là thanh
//! EXP của cấp cao nhất (đầy thì đứng). Số dòng là cấp tối đa.

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, XU_MAX};

/// Cấp tối đa một bản sửa đặt được (world.toml không giới hạn chừng này; trang quản trị hiện mỗi cấp một dòng).
pub const LEVELS_MAX: usize = 1000;
/// Đổi quá chừng này % so với bản so sánh thì cảnh báo.
pub const BIG_CHANGE_PERCENT: u64 = 50;
/// Số cấp liệt kê trong một câu cảnh báo.
const LISTED: usize = 8;

/// Một dòng của bản sửa: EXP cần để từ cấp `level` lên cấp sau (cấp cao nhất: EXP tối đa của thanh).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct LevelExpRow {
    pub level: u16,
    pub exp: u64,
}

/// Bảng đang dùng của `cat`, mỗi cấp một dòng (world.toml không khai `level_exp` thì theo công thức `100 × cấp²`).
pub fn rows_of(cat: &Catalog) -> Vec<LevelExpRow> {
    (1..=cat.max_level())
        .map(|level| LevelExpRow {
            level,
            exp: cat.exp_to_next(level),
        })
        .collect()
}

/// Mốc tích luỹ (dạng `level_exp` của world.toml) từ các dòng; sai thì các câu báo.
pub fn table_of(rows: &[LevelExpRow]) -> Result<Vec<u64>, Vec<String>> {
    let mut bad = Vec::new();
    if rows.is_empty() {
        bad.push("level_exp: cần ít nhất 1 cấp".to_string());
    }
    if rows.len() > LEVELS_MAX {
        bad.push(format!("level_exp: tối đa {LEVELS_MAX} cấp"));
    }
    let mut out = Vec::with_capacity(rows.len() + 1);
    out.push(0u64);
    let mut total = 0u64;
    for (i, r) in rows.iter().enumerate() {
        if r.level as usize != i + 1 {
            bad.push(format!(
                "level_exp: dòng {} phải là cấp {} (đang là cấp {}); các cấp liền nhau từ 1",
                i + 1,
                i + 1,
                r.level
            ));
        }
        if r.exp == 0 {
            bad.push(format!("level_exp cấp {}: exp phải lớn hơn 0", r.level));
        }
        total = total.saturating_add(r.exp);
        out.push(total);
    }
    if total > XU_MAX {
        bad.push(format!("level_exp: tổng EXP tối đa {XU_MAX}"));
    }
    if bad.is_empty() {
        Ok(out)
    } else {
        Err(bad)
    }
}

/// Cảnh báo (không chặn) của bảng `next` so với `base` (`what`: "mặc định" hay "bản đang chạy"): cấp tối đa đổi, cấp
/// đổi quá 50%, mốc thấp hơn (người đang có EXP vượt mốc mới lên cấp ngay, có thể nhiều cấp).
pub fn warnings(next: &Catalog, base: &Catalog, what: &str) -> Vec<String> {
    let mut out = Vec::new();
    let (top, old_top) = (next.max_level(), base.max_level());
    if top > old_top {
        out.push(format!(
            "level_exp: cấp tối đa {top} ({what} {old_top}): người đang ở cấp {old_top} đầy thanh EXP lên cấp ngay \
             lúc lưu; quái, nhiệm vụ, quà theo cấp vẫn chỉ tới cấp đã khai"
        ));
    } else if top < old_top {
        out.push(format!(
            "level_exp: cấp tối đa hạ từ {old_top} ({what}) xuống {top}: không lưu được nếu đã có nhân vật trên cấp {top}"
        ));
    }
    let both = top.min(old_top);
    let mut big = Vec::new();
    let mut lower = 0usize;
    for level in 1..=both {
        let (a, b) = (next.exp_to_next(level), base.exp_to_next(level));
        if a < b {
            lower += 1;
        }
        let diff = a.abs_diff(b) as u128 * 100;
        if b > 0 && diff > b as u128 * BIG_CHANGE_PERCENT as u128 {
            let pct = (a as u128 * 100 / b as u128) as u64;
            big.push(format!("cấp {level} {b} → {a} ({pct}%)"));
        }
    }
    if !big.is_empty() {
        let more = big.len().saturating_sub(LISTED);
        let mut text = format!(
            "level_exp: {} cấp đổi quá {BIG_CHANGE_PERCENT}% so với {what}: {}",
            big.len(),
            big[..big.len().min(LISTED)].join(", ")
        );
        if more > 0 {
            text.push_str(&format!(" và {more} cấp khác"));
        }
        out.push(text);
    }
    if lower > 0 {
        out.push(format!(
            "level_exp: {lower} cấp cần ít EXP hơn {what}: người đang có EXP vượt mốc mới lên cấp ngay lúc lưu (người \
             online) hay lần vào game sau, có thể nhiều cấp một lần, nhận điểm như thường nhưng không nhận thư quà lên cấp của các \
             mốc đó"
        ));
    }
    out
}
