//! Lịch sử phiên boss thế giới (migration 0056, docs/rules/boss.md#lịch-sử-phiên; khác game gốc, chủ game chọn 08/12).
//! Bảng của phiên dựng ở `core::boss` (`Pool` lúc phiên hết).

use game_core::boss::{HistoryPage, Record};

use crate::{BoxFuture, StoreError};

/// Một trang của `boss_sessions` tối đa chừng này dòng.
pub const BOSS_PAGE_MAX: usize = 100;

pub trait BossStore: Send + Sync {
    /// Ghi một phiên đã hết, cả bảng, trong một transaction; trả mã. Ghi lại cùng phiên (cùng spawn, lúc mở) không thêm
    /// dòng mà trả mã đã có (thử lại sau lỗi database).
    fn boss_session_insert<'a>(&'a self, r: &'a Record) -> BoxFuture<'a, Result<u64, StoreError>>;
    /// Danh sách phiên, mới trước (lúc mở giảm dần), lọc theo spawn nếu có; `limit` tối đa `BOSS_PAGE_MAX`.
    fn boss_sessions(
        &self,
        spawn: Option<u32>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage, StoreError>>;
    /// Một phiên với mọi bậc và mọi dòng.
    fn boss_session(&self, id: u64) -> BoxFuture<'_, Result<Option<Record>, StoreError>>;
}
