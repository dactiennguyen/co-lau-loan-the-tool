//! Thông báo hẹn giờ của quản trị viên: lịch (một lần, mỗi N phút, hằng ngày), mốc cần gửi, kiểm dữ liệu
//! (docs/rules/admin.md#thông-báo-hẹn-giờ). Gửi (kênh chat Hệ Thống, thư) là việc của server.

mod messages;

pub use messages::AnnounceError;

use crate::chat;
use crate::common::time::{HOUR_MS, MINUTE_MS};

/// Mốc trễ hơn chừng này (server tắt lúc tới giờ) thì bỏ, không gửi bù: thông báo "8:00" không hiện lúc 20:00.
pub const LATE_MS: u64 = 10 * MINUTE_MS;
/// Lặp mỗi N phút: N trong khoảng này (5 phút tới 7 ngày).
pub const EVERY_MIN: u32 = 5;
pub const EVERY_MAX: u32 = 7 * 24 * 60;
/// Số thông báo hẹn giờ tối đa (cả bật lẫn tắt).
pub const MAX: usize = 100;
/// Như tin của server gõ ở terminal (`chat::ANNOUNCE_MAX_CHARS`): dài hơn thì từ chối thay vì cắt.
pub const TEXT_MAX: usize = chat::ANNOUNCE_MAX_CHARS;
/// Khoá chống trùng của thư gửi kèm: mỗi nhân vật nhận thư của một thông báo một lần.
pub const MAIL_KEY: &str = "announcement:";

const DAY_MS: u64 = 24 * HOUR_MS;
/// Giờ Việt Nam = UTC+7.
const VN_MS: u64 = 7 * HOUR_MS;

/// Cách lặp. Database lưu `repeat_kind` (`kind()`) và `repeat_value` (`value()`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Repeat {
    Once,
    /// Mỗi `mins` phút kể từ lúc bắt đầu.
    Every {
        mins: u32,
    },
    /// Mỗi ngày lúc `minute` (phút trong ngày, giờ Việt Nam), từ lúc bắt đầu.
    Daily {
        minute: u16,
    },
}

impl Repeat {
    pub fn kind(self) -> u8 {
        match self {
            Self::Once => 0,
            Self::Every { .. } => 1,
            Self::Daily { .. } => 2,
        }
    }

    pub fn value(self) -> u32 {
        match self {
            Self::Once => 0,
            Self::Every { mins } => mins,
            Self::Daily { minute } => minute.into(),
        }
    }

    pub fn from_parts(kind: u8, value: u32) -> Option<Self> {
        match kind {
            0 => Some(Self::Once),
            1 => Some(Self::Every { mins: value }),
            2 => u16::try_from(value)
                .ok()
                .map(|minute| Self::Daily { minute }),
            _ => None,
        }
    }
}

/// Một thông báo hẹn giờ (bảng `announcements`, migration 0045).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Announcement {
    pub id: u64,
    /// Đã làm sạch như tin của server (`clean`).
    pub text: String,
    /// ms Unix.
    pub start_at: u64,
    /// Chỉ khi lặp; `None` là không hết.
    pub end_at: Option<u64>,
    pub repeat: Repeat,
    /// Có thì gửi thêm thư tới mọi nhân vật một lần (lần gửi đầu), tiêu đề này, nội dung là `text`.
    pub mail_title: Option<String>,
    pub enabled: bool,
    /// Mốc lịch đã gửi gần nhất: không gửi lại mốc này, kể cả sau khi khởi động lại.
    pub last_slot: Option<u64>,
    /// Lúc gửi thật gần nhất (cả gửi tay).
    pub sent_at: Option<u64>,
    pub sent_count: u32,
    /// Lúc bắt đầu gửi thư; có rồi thì không gửi thư nữa.
    pub mailed_at: Option<u64>,
    pub created_by: String,
    pub created_at: u64,
    pub updated_by: String,
    pub updated_at: u64,
}

/// Trạng thái để hiện trên trang quản trị.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Status {
    /// Đã tắt.
    Off,
    /// Còn mốc sắp gửi (hay đang tới giờ).
    Waiting,
    /// Không còn mốc nào: đã gửi xong, quá giờ kết thúc, hay lỡ giờ (một lần, server tắt quá `LATE_MS`).
    Done,
}

impl Status {
    pub fn name(self) -> &'static str {
        match self {
            Self::Off => "off",
            Self::Waiting => "waiting",
            Self::Done => "done",
        }
    }
}

/// Làm sạch như tin của server (bỏ ký tự vô hình, gộp khoảng trắng); không cắt.
pub fn clean(text: &str) -> String {
    chat::squash(text)
}

/// `"HH:MM"` (giờ Việt Nam) → phút trong ngày.
pub fn parse_time(s: &str) -> Option<u16> {
    let (h, m) = s.trim().split_once(':')?;
    let digits = |x: &str| (1..=2).contains(&x.len()) && x.bytes().all(|b| b.is_ascii_digit());
    if !digits(h) || m.len() != 2 || !digits(m) {
        return None;
    }
    let (h, m): (u16, u16) = (h.parse().ok()?, m.parse().ok()?);
    (h < 24 && m < 60).then_some(h * 60 + m)
}

