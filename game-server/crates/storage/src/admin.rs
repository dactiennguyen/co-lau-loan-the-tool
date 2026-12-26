//! Đọc và sửa cho API quản trị (`docs/rules/admin.md`): lịch sử thao tác, tìm người chơi, khoá tài khoản,
//! nhiệm vụ kẹt, gỡ tin Chợ trời.

use game_core::action::Translate;
use game_core::admin::perms::{Perm, Role};
use game_core::data::Catalog;
use game_core::friends::Friend;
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
    /// `None`: tài khoản chưa tạo nhân vật (chỉ có khi `PlayerFilter::characters` không phải `With`); lúc đó tên,
    /// cấp, bản đồ, hệ, tiền đều là 0 hay trống.
    pub character_id: Option<i64>,
    pub name: String,
    pub level: u16,
    pub map: u16,
    pub username: String,
    pub element: u8,
    pub xu: u64,
    pub kim: u64,
    pub gold_bar: u64,
    /// Khoá tài khoản tới lúc nào (ms Unix, `Account::locked_until`).
    pub locked_until: Option<u64>,
    /// Tài khoản được đánh dấu clone (`Account::clone`).
    pub clone: bool,
    /// Nền tảng trong báo cáo thiết bị mới nhất (`device::Platform::id`, 0 khi chưa có).
    pub platform: u8,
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

/// Một tài khoản quản trị (migration 0027). `password_hash` chỉ để kiểm mật khẩu, không bao giờ trả ra API.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct AdminAccount {
    pub id: u64,
    /// Chữ thường.
    pub username: String,
    pub password_hash: String,
    pub locked: bool,
    pub created_at: u64,
    pub last_login_at: Option<u64>,
    pub password_changed_at: u64,
    /// Tăng mỗi lần khoá (migration 0040): access token mang số này lúc cấp, khác thì hết dùng (mở khoá lại cũng vậy).
    pub token_epoch: u64,
    /// Loại tài khoản và quyền đã tích (migration 0049; `game_core::admin::perms::effective`). Super admin bỏ qua
    /// `perms`. Mã lạ trong database (quyền đã bỏ) bị bỏ qua lúc đọc; loại lạ đọc là Admin thường.
    pub role: Role,
    pub perms: Vec<Perm>,
}

/// Một refresh token của trang quản trị (migration 0036). Chỉ giữ băm của token.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct AdminRefresh {
    pub id: u64,
    pub account_id: u64,
    /// Một lần đăng nhập: các token đổi nối tiếp nhau giữ cùng `family`.
    pub family: String,
    /// sha256 hex của token.
    pub token_hash: String,
    pub created_at: u64,
    pub expires_at: u64,
    /// Đã đổi lấy token mới lúc nào.
    pub used_at: Option<u64>,
}

/// Tin vừa gỡ và thư trả món (`None` khi người bán đã có thư cùng khoá).
pub type Removed = (Listing, Option<Mail>);

/// Tài khoản nào vào danh sách người chơi.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub enum CharacterScope {
    /// Chỉ tài khoản đã tạo nhân vật (mặc định; thư gửi mọi người và ô chọn người chơi dùng cách này).
    #[default]
    With,
    /// Chỉ tài khoản chưa tạo nhân vật.
    Without,
    /// Cả hai. Lọc theo cấp, bản đồ, hệ, tiền, online, sứ quân thì tài khoản chưa có nhân vật không khớp.
    Any,
}

/// Bộ lọc danh sách người chơi (`search`). Mặc định là mọi nhân vật, theo mã.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct PlayerFilter {
    /// Có nhân vật, chưa tạo nhân vật hay cả hai.
    pub characters: CharacterScope,
    /// Tiền tố tên đăng nhập hay tên nhân vật, không phân biệt hoa thường; rỗng là bỏ qua.
    pub query: String,
    pub min_level: Option<u16>,
    pub max_level: Option<u16>,
    pub map: Option<u16>,
    /// Hệ (1 Hỏa, 2 Lôi, 4 Thủy).
    pub element: Option<u8>,
    /// Khoảng Xu (không khoá), Kim (`kim`), Thanh vàng; hai đầu đều tính.
    pub xu: AmountRange,
    pub kim: AmountRange,
    pub gold_bar: AmountRange,
    /// Nền tảng trong báo cáo thiết bị mới nhất (`device::Platform::id`).
    pub platform: Option<u8>,
    /// Tài khoản từng đăng nhập thành công từ IP này (`login_log`, kết quả `ok`), đúng cả chuỗi.
    pub ip: Option<String>,
    /// `Some(true)`: tài khoản còn khoá lúc `now`; `Some(false)`: không khoá.
    pub locked: Option<bool>,
    /// `Some(true)`: chỉ tài khoản đánh dấu clone; `Some(false)`: chỉ tài khoản không clone.
    pub clone: Option<bool>,
    /// ms Unix, mốc để xét `locked`.
    pub now: u64,
    /// Chỉ các nhân vật này (`exclude` false) hay trừ các nhân vật này (`exclude` true); dùng cho lọc online, sứ quân.
    pub ids: Option<Vec<i64>>,
    pub exclude: bool,
    pub sort: PlayerSort,
}

