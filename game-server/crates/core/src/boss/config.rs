//! Bảng `[[world_boss]]` của `data/world.toml` và chỗ sai của bảng. Luật: docs/rules/boss.md#cấu-hình

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, REWARD_ITEMS_MAX, XU_MAX};

/// Vật phẩm vào thư đã khoá giao dịch.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct Prize {
    pub xu: u64,
    pub xu_khoa: u64,
    pub items: Vec<(u32, u16)>,
}

impl Prize {
    pub fn is_empty(&self) -> bool {
        self.xu == 0 && self.xu_khoa == 0 && self.items.is_empty()
    }

    pub(crate) fn add(&mut self, other: &Prize) {
        self.xu = self.xu.saturating_add(other.xu);
        self.xu_khoa = self.xu_khoa.saturating_add(other.xu_khoa);
        self.items.extend(other.items.iter().copied());
    }

    pub fn lines(&self, cat: &Catalog) -> Vec<String> {
        let money = [(self.xu, "Xu"), (self.xu_khoa, "Xu khóa")];
        money
            .iter()
            .filter(|(v, _)| *v > 0)
            .map(|(v, name)| format!("{v} {name}"))
            .chain(
                self.items
                    .iter()
                    .map(|&(item, qty)| format!("{qty} {}", cat.item_name(item))),
            )
            .collect()
    }
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct BossTier {
    pub min_level: u16,
    /// Không khai: không giới hạn trên.
    #[serde(default = "no_cap")]
    pub max_level: u16,
    pub threshold: u64,
    #[serde(default = "participation")]
    pub reward: Prize,
}

fn no_cap() -> u16 {
    u16::MAX
}

pub const STONE_5: u32 = 415;

fn participation() -> Prize {
    Prize {
        xu: 0,
        xu_khoa: 5_000,
        items: vec![(STONE_5, 1)],
    }
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct WorldBossDef {
    pub spawn: u32,
    pub hp: u32,
    /// "HH:MM" giờ Việt Nam. Không khai thì boss luôn mở và xuất hiện lại `respawn_secs` (của spawn) sau khi chết.
    #[serde(default)]
    pub daily: Option<String>,
    #[serde(default = "open_mins")]
    pub open_mins: u32,
    #[serde(default = "top")]
    pub top: u8,
    #[serde(default = "bach_ho_tiers", rename = "tier")]
    pub tiers: Vec<BossTier>,
    #[serde(default)]
    pub top_reward: Prize,
    #[serde(default)]
    pub killer_reward: Prize,
}

fn open_mins() -> u32 {
    60
}

fn top() -> u8 {
    5
}

pub fn bach_ho_tiers() -> Vec<BossTier> {
    let t = |min_level, max_level, threshold| BossTier {
        min_level,
        max_level,
        threshold,
        reward: participation(),
    };
    vec![
        t(30, 50, 3_000),
        t(51, 100, 12_000),
        t(101, 150, 30_000),
        t(151, u16::MAX, 30_000),
    ]
}

impl WorldBossDef {
    /// Phút trong ngày của `daily` ("21:00" → 1260). `None` khi không khai; lỗi khi sai dạng.
    pub fn daily_minute(&self) -> Option<Result<u32, String>> {
        let s = self.daily.as_deref()?;
        let parsed = s.split_once(':').and_then(|(h, m)| {
            let (h, m) = (h.parse::<u32>().ok()?, m.parse::<u32>().ok()?);
            (h < 24 && m < 60 && s.len() == 5).then_some(h * 60 + m)
        });
        Some(parsed.ok_or(format!("daily \"{s}\" phải có dạng HH:MM")))
    }

    /// Bậc từ 1; `None` khi thấp hơn bậc đầu hay không thuộc bậc nào.
    pub fn tier_of(&self, level: u16) -> Option<u8> {
        self.tiers
            .iter()
            .position(|t| (t.min_level..=t.max_level).contains(&level))
            .map(|i| i as u8 + 1)
    }

    pub fn tier_range(&self, tier: u8) -> String {
        match self.tiers.get((tier as usize).wrapping_sub(1)) {
            Some(t) if t.max_level == u16::MAX => format!("{}+", t.min_level),
            Some(t) => format!("{}-{}", t.min_level, t.max_level),
            None => String::new(),
        }
    }

    pub fn tier_label(&self, tier: u8) -> String {
        match self.tiers.get((tier as usize).wrapping_sub(1)) {
            Some(t) if t.max_level == u16::MAX => format!("cấp {}+", t.min_level),
            Some(t) => format!("cấp {}–{}", t.min_level, t.max_level),
            None => String::new(),
        }
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = std::collections::HashSet::new();
    for b in &cat.world_bosses {
        let at = format!("world_boss {}", b.spawn);
        if !seen.insert(b.spawn) {
            out.push(format!("{at}: spawn bị khai hai lần"));
        }
        if cat.spawn(b.spawn).is_none() {
            out.push(format!("{at}: spawn {} không có", b.spawn));
        }
        if b.hp == 0 {
            out.push(format!("{at}: hp phải lớn hơn 0"));
        }
        if let Some(Err(e)) = b.daily_minute() {
            out.push(format!("{at}: {e}"));
        }
        if b.daily.is_some() && !(1..=1440).contains(&b.open_mins) {
            out.push(format!("{at}: open_mins phải từ 1 tới 1440"));
        }
        if b.tiers.is_empty() || b.tiers.len() > u8::MAX as usize {
            out.push(format!("{at}: phải có từ 1 tới 255 bậc"));
        }
        if b.tiers
            .iter()
            .any(|t| t.min_level == 0 || t.min_level > t.max_level)
            || b.tiers.windows(2).any(|w| w[0].max_level >= w[1].min_level)
        {
            out.push(format!(
                "{at}: bậc phải có 1 ≤ min_level ≤ max_level, tăng dần, không chồng nhau"
            ));
        }
        let prizes = b
            .tiers
            .iter()
            .map(|t| &t.reward)
            .chain([&b.top_reward, &b.killer_reward]);
        for p in prizes {
            if p.xu > XU_MAX || p.xu_khoa > XU_MAX {
                out.push(format!("{at}: quà quá {XU_MAX} Xu (Xu khóa)"));
            }
            if p.items.len() > REWARD_ITEMS_MAX {
                out.push(format!("{at}: quà quá {REWARD_ITEMS_MAX} loại vật phẩm"));
            }
            for &(item, qty) in &p.items {
                if cat.item(item).is_none() {
                    out.push(format!("{at}: quà vật phẩm {item} không có"));
                }
                if qty == 0 {
                    out.push(format!("{at}: quà vật phẩm {item} số lượng 0"));
                }
            }
        }
    }
}
