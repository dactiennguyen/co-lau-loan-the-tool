//! `[activity]` của `data/world.toml`: Điểm năng động của Hương Lão. Luật: docs/rules/activity.md#cấu-hình

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, NAME_MAX, XU_MAX};
use crate::items::Grant;
use crate::wallet::amount_text;

use super::ActivityPrice;

const NEED_MAX: u32 = 10_000;
const STEPS_MAX: usize = 10;
const WINS_MAX: u32 = 1_000;
const POINTS_MAX: u32 = 1_000;
const SLOTS_MAX: u32 = 1_000_000;
const PERCENT_MAX: u32 = 1_000;
/// Số dòng Đổi vật phẩm tối đa (mỗi dòng một nút trong hộp thoại NPC) [project đặt].
pub const ITEMS_MAX: usize = 20;
/// Lần đổi một dòng tối đa mỗi người mỗi tuần [project đặt].
pub const WEEKLY_MAX: u32 = 1_000;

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
    /// Đổi điểm lấy vật phẩm (`[[activity.items]]`, project đặt, game gốc không có): mỗi dòng một nút trong menu,
    /// trừ điểm còn để đổi. Rỗng: không có nút nào.
    pub items: Vec<ActivityItem>,
    /// Bản sửa `activity` đã lưu không có `items` (lưu trước khi có Đổi vật phẩm): không đọc, không ghi, chỉ đặt ở
    /// `ActivityRules::from_patch_json`; `tuning::pinned` lấy `items` theo world.toml.
    #[serde(skip)]
    pub missing_items: bool,
}

/// Một dòng Đổi vật phẩm: `qty` món `item` (khoá giao dịch nếu `locked`) giá `points` điểm cộng `xu` Xu (0: không tốn Xu);
/// mỗi nhân vật đổi tối đa `weekly` lần mỗi tuần, cả server tối đa `slots` lần mỗi tuần. Mã món là khoá của dòng (không trùng): số lần đã đổi lưu theo mã món.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ActivityItem {
    pub item: u32,
    pub qty: u16,
    #[serde(default = "yes")]
    pub locked: bool,
    pub points: u32,
    /// Xu thường trừ thêm mỗi lần đổi; thiếu = 0. Không ghi khi 0 để bản sửa lưu trước khi có ô này so vẫn như cũ.
    #[serde(default, skip_serializing_if = "is_zero")]
    pub xu: u64,
    pub weekly: u32,
    pub slots: u32,
}

fn is_zero(n: &u64) -> bool {
    *n == 0
}

fn yes() -> bool {
    true
}

impl ActivityItem {
    /// Giá để hiện: điểm, cộng Xu khi có.
    pub fn price(&self) -> ActivityPrice {
        match self.xu {
            0 => ActivityPrice::Points {
                points: self.points,
            },
            xu => ActivityPrice::PointsXu {
                points: self.points,
                xu: amount_text(xu),
            },
        }
    }

    pub fn grant(&self) -> Grant {
        Grant {
            locked: self.locked,
            ..Grant::new(self.item, self.qty)
        }
    }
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
            items: Vec::new(),
            missing_items: false,
        }
    }
}

impl ActivityRules {
    pub fn enabled(&self) -> bool {
        self.npc != 0
    }

    /// Dòng Đổi vật phẩm của món `item`.
    pub fn item(&self, item: u32) -> Option<&ActivityItem> {
        self.items.iter().find(|r| r.item == item)
    }

    /// Đọc JSON của bản sửa `activity`, ghi lại nếu không có `items` (`missing_items`).
    pub fn from_patch_json(v: &serde_json::Value) -> Result<Self, serde_json::Error> {
        let mut r: ActivityRules = serde_json::from_value(v.clone())?;
        r.missing_items = v.get("items").is_none();
        Ok(r)
    }

    /// JSON của bản sửa, không có `items` khi bản lưu không có, để lưu lại hay so vẫn như bản gốc.
    pub fn to_patch_json(&self) -> serde_json::Result<serde_json::Value> {
        let mut v = serde_json::to_value(self)?;
        if self.missing_items {
            if let Some(o) = v.as_object_mut() {
                o.remove("items");
            }
        }
        Ok(v)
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
    items_problems(cat, out);
    if r.boss_level > cat.max_level() {
        out.push(format!(
            "activity: boss_level {} cao hơn cấp tối đa {}",
            r.boss_level,
            cat.max_level()
        ));
    }
}

/// `[[activity.items]]`: món có trong dữ liệu, không trùng, số lượng 1–chồng tối đa của món, giá 1–`need` điểm và 0–`XU_MAX`
/// Xu, lượt mỗi người
/// 1–`WEEKLY_MAX`, suất cả server 1–`SLOTS_MAX`, tối đa `ITEMS_MAX` dòng.
fn items_problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.activity;
    if r.items.len() > ITEMS_MAX {
        out.push(format!("activity: items tối đa {ITEMS_MAX} dòng"));
    }
    for (i, row) in r.items.iter().enumerate() {
        let at = format!("activity: items[{i}] (món {})", row.item);
        let Some(def) = cat.item(row.item) else {
            out.push(format!("{at}: món không có"));
            continue;
        };
        if r.items[..i].iter().any(|x| x.item == row.item) {
            out.push(format!("{at}: trùng món với dòng trước"));
        }
        let stack = def.stack.max(1);
        if row.qty == 0 || row.qty > stack {
            out.push(format!("{at}: qty cần 1–{stack}"));
        }
        if row.points == 0 || row.points > r.need {
            out.push(format!("{at}: points cần 1–{} (need)", r.need));
        }
        if row.xu > XU_MAX {
            out.push(format!("{at}: xu cần 0–{XU_MAX}"));
        }
        if row.weekly == 0 || row.weekly > WEEKLY_MAX {
            out.push(format!("{at}: weekly cần 1–{WEEKLY_MAX}"));
        }
        if row.slots == 0 || row.slots > SLOTS_MAX {
            out.push(format!("{at}: slots cần 1–{SLOTS_MAX}"));
        }
    }
}
