//! Lời của mã giới thiệu. Câu: `crates/i18n/locales/referral/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ReferralError {
    /// Mã giới thiệu đang tắt.
    Off,
    /// Đã nhập mã của người khác.
    Already,
    /// Tài khoản tạo đã quá `entry_days` ngày.
    TooLate {
        days: u32,
    },
    /// Không đúng dạng mã (`parse_code`).
    BadCode,
    NoPlayer,
    Own,
    /// Người đó đã nhập mã của mình.
    Mutual,
    SameDevice,
    /// Tài khoản chưa có nhân vật (nhập trên web).
    NoCharacter,
}

impl Msg for ReferralError {
    fn key(&self) -> &'static str {
        match self {
            Self::Off => "referral.off",
            Self::Already => "referral.already",
            Self::TooLate { .. } => "referral.too_late",
            Self::BadCode => "referral.bad_code",
            Self::NoPlayer => "referral.no_player",
            Self::Own => "referral.own",
            Self::Mutual => "referral.mutual",
            Self::SameDevice => "referral.same_device",
            Self::NoCharacter => "referral.no_character",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::TooLate { days } => vec![("days", days.to_string())],
            Self::Off
            | Self::Already
            | Self::BadCode
            | Self::NoPlayer
            | Self::Own
            | Self::Mutual
            | Self::SameDevice
            | Self::NoCharacter => Vec::new(),
        }
    }
}

/// Thông báo và thư quà (dịch lúc tạo thư); cộng thẳng thì thân thư là câu thông báo. `kim`: số đã viết thành chữ (`wallet::amount_text`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ReferralText {
    /// Vừa nhập mã của `name`.
    Entered {
        name: String,
    },
    MailTitle,
    /// Thư cho người giới thiệu; `name` là người nhập mã.
    MailInviter {
        name: String,
        kim: String,
    },
    /// Thư cho người nhập mã; `name` là người giới thiệu.
    MailInvitee {
        name: String,
        kim: String,
    },
}

impl Msg for ReferralText {
    fn key(&self) -> &'static str {
        match self {
            Self::Entered { .. } => "referral.entered",
            Self::MailTitle => "referral.mail.title",
            Self::MailInviter { .. } => "referral.mail.inviter",
            Self::MailInvitee { .. } => "referral.mail.invitee",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::MailTitle => Vec::new(),
            Self::Entered { name } => vec![("name", name.clone())],
            Self::MailInviter { name, kim } | Self::MailInvitee { name, kim } => {
                vec![("name", name.clone()), ("kim", kim.clone())]
            }
        }
    }
}
