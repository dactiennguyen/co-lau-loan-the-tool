//! Chống lập nick hàng loạt (docs/rules/register-guard.md): giữ luật đang dùng và mã xác nhận đang chờ, đếm nick mới
//! trong giờ qua (database), quyết định lần đăng ký nào phải nhập mã. `accounts::register_from` (cổng game và API web) gọi
//! vào đây; trang quản trị đặt luật. Cùng bảng luật: mã xác nhận và vé khi đăng nhập (`login_check`, `login_ticket`), chặn
//! dò mật khẩu theo IP và theo tài khoản (`login_gate`, `login_failed`).

use std::collections::HashMap;
use std::net::IpAddr;
use std::sync::{Arc, Mutex, RwLock};

use game_core::common::time::{HOUR_MS, MINUTE_MS, SECOND_MS};
use game_core::register_guard::{
    self as rules, encode_png, ip_key, new_answer, normalize_answer, render, subnet_key, Channel,
    FailWindow, GuardError, GuardRules, SignupCounts,
};
use game_core::rng::Rng;
use game_core::rules::normalize_username;
use game_core::verify::HourlySends;
use game_storage::{GuardSettingsRow, Signup, StoreError};
use subtle::ConstantTimeEq;

use crate::Shared;

/// Một IP (IPv6: một /64) xin tối đa chừng này ảnh mã mỗi giờ. Rộng tay vì nhà mạng di động cho nhiều máy chung một IP,
/// mỗi lần mở trang đăng ký, đổi mã, đăng ký sai đều tốn một ảnh.
pub const IMAGES_PER_IP_HOUR: u32 = 300;
/// Ảnh mã cho đăng nhập đếm riêng (không ăn vào số ảnh của đăng ký) và rộng hơn: mỗi lần mở màn Đăng nhập, mỗi lần đăng
/// nhập lỗi đều tốn một ảnh, mà cả một nhà mạng di động có thể chung một IP.
pub const LOGIN_IMAGES_PER_IP_HOUR: u32 = 1000;
/// Mỗi kết nối game được chừng này ảnh mã (đăng ký lẫn đăng nhập) không tính vào số ảnh của IP, kể cả khi IP đã hết
/// ảnh: một máy xin ảnh dồn dập không làm người khác chung IP (4G, quán net) hết đường lấy mã. Đủ cho mở màn, vài lần
/// gõ sai, vài lần Đổi mã. Web không có kết nối riêng từng người nên chỉ có số ảnh theo IP.
pub const FREE_IMAGES_PER_CONN: u32 = 5;
/// Mã đang chờ nhiều hơn chừng này thì dọn mã hết hạn; vẫn nhiều thì bỏ mã sắp hết hạn nhất (không chặn mọi người vì có
/// kẻ xin ảnh dồn dập).
const PENDING_MAX: usize = 20_000;
/// Vé đăng nhập (docs/rules/register-guard.md#vé-đăng-nhập-chỉ-trong-game) dùng được trong chừng này giây.
pub const LOGIN_TICKET_SECS: u64 = 24 * 60 * 60;
/// `afterFails`: cả IP sai gấp chừng này lần `loginFailsAfter` trong giờ thì mọi lần đăng nhập từ IP đó bị hỏi mã (dò
/// nhiều tài khoản, mỗi cái vài lần). Ngưỡng `loginFailsAfter` tính riêng từng tài khoản trên từng IP, để vài người gõ
/// nhầm sau cùng một IP (4G, quán net) không kéo cả IP vào diện bị hỏi.
pub const LOGIN_IP_FAILS_FACTOR: u32 = 10;
/// Vé đang giữ nhiều hơn chừng này thì dọn vé hết hạn; vẫn nhiều thì không cấp thêm (người đó gõ mã ở lần sau).
const TICKETS_MAX: usize = 200_000;
/// Số byte ngẫu nhiên của một vé (gửi cho client dạng hex, gấp đôi số ký tự). Vé qua được chặn dò mật khẩu nên phải
/// không đoán được: lấy từ bộ sinh số ngẫu nhiên của hệ điều hành.
pub const TICKET_BYTES: usize = 16;

/// Mã đang chờ: đáp án, hạn, IP đã xin (mã chỉ dùng được từ IP đó).
struct Pending {
    answer: String,
    expires: u64,
    ip: Option<IpAddr>,
}

/// Vé đăng nhập của một tài khoản: mỗi tài khoản một vé, vé mới thay vé cũ.
struct Ticket {
    value: String,
    expires: u64,
}

impl Ticket {
    /// Vé mới: `TICKET_BYTES` byte ngẫu nhiên của hệ điều hành, dạng hex. `None`: hệ điều hành không cấp được số ngẫu
    /// nhiên (không cấp vé, người đó gõ mã ở lần sau).
    fn fresh(expires: u64) -> Option<Self> {
        let mut raw = [0u8; TICKET_BYTES];
        getrandom::fill(&mut raw).ok()?;
        Some(Self {
            value: raw.iter().map(|b| format!("{b:02x}")).collect(),
            expires,
        })
    }

    fn alive(&self, now: u64) -> bool {
        now < self.expires
    }

    /// `given` đúng là vé này và vé còn hạn. So trong thời gian không đổi: thời gian trả lời không lộ vé đúng tới ký tự
    /// thứ mấy.
    fn matches(&self, given: &str, now: u64) -> bool {
        self.alive(now)
            && !given.is_empty()
            && bool::from(self.value.as_bytes().ct_eq(given.as_bytes()))
    }
}

