//! Chống lập nick hàng loạt (docs/rules/register-guard.md) [project đặt 22/12, sau đợt bot lập 154 nick]: mã xác nhận
//! (captcha) vẽ bằng code khi đăng ký trong game hay trên web, và giới hạn số nick mới theo IP, theo dải IP, cả server
//! trong một giờ. Luật đặt trên trang quản trị (Hệ thống › Chống lập nick), mặc định captcha tắt. Ở đây chỉ có luật, kiểm
//! cấu hình, dải IP, vẽ ảnh; giữ mã đang chờ và chặn đăng ký ở `game_server::register_guard`. Cùng bảng luật còn có mã
//! xác nhận khi đăng nhập và chặn dò mật khẩu (số lần sai theo IP, theo tài khoản: `FailWindow`).

use std::net::IpAddr;

use serde::{Deserialize, Serialize};

use crate::common::time::MINUTE_MS;
use crate::rng::Rng;

mod fails;
mod image;
mod messages;
#[cfg(test)]
mod tests;

pub use fails::FailWindow;
pub use image::{encode_png, render, Canvas};
pub use messages::GuardError;

/// Ký tự của mã: chữ in hoa và số, bỏ các chữ dễ nhầm (0 O, 1 I L).
pub const ALPHABET: &[u8] = b"ABCDEFGHJKMNPQRSTUVWXYZ23456789";

/// Ngưỡng các ô số của trang quản trị: `(ít nhất, nhiều nhất)`.
pub const SUSPICIOUS_AFTER: (u64, u64) = (1, 50);
pub const CAPTCHA_LENGTH: (u64, u64) = (4, 8);
pub const CAPTCHA_SECS: (u64, u64) = (30, 600);
pub const PER_IP_HOUR: (u64, u64) = (0, 100);
pub const PER_SUBNET_HOUR: (u64, u64) = (0, 500);
pub const TOTAL_HOUR: (u64, u64) = (0, 10_000);
pub const LOGIN_FAILS_AFTER: (u64, u64) = (1, 50);
pub const LOGIN_IP_FAILS: (u64, u64) = (0, 1000);
pub const LOGIN_ACCOUNT_FAILS: (u64, u64) = (0, 1000);
pub const LOGIN_LOCK_MINUTES: (u64, u64) = (1, 1440);

/// Khi nào hỏi mã (lúc captcha đang bật cho đường đó).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum CaptchaWhen {
    /// Mọi lần đăng ký.
    #[default]
    Always,
    /// Chỉ khi dải IP (`subnet_key`) đã lập từ `suspicious_after` nick trong giờ qua.
    Suspicious,
}

/// Khi nào hỏi mã lúc đăng nhập (lúc captcha đăng nhập đang bật cho đường đó) [project đặt 23/12].
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum LoginWhen {
    /// Mọi lần đăng nhập (trong game: trừ lần kèm vé còn hạn).
    Always,
    /// Chỉ khi IP đã đăng nhập sai từ `login_fails_after` lần trong giờ qua.
    #[default]
    AfterFails,
}

