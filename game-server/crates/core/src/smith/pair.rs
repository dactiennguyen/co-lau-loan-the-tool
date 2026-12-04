//! Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục: hai cửa sổ 2 ô của Pháp sư → Chế tạo (game gốc `s2c/99` "abcd1005",
//! "abcd1008", đo CR1). Luật: docs/rules/smith.md#đổi-hệ-trang-bị và #ghép-nhẫn-luyện-ngục.
//!
//! Lời cửa sổ lúc trống và các số (Linh Châu theo bậc, 50%, miễn phí, 2 nhẫn cùng tầng còn nguyên độ bền, thất bại mất 1
//! nhẫn và nhẫn khoá mất trước) đo CR1. Còn lại là **project đặt** vì CR1 chưa làm thật lần nào: hệ mới theo loại Linh
//! Châu, Đổi hệ 100% không tốn Xu, giữ cấp + và chỉ số, Linh Châu khoá thì món khoá, nhẫn ra đầy độ bền và khoá khi có
//! nhẫn khoá, tầng cuối không ghép tiếp, mọi lời từ chối và kết quả.

use super::{at_smith, finish, gear_at, plus_name, received, Done, Quote, NOT_SUITABLE};
use crate::action::Outcome;
use crate::data::Catalog;
use crate::items::{self, Grant};
use crate::model::{BagItem, Player};
use crate::wallet::Currency;

/// Lời cửa sổ Đổi hệ lúc trống [Đo CR1].
pub const REELEMENT_PROMPT: &str =
    "Đổi hệ: 1 trang bị và Linh Châu\nBậc 1, 21: 1 viên · bậc 51: 3 viên · bậc 101: 10 viên";
/// Ô của hai cửa sổ [Đo CR1: `s2c/99` n = 2].
pub const PAIR_SLOTS: usize = 2;

/// Tên hệ cho lời của Pháp sư; món không hệ là "không hệ" (chuyển vào i18n khi chuyển nghiệp vụ smith).
fn element_name(cat: &Catalog, e: u8) -> &str {
    cat.element_name(e).unwrap_or("không hệ")
}

/// Lời cửa sổ Ghép Nhẫn Luyện Ngục với `n` nhẫn đã đặt (`n` = 0 là lời lúc trống [Đo CR1]).
pub fn ring_prompt(rate: u8, n: usize) -> String {
    format!(
        "Ghép Nhẫn Luyện Ngục: {rate}% thành công, miễn phí\nNhẫn: {n}/2\nĐặt 2 nhẫn cùng tầng còn nguyên độ bền, ghép lên \
         tầng kế tiếp\nThất bại mất 1 nhẫn (nhẫn khoá giao dịch mất trước)"
    )
}

/// Ô túi của các món đặt vào cửa sổ: 1–2 ô khác nhau.
fn placed(p: &Player, slots: &[u8]) -> Result<Vec<BagItem>, ()> {
    if slots.is_empty() || slots.len() > PAIR_SLOTS || (slots.len() == 2 && slots[0] == slots[1]) {
        return Err(());
    }
    slots
        .iter()
        .map(|&s| items::at(&p.bag, s).ok_or(()))
        .collect()
}