/// Luật và mã đang chờ của cả server. Mã chỉ ở bộ nhớ: server khởi động lại thì xin mã mới.
#[derive(Default)]
pub struct Guard {
    row: RwLock<Option<GuardSettingsRow>>,
    pending: Mutex<HashMap<u32, Pending>>,
    images: Mutex<HourlySends<IpAddr>>,
    /// Số ảnh mã cho đăng nhập đã cấp trong giờ qua theo IP: đếm riêng với `images` của đăng ký.
    login_images: Mutex<HourlySends<IpAddr>>,
    /// Lần đăng nhập sai tên hay mật khẩu trong giờ qua theo IP (`ip_key`), game lẫn web.
    login_fails: Mutex<HourlySends<IpAddr>>,
    /// Như trên, theo từng tài khoản (tên đã chuẩn hoá) trên từng IP.
    login_fails_user: Mutex<HourlySends<(IpAddr, String)>>,
    /// Tài khoản đang online trong game mà không có vé (đăng nhập từ trước lúc bật captcha đăng nhập): được một lần
    /// đăng nhập lại không cần mã tới hạn này (ms). Chỉ ở bộ nhớ.
    grace: Mutex<HashMap<String, u64>>,
    /// Vé đăng nhập theo tên tài khoản đã chuẩn hoá. Chỉ ở bộ nhớ.
    tickets: Mutex<HashMap<String, Ticket>>,
    /// Chặn dò mật khẩu: lần đăng nhập sai tên hay mật khẩu gần đây theo IP (`ip_key`), game lẫn web. Đếm riêng với
    /// `login_fails` (ngưỡng hỏi mã): luôn đếm, khoảng đếm đặt trên trang quản trị.
    lock_ip: Mutex<FailWindow<IpAddr>>,
    /// Như trên, theo tài khoản có thật (tên đã chuẩn hoá), mọi IP cộng lại.
    lock_user: Mutex<FailWindow<String>>,
    /// Tên tài khoản (đã chuẩn hoá) → số lần kiểm mật khẩu đang chạy (`login_hold` giữ, `Hold` trả). Mỗi lần đang chạy
    /// tính như một lần sai tới khi có kết quả, nên nhiều gói Login gửi cùng lúc không cùng lọt qua giới hạn của tài
    /// khoản. Số dòng không quá số lần đăng nhập đang chạy.
    checking: Mutex<HashMap<String, u32>>,
}

/// Ảnh mã vừa cấp.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Issued {
    /// Khác 0.
    pub id: u32,
    pub length: u8,
    pub png: Vec<u8>,
}

/// Mã người chơi gõ kèm lần đăng ký.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct CaptchaAnswer {
    pub id: u32,
    pub text: String,
}

/// Lần đăng ký: đường nào, mã đã gõ, và client có biết captcha không (bản game cũ thì không: báo cập nhật).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Attempt {
    pub channel: Channel,
    pub captcha: Option<CaptchaAnswer>,
    pub knows_captcha: bool,
    /// Kết nối này còn ảnh riêng (`FREE_IMAGES_PER_CONN`): IP hết ảnh vẫn lấy được mã, nên báo "nhập mã" chứ không báo
    /// "đổi mã quá nhiều lần".
    pub free_image: bool,
}

impl Attempt {
    /// Không có mã (test, công cụ nội bộ).
    pub fn plain(channel: Channel) -> Self {
        Self {
            channel,
            captcha: None,
            knows_captcha: true,
            free_image: false,
        }
    }
}

impl Guard {
    fn set_row(&self, row: Option<GuardSettingsRow>) {
        *self.row.write().unwrap_or_else(|e| e.into_inner()) = row;
    }

    /// Dòng đã lưu; `None`: chưa cấu hình.
    pub fn row(&self) -> Option<GuardSettingsRow> {
        self.row.read().unwrap_or_else(|e| e.into_inner()).clone()
    }

    pub fn rules(&self) -> GuardRules {
        self.row().map(|r| r.rules).unwrap_or_default()
    }

