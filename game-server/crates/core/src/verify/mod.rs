//! Xác minh Gmail (docs/rules/verify.md): tài khoản chưa xác minh phải nhập mã 6 số gửi tới Gmail lúc đăng nhập game.
//! Luật đặt trên trang quản trị (trang Xác minh Gmail, tách khỏi Gửi email). Ở đây chỉ có luật, kiểm cấu hình và khoá
//! gộp các cách viết của một hòm Gmail; gửi thư, giữ mã và chặn đăng nhập ở `game_server::verify`.

use std::collections::{HashMap, VecDeque};
use std::hash::Hash;

use serde::{Deserialize, Serialize};

use crate::common::time::{HOUR_MS, MINUTE_MS, SECOND_MS};
use crate::recover::CodeLimits;
use crate::rules::{check_email, normalize_email, AccountError, GMAIL_DOMAIN};

mod messages;
#[cfg(test)]
mod tests;

pub use messages::{VerifyError, VerifyMail, VerifyNotice};

/// Ngưỡng các ô số của trang quản trị: `(tên ô, ít nhất, nhiều nhất)`.
pub const ACCOUNTS_PER_GMAIL: (u64, u64) = (0, 100);
pub const RESEND_SECS: (u64, u64) = (30, 600);
pub const SENDS_PER_HOUR: (u64, u64) = (1, 20);
pub const SENDS_PER_IP_HOUR: (u64, u64) = (0, 1_000);
pub const WRONG_MAX: (u64, u64) = (3, 10);
pub const CODE_MINUTES: (u64, u64) = (5, 60);
/// Đổi Gmail trên web: hai lần cách nhau ít nhất chừng này, tính từ lần xác minh gần nhất (đổi xong là đã xác minh)
/// [project đặt 18/12, chống chiếm nick đổi đi đổi lại].
pub const CHANGE_EVERY_MS: u64 = 24 * HOUR_MS;
/// Bảng lớn hơn chừng này thì dọn các dòng đã hết lượt trong giờ.
const KEYS_MAX: usize = 10_000;

/// Luật xác minh Gmail [project đặt, chủ game chọn 14/12]. Mặc định tắt.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(default, deny_unknown_fields, rename_all = "camelCase")]
pub struct VerifyRules {
    /// Công tắc. Chỉ có tác dụng khi phần Gửi email cũng đang bật (`game_server::verify::active`).
    pub enabled: bool,
    /// `true`: chưa xác minh thì không vào được game. `false`: chỉ nhắc, có nút Để sau.
    pub required: bool,
    /// Một hòm Gmail xác minh được cho tối đa chừng này tài khoản; 0: không giới hạn.
    pub accounts_per_gmail: u32,
    /// Hai lần gửi mã cho một tài khoản cách nhau ít nhất chừng này giây.
    pub resend_secs: u64,
    /// Một tài khoản nhận tối đa chừng này thư mỗi giờ.
    pub sends_per_hour: u32,
    /// Một địa chỉ IP xin tối đa chừng này thư mỗi giờ (mọi tài khoản cộng lại); 0: không giới hạn.
    pub sends_per_ip_hour: u32,
    /// Nhập sai chừng này lần thì mã bỏ, phải gửi mã mới.
    pub wrong_max: u32,
    /// Mã dùng được trong chừng này phút.
    pub code_minutes: u64,
}

impl Default for VerifyRules {
    fn default() -> Self {
        Self {
            enabled: false,
            required: true,
            accounts_per_gmail: 1,
            resend_secs: 60,
            sends_per_hour: 5,
            sends_per_ip_hour: 60,
            wrong_max: 5,
            code_minutes: 15,
        }
    }
}

impl VerifyRules {
    /// Ô đầu tiên sai ngưỡng.
    pub fn check(&self) -> Result<(), VerifyError> {
        let fields = [
            (
                "accountsPerGmail",
                self.accounts_per_gmail.into(),
                ACCOUNTS_PER_GMAIL,
            ),
            ("resendSecs", self.resend_secs, RESEND_SECS),
            ("sendsPerHour", self.sends_per_hour.into(), SENDS_PER_HOUR),
            (
                "sendsPerIpHour",
                self.sends_per_ip_hour.into(),
                SENDS_PER_IP_HOUR,
            ),
            ("wrongMax", self.wrong_max.into(), WRONG_MAX),
            ("codeMinutes", self.code_minutes, CODE_MINUTES),
        ];
        for (field, value, (min, max)) in fields {
            if !(min..=max).contains(&value) {
                return Err(VerifyError::OutOfRange {
                    field: field.into(),
                    min,
                    max,
                });
            }
        }
        Ok(())
    }

