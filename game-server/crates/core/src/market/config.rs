//! `[market]` của `data/world.toml`: phí, thời gian bán, phí chợ, khoảng giá, số món đang bán tối đa, bán bằng Ken. Luật:
//! docs/rules/market.md#cấu-hình. Sửa lúc chạy bằng khoá `market` của trang quản trị (`tuning::MARKET`).

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, XU_MAX};
use crate::wallet::Currency;

/// Một giờ, ms.
pub const HOUR_MS: u64 = 3_600_000;
/// Thời gian bán dài nhất mỗi lần đăng hay gia hạn: 30 ngày.
pub const HOURS_MAX: u16 = 720;
/// Phí chợ cao nhất: cao hơn thì người bán nhận âm.
pub const FEE_PERCENT_MAX: u8 = 100;

/// Luật Chợ trời. Mặc định (không khai `[market]`) là số của game gốc (docs/rules/market.md#luật); trường thiếu (cấu
/// hình cũ của admin chưa có các trường Ken) lấy mặc định.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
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
    /// Cho đăng bán bằng Ken (khác game gốc, chủ game chọn 13/12). Tắt: client ẩn lựa chọn, server từ chối tin Ken mới;
    /// tin Ken đang bán vẫn mua được. Phí đăng bán, gia hạn vẫn là `list_fee` Xu.
    pub luong_enabled: bool,
    /// Giá cả lần đăng khi bán bằng Ken, Ken.
    pub luong_price_min: u64,
    pub luong_price_max: u64,
    /// Phí chợ của tin Ken, %, làm tròn xuống như `fee_percent`.
    pub luong_fee_percent: u8,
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
            luong_enabled: true,
            luong_price_min: 1,
            luong_price_max: 100_000,
            luong_fee_percent: 5,
        }
    }
}

impl MarketRules {
    /// Thời gian bán mỗi lần đăng hay gia hạn, ms.
    pub fn list_ms(&self) -> u64 {
        self.list_hours as u64 * HOUR_MS
    }

    /// Khoảng giá cả lần đăng của tiền `cur` (Xu hay Ken).
    pub fn price_range(&self, cur: Currency) -> (u64, u64) {
        match cur {
            Currency::Luong => (self.luong_price_min, self.luong_price_max),
            Currency::Xu | Currency::XuKhoa => (self.price_min, self.price_max),
        }
    }

    /// Phí chợ (%) của tin bán bằng `cur`.
    pub fn fee_percent_of(&self, cur: Currency) -> u8 {
        match cur {
            Currency::Luong => self.luong_fee_percent,
            Currency::Xu | Currency::XuKhoa => self.fee_percent,
        }
    }

    /// Phí chợ của giá `price` bán bằng `cur`, làm tròn xuống.
    pub fn fee(&self, cur: Currency, price: u64) -> u64 {
        (price as u128 * self.fee_percent_of(cur) as u128 / 100) as u64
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
    if r.luong_fee_percent > FEE_PERCENT_MAX {
        out.push(format!("market: luong_fee_percent cần 0–{FEE_PERCENT_MAX}"));
    }
    // Ken cũng có trần XU_MAX (`wallet`), ô giá của client như Xu.
    if r.luong_price_min == 0 || r.luong_price_min > r.luong_price_max || r.luong_price_max > XU_MAX
    {
        out.push(format!(
            "market: cần 1 ≤ luong_price_min ≤ luong_price_max ≤ {XU_MAX}"
        ));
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
    if next.luong_fee_percent != default.luong_fee_percent {
        out.push(format!(
            "market.luong_fee_percent {}% (mặc định {}%): tính cả cho tin Ken đang bán khi bán được sau lúc lưu",
            next.luong_fee_percent, default.luong_fee_percent
        ));
    }
    if next.luong_fee_percent > 50 {
        out.push(format!(
            "market.luong_fee_percent {}%: người bán bằng Ken chỉ nhận {}% giá",
            next.luong_fee_percent,
            100 - next.luong_fee_percent as u32
        ));
    }
    if !next.luong_enabled && default.luong_enabled {
        out.push(
            "market.luong_enabled tắt: không đăng bán bằng Ken được nữa; tin Ken đang bán vẫn mua được tới khi hết hạn".into(),
        );
    }
    if next.luong_price_min > default.luong_price_min
        || next.luong_price_max < default.luong_price_max
    {
        out.push(
            "market: khoảng giá Ken hẹp hơn mặc định: tin Ken đang bán ngoài khoảng mới vẫn bán theo giá đã đăng".into(),
        );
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