    fn pending(&self) -> std::sync::MutexGuard<'_, HashMap<u32, Pending>> {
        self.pending.lock().unwrap_or_else(|e| e.into_inner())
    }

    /// Bảng đếm ảnh và số ảnh mỗi IP mỗi giờ của việc này: đăng ký và đăng nhập đếm riêng.
    fn quota(&self, login: bool) -> (&Mutex<HourlySends<IpAddr>>, u32) {
        if login {
            (&self.login_images, LOGIN_IMAGES_PER_IP_HOUR)
        } else {
            (&self.images, IMAGES_PER_IP_HOUR)
        }
    }

    fn used_up(&self, login: bool, ip: Option<IpAddr>, now: u64) -> bool {
        let Some(ip) = ip else {
            return false;
        };
        let (images, max) = self.quota(login);
        let mut images = images.lock().unwrap_or_else(|e| e.into_inner());
        images.wait(&ip, max, now) > 0 || !images.room(&ip, now)
    }

    /// `ip` đã xin hết số ảnh (cho đăng ký) của giờ này.
    pub fn images_used_up(&self, ip: Option<IpAddr>, now: u64) -> bool {
        self.used_up(false, ip, now)
    }

    /// `ip` đã xin hết số ảnh cho đăng nhập của giờ này.
    pub fn login_images_used_up(&self, ip: Option<IpAddr>, now: u64) -> bool {
        self.used_up(true, ip, now)
    }

    /// Vẽ mã mới cho `ip` để đăng ký. `None` IP (loopback) không bị đếm số ảnh.
    pub fn issue(&self, ip: Option<IpAddr>, now: u64) -> Result<Issued, GuardError> {
        self.issue_for(false, ip, now, false).map(|(i, _)| i)
    }

    /// Vẽ mã mới cho `ip` để đăng nhập (số ảnh đếm riêng).
    pub fn issue_login(&self, ip: Option<IpAddr>, now: u64) -> Result<Issued, GuardError> {
        self.issue_for(true, ip, now, false).map(|(i, _)| i)
    }

    /// `free`: kết nối còn ảnh riêng (`FREE_IMAGES_PER_CONN`). IP còn ảnh thì tính vào IP như thường; IP hết ảnh mà
    /// `free` thì vẫn cấp, không tính vào IP, và trả `true` (kết nối vừa dùng một ảnh riêng).
    fn issue_for(
        &self,
        login: bool,
        ip: Option<IpAddr>,
        now: u64,
        free: bool,
    ) -> Result<(Issued, bool), GuardError> {
        let mut used_free = false;
        if let Some(ip) = ip {
            let (images, max) = self.quota(login);
            let mut images = images.lock().unwrap_or_else(|e| e.into_inner());
            if images.wait(&ip, max, now) > 0 || !images.room(&ip, now) {
                if !free {
                    return Err(GuardError::CaptchaTooMany);
                }
                used_free = true;
            } else {
                images.add(ip, now);
            }
        }
        let r = self.rules();
        let mut rng = Rng::from_os();
        let answer = new_answer(&mut rng, r.captcha_length as usize);
        let png = encode_png(&render(&answer, &mut rng));
        let mut pending = self.pending();
        if pending.len() >= PENDING_MAX {
            pending.retain(|_, p| now < p.expires);
            if pending.len() >= PENDING_MAX {
                let oldest = pending
                    .iter()
                    .min_by_key(|(_, p)| p.expires)
                    .map(|(&id, _)| id);
                if let Some(id) = oldest {
                    pending.remove(&id);
                }
            }
        }
        let id = loop {
            let id = rng.next_u64() as u32;
            if id != 0 && !pending.contains_key(&id) {
                break id;
            }
        };
        pending.insert(
            id,
            Pending {
                answer: answer.clone(),
                expires: now + r.captcha_secs * SECOND_MS,
                ip,
            },
        );
        Ok((
            Issued {
                id,
                length: answer.len() as u8,
                png,
            },
            used_free,
        ))
    }

    /// Kiểm mã rồi bỏ (mỗi mã dùng một lần, đúng hay sai).
    pub fn take(&self, a: &CaptchaAnswer, ip: Option<IpAddr>, now: u64) -> Result<(), GuardError> {
        let Some(p) = self.pending().remove(&a.id) else {
            return Err(GuardError::CaptchaWrong);
        };
        if now >= p.expires {
            return Err(GuardError::CaptchaExpired);
        }
        if p.ip != ip || normalize_answer(&a.text) != p.answer {
            return Err(GuardError::CaptchaWrong);
        }
        Ok(())
    }
}

impl Guard {
    /// `ip` đã đăng nhập sai từ `after` lần trong giờ qua.
    /// `username` (đã chuẩn hoá; `None`: chưa biết tài khoản nào) đã bị sai từ `ip` đủ `after` lần trong giờ qua, hay cả
    /// `ip` đã sai đủ `after × LOGIN_IP_FAILS_FACTOR` lần.
    fn login_failed_enough(
        &self,
        ip: Option<IpAddr>,
        username: Option<&str>,
        after: u32,
        now: u64,
    ) -> bool {
        let Some(ip) = ip else {
            return false;
        };
        let whole_ip = after.saturating_mul(LOGIN_IP_FAILS_FACTOR);
        let fails = self.login_fails.lock().unwrap_or_else(|e| e.into_inner());
        if fails.wait(&ip, whole_ip, now) > 0 {
            return true;
        }
        drop(fails);
        let Some(u) = username.filter(|u| !u.is_empty()) else {
            return false;
        };
        let users = self
            .login_fails_user
            .lock()
            .unwrap_or_else(|e| e.into_inner());
        users.wait(&(ip, u.to_string()), after, now) > 0
    }

    fn login_fail_add(&self, ip: IpAddr, username: &str, now: u64) {
        let mut fails = self.login_fails.lock().unwrap_or_else(|e| e.into_inner());
        // Bảng đầy khoá lạ: bỏ qua (không chặn ai vì có kẻ đổi IP liên tục).
        if fails.room(&ip, now) {
            fails.add(ip, now);
        }
        drop(fails);
        if username.is_empty() {
            return;
        }
        let key = (ip, username.to_string());
        let mut users = self
            .login_fails_user
            .lock()
            .unwrap_or_else(|e| e.into_inner());
        if users.room(&key, now) {
            users.add(key, now);
        }
    }

    /// `username` (đã chuẩn hoá) đang online trong game: vé còn hạn thì gia hạn (người treo máy quá 24 giờ rớt mạng vẫn tự
    /// nối lại được); không có vé (đăng nhập từ trước lúc bật captcha đăng nhập) thì, khi `grace`, ghi một lần đăng nhập
    /// lại không cần mã.
    fn seen_online(&self, username: &str, now: u64, grace: bool) {
        let until = now + LOGIN_TICKET_SECS * SECOND_MS;
        let mut tickets = self.tickets.lock().unwrap_or_else(|e| e.into_inner());
        if let Some(t) = tickets.get_mut(username).filter(|t| t.alive(now)) {
            t.expires = until;
            return;
        }
        drop(tickets);
        if !grace {
            return;
        }
        let mut grace = self.grace.lock().unwrap_or_else(|e| e.into_inner());
        if grace.len() >= TICKETS_MAX && !grace.contains_key(username) {
            grace.retain(|_, &mut until| now < until);
            if grace.len() >= TICKETS_MAX {
                return;
            }
        }
        grace.insert(username.to_string(), until);
    }

