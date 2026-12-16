//! Chợ trời: đăng bán, mua, thu hồi, gia hạn. Luật: docs/rules/market.md
//! Từ chối thì không đổi gì; server chạy trong một transaction khoá dòng nhân vật rồi dòng món.

use crate::action::{CommonError, GameError, Translate};
use crate::data::{Catalog, EquipSlot};
use crate::mail::{self, Mail, MailItem, MailText, NewMail};
use crate::model::{BagItem, Character};
use crate::wallet::{self, amount_text, Currency};

mod config;
mod messages;
mod search;
pub use config::{problems, warnings, MarketRules, FEE_PERCENT_MAX, HOURS_MAX, HOUR_MS};
pub use messages::{MarketCategory, MarketError, MarketLabel, MarketMail, MarketNotice};
pub use search::*;

// Phí, thời gian bán, phí chợ, khoảng giá, số món tối đa: `[market]` của world.toml (`cat.market`, `config.rs`).
pub const PAGE_SIZE: usize = 20;
/// Mục "Đang bán" (món của chính mình).
pub const MINE: u8 = 255;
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

/// Tiền dùng được để rao bán: Xu (như game gốc) và Ken (khác game gốc, chủ game chọn 13/12). Mã trong gói tin, database
/// là `Currency as u8` (0 Xu, 2 Ken).
pub fn sellable(cur: Currency) -> bool {
    matches!(cur, Currency::Xu | Currency::Luong)
}

/// Luật chợ gửi trong gói MarketInfo.
pub fn rules(r: &MarketRules) -> MarketLabel {
    MarketLabel::Rules {
        fee: amount_text(r.list_fee),
        hours: r.list_hours as u64,
        percent: r.fee_percent as u64,
    }
}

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
            EquipSlot::Pet | EquipSlot::Wing | EquipSlot::Costume => 6,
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

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Listing {
    pub id: u64,
    pub seller_id: i64,
    pub seller: String,
    pub category: u8,
    /// Luôn không khoá: món khoá không đăng được.
    pub item: MailItem,
    pub price: u64,
    /// Tiền của giá: Xu hay Ken (`sellable`); người mua trả, người bán nhận bằng tiền này.
    pub currency: Currency,
    pub listed_at: u64,
    pub expires_at: u64,
}

impl Listing {
    pub fn expired(&self, now: u64) -> bool {
        now >= self.expires_at
    }
}

/// `open` là số món người này đang bán; `price` là giá cả lần đăng bằng `currency`. Phí đăng bán luôn là Xu. Trả món
/// đã lấy.
#[allow(clippy::too_many_arguments)]
pub fn list_item(
    cat: &Catalog,
    c: &mut Character,
    bag: &mut Vec<BagItem>,
    slot: u8,
    qty: u16,
    price: u64,
    currency: Currency,
    open: usize,
) -> Result<MailItem, GameError> {
    let r = &cat.market;
    if !sellable(currency) {
        return Err(MarketError::NoCurrency.into());
    }
    if currency == Currency::Luong && !r.luong_enabled {
        return Err(MarketError::LuongOff.into());
    }
    let (min, max) = r.price_range(currency);
    if !(min..=max).contains(&price) {
        return Err(MarketError::BadPrice {
            min: amount_text(min),
            max: amount_text(max),
            currency,
        }
        .into());
    }
    let Some(b) = bag.iter().find(|b| b.slot == slot).copied() else {
        return Err(MarketError::NoBagItem.into());
    };
    if qty == 0 || qty > b.qty {
        return Err(MarketError::NotEnoughQty.into());
    }
    if b.locked || cat.item(b.item_id).is_none() {
        return Err(MarketError::NotListable.into());
    }
    if open >= r.listings_max as usize {
        return Err(MarketError::TooManyListings {
            max: r.listings_max as usize,
        }
        .into());
    }
    wallet::pay(c, Currency::Xu, r.list_fee)?;
    crate::items::take_at(bag, slot, qty);
    Ok(MailItem::of_bag(&b, qty))
}

