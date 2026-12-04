//! Chợ trời: đăng bán, mua, thu hồi, gia hạn. Luật: docs/rules/market.md
//! Từ chối thì không đổi gì; server chạy trong một transaction khoá dòng nhân vật rồi dòng món.

use crate::data::{Catalog, EquipSlot};
use crate::mail::{self, Mail, MailItem, NewMail};
use crate::model::{BagItem, Character};
use crate::wallet::{self, amount_text, Currency};

mod messages;
mod search;
pub use messages::{MarketCategory, MarketError, MarketLabel, MarketNotice};
pub use search::*;

pub const LIST_FEE: u64 = 1_000;
pub const LIST_MS: u64 = 24 * 3_600_000;
/// %, trừ vào tiền người bán nhận.
pub const FEE_PERCENT: u64 = 5;
/// Xu, cho cả lần đăng.
pub const PRICE_MIN: u64 = 1_000;
pub const PRICE_MAX: u64 = 100_000_000;
pub const PAGE_SIZE: usize = 20;
/// Mục "Đang bán" (món của chính mình).
pub const MINE: u8 = 255;
pub const LISTINGS_MAX: usize = 20;
pub const CATEGORIES: [MarketCategory; 9] = [
    MarketCategory::Weapon,
    MarketCategory::Hat,
    MarketCategory::Shoes,
    MarketCategory::Armor,
    MarketCategory::Necklace,
    MarketCategory::Ring,
    MarketCategory::Other,
    MarketCategory::Gems,
    MarketCategory::Supplies,
];

/// Luật chợ gửi trong gói MarketInfo.
pub fn rules() -> MarketLabel {
    MarketLabel::Rules {
        fee: amount_text(LIST_FEE),
        hours: LIST_MS / 3_600_000,
        percent: FEE_PERCENT,
    }
}
pub const GONE: &str = "Vật phẩm không còn trên chợ";
/// Như `CommonError::FullBag`; còn là chuỗi tới khi `Done` chuyển sang `GameError`.
const FULL_BAG: &str = "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";

pub fn category_of(cat: &Catalog, item_id: u32) -> u8 {
    let Some(def) = cat.item(item_id) else {
        return 6;
    };
    if let Some(e) = &def.equip {
        return match e.slot {
            EquipSlot::Weapon => 0,
            EquipSlot::Hat => 1,
            EquipSlot::Shoes => 2,
            EquipSlot::Armor => 3,
            EquipSlot::Necklace => 4,
            EquipSlot::Ring => 5,
            EquipSlot::Pet | EquipSlot::Wing => 6,
        };
    }
    if def.stone > 0 {
        7
    } else if def.use_effect.is_some() || def.repair {
        8
    } else {
        6
    }
}

