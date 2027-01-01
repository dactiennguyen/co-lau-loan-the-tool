//! Kỹ năng. Luật: docs/rules/battle.md#kỹ-năng, docs/rules/characters.md#kỹ-năng-học

use serde::Deserialize;

use super::*;

/// Một số cho mọi cấp, hoặc mảng đúng `max_level` số (cấp 1 trước).
#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(untagged)]
pub enum PerLevel<T> {
    One(T),
    Each(Vec<T>),
}

impl<T: Copy + Default> PerLevel<T> {
    /// `k` từ 1; 0 coi như 1, quá mảng thì lấy phần tử cuối.
    pub fn at(&self, k: u8) -> T {
        match self {
            PerLevel::One(v) => *v,
            PerLevel::Each(v) => v
                .get(k.max(1) as usize - 1)
                .or(v.last())
                .copied()
                .unwrap_or_default(),
        }
    }

    pub(crate) fn values(&self) -> Vec<T> {
        match self {
            PerLevel::One(v) => vec![*v],
            PerLevel::Each(v) => v.clone(),
        }
    }

    pub(crate) fn len_ok(&self, n: u8) -> bool {
        match self {
            PerLevel::One(_) => true,
            PerLevel::Each(v) => v.len() == n as usize,
        }
    }
}

impl<T: Default> Default for PerLevel<T> {
    fn default() -> Self {
        PerLevel::One(T::default())
    }
}

fn per_one_u32() -> PerLevel<u32> {
    PerLevel::One(1)
}

fn per_one_u16() -> PerLevel<u16> {
    PerLevel::One(1)
}

/// `width × height` là cột × hàng; `count` vùng, hoặc từ `min` tới `max` vùng.
#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Areas {
    pub width: u8,
    pub height: u8,
    #[serde(default)]
    pub count: Option<PerLevel<u8>>,
    #[serde(default)]
    pub min: Option<PerLevel<u8>>,
    #[serde(default)]
    pub max: Option<PerLevel<u8>>,
}

impl Areas {
    pub fn range(&self, k: u8) -> (u8, u8) {
        match (&self.count, &self.min, &self.max) {
            (Some(n), _, _) => (n.at(k), n.at(k)),
            (None, Some(a), Some(b)) => (a.at(k), b.at(k)),
            _ => (0, 0),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Range {
    pub min: PerLevel<u8>,
    pub max: PerLevel<u8>,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize)]
#[serde(rename_all = "snake_case")]
pub enum BuffStat {
    Attack,
    Defense,
    Evasion,
}

#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Buff {
    pub stat: BuffStat,
    pub amount: PerLevel<u32>,
    pub turns: PerLevel<u8>,
    /// `amount` là % chỉ số gốc của người dùng (lúc dùng kỹ năng, chưa tính hiệu ứng khác) thay vì số cộng thẳng. Chỉ cho
    /// Tấn công, P.Thủ (chủ game 30/12: Kim Cang Hộ Thể tăng % P.Thủ để không yếu dần về cuối game).
    #[serde(default)]
    pub percent: bool,
    /// Quái dùng kỹ năng này thì cộng thẳng số này (theo `[battle] mob_skill_level`) thay cho `amount`. Kim Cang Hộ Thể tính
    /// % P.Thủ chỉ cho người chơi; quái giữ số cộng của game gốc (10 ở cấp 1) để độ trâu quái không đổi theo.
    #[serde(default)]
    pub mob_amount: Option<PerLevel<u32>>,
}

#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Weaken {
    pub chance: PerLevel<u8>,
    pub amount: PerLevel<u32>,
    pub turns: PerLevel<u8>,
}

