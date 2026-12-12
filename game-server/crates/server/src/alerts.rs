//! Quét cảnh báo bất thường (docs/rules/admin.md#cảnh-báo-bất-thường): đọc số đã gom của khoảng gần nhất
//! (`AlertStore`), tính theo `core::alerts` với ngưỡng `[alerts]` đang chạy, ghi mỗi (luật, nhân vật) một cảnh báo.
//! Task `tasks::alerts` quét định kỳ; trang quản trị gọi `scan` khi bấm Quét ngay. Một lần quét mỗi lúc.

use std::time::Instant;

use game_core::alerts::{self, AlertRule, Found};
use game_storage::StoreError;

use crate::Shared;

/// Kết quả một lần quét.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ScanReport {
    pub at: u64,
    /// Cảnh báo mới mở.
    pub created: u32,
    /// Cảnh báo đang mở được cập nhật.
    pub updated: u32,
    /// Số (luật, nhân vật) thấy theo luật.
    pub by_rule: Vec<(AlertRule, u32)>,
    /// Cảnh báo cũ đã xoá (`GAME_LOG_DAYS`).
    pub pruned: u64,
    pub ms: u64,
}

#[derive(Debug, Default)]
pub struct Scanner {
    lock: tokio::sync::Mutex<()>,
    last: std::sync::Mutex<Option<ScanReport>>,
}

impl Scanner {
    pub fn last(&self) -> Option<ScanReport> {
        self.last.lock().unwrap().clone()
    }
}

/// Quét lúc `now`. Lỗi database dừng lần quét (phần đã ghi giữ nguyên).
pub async fn scan(shared: &Shared, now: u64) -> Result<ScanReport, StoreError> {
    let _one = shared.alerts.lock.lock().await;
    let started = Instant::now();
    let r = shared.cat().alerts.clone();
    let store = &shared.store;
    let hour = alerts::HOUR_MS;
    let mut found: Vec<Found> = Vec::new();
    found.extend(alerts::money(
        &r,
        &store
            .alert_money(now.saturating_sub(24 * hour), now.saturating_sub(hour))
            .await?,
    ));
    found.extend(alerts::exp_rate(
        &r,
        &store
            .alert_exp(now.saturating_sub(r.exp_window_minutes as u64 * 60_000))
            .await?,
    ));
    found.extend(alerts::lucky(
        &r,
        &store
            .alert_rated(now.saturating_sub(r.lucky_window_hours as u64 * hour))
            .await?,
    ));
    found.extend(alerts::same_ip(
        &r,
        &store
            .alert_trades(
                now.saturating_sub(r.same_ip_window_hours as u64 * hour),
                &r.same_ip_ignore,
            )
            .await?,
    ));
    let pace = store
        .alert_pace(
            now.saturating_sub(r.fast_window_hours as u64 * hour),
            r.fast_min_actions,
            r.fast_react_ms,
            r.regular_sd_ms,
            r.auto_fast_min_actions,
            r.auto_fast_ms,
        )
        .await?;
    found.extend(alerts::fast_actions(&r, &pace));
    found.extend(alerts::auto_fast(&r, &pace));
    if r.too_early_min_moves > 0 {
        let since = now.saturating_sub(r.fast_window_hours as u64 * hour);
        let early = store.alert_early(since, r.too_early_min_moves).await?;
        found.extend(alerts::too_early(&r, &early));
    }
    if r.gap_min_battles > 0 {
        let since = now.saturating_sub(r.fast_window_hours as u64 * hour);
        let gaps = store
            .alert_gaps(since, alerts::GAP_MAX_MS, r.gap_min_battles)
            .await?;
        found.extend(alerts::gap_regular(&r, &gaps));
    }
    if r.no_device_min_battles > 0 {
        let since = now.saturating_sub(r.fast_window_hours as u64 * hour);
        let rows = store
            .alert_no_device(
                since,
                r.no_device_min_battles,
                since.saturating_sub(alerts::NO_DEVICE_LOOKBACK_MS),
            )
            .await?;
        found.extend(alerts::no_device(&r, &rows));
    }
    found.extend(alerts::move_reject(
        &r,
        &store
            .alert_rejects(now.saturating_sub(r.move_window_hours as u64 * hour))
            .await?,
    ));
    if r.nonstop_hours > 0 {
        found.extend(alerts::nonstop(
            &r,
            &store
                .alert_runs(
                    now.saturating_sub(alerts::NONSTOP_WINDOW_MS),
                    r.nonstop_gap_minutes as u64 * 60_000,
                    r.nonstop_hours as u64 * hour,
                )
                .await?,
        ));
    }
    let mut report = ScanReport {
        at: now,
        created: 0,
        updated: 0,
        by_rule: AlertRule::all().map(|k| (k, 0)).collect(),
        pruned: 0,
        ms: 0,
    };
    for f in found {
        let span = f.rule.span_ms(&r);
        if let Some(e) = report.by_rule.iter_mut().find(|(k, _)| *k == f.rule) {
            e.1 += 1;
        }
        if store.alert_record(f, now, span).await?.created {
            report.created += 1;
        } else {
            report.updated += 1;
        }
    }
    let keep = crate::history_days() * 24 * hour;
    report.pruned = store.alerts_prune(now.saturating_sub(keep)).await?;
    report.ms = started.elapsed().as_millis() as u64;
    *shared.alerts.last.lock().unwrap() = Some(report.clone());
    Ok(report)
}
