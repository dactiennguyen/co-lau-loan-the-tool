//! Chợ trời trong `Store` (`docs/rules/market.md`).

use game_core::action::Translate;
use game_core::data::Catalog;
use game_core::mail::Mail;
use game_core::market::{Done, Filter, MarketRules, Page};
use game_core::wallet::Currency;

use crate::{BoxFuture, StoreError};

/// Khoá dòng nhân vật rồi khoá dòng món (thứ tự này ở mọi đường), nên một món không bán được hai lần. `text` dịch chữ
/// của thư Chợ trời gửi (`MarketMail`, người gửi), database lưu câu đã dịch.
pub trait MarketStore: Send + Sync {
    fn market_counts(&self, now: u64) -> BoxFuture<'_, Result<[u32; 9], StoreError>>;
    /// Trang `page` của mục `category` (`MINE`: món đang bán của `viewer`, kể cả món vừa hết hạn chưa trả về), sau khi
    /// lọc theo `filter.items` và xếp theo `filter.sort` (`docs/rules/market.md#tìm-và-xếp`); `Filter::default()` là
    /// không lọc, mới đăng trước.
    fn market_page<'a>(
        &'a self,
        category: u8,
        viewer: i64,
        page: u16,
        filter: &'a Filter,
        now: u64,
    ) -> BoxFuture<'a, Result<Page, StoreError>>;
    /// Đăng bán với giá `price` bằng `currency` (Xu hay Ken, `market::list_item` kiểm); phí đăng luôn là Xu.
    #[allow(clippy::too_many_arguments)]
    fn market_list<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        slot: u8,
        qty: u16,
        price: u64,
        currency: Currency,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>>;
    fn market_buy<'a>(
        &'a self,
        cat: &'a Catalog,
        buyer: i64,
        id: u64,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Done, StoreError>>;
    fn market_cancel<'a>(
        &'a self,
        cat: &'a Catalog,
        seller: i64,
        id: u64,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Done, StoreError>>;
    /// Gia hạn theo `rules` đang chạy (phí, số giờ cộng thêm).
    fn market_extend<'a>(
        &'a self,
        rules: &'a MarketRules,
        seller: i64,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Done, StoreError>>;
    /// Trả các thư đã gửi `(người nhận, thư)`.
    fn market_expire<'a>(
        &'a self,
        cat: &'a Catalog,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Vec<(i64, Mail)>, StoreError>>;
}
