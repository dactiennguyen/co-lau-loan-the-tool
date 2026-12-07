//! Đấu Trường xếp hạng trong `Store` (`docs/rules/arena.md#đấu-trường-xếp-hạng`): điểm tuần của từng nhân vật. Luật
//! (tuần mới, lên bậc, Elo, BXH) ở `game_core::arena::ranked`; ở đây chỉ đọc, ghi dòng.

use game_core::arena::ranked::{Bracket, Entry, Standing};

use crate::{BoxFuture, StoreError};

pub trait ArenaStore: Send + Sync {
    /// Dòng đã lưu của nhân vật (có thể của tuần cũ, bậc cũ: `Standing::current` tính lại).
    fn arena_standing(
        &self,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Option<Standing>, StoreError>>;
    /// Ghi đè dòng của nhân vật (nhân vật không còn thì bỏ qua).
    fn arena_save(
        &self,
        character_id: i64,
        standing: Standing,
    ) -> BoxFuture<'_, Result<(), StoreError>>;
    /// Ghi đè dòng của hai nhân vật một trận trong **một** bước (PostgreSQL: một giao dịch; bộ nhớ: một lần khoá): hoặc cả hai,
    /// hoặc không dòng nào. Nhân vật không còn thì bỏ qua dòng đó.
    fn arena_save_pair(
        &self,
        a: (i64, Standing),
        b: (i64, Standing),
    ) -> BoxFuture<'_, Result<(), StoreError>>;
    /// Hạng của `character_id` trên BXH tuần `week`, bậc `bracket` (`rk::rank_of`: điểm cao nhất lớn trước, đạt trước, mã nhỏ
    /// trước; chỉ dòng có trận tính tuần đó), đếm số dòng đứng trên thay vì đọc cả bậc; 0 khi chưa có tên.
    fn arena_rank(
        &self,
        week: i64,
        bracket: Bracket,
        character_id: i64,
    ) -> BoxFuture<'_, Result<u32, StoreError>>;
    /// Mọi dòng của tuần `week` ở bậc `bracket`, kèm tên nhân vật (BXH, thưởng ngày lúc đóng phiên).
    fn arena_entries(
        &self,
        week: i64,
        bracket: Bracket,
    ) -> BoxFuture<'_, Result<Vec<Entry>, StoreError>>;
    /// Thư thưởng tuần của tuần `week` đã trả xong (migration 0054).
    fn arena_week_paid(&self, week: i64) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Ghi tuần `week` đã trả xong thư thưởng tuần (ghi lại thì bỏ qua).
    fn arena_set_week_paid(&self, week: i64, at: u64) -> BoxFuture<'_, Result<(), StoreError>>;
}
