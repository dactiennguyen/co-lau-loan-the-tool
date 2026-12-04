//! Gửi thư giữa người chơi (Hòm thư → Gửi thư) và Thư đã gửi. Luật: docs/rules/mail.md#gửi-thư
//!
//! Đo trên game gốc (ML1, PL1, `docs/app/events/18-players-checkin.md#chuyển-đồ-gửi-thư`): người nhận theo tên
//! nhân vật, chủ đề, nội dung không bắt buộc, tối đa 6 món đính kèm chọn từ túi kèm số lượng, phí 1.000 Xu một
//! thư, "Đã gửi thư cho X", Thư đã gửi có trạng thái 0 "chưa nhận" / 2 "ĐÃ NHẬN". Câu báo lỗi và giới hạn không
//! đo được ghi `[project]` trong `locales/mail/vi.toml`. Server chạy `take` trong một transaction: lấy món và phí của người gửi, thêm thư cho
//! người nhận, ghi Thư đã gửi.

use std::collections::HashSet;

use super::{cut, Mail, MailError, MailItem, NewMail, BODY_MAX, TITLE_MAX};
use crate::action::GameError;
use crate::chat;
use crate::data::Catalog;
use crate::model::{BagItem, Character};
use crate::wallet::{self, Currency};

/// Phí một thư, không đổi theo số món. [Đo ML1: 1 món, 1.000 Xu; tab Gửi thư ghi "Phí gửi thư: 1.000 Xu"]
pub const FEE: u64 = 1_000;
/// Số ô đính kèm. [Đo PL1]
pub const ATTACH_MAX: usize = 6;
/// Số thư một nhân vật gửi được trong 24 giờ liền trước. [project]
pub const PER_DAY: usize = 50;
pub const DAY_MS: u64 = 24 * 3_600_000;
/// Thư đã gửi: số thư mới nhất server trả về. [project, như danh sách thư]
pub const SENT_LIST_MAX: usize = 50;
/// Trạng thái của một thư đã gửi trên dây. [Đo ML1]
pub const STATUS_WAITING: u8 = 0;
pub const STATUS_CLAIMED: u8 = 2;

/// Một ô đính kèm: ô túi và số lượng lấy từ ô đó.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Attach {
    pub slot: u8,
    pub qty: u16,
}

/// Thư người chơi soạn (như `c2s/1280`), đã qua `Draft::checked`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Draft {
    pub to: String,
    pub title: String,
    pub body: String,
    pub items: Vec<Attach>,
}

impl Draft {
    /// Làm sạch chữ (bỏ ký tự ẩn, gộp khoảng trắng; nội dung giữ xuống dòng) và kiểm những gì không cần
    /// database. Tiêu đề, nội dung dài quá thì cắt như mọi thư.
    pub fn checked(self) -> Result<Draft, GameError> {
        // Tên người nhận: bỏ ký tự ẩn rồi chuẩn hoá như lúc tạo nhân vật, không gộp dấu cách (tên được có hai dấu cách liền).
        let to: String = self.to.chars().filter(|&c| !chat::invisible(c)).collect();
        let to = crate::characters::normalize_name(&to);
        let mut title = chat::clean_lossy(&self.title);
        cut(&mut title, TITLE_MAX);
        let mut body = self
            .body
            .split('\n')
            .map(chat::clean_lossy)
            .collect::<Vec<_>>()
            .join("\n")
            .trim_matches('\n')
            .to_string();
        cut(&mut body, BODY_MAX);
        if self.items.is_empty() {
            return Err(MailError::NoItems.into());
        }
        if self.items.len() > ATTACH_MAX {
            return Err(MailError::TooManyItems { max: ATTACH_MAX }.into());
        }
        let mut seen = HashSet::new();
        if !self.items.iter().all(|a| seen.insert(a.slot)) {
            return Err(MailError::SameSlot.into());
        }
        if to.is_empty() {
            return Err(MailError::NoName.into());
        }
        if title.is_empty() {
            return Err(MailError::NoTitle.into());
        }
        Ok(Draft {
            to,
            title,
            body,
            items: self.items,
        })
    }
}

/// Lấy món và phí của người gửi; từ chối thì không đổi gì. `sent_recent`: số thư đã gửi trong `DAY_MS` vừa qua.
/// Món giữ cấp cường hoá, hệ, phẩm chất, độ bền, chỉ số riêng; món khoá không gửi được.
pub fn take(
    cat: &Catalog,
    c: &mut Character,
    bag: &mut Vec<BagItem>,
    d: &Draft,
    sent_recent: usize,
) -> Result<Vec<MailItem>, GameError> {
    if sent_recent >= PER_DAY {
        return Err(MailError::DailyLimit { max: PER_DAY }.into());
    }
    let mut out = Vec::with_capacity(d.items.len());
    for a in &d.items {
        let Some(b) = bag.iter().find(|b| b.slot == a.slot) else {
            return Err(MailError::EmptySlot.into());
        };
        if b.locked || cat.item(b.item_id).is_none() {
            return Err(MailError::Locked.into());
        }
        if a.qty == 0 || a.qty > b.qty {
            return Err(MailError::NotEnough.into());
        }
        out.push(MailItem::of_bag(b, a.qty));
    }
    let mut purse = c.clone();
    wallet::pay(&mut purse, Currency::Xu, FEE)?;
    let mut next = bag.clone();
    for a in &d.items {
        crate::items::take_at(&mut next, a.slot, a.qty);
    }
    c.xu = purse.xu;
    *bag = next;
    Ok(out)
}

/// Thư người nhận thấy: người gửi là tên nhân vật, không hết hạn [project, như thư của Hệ Thống].
pub fn letter(sender: &str, d: &Draft, items: Vec<MailItem>) -> NewMail {
    NewMail {
        title: d.title.clone(),
        body: d.body.clone(),
        sender: sender.into(),
        items,
        ..Default::default()
    }
}

/// Một dòng của Thư đã gửi (như `s2c/1281`). `id` là mã thư bên người nhận.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Sent {
    pub id: u64,
    pub to: String,
    pub title: String,
    pub body: String,
    pub sent_at: u64,
    /// Người nhận đã nhận quà. Người nhận xoá thư chưa nhận thì thư mãi "chưa nhận".
    pub claimed: bool,
    pub items: Vec<MailItem>,
}

impl Sent {
    pub fn of(to: &str, m: &Mail) -> Self {
        Sent {
            id: m.id,
            to: to.into(),
            title: m.title.clone(),
            body: m.body.clone(),
            sent_at: m.sent_at,
            claimed: m.claimed,
            items: m.items.clone(),
        }
    }

    pub fn status(&self) -> u8 {
        if self.claimed {
            STATUS_CLAIMED
        } else {
            STATUS_WAITING
        }
    }
}

/// Gửi được: người nhận (mã, tên đúng chữ hoa thường), thư của người nhận, túi trước và sau.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Posted {
    pub to: i64,
    pub to_name: String,
    pub mail: Mail,
    pub bag_before: Vec<BagItem>,
    pub bag: Vec<BagItem>,
}

/// Lỗi database ở ngoài (`StoreError`); `Err` là lời từ chối cho người gửi.
pub type PostDone = Result<Posted, GameError>;

#[cfg(test)]
mod tests;
