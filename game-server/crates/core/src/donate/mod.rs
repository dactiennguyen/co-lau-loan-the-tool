//! Ủng hộ trên trang web (docs/rules/donate.md): người chơi chuyển khoản theo mã VietQR với nội dung có tên tài khoản,
//! dịch vụ báo biến động số dư gọi webhook, server ghi lại từng giao dịch và gửi thư cảm ơn kèm Ken cho nhân vật của
//! tài khoản. Trang web chỉ nói "ủng hộ", không nói Ken (chủ game đặt 07/12).
//!
//! Luật thuần ở đây: trạng thái giao dịch, quyết định ghi nhận (`decide`), số Ken (`quote`), thư (`thank_mail`).
//! Ghi database và gửi thư: `game_server::donate`.

mod config;
pub mod memo;
mod messages;
mod webhook;

pub use config::*;
pub use messages::{DonateError, DonateText};
pub use webhook::*;

use strum::EnumIter;

use crate::action::Translate;
use crate::mail::{MailText, NewMail};

/// Ken của một thư, nhiều nhất (như thư quản trị viên gửi).
pub const LUONG_MAIL_MAX: u64 = 1_000_000_000;
/// Độ dài mã giao dịch và nội dung lưu lại, dài nhất (ký tự).
pub const TX_ID_MAX: usize = 120;
pub const DESCRIPTION_MAX: usize = 500;
pub const NOTE_MAX: usize = 255;

/// Trạng thái một giao dịch. Mã (`code`) lưu trong database và trả ra API.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, EnumIter)]
pub enum DonationStatus {
    /// Đang gửi quà (hay lần gửi trước dừng giữa chừng: gửi lại an toàn, thư có khoá chống trùng).
    Processing,
    Credited,
    /// Nội dung không có tên tài khoản nào khớp.
    NoMatch,
    /// Tài khoản chưa tạo nhân vật.
    NoCharacter,
    BelowMin,
    /// Nhận lúc đang tắt ủng hộ.
    Disabled,
    /// Tiền ra khỏi tài khoản: chỉ ghi lại.
    Outgoing,
    /// Số tiền lạ hay gửi thư lỗi.
    Failed,
    /// Quản trị viên bỏ qua.
    Ignored,
}

impl DonationStatus {
    pub fn code(self) -> &'static str {
        match self {
            Self::Processing => "processing",
            Self::Credited => "credited",
            Self::NoMatch => "no_match",
            Self::NoCharacter => "no_character",
            Self::BelowMin => "below_min",
            Self::Disabled => "disabled",
            Self::Outgoing => "outgoing",
            Self::Failed => "failed",
            Self::Ignored => "ignored",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        use strum::IntoEnumIterator;
        Self::iter().find(|v| v.code() == s)
    }

    /// Quản trị viên chọn được người nhận rồi gửi quà (giao dịch chưa có người nhận chắc chắn, chưa gửi).
    pub fn assignable(self) -> bool {
        matches!(
            self,
            Self::NoMatch | Self::NoCharacter | Self::BelowMin | Self::Disabled
        )
    }

    /// Gửi lại cho đúng nhân vật đã chọn (lần trước dừng giữa chừng hay lỗi).
    pub fn retryable(self) -> bool {
        matches!(self, Self::Processing | Self::Failed)
    }

    /// Cần quản trị viên xem (thống kê "đang chờ").
    pub fn pending(self) -> bool {
        self.assignable() || self.retryable()
    }

    /// Mã các trạng thái `pending` (câu SQL).
    pub fn pending_codes() -> Vec<&'static str> {
        use strum::IntoEnumIterator;
        Self::iter()
            .filter(|s| s.pending())
            .map(|s| s.code())
            .collect()
    }
}

impl crate::action::Msg for DonationStatus {
    fn key(&self) -> &'static str {
        match self {
            Self::Processing => "donate.status.processing",
            Self::Credited => "donate.status.credited",
            Self::NoMatch => "donate.status.no_match",
            Self::NoCharacter => "donate.status.no_character",
            Self::BelowMin => "donate.status.below_min",
            Self::Disabled => "donate.status.disabled",
            Self::Outgoing => "donate.status.outgoing",
            Self::Failed => "donate.status.failed",
            Self::Ignored => "donate.status.ignored",
        }
    }
}

/// Một giao dịch ngân hàng báo về.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct BankTx {
    pub tx_id: String,
    pub description: String,
    /// Đồng; số âm hay quá `AMOUNT_MAX` là dữ liệu lạ.
    pub amount: i64,
    /// Tiền vào (`IN`) hay ra.
    pub incoming: bool,
}

