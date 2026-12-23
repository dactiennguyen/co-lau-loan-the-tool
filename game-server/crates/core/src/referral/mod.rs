//! Mã giới thiệu (docs/rules/referral.md) [project đặt]: mỗi nhân vật có một mã gồm chữ in hoa ngẫu nhiên. Người mới nhập
//! mã của người khác một lần; mỗi lần họ ủng hộ, người giới thiệu và chính họ nhận thêm Kim theo %, qua thư hay cộng thẳng vào ví.
//!
//! Luật thuần ở đây; đọc, ghi và gửi thư: `game_server::referral`.

mod config;
mod messages;

pub use config::*;
pub use messages::{ReferralError, ReferralText};

use crate::action::Translate;
use crate::common::time::DAY_MS;
use crate::mail::{MailText, NewMail};

/// Kim của một thư, nhiều nhất.
pub const KIM_MAX: u64 = crate::donate::KIM_MAIL_MAX;

pub const CODE_LEN: usize = 6;

/// Chữ dùng trong mã. Không có nguyên âm, D và W: bộ gõ tiếng Việt đổi chúng thành chữ có dấu (`AS` thành `Á`, `DD` thành `Đ`),
/// và mã không ghép ra tiếng nào.
const CODE_LETTERS: &[u8; 18] = b"BCFGHJKLMNPQRSTVXZ";

/// Mã ngẫu nhiên; trùng mã của người khác thì nơi gọi xin mã mới.
pub fn new_code(mut random: impl FnMut() -> u32) -> String {
    (0..CODE_LEN)
        .map(|_| CODE_LETTERS[random() as usize % CODE_LETTERS.len()] as char)
        .collect()
}

/// Mã từ chữ người chơi nhập: chữ thường cũng được, bỏ dấu cách.
pub fn parse_code(text: &str) -> Result<String, ReferralError> {
    let code: String = text
        .chars()
        .filter(|c| !c.is_whitespace())
        .map(|c| c.to_ascii_uppercase())
        .collect();
    if code.len() == CODE_LEN && code.bytes().all(|b| b.is_ascii_uppercase()) {
        Ok(code)
    } else {
        Err(ReferralError::BadCode)
    }
}

/// Còn được nhập mã không: `entered` là đã nhập rồi, `created_at` là lúc tạo tài khoản (ms Unix).
pub fn can_enter(
    r: &ReferralRules,
    entered: bool,
    created_at: u64,
    now: u64,
) -> Result<(), ReferralError> {
    if !r.enabled {
        return Err(ReferralError::Off);
    }
    if entered {
        return Err(ReferralError::Already);
    }
    let days = r.entry_days;
    if days > 0 && now.saturating_sub(created_at) > days as u64 * DAY_MS {
        return Err(ReferralError::TooLate { days });
    }
    Ok(())
}

/// Lần ủng hộ tới lúc `at` có được thưởng không, khi mã nhập lúc `entered_at`.
pub fn counts(r: &ReferralRules, entered_at: u64, at: u64) -> bool {
    r.enabled
        && at >= entered_at
        && (r.days == 0 || at - entered_at < (r.days as u64).saturating_mul(DAY_MS))
}

/// Số ngày còn được thưởng (tròn lên) của mã nhập lúc `entered_at`; 0 khi đã hết, hay khi thưởng mãi mãi.
pub fn days_left(r: &ReferralRules, entered_at: u64, now: u64) -> u32 {
    let end = entered_at.saturating_add((r.days as u64).saturating_mul(DAY_MS));
    end.saturating_sub(now).div_ceil(DAY_MS).min(r.days as u64) as u32
}

/// Các lần thưởng trước của một cặp.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct Paid {
    /// Kim người giới thiệu đã nhận từ người này.
    pub kim: u64,
    /// Phần lẻ chưa trả của mỗi bên sau lần gần nhất, tính bằng 1/100 Kim (0–99).
    pub inviter_rest: u8,
    pub invitee_rest: u8,
}

/// Kim thưởng của một lần ủng hộ, và phần lẻ để dành cho lần sau.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct Reward {
    pub inviter: u64,
    pub invitee: u64,
    pub inviter_rest: u8,
    pub invitee_rest: u8,
}

/// Thưởng cho lần ủng hộ có `base` Kim gốc. Phần lẻ dưới 1 Kim cộng dồn sang lần sau, nên nhiều lần nhỏ được bằng một lần to.
pub fn reward(r: &ReferralRules, base: u64, before: Paid) -> Reward {
    let share = |percent: u32, rest: u8| {
        let cents = base as u128 * percent as u128 + rest as u128;
        (
            (cents / 100).min(KIM_MAX as u128) as u64,
            (cents % 100) as u8,
        )
    };
    let paid = before.kim;
    let (inviter, inviter_rest) = share(r.percent, before.inviter_rest);
    let (invitee, invitee_rest) = share(r.invitee_percent, before.invitee_rest);
    Reward {
        inviter_rest,
        invitee_rest,
        invitee,
        inviter: if r.cap == 0 {
            inviter
        } else {
            inviter.min(r.cap.saturating_sub(paid))
        },
    }
}

/// Khoá chống trùng của hai thư: mỗi giao dịch mỗi người một thư.
pub fn mail_key(tx_id: &str) -> String {
    format!("referral:{tx_id}")
}

/// Thư kèm `kim` Kim của giao dịch `tx_id`.
pub fn mail(tx_id: &str, body: &ReferralText, kim: u64, text: Translate) -> NewMail {
    NewMail {
        kim,
        ..NewMail::system(
            text(&MailText::Sender),
            text(&ReferralText::MailTitle),
            text(body),
        )
    }
    .with_key(mail_key(tx_id))
    .clamped()
}

#[cfg(test)]
mod tests;