/// Số Linh Châu cần cho món cấp `level`.
pub fn reelement_need(cat: &Catalog, level: u16) -> u16 {
    cat.smith
        .reelement
        .iter()
        .rev()
        .find(|c| c.min_level <= level)
        .map_or(1, |c| c.stones)
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ReelementPlan {
    pub gear: BagItem,
    pub stone: BagItem,
    pub need: u16,
    pub element: u8,
}

/// Trang bị đổi hệ được: như Nâng cấp (không cánh, thú cưng) và không phải món chỉ số cố định (Luyện Ngục, Băng Kiếm).
fn reelement_gear(cat: &Catalog, p: &Player, b: &BagItem) -> bool {
    gear_at(cat, p, b.slot).is_ok_and(|(_, d)| d.equip.as_ref().is_some_and(|e| !e.fixed))
}

pub fn plan_reelement(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<ReelementPlan, String> {
    at_smith(cat, p)?;
    let placed = placed(p, slots).map_err(|_| REELEMENT_PROMPT.to_string())?;
    let mut gear = None;
    let mut stone = None;
    for b in placed {
        if let Some(l) = cat.smith.linh_chau.iter().find(|l| l.item == b.item_id) {
            if stone.replace((b, l.element)).is_some() {
                return Err(REELEMENT_PROMPT.into());
            }
        } else if reelement_gear(cat, p, &b) {
            if gear.replace(b).is_some() {
                return Err(REELEMENT_PROMPT.into());
            }
        } else {
            return Err(NOT_SUITABLE.into());
        }
    }
    let Some(gear) = gear else {
        return Err(REELEMENT_PROMPT.into());
    };
    let level = cat
        .item(gear.item_id)
        .and_then(|d| d.equip.as_ref())
        .map_or(0, |e| e.level);
    let need = reelement_need(cat, level);
    let name = plus_name(cat, gear.item_id, gear.plus);
    let Some((stone, element)) = stone else {
        return Err(format!(
            "Đổi hệ: {name} (hệ {})\nCần {need} Linh Châu",
            element_name(cat, gear.element)
        ));
    };
    if element == gear.element {
        return Err(format!("{name} đã là hệ {}", element_name(cat, element)));
    }
    if stone.qty < need {
        return Err(format!(
            "Cần {need} {} (đang có {})",
            cat.item_name(stone.item_id),
            stone.qty
        ));
    }
    Ok(ReelementPlan {
        gear,
        stone,
        need,
        element,
    })
}

fn reelement_grant(plan: &ReelementPlan) -> Grant {
    let g = &plan.gear;
    Grant {
        locked: g.locked || plan.stone.locked,
        plus: g.plus,
        element: plan.element,
        quality: g.quality,
        roll: g.roll,
        ..Grant::new(g.item_id, 1)
    }
}

pub fn quote_reelement(cat: &Catalog, p: &Player, slots: &[u8]) -> Quote {
    let plan = match plan_reelement(cat, p, slots) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let mut text = format!(
        "Đổi hệ: {} (hệ {} → {})\n{}: {}/{}\nTỉ lệ thành công: 100%",
        plus_name(cat, plan.gear.item_id, plan.gear.plus),
        element_name(cat, plan.gear.element),
        element_name(cat, plan.element),
        cat.item_name(plan.stone.item_id),
        plan.stone.qty,
        plan.need,
    );
    if plan.stone.locked && !plan.gear.locked {
        text += "\nDùng Linh Châu khoá thì trang bị khoá giao dịch";
    }
    let q = Quote {
        ready: false,
        text,
        rate: 100,
        fee: 0,
        fee_currency: Currency::XuKhoa,
        luong: 0,
        preview: vec![reelement_grant(&plan)],
    };
    finish(q, p, Ok(()))
}

pub fn reelement(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    out: &mut Outcome,
) -> Result<Done, String> {
    let plan = plan_reelement(cat, p, slots)?;
    let before = p.bag.clone();
    items::take_at(&mut p.bag, plan.stone.slot, plan.need).ok_or(NOT_SUITABLE)?;
    let g = reelement_grant(&plan);
    let b = p
        .bag
        .iter_mut()
        .find(|b| b.slot == plan.gear.slot)
        .ok_or(NOT_SUITABLE)?;
    b.element = g.element;
    b.locked = g.locked;
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: format!(
            "Đổi hệ thành công! {} thành hệ {}",
            plus_name(cat, plan.gear.item_id, plan.gear.plus),
            element_name(cat, plan.element)
        ),
        items: received(&before, &p.bag),
    })
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct RingPlan {
    pub rings: [BagItem; 2],
    pub next: u32,
    /// Nhẫn mất khi thất bại: nhẫn khoá trước [Đo CR1 lời].
    pub lose: u8,
}

fn tier_of(cat: &Catalog, item: u32) -> Option<usize> {
    cat.smith.ring_tiers.iter().position(|&r| r == item)
}

pub fn plan_ring(cat: &Catalog, p: &Player, slots: &[u8]) -> Result<RingPlan, String> {
    at_smith(cat, p)?;
    let rate = cat.smith.ring_rate;
    let rings = placed(p, slots).map_err(|_| ring_prompt(rate, 0))?;
    if rings.iter().any(|b| tier_of(cat, b.item_id).is_none()) {
        return Err(NOT_SUITABLE.into());
    }
    let [a, b] = rings[..] else {
        return Err(ring_prompt(rate, rings.len()));
    };
    if a.item_id != b.item_id {
        return Err("Cần 2 nhẫn cùng tầng".into());
    }
    if let Some(worn) = [a, b]
        .iter()
        .find(|r| r.durability < cat.max_durability(r.item_id))
    {
        return Err(format!(
            "{} chưa còn nguyên độ bền",
            cat.item_name(worn.item_id)
        ));
    }
    let tier = tier_of(cat, a.item_id).unwrap_or(0);
    let Some(&next) = cat.smith.ring_tiers.get(tier + 1) else {
        return Err(format!("{} là tầng cao nhất", cat.item_name(a.item_id)));
    };
    let lose = if b.locked && !a.locked {
        b.slot
    } else {
        a.slot
    };
    Ok(RingPlan {
        rings: [a, b],
        next,
        lose,
    })
}

fn ring_grant(plan: &RingPlan) -> Grant {
    Grant {
        locked: plan.rings.iter().any(|r| r.locked),
        ..Grant::new(plan.next, 1)
    }
}

pub fn quote_ring(cat: &Catalog, p: &Player, slots: &[u8]) -> Quote {
    let plan = match plan_ring(cat, p, slots) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let rate = cat.smith.ring_rate;
    let mut text = format!(
        "{}\nThành công: {}",
        ring_prompt(rate, 2),
        cat.item_name(plan.next)
    );
    if plan.rings.iter().any(|r| r.locked) {
        text += " (khoá giao dịch)";
    }
    let q = Quote {
        ready: false,
        text,
        rate: rate as u32,
        fee: 0,
        fee_currency: Currency::XuKhoa,
        luong: 0,
        preview: vec![ring_grant(&plan)],
    };
    finish(q, p, Ok(()))
}

/// `dice` 0..100: thành công khi nhỏ hơn `ring_rate`. Thành công mất cả 2 nhẫn và nhận nhẫn tầng kế (đầy độ bền); thất
/// bại mất 1 nhẫn (khoá trước), nhẫn kia còn.
pub fn ring_merge(
    cat: &Catalog,
    p: &mut Player,
    slots: &[u8],
    dice: u32,
    out: &mut Outcome,
) -> Result<Done, String> {
    let plan = plan_ring(cat, p, slots)?;
    let before = p.bag.clone();
    let ok = dice < cat.smith.ring_rate as u32;
    let name = cat.item_name(plan.rings[0].item_id);
    let text = if ok {
        for r in &plan.rings {
            items::take_at(&mut p.bag, r.slot, 1).ok_or(NOT_SUITABLE)?;
        }
        if !items::give(cat, p, &[ring_grant(&plan)]) {
            return Err(super::BAG_NO_ROOM.into());
        }
        format!("Ghép thành công! Nhận được {}", cat.item_name(plan.next))
    } else {
        items::take_at(&mut p.bag, plan.lose, 1).ok_or(NOT_SUITABLE)?;
        format!("Ghép thất bại, mất 1 {name}")
    };
    out.bag_changed = true;
    Ok(Done {
        success: ok,
        text,
        items: received(&before, &p.bag),
    })
}
