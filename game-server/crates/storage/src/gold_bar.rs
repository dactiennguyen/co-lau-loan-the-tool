//! Thanh vàng (migration 0058, docs/rules/gold-bar.md): đổi thưởng khi thanh đầy trong một transaction, và lịch sử đổi
//! thưởng của trang quản trị. Luật đổi ở `core::gold_bar::settle`.

use game_core::common::Date;
use game_core::gold_bar::Exchange;
use game_core::model::Player;

use crate::{BoxFuture, HistoryPage, StoreError};

/// Việc chạy trong `gold_bar_exchange`: sửa người chơi, sửa ngày nhận thưởng lần đầu của tài khoản, trả các lần đã đổi.
pub type GoldBarUpdate<'a> =
    Box<dyn FnOnce(&mut Player, &mut Option<Date>) -> Vec<Exchange> + Send + 'a>;

/// Một dòng lịch sử đổi thưởng.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct GoldBarRow {
    pub id: u64,
    /// ms Unix.
    pub at: u64,
    pub username: String,
    pub character_id: i64,
    /// Tên nhân vật lúc đọc; rỗng nếu nhân vật không còn.
    pub name: String,
    pub exchange: Exchange,
}

/// Lọc lịch sử đổi thưởng; `None` là không lọc. `from ≤ at < to`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct GoldBarFilter {
    pub character_id: Option<i64>,
    /// Tiền tố tên nhân vật, không phân biệt hoa thường.
    pub name: Option<String>,
    /// Tiền tố tên tài khoản, không phân biệt hoa thường.
    pub username: Option<String>,
    pub from: Option<u64>,
    pub to: Option<u64>,
}

impl GoldBarFilter {
    /// Lọc mọi thứ trừ tên (bản bộ nhớ lọc tên riêng).
    pub fn matches(&self, r: &GoldBarRow) -> bool {
        self.character_id.is_none_or(|c| r.character_id == c)
            && self.from.is_none_or(|f| r.at >= f)
            && self.to.is_none_or(|t| r.at < t)
    }
}

pub trait GoldBarStore: Send + Sync {
    /// Một transaction: khoá dòng nhân vật, rồi khoá trạng thái thanh vàng của tài khoản, chạy `f`, ghi người chơi, ngày
    /// nhận thưởng lần đầu và một dòng lịch sử (lúc `at`) cho mỗi lần đổi `f` trả. Hai nhân vật của một tài khoản đổi
    /// cùng lúc chạy lần lượt nên chỉ một lần nhận thưởng lần đầu.
    fn gold_bar_exchange<'a>(
        &'a self,
        character_id: i64,
        at: u64,
        f: GoldBarUpdate<'a>,
    ) -> BoxFuture<'a, Result<(), StoreError>>;
    /// Ngày (giờ Việt Nam) tài khoản nhận thưởng lần đầu gần nhất.
    fn gold_bar_first_day<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Date>, StoreError>>;
    /// Lịch sử đổi thưởng, mới trước; `limit` tối đa `HISTORY_PAGE_MAX`.
    fn gold_bar_log<'a>(
        &'a self,
        f: &'a GoldBarFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<GoldBarRow>, StoreError>>;
}
