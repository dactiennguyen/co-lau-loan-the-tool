//! Nhiệm vụ chính: các bước, yêu cầu, phần thưởng. Luật: docs/rules/quests.md

use std::collections::{HashMap, HashSet};

use serde::{Deserialize, Serialize};

use super::*;

/// `say` là lời NPC lúc xong bước: của NPC trong bước, không thì của người giao nhiệm vụ.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(tag = "kind", rename_all = "snake_case", deny_unknown_fields)]
pub enum Step {
    Level {
        level: u16,
        text: String,
        #[serde(default, skip_serializing_if = "Option::is_none")]
        say: Option<String>,
    },
    Talk {
        npc: u32,
        text: String,
        #[serde(default, skip_serializing_if = "Option::is_none")]
        say: Option<String>,
    },
    Give {
        npc: u32,
        item: u32,
        count: u32,
        text: String,
        #[serde(default, skip_serializing_if = "Option::is_none")]
        say: Option<String>,
    },
    Kill {
        mob: u32,
        count: u32,
        text: String,
        #[serde(default, skip_serializing_if = "Option::is_none")]
        say: Option<String>,
    },
    Reach {
        map: u16,
        text: String,
        #[serde(default, skip_serializing_if = "Option::is_none")]
        say: Option<String>,
    },
    Stat {
        text: String,
        #[serde(default, skip_serializing_if = "Option::is_none")]
        say: Option<String>,
    },
    Skill {
        text: String,
        #[serde(default, skip_serializing_if = "Option::is_none")]
        say: Option<String>,
    },
    Damage {
        mob: u32,
        amount: u32,
        text: String,
        #[serde(default, skip_serializing_if = "Option::is_none")]
        say: Option<String>,
    },
    Duel {
        npc: u32,
        mob: u32,
        /// Số lần phải thắng (nhiệm vụ 59 "Đánh bại Lính Lam Lĩnh" 3 lần); không khai: 1.
        #[serde(default = "one", skip_serializing_if = "is_one")]
        count: u32,
        text: String,
        #[serde(default, skip_serializing_if = "Option::is_none")]
        say: Option<String>,
    },
    /// Mở một bảng của client (Nhiệm vụ tân thủ: Cẩm nang, bảng Bản thân, tab Chỉ số, tab Kỹ năng). Client báo bằng gói
    /// OpenPanel, như `c2s/1194` của game gốc gửi một lần mỗi bước.
    Open {
        panel: Panel,
        text: String,
        #[serde(default, skip_serializing_if = "Option::is_none")]
        say: Option<String>,
    },
}

/// Bảng của bước `open`; số là byte của gói OpenPanel.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(rename_all = "snake_case")]
pub enum Panel {
    /// Cẩm nang (Menu → Cẩm nang).
    Guide = 0,
    /// Bảng Bản thân (chạm khung nhân vật).
    Character = 1,
    /// Bảng Bản thân ở tab Chỉ số.
    Stats = 2,
    /// Bảng Bản thân ở tab Kỹ năng.
    Skills = 3,
}

impl Panel {
    pub fn from_u8(v: u8) -> Option<Panel> {
        match v {
            0 => Some(Panel::Guide),
            1 => Some(Panel::Character),
            2 => Some(Panel::Stats),
            3 => Some(Panel::Skills),
            _ => None,
        }
    }
}

impl Step {
    pub fn text(&self) -> &str {
        match self {
            Step::Level { text, .. }
            | Step::Talk { text, .. }
            | Step::Give { text, .. }
            | Step::Kill { text, .. }
            | Step::Reach { text, .. }
            | Step::Stat { text, .. }
            | Step::Skill { text, .. }
            | Step::Damage { text, .. }
            | Step::Duel { text, .. }
            | Step::Open { text, .. } => text,
        }
    }

