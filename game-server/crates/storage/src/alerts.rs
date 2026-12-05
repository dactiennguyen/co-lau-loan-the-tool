//! Cảnh báo bất thường (migration 0046, docs/rules/admin.md#cảnh-báo-bất-thường): số gom sẵn cho từng luật (chỉ đọc
//! khoảng gần nhất theo chỉ mục `at`, gom trong database) và bảng `alerts`. Luật, ngưỡng: `core::alerts`.

use game_core::alerts::{
    Alert, AlertRule, AlertStatus, ExpGain, Found, IpTrade, MoneyNet, RatedGroup, Severity,
};

use crate::history::HistoryPage;
use crate::{BoxFuture, StoreError};

/// Lọc danh sách cảnh báo; `None` là không lọc.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct AlertFilter {
    pub status: Option<AlertStatus>,
    pub rule: Option<AlertRule>,
    pub severity: Option<Severity>,
    pub character_id: Option<i64>,
}

impl AlertFilter {
    pub fn matches(&self, a: &Alert) -> bool {
        self.status.is_none_or(|s| a.status == s)
            && self.rule.is_none_or(|r| a.rule == r)
            && self.severity.is_none_or(|s| a.severity == s)
            && self.character_id.is_none_or(|c| a.character_id == c)
    }
}

/// Kết quả ghi một (luật, nhân vật) vừa thấy.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Recorded {
    pub id: u64,
    /// Mở cảnh báo mới (không: cập nhật cảnh báo đang mở).
    pub created: bool,
}

/// Số cảnh báo theo trạng thái.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct AlertCounts {
    pub new: u64,
    pub seen: u64,
    pub ignored: u64,
}

pub trait AlertStore: Send + Sync {
    /// Tiền (món 40–42) theo (nhân vật, món, nguồn) từ `since_day`; `hour` chỉ tính dòng từ `since_hour`. Không có nguồn
    /// `admin`.
    fn alert_money(
        &self,
        since_day: u64,
        since_hour: u64,
    ) -> BoxFuture<'_, Result<Vec<MoneyNet>, StoreError>>;
    /// EXP từ `since`: trận (EXP dương) và Nhật ký `exp` (dương, không kể nguồn `admin`), kèm cấp hiện tại.
    fn alert_exp(&self, since: u64) -> BoxFuture<'_, Result<Vec<ExpGain>, StoreError>>;
    /// Việc có tỉ lệ 1–99% từ `since`, gom theo (nhân vật, loại, tỉ lệ).
    fn alert_rated(&self, since: u64) -> BoxFuture<'_, Result<Vec<RatedGroup>, StoreError>>;
    /// Mua bán (tin đã bán) và thư người chơi từ `since` giữa hai nhân vật có tài khoản đã đăng nhập (thành công) cùng
    /// một IP từ `since`, bỏ các IP `ignore`.
    fn alert_trades<'a>(
        &'a self,
        since: u64,
        ignore: &'a [String],
    ) -> BoxFuture<'a, Result<Vec<IpTrade>, StoreError>>;
    /// Ghi một (luật, nhân vật) vừa thấy lúc `now`: cảnh báo mới nhất của cặp đó còn tiếp diễn
    /// (`core::alerts::continues` với `span_ms`) thì cập nhật bằng chứng, mức, lần thấy cuối, số lần (trạng thái theo
    /// `status_after`); không thì thêm cảnh báo Mới. Một transaction.
    fn alert_record(
        &self,
        found: Found,
        now: u64,
        span_ms: u64,
    ) -> BoxFuture<'_, Result<Recorded, StoreError>>;
    /// Mới thấy lại trước, kèm tên nhân vật.
    fn alerts<'a>(
        &'a self,
        f: &'a AlertFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<Alert>, StoreError>>;
    fn alert(&self, id: u64) -> BoxFuture<'_, Result<Option<Alert>, StoreError>>;
    /// Đổi trạng thái và (hay) ghi chú; `None` khi không có cảnh báo.
    fn alert_set<'a>(
        &'a self,
        id: u64,
        status: Option<AlertStatus>,
        note: Option<&'a str>,
        actor: &'a str,
        now: u64,
    ) -> BoxFuture<'a, Result<Option<Alert>, StoreError>>;
    fn alert_counts(&self) -> BoxFuture<'_, Result<AlertCounts, StoreError>>;
    /// Xoá cảnh báo thấy lần cuối trước `before` (giữ như lịch sử, `GAME_LOG_DAYS`).
    fn alerts_prune(&self, before: u64) -> BoxFuture<'_, Result<u64, StoreError>>;
}
