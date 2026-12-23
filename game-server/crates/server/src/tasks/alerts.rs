//! Quét cảnh báo bất thường định kỳ (`crate::alerts`, docs/rules/admin.md#cảnh-báo-bất-thường): mỗi `scan_minutes` phút
//! của `[alerts]` đang chạy (đọc lại mỗi vòng, sửa ở trang Cấu hình có hiệu lực từ vòng sau). Lần đầu sau một vòng kể
//! từ lúc khởi động. Chạy trong task riêng; lỗi chỉ ghi log, không chặn game.

use crate::prelude::*;

pub(crate) async fn run(shared: Shared) {
    loop {
        let minutes = shared.cat().alerts.scan_minutes.clamp(1, 1440) as u64;
        tokio::time::sleep(Duration::from_secs(minutes * 60)).await;
        if !shared.cat().alerts.enabled {
            continue;
        }
        match crate::alerts::scan(&shared, (shared.clock)()).await {
            Ok(r) if r.created > 0 => tracing::info!(
                "cảnh báo: {} mới, {} cập nhật ({} ms)",
                r.created,
                r.updated,
                r.ms
            ),
            Ok(r) => tracing::debug!("cảnh báo: {} cập nhật ({} ms)", r.updated, r.ms),
            Err(e) => tracing::error!("cảnh báo: không quét được: {e:?}"),
        }
    }
}
