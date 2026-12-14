//! Điểm năng động trong `Store` (`docs/rules/activity.md`): điểm, lần đổi Xu và lần đổi vật phẩm của từng nhân vật nằm
//! trong `Welfare` (`update_player` ghi); ở đây chỉ đếm số suất đã dùng của cả server trong một tuần.

use game_core::common::Date;

use crate::{BoxFuture, StoreError};

pub trait ActivityStore: Send + Sync {
    /// Số nhân vật đã đổi Xu trong tuần bắt đầu thứ Hai `week` (`Activity::exchanged` của tuần đó).
    fn activity_exchanged(&self, week: Date) -> BoxFuture<'_, Result<u32, StoreError>>;

    /// Tổng số lần mọi nhân vật đã đổi dòng vật phẩm món `item` trong tuần `week` (`Activity::items` của tuần đó).
    fn activity_items_used(&self, week: Date, item: u32) -> BoxFuture<'_, Result<u32, StoreError>>;
}
