//! Khoá đồ: mã 4 số giữ đồ trong túi, Kho đồ và tiền. Đang khoá thì không làm được việc nào làm mất đồ hay tiền; đánh quái, tự
//! động, dùng bình, sửa bằng búa, mặc đồ vẫn như thường. Luật: docs/rules/pin-lock.md
//!
//! Các hàm nhập mã trả lỗi **sau khi** đã ghi số lần sai vào nhân vật: bên gọi phải lưu nhân vật cả khi có lỗi (không trả
//! `Err` cho `act()`), không thì dò mã được mãi.

mod config;
mod messages;

pub(crate) use config::problems;
pub use config::{PinLockRules, OPEN_HOURS_MAX};
pub use messages::{PinLockError, PinLockMail, PinLockNotice};

use std::ops::RangeInclusive;

use crate::common::time::{HOUR_MS, MINUTE_MS, SECOND_MS};
use crate::data::Catalog;
use crate::model::{Character, PinLock, Player};

pub const PIN_LEN: usize = 4;
/// Số phút tự khoá người chơi chọn được; 0 là không tự khoá.
const AUTO_MINUTES: RangeInclusive<u32> = 5..=7 * 24 * 60;
/// `PinLock::open_until` khi không tự khoá: cột BIGINT giữ được.
const NEVER: u64 = i64::MAX as u64;
/// Sai chừng này lần liền thì chặn nhập một lúc.
pub const TRIES: u32 = 5;
/// Thời gian chặn của lần thứ nhất, thứ hai, từ lần thứ ba; nhập đúng thì tính lại từ đầu.
const BLOCKS: [u64; 3] = [15 * MINUTE_MS, HOUR_MS, 24 * HOUR_MS];

/// Băm mã với muối (server đặt thuật toán: `core` không có thư viện băm).
pub type Hasher = fn(&str, &[u8; 16]) -> [u8; 32];

/// Ai đang thao tác, lúc nào.
#[derive(Clone, Copy)]
pub struct At<'a> {
    pub now: u64,
    /// Mã máy đã băm của kết nối (docs/rules/device.md#thông-tin-máy), hay mã tạm của phiên khi client chưa báo.
    pub device: &'a str,
    pub hash: Hasher,
}

/// Trạng thái gửi cho client, và cho trang quản trị.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum LockState {
    /// Chưa đặt mã: mọi việc làm được.
    Unset,
    Locked,
    /// Đã nhập đúng mã trên máy này, tự khoá sau chừng này giây; `None`: không tự khoá.
    Open {
        secs: Option<u64>,
    },
}

pub fn state(lock: Option<&PinLock>, now: u64, device: &str) -> LockState {
    match lock {
        None => LockState::Unset,
        Some(l) if now < l.open_until && l.device == device => LockState::Open {
            secs: (l.open_until != NEVER).then(|| (l.open_until - now).div_ceil(SECOND_MS)),
        },
        Some(_) => LockState::Locked,
    }
}

/// Đồ đang khoá trên mọi máy (xét nhân vật của người khác, không biết họ đang ở máy nào).
pub fn closed(c: &Character, now: u64) -> bool {
    c.pin_lock.as_ref().is_some_and(|l| now >= l.open_until)
}

/// Số lần còn được nhập sai trước khi bị chặn, và số giây còn bị chặn.
pub fn tries(lock: Option<&PinLock>, now: u64) -> (u32, u64) {
    lock.map_or((TRIES, 0), |l| {
        (
            TRIES - l.fails % TRIES,
            l.blocked_until.saturating_sub(now).div_ceil(SECOND_MS),
        )
    })
}

fn well_formed(pin: &str) -> Result<(), PinLockError> {
    (pin.len() == PIN_LEN && pin.bytes().all(|c| c.is_ascii_digit()))
        .then_some(())
        .ok_or(PinLockError::PinForm)
}

/// Mã mới: đúng 4 số, không phải bốn số giống nhau hay dãy liền nhau (0123, 9876).
pub fn check_new(pin: &str) -> Result<(), PinLockError> {
    well_formed(pin)?;
    let run = |step: i16| {
        pin.as_bytes()
            .windows(2)
            .all(|w| i16::from(w[1]) - i16::from(w[0]) == step)
    };
    if run(0) || run(1) || run(-1) {
        return Err(PinLockError::PinWeak);
    }
    Ok(())
}

fn blocked(left_ms: u64) -> PinLockError {
    if left_ms > HOUR_MS {
        PinLockError::BlockedHours {
            hours: left_ms.div_ceil(HOUR_MS),
        }
    } else {
        PinLockError::BlockedMinutes {
            minutes: left_ms.div_ceil(MINUTE_MS),
        }
    }
}

/// Kiểm mã đang dùng; sai thì đếm, đủ `TRIES` thì chặn.
fn check(p: &mut Player, pin: &str, at: &At) -> Result<(), PinLockError> {
    let lock = p.character.pin_lock.as_mut().ok_or(PinLockError::NoPin)?;
    if at.now < lock.blocked_until {
        return Err(blocked(lock.blocked_until - at.now));
    }
    well_formed(pin)?;
    if (at.hash)(pin, &lock.salt) == lock.hash {
        (lock.fails, lock.blocked_until) = (0, 0);
        return Ok(());
    }
    lock.fails = lock.fails.saturating_add(1);
    if lock.fails % TRIES != 0 {
        return Err(PinLockError::PinWrong {
            left: TRIES - lock.fails % TRIES,
        });
    }
    let nth = (lock.fails / TRIES - 1) as usize;
    let wait = BLOCKS[nth.min(BLOCKS.len() - 1)];
    lock.blocked_until = at.now + wait;
    Err(blocked(wait))
}