/// Khoảng số `min..=max`; `None` là không chặn đầu đó.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct AmountRange {
    pub min: Option<u64>,
    pub max: Option<u64>,
}

impl AmountRange {
    pub fn has(&self, v: u64) -> bool {
        self.min.is_none_or(|m| v >= m) && self.max.is_none_or(|m| v <= m)
    }

    /// Không chặn đầu nào.
    pub fn is_open(&self) -> bool {
        self.min.is_none() && self.max.is_none()
    }
}

#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub enum PlayerSort {
    #[default]
    Id,
    LevelDesc,
    LevelAsc,
    XuDesc,
    XuAsc,
    KimDesc,
    KimAsc,
    GoldBarDesc,
    GoldBarAsc,
}

/// Bộ lọc tin Chợ trời đang bán (`market_all`). Mặc định là mọi tin, mới nhất trước.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct ListingFilter {
    pub item: Option<u32>,
    /// Tiền tố tên người bán, không phân biệt hoa thường; rỗng là bỏ qua.
    pub seller: String,
    pub min_price: Option<u64>,
    pub max_price: Option<u64>,
    /// `Some(true)`: chỉ tin đã hết hạn lúc `now` (chưa trả về); `Some(false)`: chỉ tin còn hạn.
    pub expired: Option<bool>,
    /// Chỉ tin bán bằng tiền này (Xu, Kim); `None` là mọi tin.
    pub currency: Option<game_core::wallet::Currency>,
    pub now: u64,
    /// Xếp theo giá: tin Xu trước rồi tin Kim (hai loại giá không so với nhau), như Chợ trời trong game.
    pub sort: ListingSort,
}

#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub enum ListingSort {
    #[default]
    Newest,
    PriceAsc,
    PriceDesc,
}

/// Bộ lọc lịch sử thao tác (`audit_list`). Mặc định là mọi dòng, mới nhất trước.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct AuditFilter {
    /// Tiền tố tên lệnh (`player.`, `config.shops.set`…); rỗng là bỏ qua.
    pub action: String,
    /// Tiền tố người làm (`token`, `session:…`).
    pub actor: String,
    /// Đúng đối tượng (`character:12`, `account:abc`).
    pub target: String,
    pub ok: Option<bool>,
    /// ms Unix, `from ≤ at < to`.
    pub from: Option<u64>,
    pub to: Option<u64>,
}