    /// Dùng lần đăng nhập lại không cần mã của `username` (đã chuẩn hoá), nếu có và còn hạn. Dùng rồi là hết, mật khẩu
    /// đúng hay sai.
    fn grace_take(&self, username: &str, now: u64) -> bool {
        let mut grace = self.grace.lock().unwrap_or_else(|e| e.into_inner());
        grace.remove(username).is_some_and(|until| now < until)
    }

    /// Vé cho `username` (đã chuẩn hoá) sau lần mật khẩu đúng. Lần đó kèm đúng vé đang còn hạn (`presented`) thì giữ
    /// nguyên vé, chỉ gia hạn: gói LoginTicket có thể không tới client (rớt mạng ngay lúc tự nối lại), đổi vé lúc đó là
    /// client cầm vé chết. Không thì vé mới thay vé cũ. `None`: bảng vé đầy, hay hệ điều hành không cấp được số ngẫu
    /// nhiên.
    fn ticket_for(&self, username: &str, presented: Option<&str>, now: u64) -> Option<String> {
        self.ticket_keep_or_new(username, now, |t| {
            presented.is_some_and(|p| t.matches(p, now))
        })
    }

    /// Phiên vừa vào bằng mã ghi nhớ máy (không gửi vé nào): tài khoản có vé như sau một lần mật khẩu đúng, để Ping của
    /// phiên này giữ vé chứ không ghi lần đăng nhập lại không cần mã (`seen_online`). Vé còn hạn thì giữ nguyên, chỉ
    /// gia hạn (máy đang cầm vé đó vẫn dùng được); không thì ghi một vé mới mà không máy nào cầm.
    fn ticket_hold(&self, username: &str, now: u64) {
        self.ticket_keep_or_new(username, now, |t| t.alive(now));
    }

    /// Vé đang có của `username` mà `keep` nhận thì gia hạn và trả lại; không thì cấp vé mới thay nó.
    fn ticket_keep_or_new(
        &self,
        username: &str,
        now: u64,
        keep: impl Fn(&Ticket) -> bool,
    ) -> Option<String> {
        let until = now + LOGIN_TICKET_SECS * SECOND_MS;
        let mut tickets = self.tickets.lock().unwrap_or_else(|e| e.into_inner());
        if let Some(t) = tickets.get_mut(username).filter(|t| keep(t)) {
            t.expires = until;
            return Some(t.value.clone());
        }
        if tickets.len() >= TICKETS_MAX && !tickets.contains_key(username) {
            tickets.retain(|_, t| t.alive(now));
            if tickets.len() >= TICKETS_MAX {
                return None;
            }
        }
        let ticket = Ticket::fresh(until)?;
        let value = ticket.value.clone();
        // Có vé rồi thì không còn lần đăng nhập lại không cần mã.
        self.grace
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .remove(username);
        tickets.insert(username.to_string(), ticket);
        Some(value)
    }

    /// `ticket` đúng là vé còn hạn của `username` (đã chuẩn hoá). Không bỏ vé: lần đăng nhập đúng kèm vé giữ nguyên nó.
    fn ticket_ok(&self, username: &str, ticket: &str, now: u64) -> bool {
        let tickets = self.tickets.lock().unwrap_or_else(|e| e.into_inner());
        tickets
            .get(username)
            .is_some_and(|t| t.matches(ticket, now))
    }

    /// Bỏ vé của `username` (đã chuẩn hoá).
    fn ticket_drop(&self, username: &str) {
        self.tickets
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .remove(username);
    }

    /// Phút (làm tròn lên) `ip` còn bị chặn đăng nhập vì sai quá nhiều lần; 0: không bị chặn.
    fn ip_locked(&self, r: &GuardRules, ip: IpAddr, now: u64) -> u64 {
        let fails = self.lock_ip.lock().unwrap_or_else(|e| e.into_inner());
        fails
            .wait_ms(&ip, r.login_ip_fails, r.login_lock_ms(), now)
            .div_ceil(MINUTE_MS)
    }

    /// Như `ip_locked`, cho tài khoản `username` (đã chuẩn hoá).
    fn user_locked(&self, r: &GuardRules, username: &str, now: u64) -> u64 {
        let fails = self.lock_user.lock().unwrap_or_else(|e| e.into_inner());
        // Bảng chỉ có tên tài khoản có thật; tên lạ dài mấy cũng chỉ là một lần tra.
        fails
            .wait_ms(
                &username.to_string(),
                r.login_account_fails,
                r.login_lock_ms(),
                now,
            )
            .div_ceil(MINUTE_MS)
    }

    /// Tài khoản `username` (đã chuẩn hoá) hết chỗ cho một lần kiểm mật khẩu nữa: số lần sai còn tính cộng `held` lần
    /// đang kiểm đã đủ giới hạn của tài khoản. Giới hạn tắt (0) thì không bao giờ hết chỗ.
    fn user_full(&self, r: &GuardRules, username: &str, held: u32, now: u64) -> bool {
        if r.login_account_fails == 0 {
            return false;
        }
        let left = r.login_account_fails.saturating_sub(held);
        if left == 0 {
            return true;
        }
        let fails = self.lock_user.lock().unwrap_or_else(|e| e.into_inner());
        fails.wait_ms(&username.to_string(), left, r.login_lock_ms(), now) > 0
    }

