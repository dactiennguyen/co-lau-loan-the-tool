//! Bảng xếp hạng trong `Store` (`docs/rules/ranking.md`). Chỉ đọc; mốc "đạt lúc" do `update_player` ghi
//! (cấp đổi, tổng cấp cường hoá đồ đang mặc đổi, danh vọng đổi), nên mọi đường lên cấp, đổi đồ hay cộng danh vọng đều có
//! mốc đúng.

use game_core::ranking::{Mine, Row, Source};

use crate::{BoxFuture, StoreError};

pub trait RankingStore: Send + Sync {
    /// `limit` dòng đầu của tab có nguồn `src`, theo `game_core::ranking::order`.
    fn ranking_top(&self, src: Source, limit: usize)
        -> BoxFuture<'_, Result<Vec<Row>, StoreError>>;
    /// Hạng của một nhân vật trên cả server (0 khi không có tên trong tab).
    fn ranking_mine(
        &self,
        src: Source,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Mine, StoreError>>;
}
