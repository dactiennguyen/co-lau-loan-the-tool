//! Dữ liệu thế giới (`data/world.toml`): bản đồ, NPC, cổng, quái, nhiệm vụ, điểm xuất hiện của nhân vật mới.
//! Server đọc lúc khởi động và kiểm tra hết; sai thì liệt kê mọi chỗ sai và không chạy.
//!
//! Toạ độ tính bằng đơn vị server; 32 đơn vị là một ô của lưới bản đồ (như game).

use std::collections::{HashMap, HashSet};

use serde::Deserialize;

use crate::characters;
use crate::items;

/// Đơn vị server của một ô lưới.
pub const TILE: u16 = 32;
/// Khoảng cách xa nhất để nói chuyện với NPC: 3 ô.
pub const TALK_RANGE: u32 = 3 * TILE as u32;
/// Khoảng cách xa nhất để đi qua cổng: 2 ô.
pub const PORTAL_RANGE: u32 = 2 * TILE as u32;

/// Giới hạn độ dài (ký tự) và số lượng, để mỗi gói gửi xuống (Map, Quests, QuestDone) nằm gọn trong một khung.
pub const NAME_MAX: usize = 100;
pub const TEXT_MAX: usize = 500;
pub const DESCRIPTION_MAX: usize = 2000;
pub const STEPS_MAX: usize = 50;
pub const REWARD_ITEMS_MAX: usize = 20;

/// Hai điểm cách nhau không quá `range`.
pub fn near(ax: u16, ay: u16, bx: u16, by: u16, range: u32) -> bool {
    let dx = ax as i64 - bx as i64;
    let dy = ay as i64 - by as i64;
    dx * dx + dy * dy <= (range as i64) * (range as i64)
}

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct MapDef {
    pub id: u16,
    pub name: String,
    /// Kích thước bản đồ; toạ độ hợp lệ là `0..width`, `0..height`.
    pub width: u16,
    pub height: u16,
}

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct NpcDef {
    pub id: u32,
    pub name: String,
    pub map: u16,
    pub x: u16,
    pub y: u16,
}

/// Cổng: đứng gần (`PORTAL_RANGE`) thì đi được sang `to_map` ở `(to_x, to_y)`.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct PortalDef {
    pub id: u32,
    pub name: String,
    pub map: u16,
    pub x: u16,
    pub y: u16,
    pub to_map: u16,
    pub to_x: u16,
    pub to_y: u16,
    /// Cấp tối thiểu để qua cổng (0 là không cần).
    #[serde(default)]
    pub min_level: u16,
}

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct MobDef {
    pub id: u32,
    pub name: String,
}

/// Chỗ nhân vật mới xuất hiện.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Start {
    pub map: u16,
    pub x: u16,
    pub y: u16,
}

/// Một bước của nhiệm vụ.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(tag = "kind", rename_all = "snake_case", deny_unknown_fields)]
pub enum Step {
    Level {
        level: u16,
        text: String,
    },
    Talk {
        npc: u32,
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
    Give {
        npc: u32,
        item: u32,
        count: u32,
        text: String,
        #[serde(default)]
        say: Option<String>,
    },
    Kill {
        mob: u32,
        count: u32,
        text: String,
    },
    Reach {
        map: u16,
        text: String,
    },
}

impl Step {
    pub fn text(&self) -> &str {
        match self {
            Step::Level { text, .. }
            | Step::Talk { text, .. }
            | Step::Give { text, .. }
            | Step::Kill { text, .. }
            | Step::Reach { text, .. } => text,
        }
    }

    /// Tiến độ cần để xong bước.
    pub fn need(&self) -> u32 {
        match self {
            Step::Give { count, .. } | Step::Kill { count, .. } => *count,
            _ => 1,
        }
    }
}

#[derive(Debug, Clone, Default, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Requires {
    #[serde(default)]
    pub level: u16,
    #[serde(default)]
    pub quest: Option<u32>,
}

