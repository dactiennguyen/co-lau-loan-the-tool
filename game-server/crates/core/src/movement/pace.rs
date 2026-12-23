//! Tách mạng lag với chơi tăng tốc. Lag chỉ làm gói tới muộn: quãng đi client báo không bao giờ quá giờ thật cộng độ trễ.
//! Luật và số đo: docs/rules/movement.md#mạng-lag-hay-tăng-tốc

use std::time::{Duration, Instant};

use super::{Reject, JUMP_TIME};

/// Mạng đứng tới chừng này vẫn coi là lag.
pub const LAG_MAX: Duration = Duration::from_secs(10);
/// Quỹ giờ còn dưới chừng này là đã đi nhanh hơn giờ thật.
const FAST_UNDER: f64 = 1.0;
/// Sai số cho phép của quãng đi, đồng hồ máy.
const MARGIN: f64 = 1.05;
/// Client chỉ báo vị trí khi đã qua chừng này giây của đồng hồ máy (`RemoteWorld.MoveIntervalMs`).
const REPORT_SECS: f64 = 0.1;
/// Một bước xa hơn chừng này giây chạy không phải là chạy.
const LEAP_SECS: f64 = 1.0;
/// Phần `JUMP_TIME` chừa cho trễ mạng (cú nhảy thật dài 640 ms).
const JUMP_LAG: Duration = JUMP_TIME.saturating_sub(Duration::from_millis(640));

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Pace {
    /// Quãng đi hợp với giờ thật.
    Steady,
    /// Đi nhiều hơn giờ thật cho phép, đã trừ `LAG_MAX`.
    Fast,
    /// Một bước quá xa cả chỗ vừa báo lẫn chỗ server giữ.
    Leap,
}

/// Quỹ giờ của quãng đi ngang client **báo**, kể cả bước bị từ chối. Giữ suốt kết nối: qua cổng không được quỹ mới.
#[derive(Debug, Clone, Copy)]
pub struct RunMeter {
    spare: f64,
    last: Option<(Instant, u16)>,
}

impl Default for RunMeter {
    fn default() -> Self {
        Self {
            spare: LAG_MAX.as_secs_f64(),
            last: None,
        }
    }
}

impl RunMeter {
    /// `held` là chỗ server đang giữ: client về đó khi nhận Position, quãng về không phải là đi.
    pub fn claim(&mut self, now: Instant, x: u16, held: u16, speed: u32) -> Pace {
        let (at, from) = self.last.unwrap_or((now, held));
        self.last = Some((now, x));
        let gained = now.saturating_duration_since(at).as_secs_f64() * MARGIN;
        self.spare = (self.spare + gained).min(LAG_MAX.as_secs_f64());
        let run = x.abs_diff(from).min(x.abs_diff(held)) as f64 / speed.max(1) as f64;
        if run > LEAP_SECS {
            return Pace::Leap;
        }
        // Bước vừa bị kéo về chỗ cũ thì quãng thấy được ngắn hơn quãng đã chạy: tính ít nhất một nhịp báo.
        self.spare = (self.spare - run.max(REPORT_SECS)).max(0.0);
        if self.spare < FAST_UNDER {
            Pace::Fast
        } else {
            Pace::Steady
        }
    }
}

/// Đợt bước bị từ chối do lag: từ bước đầu tới khi có bước được nhận, tối đa `LAG_MAX`.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct LagRun {
    since: Option<Instant>,
}

impl LagRun {
    /// Vừa tới bản đồ: gói Move của bản đồ cũ còn đang trên đường.
    pub fn arrived(now: Instant) -> Self {
        Self { since: Some(now) }
    }

    pub fn accepted(&mut self) {
        self.since = None;
    }

    /// Bước bị từ chối này có phải do lag; `gap` là thời gian từ gói Move trước.
    pub fn rejected(&mut self, now: Instant, why: Reject, pace: Pace, gap: Duration) -> bool {
        if pace == Pace::Fast {
            return false;
        }
        if let Some(t) = self.since {
            return now.saturating_duration_since(t) <= LAG_MAX;
        }
        let lag = match why {
            Reject::Speed => pace == Pace::Steady,
            Reject::JumpTime => gap >= JUMP_LAG,
            Reject::Outside | Reject::Physics => false,
        };
        if lag {
            self.since = Some(now);
        }
        lag
    }
}

/// Đồng hồ của client qua nhịp Ping (`GameConnection.PingLoop`): trên bản đồ mỗi 30 s; chỗ khác (trong trận) cách nhau ít
/// nhất 2 s và chỉ gửi khi Ping trước đã có trả lời.
#[derive(Debug, Clone, Default)]
pub struct ClockMeter {
    last: Option<Instant>,
    map: Vec<Duration>,
    probes: u32,
    probed: Duration,
}

impl ClockMeter {
    const MAP_EVERY: Duration = Duration::from_secs(30);
    const PROBE_EVERY: Duration = Duration::from_secs(2);
    /// Cách nhau dưới chừng này là nhịp 2 s; nhịp 30 s chỉ xét tới khoảng ×4.
    const MAP_FROM: Duration = Duration::from_secs(7);
    /// Mở lại app cũng gửi một Ping, nhưng không đều: cần chừng này khoảng liền nhau, lệch trung vị không quá `EVEN`.
    const MAP_RUN: usize = 6;
    const EVEN: f64 = 0.15;
    /// 40 × 2 s trừ một lần trễ `LAG_MAX` vẫn trên mức `SLOWEST`.
    const PROBE_RUN: u32 = 40;
    /// Nhịp ngắn hơn chừng này phần của nhịp đúng mới là đồng hồ chạy nhanh.
    const SLOWEST: f64 = 0.85;
    /// Dày hơn nữa thì là công cụ tự gửi Ping (test, bot), không phải nhịp của game.
    const FASTEST: f64 = 10.0;

    /// Trả số lần nhanh hơn giờ thật (2.0 là gấp đôi) khi đủ một đoạn chạy nhanh; đoạn sau đếm lại từ đầu.
    pub fn ping(&mut self, now: Instant) -> Option<f64> {
        let gap = now.saturating_duration_since(self.last.replace(now)?);
        if gap < Self::MAP_FROM {
            self.map.clear();
            self.probes += 1;
            self.probed += gap;
            if self.probes < Self::PROBE_RUN {
                return None;
            }
            let mean = self.probed / self.probes;
            (self.probes, self.probed) = (0, Duration::ZERO);
            return Self::rate(Self::PROBE_EVERY, mean);
        }
        (self.probes, self.probed) = (0, Duration::ZERO);
        self.map.push(gap);
        if self.map.len() < Self::MAP_RUN {
            return None;
        }
        let mut sorted = self.map.clone();
        sorted.sort_unstable();
        let mid = sorted[sorted.len() / 2];
        let even = sorted
            .iter()
            .all(|g| (g.as_secs_f64() / mid.as_secs_f64() - 1.0).abs() <= Self::EVEN);
        let rate = Self::rate(Self::MAP_EVERY, mid).filter(|_| even);
        if rate.is_some() {
            self.map.clear();
        } else {
            self.map.remove(0);
        }
        rate
    }

    fn rate(expected: Duration, got: Duration) -> Option<f64> {
        let (want, got) = (expected.as_secs_f64(), got.as_secs_f64());
        (got < want * Self::SLOWEST && got * Self::FASTEST >= want).then(|| want / got)
    }
}

#[cfg(test)]
mod tests;
