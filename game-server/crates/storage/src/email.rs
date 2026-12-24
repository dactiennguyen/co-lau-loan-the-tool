//! Cấu hình gửi email (bảng `email_settings`, docs/rules/recover.md) và xác minh Gmail (migration 0070, docs/rules/verify.md):
//! mỗi thứ một dòng đặt trên trang quản trị, cộng dấu đã xác minh của từng tài khoản.

use game_core::recover::MailProvider;
use game_core::verify::VerifyRules;

use crate::{BoxFuture, StoreError};

/// Công tắc và key của một dịch vụ gửi thư. Không derive `Debug`: có key.
#[derive(Clone, PartialEq, Eq, Default)]
pub struct ProviderRow {
    pub enabled: bool,
    /// Key nguyên văn; rỗng: chưa đặt.
    pub api_key: String,
}

impl std::fmt::Debug for ProviderRow {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        f.debug_struct("ProviderRow")
            .field("enabled", &self.enabled)
            .field("api_key", &(!self.api_key.is_empty()).then_some("…"))
            .finish()
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Default)]
pub struct EmailSettingsRow {
    /// Công tắc chung của Quên mật khẩu.
    pub enabled: bool,
    /// Địa chỉ gửi (`core::recover::check_from`), chung cho mọi dịch vụ.
    pub sender: String,
    pub resend: ProviderRow,
    pub brevo: ProviderRow,
    pub updated_at: u64,
    pub updated_by: String,
}

impl EmailSettingsRow {
    pub fn provider(&self, p: MailProvider) -> &ProviderRow {
        match p {
            MailProvider::Resend => &self.resend,
            MailProvider::Brevo => &self.brevo,
        }
    }

    pub fn provider_mut(&mut self, p: MailProvider) -> &mut ProviderRow {
        match p {
            MailProvider::Resend => &mut self.resend,
            MailProvider::Brevo => &mut self.brevo,
        }
    }
}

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