    pub fn limits(&self) -> CodeLimits {
        CodeLimits {
            ttl_ms: self.code_minutes * MINUTE_MS,
            resend_ms: self.resend_secs * SECOND_MS,
            sends_per_hour: self.sends_per_hour as usize,
            wrong_max: self.wrong_max,
            // Giới hạn theo ngày chỉ có ở Quên mật khẩu (`CodeLimits::recover`).
            sends_per_day: 0,
            wrong_per_day: 0,
        }
    }
}

/// Giờ còn phải chờ (làm tròn lên) để đổi Gmail trên web; 0: đổi được ngay. `verified_at`: lúc xác minh gần nhất.
pub fn change_wait_hours(verified_at: Option<u64>, now: u64) -> u64 {
    verified_at
        .map(|at| (at + CHANGE_EVERY_MS).saturating_sub(now))
        .unwrap_or(0)
        .div_ceil(HOUR_MS)
}

/// Gmail của tài khoản (hay quản trị viên vừa gõ), đã chuẩn hoá. Luật như lúc đăng ký (`check_email`): chỉ `@gmail.com`, không có dấu
/// `+` (`a+1@gmail.com` bị từ chối).
pub fn check_gmail(typed: &str) -> Result<String, AccountError> {
    let email = normalize_email(typed);
    match check_email(&email) {
        Some(e) => Err(e),
        None => Ok(email),
    }
}

/// Khoá của hòm Gmail: Gmail bỏ qua dấu chấm và phần sau dấu `+` trước `@`, nên `a.b@gmail.com`, `ab+1@gmail.com` và
/// `ab@gmail.com` cùng một hòm, cùng một khoá.
pub fn gmail_key(email: &str) -> String {
    let email = normalize_email(email);
    let local = email.strip_suffix(GMAIL_DOMAIN).unwrap_or(&email);
    let local = local.split('+').next().unwrap_or_default();
    let mut key: String = local.chars().filter(|c| *c != '.').collect();
    key.push_str(GMAIL_DOMAIN);
    key
}

/// Số thư đã gửi trong giờ qua theo khoá: địa chỉ IP xin mã, hay hòm Gmail nhận mã (`gmail_key`).
#[derive(Debug)]
pub struct HourlySends<K> {
    sent: HashMap<K, VecDeque<u64>>,
}

impl<K> Default for HourlySends<K> {
    fn default() -> Self {
        Self {
            sent: HashMap::new(),
        }
    }
}

impl<K: Eq + Hash> HourlySends<K> {
    /// Giây phải chờ để `key` gửi thêm được (0: gửi được); không ghi gì. `max` 0: không giới hạn.
    pub fn wait(&self, key: &K, max: u32, now: u64) -> u64 {
        let Some(sends) = self.sent.get(key).filter(|_| max > 0) else {
            return 0;
        };
        let fresh: Vec<u64> = sends
            .iter()
            .copied()
            .filter(|t| now.saturating_sub(*t) < HOUR_MS)
            .collect();
        match fresh.len().checked_sub(max as usize) {
            // Chờ tới khi lượt cũ nhất còn tính ra khỏi giờ (admin vừa hạ `max` thì chờ thêm phần dư).
            Some(over) => (fresh[over] + HOUR_MS)
                .saturating_sub(now)
                .div_ceil(SECOND_MS)
                .max(1),
            None => 0,
        }
    }

    /// Còn chỗ cho `key` không: bảng đầy thì dọn các dòng đã hết lượt trong giờ, vẫn đầy thì không nhận khoá mới.
    pub fn room(&mut self, key: &K, now: u64) -> bool {
        if self.sent.len() >= KEYS_MAX && !self.sent.contains_key(key) {
            self.sent.retain(|_, sends| {
                sends
                    .back()
                    .is_some_and(|t| now.saturating_sub(*t) < HOUR_MS)
            });
        }
        self.sent.len() < KEYS_MAX || self.sent.contains_key(key)
    }

    /// Ghi một lượt gửi.
    pub fn add(&mut self, key: K, now: u64) {
        let sends = self.sent.entry(key).or_default();
        sends.retain(|t| now.saturating_sub(*t) < HOUR_MS);
        sends.push_back(now);
    }
}