pub fn format_time(minute: u16) -> String {
    format!("{:02}:{:02}", minute / 60, minute % 60)
}

/// Mốc hằng ngày của ngày Việt Nam chứa `at`.
fn daily_slot(at: u64, minute: u16) -> u64 {
    let day = (at + VN_MS) / DAY_MS;
    (day * DAY_MS + minute as u64 * MINUTE_MS).saturating_sub(VN_MS)
}

/// Mốc lịch gần nhất ≤ `now` trong [bắt đầu, kết thúc], không xét đã gửi hay chưa.
pub fn slot_before(a: &Announcement, now: u64) -> Option<u64> {
    if now < a.start_at {
        return None;
    }
    let slot = match a.repeat {
        Repeat::Once => a.start_at,
        Repeat::Every { mins } => {
            let step = mins.max(1) as u64 * MINUTE_MS;
            a.start_at + (now - a.start_at) / step * step
        }
        Repeat::Daily { minute } => {
            let today = daily_slot(now, minute);
            let s = if today <= now { today } else { today - DAY_MS };
            if s < a.start_at {
                return None;
            }
            s
        }
    };
    a.end_at.is_none_or(|end| slot <= end).then_some(slot)
}

/// Mốc cần gửi lúc `now`: mốc gần nhất chưa gửi, trễ không quá `LATE_MS`. Không gửi bù các mốc đã qua.
pub fn due(a: &Announcement, now: u64) -> Option<u64> {
    if !a.enabled {
        return None;
    }
    let slot = slot_before(a, now)?;
    let fresh = a.last_slot.is_none_or(|last| last < slot);
    (fresh && now - slot <= LATE_MS).then_some(slot)
}

/// Mốc sẽ gửi tiếp theo (đang tới giờ thì là mốc đó), để hiện; `None` khi không còn.
pub fn next(a: &Announcement, now: u64) -> Option<u64> {
    if !a.enabled {
        return None;
    }
    if let Some(slot) = due(a, now) {
        return Some(slot);
    }
    let slot = match a.repeat {
        Repeat::Once => (a.start_at > now && a.last_slot.is_none()).then_some(a.start_at)?,
        Repeat::Every { mins } => {
            if now < a.start_at {
                a.start_at
            } else {
                let step = mins.max(1) as u64 * MINUTE_MS;
                a.start_at + ((now - a.start_at) / step + 1) * step
            }
        }
        Repeat::Daily { minute } => {
            // Mốc đầu tiên sau `now` và không trước lúc bắt đầu.
            let after = now.max(a.start_at.saturating_sub(1));
            let s = daily_slot(after, minute);
            if s > after {
                s
            } else {
                s + DAY_MS
            }
        }
    };
    a.end_at.is_none_or(|end| slot <= end).then_some(slot)
}

pub fn status(a: &Announcement, now: u64) -> Status {
    if !a.enabled {
        Status::Off
    } else if next(a, now).is_some() {
        Status::Waiting
    } else {
        Status::Done
    }
}

/// Kiểm một thông báo sắp lưu (tạo hay sửa) lúc `now`. `a.text` đã qua `clean`.
pub fn check(a: &Announcement, now: u64) -> Result<(), AnnounceError> {
    if a.text.is_empty() {
        return Err(AnnounceError::EmptyText);
    }
    if a.text.chars().count() > TEXT_MAX {
        return Err(AnnounceError::TextTooLong { max: TEXT_MAX });
    }
    match a.repeat {
        Repeat::Once if a.end_at.is_some() => return Err(AnnounceError::EndForOnce),
        Repeat::Once => {
            if a.enabled && a.last_slot.is_none() && a.start_at + LATE_MS < now {
                return Err(AnnounceError::StartPassed);
            }
        }
        Repeat::Every { mins } if !(EVERY_MIN..=EVERY_MAX).contains(&mins) => {
            return Err(AnnounceError::EveryRange {
                min: EVERY_MIN,
                max: EVERY_MAX,
            })
        }
        Repeat::Daily { minute } if minute >= 24 * 60 => return Err(AnnounceError::BadTime),
        Repeat::Every { .. } | Repeat::Daily { .. } => {}
    }
    if let Some(end) = a.end_at {
        if end <= a.start_at {
            return Err(AnnounceError::EndBeforeStart);
        }
        if a.enabled && end <= now {
            return Err(AnnounceError::EndPassed);
        }
    }
    if let Some(title) = &a.mail_title {
        let n = title.chars().count();
        if title.trim().is_empty() {
            return Err(AnnounceError::NeedMailTitle);
        }
        if n > crate::mail::TITLE_MAX {
            return Err(AnnounceError::MailTitleTooLong {
                max: crate::mail::TITLE_MAX,
            });
        }
    }
    Ok(())
}

#[cfg(test)]
mod tests;
