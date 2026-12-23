//! Bảng `[daily]` của `data/world.toml` và chỗ sai của bảng. Luật: docs/rules/daily.md#cấu-hình

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, ID_MAX, NAME_MAX, TEXT_MAX, XU_MAX};

#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(rename_all = "snake_case")]
pub enum DailyKind {
    Xu,
    UseItem,
    Boss,
    /// Của project, game gốc không có.
    Kill,
    Upgrade,
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct DailyDef {
    pub id: u32,
    pub name: String,
    /// `%d` là chỗ của "tiến độ/mục tiêu".
    pub text: String,
    pub kind: DailyKind,
    /// Mục tiêu = `count + per_level × cấp lúc nhận`.
    pub count: u32,
    #[serde(default)]
    pub per_level: u32,
    #[serde(default = "yes")]
    pub enabled: bool,
}

fn yes() -> bool {
    true
}

impl DailyDef {
    pub fn target(&self, level: u16) -> u32 {
        let t = self.count as u64 + self.per_level as u64 * level as u64;
        t.min(i32::MAX as u64) as u32
    }

    pub fn describe(&self, progress: u32, target: u32) -> String {
        self.text.replacen("%d", &format!("{progress}/{target}"), 1)
    }
}

/// Một mốc thưởng. `xu` là **Xu khóa** (tên trường giữ là `xu` cho bảng cũ); `plain_xu` là Xu thường (chủ game thêm
/// 12/12, game gốc chỉ thưởng Xu khóa), thiếu thì 0.
#[derive(Debug, Clone, Copy, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct DailyReward {
    pub level: u16,
    pub exp: u64,
    pub xu: u64,
    #[serde(default)]
    pub plain_xu: u64,
}

/// Thưởng một lần trả nhiệm vụ ở một cấp (`DailyRules::reward`).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct DailyPay {
    pub exp: u64,
    pub xu_khoa: u64,
    pub xu: u64,
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct DailyRules {
    pub npc: u32,
    pub per_day: u8,
    /// Cấp lúc nhận làm tròn xuống bội số của `reward_step` (ít nhất một bậc).
    pub reward_step: u16,
    /// Tăng dần; giữa và ngoài các mốc thì nội suy thẳng.
    pub rewards: Vec<DailyReward>,
    #[serde(rename = "quest")]
    pub quests: Vec<DailyDef>,
}

impl Default for DailyRules {
    fn default() -> Self {
        Self {
            npc: 0,
            per_day: 3,
            reward_step: 10,
            rewards: Vec::new(),
            quests: Vec::new(),
        }
    }
}

impl DailyRules {
    pub fn quest(&self, id: u32) -> Option<&DailyDef> {
        self.quests.iter().find(|q| q.id == id)
    }

    pub fn reward(&self, level: u16) -> DailyPay {
        let step = self.reward_step.max(1);
        let tier = (level / step * step).max(step) as f64;
        let pts = &self.rewards;
        let (a, b) = match pts.len() {
            0 => return DailyPay::default(),
            1 => {
                return DailyPay {
                    exp: pts[0].exp,
                    xu_khoa: pts[0].xu,
                    xu: pts[0].plain_xu,
                }
            }
            n => {
                let i = pts
                    .windows(2)
                    .position(|w| tier <= w[1].level as f64)
                    .unwrap_or(n - 2);
                (pts[i], pts[i + 1])
            }
        };
        let t = (tier - a.level as f64) / (b.level as f64 - a.level as f64);
        let lerp = |x: u64, y: u64| {
            let v = x as f64 + (y as f64 - x as f64) * t;
            (v.round().max(0.0) as u64).min(XU_MAX)
        };
        DailyPay {
            exp: lerp(a.exp, b.exp),
            xu_khoa: lerp(a.xu, b.xu),
            xu: lerp(a.plain_xu, b.plain_xu),
        }
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let d = &cat.daily;
    if d.npc != 0 && cat.npc(d.npc).is_none() {
        out.push(format!("daily: NPC {} không có", d.npc));
    }
    if !(1..=100).contains(&d.per_day) {
        out.push("daily: per_day phải từ 1 tới 100".into());
    }
    if d.reward_step == 0 {
        out.push("daily: reward_step phải lớn hơn 0".into());
    }
    if d.rewards.windows(2).any(|w| w[0].level >= w[1].level) {
        out.push("daily: rewards phải theo level tăng dần, không trùng".into());
    }
    for r in &d.rewards {
        if r.exp > XU_MAX || r.xu > XU_MAX || r.plain_xu > XU_MAX {
            out.push(format!(
                "daily: phần thưởng bậc {} quá lớn (tối đa {XU_MAX})",
                r.level
            ));
        }
    }
    let mut seen = std::collections::HashSet::new();
    for q in &d.quests {
        let at = format!("nhiệm vụ ngày {}", q.id);
        if !seen.insert(q.id) {
            out.push(format!("{at}: mã bị trùng"));
        }
        if q.id > ID_MAX {
            out.push(format!("{at}: mã {} lớn hơn {ID_MAX}", q.id));
        }
        if q.name.trim().is_empty() || q.name.chars().count() > NAME_MAX {
            out.push(format!("{at}: tên phải có, tối đa {NAME_MAX} ký tự"));
        }
        if !q.text.contains("%d") || q.text.chars().count() > TEXT_MAX {
            out.push(format!(
                "{at}: text phải có %d (chỗ của tiến độ), tối đa {TEXT_MAX} ký tự"
            ));
        }
        if q.count == 0 && q.per_level == 0 {
            out.push(format!("{at}: mục tiêu bằng 0 (count và per_level)"));
        }
        if q.count as u64 + q.per_level as u64 * cat.max_level() as u64 > i32::MAX as u64 {
            out.push(format!("{at}: mục tiêu quá lớn"));
        }
    }
    if d.npc != 0 {
        if !d.quests.iter().any(|q| q.enabled) {
            out.push("daily: có NPC nhưng không có nhiệm vụ nào bật".into());
        }
        if d.rewards.is_empty() {
            out.push("daily: có NPC nhưng không có mốc phần thưởng nào (rewards)".into());
        }
    }
}
