//! Thông báo hẹn giờ (migration 0045, docs/rules/admin.md#thông-báo-hẹn-giờ). Lịch và kiểm dữ liệu: `core::announce`.

use game_core::announce::Announcement;

use crate::{BoxFuture, StoreError};

pub trait AnnounceStore: Send + Sync {
    /// Mọi thông báo, theo mã.
    fn announcements(&self) -> BoxFuture<'_, Result<Vec<Announcement>, StoreError>>;
    fn announcement(&self, id: u64) -> BoxFuture<'_, Result<Option<Announcement>, StoreError>>;
    /// Thêm (`id` bỏ qua); trả bản đã có mã.
    fn announcement_insert(
        &self,
        a: Announcement,
    ) -> BoxFuture<'_, Result<Announcement, StoreError>>;
    /// Ghi phần sửa được (`text`, giờ, lặp, thư, bật, `last_slot`, người sửa); `false` khi không có.
    fn announcement_update<'a>(
        &'a self,
        a: &'a Announcement,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    fn announcement_delete(&self, id: u64) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Giữ mốc `slot` để gửi: chỉ được khi thông báo còn bật và chưa gửi mốc này hay mốc sau (một bước, nên khởi động
    /// lại hay hai server cùng lúc không gửi hai lần). Được thì `last_slot = slot`, `sent_at = now`, `sent_count + 1`.
    fn announcement_claim(
        &self,
        id: u64,
        slot: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Gửi tay (không theo lịch): `sent_at = now`, `sent_count + 1`. `false` khi không có.
    fn announcement_sent(&self, id: u64, now: u64) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Giữ việc gửi thư: chỉ lần đầu được (`mailed_at` còn trống thì đặt `now`).
    fn announcement_mail_claim(&self, id: u64, now: u64)
        -> BoxFuture<'_, Result<bool, StoreError>>;
}
