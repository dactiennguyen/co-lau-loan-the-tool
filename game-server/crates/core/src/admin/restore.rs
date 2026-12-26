//! Hoàn đồ từ lịch sử (docs/rules/admin.md#hoàn-đồ): từ một dòng mất đồ (`item_log`, số âm) hay một việc đập, mở thất
//! bại (`action_log`), ra đúng các món (mã, cường hoá, phẩm chất, hệ, mã bốc, cờ khoá; độ bền đầy) và tiền để gửi bằng
//! thư. Thư nhận vào túi theo luật thường của hòm thư (túi không đủ ô thì không nhận được), nên không bao giờ vượt túi.

use crate::data::Catalog;
use crate::history::{Action, ActionItem, ActionResult};
use crate::items::Grant;
use crate::mail::{MailItem, ITEMS_MAX};
use crate::model::{Gems, Term};
use crate::wallet::{MONEY_KIM, MONEY_XU};

use super::AdminError;

/// Mỗi món trong thư tối đa chừng này cái (như `POST /mails`).
pub const QTY_MAX: u16 = 999;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum RestoreSource {
    /// Một dòng "Nhận, mất đồ" (`item_log`).
    Item,
    /// Một dòng "Đập, mở" (`action_log`).
    Action,
}

impl RestoreSource {
    pub fn code(self) -> &'static str {
        match self {
            Self::Item => "item",
            Self::Action => "action",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        [Self::Item, Self::Action]
            .into_iter()
            .find(|x| x.code() == s)
    }

    /// Khoá chống trùng của thư (`mail_keys`), một lần cho mỗi dòng.
    pub fn mail_key(self, row_id: u64) -> String {
        format!("restore:{}:{row_id}", self.code())
    }
}

/// Một món đã mất. `element`, `locked` `None` khi dòng ghi trước migration 0046 (hoàn với không hệ, khoá).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Lost {
    pub item: u32,
    pub qty: u64,
    pub plus: u8,
    pub quality: u8,
    pub roll: u64,
    pub element: Option<u8>,
    pub locked: Option<bool>,
    pub term: Term,
    /// Lỗ, bảo thạch, sao lúc mất (dòng ghi trước migration 0004_gems: không có).
    pub gems: Gems,
}

impl Lost {
    fn of_action(i: &ActionItem) -> Self {
        Self {
            item: i.item,
            qty: i.qty as u64,
            plus: i.plus,
            quality: i.quality,
            roll: i.roll,
            element: Some(i.element),
            locked: Some(i.locked),
            term: i.term,
            gems: i.gems,
        }
    }
}

/// Những gì sẽ gửi.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Plan {
    pub items: Vec<MailItem>,
    pub xu: u64,
    pub kim: u64,
    /// Mọi món có đủ hệ và cờ khoá như lúc mất (dòng cũ thì không).
    pub exact: bool,
}

impl Plan {
    fn add(&mut self, cat: &Catalog, l: &Lost) -> Result<(), AdminError> {
        match l.item {
            MONEY_XU => self.xu += l.qty,
            MONEY_KIM => self.kim += l.qty,
            id => {
                let def = cat
                    .item(id)
                    .ok_or(AdminError::RestoreNoItem { id: id.into() })?;
                self.exact &= l.element.is_some() && l.locked.is_some();
                let stack = def.stack.clamp(1, QTY_MAX) as u64;
                let mut left = l.qty;
                while left > 0 {
                    let n = left.min(stack);
                    left -= n;
                    self.items.push(MailItem::grant(
                        cat,
                        Grant {
                            item_id: id,
                            qty: n as u16,
                            locked: l.locked.unwrap_or(true),
                            plus: l.plus,
                            element: l.element.unwrap_or(0),
                            quality: l.quality,
                            roll: l.roll,
                            term: l.term,
                            gems: l.gems,
                        },
                    ));
                    if self.items.len() > ITEMS_MAX {
                        return Err(AdminError::RestoreTooMany {
                            max: ITEMS_MAX as u64,
                        });
                    }
                }
            }
        }
        Ok(())
    }

