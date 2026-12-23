//! Mốc tiêu Kim trong `Store` (docs/rules/spend.md): số Kim và mốc đã nhận của từng nhân vật nằm trong `Welfare::spend`
//! (`update_player` ghi); ở đây chỉ đọc cả server: ai còn quà chưa nhận của một đợt, thống kê một đợt.

use crate::{BoxFuture, StoreError};

/// Mốc để hỏi: `(id, số Kim cần)`.
pub type SpendNeed = (u32, u64);

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct SpendStats {
    /// Số nhân vật đã tiêu Kim trong đợt và tổng số Kim.
    pub players: u64,
    pub total: u64,
    /// Theo thứ tự mốc đã hỏi: `(số người đạt, số người đã nhận)`.
    pub milestones: Vec<(u64, u64)>,
    /// Tiêu nhiều nhất trước: `(mã nhân vật, tên, số Kim, số mốc đã nhận)`.
    pub top: Vec<(i64, String, u64, u32)>,
}

pub trait SpendStore: Send + Sync {
    /// Mã các nhân vật của đợt `event` đã đạt ít nhất một mốc trong `needs` mà chưa nhận.
    fn spend_owed<'a>(
        &'a self,
        event: u64,
        needs: &'a [SpendNeed],
    ) -> BoxFuture<'a, Result<Vec<i64>, StoreError>>;

    /// Thống kê đợt `event`, `top` người tiêu nhiều nhất.
    fn spend_stats<'a>(
        &'a self,
        event: u64,
        needs: &'a [SpendNeed],
        top: u32,
    ) -> BoxFuture<'a, Result<SpendStats, StoreError>>;
}