#[derive(Debug, Clone, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Drain {
    pub chance: PerLevel<u8>,
    pub hp: PerLevel<u32>,
}

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct SkillDef {
    pub id: u32,
    pub name: String,
    /// 1 Hỏa, 2 Lôi, 4 Thủy; 0 là hệ nào cũng học được.
    #[serde(default)]
    pub element: u8,
    #[serde(default)]
    pub requires: Option<u32>,
    #[serde(default = "one_u8")]
    pub max_level: u8,
    #[serde(default = "per_one_u32")]
    pub points: PerLevel<u32>,
    #[serde(default = "per_one_u16")]
    pub level: PerLevel<u16>,
    pub mp: PerLevel<u32>,
    #[serde(default)]
    pub damage: PerLevel<u32>,
    #[serde(default)]
    pub heal: PerLevel<u32>,
    #[serde(default)]
    pub heal_percent: PerLevel<u32>,
    #[serde(default)]
    pub areas: Option<Areas>,
    #[serde(default)]
    pub random: Option<Range>,
    #[serde(default)]
    pub rows: Option<PerLevel<u8>>,
    #[serde(default)]
    pub cols: Option<PerLevel<u8>>,
    #[serde(default)]
    pub fire: Option<Range>,
    /// % (100: luôn).
    #[serde(default)]
    pub keep_turn: PerLevel<u8>,
    #[serde(default)]
    pub buff: Option<Buff>,
    #[serde(default)]
    pub weaken: Option<Weaken>,
    #[serde(default)]
    pub drain: Option<Drain>,
    /// % năng lượng của đối phương.
    #[serde(default)]
    pub sap: Option<PerLevel<u8>>,
}

fn one_u8() -> u8 {
    1
}

impl SkillDef {
    pub fn fits(&self, element: u8) -> bool {
        self.element == 0 || self.element == element
    }

    pub fn usable(&self) -> bool {
        self.damage.values().iter().any(|&v| v > 0)
            || self.heal.values().iter().any(|&v| v > 0)
            || self.heal_percent.values().iter().any(|&v| v > 0)
            || self.breaks()
            || self.fire.is_some()
            || self.buff.is_some()
            || self.weaken.is_some()
            || self.drain.is_some()
            || self.sap.is_some()
    }

    pub fn breaks(&self) -> bool {
        self.areas.is_some() || self.random.is_some() || self.rows.is_some() || self.cols.is_some()
    }

    pub fn describe(&self, k: u8) -> String {
        let mut s = String::new();
        let d = self.damage.at(k);
        if d > 0 {
            s += &format!("Tấn công và gây {d} sát thương cho đối phương");
            let then = if let Some(a) = &self.areas {
                let (lo, hi) = a.range(k);
                let (w, h) = (a.width, a.height);
                Some(if a.count.is_some() {
                    format!("phá hủy {lo} vùng {w}x{h} các quân cờ")
                } else {
                    format!("phá hủy từ {lo} đến {hi} vùng {w}x{h} các quân cờ")
                })
            } else if let Some(r) = &self.random {
                Some(format!(
                    "phá hủy ngẫu nhiên từ {} đến {} quân cờ",
                    r.min.at(k),
                    r.max.at(k)
                ))
            } else if let Some(n) = &self.rows {
                Some(format!("phá hủy {} hàng ngang các quân cờ", n.at(k)))
            } else if let Some(n) = &self.cols {
                Some(format!("phá hủy {} hàng dọc các quân cờ", n.at(k)))
            } else if let Some(x) = &self.drain {
                Some(format!(
                    "có {}% cơ hội hấp thu {} sinh lực bị mất của đối phương để phục hồi sinh lực cho bản thân",
                    x.chance.at(k),
                    x.hp.at(k)
                ))
            } else {
                self.weaken.as_ref().map(|x| {
                    format!(
                        "có {}% cơ hội làm đối phương bị giảm {} lực phòng thủ trong {} lượt",
                        x.chance.at(k),
                        x.amount.at(k),
                        x.turns.at(k)
                    )
                })
            };
            if let Some(t) = then {
                s += ", đồng thời ";
                s += &t;
            }
            s += ".";
        }
        let mut add = |t: String| {
            if !s.is_empty() {
                s.push(' ');
            }
            s += &t;
        };
        let p = self.heal_percent.at(k);
        if p > 0 {
            add(format!("Phục hồi {p}% sinh lực cho bản thân."));
        }
        let h = self.heal.at(k);
        if h > 0 {
            add(format!("Phục hồi {h} sinh lực cho bản thân."));
        }
        if let Some(b) = &self.buff {
            let (a, t) = (b.amount.at(k), b.turns.at(k));
            let a = if b.percent {
                format!("{a}%")
            } else {
                a.to_string()
            };
            add(match b.stat {
                BuffStat::Attack => format!("Tăng {a} lực tấn công trong {t} lượt."),
                BuffStat::Defense => format!("Tăng {a} lực phòng thủ cho nhân vật trong {t} lượt."),
                BuffStat::Evasion => format!("Tăng {a} né tránh cho nhân vật trong {t} lượt."),
            });
        }
        if let Some(x) = &self.sap {
            add(format!("Triệt tiêu {}% năng lượng của kẻ thù.", x.at(k)));
        }
        let keep = self.keep_turn.at(k);
        if let Some(f) = &self.fire {
            add(format!(
                "Biến từ {} đến {} quân cờ thành kiếm lửa, và có {keep}% cơ hội đi tiếp 1 lượt.",
                f.min.at(k),
                f.max.at(k)
            ));
        } else if keep >= 100 {
            add("Được đi tiếp sau khi dùng.".into());
        } else if keep > 0 {
            add(format!("Có {keep}% cơ hội đi tiếp 1 lượt."));
        }
        s
    }
}

