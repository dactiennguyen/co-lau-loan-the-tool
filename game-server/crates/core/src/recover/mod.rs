//! Quên mật khẩu qua Gmail (docs/rules/recover.md): người chơi xin mã 6 số gửi tới Gmail của tài khoản, nhập mã cùng
//! mật khẩu mới để đặt lại. Thư gửi qua Resend; key, địa chỉ gửi và công tắc bật/tắt đặt trên trang quản trị.
//! Ở đây chỉ có luật (mã, hạn, giới hạn gửi lại, che email, kiểm cấu hình); gửi thư và lưu cấu hình ở `game_server::email`.

use std::collections::{HashMap, VecDeque};

use crate::common::time::{HOUR_MS, MINUTE_MS, SECOND_MS};

mod messages;
#[cfg(test)]
mod tests;

pub use messages::{RecoverError, RecoverMail};

/// Mã gồm chừng này chữ số [project đặt].
pub const CODE_DIGITS: usize = 6;
/// Mã dùng được trong chừng này sau khi gửi [project đặt].
pub const CODE_TTL_MS: u64 = 15 * MINUTE_MS;
/// Hai lần gửi mã cho một tài khoản cách nhau ít nhất chừng này [project đặt].
pub const RESEND_MS: u64 = MINUTE_MS;
/// Một tài khoản nhận tối đa chừng này thư trong một giờ [project đặt].
pub const SENDS_PER_HOUR: usize = 5;
/// Nhập sai mã chừng này lần thì mã bỏ, phải xin mã mới [project đặt].
pub const WRONG_MAX: u32 = 5;
/// Bảng mã lớn hơn chừng này tài khoản thì dọn các dòng đã hết dùng (tên giả không làm đầy bộ nhớ).
pub const CODES_MAX: usize = 10_000;

/// Key Resend (`re_…`) dài từ chừng này ký tự.
pub const API_KEY_MIN: usize = 10;
pub const API_KEY_MAX: usize = 200;
/// Số ký tự cuối của key hiện trên trang quản trị.
pub const API_KEY_HINT: usize = 4;
/// Địa chỉ gửi (`Tên <no-reply@tên-miền>` hay `no-reply@tên-miền`) dài tối đa chừng này ký tự.
pub const FROM_MAX: usize = 200;

/// Phút mã còn dùng được, để ghi trong thư.
pub const fn code_minutes() -> u64 {
    CODE_TTL_MS / MINUTE_MS
}

/// Mã `CODE_DIGITS` chữ số từ số ngẫu nhiên `pick` (gọi lại tới khi được số không lệch phân phối).
pub fn new_code(mut pick: impl FnMut() -> u32) -> String {
    const SPACE: u32 = 1_000_000;
    // Bỏ phần đuôi không chia hết cho SPACE để mọi mã có cùng xác suất.
    let limit = u32::MAX - u32::MAX % SPACE;
    loop {
        let n = pick();
        if n < limit {
            return format!("{:0width$}", n % SPACE, width = CODE_DIGITS);
        }
    }
}

/// Mã người chơi gõ: bỏ khoảng trắng (dán từ thư hay có dấu cách giữa các số).
pub fn normalize_code(s: &str) -> String {
    s.chars().filter(|c| !c.is_whitespace()).collect()
}

/// Gmail che bớt để trang web cho người chơi biết thư đi đâu: hai ký tự đầu, `•••`, phần sau `@`.
pub fn mask_email(email: &str) -> String {
    let (local, domain) = email.split_once('@').unwrap_or((email, ""));
    let shown: String = local.chars().take(2).collect();
    format!("{shown}•••@{domain}")
}

/// Key Resend nằm trong header HTTP: chữ, số, ký hiệu ASCII thấy được, không dấu cách.
pub fn check_api_key(key: &str) -> Result<(), RecoverError> {
    let n = key.chars().count();
    if !(API_KEY_MIN..=API_KEY_MAX).contains(&n) {
        return Err(RecoverError::ApiKeyLength {
            min: API_KEY_MIN,
            max: API_KEY_MAX,
        });
    }
    if !key.bytes().all(|b| b.is_ascii_graphic()) {
        return Err(RecoverError::ApiKeyChars);
    }
    Ok(())
}

