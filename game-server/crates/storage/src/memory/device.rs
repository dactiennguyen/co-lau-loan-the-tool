//! Kiểm tra thiết bị của `MemoryStore` (`crate::device`); khoá riêng, không giữ cùng khoá khác.

use game_core::device::{DeviceRecord, DeviceReport};

use super::MemoryStore;
use crate::{BoxFuture, DeviceStore, StoreError};

impl DeviceStore for MemoryStore {
    fn device_save<'a>(
        &'a self,
        character_id: i64,
        report: &'a DeviceReport,
        now: u64,
    ) -> BoxFuture<'a, Result<DeviceRecord, StoreError>> {
        let mut all = self.devices.lock().unwrap();
        let rec = match all.get(&character_id) {
            Some(old) => DeviceRecord {
                character_id,
                report: report.clone(),
                first_at: old.first_at,
                at: now,
                reports: old.reports.saturating_add(1),
            },
            None => DeviceRecord {
                character_id,
                report: report.clone(),
                first_at: now,
                at: now,
                reports: 1,
            },
        };
        all.insert(character_id, rec.clone());
        Box::pin(async move { Ok(rec) })
    }

    fn device_report(
        &self,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Option<DeviceRecord>, StoreError>> {
        let found = self.devices.lock().unwrap().get(&character_id).cloned();
        Box::pin(async move { Ok(found) })
    }
}
