//! `[profile]` của `data/world.toml`: giá Đổi tên và Ngoại hình. Luật: docs/rules/profile.md

use serde::{Deserialize, Serialize};

use crate::data::Catalog;
use crate::wallet::Currency;

/// Giá cao nhất của mỗi việc (giá bằng Xu lớn hơn giá bằng Kim nhiều).
pub const PRICE_MAX: u32 = 1_000_000_000;

/// Sửa lúc chạy bằng khoá `profile` của trang quản trị (`tuning::PROFILE`) [project đặt].
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct ProfileRules {
    /// Tắt: không đổi tên được; menu vẫn hiện, bấm thì báo đang tắt.
    pub rename_enabled: bool,
    /// Tiền trả khi đổi tên: số của `wallet::Currency` (0 Xu, 1 Xu khóa, 2 Kim).
    pub rename_currency: u8,
    /// Giá mỗi lần đổi tên, theo `rename_currency`; 0 là miễn phí.
    pub rename_price: u32,
    /// Tắt: không đổi ngoại hình được.
    pub look_enabled: bool,
    /// Tiền trả khi đổi ngoại hình (như `rename_currency`).
    pub look_currency: u8,
    /// Giá mỗi lần đổi ngoại hình, theo `look_currency`; 0 là miễn phí.
    pub look_price: u32,
}

impl ProfileRules {
    /// Tiền trả khi đổi tên; số lạ (đã bị `problems` chặn) coi như Kim.
    pub fn rename_currency(&self) -> Currency {
        Currency::from_u8(self.rename_currency).unwrap_or(Currency::Kim)
    }

    /// Tiền trả khi đổi ngoại hình; số lạ coi như Kim.
    pub fn look_currency(&self) -> Currency {
        Currency::from_u8(self.look_currency).unwrap_or(Currency::Kim)
    }
}

impl Default for ProfileRules {
    fn default() -> Self {
        ProfileRules {
            rename_enabled: false,
            rename_currency: Currency::Kim as u8,
            rename_price: 100,
            look_enabled: false,
            look_currency: Currency::Kim as u8,
            look_price: 50,
        }
    }
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.profile;
    for (name, v) in [
        ("rename_price", r.rename_price),
        ("look_price", r.look_price),
    ] {
        if v > PRICE_MAX {
            out.push(format!("profile: {name} tối đa {PRICE_MAX}"));
        }
    }
    for (name, v) in [
        ("rename_currency", r.rename_currency),
        ("look_currency", r.look_currency),
    ] {
        if Currency::from_u8(v).is_none() {
            out.push(format!(
                "profile: {name} phải là 0 (Xu), 1 (Xu khóa) hay 2 (Kim)"
            ));
        }
    }
}
