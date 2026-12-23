//! Phần thưởng của Khiêu chiến tự do (`[arena.prize]`, docs/rules/arena.md#phần-thưởng-khiêu-chiến) [project đặt, chủ game chọn
//! 19/12]: mỗi bên góp một số Xu hay Kim lúc vào trận, người thắng nhận cả hai phần trừ phí. Hàm thuần; giữ và trả tiền trong
//! một transaction ở `Store::duel_prize_open`, `duel_prize_close`.

use serde::{Deserialize, Serialize};

use super::{ArenaError, ArenaText};
use crate::action::{GameError, Translate};
use crate::mail::{MailText, NewMail};
use crate::model::Character;
use crate::pin_lock::{self, PinLockError};
use crate::wallet::{self, Currency};

/// Phí cao nhất (%): người thắng luôn nhận ít nhất phần mình đã góp.
pub const FEE_PERCENT_MAX: u8 = 50;
/// Số góp lớn nhất mỗi bên mà cấu hình nhận.
pub const STAKE_MAX: u64 = 1_000_000_000;

/// `enabled` tắt (mặc định) thì client ẩn cả mục Phần thưởng và server từ chối lời mời có phần thưởng.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct PrizeRules {
    pub enabled: bool,
    /// Được chọn Xu, được chọn Kim.
    pub xu: bool,
    pub kim: bool,
    /// Phí (%) tính trên tổng hai bên góp, trừ vào phần người thắng nhận.
    pub fee_percent: u8,
    /// Số mỗi bên góp, ít nhất và nhiều nhất.
    pub xu_min: u64,
    pub xu_max: u64,
    pub kim_min: u64,
    pub kim_max: u64,
    /// Số trận có phần thưởng tối đa một ngày (giờ Việt Nam) của mỗi nhân vật; 0 là không giới hạn.
    pub per_day: u16,
}

impl Default for PrizeRules {
    fn default() -> Self {
        PrizeRules {
            enabled: false,
            xu: true,
            kim: true,
            fee_percent: 10,
            xu_min: 1_000,
            xu_max: 1_000_000,
            kim_min: 10,
            kim_max: 1_000,
            per_day: 10,
        }
    }
}

impl PrizeRules {
    /// Loại tiền đang cho chọn; tắt cả mục thì không có loại nào. Xu khóa không bao giờ được.
    pub fn allows(&self, c: Currency) -> bool {
        self.enabled
            && match c {
                Currency::Xu => self.xu,
                Currency::Kim => self.kim,
                Currency::XuKhoa => false,
            }
    }

    /// Khoảng số góp của một loại tiền.
    pub fn range(&self, c: Currency) -> (u64, u64) {
        match c {
            Currency::Kim => (self.kim_min, self.kim_max),
            Currency::Xu | Currency::XuKhoa => (self.xu_min, self.xu_max),
        }
    }

    /// Phần thưởng của một lời mời: loại tiền đang mở, số góp trong khoảng. Phí chốt lúc mời.
    pub fn prize(&self, currency: Option<Currency>, stake: u64) -> Result<Prize, ArenaError> {
        let currency = currency
            .filter(|c| self.allows(*c))
            .ok_or(ArenaError::PrizeOff)?;
        let (min, max) = self.range(currency);
        if !(min..=max).contains(&stake) {
            return Err(ArenaError::PrizeRange { currency, min, max });
        }
        Ok(Prize {
            currency,
            stake,
            fee_percent: self.fee_percent,
        })
    }
}

pub(super) fn problems(r: &PrizeRules, out: &mut Vec<String>) {
    if r.fee_percent > FEE_PERCENT_MAX {
        out.push(format!(
            "arena: prize.fee_percent tối đa {FEE_PERCENT_MAX} (%)"
        ));
    }
    for (what, c) in [("xu", Currency::Xu), ("kim", Currency::Kim)] {
        let (min, max) = r.range(c);
        if min == 0 || min > max || max > STAKE_MAX {
            out.push(format!(
                "arena: prize.{what}_min, {what}_max cần 1 ≤ min ≤ max ≤ {STAKE_MAX}"
            ));
        }
    }
    if r.enabled && !r.xu && !r.kim {
        out.push("arena: prize đang bật thì cần cho chọn ít nhất một loại tiền".into());
    }
}