    pub fn say(&self) -> Option<&str> {
        match self {
            Step::Level { say, .. }
            | Step::Talk { say, .. }
            | Step::Give { say, .. }
            | Step::Kill { say, .. }
            | Step::Reach { say, .. }
            | Step::Stat { say, .. }
            | Step::Skill { say, .. }
            | Step::Damage { say, .. }
            | Step::Duel { say, .. }
            | Step::Open { say, .. } => say.as_deref(),
        }
    }

    pub fn npc(&self) -> Option<u32> {
        match self {
            Step::Talk { npc, .. } | Step::Give { npc, .. } | Step::Duel { npc, .. } => Some(*npc),
            _ => None,
        }
    }

    pub fn need(&self) -> u32 {
        match self {
            Step::Give { count, .. } | Step::Kill { count, .. } | Step::Duel { count, .. } => {
                *count
            }
            Step::Damage { amount, .. } => *amount,
            _ => 1,
        }
    }
}

#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct Requires {
    #[serde(default)]
    pub level: u16,
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub quest: Option<u32>,
}

#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct Reward {
    #[serde(default)]
    pub exp: u64,
    /// Xu khóa, như hộp thưởng của game gốc ("630 Xu khóa").
    #[serde(default)]
    pub xu: u64,
    /// `[mã vật phẩm, số lượng]`.
    #[serde(default)]
    pub items: Vec<(u32, u16)>,
    /// Thay cho `items` khi nhân vật là nữ.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub female: Option<Vec<(u32, u16)>>,
    /// Thêm một món trong danh sách.
    #[serde(default)]
    pub one_of: Vec<(u32, u16)>,
}