/// Luật chống lập nick [project đặt]. Không có dòng nào trong database thì dùng mặc định: tắt hết (captcha tắt, không giới
/// hạn theo database; giới hạn cũ `GAME_REGISTERS_PER_IP` trong bộ nhớ vẫn chạy).
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
// Không `deny_unknown_fields`: dòng đã lưu từ bản server mới hơn (thêm ô) vẫn đọc được khi lùi bản, server không
// dừng lúc khởi động. Trang quản trị kiểm ô lạ ở DTO của nó.
#[serde(default, rename_all = "camelCase")]
pub struct GuardRules {
    /// Hỏi mã khi đăng ký trong game. Bản game cũ (chưa có ô mã) thì không đăng ký được khi bật.
    pub captcha_game: bool,
    /// Hỏi mã khi đăng ký trên web.
    pub captcha_web: bool,
    pub captcha_when: CaptchaWhen,
    /// `Suspicious`: hỏi mã khi dải IP đã lập từ chừng này nick trong giờ qua.
    pub suspicious_after: u32,
    /// Số ký tự của mã.
    pub captcha_length: u32,
    /// Mã dùng được trong chừng này giây.
    pub captcha_secs: u64,
    /// Nick mới mỗi IP mỗi giờ; 0: không giới hạn.
    pub per_ip_hour: u32,
    /// Nick mới mỗi dải IP (`subnet_key`) mỗi giờ; 0: không giới hạn.
    pub per_subnet_hour: u32,
    /// Nick mới cả server mỗi giờ; 0: không giới hạn.
    pub total_hour: u32,
    /// Hỏi mã khi đăng nhập trong game [project đặt 23/12]. Bản game chưa có ô mã đăng nhập thì không đăng nhập được lúc bị hỏi.
    pub captcha_login_game: bool,
    /// Hỏi mã khi đăng nhập trên web.
    pub captcha_login_web: bool,
    pub login_when: LoginWhen,
    /// `AfterFails`: hỏi mã khi IP đã đăng nhập sai từ chừng này lần trong giờ qua.
    pub login_fails_after: u32,
    /// Chặn dò mật khẩu (docs/rules/register-guard.md#chặn-dò-mật-khẩu), luôn chạy, không phụ thuộc công tắc captcha: một
    /// IP sai tên hay mật khẩu đủ chừng này lần trong `login_lock_minutes` thì lần đăng nhập từ IP đó bị từ chối tới
    /// khi lần sai cũ ra khỏi khoảng, trừ lần kèm vé còn hạn của tài khoản đang đăng nhập và lần bằng mã ghi nhớ máy
    /// đúng (nhiều người chơi chung một IP của nhà mạng); 0: không giới hạn theo IP.
    pub login_ip_fails: u32,
    /// Như trên, đếm theo tài khoản (mọi IP cộng lại), cùng hai ngoại lệ; 0: không giới hạn theo tài khoản.
    pub login_account_fails: u32,
    /// Khoảng đếm của hai giới hạn trên, phút.
    pub login_lock_minutes: u32,
}

impl Default for GuardRules {
    fn default() -> Self {
        Self {
            captcha_game: false,
            captcha_web: false,
            captcha_when: CaptchaWhen::Always,
            suspicious_after: 1,
            captcha_length: 5,
            captcha_secs: 120,
            per_ip_hour: 0,
            per_subnet_hour: 0,
            total_hour: 0,
            captcha_login_game: false,
            captcha_login_web: false,
            login_when: LoginWhen::AfterFails,
            login_fails_after: 3,
            login_ip_fails: 30,
            login_account_fails: 10,
            login_lock_minutes: 15,
        }
    }
}

/// Đường đăng ký.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Channel {
    Game,
    Web,
}

/// Số nick đã lập trong giờ qua: cùng IP, cùng dải IP, cả server.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct SignupCounts {
    pub ip: u64,
    pub subnet: u64,
    pub total: u64,
}

impl GuardRules {
    /// Ô đầu tiên sai ngưỡng.
    pub fn check(&self) -> Result<(), GuardError> {
        let fields = [
            (
                "suspiciousAfter",
                self.suspicious_after.into(),
                SUSPICIOUS_AFTER,
            ),
            ("captchaLength", self.captcha_length.into(), CAPTCHA_LENGTH),
            ("captchaSecs", self.captcha_secs, CAPTCHA_SECS),
            ("perIpHour", self.per_ip_hour.into(), PER_IP_HOUR),
            (
                "perSubnetHour",
                self.per_subnet_hour.into(),
                PER_SUBNET_HOUR,
            ),
            ("totalHour", self.total_hour.into(), TOTAL_HOUR),
            (
                "loginFailsAfter",
                self.login_fails_after.into(),
                LOGIN_FAILS_AFTER,
            ),
            ("loginIpFails", self.login_ip_fails.into(), LOGIN_IP_FAILS),
            (
                "loginAccountFails",
                self.login_account_fails.into(),
                LOGIN_ACCOUNT_FAILS,
            ),
            (
                "loginLockMinutes",
                self.login_lock_minutes.into(),
                LOGIN_LOCK_MINUTES,
            ),
        ];
        for (field, value, (min, max)) in fields {
            if !(min..=max).contains(&value) {
                return Err(GuardError::OutOfRange {
                    field: field.into(),
                    min,
                    max,
                });
            }
        }
        Ok(())
    }

    /// Captcha đang bật cho đường này (chưa tính `captcha_when`).
    pub fn captcha_on(&self, channel: Channel) -> bool {
        match channel {
            Channel::Game => self.captcha_game,
            Channel::Web => self.captcha_web,
        }
    }

    /// Lần đăng ký này phải nhập mã: captcha bật cho đường đó, và (`Suspicious`) dải IP đã lập đủ nick trong giờ.
    pub fn captcha_needed(&self, channel: Channel, counts: SignupCounts) -> bool {
        self.captcha_on(channel)
            && match self.captcha_when {
                CaptchaWhen::Always => true,
                CaptchaWhen::Suspicious => counts.subnet >= u64::from(self.suspicious_after),
            }
    }

