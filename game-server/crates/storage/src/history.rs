//! Lịch sử trận và nhận, mất đồ (migration 0026, docs/rules/admin.md#lịch-sử-trận-và-đồ); Lịch sử đập, mở, đăng nhập,
//! Nhật ký nhân vật (migration 0044). Server ghi theo lô (`history_write`), trang quản trị đọc theo người chơi, cả
//! server, và gom thống kê.

use game_core::history::{
    Action, ActionKind, ActionResult, JournalKind, LoginChannel, LoginResult, SessionEnd,
};
use game_core::model::Term;

use crate::{BoxFuture, StoreError};

/// Một món thả ra đất sau trận.
#[derive(Debug, Clone, PartialEq, Eq, serde::Serialize, serde::Deserialize)]
pub struct DropRow {
    pub item: u32,
    pub qty: u32,
    #[serde(default)]
    pub quality: u8,
    /// Nhặt lên là món không khóa giao dịch (`ground::Drop::unlocked`). Dòng ghi trước khi có trường: `false`.
    #[serde(default, skip_serializing_if = "std::ops::Not::not")]
    pub unlocked: bool,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct BattleRow {
    pub id: u64,
    pub at: u64,
    pub character_id: i64,
    pub mob_id: u32,
    pub spawn: u32,
    pub map: u16,
    pub level: u16,
    pub mob_level: u16,
    /// `RESULT_*`.
    pub result: u8,
    pub turns: u32,
    pub ms: u64,
    /// Thua: số âm là EXP mất.
    pub exp: i64,
    pub xu: u64,
    pub drops: Vec<DropRow>,
    /// Có bốc đồ rơi (không: boss, chênh cấp quá xa); thống kê rơi chỉ tính các trận này.
    pub rolled: bool,
    pub drop_percent: u32,
    pub xu_percent: u32,
    /// Đang bật Tự động của game lúc trận kết thúc (migration 0047); `None` ở dòng ghi trước đó.
    pub auto: Option<bool>,
    /// Nhịp tay đo ở server (`core::alerts::Pace`); `None` khi không đo được lần nào, hay dòng cũ.
    pub pace: Option<game_core::alerts::Pace>,
}

pub const RESULT_WON: u8 = 1;
pub const RESULT_LOST: u8 = 2;
pub const RESULT_FLED: u8 = 3;

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ItemRow {
    pub id: u64,
    pub at: u64,
    pub character_id: i64,
    pub item_id: u32,
    pub qty: i64,
    pub source: String,
    pub roll: u64,
    pub quality: u8,
    pub plus: u8,
    /// Hệ, cờ khoá của món (migration 0046); `None` ở dòng ghi trước đó.
    pub element: Option<u8>,
    pub locked: Option<bool>,
    /// Hạn dùng của món (migration 0073).
    pub term: Term,
    /// Lỗ, bảo thạch, sao của món (migration 0004_gems, cột `item_gems`).
    pub gems: game_core::model::Gems,
    pub balance_after: i64,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct HistoryPage<T> {
    pub rows: Vec<T>,
    pub total: u64,
}

/// Tổng của một món qua các trận thắng của một nhóm (quái, % sự kiện).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ItemStat {
    pub item_id: u32,
    /// Tổng số lượng.
    pub sum: u64,
    /// Tổng bình phương số lượng mỗi trận (tính phương sai).
    pub sum_sq: u64,
    /// Số trận có món này.
    pub hits: u64,
}

/// Các trận thắng có bốc đồ rơi của một quái dưới cùng % sự kiện.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct DropStat {
    pub mob_id: u32,
    pub drop_percent: u32,
    pub xu_percent: u32,
    pub battles: u64,
    pub items: Vec<ItemStat>,
}

/// Tối đa số dòng một lần đọc.
pub const HISTORY_PAGE_MAX: usize = 200;

/// Một dòng Lịch sử đập, mở. `name`: tên nhân vật lúc đọc (rỗng khi ghi, hay nhân vật đã xoá).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ActionRow {
    pub id: u64,
    pub at: u64,
    pub character_id: i64,
    pub name: String,
    pub action: Action,
}

