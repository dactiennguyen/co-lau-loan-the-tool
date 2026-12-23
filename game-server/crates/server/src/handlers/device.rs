//! Kiểm tra thiết bị (`docs/rules/device.md`): mời client kiểm lúc vào game (DeviceCheck), nhận DeviceReport, lưu bản mới
//! nhất, ghi cảnh báo `device_tamper` / `device_rooted` và nhắc người chơi một lần mỗi phiên khi có công cụ can thiệp.
//! Báo cáo đầu tiên của phiên còn ghi máy (tên máy, hệ điều hành, mã máy đã băm) vào dòng đăng nhập, kể cả khi công tắc
//! kiểm tắt (client khi đó chỉ gửi thông tin máy). Chỉ báo, không kick, không khoá tài khoản.

use game_core::device::{self, DeviceNotice};
use game_storage::{LoginDevice, LoginUpdate};

use crate::packets::device::{check_body, read_report};
use crate::prelude::*;

/// Lúc vào game, ngay sau Durability: mời client kiểm, hay báo không kiểm khi `[alerts] device_checks = false` (công tắc
/// từ xa; client vẫn gửi một báo cáo chỉ có thông tin máy). Client cũ bỏ qua gói này. Phiên mới bắt đầu giới hạn lại.
pub(crate) async fn invite<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
) -> SessionResult {
    conn.device = device::Guard::default();
    conn.device_id = super::pin_lock::unknown_device();
    let on = shared.cat().alerts.device_checks;
    send(w, s2c::DEVICE_CHECK, &check_body(on, device::RECHECK_SECS)).await
}

/// DeviceReport. Sai bố cục là gói sai (client đúng không gửi thế); gửi dày quá thì bỏ, không trả lời. Lỗi database chỉ
/// ghi log, không đóng kết nối: đây là gói theo dõi, người chơi không làm gì sai.
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let Some(report) = read_report(payload) else {
        return bad_layout(w, "DeviceReport").await;
    };
    let Some(id) = conn.character_id else {
        return Ok(());
    };
    let now = (shared.clock)();
    if conn.device.identify() {
        let unknown = std::mem::replace(&mut conn.device_id, report.device_id.clone());
        if let Some(session) = conn.login_session {
            shared.history.login_update(LoginUpdate::Device {
                session,
                device: LoginDevice {
                    platform: report.platform,
                    model: report.model.clone(),
                    os: report.os.clone(),
                    id: report.device_id.clone(),
                },
            });
        }
        super::pin_lock::device_known(w, shared, conn, &unknown).await?;
    }
    // Công tắc tắt (từ đầu, hay giữa phiên khi client đang kiểm lại), hay báo cáo chỉ có thông tin máy: không lưu kết quả
    // kiểm, không cảnh báo.
    if !shared.cat().alerts.device_checks || !report.scanned() {
        return Ok(());
    }
    if !conn.device.admit(now) {
        return Ok(());
    }
    if let Err(e) = shared.store.device_save(id, &report, now).await {
        tracing::error!("[{peer}] lỗi database (DeviceReport): {e:?}");
        return Ok(());
    }
    let verdict = conn.device.judge(id, &report, now);
    for found in verdict.alerts {
        let rule = found.rule;
        tracing::info!(
            "[{peer}] thiết bị nhân vật {id}: {} {:?}",
            rule.code(),
            report.evidence
        );
        if let Err(e) = shared
            .store
            .alert_record(found, now, device::ALERT_SPAN_MS)
            .await
        {
            tracing::error!("[{peer}] lỗi database (cảnh báo {}): {e:?}", rule.code());
            conn.device.alert_failed(&report, rule);
        }
    }
    if verdict.warn {
        notice_with(w, &DeviceNotice::Tampered).await?;
    }
    Ok(())
}