#[derive(Debug, Clone, Default, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Reward {
    #[serde(default)]
    pub exp: u64,
    #[serde(default)]
    pub xu: u64,
    /// `[mã vật phẩm, số lượng]`.
    #[serde(default)]
    pub items: Vec<(u32, u16)>,
}

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct QuestDef {
    pub id: u32,
    pub name: String,
    #[serde(default)]
    pub description: String,
    /// NPC giao nhiệm vụ; nói chuyện với NPC này để nhận thưởng khi lần trước túi đầy.
    pub giver: u32,
    #[serde(default)]
    pub requires: Requires,
    pub steps: Vec<Step>,
    #[serde(default)]
    pub reward: Reward,
}

/// Toàn bộ dữ liệu của `data/world.toml`, đã kiểm tra.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Catalog {
    pub start: Start,
    #[serde(default, rename = "map")]
    pub maps: Vec<MapDef>,
    #[serde(default, rename = "npc")]
    pub npcs: Vec<NpcDef>,
    #[serde(default, rename = "portal")]
    pub portals: Vec<PortalDef>,
    #[serde(default, rename = "mob")]
    pub mobs: Vec<MobDef>,
    #[serde(default, rename = "quest")]
    pub quests: Vec<QuestDef>,
}

/// File dữ liệu đi kèm mã nguồn; test và server không chỉ định file khác thì dùng file này.
pub const BUILTIN: &str = include_str!("../data/world.toml");

impl Catalog {
    /// Đọc và kiểm tra. Lỗi trả về liệt kê hết chỗ sai, mỗi chỗ một dòng.
    pub fn parse(text: &str) -> Result<Self, String> {
        let cat: Catalog = toml::from_str(text).map_err(|e| format!("Sai cú pháp: {e}"))?;
        let problems = cat.problems();
        if problems.is_empty() {
            Ok(cat)
        } else {
            Err(problems.join("\n"))
        }
    }

    pub fn load(path: &str) -> Result<Self, String> {
        let text =
            std::fs::read_to_string(path).map_err(|e| format!("Không đọc được {path}: {e}"))?;
        Self::parse(&text).map_err(|e| format!("{path}:\n{e}"))
    }

    pub fn builtin() -> Self {
        Self::parse(BUILTIN).expect("data/world.toml đi kèm phải hợp lệ (có test kiểm tra)")
    }

    pub fn quest(&self, id: u32) -> Option<&QuestDef> {
        self.quests.iter().find(|q| q.id == id)
    }

    pub fn npc(&self, id: u32) -> Option<&NpcDef> {
        self.npcs.iter().find(|n| n.id == id)
    }

    pub fn map(&self, id: u16) -> Option<&MapDef> {
        self.maps.iter().find(|m| m.id == id)
    }

    pub fn portal(&self, id: u32) -> Option<&PortalDef> {
        self.portals.iter().find(|p| p.id == id)
    }

    pub fn map_name(&self, id: u16) -> String {
        self.map(id)
            .map_or_else(|| format!("bản đồ {id}"), |m| m.name.clone())
    }

    /// Điểm `(x, y)` có nằm trong bản đồ `map` không.
    pub fn inside(&self, map: u16, x: u16, y: u16) -> bool {
        self.map(map).is_some_and(|m| x < m.width && y < m.height)
    }

