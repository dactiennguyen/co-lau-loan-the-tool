//! Quên mật khẩu qua Gmail (docs/rules/recover.md): người chơi xin mã 6 số gửi tới Gmail của tài khoản, nhập mã cùng
//! mật khẩu mới để đặt lại. Thư gửi qua Resend; key, địa chỉ gửi và công tắc bật/tắt đặt trên trang quản trị.
//! Ở đây chỉ có luật (mã, hạn, giới hạn gửi lại, che email, kiểm cấu hình); gửi thư và lưu cấu hình ở `game_server::email`.

use std::collections::{HashMap, VecDeque};

use crate::common::time::{vn_day, HOUR_MS, MINUTE_MS, SECOND_MS};

mod messages;
#[cfg(test)]
mod tests;

pub use messages::{RecoverError, RecoverMail};

/// Dịch vụ gửi thư (docs/rules/recover.md#dịch-vụ-gửi-thư). Mỗi dịch vụ một công tắc và một key trên trang quản trị; bật
/// nhiều dịch vụ thì thư chia lần lượt, dịch vụ lỗi thì thư đó chuyển sang dịch vụ kia (`send_order`).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Default, strum::EnumIter)]
pub enum MailProvider {
    #[default]
    Resend,
    Brevo,
}

impl MailProvider {
    pub const ALL: [Self; 2] = [Self::Resend, Self::Brevo];

    /// Mã trong API quản trị và lịch sử thao tác.
    pub fn code(self) -> &'static str {
        match self {
            Self::Resend => "resend",
            Self::Brevo => "brevo",
        }
    }

    pub fn from_code(code: &str) -> Option<Self> {
        Self::ALL.into_iter().find(|p| p.code() == code)
    }

    /// Tên riêng của dịch vụ, không dịch.
    pub fn name(self) -> &'static str {
        match self {
            Self::Resend => "Resend",
            Self::Brevo => "Brevo",
        }
    }

    /// Vị trí trong các mảng theo dịch vụ.
    pub fn index(self) -> usize {
        match self {
            Self::Resend => 0,
            Self::Brevo => 1,
        }
    }
}

/// Dịch vụ vừa lỗi (hết hạn mức, sai key, không trả lời) bị xếp sau các dịch vụ khác trong chừng này.
pub const PROVIDER_PAUSE_MS: u64 = 10 * MINUTE_MS;

/// Thứ tự thử của thư thứ `turn` trong các dịch vụ dùng được `usable` (đang bật, có key): xoay vòng theo `turn` để chia
/// đều hạn mức, rồi dịch vụ đang bị xếp sau (`paused`) đứng cuối. Dịch vụ xếp sau vẫn được thử khi các dịch vụ khác đều
/// lỗi, nên không thư nào bị bỏ khi còn một đường gửi được.
pub fn send_order(
    usable: &[MailProvider],
    turn: usize,
    paused: impl Fn(MailProvider) -> bool,
) -> Vec<MailProvider> {
    if usable.is_empty() {
        return Vec::new();
    }
    let start = turn % usable.len();
    let mut order: Vec<MailProvider> = usable[start..]
        .iter()
        .chain(&usable[..start])
        .copied()
        .collect();
    order.sort_by_key(|p| paused(*p));
    order
}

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
/// Một tài khoản nhận tối đa chừng này mã đặt lại trong một ngày (giờ Việt Nam) [project đặt].
pub const SENDS_PER_DAY: u32 = 10;
/// Một tài khoản nhập sai mã đặt lại tối đa chừng này lần trong một ngày (giờ Việt Nam), cộng qua mọi mã; đủ thì không
/// xin mã, không đặt lại được tới hôm sau [project đặt]. Với mã 6 số, dò cả ngày chỉ trúng 20 phần triệu.
pub const WRONG_PER_DAY: u32 = 20;
/// Một IP xin tối đa chừng này mã đặt lại mỗi giờ, tên nào cũng tính (có tài khoản hay không), để một máy không đốt hết
/// số thư của dịch vụ gửi thư [project đặt].
pub const SENDS_PER_IP_HOUR: u32 = 5;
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

/// Key của dịch vụ gửi thư nằm trong header HTTP: chữ, số, ký hiệu ASCII thấy được, không dấu cách.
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

/// Địa chỉ gửi: `no-reply@tên-miền` hay `Tên <no-reply@tên-miền>` (Resend nhận nguyên chuỗi, Brevo nhận `split_from`).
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