/// Lọc Lịch sử đập, mở; `None` là không lọc. `from ≤ at < to`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct ActionFilter {
    pub character_id: Option<i64>,
    /// Tiền tố tên nhân vật, không phân biệt hoa thường.
    pub name: Option<String>,
    pub kind: Option<ActionKind>,
    pub result: Option<ActionResult>,
    /// Mã món làm.
    pub item: Option<u32>,
    /// Cấp + sau ≥ số này.
    pub min_plus: Option<u8>,
    pub from: Option<u64>,
    pub to: Option<u64>,
}

impl ActionFilter {
    /// Lọc mọi thứ trừ tên (bản bộ nhớ lọc tên riêng).
    pub fn matches(&self, r: &ActionRow) -> bool {
        let a = &r.action;
        self.character_id.is_none_or(|c| r.character_id == c)
            && self.kind.is_none_or(|k| a.kind == k)
            && self.result.is_none_or(|k| a.result == k)
            && self.item.is_none_or(|i| a.item == i)
            && self.min_plus.is_none_or(|p| a.plus_after >= p)
            && self.from.is_none_or(|f| r.at >= f)
            && self.to.is_none_or(|t| r.at < t)
    }
}

/// Các dòng của một nhóm (loại việc; Nâng cấp thì thêm cấp + đích) từ một lúc.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ActionStat {
    pub kind: ActionKind,
    /// Cấp + đích (cấp trước + 1) với Nâng cấp; 0 với việc khác.
    pub plus: u8,
    pub count: u64,
    pub success: u64,
    pub downgraded: u64,
    /// Số dòng có tỉ lệ; tổng tỉ lệ (% chặn ở 100) và tổng bình phương của chúng.
    pub rated: u64,
    pub rate_sum: u64,
    pub rate_sq_sum: u64,
    /// Thành công trong các dòng có tỉ lệ.
    pub rated_success: u64,
    pub xu: u64,
    pub kim: u64,
}

/// Một lần đăng nhập. `session`: mã của lần đăng nhập thành công trên cổng game, để ghi thêm lúc vào game và lúc ra.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct LoginRow {
    pub id: u64,
    pub at: u64,
    /// Tên tài khoản đã chuẩn hoá (rỗng: Hello bị từ chối, chưa có tài khoản).
    pub username: String,
    pub channel: LoginChannel,
    pub result: LoginResult,
    pub ip: String,
    /// Giao thức client gửi trong Hello (chỉ cổng game).
    pub protocol: Option<u16>,
    pub session: Option<i64>,
    pub character_id: Option<i64>,
    pub character_name: Option<String>,
    pub entered_at: Option<u64>,
    pub ended_at: Option<u64>,
    pub end_reason: Option<SessionEnd>,
    /// Câu đã gửi client khi bị từ chối hay đẩy ra (cho người vận hành).
    pub end_note: Option<String>,
    /// Máy đã vào game (DeviceReport đầu tiên của phiên, migration 0063); `None`: client cũ, chưa vào nhân vật, dòng cũ.
    pub device: Option<LoginDevice>,
}

/// Máy của một lần vào game.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct LoginDevice {
    pub platform: game_core::device::Platform,
    pub model: String,
    pub os: String,
    /// Mã máy đã băm (`core::device::device_id`); rỗng: client không đọc được.
    pub id: String,
}

/// Ghi thêm vào dòng đăng nhập có `session`.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum LoginUpdate {
    Enter {
        session: i64,
        at: u64,
        character_id: i64,
        character_name: String,
    },
    End {
        session: i64,
        at: u64,
        reason: SessionEnd,
        note: Option<String>,
    },
    /// Máy client báo trong DeviceReport đầu tiên của phiên.
    Device { session: i64, device: LoginDevice },
}

impl LoginUpdate {
    pub fn session(&self) -> i64 {
        match self {
            Self::Enter { session, .. }
            | Self::End { session, .. }
            | Self::Device { session, .. } => *session,
        }
    }
}

/// Lọc lịch sử đăng nhập; `from ≤ at < to`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct LoginFilter {
    /// Đúng tên tài khoản (đã chuẩn hoá).
    pub username: Option<String>,
    /// Tiền tố tên tài khoản hay tên nhân vật đã vào, không phân biệt hoa thường.
    pub query: Option<String>,
    /// Đúng IP.
    pub ip: Option<String>,
    /// Đúng mã máy đã băm.
    pub device_id: Option<String>,
    pub result: Option<LoginResult>,
    pub channel: Option<LoginChannel>,
    pub from: Option<u64>,
    pub to: Option<u64>,
}

