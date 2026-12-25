//! Lời của Mã quà tặng. Câu: `crates/i18n/locales/giftcode/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Nhập mã bị từ chối.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum GiftCodeError {
    /// [Đo G1]
    Used,
    /// [Đo G1]
    Unknown,
    /// Đang bị chặn hay nhập quá nhanh. [Đo G1]
    TooFast,
    /// [Đo G1: câu của client]
    Empty,
    Expired,
    LowLevel,
    NotYet,
    SoldOut,
    NotYours,
    /// Mã của lô (dùng một lần) đã có người dùng.
    Taken,
    Disabled,
    /// Mã chặn tài khoản clone (`no_clone`). Câu không nói chữ clone, để người chơi không biết mình bị đánh dấu.
    NotForClone,
}

impl Msg for GiftCodeError {
    fn key(&self) -> &'static str {
        match self {
            Self::Used => "giftcode.used",
            Self::Unknown => "giftcode.unknown",
            Self::TooFast => "giftcode.too_fast",
            Self::Empty => "giftcode.empty",
            Self::Expired => "giftcode.expired",
            Self::LowLevel => "giftcode.low_level",
            Self::NotYet => "giftcode.not_yet",
            Self::SoldOut => "giftcode.sold_out",
            Self::NotYours => "giftcode.not_yours",
            Self::Taken => "giftcode.taken",
            Self::Disabled => "giftcode.disabled",
            Self::NotForClone => "giftcode.not_for_clone",
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum GiftCodeNotice {
    /// [Đo G1]
    Redeemed,
}

impl Msg for GiftCodeNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Redeemed => "giftcode.redeemed",
        }
    }
}