/// Một giao dịch đã ghi.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Donation {
    pub id: u64,
    pub tx_id: String,
    pub description: String,
    pub amount: u64,
    pub incoming: bool,
    pub status: DonationStatus,
    /// Tên tài khoản tìm được trong nội dung (hay quản trị viên chọn).
    pub username: Option<String>,
    pub character_id: Option<i64>,
    /// Ken gửi (hay sẽ gửi) kèm thư, đã gồm thưởng.
    pub luong: u64,
    pub bonus_percent: u32,
    pub note: Option<String>,
    /// Quản trị viên đã gửi tay hay bỏ qua.
    pub actor: Option<String>,
    pub created_at: u64,
    pub updated_at: u64,
}

impl Donation {
    /// Khoá chống trùng của thư cảm ơn: một giao dịch không gửi hai thư cho một nhân vật.
    pub fn mail_key(&self) -> String {
        mail_key(&self.tx_id)
    }
}

pub fn mail_key(tx_id: &str) -> String {
    format!("donate:{tx_id}")
}

/// Số Ken của một lần ủng hộ.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct Quote {
    pub luong: u64,
    pub bonus_percent: u32,
}

/// `amount` đồng ra Ken: `luong_per_thousand` mỗi 1.000 đồng (làm tròn xuống), cộng `percent`% của bậc thưởng cao nhất
/// đạt được (làm tròn xuống), tối đa `LUONG_MAIL_MAX`.
pub fn quote(r: &DonateRules, amount: u64) -> Quote {
    let base = amount as u128 * r.luong_per_thousand as u128 / 1000;
    let bonus_percent = r
        .bonus
        .iter()
        .filter(|t| amount >= t.min_amount)
        .max_by_key(|t| t.min_amount)
        .map_or(0, |t| t.percent);
    let total = base + base * bonus_percent as u128 / 100;
    Quote {
        luong: total.min(LUONG_MAIL_MAX as u128) as u64,
        bonus_percent,
    }
}

/// Người nhận tìm được cho một giao dịch.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Recipient {
    /// Không có tên trong nội dung, không có tài khoản, hay nhiều tài khoản cùng khớp.
    None,
    NoCharacter {
        username: String,
    },
    Character {
        username: String,
        id: i64,
    },
}

/// Kết quả xét một giao dịch: trạng thái ghi lại, người nhận, số Ken, ghi chú.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Decision {
    pub status: DonationStatus,
    pub username: Option<String>,
    pub character_id: Option<i64>,
    pub quote: Quote,
    pub note: Option<String>,
}

/// Xét giao dịch `tx` với người nhận `to`. `Processing` là cần gửi quà.
pub fn decide(r: &DonateRules, tx: &BankTx, to: &Recipient) -> Decision {
    let amount = u64::try_from(tx.amount).unwrap_or(0);
    let (username, character_id) = match to {
        Recipient::None => (None, None),
        Recipient::NoCharacter { username } => (Some(username.clone()), None),
        Recipient::Character { username, id } => (Some(username.clone()), Some(*id)),
    };
    let quote = quote(r, amount);
    let mut d = Decision {
        status: DonationStatus::Processing,
        username,
        character_id,
        quote,
        note: None,
    };
    d.status = if !tx.incoming {
        d.quote = Quote::default();
        DonationStatus::Outgoing
    } else if amount == 0 || amount > AMOUNT_MAX {
        d.quote = Quote::default();
        // Không giữ người nhận: dòng này không bao giờ được gửi lại (gửi lại sẽ thành thư 0 Ken).
        d.username = None;
        d.character_id = None;
        // Ghi chú cho người vận hành (trang quản trị), không phải lời cho người chơi.
        d.note = Some(format!("amount={}", tx.amount));
        DonationStatus::Failed
    } else {
        match to {
            Recipient::None => DonationStatus::NoMatch,
            Recipient::NoCharacter { .. } => DonationStatus::NoCharacter,
            Recipient::Character { .. } if !r.enabled => DonationStatus::Disabled,
            Recipient::Character { .. } if amount < r.min_amount => DonationStatus::BelowMin,
            Recipient::Character { .. } => DonationStatus::Processing,
        }
    };
    d
}

/// Thư cảm ơn kèm `luong` Ken cho lần ủng hộ `amount` đồng; khoá chống trùng theo mã giao dịch.
pub fn thank_mail(tx_id: &str, amount: u64, luong: u64, text: Translate) -> NewMail {
    let body = DonateText::MailBody {
        amount: crate::wallet::amount_text(amount),
    };
    NewMail {
        luong,
        ..NewMail::system(
            text(&MailText::Sender),
            text(&DonateText::MailTitle),
            text(&body),
        )
    }
    .with_key(mail_key(tx_id))
    .clamped()
}

/// Cắt chuỗi còn tối đa `max` ký tự.
pub fn cut(s: &str, max: usize) -> String {
    s.chars().take(max).collect()
}

#[cfg(test)]
mod tests;
