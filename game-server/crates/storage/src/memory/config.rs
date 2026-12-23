//! Phần cấu hình của `MemoryStore` (`crate::config`).

use super::MemoryStore;
use crate::config::*;
use crate::{BoxFuture, StoreError};

impl ConfigStore for MemoryStore {
    fn config_save(&self, mut v: ConfigVersion) -> BoxFuture<'_, Result<u64, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        v.id = m.config.len() as u64 + 1;
        let id = v.id;
        m.config.push(v);
        Box::pin(async move { Ok(id) })
    }

    fn config_latest(&self) -> BoxFuture<'_, Result<Vec<ConfigVersion>, StoreError>> {
        let m = self.inner.lock().unwrap();
        let mut last = std::collections::BTreeMap::new();
        for v in &m.config {
            last.insert(v.key.clone(), v.clone());
        }
        let rows: Vec<ConfigVersion> = last.into_values().collect();
        Box::pin(async move { Ok(rows) })
    }

    fn config_history<'a>(
        &'a self,
        key: &'a str,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<ConfigPage, StoreError>> {
        let m = self.inner.lock().unwrap();
        let all: Vec<&ConfigVersion> = m.config.iter().rev().filter(|v| v.key == key).collect();
        let total = all.len() as u64;
        let rows = all
            .into_iter()
            .skip(offset)
            .take(limit.min(CONFIG_HISTORY_MAX))
            .cloned()
            .collect();
        Box::pin(async move { Ok(ConfigPage { rows, total }) })
    }

    fn config_get(&self, id: u64) -> BoxFuture<'_, Result<Option<ConfigVersion>, StoreError>> {
        let found = self
            .inner
            .lock()
            .unwrap()
            .config
            .iter()
            .find(|v| v.id == id)
            .cloned();
        Box::pin(async move { Ok(found) })
    }
}
