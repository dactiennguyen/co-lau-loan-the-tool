//! Hòm thư: thư của Hệ Thống mang tiền và vật phẩm, thư người chơi gửi nhau (`send`); nhận một thư, nhận hết,
//! xoá. Luật: docs/rules/mail.md
//! `claim` chạy trong một transaction khoá dòng nhân vật và các dòng thư: một thư không bao giờ nhận hai lần.

use crate::action::GameError;
use crate::data::Catalog;
use crate::items::{self, Grant};
use crate::model::{BagItem, Character};
use crate::wallet::{self, Currency};

pub mod level;
mod messages;
pub mod send;

pub use messages::{MailError, MailNotice, MailText};

pub const LIST_MAX: usize = 50;

/// Kết quả xoá một thư.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Delete {
    Deleted,
    NotFound,
    /// Còn quà nhận được (`Mail::claimable`): không xoá.
    HasGift,
}
/// Để mỗi gói nằm gọn trong một khung 64 KB; dài hơn thì cắt.
pub const TITLE_MAX: usize = 100;
pub const BODY_MAX: usize = 1000;
pub const SENDER_MAX: usize = 50;
pub const ITEMS_MAX: usize = 20;

#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct MailItem {
    pub item_id: u32,
    pub qty: u16,
    /// Giữ nguyên khi đi qua thư, Chợ trời; 0 với món không có độ bền.
    pub durability: u32,
    pub locked: bool,
    pub plus: u8,
    pub element: u8,
    pub quality: u8,
    /// Mã bốc chỉ số của món (docs/rules/items.md#chỉ-số-riêng-từng-món); 0 là chỉ số cố định của bảng.
    pub roll: u64,
    /// Hạn dùng (cải trang); món khác luôn `Forever`.
    pub term: crate::model::Term,
    /// Lỗ, bảo thạch, sao (docs/rules/smith.md#bảo-thạch).
    pub gems: crate::model::Gems,
}

impl MailItem {
    pub fn grant(cat: &Catalog, g: Grant) -> Self {
        // Bảo thạch cấp 0 là cấp 1 ngay trong thư, như lúc nhận (`add_grants`).
        let g = crate::smith::gem_level_set(cat, g);
        MailItem {
            item_id: g.item_id,
            qty: g.qty,
            durability: cat.max_durability(g.item_id),
            locked: g.locked,
            plus: g.plus,
            element: g.element,
            quality: g.quality,
            roll: g.roll,
            term: g.term,
            gems: g.gems,
        }
    }

    pub fn of_bag(b: &BagItem, qty: u16) -> Self {
        MailItem {
            item_id: b.item_id,
            qty,
            durability: b.durability,
            locked: b.locked,
            plus: b.plus,
            element: b.element,
            quality: b.quality,
            roll: b.roll,
            term: b.term,
            gems: b.gems,
        }
    }
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct NewMail {
    pub title: String,
    pub body: String,
    pub sender: String,
    pub xu: u64,
    pub kim: u64,
    pub items: Vec<MailItem>,
    /// ms Unix; `None` là không hết hạn.
    pub expires_at: Option<u64>,
    /// Đã có thư cùng khoá của nhân vật đó thì không gửi nữa (`send_mail` trả `None`).
    pub key: Option<String>,
}

impl NewMail {
    /// Thư Hệ Thống: `sender` là `MailText::Sender` đã dịch, lưu trong database cùng thư.
    pub fn system(
        sender: impl Into<String>,
        title: impl Into<String>,
        body: impl Into<String>,
    ) -> Self {
        NewMail {
            title: title.into(),
            body: body.into(),
            sender: sender.into(),
            ..Default::default()
        }
    }

    pub fn with_key(mut self, key: impl Into<String>) -> Self {
        self.key = Some(key.into());
        self
    }

    pub fn clamped(mut self) -> Self {
        cut(&mut self.title, TITLE_MAX);
        cut(&mut self.body, BODY_MAX);
        cut(&mut self.sender, SENDER_MAX);
        self.items.retain(|i| i.qty > 0);
        self.items.truncate(ITEMS_MAX);
        self
    }

    pub fn into_mail(self, id: u64, now: u64) -> Mail {
        Mail {
            id,
            title: self.title,
            body: self.body,
            sender: self.sender,
            sent_at: now,
            expires_at: self.expires_at,
            read: false,
            claimed: false,
            xu: self.xu,
            kim: self.kim,
            items: self.items,
        }
    }
}

/// Một thư chờ gửi trong `Player::outbox`: store thêm vào hòm thư trong cùng transaction với nhân vật, `at` là giờ gửi
/// (ms Unix). Khoá `NewMail::key` vẫn chống trùng như `send_mail`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Queued {
    pub at: u64,
    pub mail: NewMail,
}