fn skill_problems(out: &mut Vec<String>, at: &str, k: &SkillDef, max_level: u16) {
    use crate::match3::SIZE;
    let n = k.max_level;
    if n == 0 {
        out.push(format!("{at}: max_level phải lớn hơn 0"));
        return;
    }
    let mut lens: Vec<(&str, bool)> = vec![
        ("points", k.points.len_ok(n)),
        ("level", k.level.len_ok(n)),
        ("mp", k.mp.len_ok(n)),
        ("damage", k.damage.len_ok(n)),
        ("heal", k.heal.len_ok(n)),
        ("heal_percent", k.heal_percent.len_ok(n)),
        ("keep_turn", k.keep_turn.len_ok(n)),
    ];
    let range = |r: &Range| r.min.len_ok(n) && r.max.len_ok(n);
    if let Some(a) = &k.areas {
        lens.push((
            "areas",
            [&a.count, &a.min, &a.max]
                .iter()
                .all(|x| x.as_ref().is_none_or(|v| v.len_ok(n))),
        ));
    }
    if let Some(r) = &k.random {
        lens.push(("random", range(r)));
    }
    if let Some(r) = &k.fire {
        lens.push(("fire", range(r)));
    }
    for (what, x) in [("rows", &k.rows), ("cols", &k.cols), ("sap", &k.sap)] {
        if let Some(x) = x {
            lens.push((what, x.len_ok(n)));
        }
    }
    if let Some(b) = &k.buff {
        lens.push((
            "buff",
            b.amount.len_ok(n)
                && b.turns.len_ok(n)
                && b.mob_amount.as_ref().is_none_or(|m| m.len_ok(n)),
        ));
        if b.percent && b.stat == BuffStat::Evasion {
            out.push(format!("{at}: buff.percent chỉ dùng cho attack, defense"));
        }
        let top = b.amount.values().into_iter().max().unwrap_or(0);
        if b.percent && top > 1000 {
            out.push(format!("{at}: buff.amount = {top}% quá 1000%"));
        }
    }
    if let Some(w) = &k.weaken {
        lens.push((
            "weaken",
            w.chance.len_ok(n) && w.amount.len_ok(n) && w.turns.len_ok(n),
        ));
    }
    if let Some(d) = &k.drain {
        lens.push(("drain", d.chance.len_ok(n) && d.hp.len_ok(n)));
    }
    for (what, ok) in lens {
        if !ok {
            out.push(format!("{at}: {what} phải là một số hoặc mảng {n} số"));
        }
    }
    if k.level.values().iter().any(|&l| l == 0 || l > max_level) {
        out.push(format!(
            "{at}: level (cấp nhân vật cần) ngoài 1..={max_level}"
        ));
    }
    let percents = [
        (
            "heal_percent",
            k.heal_percent.values().into_iter().max().unwrap_or(0),
        ),
        (
            "keep_turn",
            k.keep_turn.values().into_iter().max().unwrap_or(0) as u32,
        ),
        (
            "sap",
            k.sap
                .as_ref()
                .map_or(0, |x| x.values().into_iter().max().unwrap_or(0) as u32),
        ),
        (
            "weaken.chance",
            k.weaken.as_ref().map_or(0, |x| {
                x.chance.values().into_iter().max().unwrap_or(0) as u32
            }),
        ),
        (
            "drain.chance",
            k.drain.as_ref().map_or(0, |x| {
                x.chance.values().into_iter().max().unwrap_or(0) as u32
            }),
        ),
    ];
    for (what, p) in percents {
        if p > 100 {
            out.push(format!("{at}: {what} = {p} quá 100%"));
        }
    }
    let board = [
        k.areas.is_some(),
        k.random.is_some(),
        k.rows.is_some(),
        k.cols.is_some(),
        k.fire.is_some(),
    ];
    if board.iter().filter(|&&b| b).count() > 1 {
        out.push(format!(
            "{at}: chỉ được một trong areas, random, rows, cols, fire"
        ));
    }
    let cells = (SIZE * SIZE) as u8;
    let bad_range = |lo: &PerLevel<u8>, hi: &PerLevel<u8>, most: u8| {
        (1..=n).any(|l| lo.at(l) > hi.at(l) || hi.at(l) == 0 || hi.at(l) > most)
    };
    if let Some(a) = &k.areas {
        if !(1..=SIZE as u8).contains(&a.width) || !(1..=SIZE as u8).contains(&a.height) {
            out.push(format!("{at}: areas: width, height phải trong 1..={SIZE}"));
        } else {
            let spots = (SIZE as u8 - a.width + 1) * (SIZE as u8 - a.height + 1);
            let ok = match (&a.count, &a.min, &a.max) {
                (Some(c), None, None) => !bad_range(c, c, spots),
                (None, Some(lo), Some(hi)) => !bad_range(lo, hi, spots),
                _ => false,
            };
            if !ok {
                out.push(format!(
                    "{at}: areas cần count, hoặc min ≤ max, từ 1 tới {spots} vùng"
                ));
            }
        }
    }
    for (what, r) in [("random", &k.random), ("fire", &k.fire)] {
        if let Some(r) = r {
            if bad_range(&r.min, &r.max, cells) {
                out.push(format!("{at}: {what} cần min ≤ max, từ 1 tới {cells} quân"));
            }
        }
    }
    for (what, x) in [("rows", &k.rows), ("cols", &k.cols)] {
        if let Some(x) = x {
            if bad_range(x, x, SIZE as u8) {
                out.push(format!("{at}: {what} phải trong 1..={SIZE}"));
            }
        }
    }
    if !k.usable() {
        out.push(format!("{at}: kỹ năng không có hiệu ứng nào"));
    }
}

pub(crate) fn check_skills(cat: &Catalog, out: &mut Vec<String>) {
    let max_level = cat.max_level();
    duplicates(out, "kỹ năng", cat.skills.iter().map(|k| k.id));
    for k in &cat.skills {
        let at = format!("kỹ năng {}", k.id);
        long(out, &at, "tên", &k.name, NAME_MAX);
        if !element_ok(cat, k.element) {
            out.push(format!("{at}: hệ {} không có", k.element));
        }
        skill_problems(out, &at, k, max_level);
        if let Some(r) = k.requires {
            match cat.skill(r) {
                None => out.push(format!("{at}: kỹ năng học trước {r} không có")),
                Some(q) if q.element != k.element => {
                    out.push(format!("{at}: kỹ năng học trước {r} khác hệ"))
                }
                _ => {}
            }
            let mut cur = Some(r);
            for _ in 0..=cat.skills.len() {
                cur = cur.and_then(|id| cat.skill(id)).and_then(|q| q.requires);
                if cur == Some(k.id) {
                    out.push(format!("{at}: kỹ năng học trước quay vòng"));
                    break;
                }
            }
        }
    }
}
