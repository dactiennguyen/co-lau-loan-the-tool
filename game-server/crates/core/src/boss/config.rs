//! Bảng `[[world_boss]]` của `data/world.toml` và chỗ sai của bảng. Luật: docs/rules/boss.md#cấu-hình

use serde::{Deserialize, Serialize};

use super::BossText;
use crate::data::{Catalog, REWARD_ITEMS_MAX, XU_MAX};
use crate::items::RewardItem;

/// Quà vào thư; mỗi vật phẩm khoá giao dịch hay không theo dòng của nó ([`RewardItem`], mặc định khoá).
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct Prize {
    pub xu: u64,
    pub xu_khoa: u64,
    pub items: Vec<RewardItem>,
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

    /// Dòng quà ở BossReward: Xu, Xu khóa (khi khác 0), rồi từng vật phẩm.
    pub fn lines(&self, cat: &Catalog) -> Vec<BossText> {
        let xu = (self.xu > 0).then_some(BossText::PrizeXu { amount: self.xu });
        let xu_khoa = (self.xu_khoa > 0).then_some(BossText::PrizeXuKhoa {
            amount: self.xu_khoa,
        });
        xu.into_iter()
            .chain(xu_khoa)
            .chain(
                self.items
                    .iter()
                    .map(|&RewardItem { item, qty, .. }| BossText::PrizeItem {
                        qty,
                        item: cat.item_name(item),
                    }),
            )
            .collect()
    }
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(from = "TierInput")]
pub struct BossTier {
    pub min_level: u16,
    /// Không khai: không giới hạn trên.
    pub max_level: u16,
    pub threshold: u64,
    pub reward: Prize,
    /// Tấn công, P.Thủ của boss trong trận của người bậc này (thay chỉ số của `[[mob]]`). Không khai: theo
    /// [`tier_stats`] của `min_level`. docs/rules/boss.md#luật
    pub attack: u32,
    pub defense: u32,
    /// Sát thương (trận mặc Băng Kiếm, mang Bình Huyết Linh (Rỗng)) cho mỗi bình được làm đầy; 0 là bậc này không làm đầy
    /// bình. Không khai: bằng `threshold`. docs/rules/boss.md#bình-huyết-linh
    pub vial_damage: u64,
}

/// Dạng khai của [`BossTier`] (`data/world.toml`, bản sửa của quản trị viên lưu trước khi có Tấn công, P.Thủ).
#[derive(Deserialize)]
#[serde(deny_unknown_fields)]
struct TierInput {
    min_level: u16,
    #[serde(default = "no_cap")]
    max_level: u16,
    threshold: u64,
    #[serde(default = "participation")]
    reward: Prize,
    #[serde(default)]
    attack: Option<u32>,
    #[serde(default)]
    defense: Option<u32>,
    #[serde(default)]
    vial_damage: Option<u64>,
}

impl From<TierInput> for BossTier {
    fn from(t: TierInput) -> Self {
        let (attack, defense) = tier_stats(t.min_level);
        BossTier {
            min_level: t.min_level,
            max_level: t.max_level,
            threshold: t.threshold,
            reward: t.reward,
            attack: t.attack.unwrap_or(attack),
            defense: t.defense.unwrap_or(defense),
            vial_damage: t.vial_damage.unwrap_or(t.threshold),
        }
    }
}

/// Tấn công, P.Thủ mặc định của boss thế giới cho bậc bắt đầu từ cấp `min_level` (chủ game 08/12: Bạch Hổ "như bao
/// cát", cho đánh đau theo cấp). Tấn công gần Tấn công của boss bản đồ cùng khung cấp; P.Thủ giữ 100 như 05/12 để
/// tốc độ gây sát thương vào máu chung không đổi. Số project đặt, sửa ở trang admin Boss.
pub fn tier_stats(min_level: u16) -> (u32, u32) {
    let attack = match min_level {
        ..=50 => 250,
        51..=100 => 550,
        101..=150 => 1200,
        _ => 2000,
    };
    (attack, 100)
}

fn no_cap() -> u16 {
    u16::MAX
}

pub const STONE_5: u32 = 415;

fn participation() -> Prize {
    Prize {
        xu: 0,
        xu_khoa: 5_000,
        items: vec![RewardItem::locked(STONE_5, 1)],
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
    /// Số Bình Huyết Linh tối đa một người làm đầy trong một lần boss xuất hiện; 0 là boss này không làm đầy bình.
    /// docs/rules/boss.md#bình-huyết-linh
    #[serde(default = "vial_max")]
    pub vial_max: u8,
}

fn open_mins() -> u32 {
    60
}

fn top() -> u8 {
    5
}

/// Tối đa 3 bình mỗi lần boss xuất hiện, như lời của bình ở game gốc.
fn vial_max() -> u8 {
    3
}

pub fn bach_ho_tiers() -> Vec<BossTier> {
    let t = |min_level, max_level, threshold| {
        let (attack, defense) = tier_stats(min_level);
        BossTier {
            min_level,
            max_level,
            threshold,
            reward: participation(),
            attack,
            defense,
            vial_damage: threshold,
        }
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
            for &RewardItem { item, qty, .. } in &p.items {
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
