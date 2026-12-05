//! Thống kê cho trang quản trị (docs/rules/admin.md#dòng-tiền-server, #giá-chợ-trời): dòng tiền từ `item_log` và
//! `battle_log` (migration 0026), giá Chợ trời từ `market_listings` (0014, chỉ mục 0050). Chỉ đọc; gom theo ngày Việt Nam
//! (`vn_day`) trong database, phần còn lại (trung vị, đáng ngờ) do API quản trị tính.

use crate::{BoxFuture, StoreError};

/// Một loại tiền được tạo ra (`qty` > 0) và mất đi (`qty` < 0) trong một ngày Việt Nam, theo một nguồn.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct MoneyFlow {
    /// Ngày Việt Nam (số ngày từ 1970-01-01, `vn_day`).
    pub day: i64,
    pub source: String,
    pub created: u64,
    pub destroyed: u64,
}

/// Tổng được, mất của một nhân vật trong khoảng.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct MoneyHolder {
    pub character_id: i64,
    /// Tên hiện tại; rỗng khi nhân vật đã bị xoá.
    pub name: String,
    pub created: u64,
    pub destroyed: u64,
}

impl MoneyHolder {
    pub fn net(&self) -> i64 {
        self.created as i64 - self.destroyed as i64
    }
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Economy {
    /// Theo (ngày, nguồn).
    pub flows: Vec<MoneyFlow>,
    /// Lãi nhiều nhất trước (chỉ người lãi); tối đa `top`.
    pub gainers: Vec<MoneyHolder>,
    /// Lỗ nhiều nhất trước (chỉ người lỗ); tối đa `top`.
    pub losers: Vec<MoneyHolder>,
    /// Xu thưởng trận theo bảng trận (`battle_log.xu`), theo ngày: để đối chiếu với nguồn `battle` của Xu.
    pub battle_xu: Vec<(i64, u64)>,
}

/// Một món đã bán trên Chợ trời (`status = 1`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Sale {
    pub id: u64,
    pub item_id: u32,
    pub qty: u32,
    /// Giá cả lần đăng (Xu), không phải giá mỗi cái.
    pub price: u64,
    pub plus: u8,
    pub quality: u8,
    pub element: u8,
    pub seller_id: i64,
    /// Tên lúc đăng.
    pub seller: String,
    /// `None` khi người mua đã bị xoá.
    pub buyer_id: Option<i64>,
    /// Tên hiện tại của người mua.
    pub buyer: Option<String>,
    pub listed_at: u64,
    pub sold_at: u64,
}

/// Số lần đăng bán một món trong một ngày Việt Nam (theo lúc đăng, mọi trạng thái).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ListedDay {
    pub day: i64,
    pub item_id: u32,
    pub listings: u64,
}

/// Tối đa số món đã bán một lần đọc (mới nhất trước).
pub const SALES_MAX: usize = 20_000;

pub trait StatsStore: Send + Sync {
    /// Món `item_id` (40 Xu, 41 Xu khóa, 42 Lượng) từ `since`: theo (ngày, nguồn), `top` người lãi và lỗ nhiều nhất, Xu
    /// thưởng trận theo ngày.
    fn economy(
        &self,
        item_id: u32,
        since: u64,
        top: usize,
    ) -> BoxFuture<'_, Result<Economy, StoreError>>;
    /// Món đã bán từ `since` (theo lúc bán), mới nhất trước, tối đa `limit` (≤ `SALES_MAX`); `item` lọc theo mã món.
    fn market_sales(
        &self,
        since: u64,
        item: Option<u32>,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Sale>, StoreError>>;
    /// Số lần đăng bán theo (ngày, món) từ `since` (theo lúc đăng).
    fn market_listed(
        &self,
        since: u64,
        item: Option<u32>,
    ) -> BoxFuture<'_, Result<Vec<ListedDay>, StoreError>>;
}
