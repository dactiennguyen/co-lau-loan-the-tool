//! Lời của khoá đồ. Câu: `crates/i18n/locales/pin_lock/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum PinLockError {
    /// Làm việc mất đồ hay tiền khi đồ đang khoá.
    Locked,
    /// Nhận lời khiêu chiến có phần thưởng mà đồ của người mời đang khoá.
    FoeLocked {
        name: String,
    },
    /// Mã không phải đúng 4 chữ số.
    PinForm,
    /// Mã mới quá dễ đoán.
    PinWeak,
    PinWrong {
        left: u32,
    },
    /// Nhập sai quá nhiều, còn bị chặn (từ một giờ trở xuống).
    BlockedMinutes {
        minutes: u64,
    },
    BlockedHours {
        hours: u64,
    },
    /// Đặt mã khi đã có mã.
    HasPin,
    /// Mở khoá, đổi, bỏ mã khi chưa đặt mã (quản trị viên vừa gỡ).
    NoPin,
    /// Quên mã mà Gmail chưa xác minh.
    NoGmail,
    /// Quên mã mà Gmail mới xác minh sau khi đặt mã.
    GmailNewer,
    /// Quên mã lúc server chưa gửi được thư.
    EmailOff,
    /// Giờ tự khoá ngoài khoảng cho phép (client không gửi số này).
    AutoRange,
}

impl Msg for PinLockError {
    fn key(&self) -> &'static str {
        match self {
            Self::Locked => "pin_lock.locked",
            Self::FoeLocked { .. } => "pin_lock.foe_locked",
            Self::PinForm => "pin_lock.pin_form",
            Self::PinWeak => "pin_lock.pin_weak",
            Self::PinWrong { .. } => "pin_lock.pin_wrong",
            Self::BlockedMinutes { .. } => "pin_lock.blocked_minutes",
            Self::BlockedHours { .. } => "pin_lock.blocked_hours",
            Self::HasPin => "pin_lock.has_pin",
            Self::NoPin => "pin_lock.no_pin",
            Self::NoGmail => "pin_lock.no_gmail",
            Self::GmailNewer => "pin_lock.gmail_newer",
            Self::EmailOff => "pin_lock.email_off",
            Self::AutoRange => "pin_lock.auto_range",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::FoeLocked { name } => vec![("name", name.clone())],
            Self::PinWrong { left } => vec![("left", left.to_string())],
            Self::BlockedMinutes { minutes } => vec![("minutes", minutes.to_string())],
            Self::BlockedHours { hours } => vec![("hours", hours.to_string())],
            _ => vec![],
        }
    }
}

/// Báo làm được, trong gói PinLock.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum PinLockNotice {
    UnlockedHours {
        hours: u32,
    },
    UnlockedMinutes {
        minutes: u32,
    },
    /// Mở khoá khi đã tắt tự khoá.
    UnlockedKept,
    Closed,
    PinSet {
        hours: u32,
    },
    PinChanged,
    PinRemoved,
    CodeSent {
        email: String,
    },
    AutoHours {
        hours: u32,
    },
    AutoMinutes {
        minutes: u32,
    },
    AutoOff,
}

impl PinLockNotice {
    /// Vừa mở khoá, tự khoá sau `minutes` phút (0: không tự khoá).
    pub fn unlocked(minutes: u32) -> Self {
        match minutes {
            0 => Self::UnlockedKept,
            m if m % 60 == 0 => Self::UnlockedHours { hours: m / 60 },
            minutes => Self::UnlockedMinutes { minutes },
        }
    }

    /// Vừa chọn giờ tự khoá.
    pub fn auto(minutes: u32) -> Self {
        match minutes {
            0 => Self::AutoOff,
            m if m % 60 == 0 => Self::AutoHours { hours: m / 60 },
            minutes => Self::AutoMinutes { minutes },
        }
    }
}

impl Msg for PinLockNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::UnlockedHours { .. } => "pin_lock.unlocked_hours",
            Self::UnlockedMinutes { .. } => "pin_lock.unlocked_minutes",
            Self::UnlockedKept => "pin_lock.unlocked_kept",
            Self::Closed => "pin_lock.closed",
            Self::PinSet { .. } => "pin_lock.pin_set",
            Self::PinChanged => "pin_lock.pin_changed",
            Self::PinRemoved => "pin_lock.pin_removed",
            Self::CodeSent { .. } => "pin_lock.code_sent",
            Self::AutoHours { .. } => "pin_lock.auto_hours",
            Self::AutoMinutes { .. } => "pin_lock.auto_minutes",
            Self::AutoOff => "pin_lock.auto_off",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::UnlockedHours { hours } | Self::PinSet { hours } | Self::AutoHours { hours } => {
                vec![("hours", hours.to_string())]
            }
            Self::UnlockedMinutes { minutes } | Self::AutoMinutes { minutes } => {
                vec![("minutes", minutes.to_string())]
            }
            Self::CodeSent { email } => vec![("email", email.clone())],
            _ => vec![],
        }
    }
}

/// Chữ trong thư mã đặt lại mã kho; lời chào và dòng cuối dùng chung `RecoverMail`.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum PinLockMail {
    Subject,
    Heading,
    Intro { character: String },
    Expires { minutes: u64 },
    Ignore,
}

impl Msg for PinLockMail {
    fn key(&self) -> &'static str {
        match self {
            Self::Subject => "pin_lock.mail.subject",
            Self::Heading => "pin_lock.mail.heading",
            Self::Intro { .. } => "pin_lock.mail.intro",
            Self::Expires { .. } => "pin_lock.mail.expires",
            Self::Ignore => "pin_lock.mail.ignore",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Intro { character } => vec![("character", character.clone())],
            Self::Expires { minutes } => vec![("minutes", minutes.to_string())],
            _ => vec![],
        }
    }
}
