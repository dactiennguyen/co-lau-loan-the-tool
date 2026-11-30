//! Sự kiện đổi được lúc server đang chạy (API quản trị `PUT /events`, docs/rules/admin.md#sự-kiện).

use std::sync::atomic::{AtomicU32, Ordering};

/// Khoảng % Xu khóa rơi hợp lệ, như `ground: xu_khoa_percent` trong world.toml.
pub const XU_KHOA_PERCENT: std::ops::RangeInclusive<u32> = 1..=1_000;

#[derive(Debug)]
pub struct Events {
    xu_khoa_percent: AtomicU32,
}

impl Events {
    pub fn new(xu_khoa_percent: u32) -> Self {
        Self {
            xu_khoa_percent: AtomicU32::new(xu_khoa_percent),
        }
    }

    pub fn xu_khoa_percent(&self) -> u32 {
        self.xu_khoa_percent.load(Ordering::Relaxed)
    }

    /// `false` khi ngoài `XU_KHOA_PERCENT`.
    pub fn set_xu_khoa_percent(&self, v: u32) -> bool {
        if !XU_KHOA_PERCENT.contains(&v) {
            return false;
        }
        self.xu_khoa_percent.store(v, Ordering::Relaxed);
        true
    }
}
