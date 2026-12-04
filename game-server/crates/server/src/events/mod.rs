//! Sự kiện của cả server, đổi được lúc chạy (API quản trị `/events`, docs/rules/admin.md#sự-kiện): % Xu khóa mỗi
//! đống, % EXP thắng trận, % tỉ lệ rơi. Mức gốc cộng lịch bật, tắt theo giờ; giá trị đang áp dụng của mỗi hệ số là
//! **lớn nhất** của mức gốc và các sự kiện đang trong giờ (không cộng dồn). Lưu trong `config_versions` (`key =
//! "events"`), còn sau khi khởi động lại; `tasks/events.rs` báo cả server lúc một sự kiện bắt đầu, kết thúc.

use std::sync::Mutex;

use serde::{Deserialize, Serialize};

use game_storage::{Store, StoreError};

/// Khoảng % hợp lệ của mỗi hệ số, như `ground: xu_khoa_percent` trong world.toml.
pub const PERCENT: std::ops::RangeInclusive<u32> = 1..=1_000;
/// Một sự kiện trong lịch dài tối đa chừng này.
pub const EVENT_MAX_MS: u64 = 31 * 24 * 3_600_000;
pub const EVENTS_MAX: usize = 100;
pub const NAME_MAX: usize = 50;
/// `key` trong `config_versions`.
pub const EVENTS_KEY: &str = "events";

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub struct Percents {
    pub xu_khoa_percent: u32,
    pub exp_percent: u32,
    pub drop_percent: u32,
}

/// Một sự kiện trong lịch; hệ số bỏ trống thì không đổi hệ số đó.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct Scheduled {
    pub id: u32,
    pub name: String,
    /// ms Unix; trong giờ khi `start_ms ≤ bây giờ < end_ms`.
    pub start_ms: u64,
    pub end_ms: u64,
    #[serde(default)]
    pub xu_khoa_percent: Option<u32>,
    #[serde(default)]
    pub exp_percent: Option<u32>,
    #[serde(default)]
    pub drop_percent: Option<u32>,
}

