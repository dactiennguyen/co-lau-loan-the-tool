//! Chống lập nick hàng loạt (migration 0087, docs/rules/register-guard.md): luật đặt trên trang quản trị và các lần lập
//! nick để đếm trong giờ qua.

use game_core::register_guard::{GuardRules, SignupCounts};

use crate::{BoxFuture, StoreError};

/// Luật đã lưu.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct GuardSettingsRow {
    pub rules: GuardRules,
    pub updated_at: u64,
    pub updated_by: String,
}

/// Một lần lập nick, để ghi.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Signup<'a> {
    pub at: u64,
    /// IP đã chuẩn hoá.
    pub ip: &'a str,
    /// `core::register_guard::subnet_key`.
    pub subnet: &'a str,
}

/// Giữ các lần lập nick chừng này (ms), dọn lúc ghi.
pub const SIGNUP_KEEP_MS: u64 = 7 * 24 * 3_600_000;

pub trait GuardStore: Send + Sync {
    /// `None`: chưa cấu hình (mặc định).
    fn guard_settings(&self) -> BoxFuture<'_, Result<Option<GuardSettingsRow>, StoreError>>;
    fn guard_settings_set(&self, row: GuardSettingsRow) -> BoxFuture<'_, Result<(), StoreError>>;
    /// Ghi một lần lập nick, dọn các lần cũ hơn `SIGNUP_KEEP_MS`.
    fn signup_add<'a>(&'a self, s: Signup<'a>) -> BoxFuture<'a, Result<(), StoreError>>;
    /// Số lần lập nick từ lúc `since` (ms Unix): cùng `ip`, cùng `subnet`, cả server.
    fn signup_counts<'a>(
        &'a self,
        ip: &'a str,
        subnet: &'a str,
        since: u64,
    ) -> BoxFuture<'a, Result<SignupCounts, StoreError>>;
}