    fn done(self) -> Result<Self, AdminError> {
        if self.items.is_empty() && self.xu == 0 && self.kim == 0 {
            return Err(AdminError::RestoreNothing);
        }
        Ok(self)
    }
}

/// Nguồn `item_log` của các việc có dòng "Đập, mở" (`action_log`): mất đồ do chúng chỉ hoàn từ dòng việc đó, để một
/// lần đập hỏng không hoàn được hai lần (một lần từ dòng mất đá, một lần từ dòng việc).
pub const ACTION_SOURCES: [&str; 4] = ["smith", "craft", "open", "lucky"];

/// Dòng "Nhận, mất đồ" có nguồn `source` hoàn được từ chính nó không.
pub fn check_item_source(source: &str) -> Result<(), AdminError> {
    if ACTION_SOURCES.contains(&source) {
        return Err(AdminError::RestoreUseAction);
    }
    Ok(())
}

/// Dòng "Nhận, mất đồ": `row_qty` là `qty` của dòng (âm là mất). Gửi lại đúng số đã mất.
pub fn from_item(cat: &Catalog, row_qty: i64, lost: Lost) -> Result<Plan, AdminError> {
    if row_qty >= 0 {
        return Err(AdminError::RestoreGain);
    }
    let mut p = Plan {
        exact: true,
        ..Default::default()
    };
    p.add(
        cat,
        &Lost {
            qty: row_qty.unsigned_abs(),
            ..lost
        },
    )?;
    p.done()
}

/// Việc đập, mở thất bại: mọi món đã tốn (`materials`); tụt cấp thì thêm một món làm ở cấp + trước (cùng phẩm chất, hệ
/// trước, mã bốc, cờ khoá; món đã tụt vẫn ở trong túi); `refund_cost` thì thêm tiền đã trả. Thành công thì không có gì.
pub fn from_action(cat: &Catalog, a: &Action, refund_cost: bool) -> Result<Plan, AdminError> {
    if a.result == ActionResult::Success {
        return Err(AdminError::RestoreSucceeded);
    }
    let mut p = Plan {
        exact: true,
        ..Default::default()
    };
    if a.result == ActionResult::Downgraded && a.item != 0 {
        p.add(
            cat,
            &Lost {
                item: a.item,
                qty: 1,
                plus: a.plus_before,
                quality: a.quality,
                roll: a.item_roll,
                element: Some(a.element_before),
                locked: Some(a.item_locked),
                term: a.item_term,
                // Món đã tụt vẫn giữ lỗ, đá, sao trong túi: món hoàn không có, để không nhân đá lên.
                gems: Gems::NONE,
            },
        )?;
    }
    // Cùng món (mọi thuộc tính) gộp lại trước khi chia chồng.
    let mut mats: Vec<Lost> = Vec::new();
    for m in &a.materials {
        let l = Lost::of_action(m);
        match mats.iter_mut().find(|x| Lost { qty: l.qty, ..**x } == l) {
            Some(x) => x.qty += l.qty,
            None => mats.push(l),
        }
    }
    // Thất bại mà vẫn nhận lại một phần nguyên liệu (Dung hợp hỏng còn một viên): chỉ hoàn phần mất thật. Trừ dòng khớp
    // hết thuộc tính trước, rồi dòng cùng mã, cùng cấp, cùng đá (khoá có thể khác).
    for r in &a.received {
        let got = Lost::of_action(r);
        let mut left = got.qty;
        for exact in [true, false] {
            for x in mats.iter_mut() {
                if left == 0 {
                    break;
                }
                let same = if exact {
                    Lost { qty: x.qty, ..got } == *x
                } else {
                    x.item == got.item && x.plus == got.plus && x.gems == got.gems
                };
                if same {
                    let take = x.qty.min(left);
                    x.qty -= take;
                    left -= take;
                }
            }
        }
    }
    mats.retain(|l| l.qty > 0);
    for l in &mats {
        p.add(cat, l)?;
    }
    if refund_cost {
        p.xu += a.spent.xu;
        p.kim += a.spent.kim;
    }
    p.done()
}

#[cfg(test)]
mod tests;
