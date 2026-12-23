//! `[pin_lock]` của `data/world.toml`: khoá đồ. Luật: docs/rules/pin-lock.md

use serde::{Deserialize, Serialize};

use crate::data::Catalog;

pub const OPEN_HOURS_MAX: u32 = 168;

/// Sửa lúc chạy bằng khoá `pin_lock` của trang quản trị (`tuning::PIN_LOCK`); có tác dụng từ lần mở khoá sau.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct PinLockRules {
    /// Nhập đúng mã thì đồ mở khoá chừng này giờ rồi tự khoá lại, với người chưa tự chọn (`PinLock::auto_minutes`).
    pub open_hours: u32,
}

impl Default for PinLockRules {
    fn default() -> Self {
        PinLockRules { open_hours: 8 }
    }
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    if !(1..=OPEN_HOURS_MAX).contains(&cat.pin_lock.open_hours) {
        out.push(format!("pin_lock: open_hours cần 1–{OPEN_HOURS_MAX}"));
    }
}
