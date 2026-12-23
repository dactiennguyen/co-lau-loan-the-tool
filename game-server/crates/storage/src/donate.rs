//! Giao dịch ủng hộ (migration 0055, docs/rules/donate.md): mỗi giao dịch ngân hàng một dòng, mã giao dịch không trùng.
//! Luật (trạng thái, số Kim): `core::donate`; gửi thư và đổi trạng thái theo thứ tự: `game_server::donate`.

use game_core::donate::{Donation, DonationStatus};
use game_core::items::RewardItem;

use crate::history::HistoryPage;
use crate::{BoxFuture, StoreError};

/// Một ngày theo giờ Việt Nam (UTC+7), số ngày từ 1970-01-01.
pub fn vn_day_of(ms: u64) -> i64 {
    (ms.saturating_add(7 * 3_600_000) / 86_400_000) as i64
}

/// Tài khoản khớp nội dung chuyển khoản và mã nhân vật của nó (`None`: chưa tạo nhân vật).
pub type AccountMatch = (String, Option<i64>);

/// Khoá webhook SieuThiCode đặt trên trang quản trị (migration 0064): chỉ có SHA-256, không có khoá gốc.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct WebhookKeyRow {
    pub hash: [u8; 32],
    /// 4 ký tự cuối của khoá.
    pub hint: String,
    pub updated_at: u64,
    pub updated_by: String,
}

/// Dòng mới (mã, giờ do database đặt).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct NewDonation {
    pub tx_id: String,
    pub description: String,
    pub amount: u64,
    pub incoming: bool,
    pub status: DonationStatus,
    pub username: Option<String>,
    pub character_id: Option<i64>,
    pub kim: u64,
    pub bonus_percent: u32,
    /// Đợt khuyến mại cho `bonus_percent`.
    pub promo: Option<String>,
    pub note: Option<String>,
    pub at: u64,
}

/// Đổi một dòng: `None` là giữ nguyên.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct DonationSet {
    pub status: DonationStatus,
    pub username: Option<String>,
    pub character_id: Option<i64>,
    pub kim: Option<u64>,
    /// Đặt lại `bonus_percent` và `promo` (tính lại khi quản trị viên gán người nhận).
    pub bonus: Option<(u32, Option<String>)>,
    pub note: Option<String>,
    pub actor: Option<String>,
    pub now: u64,
}

impl DonationSet {
    pub fn status(status: DonationStatus, now: u64) -> Self {
        DonationSet {
            status,
            username: None,
            character_id: None,
            kim: None,
            bonus: None,
            note: None,
            actor: None,
            now,
        }
    }

    pub fn apply(&self, d: &mut Donation) {
        d.status = self.status;
        if let Some(u) = &self.username {
            d.username = Some(u.clone());
        }
        if let Some(c) = self.character_id {
            d.character_id = Some(c);
        }
        if let Some(l) = self.kim {
            d.kim = l;
        }
        if let Some((pct, promo)) = &self.bonus {
            d.bonus_percent = *pct;
            d.promo = promo.clone();
        }
        if let Some(n) = &self.note {
            d.note = Some(n.clone());
        }
        if let Some(a) = &self.actor {
            d.actor = Some(a.clone());
        }
        d.updated_at = self.now;
    }
}

/// Lọc danh sách; `None` là không lọc.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct DonationFilter {
    pub status: Option<DonationStatus>,
    /// Chỉ giao dịch cần xem (`DonationStatus::pending`).
    pub pending: bool,
    /// `true`: chỉ tiền vào; `false`: chỉ tiền ra.
    pub incoming: Option<bool>,
    /// Chỉ giao dịch đã gửi quà: `true` là quản trị viên gửi (gán tay, gửi lại), `false` là server tự gửi.
    pub manual: Option<bool>,
    /// Chuỗi con (không phân biệt hoa thường) của mã giao dịch, nội dung hay tên tài khoản.
    pub search: Option<String>,
    /// ms Unix, `from ≤ created_at < to`.
    pub from: Option<u64>,
    pub to: Option<u64>,
}