/// Một tài khoản đã đăng nhập từ một IP: số lần, lần cuối.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct IpAccount {
    pub ip: String,
    pub username: String,
    pub count: u64,
    pub last_at: u64,
}

/// Một tài khoản đã đăng nhập từ một máy (mã máy đã băm): số lần vào được (mật khẩu, mã ghi nhớ, đăng ký), số lần không vào
/// được (sai mật khẩu, mã xác nhận, khoá…), lần đầu, lần cuối, nền tảng, tên máy và hệ điều hành của lần cuối có tên máy.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct DeviceAccount {
    pub device_id: String,
    pub username: String,
    pub count: u64,
    pub fails: u64,
    pub first_at: u64,
    pub last_at: u64,
    pub platform: game_core::device::Platform,
    pub model: String,
    pub os: String,
}

/// Tài khoản khác đã **vào được** từ một máy mà `user` cũng đã vào được (kết quả `login_devices` của `user`). Lần không vào được
/// (sai mật khẩu, mã xác nhận…) không làm hai tài khoản thành cùng máy: gõ thử tên người khác không nối được hai người.
pub fn device_mates(rows: &[DeviceAccount], user: &str) -> std::collections::HashSet<String> {
    let mine: std::collections::HashSet<&str> = rows
        .iter()
        .filter(|d| d.username == user && d.count > 0)
        .map(|d| d.device_id.as_str())
        .collect();
    rows.iter()
        .filter(|d| d.username != user && d.count > 0 && mine.contains(d.device_id.as_str()))
        .map(|d| d.username.clone())
        .collect()
}

/// Một dòng Nhật ký nhân vật; `detail` JSON theo `kind` (`core::history::JournalKind`).
#[derive(Debug, Clone, PartialEq)]
pub struct JournalRow {
    pub id: u64,
    pub at: u64,
    pub character_id: i64,
    pub kind: JournalKind,
    pub source: String,
    pub detail: serde_json::Value,
}

/// Một lô server ghi một lần (một transaction): dòng mới trước, rồi ghi thêm vào dòng đăng nhập.
#[derive(Debug, Clone, Default, PartialEq)]
pub struct HistoryBatch {
    pub battles: Vec<BattleRow>,
    pub items: Vec<ItemRow>,
    pub actions: Vec<ActionRow>,
    pub logins: Vec<LoginRow>,
    pub login_updates: Vec<LoginUpdate>,
    pub journal: Vec<JournalRow>,
}

impl HistoryBatch {
    pub fn rows(&self) -> usize {
        self.battles.len()
            + self.items.len()
            + self.actions.len()
            + self.logins.len()
            + self.login_updates.len()
            + self.journal.len()
    }
}

/// Số dòng đã xoá của từng bảng.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Pruned {
    pub battles: u64,
    pub items: u64,
    pub actions: u64,
    pub logins: u64,
    pub journal: u64,
}

impl Pruned {
    pub fn total(&self) -> u64 {
        self.battles + self.items + self.actions + self.logins + self.journal
    }
}

/// Các lượt leo cùng cấp, cùng số ải đã qua, cùng lý do hết lượt.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct TrialGroup {
    pub level: u16,
    pub cleared: u32,
    /// `game_core::trials::End::code`.
    pub end: String,
    pub runs: u64,
    /// Tổng số lần chiêu được Đỡ đủ, Đỡ một phần, Phản, trúng trọn; tổng Kim đã trả để đánh tiếp.
    pub counts: [u64; 5],
}

/// Tên trong JSON của `TrialGroup::counts`.
pub(crate) const TRIAL_COUNTS: [&str; 5] = ["guarded", "partial", "countered", "hit", "kim"];

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct TrialStats {
    /// Số nhân vật khác nhau.
    pub players: u64,
    /// Theo cấp, số ải, lý do.
    pub groups: Vec<TrialGroup>,
    /// `(thẻ, số lượt còn mang thẻ đó lúc hết)`, theo mã thẻ.
    pub cards: Vec<(u8, u64)>,
}