    /// Ghi một lần sai tên hay mật khẩu từ `ip`; `username` (đã chuẩn hoá): tài khoản có thật vừa bị sai mật khẩu,
    /// `None` khi tên không có (chỉ tính cho IP, nên tên bịa không làm đầy bảng). Giới hạn nào tắt thì không ghi cho
    /// giới hạn đó.
    fn lock_add(&self, r: &GuardRules, ip: IpAddr, username: Option<&str>, now: u64) {
        let window = r.login_lock_ms();
        if r.login_ip_fails > 0 {
            let mut fails = self.lock_ip.lock().unwrap_or_else(|e| e.into_inner());
            fails.add(ip, window, now);
        }
        if let Some(u) = username.filter(|_| r.login_account_fails > 0) {
            let mut fails = self.lock_user.lock().unwrap_or_else(|e| e.into_inner());
            fails.add(u.to_string(), window, now);
        }
    }
}

/// Nạp luật đã lưu (lúc khởi động).
pub async fn load_settings(shared: &Shared) -> Result<(), StoreError> {
    let row = shared.store.guard_settings().await?;
    shared.guard.set_row(row);
    Ok(())
}

/// Lỗi khi lưu luật trên trang quản trị.
#[derive(Debug)]
pub enum SettingsError {
    Invalid(GuardError),
    Store(StoreError),
}

/// Lưu luật rồi dùng ngay (lần đăng ký sau, kết nối mới).
pub async fn set_settings(
    shared: &Shared,
    rules: GuardRules,
    by: &str,
) -> Result<(), SettingsError> {
    rules.check().map_err(SettingsError::Invalid)?;
    let row = GuardSettingsRow {
        rules,
        updated_at: (shared.clock)(),
        updated_by: by.to_string(),
    };
    shared
        .store
        .guard_settings_set(row.clone())
        .await
        .map_err(SettingsError::Store)?;
    shared.guard.set_row(Some(row));
    Ok(())
}

/// IP để đếm (IPv6 theo /64, `ip_key`); loopback không tính, như các giới hạn khác (docs/rules/limits.md).
fn counted(shared: &Shared, ip: IpAddr) -> Option<IpAddr> {
    Some(ip.to_canonical())
        .filter(|ip| !ip.is_loopback() || shared.limits.limits.limit_loopback)
        .map(ip_key)
}

/// Số nick lập trong giờ qua; IP không tính (loopback) thì 0. Lỗi database: ghi log, coi như 0 (không chặn người chơi
/// vì database chậm).
async fn counts(shared: &Shared, ip: Option<IpAddr>) -> SignupCounts {
    let Some(ip) = ip else {
        return SignupCounts::default();
    };
    let since = (shared.clock)().saturating_sub(HOUR_MS);
    let (ip_s, subnet) = (ip.to_string(), subnet_key(ip));
    match shared.store.signup_counts(&ip_s, &subnet, since).await {
        Ok(n) => n,
        Err(e) => {
            tracing::error!("không đếm được nick mới của {ip}: {e:?}");
            SignupCounts::default()
        }
    }
}

/// Số nick lập trong giờ qua cả server (trang quản trị).
pub async fn signups_last_hour(shared: &Shared) -> Result<u64, StoreError> {
    let since = (shared.clock)().saturating_sub(HOUR_MS);
    Ok(shared.store.signup_counts("", "", since).await?.total)
}

/// Captcha đang bật cho đường này (gói RegisterGuard, trang web hỏi trước).
pub fn captcha_on(shared: &Shared, channel: Channel) -> bool {
    shared.guard.rules().captcha_on(channel)
}

/// Ảnh mã cho lần đăng ký sắp tới từ `ip`; `None`: lúc này không cần nhập.
pub async fn image_for(
    shared: &Shared,
    channel: Channel,
    ip: IpAddr,
) -> Result<Option<Issued>, GuardError> {
    Ok(image_with(shared, channel, ip, false)
        .await?
        .map(|(i, _)| i))
}

/// Như `image_for`; `free`: kết nối game này còn ảnh riêng (`FREE_IMAGES_PER_CONN`), IP hết ảnh vẫn cấp. Trả kèm
/// `true` khi ảnh này là ảnh riêng của kết nối.
pub async fn image_with(
    shared: &Shared,
    channel: Channel,
    ip: IpAddr,
    free: bool,
) -> Result<Option<(Issued, bool)>, GuardError> {
    let r = shared.guard.rules();
    if !r.captcha_on(channel) {
        return Ok(None);
    }
    let ip = counted(shared, ip);
    // Hết ảnh thì báo trước khi hỏi database: xin ảnh dồn dập không thành truy vấn dồn dập.
    if !free && shared.guard.images_used_up(ip, (shared.clock)()) {
        return Err(GuardError::CaptchaTooMany);
    }
    let n = if r.counts_needed(channel) {
        counts(shared, ip).await
    } else {
        SignupCounts::default()
    };
    if !r.captcha_needed(channel, n) {
        return Ok(None);
    }
    shared
        .guard
        .issue_for(false, ip, (shared.clock)(), free)
        .map(Some)
}

