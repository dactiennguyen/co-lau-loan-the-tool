//! Lời của thanh vàng. Câu: `crates/i18n/locales/gold-bar/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;
use crate::wallet::Currency;

/// `amount`: số tiền đã viết thành chữ (`wallet::amount_text`); `currency`: tên tiền (`names.currency.*`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum GoldBarNotice {
    /// Một lần đổi.
    Exchanged { amount: String, currency: Currency },
    /// Nhiều lần đổi cùng mức thưởng sau một trận; `amount` là tổng.
    ExchangedMany {
        times: u32,
        amount: String,
        currency: Currency,
    },
    /// Thanh đầy mà tiền thưởng đã ở mức tối đa: chưa đổi, điểm giữ trong thanh.
    WalletFull { currency: Currency },
}

impl Msg for GoldBarNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Exchanged { .. } => "gold-bar.exchanged",
            Self::ExchangedMany { .. } => "gold-bar.exchanged_many",
            Self::WalletFull { .. } => "gold-bar.wallet_full",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Exchanged { amount, .. } => vec![("amount", amount.clone())],
            Self::ExchangedMany { times, amount, .. } => {
                vec![("times", times.to_string()), ("amount", amount.clone())]
            }
            Self::WalletFull { .. } => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Exchanged { currency, .. }
            | Self::ExchangedMany { currency, .. }
            | Self::WalletFull { currency } => vec![("currency", Box::new(*currency))],
        }
    }
}
