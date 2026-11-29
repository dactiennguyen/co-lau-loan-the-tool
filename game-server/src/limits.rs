//! Giới hạn để mở server ra ngoài: số kết nối cùng lúc mỗi IP, số lần đăng ký mỗi IP trong một khoảng thời gian,
//! tần suất gói của mỗi kết nối (gửi quá nhanh thì server báo Error rồi đóng).
//!
//! Cấu hình bằng biến môi trường (`Limits::from_env`, main.rs); không khai thì dùng `Limits::default()`. Test và
//! `Shared::with_today` không giới hạn (`Limits::none()`), test giới hạn tự đặt bằng `Shared::with_limits`.

use std::collections::{HashMap, VecDeque};
use std::net::IpAddr;
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};

/// Các mức giới hạn. 0 là không giới hạn mục đó.
#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Limits {
    /// Số kết nối cùng lúc tối đa từ một IP.
    pub conns_per_ip: u32,
    /// Số lần đăng ký thành công tối đa từ một IP trong `register_window`.
    pub registers_per_ip: u32,
    pub register_window: Duration,
    /// Số gói mỗi giây một kết nối được gửi đều đặn, và số gói gửi dồn một lúc (thùng token).
    pub packets_per_sec: u32,
    pub packet_burst: u32,
    /// Tính cả địa chỉ loopback (127.0.0.0/8, ::1) vào giới hạn theo IP. Mặc định không: server hiện chỉ nghe trên
    /// loopback, người ngoài vào qua proxy hay tunnel thì mọi kết nối đều là 127.0.0.1, tính theo IP sẽ chặn cả
    /// server. Tần suất gói vẫn tính cho mọi kết nối.
    pub limit_loopback: bool,
}

impl Default for Limits {
    /// Mức mặc định khi chạy server: 8 kết nối mỗi IP (vài máy sau cùng một NAT), 3 tài khoản mỗi IP mỗi giờ,
    /// 30 gói mỗi giây và dồn tới 60 gói (client đi bộ gửi Move vài lần mỗi giây, Ping mỗi ~20 giây).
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

/// Tên biến môi trường và ý nghĩa, theo thứ tự trong README.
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
    /// Không giới hạn gì (test).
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

    /// Mức mặc định, đổi bằng các biến môi trường trong `ENV` (số nguyên không âm; 0 là không giới hạn).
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

    /// Một dòng để in lúc khởi động.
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

/// Trạng thái giới hạn chung cho mọi kết nối (trong `Shared`).
pub struct Guard {
    pub limits: Limits,
    ips: Mutex<HashMap<IpAddr, PerIp>>,
}

#[derive(Default)]
struct PerIp {
    conns: u32,
    /// Lúc các lần đăng ký thành công còn trong khoảng.
    registers: VecDeque<Instant>,
}

impl PerIp {
    fn unused(&self) -> bool {
        self.conns == 0 && self.registers.is_empty()
    }

    /// Bỏ các lần đăng ký đã ra khỏi khoảng `window` tính tới `now`.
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

/// Một chỗ kết nối của IP; trả lại khi bị huỷ (kết nối đóng). `ip` là `None` khi IP không bị tính (loopback).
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

    /// IP này có bị tính vào giới hạn theo IP không (`limit_loopback`). IPv4 gói trong IPv6 (`::ffff:a.b.c.d`)
    /// tính như IPv4.
    fn counted(&self, ip: IpAddr) -> Option<IpAddr> {
        let ip = ip.to_canonical();
        (self.limits.limit_loopback || !ip.is_loopback()).then_some(ip)
    }

    /// Nhận thêm một kết nối từ `ip`; đã đủ `conns_per_ip` thì `None`.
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

    /// Số kết nối đang mở từ `ip`.
    pub fn conns(&self, ip: IpAddr) -> u32 {
        let ip = ip.to_canonical();
        self.ips.lock().unwrap().get(&ip).map_or(0, |e| e.conns)
    }

    /// Giữ một lượt đăng ký cho `ip` lúc `now` (đếm các lượt trong `register_window`); đã đủ `registers_per_ip`
    /// thì `None`. Giữ ngay khi kiểm, để nhiều kết nối cùng IP gửi Register cùng lúc không vượt được giới hạn trong
    /// lúc chờ băm mật khẩu. Đăng ký không thành thì trả lại bằng `release_register`.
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

    /// Trả lại lượt đã giữ (đăng ký không thành: tên đã có, mật khẩu không hợp lệ…).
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

/// Một lượt đăng ký đã giữ (`Guard::reserve_register`); `None` bên trong khi IP không bị giới hạn.
#[must_use]
pub struct Reserved(Option<(IpAddr, Instant)>);

/// Thùng token của một kết nối: đầy `packet_burst` token, mỗi gói tốn một, hồi `packets_per_sec` token mỗi giây.
pub struct Bucket {
    rate: f64,
    cap: f64,
    tokens: f64,
    at: Instant,
}

impl Bucket {
    pub fn new(l: &Limits, now: Instant) -> Self {
        let cap = l.packet_burst.max(1) as f64;
        Self {
            rate: l.packets_per_sec as f64,
            cap,
            tokens: cap,
            at: now,
        }
    }

    /// Nhận một gói lúc `now`; hết token (gửi quá nhanh) thì `false`. `packets_per_sec` = 0 là không giới hạn.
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

#[cfg(test)]
mod tests {
    use super::*;

