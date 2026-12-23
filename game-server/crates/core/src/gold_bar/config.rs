//! `[gold_bar]` của `data/world.toml`: thanh vàng. Luật: docs/rules/gold-bar.md#cấu-hình

use serde::{Deserialize, Serialize};
use strum::EnumIter;

use crate::data::Catalog;
use crate::wallet::Currency;

pub const POINTS_PER_GOLD_MAX: u32 = 1_000;
pub const CAP_MIN: u64 = 100;
pub const CAP_MAX: u64 = 1_000_000_000;
pub const AMOUNT_MAX: u64 = 1_000_000_000;

/// Kỳ của "lần đổi đầu tiên". Trong world.toml và bản sửa: `"week"`, `"month"`.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Hash, Deserialize, Serialize, EnumIter)]
#[serde(rename_all = "snake_case")]
pub enum Period {
    /// Từ 00:00 thứ Hai giờ Việt Nam (như Điểm năng động).
    #[default]
    Week,
    /// Từ 00:00 ngày 1 giờ Việt Nam.
    Month,
}

/// Thưởng của một lần đổi.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct Reward {
    /// 0 Xu, 2 Kim (như loại tiền trong gói tin).
    pub currency: u8,
    pub amount: u64,
}

impl Reward {
    pub fn currency(&self) -> Currency {
        Currency::from_u8(self.currency).unwrap_or(Currency::Xu)
    }
}

/// Sửa lúc chạy bằng khoá `gold_bar` của trang quản trị (`tuning::GOLD_BAR`); có tác dụng từ trận thắng sau.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct GoldBarRules {
    /// Điểm mỗi thỏi vàng ăn được trong trận thắng quái; 0 là thỏi vàng không cho điểm.
    pub points_per_gold: u32,
    /// Thanh đầy ở chừng này điểm: tự đổi, trừ đúng chừng này.
    pub cap: u64,
    pub period: Period,
    /// Lần đổi đầu tiên của tài khoản trong kỳ.
    pub first: Reward,
    /// Các lần đổi sau trong cùng kỳ.
    pub next: Reward,
    /// Thưởng gửi bằng thư Hệ Thống (người chơi tự nhận ở Hòm thư) hay cộng thẳng vào ví. Mặc định gửi thư (chủ game
    /// 19/12); bản sửa đã lưu chưa có ô này cũng là gửi thư.
    pub via_mail: bool,
}

impl Default for GoldBarRules {
    fn default() -> Self {
        GoldBarRules {
            points_per_gold: 2,
            cap: 10_000,
            period: Period::Week,
            first: Reward {
                currency: Currency::Kim as u8,
                amount: 10,
            },
            next: Reward {
                currency: Currency::Xu as u8,
                amount: 10_000,
            },
            via_mail: true,
        }
    }
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.gold_bar;
    if r.points_per_gold > POINTS_PER_GOLD_MAX {
        out.push(format!(
            "gold_bar: points_per_gold cần 0–{POINTS_PER_GOLD_MAX}"
        ));
    }
    if !(CAP_MIN..=CAP_MAX).contains(&r.cap) {
        out.push(format!("gold_bar: cap cần {CAP_MIN}–{CAP_MAX}"));
    }
    for (name, w) in [("first", &r.first), ("next", &r.next)] {
        if Currency::from_u8(w.currency).is_none() {
            out.push(format!(
                "gold_bar: {name}.currency {} không có, phải là {}",
                w.currency,
                Currency::CODES
            ));
        }
        if w.amount == 0 || w.amount > AMOUNT_MAX {
            out.push(format!("gold_bar: {name}.amount cần 1–{AMOUNT_MAX}"));
        }
    }
}
