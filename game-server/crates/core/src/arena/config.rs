//! `[arena]` của `data/world.toml`: Đấu Trường (M29) và Khiêu chiến tự do. Luật: docs/rules/arena.md#cấu-hình

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, NAME_MAX};

/// Lời Luật, Thưởng dài nhất (lời đo ở DT1 khoảng 1.100 và 1.400 ký tự).
pub const LONG_TEXT_MAX: usize = 4000;
const SECS_MAX: u32 = 3600;
/// Tỉ lệ đi trước cao nhất (%) theo Thân Pháp: 50 là luôn 50/50, 100 là không chặn.
pub const FIRST_CAP_MIN: u8 = 50;
pub const FIRST_CAP_MAX: u8 = 100;

/// Cách chọn bên đi trước trong trận hai người chơi (`[arena.first]`, `arena::first`).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(rename_all = "snake_case")]
pub enum FirstBy {
    /// Bốc theo tỉ lệ Thân Pháp hai bên: A đi trước với tỉ lệ A / (A + B), chặn trong `100 − cap`..`cap` %.
    #[default]
    Agility,
    /// Bên cấp cao hơn luôn đi trước, bằng cấp thì bốc 50/50 (như game gốc ở khiêu chiến tự do, DT2).
    Level,
    /// Bốc 50/50.
    Coin,
    /// Người mời / người bấm khiêu chiến (bên `Player`) luôn đi trước. Tranh Bá dùng (docs/rules/clan.md#tranh-bá-sứ-quân);
    /// Đấu Trường xếp hạng không dùng được (hai bên do server ghép).
    Challenger,
}

/// Ai đi trước (`[arena.first]`, chủ game chọn 12/12, khác game gốc): mặc định theo Thân Pháp cả hai loại trận.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct FirstRules {
    /// Khiêu chiến tự do.
    pub duel: FirstBy,
    /// Đấu Trường xếp hạng.
    pub ranked: FirstBy,
    /// Theo Thân Pháp: một bên đi trước tối đa bấy nhiêu % (bên kia ít nhất 100 − `cap`), `FIRST_CAP_MIN..=FIRST_CAP_MAX`.
    pub cap: u8,
}

impl Default for FirstRules {
    fn default() -> Self {
        FirstRules {
            duel: FirstBy::Agility,
            ranked: FirstBy::Agility,
            cap: 80,
        }
    }
}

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
    /// Thẻ danh hiệu (`[[arena.titles]]`, docs/rules/arena.md#danh-hiệu): món nào đeo danh hiệu nào, bao nhiêu ngày. Rỗng: không
    /// thẻ nào dùng được.
    pub titles: Vec<crate::titles::TitleCard>,
    /// Ai đi trước trong trận hai người chơi (`[arena.first]`).
    pub first: FirstRules,
    /// Phần thưởng của Khiêu chiến tự do (`[arena.prize]`).
    pub prize: super::prize::PrizeRules,
    /// Khoá mà bản sửa `arena` đã lưu không có (bản lưu trước 08/12): không đọc, không ghi, chỉ đặt ở `ArenaRules::from_patch_json`;
    /// `tuning::pinned::arena` lấy các ô đó theo world.toml (docs/rules/admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân).
    #[serde(skip)]
    pub missing: ArenaMissing,
}

/// Khoá mới (08/12) không có trong JSON của một bản sửa `arena`. Có khoá mà rỗng / 0 (`titles: []`, `fame: 0`) là admin chọn
/// như vậy, không tính là thiếu.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct ArenaMissing {
    /// Không có `titles`.
    pub titles: bool,
    /// Vị trí các mốc `ranked.weekly_rewards` không có `fame`.
    pub tier_fame: Vec<usize>,
    /// Không có `first` (bản lưu trước 12/12).
    pub first: bool,
    /// Không có `prize` (bản lưu trước 19/12).
    pub prize: bool,
}

impl ArenaMissing {
    pub fn any(&self) -> bool {
        self.titles || !self.tier_fame.is_empty() || self.first || self.prize
    }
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
            titles: Vec::new(),
            first: FirstRules::default(),
            prize: Default::default(),
            missing: ArenaMissing::default(),
        }
    }
}

impl ArenaRules {
    /// Đọc JSON của bản sửa `arena`, ghi lại khoá mới nào không có (`missing`).
    pub fn from_patch_json(v: &serde_json::Value) -> Result<Self, serde_json::Error> {
        let mut r: ArenaRules = serde_json::from_value(v.clone())?;
        r.missing.titles = v.get("titles").is_none();
        r.missing.first = v.get("first").is_none();
        r.missing.prize = v.get("prize").is_none();
        if let Some(tiers) = v
            .get("ranked")
            .and_then(|k| k.get("weekly_rewards"))
            .and_then(|w| w.as_array())
        {
            r.missing.tier_fame = tiers
                .iter()
                .enumerate()
                .filter(|(_, t)| t.get("fame").is_none())
                .map(|(i, _)| i)
                .collect();
        }
        Ok(r)
    }

    /// JSON của bản sửa, không có lại các khoá bản lưu không có (`missing`), để lưu lại hay so vẫn như bản gốc.
    pub fn to_patch_json(&self) -> serde_json::Result<serde_json::Value> {
        let mut v = serde_json::to_value(self)?;
        if let Some(o) = v.as_object_mut() {
            if self.missing.titles {
                o.remove("titles");
            }
            if self.missing.first {
                o.remove("first");
            }
            if self.missing.prize {
                o.remove("prize");
            }
        }
        if let Some(tiers) = v
            .get_mut("ranked")
            .and_then(|k| k.get_mut("weekly_rewards"))
            .and_then(|w| w.as_array_mut())
        {
            for &i in &self.missing.tier_fame {
                if let Some(o) = tiers.get_mut(i).and_then(|t| t.as_object_mut()) {
                    o.remove("fame");
                }
            }
        }
        Ok(v)
    }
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
    if !(FIRST_CAP_MIN..=FIRST_CAP_MAX).contains(&r.first.cap) {
        out.push(format!(
            "arena: first.cap cần {FIRST_CAP_MIN}–{FIRST_CAP_MAX} (%)"
        ));
    }
    if r.first.ranked == FirstBy::Challenger {
        out.push("arena: first.ranked không dùng được challenger (trận do server ghép)".into());
    }
    super::prize::problems(&r.prize, out);
    super::ranked::problems(cat, out);
}