    fn ip(n: u8) -> IpAddr {
        IpAddr::from([10, 0, 0, n])
    }

    #[test]
    fn connections_per_ip_are_counted_and_given_back() {
        let g = Arc::new(Guard::new(Limits {
            conns_per_ip: 2,
            ..Limits::none()
        }));
        let a = g.connect(ip(1)).unwrap();
        let _b = g.connect(ip(1)).unwrap();
        assert!(g.connect(ip(1)).is_none(), "IP thứ nhất đã đủ 2");
        assert!(g.connect(ip(2)).is_some(), "IP khác không bị tính chung");
        drop(a);
        assert_eq!(g.conns(ip(1)), 1);
        assert!(
            g.connect(ip(1)).is_some(),
            "đóng một kết nối thì có chỗ lại"
        );
    }

    #[test]
    fn registrations_per_ip_slide_with_the_window() {
        let g = Guard::new(Limits {
            registers_per_ip: 2,
            register_window: Duration::from_secs(60),
            ..Limits::none()
        });
        let t = Instant::now();
        let first = g.reserve_register(ip(1), t).unwrap();
        let second = g
            .reserve_register(ip(1), t + Duration::from_secs(10))
            .unwrap();
        assert!(g
            .reserve_register(ip(1), t + Duration::from_secs(20))
            .is_none());
        assert!(g
            .reserve_register(ip(2), t + Duration::from_secs(20))
            .is_some());
        // Đăng ký không thành thì lượt được trả lại.
        g.release_register(second);
        let _third = g
            .reserve_register(ip(1), t + Duration::from_secs(30))
            .unwrap();
        assert!(g
            .reserve_register(ip(1), t + Duration::from_secs(40))
            .is_none());
        // Lần đầu ra khỏi khoảng 60 giây thì có chỗ lại.
        drop(first);
        assert!(g
            .reserve_register(ip(1), t + Duration::from_secs(60))
            .is_some());
    }

    /// Server chỉ nghe trên loopback: người ngoài qua proxy đều là 127.0.0.1, nên mặc định không tính theo IP.
    #[test]
    fn loopback_is_not_limited_unless_asked() {
        let local = IpAddr::from([127, 0, 0, 1]);
        let mapped: IpAddr = "::ffff:10.0.0.1".parse().unwrap();
        let l = Limits {
            conns_per_ip: 1,
            registers_per_ip: 1,
            register_window: Duration::from_secs(60),
            ..Limits::none()
        };
        let g = Arc::new(Guard::new(l));
        let t = Instant::now();
        let _slots: Vec<_> = (0..5).map(|_| g.connect(local).unwrap()).collect();
        assert!((0..5).all(|_| g.reserve_register(local, t).is_some()));
        // IPv4 gói trong IPv6 tính chung với IPv4.
        let _a = g.connect(ip(1)).unwrap();
        assert!(g.connect(mapped).is_none());
        let g = Arc::new(Guard::new(Limits {
            limit_loopback: true,
            ..l
        }));
        let _a = g.connect(local).unwrap();
        assert!(g.connect(local).is_none());
    }

    #[test]
    fn idle_ips_are_forgotten() {
        let g = Arc::new(Guard::new(Limits {
            conns_per_ip: 5,
            registers_per_ip: 5,
            register_window: Duration::from_millis(1),
            ..Limits::none()
        }));
        for n in 0..=PRUNE_AT as u32 + 10 {
            let ip = IpAddr::from(n.to_be_bytes());
            let _ = g.reserve_register(ip, Instant::now() - Duration::from_secs(1));
        }
        std::thread::sleep(Duration::from_millis(5));
        let _s = g.connect(ip(1)).unwrap();
        assert_eq!(g.ips.lock().unwrap().len(), 1);
    }

    #[test]
    fn the_bucket_allows_a_burst_then_the_rate() {
        let l = Limits {
            packets_per_sec: 10,
            packet_burst: 5,
            ..Limits::none()
        };
        let t = Instant::now();
        let mut b = Bucket::new(&l, t);
        assert!((0..5).all(|_| b.take(t)));
        assert!(!b.take(t), "dồn quá 5 gói");
        // 10 gói/giây: sau 0,1 giây được thêm một gói.
        assert!(b.take(t + Duration::from_millis(100)));
        assert!(!b.take(t + Duration::from_millis(100)));
        // Đều đặn 10 gói/giây thì mãi không bị chặn.
        let mut b = Bucket::new(&l, t);
        assert!((1..1000).all(|i| b.take(t + Duration::from_millis(100 * i))));
        let mut free = Bucket::new(&Limits::none(), t);
        assert!((0..10_000).all(|_| free.take(t)));
    }

    #[test]
    fn env_overrides_the_defaults() {
        let l = Limits::from_vars(|k| match k {
            "GAME_CONNS_PER_IP" => Some("4".into()),
            "GAME_PACKETS_PER_SEC" => Some("0".into()),
            _ => None,
        })
        .unwrap();
        assert_eq!(l.conns_per_ip, 4);
        assert_eq!(l.packets_per_sec, 0);
        assert_eq!(l.registers_per_ip, Limits::default().registers_per_ip);
        let e = Limits::from_vars(|k| (k == "GAME_PACKET_BURST").then(|| "nhiều".into()));
        assert!(e.unwrap_err().contains("GAME_PACKET_BURST"));
    }
}
