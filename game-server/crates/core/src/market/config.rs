//! `[market]` của `data/world.toml`: phí, thời gian bán, phí chợ, khoảng giá, số món đang bán tối đa. Luật:
//! docs/rules/market.md#cấu-hình. Sửa lúc chạy bằng khoá `market` của trang quản trị (`tuning::MARKET`).

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, XU_MAX};

/// Một giờ, ms.
pub const HOUR_MS: u64 = 3_600_000;
/// Thời gian bán dài nhất mỗi lần đăng hay gia hạn: 30 ngày.
pub const HOURS_MAX: u16 = 720;
/// Phí chợ cao nhất: cao hơn thì người bán nhận âm.
pub const FEE_PERCENT_MAX: u8 = 100;

/// Luật Chợ trời. Mặc định (không khai `[market]`) là số của game gốc (docs/rules/market.md#luật).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct MarketRules {
    /// Phí mỗi lần đăng bán và mỗi lần gia hạn, Xu; không hoàn.
    pub list_fee: u64,
    /// Thời gian bán mỗi lần đăng; gia hạn cộng thêm chừng này vào hạn cũ. Giờ (gói MarketInfo gửi `u16` giờ).
    pub list_hours: u16,
    /// %, trừ vào tiền người bán nhận (làm tròn xuống); tính theo số đang chạy lúc bán được.
    pub fee_percent: u8,
    /// Giá cả lần đăng (không phải giá mỗi cái), Xu.
    pub price_min: u64,
    pub price_max: u64,
    /// Số món một người đang bán (kể cả món hết hạn chưa về thư).
    pub listings_max: u8,
}

impl Default for MarketRules {
    fn default() -> Self {
        MarketRules {
            list_fee: 1_000,
            list_hours: 24,
            fee_percent: 5,
            price_min: 1_000,
            price_max: 100_000_000,
            listings_max: 20,
        }
    }
}

impl MarketRules {
    /// Thời gian bán mỗi lần đăng hay gia hạn, ms.
    pub fn list_ms(&self) -> u64 {
        self.list_hours as u64 * HOUR_MS
    }

    /// Phí chợ của giá `price`, làm tròn xuống.
    pub fn fee(&self, price: u64) -> u64 {
        (price as u128 * self.fee_percent as u128 / 100) as u64
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.market;
    if r.list_fee > XU_MAX {
        out.push(format!("market: list_fee tối đa {XU_MAX}"));
    }
    if !(1..=HOURS_MAX).contains(&r.list_hours) {
        out.push(format!("market: list_hours cần 1–{HOURS_MAX}"));
    }
    if r.fee_percent > FEE_PERCENT_MAX {
        out.push(format!("market: fee_percent cần 0–{FEE_PERCENT_MAX}"));
    }
    // Giá lưu cột BIGINT `CHECK (price > 0)`, ô giá của client nhập tối đa 13 chữ số (= XU_MAX).
    if r.price_min == 0 || r.price_min > r.price_max || r.price_max > XU_MAX {
        out.push(format!("market: cần 1 ≤ price_min ≤ price_max ≤ {XU_MAX}"));
    }
    if r.listings_max == 0 {
        out.push("market: listings_max cần 1–255".into());
    }
}

/// Cảnh báo (không chặn) khi luật khác `world.toml`: món đang bán giữ hạn, giá cũ; phí chợ mới tính cả món đang bán.
pub fn warnings(next: &MarketRules, default: &MarketRules) -> Vec<String> {
    let mut out = Vec::new();
    if next.fee_percent != default.fee_percent {
        out.push(format!(
            "market.fee_percent {}% (mặc định {}%): tính cả cho món đang bán khi bán được sau lúc lưu",
            next.fee_percent, default.fee_percent
        ));
    }
    if next.fee_percent > 50 {
        out.push(format!(
            "market.fee_percent {}%: người bán chỉ nhận {}% giá",
            next.fee_percent,
            100 - next.fee_percent as u32
        ));
    }
    if next.list_hours != default.list_hours {
        out.push(format!(
            "market.list_hours {} giờ (mặc định {}): món đang bán giữ hạn cũ; lần đăng và gia hạn sau theo số mới",
            next.list_hours, default.list_hours
        ));
    }
    if next.price_min > default.price_min || next.price_max < default.price_max {
        out.push(
            "market: khoảng giá hẹp hơn mặc định: món đang bán ngoài khoảng mới vẫn bán theo giá đã đăng".into(),
        );
    }
    if next.listings_max < default.listings_max {
        out.push(format!(
            "market.listings_max {} (mặc định {}): người đang bán nhiều hơn giữ món, chỉ không đăng thêm được",
            next.listings_max, default.listings_max
        ));
    }
    let money = |v: u64, d: u64| d > 0 && (v * 2 < d || v > d.saturating_mul(2));
    if money(next.list_fee, default.list_fee) {
        out.push(format!(
            "market.list_fee {} bằng {:.0}% mặc định {}",
            next.list_fee,
            next.list_fee as f64 / default.list_fee as f64 * 100.0,
            default.list_fee
        ));
    }
    out
}
