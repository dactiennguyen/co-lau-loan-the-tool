//! Sự kiện Noel trong `Store` (docs/rules/snow.md): số đếm của từng nhân vật nằm trong `Welfare::snow` (`update_player` ghi); ở đây
//! chỉ đọc cả server: ai còn quà mốc chưa nhận của một đợt, thống kê một đợt.

use crate::{BoxFuture, StoreError};

/// Hai bảng mốc để hỏi, mỗi mốc là `(id, số cần)`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct SnowNeeds {
    pub boxes: Vec<(u32, u32)>,
    pub build: Vec<(u32, u32)>,
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct SnowStats {
    /// Số nhân vật đã có gì trong đợt, tổng hộp đã mở, tổng khối đã đắp.
    pub players: u64,
    pub boxes: u64,
    pub built: u64,
    /// Theo thứ tự mốc đã hỏi: `(số người đạt, số người đã nhận)`.
    pub box_milestones: Vec<(u64, u64)>,
    pub build_milestones: Vec<(u64, u64)>,
    /// Mở nhiều hộp nhất trước: `(mã nhân vật, tên, số hộp, số khối đã đắp)`.
    pub top: Vec<(i64, String, u32, u32)>,
}

pub trait SnowStore: Send + Sync {
    /// Mã các nhân vật của đợt `event` đã đạt ít nhất một mốc của một trong hai bảng mà chưa nhận.
    fn snow_owed<'a>(
        &'a self,
        event: u64,
        needs: &'a SnowNeeds,
    ) -> BoxFuture<'a, Result<Vec<i64>, StoreError>>;

    /// Thống kê đợt `event`, `top` người mở nhiều hộp nhất.
    fn snow_stats<'a>(
        &'a self,
        event: u64,
        needs: &'a SnowNeeds,
        top: u32,
    ) -> BoxFuture<'a, Result<SnowStats, StoreError>>;
}