impl Reward {
    pub fn all_items(&self) -> impl Iterator<Item = &(u32, u16)> {
        self.items
            .iter()
            .chain(self.female.iter().flatten())
            .chain(&self.one_of)
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct QuestDef {
    pub id: u32,
    pub name: String,
    #[serde(default)]
    pub description: String,
    /// Nói chuyện với NPC này để nhận thưởng khi lần trước túi đầy.
    pub giver: u32,
    #[serde(default)]
    pub requires: Requires,
    pub steps: Vec<Step>,
    #[serde(default)]
    pub reward: Reward,
}

pub(crate) fn check_quests(cat: &Catalog, out: &mut Vec<String>) {
    let max_level = cat.max_level();
    let npcs: HashSet<u32> = cat.npcs.iter().map(|n| n.id).collect();
    let mobs: HashSet<u32> = cat.mobs.iter().map(|m| m.id).collect();
    let quests: HashSet<u32> = cat.quests.iter().map(|q| q.id).collect();
    for q in &cat.quests {
        let at = format!("nhiệm vụ {}", q.id);
        if q.name.trim().is_empty() {
            out.push(format!("{at}: thiếu tên"));
        }
        if !npcs.contains(&q.giver) {
            out.push(format!("{at}: NPC giao nhiệm vụ {} không có", q.giver));
        }
        match q.requires.quest {
            Some(r) if r == q.id => out.push(format!("{at}: yêu cầu chính nó")),
            Some(r) if !quests.contains(&r) => {
                out.push(format!("{at}: nhiệm vụ yêu cầu {r} không có"))
            }
            _ => {}
        }
        if q.steps.is_empty() {
            out.push(format!("{at}: không có bước nào"));
        }
        if q.steps.len() > STEPS_MAX {
            out.push(format!("{at}: quá {STEPS_MAX} bước"));
        }
        let r = &q.reward;
        let most = r.items.len().max(r.female.as_ref().map_or(0, |f| f.len()))
            + !r.one_of.is_empty() as usize;
        if most > REWARD_ITEMS_MAX || r.one_of.len() > REWARD_ITEMS_MAX {
            out.push(format!("{at}: quá {REWARD_ITEMS_MAX} vật phẩm thưởng"));
        }
        long(out, &at, "tên", &q.name, NAME_MAX);
        long(out, &at, "mô tả", &q.description, DESCRIPTION_MAX);
        for (i, step) in q.steps.iter().enumerate() {
            let at = format!("{at}, bước {}", i + 1);
            if step.text().trim().is_empty() {
                out.push(format!("{at}: thiếu text"));
            }
            long(out, &at, "text", step.text(), TEXT_MAX);
            if let Some(say) = step.say() {
                long(out, &at, "say", say, TEXT_MAX);
            }
            match step {
                Step::Level { level, .. } => {
                    if *level == 0 || *level > max_level {
                        out.push(format!("{at}: cấp {level} ngoài 1..={max_level}"));
                    }
                }
                Step::Talk { npc, .. } => {
                    if !npcs.contains(npc) {
                        out.push(format!("{at}: NPC {npc} không có"));
                    }
                }
                Step::Give {
                    npc, item, count, ..
                } => {
                    if !npcs.contains(npc) {
                        out.push(format!("{at}: NPC {npc} không có"));
                    }
                    if cat.item(*item).is_none() {
                        out.push(format!("{at}: vật phẩm {item} không có"));
                    }
                    if *count == 0 {
                        out.push(format!("{at}: count phải lớn hơn 0"));
                    }
                }
                Step::Kill { mob, count, .. } => {
                    if !mobs.contains(mob) {
                        out.push(format!("{at}: quái {mob} không có"));
                    }
                    if *count == 0 {
                        out.push(format!("{at}: count phải lớn hơn 0"));
                    }
                }
                Step::Reach { map, .. } => {
                    if cat.map(*map).is_none() {
                        out.push(format!("{at}: bản đồ {map} không có"));
                    }
                }
                Step::Stat { .. } | Step::Skill { .. } | Step::Open { .. } => {}
                Step::Damage { mob, amount, .. } => {
                    if !mobs.contains(mob) {
                        out.push(format!("{at}: quái {mob} không có"));
                    }
                    if *amount == 0 {
                        out.push(format!("{at}: amount phải lớn hơn 0"));
                    }
                }
                Step::Duel {
                    npc, mob, count, ..
                } => {
                    if *count == 0 {
                        out.push(format!("{at}: count phải lớn hơn 0"));
                    }
                    if !npcs.contains(npc) {
                        out.push(format!("{at}: NPC {npc} không có"));
                    }
                    if !mobs.contains(mob) {
                        out.push(format!("{at}: quái {mob} không có"));
                    }
                    // Thắng quái này ở đâu cũng tính là thắng tỷ thí, nên quái tỷ thí không được đứng trên bản đồ.
                    if let Some(sp) = cat.spawns.iter().find(|sp| sp.mob == *mob) {
                        out.push(format!(
                            "{at}: quái tỷ thí {mob} không được có trên bản đồ (spawn {})",
                            sp.id
                        ));
                    }
                }
            }
        }
        for &(item, qty) in q.reward.all_items() {
            if cat.item(item).is_none() {
                out.push(format!("{at}: phần thưởng vật phẩm {item} không có"));
            }
            if qty == 0 {
                out.push(format!("{at}: phần thưởng vật phẩm {item} số lượng 0"));
            }
        }
    }
    // Yêu cầu nối thành vòng (1 cần 2, 2 cần 1) thì không ai nhận được nhiệm vụ nào trong vòng.
    let needs: HashMap<u32, u32> = cat
        .quests
        .iter()
        .filter_map(|q| Some((q.id, q.requires.quest?)))
        .collect();
    let mut reported = HashSet::new();
    for q in &cat.quests {
        let mut seen = vec![q.id];
        let mut at = q.id;
        while let Some(&next) = needs.get(&at) {
            if let Some(i) = seen.iter().position(|&s| s == next) {
                let cycle = &seen[i..];
                if cycle.iter().all(|c| reported.insert(*c)) {
                    let names: Vec<String> = cycle.iter().map(|c| c.to_string()).collect();
                    out.push(format!(
                        "nhiệm vụ {} yêu cầu nhau thành vòng",
                        names.join(" → ")
                    ));
                }
                break;
            }
            seen.push(next);
            at = next;
        }
    }
}

fn one() -> u32 {
    1
}

fn is_one(v: &u32) -> bool {
    *v == 1
}
