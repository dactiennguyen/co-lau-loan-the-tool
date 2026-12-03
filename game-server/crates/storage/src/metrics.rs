//! Số liệu vận hành trong `Store` (`docs/rules/admin.md#số-liệu-vận-hành`, migration 0038): ngày tài khoản đăng ký hay vào
//! game, và mẫu số người online. Ngày là số ngày từ 01/01/1970 theo giờ Việt Nam (`vn_day`).

use crate::{BoxFuture, StoreError};

/// Mẫu online cũ hơn chừng này (ms) bị xoá khi ghi mẫu mới.
pub const ONLINE_KEEP_MS: u64 = 90 * 86_400_000;

/// Một ngày có số liệu: số tài khoản vào game và số tài khoản đăng ký.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct DayCount {
    pub day: i64,
    pub active: u32,
    pub signups: u32,
}

/// Người đăng ký ngày `day` (`size`) và bao nhiêu người trong đó vào game sau đúng 1, 7, 30 ngày.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct Cohort {
    pub day: i64,
    pub size: u32,
    pub d1: u32,
    pub d7: u32,
    pub d30: u32,
}

pub trait MetricsStore: Send + Sync {
    /// Tài khoản `username` đăng ký ngày `day`.
    fn mark_signup<'a>(
        &'a self,
        username: &'a str,
        day: i64,
    ) -> BoxFuture<'a, Result<(), StoreError>>;
    /// Tài khoản `username` đăng nhập ngày `day`.
    fn mark_active<'a>(
        &'a self,
        username: &'a str,
        day: i64,
    ) -> BoxFuture<'a, Result<(), StoreError>>;
    /// Ghi mẫu số người online lúc `at` (ms; trùng thì ghi đè); xoá mẫu cũ hơn `at - ONLINE_KEEP_MS`.
    fn sample_online(&self, at: u64, online: u32) -> BoxFuture<'_, Result<(), StoreError>>;
    /// Mẫu online có `from <= at <= to`, cũ trước.
    fn online_samples(
        &self,
        from: u64,
        to: u64,
    ) -> BoxFuture<'_, Result<Vec<(u64, u32)>, StoreError>>;
    /// Các ngày trong `[from, to]` có số liệu, cũ trước.
    fn day_counts(&self, from: i64, to: i64) -> BoxFuture<'_, Result<Vec<DayCount>, StoreError>>;
    /// Các ngày trong `[from, to]` có người đăng ký, cũ trước.
    fn cohorts(&self, from: i64, to: i64) -> BoxFuture<'_, Result<Vec<Cohort>, StoreError>>;
}