/// Tách địa chỉ gửi đã qua `check_from` thành tên hiện (nếu có) và địa chỉ: Brevo nhận hai phần riêng.
pub fn split_from(from: &str) -> (Option<&str>, &str) {
    let from = from.trim();
    match from
        .strip_suffix('>')
        .and_then(|rest| rest.rsplit_once('<'))
    {
        Some((name, addr)) => (Some(name.trim()).filter(|n| !n.is_empty()), addr.trim()),
        None => (None, from),
    }
}

/// Giới hạn của một bảng mã: Quên mật khẩu dùng các hằng ở trên (`CodeLimits::recover`), xác minh Gmail dùng số đặt trên
/// trang quản trị (`core::verify::VerifyRules::limits`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct CodeLimits {
    /// Mã dùng được trong chừng này.
    pub ttl_ms: u64,
    /// Hai lần gửi cách nhau ít nhất chừng này.
    pub resend_ms: u64,
    pub sends_per_hour: usize,
    /// Nhập sai chừng này lần thì mã bỏ.
    pub wrong_max: u32,
    /// Số mã mỗi tài khoản mỗi ngày (giờ Việt Nam); 0: không giới hạn.
    pub sends_per_day: u32,
    /// Số lần nhập sai mỗi tài khoản mỗi ngày (giờ Việt Nam), cộng qua mọi mã; 0: không giới hạn.
    pub wrong_per_day: u32,
}

impl Default for CodeLimits {
    /// Không có giới hạn theo ngày (bảng mã xác minh Gmail trước khi nạp luật).
    fn default() -> Self {
        Self {
            ttl_ms: CODE_TTL_MS,
            resend_ms: RESEND_MS,
            sends_per_hour: SENDS_PER_HOUR,
            wrong_max: WRONG_MAX,
            sends_per_day: 0,
            wrong_per_day: 0,
        }
    }
}

impl CodeLimits {
    /// Giới hạn của Quên mật khẩu: như `Default`, thêm giới hạn theo ngày.
    pub fn recover() -> Self {
        Self {
            sends_per_day: SENDS_PER_DAY,
            wrong_per_day: WRONG_PER_DAY,
            ..Self::default()
        }
    }
}

