//! `[activity]` của `data/world.toml`: Điểm năng động của Hương Lão. Luật: docs/rules/activity.md#cấu-hình

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, NAME_MAX, XU_MAX};

const NEED_MAX: u32 = 10_000;
const STEPS_MAX: usize = 10;
const WINS_MAX: u32 = 1_000;
const POINTS_MAX: u32 = 1_000;
const SLOTS_MAX: u32 = 1_000_000;
const PERCENT_MAX: u32 = 1_000;

/// `npc` 0 là tắt: dòng menu không được định tuyến (báo "chưa mở" như mọi việc chưa có).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct ActivityRules {
    /// NPC có dòng Điểm năng động (game gốc: 102 Hương Lão Trần Bá).
    pub npc: u32,
    /// Chữ của dòng menu của NPC đó mà server định tuyến sang Điểm năng động.
    pub label: String,
    /// Điểm cần để đổi (đo: "x/100").
    pub need: u32,
    /// Số người đổi được mỗi tuần, cả server (đo: "500/500 suất").
    pub slots: u32,
    /// Điểm mỗi lần nhận thưởng nhiệm vụ ngày, tối đa `quest_max` lần mỗi ngày (đo: Cách tính điểm).
    pub quest_points: u32,
    pub quest_max: u8,
    /// Mốc trận thắng quái trong ngày, mỗi mốc `win_points` điểm (đo: Cách tính điểm).
    pub win_steps: Vec<u32>,
    pub win_points: u32,
    /// Điểm tham gia Bạch Hổ mỗi ngày, từ cấp `boss_level` (đo: Cách tính điểm).
    pub boss_points: u32,
    pub boss_level: u16,
    /// Hạn mức đổi: ⌊cấp / 10⌋ × `xu_per_10_levels` Xu (khớp ba lần đo: cấp 31, 79, 105).
    pub xu_per_10_levels: u64,
    /// Xu khóa cần = hạn mức × `cost_percent` / 100 (đo: 3.000 → 3.300, 7.000 → 7.700, 10.000 → 11.000).
    pub cost_percent: u32,
}

impl Default for ActivityRules {
    fn default() -> Self {
        ActivityRules {
            npc: 0,
            label: "Điểm năng động".into(),
            need: 100,
            slots: 500,
            quest_points: 5,
            quest_max: 3,
            win_steps: vec![10, 20, 30],
            win_points: 2,
            boss_points: 3,
            boss_level: 30,
            xu_per_10_levels: 1000,
            cost_percent: 110,
        }
    }
}

impl ActivityRules {
    pub fn enabled(&self) -> bool {
        self.npc != 0
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.activity;
    if !r.enabled() {
        return;
    }
    if cat.npc(r.npc).is_none() {
        out.push(format!("activity: NPC {} không có", r.npc));
    }
    if r.label.trim().is_empty() || r.label.chars().count() > NAME_MAX {
        out.push(format!("activity: label phải có, tối đa {NAME_MAX} ký tự"));
    }
    if r.need == 0 || r.need > NEED_MAX {
        out.push(format!("activity: need cần 1–{NEED_MAX}"));
    }
    if r.slots == 0 || r.slots > SLOTS_MAX {
        out.push(format!("activity: slots cần 1–{SLOTS_MAX}"));
    }
    if [r.quest_points, r.win_points, r.boss_points]
        .iter()
        .any(|&p| p > POINTS_MAX)
    {
        out.push(format!("activity: điểm mỗi lần tối đa {POINTS_MAX}"));
    }
    if r.win_steps.len() > STEPS_MAX {
        out.push(format!("activity: win_steps tối đa {STEPS_MAX} mốc"));
    }
    if r.win_steps.iter().any(|&s| s == 0 || s > WINS_MAX)
        || r.win_steps.windows(2).any(|w| w[0] >= w[1])
    {
        out.push(format!(
            "activity: win_steps phải tăng dần, mỗi mốc 1–{WINS_MAX}"
        ));
    }
    if r.xu_per_10_levels == 0 || r.xu_per_10_levels > XU_MAX / 1000 {
        out.push(format!(
            "activity: xu_per_10_levels cần 1–{}",
            XU_MAX / 1000
        ));
    }
    if r.cost_percent == 0 || r.cost_percent > PERCENT_MAX {
        out.push(format!("activity: cost_percent cần 1–{PERCENT_MAX}"));
    }
    if r.boss_level > cat.max_level() {
        out.push(format!(
            "activity: boss_level {} cao hơn cấp tối đa {}",
            r.boss_level,
            cat.max_level()
        ));
    }
}
