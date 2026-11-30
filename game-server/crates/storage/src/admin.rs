//! Đọc và sửa cho API quản trị (`docs/rules/admin.md`): lịch sử thao tác, tìm người chơi, khoá tài khoản,
//! nhiệm vụ kẹt, gỡ tin Chợ trời.

use game_core::data::Catalog;
use game_core::mail::Mail;
use game_core::market::Listing;
use game_core::model::{Account, Player};

use crate::{BoxFuture, StoreError};

/// Tối đa số dòng một lần đọc khi tìm người chơi hay xem Chợ trời (`limit`).
pub const LIST_MAX: usize = 100;
/// Tối đa số dòng lịch sử một lần đọc.
pub const AUDIT_MAX: usize = 200;

/// Một dòng lịch sử thao tác. `request`, `result` là JSON dạng chữ (cột JSONB).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct AuditEntry {
    pub id: u64,
    pub at: u64,
    pub actor: String,
    pub action: String,
    pub target: Option<String>,
    pub request: String,
    pub result: Option<String>,
    pub ok: bool,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct AuditPage {
    pub rows: Vec<AuditEntry>,
    pub total: u64,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct SearchRow {
    pub character_id: i64,
    pub name: String,
    pub level: u16,
    pub map: u16,
    pub username: String,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct SearchPage {
    pub rows: Vec<SearchRow>,
    pub total: u64,
}

/// Số nhân vật đang ở `(nhiệm vụ, bước)` chưa xong.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct QuestStep {
    pub quest_id: u32,
    pub step: u8,
    pub players: u32,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ListingPage {
    pub rows: Vec<Listing>,
    pub total: u64,
}

/// Tin vừa gỡ và thư trả món (`None` khi người bán đã có thư cùng khoá).
pub type Removed = (Listing, Option<Mail>);

pub trait AdminStore: Send + Sync {
    /// Ghi một dòng (`id` bỏ qua); trả mã dòng mới.
    fn audit(&self, entry: AuditEntry) -> BoxFuture<'_, Result<u64, StoreError>>;
    /// Mới nhất trước, bỏ `offset` dòng đầu, tối đa `limit` (≤ `AUDIT_MAX`).
    fn audit_list(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<AuditPage, StoreError>>;
    /// Tiền tố tên đăng nhập hay tên nhân vật, không phân biệt hoa thường, theo mã nhân vật; bỏ `offset` dòng đầu,
    /// tối đa `limit` (≤ `LIST_MAX`). Chuỗi rỗng là mọi nhân vật.
    fn search<'a>(
        &'a self,
        query: &'a str,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<SearchPage, StoreError>>;
    /// Đọc đủ nhân vật (không khoá dòng, không ghi gì).
    fn player(
        &self,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Option<(Account, Player)>, StoreError>>;
    /// `false` khi không có tài khoản.
    fn lock<'a>(
        &'a self,
        username: &'a str,
        until: u64,
        reason: &'a str,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    fn unlock<'a>(&'a self, username: &'a str) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Nhiều người trước.
    fn quest_steps(&self) -> BoxFuture<'_, Result<Vec<QuestStep>, StoreError>>;
    /// Mọi tin đang bán (cả tin đã hết hạn mà chưa trả về), mới nhất trước; bỏ `offset`, tối đa `limit` (≤ `LIST_MAX`).
    fn market_all(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<ListingPage, StoreError>>;
    /// Gỡ một tin đang bán, trả món về hòm thư người bán. `None` khi tin không còn bán.
    fn market_remove<'a>(
        &'a self,
        cat: &'a Catalog,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Option<Removed>, StoreError>>;
}

/// Thư trả món khi quản trị viên gỡ tin.
pub fn removed_mail(cat: &Catalog, l: &Listing) -> game_core::mail::NewMail {
    let mut m = game_core::mail::NewMail::system(
        "Chợ trời: vật phẩm bị gỡ",
        format!(
            "{} x{} đã bị quản trị viên gỡ khỏi Chợ trời, vật phẩm được gửi trả về hộp thư.",
            cat.item_name(l.item.item_id),
            l.item.qty
        ),
    );
    m.items = vec![l.item];
    m.key = Some(format!("market-remove:{}", l.id));
    m
}

/// `%`, `_`, `\` thành chữ thường trong LIKE.
pub fn like_prefix(q: &str) -> String {
    let mut s = String::with_capacity(q.len() + 1);
    for ch in q.to_lowercase().chars() {
        if matches!(ch, '%' | '_' | '\\') {
            s.push('\\');
        }
        s.push(ch);
    }
    s.push('%');
    s
}