pub trait HistoryStore: Send + Sync {
    /// Ghi một lô (`id`, `ActionRow::name` bỏ qua).
    fn history_write(&self, batch: HistoryBatch) -> BoxFuture<'_, Result<(), StoreError>>;
    /// Trận của một nhân vật, mới trước.
    fn battle_log(
        &self,
        character_id: i64,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage<BattleRow>, StoreError>>;
    /// Nhận, mất đồ của một nhân vật, mới trước; `source` lọc theo nguồn, `item` theo mã món.
    fn item_log<'a>(
        &'a self,
        character_id: i64,
        source: Option<&'a str>,
        item: Option<u32>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ItemRow>, StoreError>>;
    /// Một dòng nhận, mất đồ theo mã (hoàn đồ).
    fn item_log_row(&self, id: u64) -> BoxFuture<'_, Result<Option<ItemRow>, StoreError>>;
    /// Một dòng đập, mở theo mã, kèm tên nhân vật (hoàn đồ).
    fn action_log_row(&self, id: u64) -> BoxFuture<'_, Result<Option<ActionRow>, StoreError>>;
    /// Trận thắng có bốc đồ rơi (`rolled`) từ `since` (ms Unix), gom theo quái và % sự kiện.
    fn drop_stats(&self, since: u64) -> BoxFuture<'_, Result<Vec<DropStat>, StoreError>>;
    /// Xoá dòng trước `before` ở mọi bảng lịch sử.
    fn history_prune(&self, before: u64) -> BoxFuture<'_, Result<Pruned, StoreError>>;
    /// Lịch sử đập, mở, mới trước, kèm tên nhân vật.
    fn action_log<'a>(
        &'a self,
        f: &'a ActionFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ActionRow>, StoreError>>;
    /// Gom từ `since` theo loại việc (Nâng cấp: thêm cấp + đích), xếp theo loại rồi cấp.
    fn action_stats(&self, since: u64) -> BoxFuture<'_, Result<Vec<ActionStat>, StoreError>>;
    /// Lịch sử đăng nhập, mới trước.
    fn login_log<'a>(
        &'a self,
        f: &'a LoginFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<LoginRow>, StoreError>>;
    /// Mọi tài khoản đã đăng nhập (có tên) từ các IP mà `username` dùng từ `since`, cả chính nó; theo IP rồi lần cuối
    /// mới trước.
    fn login_ips<'a>(
        &'a self,
        username: &'a str,
        since: u64,
    ) -> BoxFuture<'a, Result<Vec<IpAccount>, StoreError>>;
    /// Mọi tài khoản đã đăng nhập (có tên, vào được hay không) từ các máy mà `username` dùng từ `since`, cả chính nó; theo mã
    /// máy rồi lần cuối mới trước. Dòng không có mã máy không tính.
    fn login_devices<'a>(
        &'a self,
        username: &'a str,
        since: u64,
    ) -> BoxFuture<'a, Result<Vec<DeviceAccount>, StoreError>>;
    /// Nhật ký một nhân vật, mới trước; `from ≤ at < to`.
    fn journal_log<'a>(
        &'a self,
        character_id: i64,
        kind: Option<JournalKind>,
        range: (Option<u64>, Option<u64>),
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<JournalRow>, StoreError>>;
    /// Các lượt leo Thập Nhị Ải đã hết từ `since` (dòng `JournalKind::Trial` của mọi nhân vật).
    fn trial_stats(&self, since: u64) -> BoxFuture<'_, Result<TrialStats, StoreError>>;
}

#[cfg(test)]
mod tests {
    use super::*;

    fn row(device: &str, user: &str, count: u64, fails: u64) -> DeviceAccount {
        DeviceAccount {
            device_id: device.into(),
            username: user.into(),
            count,
            fails,
            first_at: 1,
            last_at: 2,
            platform: Default::default(),
            model: String::new(),
            os: String::new(),
        }
    }

    #[test]
    fn only_accounts_that_got_in_on_the_same_device_are_mates() {
        let rows = [
            row("may1", "an", 3, 0),
            row("may1", "binh", 2, 0),
            // Chỉ gõ sai mật khẩu của "an" từ máy 1: không cùng máy.
            row("may1", "cuong", 0, 4),
            // "an" chỉ thử sai ở máy 2, nên chủ máy 2 không cùng máy với "an".
            row("may2", "an", 0, 1),
            row("may2", "dung", 5, 0),
        ];
        let mates = device_mates(&rows, "an");
        assert_eq!(mates, ["binh".to_string()].into_iter().collect());
        assert!(device_mates(&rows, "cuong").is_empty());
    }
}
