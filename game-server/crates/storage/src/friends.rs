//! Bạn bè trong `Store` (`docs/rules/friends.md`): danh sách một chiều của từng nhân vật.

use game_core::friends::{Added, Friend};

use crate::{BoxFuture, StoreError};

pub trait FriendStore: Send + Sync {
    /// Bạn của `owner` (mã, tên, cấp hiện tại), chưa xếp thứ tự.
    fn friends(&self, owner: i64) -> BoxFuture<'_, Result<Vec<Friend>, StoreError>>;
    /// Một bước: kiểm nhân vật có thật, chưa là bạn, chưa đủ `max` người, rồi thêm.
    fn add_friend(
        &self,
        owner: i64,
        friend: i64,
        max: usize,
    ) -> BoxFuture<'_, Result<Added, StoreError>>;
    /// Tên người vừa xoá; `None` khi người đó không có trong danh sách.
    fn remove_friend(
        &self,
        owner: i64,
        friend: i64,
    ) -> BoxFuture<'_, Result<Option<String>, StoreError>>;
    /// Tên của một nhân vật theo mã.
    fn character_name(&self, id: i64) -> BoxFuture<'_, Result<Option<String>, StoreError>>;
}
