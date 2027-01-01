//! Giới hạn kết nối, đăng ký theo IP và tần suất gói (`docs/rules/limits.md`).

use std::collections::{HashMap, VecDeque};
use std::net::IpAddr;
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};

use game_protocol::c2s;

/// Các mức giới hạn. 0 là không giới hạn mục đó.
#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Limits {
    pub conns_per_ip: u32,
    pub registers_per_ip: u32,
    pub register_window: Duration,
    pub packets_per_sec: u32,
    pub packet_burst: u32,
    /// Mặc định không tính loopback (lý do: `docs/rules/limits.md`).
    pub limit_loopback: bool,
}

impl Default for Limits {
    fn default() -> Self {
        Self {
            conns_per_ip: 8,
            registers_per_ip: 3,
            register_window: Duration::from_secs(3600),
            packets_per_sec: 30,
            packet_burst: 60,
            limit_loopback: false,
        }
    }
}

/// Theo thứ tự trong README.
pub const ENV: [(&str, &str); 6] = [
    ("GAME_CONNS_PER_IP", "kết nối cùng lúc mỗi IP"),
    (
        "GAME_REGISTERS_PER_IP",
        "lần đăng ký mỗi IP trong một khoảng",
    ),
    ("GAME_REGISTER_WINDOW_SECS", "khoảng đó, giây"),
    ("GAME_PACKETS_PER_SEC", "gói mỗi giây mỗi kết nối"),
    ("GAME_PACKET_BURST", "gói gửi dồn một lúc"),
    (
        "GAME_LIMIT_LOOPBACK",
        "1 thì tính cả 127.0.0.1, ::1 vào giới hạn theo IP",
    ),
];

impl Limits {
    pub fn none() -> Self {
        Self {
            conns_per_ip: 0,
            registers_per_ip: 0,
            register_window: Duration::ZERO,
            packets_per_sec: 0,
            packet_burst: 0,
            limit_loopback: false,
        }
    }

    pub fn from_env() -> Result<Self, String> {
        Self::from_vars(|k| std::env::var(k).ok())
    }

    pub fn from_vars(get: impl Fn(&str) -> Option<String>) -> Result<Self, String> {
        let mut l = Self::default();
        let num = |k: &str, v: &mut u32| -> Result<(), String> {
            if let Some(s) = get(k).filter(|s| !s.trim().is_empty()) {
                *v = s
                    .trim()
                    .parse()
                    .map_err(|_| format!("{k} phải là số nguyên không âm, không phải {s:?}"))?;
            }
            Ok(())
        };
        let mut window = l.register_window.as_secs() as u32;
        num(ENV[0].0, &mut l.conns_per_ip)?;
        num(ENV[1].0, &mut l.registers_per_ip)?;
        num(ENV[2].0, &mut window)?;
        num(ENV[3].0, &mut l.packets_per_sec)?;
        num(ENV[4].0, &mut l.packet_burst)?;
        let mut loopback = l.limit_loopback as u32;
        num(ENV[5].0, &mut loopback)?;
        l.limit_loopback = loopback != 0;
        l.register_window = Duration::from_secs(window as u64);
        if l.packets_per_sec > 0 && l.packet_burst == 0 {
            l.packet_burst = l.packets_per_sec;
        }
        Ok(l)
    }

    pub fn describe(&self) -> String {
        let n = |v: u32| {
            if v == 0 {
                "không giới hạn".to_string()
            } else {
                v.to_string()
            }
        };
        format!(
            "kết nối mỗi IP: {}; đăng ký mỗi IP: {} trong {} giây; gói mỗi kết nối: {}/giây, dồn {}{}",
            n(self.conns_per_ip),
            n(self.registers_per_ip),
            self.register_window.as_secs(),
            n(self.packets_per_sec),
            n(self.packet_burst),
            if self.limit_loopback {
                ""
            } else {
                " (127.0.0.1, ::1 không tính theo IP)"
            }
        )
    }
}

pub struct Guard {
    pub limits: Limits,
    ips: Mutex<HashMap<IpAddr, PerIp>>,
}

#[derive(Default)]
struct PerIp {
    conns: u32,
    registers: VecDeque<Instant>,
}

impl PerIp {
    fn unused(&self) -> bool {
        self.conns == 0 && self.registers.is_empty()
    }