/// Một tài khoản trong bảng mã.
#[derive(Debug, Clone, Default)]
struct Entry {
    /// Băm của mã đang dùng được (người gọi băm); `None`: chưa có, đã dùng hay đã bỏ.
    hash: Option<[u8; 32]>,
    expires: u64,
    /// Mã vừa dùng đúng ở `Codes::check` (băm, hạn): chỉ mã này mới trả lại được bằng `Codes::restore`. Mã mới, bỏ mã
    /// (`drop_code`) hay quên tài khoản (`forget`) xoá nó, nên lần trả lại đến muộn không làm sống lại một mã đã bị huỷ.
    spent: Option<([u8; 32], u64)>,
    wrong: u32,
    /// Giờ (ms) các lần gửi trong giờ qua, cũ trước.
    sends: VecDeque<u64>,
    /// Ngày (giờ Việt Nam, `vn_day`) của hai số đếm theo ngày dưới đây; sang ngày khác thì đếm lại từ 0.
    day: i64,
    /// Số mã đã gửi trong `day` (chỉ đếm khi có giới hạn theo ngày).
    day_sends: u32,
    /// Số lần nhập sai trong `day` (chỉ đếm khi có giới hạn theo ngày).
    day_wrong: u32,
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
        let today = vn_day(now);
        if self.day != today {
            self.day = today;
            self.day_sends = 0;
            self.day_wrong = 0;
        }
    }

    fn idle(&self) -> bool {
        self.hash.is_none() && self.sends.is_empty() && self.day_sends == 0 && self.day_wrong == 0
    }

    /// Đã hết lượt của hôm nay (gọi sau `prune`): đủ số mã, hay đủ số lần nhập sai.
    fn day_spent(&self, limits: &CodeLimits) -> bool {
        (limits.sends_per_day > 0 && self.day_sends >= limits.sends_per_day)
            || self.wrong_spent(limits)
    }

    fn wrong_spent(&self, limits: &CodeLimits) -> bool {
        limits.wrong_per_day > 0 && self.day_wrong >= limits.wrong_per_day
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
    /// Tài khoản đã hết lượt của hôm nay (đủ số mã hay đủ số lần nhập sai) thì `DayLimit`, không ghi gì.
    pub fn issue(&mut self, username: &str, hash: [u8; 32], now: u64) -> Result<(), RecoverError> {
        let limits = self.limits;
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
        if e.day_spent(&limits) {
            return Err(RecoverError::DayLimit);
        }
        e.hash = Some(hash);
        e.expires = now + limits.ttl_ms;
        e.spent = None;
        e.wrong = 0;
        e.sends.push_back(now);
        if limits.sends_per_day > 0 {
            e.day_sends += 1;
        }
        Ok(())
    }

    /// Kiểm mã người chơi gõ (băm `hash`). Đúng thì mã hết dùng (một lần). Sai đủ `WRONG_MAX` lần thì bỏ mã. Sai đủ số
    /// lần của cả ngày (`wrong_per_day`) thì bỏ mã và `DayLimit` tới hôm sau, kể cả khi gõ đúng.
    pub fn check(&mut self, username: &str, hash: [u8; 32], now: u64) -> Result<(), RecoverError> {
        let limits = self.limits;
        let wrong_max = limits.wrong_max;
        let Some(e) = self.users.get_mut(username) else {
            return Err(RecoverError::CodeWrong);
        };
        let expired = e.hash.is_some() && now >= e.expires;
        e.prune(now);
        if e.wrong_spent(&limits) {
            e.hash = None;
            return Err(RecoverError::DayLimit);
        }
        let Some(want) = e.hash else {
            return Err(if expired {
                RecoverError::CodeExpired
            } else {
                RecoverError::CodeWrong
            });
        };
        if want != hash {
            e.wrong += 1;
            if limits.wrong_per_day > 0 {
                e.day_wrong += 1;
                if e.wrong_spent(&limits) {
                    e.hash = None;
                    return Err(RecoverError::DayLimit);
                }
            }
            if e.wrong >= wrong_max {
                e.hash = None;
                return Err(RecoverError::TooManyWrong);
            }
            return Err(RecoverError::CodeWrong);
        }
        e.hash = None;
        e.spent = Some((want, e.expires));
        Ok(())
    }

    /// Trả mã lại khi đặt mật khẩu không thành sau khi mã đã đúng (lỗi database): người chơi gõ lại được. Chỉ trả đúng
    /// mã vừa dùng ở `check` (cùng băm, cùng hạn) và chỉ khi từ lúc đó chưa có gì huỷ nó: mã mới, `drop_code`, hay
    /// `forget` (quản trị viên vừa đổi mật khẩu, đổi Gmail) xen vào giữa thì không trả.
    pub fn restore(&mut self, username: &str, hash: [u8; 32], expires: u64) {
        if let Some(e) = self.users.get_mut(username) {
            if e.hash.is_none() && e.spent == Some((hash, expires)) {
                e.hash = Some(hash);
                e.expires = expires;
                e.spent = None;
            }
        }
    }

    /// Bỏ mã đang dùng được nhưng giữ các lần gửi: chờ gửi lại và số lần gửi mỗi giờ vẫn tính (khác `forget`).
    pub fn drop_code(&mut self, username: &str) {
        if let Some(e) = self.users.get_mut(username) {
            e.hash = None;
            e.spent = None;
        }
    }

    /// Hạn của mã đang dùng được (ms); `None` khi không có.
    pub fn expires(&self, username: &str) -> Option<u64> {
        self.users
            .get(username)
            .and_then(|e| e.hash.map(|_| e.expires))
    }

    /// Bỏ hết lần gửi trong giờ và mã của tài khoản (quản trị viên đặt lại mật khẩu: mã đã gửi trước đó hết dùng, kể cả
    /// mã vừa dùng đúng đang chờ `restore`). Số đếm theo ngày giữ nguyên: đổi mật khẩu không cho thêm lượt dò mã của
    /// hôm đó.
    pub fn forget(&mut self, username: &str) {
        let Some(e) = self.users.get_mut(username) else {
            return;
        };
        e.hash = None;
        e.spent = None;
        e.wrong = 0;
        e.sends.clear();
        if e.idle() {
            self.users.remove(username);
        }
    }

    pub fn len(&self) -> usize {
        self.users.len()
    }

    pub fn is_empty(&self) -> bool {
        self.users.is_empty()
    }
}