pub trait AdminStore: Send + Sync {
    /// Ghi một dòng (`id` bỏ qua); trả mã dòng mới.
    fn audit(&self, entry: AuditEntry) -> BoxFuture<'_, Result<u64, StoreError>>;
    /// Theo `filter`, mới nhất trước, bỏ `offset` dòng đầu, tối đa `limit` (≤ `AUDIT_MAX`).
    fn audit_list<'a>(
        &'a self,
        filter: &'a AuditFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<AuditPage, StoreError>>;
    /// Theo `filter` (`PlayerFilter`); bỏ `offset` dòng đầu, tối đa `limit` (≤ `LIST_MAX`).
    fn search<'a>(
        &'a self,
        filter: &'a PlayerFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<SearchPage, StoreError>>;
    /// Đọc đủ nhân vật (không khoá dòng, không ghi gì).
    fn player(
        &self,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Option<(Account, Player)>, StoreError>>;
    /// `false` khi không có tài khoản. Xoá luôn mọi mã ghi nhớ máy của tài khoản (`LoginTokenStore`): hết khoá thì máy nào
    /// cũng phải gõ lại mật khẩu.
    fn lock<'a>(
        &'a self,
        username: &'a str,
        until: u64,
        reason: &'a str,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    fn unlock<'a>(&'a self, username: &'a str) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Đánh dấu (hay bỏ đánh dấu) tài khoản clone. `false` khi không có tài khoản.
    fn set_clone<'a>(
        &'a self,
        username: &'a str,
        clone: bool,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Đặt mật khẩu mới (muối, băm, số vòng PBKDF2 đã tính). `false` khi không có tài khoản. Xoá luôn mọi mã ghi nhớ máy
    /// của tài khoản (`LoginTokenStore`) trong cùng transaction: mọi đường đổi mật khẩu (game, web, quên mật khẩu, quản
    /// trị viên) đều đi qua đây.
    fn set_password<'a>(
        &'a self,
        username: &'a str,
        salt: [u8; 16],
        hash: [u8; 32],
        iterations: u32,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Nhiều người trước.
    fn quest_steps(&self) -> BoxFuture<'_, Result<Vec<QuestStep>, StoreError>>;
    /// Tin đang bán (cả tin đã hết hạn mà chưa trả về) theo `filter`; bỏ `offset`, tối đa `limit` (≤ `LIST_MAX`).
    fn market_all<'a>(
        &'a self,
        filter: &'a ListingFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<ListingPage, StoreError>>;
    /// Gỡ một tin đang bán, trả món về hòm thư người bán. `None` khi tin không còn bán.
    fn market_remove<'a>(
        &'a self,
        cat: &'a Catalog,
        id: u64,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Option<Removed>, StoreError>>;

    /// Mọi tài khoản quản trị, theo mã.
    fn admin_accounts(&self) -> BoxFuture<'_, Result<Vec<AdminAccount>, StoreError>>;
    /// Theo tên (đã chữ thường).
    fn admin_account<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<AdminAccount>, StoreError>>;
    /// Thêm (`id` bỏ qua); `None` khi tên đã có.
    fn admin_account_create(
        &self,
        account: AdminAccount,
    ) -> BoxFuture<'_, Result<Option<u64>, StoreError>>;
    /// Đổi mật khẩu; `false` khi không có tài khoản.
    fn admin_account_password<'a>(
        &'a self,
        id: u64,
        hash: &'a str,
        at: u64,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Khoá hay mở; `false` khi không có tài khoản. Khoá thì tăng `token_epoch` (access token đã cấp hết dùng hẳn).
    fn admin_account_lock(&self, id: u64, locked: bool) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Đổi loại tài khoản và quyền đã tích; `false` khi không có tài khoản.
    fn admin_account_access<'a>(
        &'a self,
        id: u64,
        role: Role,
        perms: &'a [Perm],
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Ghi lần đăng nhập thành công.
    fn admin_account_login(&self, id: u64, at: u64) -> BoxFuture<'_, Result<(), StoreError>>;
    /// Xoá hẳn: chỉ để test dọn database dùng chung (API không có lệnh xoá, tài khoản thôi dùng thì khoá).
    fn admin_account_delete(&self, id: u64) -> BoxFuture<'_, Result<bool, StoreError>>;

    /// Thêm refresh token (`id` bỏ qua). Trước đó xoá mọi token đã hết hạn (tính tới `created_at`) và bỏ các lần đăng
    /// nhập cũ nhất của tài khoản để còn tối đa `keep` lần (kể cả lần của token này).
    fn admin_refresh_create(
        &self,
        token: AdminRefresh,
        keep: usize,
    ) -> BoxFuture<'_, Result<u64, StoreError>>;
    /// Theo băm (sha256 hex) của token.
    fn admin_refresh_get<'a>(
        &'a self,
        hash: &'a str,
    ) -> BoxFuture<'a, Result<Option<AdminRefresh>, StoreError>>;
    /// Đánh dấu đã dùng; `false` khi token đã dùng rồi hay không còn (hai request làm mới cùng lúc: chỉ một cái được).
    fn admin_refresh_use(&self, id: u64, at: u64) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Xoá cả một lần đăng nhập (mọi token cùng `family`); trả số token đã xoá.
    fn admin_refresh_revoke<'a>(
        &'a self,
        family: &'a str,
    ) -> BoxFuture<'a, Result<u64, StoreError>>;
    /// Xoá mọi lần đăng nhập của tài khoản, trừ `keep`; trả số lần đăng nhập đã xoá.
    fn admin_refresh_revoke_account<'a>(
        &'a self,
        account: u64,
        keep: Option<&'a str>,
    ) -> BoxFuture<'a, Result<u64, StoreError>>;
    /// Số lần đăng nhập còn sống (có token chưa dùng, chưa hết hạn) của từng tài khoản: `(mã tài khoản, số)`.
    fn admin_refresh_sessions(
        &self,
        now: u64,
    ) -> BoxFuture<'_, Result<Vec<(u64, u64)>, StoreError>>;

    /// Số nhân vật đã có mỗi khoá chống trùng của thư bắt đầu bằng `prefix` (như `gift:` cho mã quà tặng), kể cả thư đã
    /// xoá (`mail_keys`).
    fn mail_key_counts<'a>(
        &'a self,
        prefix: &'a str,
    ) -> BoxFuture<'a, Result<Vec<(String, u64)>, StoreError>>;
    /// Các nhân vật đã có khoá `key` (mã, tên, cấp hiện tại), theo mã nhân vật; bỏ `offset`, tối đa `limit`. Trả cả tổng.
    fn mail_key_holders<'a>(
        &'a self,
        key: &'a str,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<(Vec<Friend>, u64), StoreError>>;
}

/// Mẫu `LIKE` tiền tố cho cột so qua `admin_fold(…)` (migration 0050): chữ thường, không dấu, đã thoát `%`, `_`.
pub fn like_folded(q: &str) -> String {
    like_prefix(&game_core::common::text::fold(q))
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