/// `API_KEY_HINT` ký tự cuối (key đã qua `check_api_key` nên là ASCII).
pub fn api_key_hint(key: &str) -> String {
    let start = key.len().saturating_sub(API_KEY_HINT);
    key.get(start..).unwrap_or_default().to_string()
}

/// Một địa chỉ email đơn giản: `a@b.c`, ASCII, không dấu cách, không `<>`.
pub fn is_address(s: &str) -> bool {
    let Some((local, domain)) = s.split_once('@') else {
        return false;
    };
    !local.is_empty()
        && domain.contains('.')
        && !domain.starts_with('.')
        && !domain.ends_with('.')
        && s.bytes()
            .all(|b| b.is_ascii_graphic() && !matches!(b, b'<' | b'>' | b'"' | b','))
        && !domain.contains('@')
}

/// Địa chỉ gửi theo cách Resend nhận: `no-reply@tên-miền` hay `Tên <no-reply@tên-miền>`.
pub fn check_from(from: &str) -> Result<(), RecoverError> {
    let from = from.trim();
    if from.is_empty() || from.chars().count() > FROM_MAX {
        return Err(RecoverError::FromInvalid);
    }
    let address = match from.strip_suffix('>') {
        Some(rest) => match rest.rsplit_once('<') {
            Some((name, addr)) if !name.trim().is_empty() && !name.contains(['<', '>']) => addr,
            _ => return Err(RecoverError::FromInvalid),
        },
        None => from,
    };
    if !is_address(address) {
        return Err(RecoverError::FromInvalid);
    }
    Ok(())
}

/// Giới hạn của một bảng mã: Quên mật khẩu dùng các hằng ở trên (`Default`), xác minh Gmail dùng số đặt trên trang quản
/// trị (`core::verify::VerifyRules::limits`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct CodeLimits {
    /// Mã dùng được trong chừng này.
    pub ttl_ms: u64,
    /// Hai lần gửi cách nhau ít nhất chừng này.
    pub resend_ms: u64,
    pub sends_per_hour: usize,
    /// Nhập sai chừng này lần thì mã bỏ.
    pub wrong_max: u32,
}

impl Default for CodeLimits {
    fn default() -> Self {
        Self {
            ttl_ms: CODE_TTL_MS,
            resend_ms: RESEND_MS,
            sends_per_hour: SENDS_PER_HOUR,
            wrong_max: WRONG_MAX,
        }
    }
}

/// Một tài khoản trong bảng mã.
#[derive(Debug, Clone, Default)]
struct Entry {
    /// Băm của mã đang dùng được (người gọi băm); `None`: chưa có, đã dùng hay đã bỏ.
    hash: Option<[u8; 32]>,
    expires: u64,
    wrong: u32,
    /// Giờ (ms) các lần gửi trong giờ qua, cũ trước.
    sends: VecDeque<u64>,
}

impl Entry {
    fn prune(&mut self, now: u64) {
        while self
            .sends
            .front()
            .is_some_and(|&t| now.saturating_sub(t) >= HOUR_MS)
        {
            self.sends.pop_front();
        }
        if self.hash.is_some() && now >= self.expires {
            self.hash = None;
        }
    }

    fn idle(&self) -> bool {
        self.hash.is_none() && self.sends.is_empty()
    }
}

/// Mã đặt lại của mọi tài khoản, chỉ trong bộ nhớ: server khởi động lại thì mã cũ hết dùng (xin mã mới).
/// Không giữ mã gốc, chỉ giữ băm người gọi đưa vào.
#[derive(Debug, Default)]
pub struct Codes {
    users: HashMap<String, Entry>,
    limits: CodeLimits,
}

impl Codes {
    /// Đổi giới hạn (quản trị viên vừa lưu luật): áp cho lần gửi, lần nhập sau; mã đã gửi giữ hạn cũ.
    pub fn set_limits(&mut self, limits: CodeLimits) {
        self.limits = limits;
    }

