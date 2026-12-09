//! Kiểm tra thiết bị (migration 0063, docs/rules/device.md): bản báo cáo mới nhất của mỗi nhân vật. Luật, giới hạn:
//! `core::device`.

use game_core::device::{DeviceRecord, DeviceReport};

use crate::{BoxFuture, StoreError};

pub trait DeviceStore: Send + Sync {
    /// Ghi báo cáo `report` của nhân vật lúc `now`: thay bản trước (giữ lúc đầu tiên, cộng số báo cáo). Trả bản đã lưu.
    fn device_save<'a>(
        &'a self,
        character_id: i64,
        report: &'a DeviceReport,
        now: u64,
    ) -> BoxFuture<'a, Result<DeviceRecord, StoreError>>;
    /// Bản mới nhất; `None` khi chưa có (client cũ, chưa vào game từ bản này).
    fn device_report(
        &self,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Option<DeviceRecord>, StoreError>>;
}
