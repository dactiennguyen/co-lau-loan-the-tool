//! Cấu hình gửi email (bảng `email_settings`, `email_providers`, số thư đã gửi `email_sends`; docs/rules/recover.md) và xác minh Gmail (migration 0070, docs/rules/verify.md):
//! mỗi thứ một dòng đặt trên trang quản trị, cộng dấu đã xác minh của từng tài khoản.

use game_core::recover::MailProvider;
use game_core::verify::VerifyRules;

use crate::{BoxFuture, StoreError};

/// Công tắc, key, độ ưu tiên và giới hạn thư của một dịch vụ gửi thư (bảng `email_providers`). Không derive `Debug`:
/// có key.
#[derive(Clone, PartialEq, Eq)]
pub struct ProviderRow {
    pub enabled: bool,
    /// Key nguyên văn; rỗng: chưa đặt.
    pub api_key: String,
    /// 1 (gửi trước) tới `recover::PRIORITY_MAX`; cùng số thì chia lần lượt.
    pub priority: u8,
    /// Thư mỗi ngày / mỗi tháng (giờ UTC) tối đa; 0: không giới hạn.
    pub day_limit: u32,
    pub month_limit: u32,
}

impl Default for ProviderRow {
    fn default() -> Self {
        Self {
            enabled: false,
            api_key: String::new(),
            priority: 1,
            day_limit: 0,
            month_limit: 0,
        }
    }
}

impl std::fmt::Debug for ProviderRow {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        f.debug_struct("ProviderRow")
            .field("enabled", &self.enabled)
            .field("api_key", &(!self.api_key.is_empty()).then_some("…"))
            .field("priority", &self.priority)
            .field("day_limit", &self.day_limit)
            .field("month_limit", &self.month_limit)
            .finish()
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Default)]
pub struct EmailSettingsRow {
    /// Công tắc chung của Quên mật khẩu.
    pub enabled: bool,
    /// Địa chỉ gửi (`core::recover::check_from`), chung cho mọi dịch vụ.
    pub sender: String,
    /// Theo `MailProvider::index`.
    pub providers: [ProviderRow; MailProvider::COUNT],
    pub updated_at: u64,
    pub updated_by: String,
}

impl EmailSettingsRow {
    pub fn provider(&self, p: MailProvider) -> &ProviderRow {
        &self.providers[p.index()]
    }

    pub fn provider_mut(&mut self, p: MailProvider) -> &mut ProviderRow {
        &mut self.providers[p.index()]
    }
}

/// Số thư đã gửi qua một dịch vụ trong một ngày: (dịch vụ, ngày UTC tính từ 1970-01-01, số thư).
pub type DaySends = (MailProvider, i64, u32);

/// Luật xác minh Gmail đã lưu.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct VerifySettingsRow {
    pub rules: VerifyRules,
    pub updated_at: u64,
    pub updated_by: String,
}

/// Một hòm Gmail đã xác minh cho tài khoản, để ghi.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct VerifiedGmail<'a> {
    /// Email đang lưu lúc gửi mã: quản trị viên vừa đổi sang email khác thì không ghi.
    pub email: &'a str,
    /// `core::verify::gmail_key(email)`; `None`: email cũ không phải Gmail, quản trị viên xác minh tay.
    pub key: Option<&'a str>,
    /// Tối đa chừng này tài khoản một hòm; 0: không giới hạn.
    pub per_key: u32,
    pub at: u64,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum VerifySaved {
    Done,
    /// Hòm này đã xác minh cho đủ số tài khoản khác.
    KeyFull,
    /// Không có tài khoản, hay email đã đổi.
    NoAccount,
}

/// Số tài khoản đã xác minh trên tổng số.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct VerifyCounts {
    pub verified: u64,
    pub total: u64,
    /// Chưa xác minh và sẽ không tự xác minh được: không có Gmail, hay chung hòm với nhiều tài khoản hơn giới hạn.
    pub stuck: u64,
}

pub trait EmailStore: Send + Sync {
    /// `None`: chưa cấu hình.
    fn email_settings(&self) -> BoxFuture<'_, Result<Option<EmailSettingsRow>, StoreError>>;
    fn email_settings_set(&self, row: EmailSettingsRow) -> BoxFuture<'_, Result<(), StoreError>>;
    /// Cộng một thư đã gửi được qua `provider` vào ngày `day` (giờ UTC, số ngày từ 1970-01-01).
    fn email_sent(&self, provider: MailProvider, day: i64)
        -> BoxFuture<'_, Result<(), StoreError>>;
    /// Số thư đã gửi từng ngày từ ngày `from` trở đi: (dịch vụ, ngày, số thư). Dịch vụ lạ bỏ qua.
    fn email_sends_since(&self, from: i64) -> BoxFuture<'_, Result<Vec<DaySends>, StoreError>>;

    /// `None`: chưa cấu hình (mặc định, tắt).
    fn verify_settings(&self) -> BoxFuture<'_, Result<Option<VerifySettingsRow>, StoreError>>;
    fn verify_settings_set(&self, row: VerifySettingsRow) -> BoxFuture<'_, Result<(), StoreError>>;
    /// Ghi tài khoản đã xác minh. Đếm và ghi là một bước: hai tài khoản cùng hòm gửi cùng lúc không vượt `per_key`.
    fn set_verified<'a>(
        &'a self,
        username: &'a str,
        gmail: VerifiedGmail<'a>,
    ) -> BoxFuture<'a, Result<VerifySaved, StoreError>>;
    /// Bỏ dấu đã xác minh; `false` khi không có tài khoản.
    fn clear_verified<'a>(&'a self, username: &'a str) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Số tài khoản khác `except` đã xác minh bằng hòm `key`.
    fn verified_with<'a>(
        &'a self,
        key: &'a str,
        except: &'a str,
    ) -> BoxFuture<'a, Result<u64, StoreError>>;
    /// Số tài khoản khác `except` (đã hay chưa xác minh) đăng ký bằng hòm `key`.
    fn registered_with<'a>(
        &'a self,
        key: &'a str,
        except: &'a str,
    ) -> BoxFuture<'a, Result<u64, StoreError>>;
    /// Như `insert_account`, nhưng `false` (không thêm) khi hòm `key` đã có `max` tài khoản. Đếm và thêm là một bước.
    fn register_account<'a>(
        &'a self,
        account: game_core::model::Account,
        key: &'a str,
        max: u32,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// Đổi email (quản trị viên, hay người chơi trên web): bỏ dấu đã xác minh. `false` khi không có tài khoản.
    fn set_email<'a>(
        &'a self,
        username: &'a str,
        email: &'a str,
    ) -> BoxFuture<'a, Result<bool, StoreError>>;
    /// `per_key`: giới hạn tài khoản mỗi hòm, để tính `stuck`; 0 là không giới hạn.
    fn verify_counts(&self, per_key: u32) -> BoxFuture<'_, Result<VerifyCounts, StoreError>>;
}