/// Kiểm trước khi lập nick: giới hạn theo IP, dải IP, cả server, rồi mã xác nhận khi cần.
pub(crate) async fn check(
    shared: &Shared,
    ip: IpAddr,
    attempt: &Attempt,
) -> Result<(), GuardError> {
    let r = shared.guard.rules();
    let ip = counted(shared, ip);
    // Tắt hết (mặc định) thì không truy vấn gì thêm.
    if !r.counts_needed(attempt.channel) && !r.captcha_on(attempt.channel) {
        return Ok(());
    }
    let n = if r.counts_needed(attempt.channel) {
        counts(shared, ip).await
    } else {
        SignupCounts::default()
    };
    if ip.is_some() {
        if let Some(e) = r.limited(n) {
            return Err(e);
        }
    }
    if !r.captcha_needed(attempt.channel, n) {
        return Ok(());
    }
    match &attempt.captcha {
        Some(a) => shared.guard.take(a, ip, (shared.clock)()),
        // Không có ô mã vì đã xin hết ảnh của giờ này (và kết nối hết ảnh riêng): nói rõ thay vì "nhập mã".
        None if attempt.knows_captcha
            && !attempt.free_image
            && shared.guard.images_used_up(ip, (shared.clock)()) =>
        {
            Err(GuardError::CaptchaTooMany)
        }
        None if attempt.knows_captcha => Err(GuardError::CaptchaMissing),
        None => Err(GuardError::CaptchaOldClient),
    }
}

/// Lần đăng nhập: đường nào, mã đã gõ, vé (chỉ trong game), và client có ô mã đăng nhập không (bản game cũ thì không:
/// báo cập nhật).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct LoginAttempt<'a> {
    pub channel: Channel,
    pub username: &'a str,
    pub captcha: Option<CaptchaAnswer>,
    pub ticket: Option<&'a str>,
    pub knows_captcha: bool,
    /// Kết nối này còn ảnh riêng (`FREE_IMAGES_PER_CONN`), như `Attempt::free_image`.
    pub free_image: bool,
}

/// Captcha đăng nhập đang bật cho đường này (gói RegisterGuard, trang web hỏi trước).
pub fn login_captcha_on(shared: &Shared, channel: Channel) -> bool {
    shared.guard.rules().login_captcha_on(channel)
}

/// Lần đăng nhập sắp tới của `username` (`None`: chưa biết tài khoản nào) từ `ip` (đã qua `counted`) phải nhập mã.
fn login_needed(
    shared: &Shared,
    r: &GuardRules,
    channel: Channel,
    ip: Option<IpAddr>,
    username: Option<&str>,
) -> bool {
    let now = (shared.clock)();
    let user = username.map(normalize_username);
    let enough = shared
        .guard
        .login_failed_enough(ip, user.as_deref(), r.login_fails_after, now);
    r.login_captcha_needed(channel, enough)
}

/// Ảnh mã cho lần đăng nhập sắp tới của `username` (`None`: chưa biết, chỉ xét cả IP) từ `ip`; `None`: lúc này không
/// cần nhập.
pub fn login_image_for(
    shared: &Shared,
    channel: Channel,
    ip: IpAddr,
    username: Option<&str>,
) -> Result<Option<Issued>, GuardError> {
    Ok(login_image_with(shared, channel, ip, username, false)?.map(|(i, _)| i))
}

/// Như `login_image_for`; `free`: kết nối game này còn ảnh riêng (`FREE_IMAGES_PER_CONN`), IP hết ảnh vẫn cấp. Trả kèm
/// `true` khi ảnh này là ảnh riêng của kết nối.
pub fn login_image_with(
    shared: &Shared,
    channel: Channel,
    ip: IpAddr,
    username: Option<&str>,
    free: bool,
) -> Result<Option<(Issued, bool)>, GuardError> {
    let r = shared.guard.rules();
    let ip = counted(shared, ip);
    if !login_needed(shared, &r, channel, ip, username) {
        return Ok(None);
    }
    shared
        .guard
        .issue_for(true, ip, (shared.clock)(), free)
        .map(Some)
}

/// Kiểm trước khi kiểm mật khẩu: vé còn hạn thì qua, không thì mã xác nhận khi lần này phải nhập.
pub fn login_check(shared: &Shared, ip: IpAddr, a: &LoginAttempt) -> Result<(), GuardError> {
    let r = shared.guard.rules();
    if !r.login_captcha_on(a.channel) {
        return Ok(());
    }
    let now = (shared.clock)();
    let ip = counted(shared, ip);
    if !login_needed(shared, &r, a.channel, ip, Some(a.username)) {
        return Ok(());
    }
    let user = normalize_username(a.username);
    if let Some(t) = a.ticket {
        if shared.guard.ticket_ok(&user, t, now) {
            return Ok(());
        }
    }
    // Người đang chơi từ trước lúc bật captcha đăng nhập (không có vé): một lần tự nối lại không cần mã.
    if a.channel == Channel::Game && a.captcha.is_none() && shared.guard.grace_take(&user, now) {
        return Ok(());
    }
    match &a.captcha {
        Some(c) => shared.guard.take(c, ip, now),
        None if a.knows_captcha && !a.free_image && shared.guard.login_images_used_up(ip, now) => {
            Err(GuardError::CaptchaTooMany)
        }
        None if a.knows_captcha => Err(GuardError::CaptchaMissing),
        None => Err(GuardError::LoginOldClient),
    }
}

/// Lần đăng nhập đã qua chặn dò mật khẩu (`login_gate`) bằng cách nào.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Gate {
    /// Không có giới hạn nào đang chặn (hay IP không tính: loopback).
    Open,
    /// IP hay tài khoản đang bị chặn vì sai quá nhiều lần, nhưng gói Login kèm vé còn hạn của tài khoản đó.
    Ticket,
}

