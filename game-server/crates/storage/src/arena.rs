//! Đấu Trường xếp hạng trong `Store` (`docs/rules/arena.md#đấu-trường-xếp-hạng`): điểm tuần của từng nhân vật. Luật
//! (tuần mới, lên bậc, Elo, BXH) ở `game_core::arena::ranked`; ở đây chỉ đọc, ghi dòng.

use game_core::action::{GameError, Translate};
use game_core::arena::ranked::{Bracket, Entry, Standing};
use game_core::arena::{Prize, PrizeEnd};
use game_core::mail::Mail;

use crate::{BoxFuture, StoreError};

/// Tiền góp đã giữ của một trận khiêu chiến có phần thưởng: mã dòng, số dư sau khi trừ của người mời, người đồng ý.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct PrizeHeld {
    pub id: i64,
    pub balances: [u64; 2],
}

/// Một khoản đã trả lúc khép phần thưởng.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct PrizePaid {
    pub to: i64,
    pub amount: u64,
    /// Số dư sau khi cộng vào ví; `None` khi trả bằng thư.
    pub balance: Option<u64>,
    pub mail: Option<Mail>,
}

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

    /// Số trận có phần thưởng của nhân vật mở từ `since` (không tính trận đã hoàn).
    fn duel_prizes_since(
        &self,
        character_id: i64,
        since: u64,
    ) -> BoxFuture<'_, Result<u32, StoreError>>;
    /// Giữ phần góp của người mời `a` và người đồng ý `b` trong **một** transaction (khoá hai dòng nhân vật theo mã tăng dần) và
    /// ghi một dòng đang mở. `prize::hold` từ chối thì không trừ ai.
    fn duel_prize_open(
        &self,
        a: i64,
        b: i64,
        prize: Prize,
        per_day: u16,
        day_start: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<Result<PrizeHeld, GameError>, StoreError>>;
    /// Khép dòng `id` và trả tiền trong một transaction (`prize::pay_out`); dòng đã khép rồi thì không trả gì. Khoá hai dòng
    /// nhân vật trước dòng phần thưởng.
    fn duel_prize_close<'a>(
        &'a self,
        id: i64,
        end: PrizeEnd,
        by_mail: bool,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Vec<PrizePaid>, StoreError>>;
    /// Mã các dòng còn mở từ trước `before` (server tắt giữa trận).
    fn duel_prizes_open(&self, before: u64) -> BoxFuture<'_, Result<Vec<i64>, StoreError>>;
}

/// Những người được trả khi khép phần thưởng của trận `a` – `b`.
pub(crate) fn payees(end: PrizeEnd, a: i64, b: i64) -> Vec<i64> {
    match end {
        PrizeEnd::Won(id) => vec![id],
        PrizeEnd::Refund => vec![a, b],
    }
}

/// Khoá chống gửi trùng của thư trả phần thưởng dòng `id`.
pub(crate) fn prize_key(id: i64) -> String {
    format!("duel_prize:{id}")
}
