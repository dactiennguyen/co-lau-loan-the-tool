//! Cảnh báo bất thường (migration 0046, docs/rules/admin.md#cảnh-báo-bất-thường): số gom sẵn cho từng luật (chỉ đọc
//! khoảng gần nhất theo chỉ mục `at`, gom trong database) và bảng `alerts`. Luật, ngưỡng: `core::alerts`.

use game_core::alerts::{
    Alert, AlertRule, AlertStatus, EarlySum, ExpGain, Found, GapStat, IpTrade, MoneyNet,
    NoDeviceSum, PaceGroup, PlayRun, RatedGroup, RejectSum, Severity,
};

use crate::history::HistoryPage;
use crate::{BoxFuture, StoreError};

/// Lọc danh sách cảnh báo; `None` (và `rules` rỗng) là không lọc.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct AlertFilter {
    pub status: Option<AlertStatus>,
    /// Một trong các luật này; rỗng là mọi luật.
    pub rules: Vec<AlertRule>,
    pub severity: Option<Severity>,
    pub character_id: Option<i64>,
}

impl AlertFilter {
    pub fn matches(&self, a: &Alert) -> bool {
        self.matches_except_rule(a) && (self.rules.is_empty() || self.rules.contains(&a.rule))
    }

    /// Như `matches` nhưng bỏ qua `rules` (đếm theo từng luật).
    pub fn matches_except_rule(&self, a: &Alert) -> bool {
        self.status.is_none_or(|s| a.status == s)
            && self.severity.is_none_or(|s| a.severity == s)
            && self.character_id.is_none_or(|c| a.character_id == c)
    }

    /// Mã luật cho câu SQL (`= ANY`); `None` khi không lọc luật.
    pub fn rule_codes(&self) -> Option<Vec<&'static str>> {
        (!self.rules.is_empty()).then(|| self.rules.iter().map(|r| r.code()).collect())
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
    /// Tiền (món 40, 42) theo (nhân vật, món, nguồn) từ `since_day`; `hour` chỉ tính dòng từ `since_hour`. Không có nguồn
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
    /// Nhịp tay (migration 0047) của các trận kết thúc từ `since`, gom theo nhân vật: trong các trận có ít nhất
    /// `min_actions` lần đo, trận có trung vị dưới `fast_ms`, trận không bật tự động có độ lệch chuẩn dưới
    /// `regular_sd_ms`; trong các trận bật tự động có ít nhất `auto_min_actions` lần đo, trận có trung vị dưới `auto_ms`
    /// (ngưỡng 0: không đếm). Chỉ nhân vật có ít nhất một trận nhanh, đều hay tự động nhanh.
    fn alert_pace(
        &self,
        since: u64,
        min_actions: u32,
        fast_ms: u32,
        regular_sd_ms: u32,
        auto_min_actions: u32,
        auto_ms: u32,
    ) -> BoxFuture<'_, Result<Vec<PaceGroup>, StoreError>>;
    /// Nước tới sớm (cột `early`, migration 0065) của các trận kết thúc từ `since`, gom theo nhân vật; chỉ nhân vật có từ
    /// `min_early` nước sớm trở lên (≥ 1).
    fn alert_early(
        &self,
        since: u64,
        min_early: u32,
    ) -> BoxFuture<'_, Result<Vec<EarlySum>, StoreError>>;
    /// Khoảng nghỉ giữa các trận tay (không bật tự động; dòng trước migration 0047 không tính) kết thúc từ `since`
    /// (`core::alerts::gap_stats`: bắt đầu = `at − ms`, chỉ lần nghỉ 0–`max_ms`); chỉ nhân vật có từ `min_gaps` lần nghỉ.
    fn alert_gaps(
        &self,
        since: u64,
        max_ms: u64,
        min_gaps: u32,
    ) -> BoxFuture<'_, Result<Vec<GapStat>, StoreError>>;
    /// Nhân vật có từ `min_battles` trận tay kết thúc từ `since` mà báo cáo thiết bị gần nhất (`device_reports.at`) không
    /// có hay trước `report_since`.
    fn alert_no_device(
        &self,
        since: u64,
        min_battles: u32,
        report_since: u64,
    ) -> BoxFuture<'_, Result<Vec<NoDeviceSum>, StoreError>>;
    /// Bước đi bị chặn (Nhật ký `move_reject`) từ `since`, gom theo nhân vật.
    fn alert_rejects(&self, since: u64) -> BoxFuture<'_, Result<Vec<RejectSum>, StoreError>>;
    /// Đoạn đánh liền dài nhất (`core::alerts::play_runs`, trận bắt đầu = `at − ms`) của mỗi nhân vật, chỉ các trận
    /// kết thúc từ `since` mà không bật tự động (dòng trước migration 0047 không tính); chỉ đoạn dài từ `min_ms`.
    fn alert_runs(
        &self,
        since: u64,
        gap_ms: u64,
        min_ms: u64,
    ) -> BoxFuture<'_, Result<Vec<PlayRun>, StoreError>>;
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
    /// Mọi cảnh báo Mới khớp `f` (bỏ qua `f.status`) thành Đã xem, một câu; trả số cảnh báo đã đổi.
    fn alerts_seen<'a>(
        &'a self,
        f: &'a AlertFilter,
        actor: &'a str,
        now: u64,
    ) -> BoxFuture<'a, Result<u64, StoreError>>;
    fn alert_counts(&self) -> BoxFuture<'_, Result<AlertCounts, StoreError>>;
    /// Số cảnh báo theo từng luật, lọc theo `f` trừ `f.rules` (luật không có cảnh báo thì không có dòng).
    fn alert_rule_counts<'a>(
        &'a self,
        f: &'a AlertFilter,
    ) -> BoxFuture<'a, Result<Vec<(AlertRule, u64)>, StoreError>>;
    /// Xoá cảnh báo thấy lần cuối trước `before` (giữ như lịch sử, `GAME_LOG_DAYS`).
    fn alerts_prune(&self, before: u64) -> BoxFuture<'_, Result<u64, StoreError>>;
}
