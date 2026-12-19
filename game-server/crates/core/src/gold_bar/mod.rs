//! Thanh vàng (thanh thứ ba của bảng Bản thân): thỏi vàng ăn được trong trận thắng quái cộng điểm vào thanh của nhân vật;
//! đủ `cap` điểm thì tự đổi thưởng, lần đầu của tài khoản trong kỳ (tuần hay tháng) thưởng riêng. Luật:
//! docs/rules/gold-bar.md
//!
//! Điểm nằm ở `Character::gold_bar`. "Đã nhận thưởng lần đầu" là của tài khoản (mọi nhân vật của tài khoản chung nhau):
//! ngày nhận gần nhất, lưu ngoài `Player`; [`settle`] nhận nó làm tham số và server chạy trong
//! `GoldBarStore::gold_bar_exchange` (một transaction khoá dòng nhân vật rồi khoá trạng thái của tài khoản).

mod config;
mod messages;

pub use config::*;
pub use messages::{GoldBarNotice, GoldBarText};

use strum::EnumIter;

use crate::action::{Outcome, Translate};
use crate::activity::week_of;
use crate::common::Date;
use crate::mail::{MailText, NewMail};
use crate::model::Character;
use crate::wallet::{self, amount_text, Currency};

/// Số lần đổi tối đa trong một lần [`settle`]: chặn vòng lặp và số dòng lịch sử khi `cap` vừa bị hạ thấp hay thanh dồn
/// nhiều lúc ví đầy; phần còn lại đổi ở trận thắng sau.
pub const EXCHANGES_MAX: u32 = 100;

/// Mức thưởng của một lần đổi. Số lưu trong database là `id()`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, EnumIter)]
pub enum Tier {
    /// Lần đổi đầu tiên của tài khoản trong kỳ.
    First = 1,
    /// Các lần sau trong cùng kỳ.
    Next = 2,
}

impl Tier {
    pub fn id(self) -> u8 {
        self as u8
    }

    pub fn from_id(v: u8) -> Option<Tier> {
        match v {
            1 => Some(Tier::First),
            2 => Some(Tier::Next),
            _ => None,
        }
    }

    /// Mã trong API quản trị.
    pub fn code(self) -> &'static str {
        match self {
            Tier::First => "first",
            Tier::Next => "next",
        }
    }
}

/// Một lần đổi đã làm (một dòng lịch sử, docs/rules/gold-bar.md#lịch-sử).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Exchange {
    /// Ngày đầu của kỳ chứa lần đổi (thứ Hai, hay ngày 1), giờ Việt Nam.
    pub period: Date,
    pub tier: Tier,
    pub currency: Currency,
    pub amount: u64,
    /// Mức đầy đã dùng.
    pub cap: u64,
    /// Điểm của thanh trước và sau lần đổi này (`after = before − cap`).
    pub before: u64,
    pub after: u64,
}

/// Ngày đầu của kỳ chứa `today`.
pub fn period_start(period: Period, today: Date) -> Date {
    match period {
        Period::Week => week_of(today),
        Period::Month => Date { day: 1, ..today },
    }
}

/// Tài khoản đã nhận thưởng lần đầu của kỳ chứa `today` chưa; `first_day`: ngày nhận thưởng lần đầu gần nhất.
/// So theo ngày nhận chứ không theo ngày đầu kỳ, để đổi tuần ↔ tháng giữa kỳ vẫn đúng.
pub fn first_taken(period: Period, first_day: Option<Date>, today: Date) -> bool {
    first_day.is_some_and(|d| d >= period_start(period, today))
}

/// Điểm của `gold` thỏi vàng ăn được trong một trận thắng.
pub fn points(r: &GoldBarRules, gold: u64) -> u64 {
    gold.saturating_mul(r.points_per_gold as u64)
}

/// Cộng điểm trận thắng vào thanh.
pub fn gain(c: &mut Character, points: u64) {
    c.gold_bar = c.gold_bar.saturating_add(points);
}

/// Thanh đã đủ điểm để đổi.
pub fn due(r: &GoldBarRules, c: &Character) -> bool {
    r.cap > 0 && c.gold_bar >= r.cap
}