/// Chặn dò mật khẩu (docs/rules/register-guard.md#chặn-dò-mật-khẩu), gọi trước mọi việc khác của một lần đăng nhập
/// (trước mã xác nhận, trước khi băm mật khẩu): `ip` hay tài khoản `username` đã sai tên hay mật khẩu đủ số lần trong
/// khoảng thì từ chối, không kiểm mật khẩu, không tính thêm lần sai. Luôn chạy, không phụ thuộc công tắc captcha.
/// Đang bị chặn (theo IP, theo tài khoản, hay cả hai) mà `ticket` là vé còn hạn của tài khoản đó (máy của chủ tài khoản
/// tự nối lại) thì vẫn cho kiểm mật khẩu: nhiều người chơi chung một IP của nhà mạng, một người gửi sai dồn dập không
/// đẩy được những người đang chơi ra. Vé chỉ mở đường cho đúng tài khoản của nó. IP không tính (loopback) thì không
/// chặn gì.
pub fn login_gate(
    shared: &Shared,
    ip: IpAddr,
    username: &str,
    ticket: Option<&str>,
) -> Result<Gate, GuardError> {
    let Some(ip) = counted(shared, ip) else {
        return Ok(Gate::Open);
    };
    let r = shared.guard.rules();
    let now = (shared.clock)();
    let user = normalize_username(username);
    // Cả hai cùng chặn thì phải chờ cái lâu hơn.
    let minutes = shared
        .guard
        .ip_locked(&r, ip, now)
        .max(shared.guard.user_locked(&r, &user, now));
    if minutes == 0 {
        return Ok(Gate::Open);
    }
    match ticket {
        Some(t) if shared.guard.ticket_ok(&user, t, now) => Ok(Gate::Ticket),
        _ => Err(GuardError::LoginLocked { minutes }),
    }
}

/// Một lần kiểm mật khẩu đang chạy của một tài khoản (`login_hold`): giữ một chỗ trong giới hạn của tài khoản tới khi
/// bỏ đi. Người gọi giữ nó qua lúc băm và qua `login_failed` (lần sai được ghi trước khi chỗ được trả, nên số đếm không
/// bao giờ thiếu).
#[must_use = "bỏ ngay thì chỗ được trả trước khi có kết quả"]
pub struct Hold {
    guard: Arc<Guard>,
    /// `None`: lần này không giữ chỗ nào (IP không tính, giới hạn theo tài khoản tắt).
    user: Option<String>,
}

impl Drop for Hold {
    fn drop(&mut self) {
        let Some(user) = &self.user else {
            return;
        };
        let mut checking = self
            .guard
            .checking
            .lock()
            .unwrap_or_else(|e| e.into_inner());
        if let Some(n) = checking.get_mut(user) {
            *n = n.saturating_sub(1);
            if *n == 0 {
                checking.remove(user);
            }
        }
    }
}

/// Giữ chỗ cho một lần kiểm mật khẩu của `username`, gọi ngay sau `login_gate` (với `gate` nó trả) và trước khi băm.
/// `login_gate` chỉ đọc số lần sai đã ghi; lần sai chỉ được ghi sau khi băm xong, nên không có bước này thì mọi gói Login
/// gửi cùng lúc (nhiều kết nối, nhiều IP) đều lọt qua trước khi lần sai đầu tiên kịp ghi. Ở đây "còn chỗ không" và "giữ
/// một chỗ" là một bước dưới một khoá:
/// - `Gate::Open`: số lần sai còn tính của tài khoản cộng số lần đang kiểm đã đủ `login_account_fails` thì từ chối.
/// - `Gate::Ticket` (đang bị chặn, qua nhờ vé): mỗi lúc chỉ một lần kiểm; sai thì vé bị bỏ, các gói gửi cùng lúc với
///   cùng vé không có lượt nào.
///
/// Từ chối thì trả `LoginLocked` một phút: các lần đang kiểm sắp có kết quả. IP không tính (loopback) hay giới hạn theo
/// tài khoản tắt thì không giữ gì. Giới hạn theo IP không giữ chỗ: một IP có tối đa vài kết nối, vượt không đáng kể,
/// còn nhiều người chơi chung IP đăng nhập cùng lúc thì không được chặn nhầm.
pub fn login_hold(
    shared: &Shared,
    ip: IpAddr,
    username: &str,
    gate: Gate,
) -> Result<Hold, GuardError> {
    let guard = shared.guard.clone();
    let r = guard.rules();
    if counted(shared, ip).is_none() || (gate == Gate::Open && r.login_account_fails == 0) {
        return Ok(Hold { guard, user: None });
    }
    let user = normalize_username(username);
    let now = (shared.clock)();
    {
        let mut checking = guard.checking.lock().unwrap_or_else(|e| e.into_inner());
        let held = checking.get(&user).copied().unwrap_or(0);
        let full = match gate {
            Gate::Ticket => held > 0,
            Gate::Open => guard.user_full(&r, &user, held, now),
        };
        if full {
            return Err(GuardError::LoginLocked { minutes: 1 });
        }
        *checking.entry(user.clone()).or_default() += 1;
    }
    Ok(Hold {
        guard,
        user: Some(user),
    })
}

/// Mật khẩu của `username` vừa được đổi (trong game, trên web, bằng mã Quên mật khẩu, hay quản trị viên đặt lại): bỏ vé
/// đăng nhập của tài khoản. Vé là bằng chứng của một lần gõ đúng mật khẩu **cũ**; để lại thì người biết mật khẩu cũ
/// vẫn qua được mã xác nhận và chặn dò mật khẩu, và các Ping của chủ tài khoản còn gia hạn vé đó mãi.
pub fn password_changed(shared: &Shared, username: &str) {
    shared.guard.ticket_drop(&normalize_username(username));
}

