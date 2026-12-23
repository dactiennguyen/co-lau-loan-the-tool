//! Bản sửa cấu hình của quản trị viên (migration 0019, `docs/rules/admin.md#cấu-hình`). Bản đang chạy của mỗi `key`
//! là dòng mới nhất; `value` `None` là về mặc định.

use crate::{BoxFuture, StoreError};

/// Một lần lưu. `value` là JSON dạng chữ (cột JSONB).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ConfigVersion {
    pub id: u64,
    pub key: String,
    pub value: Option<String>,
    pub at: u64,
    pub actor: String,
    pub note: Option<String>,
    /// SHA-256 (hex) của JSON chuẩn mục này trong `world.toml` lúc lưu (migration 0041). `None`: dòng "về mặc định",
    /// dòng không thuộc `world.toml` (sự kiện), hay dòng lưu trước khi có cột này (không biết gốc).
    pub base_hash: Option<String>,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ConfigPage {
    pub rows: Vec<ConfigVersion>,
    pub total: u64,
}

/// Tối đa số dòng lịch sử một lần đọc.
pub const CONFIG_HISTORY_MAX: usize = 100;

pub trait ConfigStore: Send + Sync {
    /// Lưu một dòng (`id` bỏ qua); trả mã dòng mới.
    fn config_save(&self, v: ConfigVersion) -> BoxFuture<'_, Result<u64, StoreError>>;
    /// Dòng mới nhất của mỗi `key`, theo `key`.
    fn config_latest(&self) -> BoxFuture<'_, Result<Vec<ConfigVersion>, StoreError>>;
    /// Các dòng của `key`, mới nhất trước; bỏ `offset`, tối đa `limit` (≤ `CONFIG_HISTORY_MAX`).
    fn config_history<'a>(
        &'a self,
        key: &'a str,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<ConfigPage, StoreError>>;
    fn config_get(&self, id: u64) -> BoxFuture<'_, Result<Option<ConfigVersion>, StoreError>>;
}