/// Phần thưởng của một trận.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Prize {
    pub currency: Currency,
    /// Số mỗi bên góp.
    pub stake: u64,
    pub fee_percent: u8,
}

impl Prize {
    pub fn fee(&self) -> u64 {
        self.stake
            .saturating_mul(2)
            .saturating_mul(self.fee_percent.min(FEE_PERCENT_MAX) as u64)
            / 100
    }

    /// Người thắng nhận: hai phần góp trừ phí (phí làm tròn xuống).
    pub fn payout(&self) -> u64 {
        self.stake.saturating_mul(2) - self.fee()
    }
}

/// Một bên lúc giữ tiền: ví (đã khoá dòng) và số trận có phần thưởng đã tính hôm nay.
pub struct Purse<'a> {
    pub character: &'a mut Character,
    pub today: u32,
}

/// Giữ phần góp của cả hai (`me`: người đồng ý, `foe`: người mời), nhìn từ phía người đồng ý. Trả lỗi thì không được ghi ví nào.
/// Đồ của ai vừa khoá (docs/rules/pin-lock.md) thì không trừ tiền: kiểm ở đây, dưới khoá dòng, nên khoá xong là chắc chắn không mất.
pub fn hold(prize: &Prize, per_day: u16, me: Purse, foe: Purse, now: u64) -> Result<(), GameError> {
    if pin_lock::closed(me.character, now) {
        return Err(PinLockError::Locked.into());
    }
    if pin_lock::closed(foe.character, now) {
        let name = foe.character.name.clone();
        return Err(PinLockError::FoeLocked { name }.into());
    }
    check_day(per_day, me.today)?;
    if per_day > 0 && foe.today >= per_day as u32 {
        return Err(ArenaError::PrizeFoePerDay {
            name: foe.character.name.clone(),
            max: per_day,
        }
        .into());
    }
    if wallet::balance(foe.character, prize.currency) < prize.stake {
        return Err(ArenaError::PrizeFoeNoMoney {
            name: foe.character.name.clone(),
            currency: prize.currency,
        }
        .into());
    }
    wallet::pay(me.character, prize.currency, prize.stake)?;
    wallet::pay(foe.character, prize.currency, prize.stake)?;
    Ok(())
}

/// Còn lượt có phần thưởng hôm nay không.
pub fn check_day(per_day: u16, today: u32) -> Result<(), ArenaError> {
    if per_day > 0 && today >= per_day as u32 {
        return Err(ArenaError::PrizePerDay { max: per_day });
    }
    Ok(())
}

/// Trận có phần thưởng khép lại thế nào.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum PrizeEnd {
    /// Người thắng (mã nhân vật) nhận `Prize::payout`.
    Won(i64),
    /// Trận không diễn ra hay server dừng giữa trận: mỗi bên nhận lại phần đã góp, không phí.
    Refund,
}

/// Trả một khoản: vào ví, ví không chứa nổi (hay `by_mail`) thì trả lá thư cần gửi. `key` là khoá chống gửi trùng.
pub fn pay_out(
    prize: &Prize,
    end: PrizeEnd,
    c: &mut Character,
    by_mail: bool,
    key: String,
    text: Translate,
) -> (u64, Option<NewMail>) {
    let amount = match end {
        PrizeEnd::Won(_) => prize.payout(),
        PrizeEnd::Refund => prize.stake,
    };
    if !by_mail && wallet::fits(c, prize.currency, amount) {
        wallet::gain(c, prize.currency, amount);
        return (amount, None);
    }
    let body = match end {
        PrizeEnd::Won(_) => ArenaText::PrizeMailWon {
            fee_percent: prize.fee_percent,
        },
        PrizeEnd::Refund => ArenaText::PrizeMailRefund,
    };
    let mut mail = NewMail::system(
        text(&MailText::Sender),
        text(&ArenaText::PrizeMailTitle),
        text(&body),
    )
    .with_key(key);
    match prize.currency {
        Currency::Xu => mail.xu = amount,
        Currency::XuKhoa => mail.xu_khoa = amount,
        Currency::Kim => mail.kim = amount,
    }
    (amount, Some(mail))
}
