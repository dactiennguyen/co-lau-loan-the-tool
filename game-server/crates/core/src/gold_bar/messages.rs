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
    /// Như `Exchanged`, thưởng nằm trong thư (`GoldBarRules::via_mail`).
    Mailed { amount: String, currency: Currency },
    /// Như `ExchangedMany`, thưởng nằm trong thư.
    MailedMany {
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
            Self::Mailed { .. } => "gold-bar.mailed",
            Self::MailedMany { .. } => "gold-bar.mailed_many",
            Self::WalletFull { .. } => "gold-bar.wallet_full",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Exchanged { amount, .. } | Self::Mailed { amount, .. } => {
                vec![("amount", amount.clone())]
            }
            Self::ExchangedMany { times, amount, .. } | Self::MailedMany { times, amount, .. } => {
                vec![("times", times.to_string()), ("amount", amount.clone())]
            }
            Self::WalletFull { .. } => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Exchanged { currency, .. }
            | Self::ExchangedMany { currency, .. }
            | Self::Mailed { currency, .. }
            | Self::MailedMany { currency, .. }
            | Self::WalletFull { currency } => vec![("currency", Box::new(*currency))],
        }
    }
}

/// Chữ của thư mang thưởng (ghi vào database lúc gửi); `times`: số lần đổi ra loại tiền của thư sau trận đó.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum GoldBarText {
    MailTitle,
    MailBody { times: u32 },
}

impl Msg for GoldBarText {
    fn key(&self) -> &'static str {
        match self {
            Self::MailTitle => "gold-bar.mail_title",
            Self::MailBody { .. } => "gold-bar.mail_body",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::MailTitle => Vec::new(),
            Self::MailBody { times } => vec![("times", times.to_string())],
        }
    }
}
