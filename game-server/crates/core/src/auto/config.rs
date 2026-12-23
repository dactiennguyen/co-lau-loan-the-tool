//! `[auto]` của `data/world.toml`: giờ tự động đánh quái. Luật: docs/rules/auto.md#cấu-hình

use serde::{Deserialize, Serialize};

use crate::data::Catalog;

const LEVEL_MAX: u16 = 1_000;
const FREE_MAX: u32 = 24 * 60;

#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct AutoRules {
    /// Cấp mở tự động (`sqg.g` của `s2c/1276`; gói bắt được: 10).
    pub level: u16,
    /// Phút miễn phí mỗi ngày (giờ Việt Nam), đặt lại lúc 0:00; 0 là không có (cửa sổ hiện "Mua thêm giờ: …").
    /// [project đặt] game gốc gửi số này trong `s2c/1276`; gói bắt được (nick còn 0 giờ) là 0.
    pub free_minutes: u32,
    /// Không tính giờ: bắt đầu không bao giờ hết giờ, server không tự dừng vì giờ, giờ không bị trừ (Bùa vẫn cộng, để dành khi
    /// tắt lại). AutoStatus gửi còn lại = `UNLIMITED_LEFT_MS`. [project đặt]
    pub unlimited: bool,
}

impl Default for AutoRules {
    fn default() -> Self {
        AutoRules {
            level: crate::auto::LEVEL,
            free_minutes: 0,
            unlimited: false,
        }
    }
}

impl AutoRules {
    pub fn free_ms(&self) -> u64 {
        self.free_minutes as u64 * 60_000
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.auto;
    if r.level == 0 || r.level > LEVEL_MAX {
        out.push(format!("auto: level cần 1–{LEVEL_MAX}"));
    }
    if r.free_minutes > FREE_MAX {
        out.push(format!("auto: free_minutes tối đa {FREE_MAX}"));
    }
}
