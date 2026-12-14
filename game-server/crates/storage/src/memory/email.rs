//! Cấu hình gửi email của `MemoryStore` (`crate::email`).

use super::MemoryStore;
use crate::{BoxFuture, EmailSettingsRow, EmailStore, StoreError};

impl EmailStore for MemoryStore {
    fn email_settings(&self) -> BoxFuture<'_, Result<Option<EmailSettingsRow>, StoreError>> {
        let row = self.email.lock().unwrap().clone();
        Box::pin(async move { Ok(row) })
    }

    fn email_settings_set(&self, row: EmailSettingsRow) -> BoxFuture<'_, Result<(), StoreError>> {
        *self.email.lock().unwrap() = Some(row);
        Box::pin(async move { Ok(()) })
    }
}
