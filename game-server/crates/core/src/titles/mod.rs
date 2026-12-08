//! Danh hiệu và danh vọng của nhân vật: thẻ danh hiệu (`[[arena.titles]]` của world.toml), danh hiệu đang đeo và hạn, danh vọng.
//! Luật: docs/rules/arena.md#danh-hiệu, docs/rules/arena.md#danh-vọng. Hàm thuần: giờ là tham số (ms Unix).

use serde::{Deserialize, Serialize};

use crate::common::time::DAY_MS;
use crate::data::Catalog;
use crate::model::Character;

#[cfg(test)]
mod tests;

/// Hạn dài nhất của một thẻ (kiểm dữ liệu) [project đặt].
pub const DAYS_MAX: u32 = 3650;
/// Danh vọng tối đa [project đặt]: cộng quá thì dừng ở đây (admin cũng không đặt quá).
pub const FAME_MAX: u32 = 2_000_000_000;

/// Một thẻ danh hiệu: dùng món `item` trong túi thì đeo danh hiệu `title` (mã vật phẩm danh hiệu, hình `vfx/battle/<graphic>`
/// của bảng vật phẩm client) `days` ngày. Cùng danh hiệu đang đeo thì cộng dồn hạn, khác thì thay [project đặt].
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct TitleCard {
    pub item: u32,
    pub title: u32,
    pub days: u32,
}

/// Thẻ của world.toml (`[[arena.titles]]`), cho test: 723–725 thẻ hạng 1–3 thưởng tuần 7 ngày [Mô tả game], 726 Võ sĩ Lôi
/// Đài của Cửa hàng Lôi Đài 30 ngày [Mô tả game], 737 Võ sĩ Lôi Đài 7 ngày cho hạng 4–10 thưởng tuần [project đặt].
pub fn world_cards() -> Vec<TitleCard> {
    let card = |item, title, days| TitleCard { item, title, days };
    vec![
        card(723, 723, 7),
        card(724, 724, 7),
        card(725, 725, 7),
        card(726, 726, 30),
        card(737, 726, 7),
    ]
}

/// Thẻ của món `item`, nếu có.
pub fn card(cat: &Catalog, item: u32) -> Option<TitleCard> {
    cat.arena.titles.iter().find(|c| c.item == item).copied()
}

/// Mã danh hiệu có trong cấu hình (là `title` của một thẻ): admin chỉ đặt được các mã này.
pub fn is_title(cat: &Catalog, title: u32) -> bool {
    cat.arena.titles.iter().any(|c| c.title == title)
}

/// Danh hiệu đang có tác dụng lúc `now`; 0 khi chưa có hay đã hết hạn.
pub fn active(c: &Character, now: u64) -> u32 {
    if c.title != 0 && now < c.title_until {
        c.title
    } else {
        0
    }
}

/// Số ngày còn lại (làm tròn lên) của danh hiệu đang đeo; 0 khi không có.
pub fn days_left(c: &Character, now: u64) -> u32 {
    if active(c, now) == 0 {
        return 0;
    }
    c.title_until.saturating_sub(now).div_ceil(DAY_MS) as u32
}

/// Kết quả dùng thẻ: danh hiệu trước đó (0 nếu không có hay đã hết hạn) và có phải cộng dồn hạn không.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Worn {
    pub before: u32,
    pub extended: bool,
}

/// Đeo danh hiệu của thẻ lúc `now`: cùng danh hiệu còn hạn thì hạn cộng thêm `days` ngày, không thì hạn tính từ `now`.
pub fn wear(c: &mut Character, card: TitleCard, now: u64) -> Worn {
    let before = active(c, now);
    let add = card.days as u64 * DAY_MS;
    let extended = before == card.title;
    c.title_until = if extended {
        c.title_until.saturating_add(add)
    } else {
        now.saturating_add(add)
    };
    c.title = card.title;
    Worn { before, extended }
}

/// Cộng danh vọng, dừng ở `FAME_MAX`.
pub fn add_fame(c: &mut Character, n: u32) {
    c.fame = c.fame.saturating_add(n).min(FAME_MAX);
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = std::collections::HashSet::new();
    for c in &cat.arena.titles {
        let at = format!("arena.titles item = {}", c.item);
        if cat.item(c.item).is_none() || cat.item(c.title).is_none() {
            out.push(format!(
                "{at}: vật phẩm {} hay {} không có",
                c.item, c.title
            ));
        }
        if c.title == 0 || c.title > u32::from(u16::MAX) {
            out.push(format!(
                "{at}: title {} cần 1–{} (gửi client bằng u16)",
                c.title,
                u16::MAX
            ));
        }
        if c.days == 0 || c.days > DAYS_MAX {
            out.push(format!("{at}: days cần 1–{DAYS_MAX}"));
        }
        if !seen.insert(c.item) {
            out.push(format!("{at}: trùng thẻ"));
        }
        if cat.item(c.item).is_some_and(|d| d.use_effect.is_some()) {
            out.push(format!("{at}: món đã có công dụng khác (use)"));
        }
    }
}