impl DonationFilter {
    pub fn matches(&self, d: &Donation) -> bool {
        let q = self.search.as_deref().map(str::to_lowercase);
        self.status.is_none_or(|s| d.status == s)
            && (!self.pending || d.status.pending())
            && self.incoming.is_none_or(|i| d.incoming == i)
            && self
                .manual
                .is_none_or(|m| d.status == DonationStatus::Credited && d.actor.is_some() == m)
            && self.from.is_none_or(|f| d.created_at >= f)
            && self.to.is_none_or(|t| d.created_at < t)
            && q.is_none_or(|q| {
                d.tx_id.to_lowercase().contains(&q)
                    || d.description.to_lowercase().contains(&q)
                    || d.username.as_deref().unwrap_or("").contains(&q)
            })
    }
}

/// Tổng số giao dịch, tiền (đồng) và Kim.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct DonationTotals {
    pub count: u64,
    pub amount: u64,
    pub kim: u64,
}

/// Tổng các giao dịch đã gửi quà của một ngày (giờ Việt Nam).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct DonationDay {
    /// `vn_day_of`.
    pub day: i64,
    pub totals: DonationTotals,
}

/// Một người ủng hộ (đã gửi quà) và tổng của họ.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Donor {
    pub username: String,
    /// Tên nhân vật hiện tại (trống khi không còn).
    pub name: String,
    pub totals: DonationTotals,
}

/// Trạng thái của giao dịch đã hay đang gửi quà: tính là "đã ủng hộ" cho đợt chỉ thưởng lần đầu.
pub const GIFTED: [DonationStatus; 3] = [
    DonationStatus::Processing,
    DonationStatus::Credited,
    DonationStatus::Failed,
];

/// Một lần gửi quà mốc tích luỹ (migration 0068): ghi sau khi gửi thư mốc, kể cả khi thư đã có từ lần trước (dừng giữa
/// chừng); đã ghi (cùng tài khoản, kỳ, mốc) thì bỏ qua. Chỉ để trang quản trị xem, chống trả trùng là khoá thư.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct MilestoneGrant {
    /// Database đặt khi thêm (bỏ qua khi thêm).
    pub id: u64,
    pub username: String,
    pub character_id: i64,
    /// Mã kỳ (`core::donate::MilestoneWindow::key`).
    pub window: String,
    /// Mốc (đồng).
    pub amount: u64,
    pub kim: u64,
    pub items: Vec<RewardItem>,
    /// Giao dịch làm vượt mốc.
    pub tx_id: String,
    pub at: u64,
}

/// Kết quả [`DonateStore::donation_credit_wallet`].
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum WalletCredit {
    /// Đã cộng Kim và đổi dòng; `balance`: Kim của nhân vật sau khi cộng.
    Done { row: Box<Donation>, balance: u64 },
    /// Dòng không có hay trạng thái đã khác `from` (lần khác đã gửi quà): không cộng.
    Gone,
    /// Ví không chứa thêm được (`wallet::fits`): không cộng, dòng giữ nguyên.
    Full,
    /// Nhân vật đã có thư khoá `mail_key` (thư cảm ơn của giao dịch đã gửi ở lần trước: ví đầy, hay lúc còn gửi qua thư):
    /// không cộng, dòng giữ nguyên.
    Mailed,
}