    /// `Some(giây)` khi tài khoản chưa được gửi mã mới: số giây phải chờ.
    pub fn wait(&mut self, username: &str, now: u64) -> Option<u64> {
        let limits = self.limits;
        let e = self.users.get_mut(username)?;
        e.prune(now);
        let mut until = 0;
        if let Some(&last) = e.sends.back() {
            until = until.max(last + limits.resend_ms);
        }
        if let Some(over) = e.sends.len().checked_sub(limits.sends_per_hour) {
            // Thường `over` = 0: lần cũ nhất ra khỏi giờ là gửi được. Admin vừa hạ mức thì chờ thêm phần dư.
            if let Some(&first) = e.sends.get(over) {
                until = until.max(first + HOUR_MS);
            }
        }
        (until > now).then(|| (until - now).div_ceil(SECOND_MS).max(1))
    }

    /// Ghi mã vừa gửi (băm `hash`): mã cũ hết dùng, đếm sai về 0. Bảng đầy thì dọn dòng đã hết dùng; vẫn đầy thì
    /// `Busy` cho tài khoản mới (không xoá dòng còn trong giờ, để giới hạn gửi và đếm sai của ai cũng còn nguyên).
    pub fn issue(&mut self, username: &str, hash: [u8; 32], now: u64) -> Result<(), RecoverError> {
        if self.users.len() >= CODES_MAX && !self.users.contains_key(username) {
            self.users.retain(|_, e| {
                e.prune(now);
                !e.idle()
            });
            if self.users.len() >= CODES_MAX {
                return Err(RecoverError::Busy);
            }
        }
        let e = self.users.entry(username.to_string()).or_default();
        e.prune(now);
        e.hash = Some(hash);
        e.expires = now + self.limits.ttl_ms;
        e.wrong = 0;
        e.sends.push_back(now);
        Ok(())
    }

    /// Kiểm mã người chơi gõ (băm `hash`). Đúng thì mã hết dùng (một lần). Sai đủ `WRONG_MAX` lần thì bỏ mã.
    pub fn check(&mut self, username: &str, hash: [u8; 32], now: u64) -> Result<(), RecoverError> {
        let wrong_max = self.limits.wrong_max;
        let Some(e) = self.users.get_mut(username) else {
            return Err(RecoverError::CodeWrong);
        };
        let expired = e.hash.is_some() && now >= e.expires;
        e.prune(now);
        let Some(want) = e.hash else {
            return Err(if expired {
                RecoverError::CodeExpired
            } else {
                RecoverError::CodeWrong
            });
        };
        if want != hash {
            e.wrong += 1;
            if e.wrong >= wrong_max {
                e.hash = None;
                return Err(RecoverError::TooManyWrong);
            }
            return Err(RecoverError::CodeWrong);
        }
        e.hash = None;
        Ok(())
    }

    /// Trả mã lại khi đặt mật khẩu không thành sau khi mã đã đúng (lỗi database): người chơi gõ lại được.
    pub fn restore(&mut self, username: &str, hash: [u8; 32], expires: u64) {
        if let Some(e) = self.users.get_mut(username) {
            if e.hash.is_none() {
                e.hash = Some(hash);
                e.expires = expires;
            }
        }
    }

    /// Bỏ mã đang dùng được nhưng giữ các lần gửi: chờ gửi lại và số lần gửi mỗi giờ vẫn tính (khác `forget`).
    pub fn drop_code(&mut self, username: &str) {
        if let Some(e) = self.users.get_mut(username) {
            e.hash = None;
        }
    }

    /// Hạn của mã đang dùng được (ms); `None` khi không có.
    pub fn expires(&self, username: &str) -> Option<u64> {
        self.users
            .get(username)
            .and_then(|e| e.hash.map(|_| e.expires))
    }

    /// Bỏ hết lần gửi và mã của tài khoản (quản trị viên đặt lại mật khẩu: mã đã gửi trước đó hết dùng).
    pub fn forget(&mut self, username: &str) {
        self.users.remove(username);
    }

    pub fn len(&self) -> usize {
        self.users.len()
    }

    pub fn is_empty(&self) -> bool {
        self.users.is_empty()
    }
}
