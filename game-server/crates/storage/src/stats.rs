//! Thống kê cho trang quản trị (docs/rules/admin.md#dòng-tiền-server, #thu-nhập-người-chơi, #giá-chợ-trời): dòng tiền
//! và thu nhập một người chơi từ `item_log` và `battle_log` (migration 0026), giá Chợ trời từ `market_listings` (0014,
//! chỉ mục 0050). Chỉ đọc; gom theo ngày (hay giờ) Việt Nam trong database, phần còn lại (trung vị, đáng ngờ, tách tiền
//! và đồ) do API quản trị tính.

use game_core::wallet::Currency;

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

/// Ô thời gian của mốc `at` (ms Unix) khi chia thành ô `bucket_ms` tính từ nửa đêm giờ Việt Nam, như
/// `(at + 25200000) / bucket_ms` của PostgreSQL: ô ngày là `vn_day`, ô giờ là số giờ Việt Nam từ 1970.
pub fn vn_bucket(at: u64, bucket_ms: u64) -> i64 {
    (at.saturating_add(VN_OFFSET_MS) / bucket_ms.max(1)) as i64
}

/// Giờ Việt Nam lệch UTC (ms).
pub const VN_OFFSET_MS: u64 = 7 * 3_600_000;

/// Một món được (`qty` > 0) và mất (`qty` < 0) của một nhân vật trong một ô thời gian, theo một nguồn.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct PlayerFlow {
    /// `vn_bucket`.
    pub bucket: i64,
    pub item_id: u32,
    pub source: String,
    pub created: u64,
    pub destroyed: u64,
}

/// Trận của một nhân vật trong một ô thời gian.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct PlayerBattles {
    pub bucket: i64,
    pub battles: u64,
    /// Trận thắng (`RESULT_WON`).
    pub won: u64,
    /// Tổng EXP dương.
    pub exp_gained: u64,
    /// Tổng EXP âm (thua mất EXP), số dương.
    pub exp_lost: u64,
}

/// Đồ, tiền được mất và trận của một nhân vật trong khoảng, theo ô thời gian.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct PlayerFlows {
    /// Theo (ô, món, nguồn), chỉ nhóm có dòng.
    pub flows: Vec<PlayerFlow>,
    /// Theo ô, chỉ ô có trận.
    pub battles: Vec<PlayerBattles>,
}

/// Một món đã bán trên Chợ trời (`status = 1`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Sale {
    pub id: u64,
    pub item_id: u32,
    pub qty: u32,
    /// Giá cả lần đăng (bằng tiền đã hỏi `market_sales`), không phải giá mỗi cái.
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
    /// Món `item_id` (40 Xu, 41 Xu khóa, 42 Kim) từ `since`: theo (ngày, nguồn), `top` người lãi và lỗ nhiều nhất, Xu
    /// thưởng trận theo ngày.
    fn economy(
        &self,
        item_id: u32,
        since: u64,
        top: usize,
    ) -> BoxFuture<'_, Result<Economy, StoreError>>;
    /// Đồ, tiền nhân vật `character_id` được và mất, và trận của nó, trong `[from, to)`, theo ô `vn_bucket(at,
    /// bucket_ms)`.
    fn player_flows(
        &self,
        character_id: i64,
        from: u64,
        to: u64,
        bucket_ms: u64,
    ) -> BoxFuture<'_, Result<PlayerFlows, StoreError>>;
    /// Món đã bán bằng `currency` (Xu hay Kim: hai loại giá không trộn) từ `since` (theo lúc bán), mới nhất trước, tối đa
    /// `limit` (≤ `SALES_MAX`); `item` lọc theo mã món.
    fn market_sales(
        &self,
        since: u64,
        item: Option<u32>,
        currency: Currency,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Sale>, StoreError>>;
    /// Số lần đăng bán bằng `currency` theo (ngày, món) từ `since` (theo lúc đăng).
    fn market_listed(
        &self,
        since: u64,
        item: Option<u32>,
        currency: Currency,
    ) -> BoxFuture<'_, Result<Vec<ListedDay>, StoreError>>;
}