/// Số phút từ lúc nhập đúng mã tới lúc tự khoá, 0 là không tự khoá: người chơi chọn, chưa chọn thì theo cấu hình.
pub fn auto_minutes(cat: &Catalog, lock: Option<&PinLock>) -> u32 {
    lock.and_then(|l| l.auto_minutes)
        .unwrap_or(cat.pin_lock.open_hours * 60)
}

impl PinLock {
    /// Mở khoá trên máy đang thao tác tới hết giờ.
    fn open(&mut self, cat: &Catalog, at: &At) {
        self.open_until = match auto_minutes(cat, Some(self)) {
            0 => NEVER,
            m => at.now + u64::from(m) * MINUTE_MS,
        };
        self.device = at.device.to_string();
    }
}

/// Mã mới, đồ đang mở. Đổi hay đặt lại mã thì giữ giờ tự khoá đã chọn.
fn fresh(cat: &Catalog, p: &Player, pin: &str, salt: [u8; 16], at: &At) -> PinLock {
    let old = p.character.pin_lock.as_ref();
    let mut lock = PinLock {
        salt,
        hash: (at.hash)(pin, &salt),
        set_at: at.now,
        auto_minutes: old.and_then(|l| l.auto_minutes),
        open_until: 0,
        device: String::new(),
        fails: 0,
        blocked_until: 0,
    };
    lock.open(cat, at);
    lock
}

/// Nhập mã: đúng thì đồ mở khoá trên máy này tới hết giờ.
pub fn unlock(cat: &Catalog, p: &mut Player, pin: &str, at: &At) -> Result<(), PinLockError> {
    check(p, pin, at)?;
    if let Some(l) = &mut p.character.pin_lock {
        l.open(cat, at);
    }
    Ok(())
}

/// Chọn giờ tự khoá, 0 là tắt: luôn hỏi mã, kể cả khi đang mở, để người cầm máy đang mở không tắt được. Đồ mở lại từ bây giờ.
pub fn set_auto(
    cat: &Catalog,
    p: &mut Player,
    pin: &str,
    minutes: u32,
    at: &At,
) -> Result<(), PinLockError> {
    if minutes != 0 && !AUTO_MINUTES.contains(&minutes) {
        return Err(PinLockError::AutoRange);
    }
    check(p, pin, at)?;
    if let Some(l) = &mut p.character.pin_lock {
        l.auto_minutes = Some(minutes);
        l.open(cat, at);
    }
    Ok(())
}

/// Khoá ngay, không cần mã.
pub fn close(p: &mut Player) -> Result<(), PinLockError> {
    let lock = p.character.pin_lock.as_mut().ok_or(PinLockError::NoPin)?;
    lock.open_until = 0;
    Ok(())
}

/// Đặt mã lần đầu; đồ đang mở tới hết giờ.
pub fn set(
    cat: &Catalog,
    p: &mut Player,
    pin: &str,
    salt: [u8; 16],
    at: &At,
) -> Result<(), PinLockError> {
    if p.character.pin_lock.is_some() {
        return Err(PinLockError::HasPin);
    }
    check_new(pin)?;
    p.character.pin_lock = Some(fresh(cat, p, pin, salt, at));
    Ok(())
}

/// Đổi mã: luôn hỏi mã cũ, kể cả khi đang mở.
pub fn change(
    cat: &Catalog,
    p: &mut Player,
    old: &str,
    new: &str,
    salt: [u8; 16],
    at: &At,
) -> Result<(), PinLockError> {
    check_new(new)?;
    check(p, old, at)?;
    p.character.pin_lock = Some(fresh(cat, p, new, salt, at));
    Ok(())
}

/// Bỏ khoá: luôn hỏi mã, kể cả khi đang mở.
pub fn remove(p: &mut Player, pin: &str, at: &At) -> Result<(), PinLockError> {
    check(p, pin, at)?;
    p.character.pin_lock = None;
    Ok(())
}

/// Gmail của tài khoản lấy lại được mã khoá đồ không. Phải xác minh từ trước khi đặt mã đang dùng: người lấy được mật khẩu của
/// tài khoản chưa xác minh gắn được Gmail của họ, nên Gmail xác minh sau không chứng minh được gì.
pub fn gmail_ok(lock: &PinLock, verified_at: Option<u64>) -> Result<(), PinLockError> {
    match verified_at {
        None => Err(PinLockError::NoGmail),
        Some(t) if t > lock.set_at => Err(PinLockError::GmailNewer),
        Some(_) => Ok(()),
    }
}

/// Được xin mã qua Gmail không: đã đặt mã, Gmail dùng được (`gmail_ok`).
pub fn can_reset(p: &Player, verified_at: Option<u64>) -> Result<(), PinLockError> {
    let lock = p.character.pin_lock.as_ref().ok_or(PinLockError::NoPin)?;
    gmail_ok(lock, verified_at)
}

/// Quên mã: người gọi đã kiểm mã gửi tới Gmail. Bỏ cả lần chặn đang có.
pub fn reset(
    cat: &Catalog,
    p: &mut Player,
    pin: &str,
    salt: [u8; 16],
    at: &At,
    verified_at: Option<u64>,
) -> Result<(), PinLockError> {
    can_reset(p, verified_at)?;
    check_new(pin)?;
    p.character.pin_lock = Some(fresh(cat, p, pin, salt, at));
    Ok(())
}

#[cfg(test)]
mod tests;
