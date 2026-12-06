//! `[arena]` của `data/world.toml`: Đấu Trường (M29) và Khiêu chiến tự do. Luật: docs/rules/arena.md#cấu-hình

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, NAME_MAX};

/// Lời Luật, Thưởng dài nhất (lời đo ở DT1 khoảng 1.100 và 1.400 ký tự).
pub const LONG_TEXT_MAX: usize = 4000;
const SECS_MAX: u32 = 3600;

/// `map` 0 là tắt: không vào được, không khiêu chiến được, các dòng menu báo "chưa mở" như mọi việc chưa có.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct ArenaRules {
    /// Bản đồ Đấu Trường (game gốc: M29) và chỗ tới khi vào (chân nhân vật).
    pub map: u16,
    pub enter_x: u16,
    pub enter_y: u16,
    /// NPC có dòng vào (game gốc: 111 Vệ Binh Lê Dũng, M1) và chữ của dòng đó.
    pub enter_npc: u32,
    pub enter_label: String,
    /// NPC có dòng ra (game gốc: 170 Người Dẫn Đường) và chỗ về.
    pub leave_npc: u32,
    pub leave_label: String,
    pub leave_map: u16,
    pub leave_x: u16,
    pub leave_y: u16,
    /// NPC có dòng Luật, Thưởng (game gốc: 168 Lôi Đài Quan).
    pub judge_npc: u32,
    pub rules_label: String,
    pub rules_text: String,
    pub reward_label: String,
    pub reward_text: String,
    /// Dòng của `judge_npc` mở cửa sổ "Trận đang diễn ra" (game gốc: dòng 4 "Danh sách trận đấu", DT1).
    pub matches_label: String,
    /// Cấp tối thiểu để khiêu chiến và được mời (client gốc: "Cần đạt cấp 10 để khiêu chiến").
    pub duel_level: u16,
    /// Lời mời còn hạn bấy nhiêu giây (client gốc tự từ chối sau 20 giây, DT3).
    pub invite_secs: u32,
    /// Mời lại cùng một người phải cách lời mời trước bấy nhiêu giây (DT3: 30).
    pub cooldown_secs: u32,
    /// Đấu Trường xếp hạng (`[arena.ranked]`): lịch phiên, điểm, ghép, thưởng ngày.
    pub ranked: super::ranked::RankedRules,
}

impl Default for ArenaRules {
    fn default() -> Self {
        ArenaRules {
            map: 0,
            enter_x: 0,
            enter_y: 0,
            enter_npc: 0,
            enter_label: "Vào Đấu Trường".into(),
            leave_npc: 0,
            leave_label: "Rời Đấu Trường".into(),
            leave_map: 1,
            leave_x: 0,
            leave_y: 0,
            judge_npc: 0,
            rules_label: "Luật".into(),
            rules_text: String::new(),
            reward_label: "Thưởng".into(),
            reward_text: String::new(),
            matches_label: "Danh sách trận đấu".into(),
            duel_level: 10,
            invite_secs: 20,
            cooldown_secs: 30,
            ranked: Default::default(),
        }
    }
}

impl ArenaRules {
    pub fn enabled(&self) -> bool {
        self.map != 0
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.arena;
    if !r.enabled() {
        return;
    }
    let inside =
        |map: u16, x: u16, y: u16| cat.map(map).is_some_and(|m| x < m.width && y < m.height);
    if !inside(r.map, r.enter_x, r.enter_y) {
        out.push(format!(
            "arena: bản đồ {} không có hay chỗ vào ({}, {}) ngoài bản đồ",
            r.map, r.enter_x, r.enter_y
        ));
    }
    if r.leave_map == r.map || !inside(r.leave_map, r.leave_x, r.leave_y) {
        out.push(format!(
            "arena: leave_map {} phải là bản đồ khác có chỗ ({}, {})",
            r.leave_map, r.leave_x, r.leave_y
        ));
    }
    for (what, npc, map) in [
        ("enter_npc", r.enter_npc, None),
        ("leave_npc", r.leave_npc, Some(r.map)),
        ("judge_npc", r.judge_npc, Some(r.map)),
    ] {
        if npc == 0 {
            continue;
        }
        match cat.npc(npc) {
            None => out.push(format!("arena: {what} {npc} không có")),
            Some(n) if map.is_some_and(|m| m != n.map) => {
                out.push(format!("arena: {what} {npc} phải đứng ở bản đồ {}", r.map))
            }
            Some(_) => {}
        }
    }
    for (what, label) in [
        ("enter_label", &r.enter_label),
        ("leave_label", &r.leave_label),
        ("rules_label", &r.rules_label),
        ("reward_label", &r.reward_label),
        ("matches_label", &r.matches_label),
    ] {
        if label.trim().is_empty() || label.chars().count() > NAME_MAX {
            out.push(format!("arena: {what} phải có, tối đa {NAME_MAX} ký tự"));
        }
    }
    if [&r.rules_text, &r.reward_text]
        .iter()
        .any(|t| t.chars().count() > LONG_TEXT_MAX)
    {
        out.push(format!(
            "arena: lời Luật, Thưởng tối đa {LONG_TEXT_MAX} ký tự"
        ));
    }
    if r.invite_secs == 0 || r.invite_secs > SECS_MAX || r.cooldown_secs > SECS_MAX {
        out.push(format!(
            "arena: invite_secs cần 1–{SECS_MAX}, cooldown_secs tối đa {SECS_MAX}"
        ));
    }
    super::ranked::problems(cat, out);
}
