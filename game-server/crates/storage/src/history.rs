//! Lịch sử trận và nhận, mất đồ (migration 0026, docs/rules/admin.md#lịch-sử-trận-và-đồ). Server ghi theo lô
//! (`history_write`), trang quản trị đọc theo người chơi và gom thống kê rơi.

use crate::{BoxFuture, StoreError};

/// Một món thả ra đất sau trận.
#[derive(Debug, Clone, PartialEq, Eq, serde::Serialize, serde::Deserialize)]
pub struct DropRow {
    pub item: u32,
    pub qty: u32,
    #[serde(default)]
    pub quality: u8,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct BattleRow {
    pub id: u64,
    pub at: u64,
    pub character_id: i64,
    pub mob_id: u32,
    pub spawn: u32,
    pub map: u16,
    pub level: u16,
    pub mob_level: u16,
    /// `RESULT_*`.
    pub result: u8,
    pub turns: u32,
    pub ms: u64,
    /// Thua: số âm là EXP mất.
    pub exp: i64,
    pub xu: u64,
    pub drops: Vec<DropRow>,
    /// Có bốc đồ rơi (không: boss, chênh cấp quá xa); thống kê rơi chỉ tính các trận này.
    pub rolled: bool,
    pub drop_percent: u32,
    pub xu_khoa_percent: u32,
}

pub const RESULT_WON: u8 = 1;
pub const RESULT_LOST: u8 = 2;
pub const RESULT_FLED: u8 = 3;

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ItemRow {
    pub id: u64,
    pub at: u64,
    pub character_id: i64,
    pub item_id: u32,
    pub qty: i64,
    pub source: String,
    pub roll: u32,
    pub quality: u8,
    pub plus: u8,
    pub balance_after: i64,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct HistoryPage<T> {
    pub rows: Vec<T>,
    pub total: u64,
}

/// Tổng của một món qua các trận thắng của một nhóm (quái, % sự kiện).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ItemStat {
    pub item_id: u32,
    /// Tổng số lượng.
    pub sum: u64,
    /// Tổng bình phương số lượng mỗi trận (tính phương sai).
    pub sum_sq: u64,
    /// Số trận có món này.
    pub hits: u64,
}

/// Các trận thắng có bốc đồ rơi của một quái dưới cùng % sự kiện.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct DropStat {
    pub mob_id: u32,
    pub drop_percent: u32,
    pub xu_khoa_percent: u32,
    pub battles: u64,
    pub items: Vec<ItemStat>,
}

/// Tối đa số dòng một lần đọc.
pub const HISTORY_PAGE_MAX: usize = 200;

pub trait HistoryStore: Send + Sync {
    /// Ghi một lô (`id` bỏ qua).
    fn history_write(
        &self,
        battles: Vec<BattleRow>,
        items: Vec<ItemRow>,
    ) -> BoxFuture<'_, Result<(), StoreError>>;
    /// Trận của một nhân vật, mới trước.
    fn battle_log(
        &self,
        character_id: i64,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage<BattleRow>, StoreError>>;
    /// Nhận, mất đồ của một nhân vật, mới trước; `source` lọc theo nguồn, `item` theo mã món.
    fn item_log<'a>(
        &'a self,
        character_id: i64,
        source: Option<&'a str>,
        item: Option<u32>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ItemRow>, StoreError>>;
    /// Trận thắng có bốc đồ rơi (`rolled`) từ `since` (ms Unix), gom theo quái và % sự kiện.
    fn drop_stats(&self, since: u64) -> BoxFuture<'_, Result<Vec<DropStat>, StoreError>>;
    /// Xoá dòng trước `before`; trả số dòng trận, số dòng đồ đã xoá.
    fn history_prune(&self, before: u64) -> BoxFuture<'_, Result<(u64, u64), StoreError>>;
}