/// Làm tròn xuống.
pub fn fee(price: u64) -> u64 {
    price * FEE_PERCENT / 100
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Listing {
    pub id: u64,
    pub seller_id: i64,
    pub seller: String,
    pub category: u8,
    /// Luôn không khoá: món khoá không đăng được.
    pub item: MailItem,
    pub price: u64,
    pub listed_at: u64,
    pub expires_at: u64,
}

impl Listing {
    pub fn expired(&self, now: u64) -> bool {
        now >= self.expires_at
    }
}

/// `open` là số món người này đang bán. Trả món đã lấy.
pub fn list_item(
    cat: &Catalog,
    c: &mut Character,
    bag: &mut Vec<BagItem>,
    slot: u8,
    qty: u16,
    price: u64,
    open: usize,
) -> Result<MailItem, String> {
    if !(PRICE_MIN..=PRICE_MAX).contains(&price) {
        return Err(format!(
            "Giá bán phải từ {} tới {} Xu",
            amount_text(PRICE_MIN),
            amount_text(PRICE_MAX)
        ));
    }
    let Some(b) = bag.iter().find(|b| b.slot == slot).copied() else {
        return Err("Ô túi không có vật phẩm".into());
    };
    if qty == 0 || qty > b.qty {
        return Err("Không đủ số lượng để rao bán".into());
    }
    if b.locked || cat.item(b.item_id).is_none() {
        return Err("Vật phẩm không thể rao bán!".into());
    }
    if open >= LISTINGS_MAX {
        return Err(format!("Chỉ được rao bán tối đa {LISTINGS_MAX} vật phẩm"));
    }
    wallet::pay(c, Currency::Xu, LIST_FEE)?;
    crate::items::take_at(bag, slot, qty);
    Ok(MailItem::of_bag(&b, qty))
}

/// Trả thư gửi người bán.
pub fn buy(
    cat: &Catalog,
    buyer: i64,
    c: &mut Character,
    bag: &mut Vec<BagItem>,
    l: &Listing,
    now: u64,
) -> Result<NewMail, String> {
    if l.seller_id == buyer {
        return Err("Không thể mua vật phẩm của chính mình".into());
    }
    if l.expired(now) {
        return Err(GONE.into());
    }
    let mut next = bag.clone();
    let item = MailItem {
        locked: false,
        ..l.item
    };
    if !mail::add_items(cat, &mut next, crate::items::capacity(c), &[item]) {
        return Err(FULL_BAG.into());
    }
    wallet::pay(c, Currency::Xu, l.price)?;
    *bag = next;
    Ok(sale_mail(cat, l))
}

/// Túi (`cap` ô) không đủ chỗ thì trả thư mang món về hòm thư.
pub fn cancel(cat: &Catalog, bag: &mut Vec<BagItem>, cap: u8, l: &Listing) -> Option<NewMail> {
    if mail::add_items(cat, bag, cap, &[l.item]) {
        return None;
    }
    let name = cat.item_name(l.item.item_id);
    let mut m = NewMail::system(
        "Chợ trời: thu hồi vật phẩm",
        format!(
            "Rương đã đầy, {name} x{} thu hồi từ Chợ trời được gửi về hộp thư.",
            l.item.qty
        ),
    );
    m.items = vec![l.item];
    Some(m)
}

pub fn extend(c: &mut Character, l: &mut Listing, now: u64) -> Result<(), String> {
    if l.expired(now) {
        return Err(GONE.into());
    }
    wallet::pay(c, Currency::Xu, LIST_FEE)?;
    l.expires_at += LIST_MS;
    Ok(())
}

pub fn sale_mail(cat: &Catalog, l: &Listing) -> NewMail {
    let f = fee(l.price);
    let mut m = NewMail::system(
        "Chợ trời: đã bán vật phẩm",
        format!(
            "{} x{} đã bán được {} Xu. Phí chợ {FEE_PERCENT}%: {} Xu, thực nhận {} Xu.",
            cat.item_name(l.item.item_id),
            l.item.qty,
            amount_text(l.price),
            amount_text(f),
            amount_text(l.price - f)
        ),
    );
    m.xu = l.price - f;
    m
}

pub fn expired_mail(cat: &Catalog, l: &Listing) -> NewMail {
    let mut m = NewMail::system(
        "Chợ trời: vật phẩm hết hạn",
        format!(
            "{} x{} không bán được trong 24 giờ, vật phẩm được gửi trả về hộp thư.",
            cat.item_name(l.item.item_id),
            l.item.qty
        ),
    );
    m.items = vec![l.item];
    m
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Page {
    pub category: u8,
    pub pages: u16,
    pub page: u16,
    pub rows: Vec<Listing>,
}

impl Page {
    /// `page` từ 1, ngoài khoảng thì về trang gần nhất.
    pub fn bounds(total: usize, page: u16) -> (u16, u16, usize) {
        let pages = total.div_ceil(PAGE_SIZE).clamp(1, u16::MAX as usize) as u16;
        let page = page.clamp(1, pages);
        (pages, page, (page as usize - 1) * PAGE_SIZE)
    }
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Trade {
    pub listing: Listing,
    pub bag_before: Vec<BagItem>,
    pub bag: Vec<BagItem>,
    pub money_changed: bool,
    /// Người bán khi mua; chính mình khi thu hồi lúc túi đầy.
    pub mail: Option<(i64, Mail)>,
}

pub type Done = Result<Trade, String>;

#[cfg(test)]
mod tests;
