//! Sứ quân trong `Store` (`docs/rules/clan.md`): mỗi sứ quân một tài liệu, thời gian chờ sau khi rời. Luật ở
//! `game_core::clan`; ở đây chỉ đọc lúc khởi động và ghi một `Plan` trong một bước.

use game_core::action::GameError;
use game_core::clan::{Charge, Clan};

use crate::{BoxFuture, StoreError};

/// Những gì một lệnh sứ quân ghi (`game_core::clan::Plan` bỏ phần gửi cho người chơi).
#[derive(Debug, Clone, Default)]
pub struct ClanWrite {
    /// `(nhân vật, tiền)`: trừ trong cùng bước; không đủ tiền thì không ghi gì.
    pub charge: Option<(i64, Charge)>,
    pub save: Vec<Clan>,
    pub delete: Vec<u32>,
    /// `(nhân vật, chờ tới lúc ms)`; 0 là bỏ.
    pub waits: Vec<(i64, u64)>,
    /// Giờ ghi (ms), cột `updated_at`.
    pub now: u64,
}

pub trait ClanStore: Send + Sync {
    /// Mọi sứ quân (bỏ thành viên mà nhân vật không còn) và thời gian chờ còn hạn lúc `now`.
    #[allow(clippy::type_complexity)]
    fn clan_load(
        &self,
        now: u64,
    ) -> BoxFuture<'_, Result<(Vec<Clan>, Vec<(i64, u64)>), StoreError>>;
    /// Một bước (PostgreSQL: một giao dịch): trừ tiền, ghi đè sứ quân, xoá sứ quân, ghi thời gian chờ. `Ok(Err(_))`
    /// khi không đủ tiền (không ghi gì).
    fn clan_commit(&self, w: ClanWrite)
        -> BoxFuture<'_, Result<Result<(), GameError>, StoreError>>;
}
