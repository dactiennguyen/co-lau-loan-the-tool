//! Bảng `[welfare]` của `data/world.toml` và chỗ sai của bảng. Luật: docs/rules/welfare.md#cấu-hình

use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use super::GiftPart;
use crate::action::List;
use crate::data::{Catalog, ID_MAX, REWARD_ITEMS_MAX, XU_MAX};

/// Mọi món vào túi đã khoá giao dịch.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct Gift {
    pub xu_khoa: u64,
    /// `[mã vật phẩm, số lượng]` khoá giao dịch, `[mã, số lượng, false]` không khoá (`items::RewardItem`).
    pub items: Vec<crate::items::RewardItem>,
}

impl Gift {
    pub fn is_empty(&self) -> bool {
        self.xu_khoa == 0 && self.items.is_empty()
    }

    /// "1.500 Xu khóa", "1 Đá cấp 6, 5 Hoàn Linh Dược": số và tên (tên tiền `names.currency.*`, tên món của world.toml),
    /// là tham số `gift` của `WelfareNotice`.
    pub fn text(&self, cat: &Catalog) -> List<GiftPart> {
        use crate::wallet::{amount_text, Currency};
        let money = (self.xu_khoa > 0).then(|| GiftPart::Money {
            amount: amount_text(self.xu_khoa),
            currency: Currency::XuKhoa,
        });
        money
            .into_iter()
            .chain(
                self.items
                    .iter()
                    .map(
                        |&crate::items::RewardItem { item: id, qty, .. }| GiftPart::Item {
                            qty,
                            item: cat.item_name(id),
                        },
                    ),
            )
            .collect::<Vec<_>>()
            .into()
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct Milestone {
    /// Mã của game gốc; 0 dành cho "mọi mốc" trong gói WelfareClaim.
    pub id: u32,
    /// Số ngày đã điểm danh trong tháng, cấp, hay số phút online hôm nay (theo phần).
    pub need: u32,
    pub gift: Gift,
}

#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct WelfareRules {
    /// Quà ngày của Điểm danh tháng theo chỉ số; mỗi lần điểm danh bốc đều một món. Rỗng: không điểm danh được.
    pub day: Vec<Gift>,
    /// Mốc tháng: `need` là số ngày đã điểm danh trong tháng.
    pub month: Vec<Milestone>,
    /// Quà thăng cấp: `need` là cấp.
    pub level: Vec<Milestone>,
    /// Quà online: `need` là số phút online hôm nay.
    pub online: Vec<Milestone>,
}

impl WelfareRules {
    pub fn enabled(&self) -> bool {
        !(self.day.is_empty()
            && self.month.is_empty()
            && self.level.is_empty()
            && self.online.is_empty())
    }
}

/// Mốc cao nhất của mỗi phần: tháng dài nhất, cả ngày.
const MONTH_DAYS_MAX: u32 = 31;
const DAY_MINUTES: u32 = 24 * 60;
/// Số mốc mỗi phần và số quà ngày nằm trong `u8` của gói WelfareInfo.
const ROWS_MAX: usize = u8::MAX as usize;

fn gift_problems(cat: &Catalog, at: &str, g: &Gift, out: &mut Vec<String>) {
    if g.is_empty() {
        out.push(format!("{at}: quà rỗng"));
    }
    if g.xu_khoa > XU_MAX {
        out.push(format!("{at}: xu_khoa quá lớn (tối đa {XU_MAX})"));
    }
    if g.items.len() > REWARD_ITEMS_MAX {
        out.push(format!("{at}: tối đa {REWARD_ITEMS_MAX} món"));
    }
    for &crate::items::RewardItem { item: id, qty, .. } in &g.items {
        if cat.item(id).is_none() {
            out.push(format!("{at}: vật phẩm {id} không có"));
        }
        if qty == 0 {
            out.push(format!("{at}: số lượng vật phẩm {id} phải lớn hơn 0"));
        }
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.welfare;
    if r.day.len() > ROWS_MAX {
        out.push(format!("welfare: tối đa {ROWS_MAX} quà ngày"));
    }
    for (i, g) in r.day.iter().enumerate() {
        gift_problems(cat, &format!("welfare: quà ngày {i}"), g, out);
    }
    let mut seen = HashSet::new();
    let parts = [
        ("month", &r.month, MONTH_DAYS_MAX),
        ("level", &r.level, cat.max_level() as u32),
        ("online", &r.online, DAY_MINUTES),
    ];
    for (name, rows, top) in parts {
        if rows.len() > ROWS_MAX {
            out.push(format!("welfare.{name}: tối đa {ROWS_MAX} mốc"));
        }
        if rows.windows(2).any(|w| w[0].need >= w[1].need) {
            out.push(format!("welfare.{name}: need phải tăng dần, không trùng"));
        }
        for m in rows {
            let at = format!("welfare.{name} {}", m.id);
            if m.id == 0 || m.id > ID_MAX {
                out.push(format!("{at}: mã phải từ 1 tới {ID_MAX}"));
            }
            if !seen.insert(m.id) {
                out.push(format!(
                    "{at}: mã bị trùng (mã mốc không trùng giữa các phần)"
                ));
            }
            if m.need == 0 || m.need > top {
                out.push(format!("{at}: need phải từ 1 tới {top}"));
            }
            gift_problems(cat, &at, &m.gift, out);
        }
    }
}
