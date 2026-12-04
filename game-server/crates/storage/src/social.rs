//! Chặn chat và báo cáo trong `Store` (`docs/rules/social.md`): danh sách chặn của từng nhân vật, báo cáo cho trang quản trị.

use game_core::social::{BlockResult, Blocked, Report, ReportResult};

use crate::{BoxFuture, StoreError};

pub trait SocialStore: Send + Sync {
    /// Người `owner` đang chặn (mã, tên hiện tại), chưa xếp thứ tự.
    fn blocks(&self, owner: i64) -> BoxFuture<'_, Result<Vec<Blocked>, StoreError>>;
    /// Một bước: kiểm nhân vật có thật, đã chặn rồi thì thôi, chưa đủ `max` người thì thêm.
    fn block(
        &self,
        owner: i64,
        target: i64,
        max: usize,
    ) -> BoxFuture<'_, Result<BlockResult, StoreError>>;
    /// `true` khi người đó có trong danh sách và vừa được bỏ.
    fn unblock(&self, owner: i64, target: i64) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Một bước: ghi báo cáo (báo lại cùng người thì đổi lý do, giờ, tăng số lần) rồi chặn người đó nếu danh sách
    /// chặn chưa đủ `max_blocks`.
    fn report(
        &self,
        reporter: i64,
        target: i64,
        reason: u8,
        max_blocks: usize,
    ) -> BoxFuture<'_, Result<ReportResult, StoreError>>;
    /// Báo cáo mới nhất trước (trang quản trị) và tổng số dòng.
    fn reports(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<(Vec<Report>, u64), StoreError>>;
}