/// Đổi thưởng khi thanh đầy: còn đủ `cap` điểm thì trừ `cap` và trả một thưởng; phần dư giữ trong thanh. Lần đầu của tài
/// khoản trong kỳ (`first_day` chưa thuộc kỳ này) trả `first` rồi ghi `first_day = today`; các lần sau trả `next`.
/// `via_mail` tắt: thưởng vào ví; ví không còn chỗ (tiền ở mức tối đa) thì dừng, điểm giữ nguyên. `via_mail` bật: ví không
/// đổi, nơi gọi gửi thư [`mails`] trong cùng transaction. Trả các lần đã đổi theo thứ tự.
pub fn settle(
    r: &GoldBarRules,
    c: &mut Character,
    first_day: &mut Option<Date>,
    today: Date,
    out: &mut Outcome,
) -> Vec<Exchange> {
    let period = period_start(r.period, today);
    let mut done: Vec<Exchange> = Vec::new();
    let mut blocked = None;
    while due(r, c) && (done.len() as u32) < EXCHANGES_MAX {
        let (tier, reward) = if first_taken(r.period, *first_day, today) {
            (Tier::Next, r.next)
        } else {
            (Tier::First, r.first)
        };
        let currency = reward.currency();
        if !r.via_mail && !wallet::fits(c, currency, reward.amount) {
            blocked = Some(currency);
            break;
        }
        let before = c.gold_bar;
        c.gold_bar -= r.cap;
        if !r.via_mail {
            wallet::gain(c, currency, reward.amount);
        }
        if tier == Tier::First {
            *first_day = Some(today);
        }
        done.push(Exchange {
            period,
            tier,
            currency,
            amount: reward.amount,
            cap: r.cap,
            before,
            after: c.gold_bar,
        });
    }
    if !done.is_empty() {
        out.character_changed = true;
    }
    // Một lời cho mỗi mức thưởng: lần đầu, rồi các lần sau gộp lại.
    for tier in [Tier::First, Tier::Next] {
        let rows: Vec<&Exchange> = done.iter().filter(|e| e.tier == tier).collect();
        let Some(e) = rows.first() else { continue };
        let total: u64 = rows.iter().map(|e| e.amount).sum();
        let (times, amount, currency) = (rows.len() as u32, amount_text(total), e.currency);
        out.notices.push(match (r.via_mail, times) {
            (false, 1) => GoldBarNotice::Exchanged { amount, currency },
            (false, _) => GoldBarNotice::ExchangedMany {
                times,
                amount,
                currency,
            },
            (true, 1) => GoldBarNotice::Mailed { amount, currency },
            (true, _) => GoldBarNotice::MailedMany {
                times,
                amount,
                currency,
            },
        });
    }
    if let Some(currency) = blocked {
        out.notices.push(GoldBarNotice::WalletFull { currency });
    }
    done
}

/// Thư Hệ Thống mang thưởng của các lần đổi `done` sau một trận, không hết hạn: mỗi loại tiền một thư, theo thứ tự đổi. Nhận
/// thư là nhận hết hay không nhận gì, nên Ken để chung với Xu sẽ kẹt theo khi ví Xu đầy. `key`: khoá chống trùng, mỗi lần gọi
/// phải ra một khoá riêng (trùng khoá thì thư không được gửi). `done` rỗng thì không có thư.
pub fn mails(done: &[Exchange], mut key: impl FnMut() -> String, text: Translate) -> Vec<NewMail> {
    let mut sums: Vec<(Currency, u32, u64)> = Vec::new();
    for e in done {
        match sums.iter_mut().find(|s| s.0 == e.currency) {
            Some(s) => (s.1, s.2) = (s.1 + 1, s.2.saturating_add(e.amount)),
            None => sums.push((e.currency, 1, e.amount)),
        }
    }
    sums.into_iter()
        .map(|(currency, times, amount)| {
            let mut m = NewMail::system(
                text(&MailText::Sender),
                text(&GoldBarText::MailTitle),
                text(&GoldBarText::MailBody { times }),
            )
            .with_key(key());
            match currency {
                Currency::Xu => m.xu = amount,
                Currency::XuKhoa => m.xu_khoa = amount,
                Currency::Luong => m.luong = amount,
            }
            m
        })
        .collect()
}

#[cfg(test)]
mod tests;