    fn prune(&mut self, window: Duration, now: Instant) {
        while self
            .registers
            .front()
            .is_some_and(|&t| now.saturating_duration_since(t) >= window)
        {
            self.registers.pop_front();
        }
    }
}

/// Bảng IP lớn hơn chừng này thì mỗi kết nối mới dọn các IP không còn gì (không kết nối, hết lượt đăng ký trong khoảng).
const PRUNE_AT: usize = 256;

/// Trả lại khi bị huỷ (kết nối đóng); `ip` là `None` khi IP không bị tính (loopback).
pub struct Slot {
    guard: Arc<Guard>,
    ip: Option<IpAddr>,
}

impl Drop for Slot {
    fn drop(&mut self) {
        let Some(ip) = self.ip else {
            return;
        };
        let mut ips = self.guard.ips.lock().unwrap();
        if let Some(e) = ips.get_mut(&ip) {
            e.conns = e.conns.saturating_sub(1);
            e.prune(self.guard.limits.register_window, Instant::now());
            if e.unused() {
                ips.remove(&ip);
            }
        }
    }
}

impl Guard {
    pub fn new(limits: Limits) -> Self {
        Self {
            limits,
            ips: Mutex::new(HashMap::new()),
        }
    }

    /// IPv4 gói trong IPv6 (`::ffff:a.b.c.d`) tính như IPv4.
    fn counted(&self, ip: IpAddr) -> Option<IpAddr> {
        let ip = ip.to_canonical();
        (self.limits.limit_loopback || !ip.is_loopback()).then_some(ip)
    }

    pub fn connect(self: &Arc<Self>, ip: IpAddr) -> Option<Slot> {
        let Some(ip) = self.counted(ip) else {
            return Some(Slot {
                guard: self.clone(),
                ip: None,
            });
        };
        let mut ips = self.ips.lock().unwrap();
        if ips.len() > PRUNE_AT {
            let (window, now) = (self.limits.register_window, Instant::now());
            ips.retain(|_, e| {
                e.prune(window, now);
                !e.unused()
            });
        }
        let e = ips.entry(ip).or_default();
        let max = self.limits.conns_per_ip;
        if max > 0 && e.conns >= max {
            return None;
        }
        e.conns += 1;
        Some(Slot {
            guard: self.clone(),
            ip: Some(ip),
        })
    }

    pub fn conns(&self, ip: IpAddr) -> u32 {
        let ip = ip.to_canonical();
        self.ips.lock().unwrap().get(&ip).map_or(0, |e| e.conns)
    }

    /// Giữ ngay khi kiểm, để Register cùng lúc từ một IP không vượt giới hạn trong lúc chờ băm mật khẩu.
    pub fn reserve_register(&self, ip: IpAddr, now: Instant) -> Option<Reserved> {
        let max = self.limits.registers_per_ip;
        let Some(ip) = self.counted(ip).filter(|_| max > 0) else {
            return Some(Reserved(None));
        };
        let mut ips = self.ips.lock().unwrap();
        let e = ips.entry(ip).or_default();
        e.prune(self.limits.register_window, now);
        if e.registers.len() as u32 >= max {
            if e.unused() {
                ips.remove(&ip);
            }
            return None;
        }
        e.registers.push_back(now);
        Some(Reserved(Some((ip, now))))
    }

    pub fn release_register(&self, r: Reserved) {
        let Some((ip, at)) = r.0 else {
            return;
        };
        let mut ips = self.ips.lock().unwrap();
        if let Some(e) = ips.get_mut(&ip) {
            if let Some(k) = e.registers.iter().position(|&t| t == at) {
                e.registers.remove(k);
            }
            if e.unused() {
                ips.remove(&ip);
            }
        }
    }
}

#[must_use]
pub struct Reserved(Option<(IpAddr, Instant)>);

/// Đầy `packet_burst` token, mỗi gói tốn một, hồi `packets_per_sec` token mỗi giây.
pub struct Bucket {
    rate: f64,
    cap: f64,
    tokens: f64,
    at: Instant,
}

impl Bucket {
    pub fn new(l: &Limits, now: Instant) -> Self {
        Self::holding(l, l.packet_burst, l.packets_per_sec as f64, now)
    }