/// Trả thư gửi người bán; `text` dịch chữ của thư.
pub fn buy(
    cat: &Catalog,
    buyer: i64,
    c: &mut Character,
    bag: &mut Vec<BagItem>,
    l: &Listing,
    now: u64,
    text: Translate,
) -> Result<NewMail, GameError> {
    if l.seller_id == buyer {
        return Err(MarketError::OwnListing.into());
    }
    if l.expired(now) {
        return Err(MarketError::Gone.into());
    }
    let mut next = bag.clone();
    let item = MailItem {
        locked: false,
        ..l.item
    };
    if !mail::add_items(cat, &mut next, crate::items::capacity(c), &[item]) {
        return Err(CommonError::FullBag.into());
    }
    wallet::pay(c, l.currency, l.price)?;
    *bag = next;
    Ok(sale_mail(cat, l, text))
}

/// Thư Hệ Thống của Chợ trời: người gửi, tiêu đề, nội dung dịch bằng `text`.
fn system_mail(text: Translate, title: MarketMail, body: MarketMail) -> NewMail {
    NewMail::system(text(&MailText::Sender), text(&title), text(&body))
}

/// Túi (`cap` ô) không đủ chỗ thì trả thư mang món về hòm thư.
pub fn cancel(
    cat: &Catalog,
    bag: &mut Vec<BagItem>,
    cap: u8,
    l: &Listing,
    text: Translate,
) -> Option<NewMail> {
    if mail::add_items(cat, bag, cap, &[l.item]) {
        return None;
    }
    let body = MarketMail::CancelBody {
        item: cat.item_name(l.item.item_id),
        qty: l.item.qty,
    };
    let mut m = system_mail(text, MarketMail::CancelTitle, body);
    m.items = vec![l.item];
    Some(m)
}

/// Cộng `list_hours` của luật đang chạy vào hạn cũ.
pub fn extend(
    r: &MarketRules,
    c: &mut Character,
    l: &mut Listing,
    now: u64,
) -> Result<(), GameError> {
    if l.expired(now) {
        return Err(MarketError::Gone.into());
    }
    wallet::pay(c, Currency::Xu, r.list_fee)?;
    l.expires_at = l.expires_at.saturating_add(r.list_ms());
    Ok(())
}

/// Phí chợ theo `fee_percent` (tin Ken: `luong_fee_percent`) đang chạy lúc bán được (không phải lúc đăng); tiền về thư
/// bằng tiền của tin.
pub fn sale_mail(cat: &Catalog, l: &Listing, text: Translate) -> NewMail {
    let cur = l.currency;
    let f = cat.market.fee(cur, l.price);
    let net = l.price - f;
    let body = MarketMail::SoldBody {
        item: cat.item_name(l.item.item_id),
        qty: l.item.qty,
        price: amount_text(l.price),
        percent: cat.market.fee_percent_of(cur) as u64,
        fee: amount_text(f),
        net: amount_text(net),
        currency: cur,
    };
    let mut m = system_mail(text, MarketMail::SoldTitle, body);
    match cur {
        Currency::Luong => m.luong = net,
        Currency::Xu | Currency::XuKhoa => m.xu = net,
    }
    m
}

pub fn expired_mail(cat: &Catalog, l: &Listing, text: Translate) -> NewMail {
    let body = MarketMail::ExpiredBody {
        item: cat.item_name(l.item.item_id),
        qty: l.item.qty,
    };
    let mut m = system_mail(text, MarketMail::ExpiredTitle, body);
    m.items = vec![l.item];
    m
}

/// Thư trả món khi quản trị viên gỡ tin.
pub fn removed_mail(cat: &Catalog, l: &Listing, text: Translate) -> NewMail {
    let body = MarketMail::RemovedBody {
        item: cat.item_name(l.item.item_id),
        qty: l.item.qty,
    };
    let mut m = system_mail(text, MarketMail::RemovedTitle, body);
    m.items = vec![l.item];
    m.key = Some(format!("market-remove:{}", l.id));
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

/// Kết quả một lần đăng, mua, thu hồi, gia hạn; `Err`: lời từ chối (không đổi gì).
pub type Done = Result<Trade, GameError>;

#[cfg(test)]
mod tests;