pub trait DonateStore: Send + Sync {
    /// Thêm dòng; đã có dòng cùng `tx_id` thì không thêm, trả dòng cũ kèm `false`.
    fn donation_insert(
        &self,
        d: NewDonation,
    ) -> BoxFuture<'_, Result<(Donation, bool), StoreError>>;
    fn donation(&self, id: u64) -> BoxFuture<'_, Result<Option<Donation>, StoreError>>;
    /// Đổi dòng `id` chỉ khi trạng thái đang là một trong `from` (một câu, hai người cùng đổi thì một người được);
    /// `None` khi không có dòng hay trạng thái đã khác.
    fn donation_move<'a>(
        &'a self,
        id: u64,
        from: &'a [DonationStatus],
        set: DonationSet,
    ) -> BoxFuture<'a, Result<Option<Donation>, StoreError>>;
    /// Cộng thẳng `kim` Kim vào nhân vật `to` và đổi dòng `id` (trạng thái đang là một trong `from`) theo `set`, cùng
    /// một transaction có khoá dòng nhân vật: gửi lại hay hai lần chạy cùng lúc không cộng hai lần. Nhân vật đã nhận thư
    /// khoá `mail_key` (khoá còn giữ cả khi thư đã xoá) thì không cộng.
    fn donation_credit_wallet<'a>(
        &'a self,
        id: u64,
        from: &'a [DonationStatus],
        to: i64,
        kim: u64,
        mail_key: &'a str,
        set: DonationSet,
    ) -> BoxFuture<'a, Result<WalletCredit, StoreError>>;
    /// Mới trước.
    fn donations<'a>(
        &'a self,
        f: &'a DonationFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<Donation>, StoreError>>;
    /// Tiền vào của tài khoản `username`, mới trước, tối đa `limit` dòng.
    fn donations_of<'a>(
        &'a self,
        username: &'a str,
        limit: usize,
    ) -> BoxFuture<'a, Result<Vec<Donation>, StoreError>>;
    /// Tổng các giao dịch đã gửi quà theo ngày (giờ Việt Nam) trong `from ≤ created_at < to`, theo ngày.
    fn donation_days(
        &self,
        from: u64,
        to: u64,
    ) -> BoxFuture<'_, Result<Vec<DonationDay>, StoreError>>;
    /// Người ủng hộ nhiều nhất (đã gửi quà) trong khoảng, theo tiền giảm dần.
    fn donation_top(
        &self,
        from: u64,
        to: u64,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Donor>, StoreError>>;
    /// Tổng các giao dịch đang chờ (`DonationStatus::pending`).
    fn donation_pending(&self) -> BoxFuture<'_, Result<DonationTotals, StoreError>>;
    /// Giờ dòng mới nhất (ms), để trang quản trị biết webhook còn chạy.
    fn donation_last(&self) -> BoxFuture<'_, Result<Option<u64>, StoreError>>;
    /// Khoá webhook đặt trên trang quản trị; `None`: chưa đặt (dùng biến môi trường).
    fn donate_webhook_key(&self) -> BoxFuture<'_, Result<Option<WebhookKeyRow>, StoreError>>;
    /// Đặt (`Some`) hay xoá (`None`) khoá webhook.
    fn donate_webhook_key_set(
        &self,
        key: Option<WebhookKeyRow>,
    ) -> BoxFuture<'_, Result<(), StoreError>>;
    /// Tổng tiền (đồng) các giao dịch đã gửi quà (`credited`) của tài khoản trong `from ≤ created_at < to`.
    fn donation_sum<'a>(
        &'a self,
        username: &'a str,
        from: u64,
        to: u64,
    ) -> BoxFuture<'a, Result<u64, StoreError>>;
    /// Tài khoản có giao dịch tiền vào đã hay đang gửi quà ([`GIFTED`]) trong `from ≤ created_at < to`.
    fn donation_had<'a>(
        &'a self,
        username: &'a str,
        from: u64,
        to: u64,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Ghi một lần gửi quà mốc; đã có (cùng tài khoản, kỳ, mốc) thì không ghi, trả `false`.
    fn donate_milestone_add(&self, m: MilestoneGrant) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Các lần gửi quà mốc, mới trước.
    fn donate_milestones(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage<MilestoneGrant>, StoreError>>;
    /// Tài khoản có tên bỏ `_` bằng `folded` (`core::donate::memo::fold`), kèm mã nhân vật nếu có.
    fn donation_accounts<'a>(
        &'a self,
        folded: &'a str,
    ) -> BoxFuture<'a, Result<Vec<AccountMatch>, StoreError>>;
}
