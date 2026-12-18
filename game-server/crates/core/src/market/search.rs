//! Tìm theo tên, xếp theo giá (`docs/rules/market.md#tìm-và-xếp`). Game gốc không có (yêu cầu người dùng 03/12): gói xin
//! trang duy nhất của game gốc (`c2s/1192`) không có chuỗi tìm hay trường xếp.

use std::cmp::Reverse;

use unicode_normalization::char::is_combining_mark;
use unicode_normalization::UnicodeNormalization;

use super::{Listing, MarketError};
use crate::action::GameError;
use crate::data::Catalog;
use crate::wallet::Currency;

/// Số ký tự tối đa của từ khoá (sau khi cắt dấu cách hai đầu); ô nhập của client cũng giới hạn 32.
pub const QUERY_MAX: usize = 32;

#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub enum Sort {
    /// Mới đăng trước (như game gốc).
    #[default]
    Newest,
    /// Giá mỗi cái tăng dần.
    PriceUp,
    /// Giá mỗi cái giảm dần.
    PriceDown,
}

impl Sort {
    pub fn from_u8(v: u8) -> Option<Self> {
        match v {
            0 => Some(Self::Newest),
            1 => Some(Self::PriceUp),
            2 => Some(Self::PriceDown),
            _ => None,
        }
    }

    pub fn as_u8(self) -> u8 {
        match self {
            Self::Newest => 0,
            Self::PriceUp => 1,
            Self::PriceDown => 2,
        }
    }
}

/// Lọc và cách xếp một trang. `items: None` là không lọc; `Some(v)` chỉ giữ món có mã trong `v` (rỗng: không món nào).
/// `currency: None` là mọi loại tiền; `Some(c)` chỉ giữ tin bán bằng `c`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Filter {
    pub items: Option<Vec<u32>>,
    pub currency: Option<Currency>,
    pub sort: Sort,
}

impl Filter {
    pub fn keeps(&self, l: &Listing) -> bool {
        self.items
            .as_ref()
            .is_none_or(|v| v.contains(&l.item.item_id))
            && self.currency.is_none_or(|c| l.currency == c)
    }
}

/// Giá mỗi cái: giá cả lần đăng chia số lượng, làm tròn xuống (số lượng 0 coi như 1).
pub fn unit_price(price: u64, qty: u16) -> u64 {
    price / u64::from(qty.max(1))
}

/// Chữ đưa về dạng so sánh: chữ thường, bỏ dấu (NFD rồi bỏ dấu kết hợp), đ/Đ thành d.
pub fn fold(text: &str) -> String {
    text.nfd()
        .filter(|c| !is_combining_mark(*c))
        .flat_map(char::to_lowercase)
        .map(|c| if c == 'đ' { 'd' } else { c })
        .collect()
}

/// Mã các vật phẩm trong catalog có tên chứa từ khoá (không phân biệt hoa thường, dấu). Từ khoá rỗng (sau khi cắt dấu
/// cách): `Ok(None)`, không lọc. Dài quá `QUERY_MAX` ký tự: lời từ chối.
pub fn matching_items(cat: &Catalog, query: &str) -> Result<Option<Vec<u32>>, GameError> {
    let q = query.trim();
    if q.chars().count() > QUERY_MAX {
        return Err(MarketError::QueryTooLong { max: QUERY_MAX }.into());
    }
    if q.is_empty() {
        return Ok(None);
    }
    let key = fold(q);
    Ok(Some(
        cat.items
            .iter()
            .filter(|i| fold(&i.name).contains(&key))
            .map(|i| i.id)
            .collect(),
    ))
}

/// Xếp như server Postgres: mới nhất là mã giảm dần; theo giá: tin Xu trước rồi tin Ken (mã tiền tăng, hai loại tiền
/// không so với nhau), trong mỗi loại theo giá mỗi cái, bằng nhau thì mã giảm dần (mới trước).
pub fn sort_listings(rows: &mut [&Listing], sort: Sort) {
    let unit = |l: &Listing| unit_price(l.price, l.item.qty);
    let cur = |l: &Listing| l.currency as u8;
    match sort {
        Sort::Newest => rows.sort_by_key(|l| Reverse(l.id)),
        Sort::PriceUp => rows.sort_by_key(|l| (cur(l), unit(l), Reverse(l.id))),
        Sort::PriceDown => rows.sort_by_key(|l| (cur(l), Reverse(unit(l)), Reverse(l.id))),
    }
}