impl Scheduled {
    pub fn active(&self, now: u64) -> bool {
        self.start_ms <= now && now < self.end_ms
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct EventsConfig {
    pub base: Percents,
    #[serde(default)]
    pub schedule: Vec<Scheduled>,
}

/// Lỗi của một cấu hình sự kiện (rỗng là hợp lệ).
pub fn problems(c: &EventsConfig) -> Vec<String> {
    let mut out = Vec::new();
    let check = |out: &mut Vec<String>, at: &str, name: &str, v: u32| {
        if !PERCENT.contains(&v) {
            out.push(format!(
                "{at}: {name} cần {}–{}",
                PERCENT.start(),
                PERCENT.end()
            ));
        }
    };
    check(&mut out, "Mức gốc", "% Xu khóa", c.base.xu_khoa_percent);
    check(&mut out, "Mức gốc", "% EXP", c.base.exp_percent);
    check(&mut out, "Mức gốc", "% tỉ lệ rơi", c.base.drop_percent);
    if c.schedule.len() > EVENTS_MAX {
        out.push(format!("Tối đa {EVENTS_MAX} sự kiện trong lịch"));
    }
    let mut ids = std::collections::HashSet::new();
    for e in &c.schedule {
        let at = format!("Sự kiện {}", e.id);
        if !ids.insert(e.id) {
            out.push(format!("{at}: mã trùng"));
        }
        let n = e.name.trim().chars().count();
        if n == 0 || n > NAME_MAX {
            out.push(format!("{at}: tên cần 1–{NAME_MAX} ký tự"));
        }
        if e.end_ms <= e.start_ms {
            out.push(format!("{at}: lúc kết thúc phải sau lúc bắt đầu"));
        } else if e.end_ms - e.start_ms > EVENT_MAX_MS {
            out.push(format!("{at}: dài tối đa 31 ngày"));
        }
        let parts = [
            ("% Xu khóa", e.xu_khoa_percent),
            ("% EXP", e.exp_percent),
            ("% tỉ lệ rơi", e.drop_percent),
        ];
        if parts.iter().all(|(_, v)| v.is_none()) {
            out.push(format!("{at}: cần ít nhất một hệ số"));
        }
        for (name, v) in parts {
            if let Some(v) = v {
                check(&mut out, &at, name, v);
            }
        }
    }
    out
}

/// "Xu khóa ×2, EXP ×1,5" của một sự kiện.
pub fn describe(e: &Scheduled) -> String {
    let x = |v: u32| {
        let s = format!("{:.2}", v as f64 / 100.0);
        let s = s
            .trim_end_matches('0')
            .trim_end_matches('.')
            .replace('.', ",");
        format!("×{s}")
    };
    [
        e.xu_khoa_percent.map(|v| format!("Xu khóa {}", x(v))),
        e.exp_percent.map(|v| format!("EXP {}", x(v))),
        e.drop_percent.map(|v| format!("tỉ lệ rơi {}", x(v))),
    ]
    .into_iter()
    .flatten()
    .collect::<Vec<_>>()
    .join(", ")
}

#[derive(Debug)]
struct State {
    cfg: EventsConfig,
    /// Mã các sự kiện đang trong giờ ở lần `tick` gần nhất.
    active: Vec<u32>,
}

#[derive(Debug)]
pub struct Events {
    state: Mutex<State>,
}

impl Events {
    /// Mức gốc theo world.toml (`ground: xu_khoa_percent`), EXP và tỉ lệ rơi 100%, lịch trống.
    pub fn new(xu_khoa_percent: u32) -> Self {
        Self {
            state: Mutex::new(State {
                cfg: EventsConfig {
                    base: Percents {
                        xu_khoa_percent,
                        exp_percent: 100,
                        drop_percent: 100,
                    },
                    schedule: Vec::new(),
                },
                active: Vec::new(),
            }),
        }
    }

    fn lock(&self) -> std::sync::MutexGuard<'_, State> {
        self.state.lock().unwrap_or_else(|e| e.into_inner())
    }

    pub fn config(&self) -> EventsConfig {
        self.lock().cfg.clone()
    }

    /// Thay cả cấu hình (đã kiểm bằng `problems`); lần `tick` sau báo các sự kiện bắt đầu, kết thúc.
    pub fn set_config(&self, cfg: EventsConfig) {
        self.lock().cfg = cfg;
    }

    /// Giá trị đang áp dụng lúc `now`: lớn nhất của mức gốc và các sự kiện trong giờ.
    pub fn effective_at(&self, now: u64) -> Percents {
        let s = self.lock();
        let mut p = s.cfg.base;
        for e in s.cfg.schedule.iter().filter(|e| e.active(now)) {
            p.xu_khoa_percent = p.xu_khoa_percent.max(e.xu_khoa_percent.unwrap_or(0));
            p.exp_percent = p.exp_percent.max(e.exp_percent.unwrap_or(0));
            p.drop_percent = p.drop_percent.max(e.drop_percent.unwrap_or(0));
        }
        p
    }

    pub fn effective(&self) -> Percents {
        self.effective_at(game_core::common::time::now_ms())
    }

    pub fn xu_khoa_percent(&self) -> u32 {
        self.effective().xu_khoa_percent
    }

    pub fn exp_percent(&self) -> u32 {
        self.effective().exp_percent
    }

    /// Hệ số khi bốc đồ rơi.
    pub fn rates(&self) -> game_core::ground::Rates {
        let p = self.effective();
        game_core::ground::Rates {
            xu_khoa_percent: p.xu_khoa_percent,
            drop_percent: p.drop_percent,
        }
    }

    /// Mã các sự kiện đang trong giờ lúc `now`, và câu báo cho các sự kiện vừa bắt đầu, vừa kết thúc so với lần gọi
    /// trước.
    pub fn tick(&self, now: u64) -> (Vec<u32>, Vec<String>) {
        let mut s = self.lock();
        let now_active: Vec<u32> = s
            .cfg
            .schedule
            .iter()
            .filter(|e| e.active(now))
            .map(|e| e.id)
            .collect();
        let mut news = Vec::new();
        for e in &s.cfg.schedule {
            let was = s.active.contains(&e.id);
            let is = now_active.contains(&e.id);
            if is && !was {
                news.push(format!(
                    "Sự kiện {}: {} tới {}",
                    e.name.trim(),
                    describe(e),
                    crate::accounts::vn_time(e.end_ms)
                ));
            } else if was && !is {
                news.push(format!("Sự kiện {} đã kết thúc", e.name.trim()));
            }
        }
        // Sự kiện bị xoá khi đang chạy cũng báo kết thúc.
        for id in &s.active {
            if !s.cfg.schedule.iter().any(|e| e.id == *id) {
                news.push("Một sự kiện đã kết thúc".to_string());
            }
        }
        s.active = now_active.clone();
        (now_active, news)
    }

    pub fn active(&self) -> Vec<u32> {
        self.lock().active.clone()
    }

    /// Đọc cấu hình đã lưu (dòng mới nhất `key = "events"`). Không đọc được hay có lỗi thì giữ mặc định, trả câu
    /// cảnh báo. Không báo cả server cho các sự kiện đang chạy sẵn lúc khởi động.
    pub async fn load_saved(&self, store: &dyn Store, now: u64) -> Result<Vec<String>, StoreError> {
        let rows = store.config_latest().await?;
        let Some(row) = rows.iter().find(|r| r.key == EVENTS_KEY) else {
            return Ok(Vec::new());
        };
        let Some(text) = &row.value else {
            return Ok(Vec::new());
        };
        let cfg: EventsConfig = match serde_json::from_str(text) {
            Ok(c) => c,
            Err(e) => {
                return Ok(vec![format!(
                    "Bỏ qua sự kiện đã lưu (phiên bản {}): JSON sai: {e}",
                    row.id
                )])
            }
        };
        let p = problems(&cfg);
        if !p.is_empty() {
            return Ok(vec![format!(
                "Bỏ qua sự kiện đã lưu (phiên bản {}): {}",
                row.id,
                p.join("; ")
            )]);
        }
        self.set_config(cfg);
        let _ = self.tick(now);
        Ok(Vec::new())
    }
}

#[cfg(test)]
mod tests;