    /// Phải đếm nick mới trong giờ qua (database) cho lần đăng ký đường này: có giới hạn nào bật, hay captcha bật kiểu
    /// `Suspicious`. Tắt hết thì không truy vấn gì thêm.
    pub fn counts_needed(&self, channel: Channel) -> bool {
        self.per_ip_hour > 0
            || self.per_subnet_hour > 0
            || self.total_hour > 0
            || (self.captcha_on(channel) && self.captcha_when == CaptchaWhen::Suspicious)
    }

    /// Captcha đăng nhập đang bật cho đường này (chưa tính `login_when`).
    pub fn login_captcha_on(&self, channel: Channel) -> bool {
        match channel {
            Channel::Game => self.captcha_login_game,
            Channel::Web => self.captcha_login_web,
        }
    }

    /// Lần đăng nhập này phải nhập mã: captcha đăng nhập bật cho đường đó, và (`AfterFails`) IP đã sai từ
    /// `login_fails_after` lần trong giờ (`failed_enough`).
    pub fn login_captcha_needed(&self, channel: Channel, failed_enough: bool) -> bool {
        self.login_captcha_on(channel)
            && match self.login_when {
                LoginWhen::Always => true,
                LoginWhen::AfterFails => failed_enough,
            }
    }

    /// Khoảng đếm lần đăng nhập sai của chặn dò mật khẩu, ms.
    pub fn login_lock_ms(&self) -> u64 {
        u64::from(self.login_lock_minutes) * MINUTE_MS
    }

    /// Cấp vé đăng nhập trong game (docs/rules/register-guard.md#vé-đăng-nhập-chỉ-trong-game): khi captcha đăng nhập trong
    /// game bật (tự nối lại không bị hỏi mã), hay khi có giới hạn lần sai theo tài khoản hay theo IP (máy của chủ tài
    /// khoản vẫn nối lại được lúc tài khoản đang bị dò, hay lúc IP chung của nhà mạng đang bị chặn).
    pub fn login_tickets_on(&self) -> bool {
        self.captcha_login_game || self.login_account_fails > 0 || self.login_ip_fails > 0
    }

    /// Giới hạn đầu tiên đã chạm (đếm trước khi lập nick này); `None`: lập được.
    pub fn limited(&self, counts: SignupCounts) -> Option<GuardError> {
        let full = |max: u32, n: u64| max > 0 && n >= u64::from(max);
        if full(self.per_ip_hour, counts.ip) || full(self.per_subnet_hour, counts.subnet) {
            Some(GuardError::IpLimited)
        } else if full(self.total_hour, counts.total) {
            Some(GuardError::TotalLimited)
        } else {
            None
        }
    }
}

/// IP để đếm "mỗi IP": IPv4 nguyên địa chỉ, IPv6 cả /64 (một máy IPv6 thường có nguyên /64, đổi địa chỉ trong đó
/// không né được giới hạn).
pub fn ip_key(ip: IpAddr) -> IpAddr {
    match ip.to_canonical() {
        IpAddr::V6(v6) => {
            let s = v6.segments();
            IpAddr::V6(std::net::Ipv6Addr::new(s[0], s[1], s[2], s[3], 0, 0, 0, 0))
        }
        v4 => v4,
    }
}

/// Dải IP để đếm: IPv4 /24 (`14.251.3`), IPv6 /48 (ba nhóm đầu). Nhà mạng cấp IP động trong cùng dải, nên một máy đổi IP
/// vẫn rơi vào cùng dải.
pub fn subnet_key(ip: IpAddr) -> String {
    match ip.to_canonical() {
        IpAddr::V4(v4) => {
            let [a, b, c, _] = v4.octets();
            format!("{a}.{b}.{c}")
        }
        IpAddr::V6(v6) => {
            let s = v6.segments();
            format!("{:x}:{:x}:{:x}", s[0], s[1], s[2])
        }
    }
}

/// Mã mới `length` ký tự từ `ALPHABET`.
pub fn new_answer(rng: &mut Rng, length: usize) -> String {
    (0..length)
        .map(|_| ALPHABET[rng.below(ALPHABET.len())] as char)
        .collect()
}

/// Đáp án người chơi gõ, để so: bỏ khoảng trắng, chữ hoa. Không đổi chữ dễ nhầm (mã không có các chữ đó).
pub fn normalize_answer(typed: &str) -> String {
    typed
        .chars()
        .filter(|c| !c.is_whitespace())
        .flat_map(char::to_uppercase)
        .collect()
}