fn cut(s: &mut String, max: usize) {
    if let Some((i, _)) = s.char_indices().nth(max) {
        s.truncate(i);
    }
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Mail {
    pub id: u64,
    pub title: String,
    pub body: String,
    pub sender: String,
    pub sent_at: u64,
    pub expires_at: Option<u64>,
    pub read: bool,
    pub claimed: bool,
    pub xu: u64,
    pub kim: u64,
    pub items: Vec<MailItem>,
}

impl Mail {
    pub fn has_gift(&self) -> bool {
        self.xu > 0 || self.kim > 0 || !self.items.is_empty()
    }

    pub fn expired(&self, now: u64) -> bool {
        self.expires_at.is_some_and(|t| now >= t)
    }

    pub fn claimable(&self, now: u64) -> bool {
        self.has_gift() && !self.claimed && !self.expired(now)
    }

    /// Xóa hết chỉ xoá các thư này.
    pub fn spent(&self, now: u64) -> bool {
        !self.claimable(now)
    }
}

/// Cả hoặc không gì; trang bị giữ độ bền, mỗi món vào ô trống thấp nhất trong `cap` ô đầu. Cánh mã bốc 0 (quà, thư
/// hệ thống) được bốc 3 dòng như khi vào túi bằng đường khác.
pub fn add_items(cat: &Catalog, bag: &mut Vec<BagItem>, cap: u8, list: &[MailItem]) -> bool {
    let mut next = bag.clone();
    for it in list {
        if cat.max_durability(it.item_id) == 0 {
            let g = Grant {
                item_id: it.item_id,
                qty: it.qty,
                locked: it.locked,
                plus: it.plus,
                element: it.element,
                quality: it.quality,
                roll: it.roll,
                term: it.term,
                gems: it.gems,
            };
            if !items::add_grants(cat, &mut next, cap, &[g]) {
                return false;
            }
            continue;
        }
        let stack = cat.stack(it.item_id).max(1);
        let mut left = it.qty;
        while left > 0 {
            let Some(slot) = items::free_slot(&next, cap) else {
                return false;
            };
            let put = left.min(stack);
            next.push(BagItem {
                slot,
                item_id: it.item_id,
                qty: put,
                durability: it.durability,
                locked: it.locked,
                plus: it.plus,
                element: it.element,
                quality: it.quality,
                roll: crate::gear::ensure_roll(cat, it.item_id, it.roll),
                term: it.term,
                gems: it.gems,
            });
            left -= put;
        }
    }
    next.sort_by_key(|b| b.slot);
    *bag = next;
    true
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Pick {
    One(u64),
    All,
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Claim {
    pub claimed: Vec<u64>,
    /// Không nhận được (một thư, hay Nhận hết mà không thư nào): lý do.
    pub refused: Option<GameError>,
    /// Nhận hết được ít nhất một thư: tổng kết.
    pub notice: Option<MailNotice>,
    pub bag_before: Vec<BagItem>,
    pub bag: Vec<BagItem>,
    pub money_changed: bool,
}

/// Nhận hết đi từ thư mới nhất tới cũ nhất, bỏ qua thư không đủ chỗ.
pub fn claim(
    cat: &Catalog,
    c: &mut Character,
    bag: &mut Vec<BagItem>,
    mails: &mut [Mail],
    pick: Pick,
    now: u64,
) -> Claim {
    let mut out = Claim {
        bag_before: bag.clone(),
        ..Default::default()
    };
    let mut order: Vec<usize> = (0..mails.len()).collect();
    order.sort_by_key(|&i| std::cmp::Reverse(mails[i].id));
    let mut skipped = 0;
    let mut any = false;
    for i in order {
        let m = &mut mails[i];
        if let Pick::One(id) = pick {
            if m.id != id {
                continue;
            }
            let refused = if !m.has_gift() {
                Some(MailError::NoGift)
            } else if m.claimed {
                Some(MailError::AlreadyClaimed)
            } else if m.expired(now) {
                Some(MailError::Expired)
            } else {
                None
            };
            if let Some(r) = refused {
                out.refused = Some(r.into());
                break;
            }
        }
        if !m.claimable(now) {
            continue;
        }
        any = true;
        // Tiền vượt `XU_MAX` thì không nhận thư (nhận thì mất phần vượt).
        let money = [(Currency::Xu, m.xu), (Currency::Kim, m.kim)];
        if let Some(&(cur, _)) = money.iter().find(|&&(cur, a)| !wallet::fits(c, cur, a)) {
            if matches!(pick, Pick::One(_)) {
                out.refused = Some(wallet::over_cap(cur).into());
            }
            skipped += 1;
            continue;
        }
        if !add_items(cat, bag, items::capacity(c), &m.items) {
            skipped += 1;
            continue;
        }
        for (cur, amount) in money {
            if amount > 0 {
                wallet::gain(c, cur, amount);
                out.money_changed = true;
            }
        }
        m.claimed = true;
        // Khác game gốc, chủ game chọn 16/12: nhận quà là đã đọc, để Nhận hết tắt chấm đỏ.
        m.read = true;
        out.claimed.push(m.id);
    }
    let n = out.claimed.len();
    match pick {
        Pick::One(_) if out.refused.is_some() || n > 0 => {}
        Pick::One(_) if skipped > 0 => {
            out.refused = Some(crate::action::CommonError::FullBag.into())
        }
        Pick::One(_) => out.refused = Some(MailError::NotFound.into()),
        Pick::All if !any => out.refused = Some(MailError::NothingToClaim.into()),
        Pick::All if n == 0 => out.refused = Some(crate::action::CommonError::FullBag.into()),
        Pick::All if skipped > 0 => out.notice = Some(MailNotice::ClaimedBagFull { count: n }),
        Pick::All => out.notice = Some(MailNotice::Claimed { count: n }),
    }
    out.bag = bag.clone();
    out
}

#[cfg(test)]
mod tests;
