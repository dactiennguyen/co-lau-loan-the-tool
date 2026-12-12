//! Cấu hình gửi email (migration 0066, docs/rules/recover.md): một dòng đặt trên trang quản trị.

use crate::{BoxFuture, StoreError};

/// Không derive `Debug`: có key Resend.
#[derive(Clone, PartialEq, Eq, Default)]
pub struct EmailSettingsRow {
    pub enabled: bool,
    /// Key Resend nguyên văn; rỗng: chưa đặt.
    pub api_key: String,
    /// Địa chỉ gửi (`core::recover::check_from`).
    pub sender: String,
    pub updated_at: u64,
    pub updated_by: String,
}

impl std::fmt::Debug for EmailSettingsRow {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        f.debug_struct("EmailSettingsRow")
            .field("enabled", &self.enabled)
            .field("api_key", &(!self.api_key.is_empty()).then_some("…"))
            .field("sender", &self.sender)
            .field("updated_at", &self.updated_at)
            .field("updated_by", &self.updated_by)
            .finish()
    }
}

pub trait EmailStore: Send + Sync {
    /// `None`: chưa cấu hình.
    fn email_settings(&self) -> BoxFuture<'_, Result<Option<EmailSettingsRow>, StoreError>>;
    fn email_settings_set(&self, row: EmailSettingsRow) -> BoxFuture<'_, Result<(), StoreError>>;
}