    /// Mọi chỗ sai của dữ liệu.
    fn problems(&self) -> Vec<String> {
        let mut out = Vec::new();
        duplicates(&mut out, "bản đồ", self.maps.iter().map(|m| m.id as u32));
        duplicates(&mut out, "NPC", self.npcs.iter().map(|n| n.id));
        duplicates(&mut out, "cổng", self.portals.iter().map(|p| p.id));
        duplicates(&mut out, "quái", self.mobs.iter().map(|m| m.id));
        duplicates(&mut out, "nhiệm vụ", self.quests.iter().map(|q| q.id));
        let npcs: HashSet<u32> = self.npcs.iter().map(|n| n.id).collect();
        let mobs: HashSet<u32> = self.mobs.iter().map(|m| m.id).collect();
        let quests: HashSet<u32> = self.quests.iter().map(|q| q.id).collect();
        let item_ok = |id: u32| items::find(id).is_some();
        // Bản đồ có không, điểm có nằm trong không.
        let place = |out: &mut Vec<String>, at: &str, map: u16, x: u16, y: u16| match self.map(map)
        {
            None => out.push(format!("{at}: bản đồ {map} không có")),
            Some(m) if x >= m.width || y >= m.height => out.push(format!(
                "{at}: ({x}, {y}) nằm ngoài bản đồ {map} ({} × {})",
                m.width, m.height
            )),
            Some(_) => {}
        };

        let long = |out: &mut Vec<String>, at: &str, what: &str, text: &str, max: usize| {
            let n = text.chars().count();
            if n > max {
                out.push(format!("{at}: {what} dài {n} ký tự, tối đa {max}"));
            }
        };
        for m in &self.maps {
            if m.width < TILE || m.height < TILE {
                out.push(format!("bản đồ {}: nhỏ hơn một ô ({TILE} × {TILE})", m.id));
            }
            long(
                &mut out,
                &format!("bản đồ {}", m.id),
                "tên",
                &m.name,
                NAME_MAX,
            );
        }
        for n in &self.npcs {
            long(&mut out, &format!("NPC {}", n.id), "tên", &n.name, NAME_MAX);
        }
        for p in &self.portals {
            long(
                &mut out,
                &format!("cổng {}", p.id),
                "tên",
                &p.name,
                NAME_MAX,
            );
        }
        let s = self.start;
        place(&mut out, "start", s.map, s.x, s.y);
        for n in &self.npcs {
            place(&mut out, &format!("NPC {}", n.id), n.map, n.x, n.y);
        }
        for p in &self.portals {
            let at = format!("cổng {}", p.id);
            place(&mut out, &at, p.map, p.x, p.y);
            place(
                &mut out,
                &format!("{at}, chỗ đến"),
                p.to_map,
                p.to_x,
                p.to_y,
            );
            if p.min_level > characters::MAX_LEVEL {
                out.push(format!("{at}: min_level {} quá cấp tối đa", p.min_level));
            }
        }
        for q in &self.quests {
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
            if q.reward.items.len() > REWARD_ITEMS_MAX {
                out.push(format!("{at}: quá {REWARD_ITEMS_MAX} vật phẩm thưởng"));
            }
            long(&mut out, &at, "tên", &q.name, NAME_MAX);
            long(&mut out, &at, "mô tả", &q.description, DESCRIPTION_MAX);
            for (i, step) in q.steps.iter().enumerate() {
                let at = format!("{at}, bước {}", i + 1);
                if step.text().trim().is_empty() {
                    out.push(format!("{at}: thiếu text"));
                }
                long(&mut out, &at, "text", step.text(), TEXT_MAX);
                if let Step::Talk { say: Some(say), .. } | Step::Give { say: Some(say), .. } = step
                {
                    long(&mut out, &at, "say", say, TEXT_MAX);
                }
                match step {
                    Step::Level { level, .. } => {
                        if *level == 0 || *level > characters::MAX_LEVEL {
                            out.push(format!(
                                "{at}: cấp {level} ngoài 1..={}",
                                characters::MAX_LEVEL
                            ));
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
                        if !item_ok(*item) {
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
                        if self.map(*map).is_none() {
                            out.push(format!("{at}: bản đồ {map} không có"));
                        }
                    }
                }
            }
            for &(item, qty) in &q.reward.items {
                if !item_ok(item) {
                    out.push(format!("{at}: phần thưởng vật phẩm {item} không có"));
                }
                if qty == 0 {
                    out.push(format!("{at}: phần thưởng vật phẩm {item} số lượng 0"));
                }
            }
        }
        // Yêu cầu nối thành vòng (1 cần 2, 2 cần 1) thì không ai nhận được nhiệm vụ nào trong vòng.
        let needs: HashMap<u32, u32> = self
            .quests
            .iter()
            .filter_map(|q| Some((q.id, q.requires.quest?)))
            .collect();
        let mut reported = HashSet::new();
        for q in &self.quests {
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
        out
    }
}

fn duplicates(out: &mut Vec<String>, what: &str, ids: impl Iterator<Item = u32>) {
    let mut seen = HashSet::new();
    for id in ids {
        if !seen.insert(id) {
            out.push(format!("{what} {id}: mã bị trùng"));
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_bundled_data_is_valid() {
        let cat = Catalog::parse(BUILTIN).unwrap();
        assert_eq!(cat.quests.len(), 3);
        assert!(cat.inside(cat.start.map, cat.start.x, cat.start.y));
    }

    #[test]
    fn near_uses_straight_line_distance() {
        assert!(near(0, 0, 96, 0, TALK_RANGE));
        assert!(!near(0, 0, 97, 0, TALK_RANGE));
        assert!(near(100, 100, 160, 180, 100)); // 60, 80 → 100
        assert!(!near(100, 100, 161, 180, 100));
    }

    #[test]
    fn bad_data_lists_every_problem() {
        let text = r#"
            start = { map = 1, x = 900, y = 10 }
            [[map]]
            id = 1
            name = "A"
            width = 800
            height = 600
            [[npc]]
            id = 1
            name = "N"
            map = 9
            x = 0
            y = 0
            [[npc]]
            id = 2
            name = "M"
            map = 1
            x = 10
            y = 600
            [[portal]]
            id = 1
            name = "Cổng"
            map = 1
            x = 10
            y = 10
            to_map = 5
            to_x = 0
            to_y = 0
            [[quest]]
            id = 1
            name = "Một"
            giver = 7
            requires = { quest = 2 }
            steps = [ { kind = "talk", npc = 5, text = "x" }, { kind = "give", npc = 1, item = 99, count = 0, text = "y" } ]
            reward = { items = [[42, 1]] }
            [[quest]]
            id = 2
            name = "Hai"
            giver = 1
            requires = { quest = 1 }
            steps = [ { kind = "kill", mob = 3, count = 1, text = "z" } ]
        "#;
        let err = Catalog::parse(text).unwrap_err();
        for want in [
            "start: (900, 10) nằm ngoài bản đồ 1 (800 × 600)",
            "NPC 1: bản đồ 9 không có",
            "NPC 2: (10, 600) nằm ngoài bản đồ 1 (800 × 600)",
            "cổng 1, chỗ đến: bản đồ 5 không có",
            "nhiệm vụ 1: NPC giao nhiệm vụ 7 không có",
            "nhiệm vụ 1, bước 1: NPC 5 không có",
            "nhiệm vụ 1, bước 2: vật phẩm 99 không có",
            "nhiệm vụ 1, bước 2: count phải lớn hơn 0",
            "nhiệm vụ 1: phần thưởng vật phẩm 42 không có",
            "nhiệm vụ 2, bước 1: quái 3 không có",
            "nhiệm vụ 1 → 2 yêu cầu nhau thành vòng",
        ] {
            assert!(err.contains(want), "thiếu \"{want}\" trong:\n{err}");
        }
        let long_name = format!(
            "start = {{ map = 1, x = 0, y = 0 }}\n[[map]]\nid = 1\nname = \"{}\"\nwidth = 64\nheight = 64",
            "a".repeat(NAME_MAX + 1)
        );
        assert_eq!(
            Catalog::parse(&long_name).unwrap_err(),
            "bản đồ 1: tên dài 101 ký tự, tối đa 100"
        );
        assert!(Catalog::parse("[[quest]]\nid = 1\nkhongco = 2")
            .unwrap_err()
            .starts_with("Sai cú pháp"));
    }
}