    /// Thùng chứa `cap` gói, hồi `rate` token mỗi giây; `rate` 0 khi `packets_per_sec` 0 (tắt giới hạn).
    fn holding(l: &Limits, cap: u32, rate: f64, now: Instant) -> Self {
        let cap = cap.max(1) as f64;
        Self {
            rate: if l.packets_per_sec == 0 { 0.0 } else { rate },
            cap,
            tokens: cap,
            at: now,
        }
    }

    pub fn take(&mut self, now: Instant) -> bool {
        if self.rate <= 0.0 {
            return true;
        }
        let dt = now.saturating_duration_since(self.at).as_secs_f64();
        self.at = now;
        self.tokens = (self.tokens + dt * self.rate).min(self.cap);
        if self.tokens < 1.0 {
            return false;
        }
        self.tokens -= 1.0;
        true
    }
}

/// Số gói Move thừa được bỏ qua trước khi coi là gửi phá: client gửi tối đa 10 Move mỗi giây và chỉ biết mạng chết im sau
/// 90 tới 120 giây, nên mạng thông lại thì dồn về nhiều nhất chừng này.
const MOVE_BACKLOG: u32 = 1200;
/// Thùng Move dồn hồi chậm: chỉ đỡ những lần mạng đứng rồi thông, không cho gửi thừa Move mãi (hồi bằng `moves` thì
/// một client gửi 60 Move mỗi giây không bao giờ bị đóng, mỗi Move lại gửi cho cả bản đồ).
const MOVE_BACKLOG_PER_SEC: f64 = 1.0;

/// Làm gì với một gói vừa tới, xét theo tần suất.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Gate {
    Take,
    /// Bỏ gói này, giữ kết nối.
    Skip,
    Close,
}

/// Tần suất gói của một kết nối. Move đếm riêng vì client gửi theo đồng hồ chứ không chờ trả lời: mạng đứng vài giây rồi
/// thông thì mọi Move trong lúc đó tới cùng lúc, không phải lỗi của người chơi (`docs/rules/limits.md#tần-suất-gói`).
pub struct Packets {
    other: Bucket,
    moves: Bucket,
    late_moves: Bucket,
}

impl Packets {
    pub fn new(l: &Limits, now: Instant) -> Self {
        Self {
            other: Bucket::new(l, now),
            moves: Bucket::new(l, now),
            late_moves: Bucket::holding(l, MOVE_BACKLOG, MOVE_BACKLOG_PER_SEC, now),
        }
    }

    pub fn check(&mut self, opcode: u16, now: Instant) -> Gate {
        let (bucket, late) = match opcode {
            c2s::MOVE => (&mut self.moves, Some(&mut self.late_moves)),
            _ => (&mut self.other, None),
        };
        if bucket.take(now) {
            Gate::Take
        } else if late.is_some_and(|b| b.take(now)) {
            Gate::Skip
        } else {
            Gate::Close
        }
    }
}

/// IP thật của người gọi một cổng HTTP đứng sau proxy (API công khai, cổng quản trị): khi `trust` thì lấy địa chỉ cuối
/// cùng của `forwarded` (giá trị `X-Forwarded-For` cuối cùng của request: proxy trước mặt ghi vào, các địa chỉ trước đó
/// người gọi tự thêm được); không tin, không có hay không đọc được thì là `peer` (IP của kết nối). IPv4 gói trong IPv6
/// tính như IPv4.
pub fn forwarded_ip(peer: IpAddr, forwarded: Option<&str>, trust: bool) -> IpAddr {
    forwarded
        .filter(|_| trust)
        .and_then(|v| v.rsplit(',').next()?.trim().parse::<IpAddr>().ok())
        .unwrap_or(peer)
        .to_canonical()
}

/// Kết nối tới từ chính máy này hay mạng riêng (proxy cùng máy, cổng Docker): loopback, IPv4 10/8, 172.16/12,
/// 192.168/16, IPv6 `fc00::/7`.
pub fn is_local_peer(ip: IpAddr) -> bool {
    match ip.to_canonical() {
        IpAddr::V4(v4) => v4.is_loopback() || v4.is_private(),
        IpAddr::V6(v6) => v6.is_loopback() || (v6.segments()[0] & 0xfe00) == 0xfc00,
    }
}

#[cfg(test)]
mod tests;
