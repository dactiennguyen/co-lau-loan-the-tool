//! Mã giới thiệu trong `Store` (migration 0084, docs/rules/referral.md). Luật: `core::referral`; gửi thư:
//! `game_server::referral`.

use game_core::referral::Paid;

use crate::history::HistoryPage;
use crate::{BoxFuture, StoreError};

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ReferralPerson {
    pub id: i64,
    pub username: String,
    pub name: String,
    /// Lúc tạo tài khoản, ms Unix.
    pub created_at: u64,
}

/// Người giới thiệu của một nhân vật.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ReferralLink {
    pub inviter: i64,
    pub name: String,
    /// Lúc nhập mã, ms Unix.
    pub at: u64,
}

/// Thưởng của một lần ủng hộ.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ReferralGrant {
    pub tx_id: String,
    pub inviter: i64,
    pub invitee: i64,
    /// Đồng.
    pub amount: u64,
    pub inviter_kim: u64,
    pub invitee_kim: u64,
    /// Phần lẻ còn lại của mỗi bên (1/100 Kim), xem `core::referral::Reward`.
    pub inviter_rest: u8,
    pub invitee_rest: u8,
    /// Đã cộng thẳng vào ví của từng bên ([`ReferralStore::referral_credit`]).
    pub inviter_credited: bool,
    pub invitee_credited: bool,
    pub at: u64,
}

/// Kết quả [`ReferralStore::referral_add`].
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ReferralAdd {
    Added,
    /// Người này đã nhập mã rồi.
    Already,
    /// Người giới thiệu đã nhập mã của chính người này.
    Mutual,
    /// Một trong hai nhân vật không còn.
    Missing,
}

/// Kết quả [`ReferralStore::referral_credit`].
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ReferralCredit {
    /// Đã cộng; `balance`: Kim của nhân vật sau khi cộng.
    Done { balance: u64 },
    /// Không có dòng thưởng này, hay lần trước đã cộng.
    Gone,
    /// Ví không chứa thêm được (`wallet::fits`).
    Full,
    /// Lần trước đã gửi thư khoá `mail_key`.
    Mailed,
}

/// Một người đã nhập mã, người giới thiệu thấy.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Invited {
    pub name: String,
    pub level: u16,
    /// Kim người giới thiệu đã nhận từ người này.
    pub kim: u64,
}

/// Những người đã nhập mã của một người.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct InvitedList {
    pub total: u64,
    /// Tổng Kim đã nhận từ mọi người, kể cả người không còn trong danh sách.
    pub kim: u64,
    /// Nhập mã gần nhất trước.
    pub rows: Vec<Invited>,
}

/// Một dòng của trang quản trị.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ReferralRow {
    pub invitee: i64,
    pub invitee_name: String,
    pub inviter: i64,
    pub inviter_name: String,
    /// Mã đã nhập: mã của người giới thiệu.
    pub code: String,
    pub at: u64,
    /// Số lần ủng hộ được thưởng, tổng tiền (đồng) và Kim đã tặng mỗi bên.
    pub donations: u64,
    pub amount: u64,
    pub inviter_kim: u64,
    pub invitee_kim: u64,
}

/// Người giới thiệu nhận nhiều Kim nhất.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ReferralTop {
    pub inviter: i64,
    pub name: String,
    pub invited: u64,
    pub amount: u64,
    pub kim: u64,
}

#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct ReferralStats {
    pub links: u64,
    pub inviters: u64,
    pub donations: u64,
    pub amount: u64,
    pub inviter_kim: u64,
    pub invitee_kim: u64,
}

pub trait ReferralStore: Send + Sync {
    fn referral_person(&self, id: i64)
        -> BoxFuture<'_, Result<Option<ReferralPerson>, StoreError>>;
    /// Mã của nhân vật; chưa có thì nhận `fresh`. `None` khi `fresh` đã là mã của người khác, hay không còn nhân vật.
    fn referral_code(
        &self,
        id: i64,
        fresh: String,
    ) -> BoxFuture<'_, Result<Option<String>, StoreError>>;
    /// Nhân vật có mã `code` (`core::referral::parse_code`).
    fn referral_by_code<'a>(
        &'a self,
        code: &'a str,
    ) -> BoxFuture<'a, Result<Option<ReferralPerson>, StoreError>>;
    fn referral_of(&self, invitee: i64) -> BoxFuture<'_, Result<Option<ReferralLink>, StoreError>>;
    /// Kiểm và thêm trong một transaction khoá cả hai nhân vật: hai người nhập mã của nhau cùng lúc thì một người bị từ chối.
    fn referral_add(
        &self,
        invitee: i64,
        inviter: i64,
        at: u64,
    ) -> BoxFuture<'_, Result<ReferralAdd, StoreError>>;
    /// Gỡ quan hệ (quản trị); thưởng đã ghi giữ nguyên. `false` khi không có.
    fn referral_remove(&self, invitee: i64) -> BoxFuture<'_, Result<bool, StoreError>>;
    fn referral_invited(
        &self,
        inviter: i64,
        limit: usize,
    ) -> BoxFuture<'_, Result<InvitedList, StoreError>>;
    /// Các lần thưởng trước của cặp này.
    fn referral_paid(&self, inviter: i64, invitee: i64) -> BoxFuture<'_, Result<Paid, StoreError>>;
    fn referral_grant<'a>(
        &'a self,
        tx_id: &'a str,
    ) -> BoxFuture<'a, Result<Option<ReferralGrant>, StoreError>>;
    /// Ghi thưởng; giao dịch đã có thì giữ dòng cũ. Trả dòng đang có trong database.
    fn referral_grant_add(
        &self,
        g: ReferralGrant,
    ) -> BoxFuture<'_, Result<ReferralGrant, StoreError>>;
    /// Cộng thẳng `kim` Kim của giao dịch `tx_id` vào nhân vật `to` (một trong hai người của dòng thưởng) và đánh dấu đã cộng,
    /// cùng một transaction. Đã cộng, hay `to` đã nhận thư khoá `mail_key`, thì không cộng lần nữa.
    fn referral_credit<'a>(
        &'a self,
        tx_id: &'a str,
        to: i64,
        kim: u64,
        mail_key: &'a str,
    ) -> BoxFuture<'a, Result<ReferralCredit, StoreError>>;
    /// Nhập mã gần nhất trước; `search` là đầu tên (không phân biệt dấu) của một trong hai người, hay mã giới thiệu
    /// đã nhập; `id` là mã nhân vật của một trong hai.
    fn referral_rows<'a>(
        &'a self,
        search: Option<&'a str>,
        id: Option<i64>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ReferralRow>, StoreError>>;
    fn referral_stats(&self) -> BoxFuture<'_, Result<ReferralStats, StoreError>>;
    fn referral_top(&self, limit: usize) -> BoxFuture<'_, Result<Vec<ReferralTop>, StoreError>>;
}