/// Gói LoginToken (docs/rules/remember.md) của `username` từ `ip` kèm mã ghi nhớ không dùng được. Mã đúng thì không
/// qua đây: máy cầm mã đúng là máy của chủ tài khoản, vào được cả khi IP hay tài khoản đang bị chặn (như Login kèm vé).
/// IP đang bị chặn: `Err`, không tính thêm lần sai nào (như mọi lần đăng nhập bị từ chối). Không thì tính như một lần
/// sai tên: vào giới hạn của IP và ngưỡng hỏi mã, **không** vào giới hạn của tài khoản (mã dài 256 bit không dò được;
/// tính thì ai gửi mã bịa cũng khoá được đường mật khẩu của tài khoản đó).
pub fn token_failed(shared: &Shared, ip: IpAddr, username: &str) -> Result<(), GuardError> {
    if let Some(ip) = counted(shared, ip) {
        let r = shared.guard.rules();
        let minutes = shared.guard.ip_locked(&r, ip, (shared.clock)());
        if minutes > 0 {
            return Err(GuardError::LoginLocked { minutes });
        }
    }
    login_failed(shared, ip, username, false, Gate::Open);
    Ok(())
}

/// Ghi một lần đăng nhập sai tên hay mật khẩu của `username` từ `ip` (game lẫn web): tính vào chặn dò mật khẩu (luôn
/// tính; `known` là tài khoản có thật, tên không có chỉ tính cho IP) và, khi captcha đăng nhập bật ở ít nhất một đường,
/// vào ngưỡng hỏi mã. `gate`: kết quả `login_gate` của lần này; qua được nhờ vé mà vẫn sai mật khẩu thì bỏ vé, để
/// người cầm vé cũ (mật khẩu vừa bị đổi) không dò tiếp được lúc IP hay tài khoản đang bị chặn.
pub fn login_failed(shared: &Shared, ip: IpAddr, username: &str, known: bool, gate: Gate) {
    let r = shared.guard.rules();
    let user = normalize_username(username);
    if gate == Gate::Ticket {
        shared.guard.ticket_drop(&user);
    }
    let Some(ip) = counted(shared, ip) else {
        return;
    };
    let now = (shared.clock)();
    shared
        .guard
        .lock_add(&r, ip, known.then_some(user.as_str()), now);
    if r.captcha_login_game || r.captcha_login_web {
        shared.guard.login_fail_add(ip, &user, now);
    }
}

/// Kết nối game đã đăng nhập `username` còn sống (gọi mỗi Ping): giữ vé còn hạn, hay ghi một lần đăng nhập lại không cần
/// mã cho người đăng nhập từ trước lúc bật captcha đăng nhập trong game (`Guard::seen_online`). Không cấp vé
/// (`GuardRules::login_tickets_on`) thì không làm gì.
pub fn online(shared: &Shared, username: &str) {
    let r = shared.guard.rules();
    if !r.login_tickets_on() {
        return;
    }
    shared.guard.seen_online(
        &normalize_username(username),
        (shared.clock)(),
        r.captcha_login_game,
    );
}

/// Vé đăng nhập cho `username` sau lần mật khẩu đúng (hay đăng ký xong) trong game; `presented`: vé client vừa gửi kèm
/// (còn đúng thì giữ nguyên vé đó, chỉ gia hạn). `None`: không cấp vé (`GuardRules::login_tickets_on`: captcha đăng
/// nhập trong game tắt và không có giới hạn lần sai nào, theo tài khoản lẫn theo IP), không gửi gói LoginTicket.
pub fn login_ticket(shared: &Shared, username: &str, presented: Option<&str>) -> Option<String> {
    if !shared.guard.rules().login_tickets_on() {
        return None;
    }
    shared
        .guard
        .ticket_for(&normalize_username(username), presented, (shared.clock)())
}

/// Phiên game vừa vào bằng mã ghi nhớ máy (LoginToken): ghi cho `username` một vé như sau lần mật khẩu đúng, không
/// gửi gói LoginTicket (`Guard::ticket_hold`). Thiếu bước này thì phiên không có vé, mỗi Ping lại ghi một lần đăng nhập
/// lại không cần mã mà kết nối khác dùng được. Không cấp vé (`GuardRules::login_tickets_on`) thì không làm gì.
pub fn token_session(shared: &Shared, username: &str) {
    if !shared.guard.rules().login_tickets_on() {
        return;
    }
    shared
        .guard
        .ticket_hold(&normalize_username(username), (shared.clock)());
}

/// Ghi một lần lập nick thành công.
pub(crate) async fn record(shared: &Shared, ip: IpAddr) {
    let ip = ip_key(ip);
    let (ip_s, subnet) = (ip.to_string(), subnet_key(ip));
    let s = Signup {
        at: (shared.clock)(),
        ip: &ip_s,
        subnet: &subnet,
    };
    if let Err(e) = shared.store.signup_add(s).await {
        tracing::error!("không ghi được lần lập nick của {ip}: {e:?}");
    }
}

/// Ngưỡng các ô số của trang quản trị.
pub fn bounds() -> [(&'static str, (u64, u64)); 10] {
    [
        ("suspiciousAfter", rules::SUSPICIOUS_AFTER),
        ("captchaLength", rules::CAPTCHA_LENGTH),
        ("captchaSecs", rules::CAPTCHA_SECS),
        ("perIpHour", rules::PER_IP_HOUR),
        ("perSubnetHour", rules::PER_SUBNET_HOUR),
        ("totalHour", rules::TOTAL_HOUR),
        ("loginFailsAfter", rules::LOGIN_FAILS_AFTER),
        ("loginIpFails", rules::LOGIN_IP_FAILS),
        ("loginAccountFails", rules::LOGIN_ACCOUNT_FAILS),
        ("loginLockMinutes", rules::LOGIN_LOCK_MINUTES),
    ]
}

#[cfg(test)]
mod tests;
