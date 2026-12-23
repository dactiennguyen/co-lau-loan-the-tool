//! Bảng `[[world_boss]]` của `data/world.toml` và chỗ sai của bảng. Luật: docs/rules/boss.md#cấu-hình

use serde::{Deserialize, Serialize};

use super::BossText;
use crate::data::{Catalog, REWARD_ITEMS_MAX, XU_MAX};
use crate::items::{self, RewardItem, LOCK_SCALE};
use crate::rng::Rng;
use crate::wallet::Currency;

/// Một món có thể ra trong một ô ngẫu nhiên ([`PrizeDraw`]): vật phẩm, hay Xu / Xu khóa (mã 40, 41) vào tiền của thư.
/// Kim (42) không nhận.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct PrizePick {
    pub item: u32,
    /// Số lượng bốc đều trong `min..=max`: vật phẩm tới 65.535, tiền tới `XU_MAX`.
    #[serde(default = "one_u64")]
    pub min: u64,
    #[serde(default = "one_u64")]
    pub max: u64,
    /// Trọng số bốc trong ô (cùng đơn vị với các món khác của ô).
    #[serde(default = "one")]
    pub weight: u32,
    /// Vật phẩm vào thư đã khoá giao dịch (tiền thì bỏ qua).
    #[serde(default = "yes")]
    pub locked: bool,
    /// Tỉ lệ khoá phần vạn (`items::LOCK_SCALE`): có thì thay `locked`; lưng chừng thì mỗi người nhận bốc riêng (cả chồng
    /// khoá hay cả chồng không). Tiền không được đặt.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub lock_rate: Option<u16>,
}

impl PrizePick {
    /// Tỉ lệ khoá thật (phần vạn): `lock_rate` (cắt ở `LOCK_SCALE`), không đặt thì theo `locked`.
    pub fn lock(&self) -> u16 {
        match self.lock_rate {
            Some(l) => l.min(LOCK_SCALE),
            None if self.locked => LOCK_SCALE,
            None => 0,
        }
    }

    /// Số lượng lớn nhất được khai của món: tiền `XU_MAX`, vật phẩm 65.535.
    fn qty_cap(&self) -> u64 {
        match Currency::of_item(self.item) {
            Some(_) => XU_MAX,
            None => u16::MAX as u64,
        }
    }
}

/// Một ô ngẫu nhiên của quà: người nhận được đúng một món trong `picks`, bốc theo `weight`.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct PrizeDraw {
    pub picks: Vec<PrizePick>,
}

impl PrizeDraw {
    /// Bốc một món, số lượng và khoá của nó cộng vào `out`. Mọi trọng số bằng 0 thì không có gì.
    fn roll_into(&self, out: &mut Prize, rng: &mut Rng) {
        let total: u64 = self.picks.iter().map(|p| p.weight as u64).sum();
        if total == 0 {
            return;
        }
        let mut left = rng.next_u64() % total;
        let Some(p) = self.picks.iter().find(|p| {
            let hit = left < p.weight as u64;
            left = left.saturating_sub(p.weight as u64);
            hit
        }) else {
            return;
        };
        let span = p.max.saturating_sub(p.min).saturating_add(1);
        let qty = p.min.saturating_add(rng.next_u64() % span).min(p.qty_cap());
        match Currency::of_item(p.item) {
            Some(Currency::Xu) => out.xu = out.xu.saturating_add(qty),
            Some(Currency::XuKhoa) => out.xu_khoa = out.xu_khoa.saturating_add(qty),
            Some(Currency::Kim) => {}
            None => {
                let lock = p.lock();
                let locked = match lock {
                    0 => false,
                    LOCK_SCALE.. => true,
                    _ => items::locked_count(lock, 1, rng.next_u64()) == 1,
                };
                out.items.push(RewardItem {
                    item: p.item,
                    qty: qty as u16,
                    locked,
                });
            }
        }
    }
}

fn one() -> u32 {
    1
}

fn one_u64() -> u64 {
    1
}

fn yes() -> bool {
    true
}

/// Quà vào thư; mỗi vật phẩm khoá giao dịch hay không theo dòng của nó ([`RewardItem`], mặc định khoá). Bản khai có thêm
/// các ô ngẫu nhiên `random`; quà đã bốc cho một người ([`Prize::rolled`]) thì không còn ô nào.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct Prize {
    pub xu: u64,
    pub xu_khoa: u64,
    pub items: Vec<RewardItem>,
    /// Mỗi ô cho người nhận đúng một món, bốc riêng từng người lúc boss chết. Không dùng thì không ghi ra (bản khai cũ
    /// giữ nguyên dạng). docs/rules/boss.md#ô-ngẫu-nhiên
    #[serde(skip_serializing_if = "Vec::is_empty")]
    pub random: Vec<PrizeDraw>,
}

impl Prize {
    pub fn is_empty(&self) -> bool {
        self.xu == 0 && self.xu_khoa == 0 && self.items.is_empty() && self.random.is_empty()
    }

    /// Quà của một người nhận: phần cố định cộng mỗi ô ngẫu nhiên một món. Kết quả không còn ô ngẫu nhiên.
    pub fn rolled(&self, rng: &mut Rng) -> Prize {
        let mut out = Prize {
            xu: self.xu,
            xu_khoa: self.xu_khoa,
            items: self.items.clone(),
            random: Vec::new(),
        };
        for d in &self.random {
            d.roll_into(&mut out, rng);
        }
        out
    }

    /// Cộng một quà đã bốc ([`Prize::rolled`]) vào tổng.
    pub(crate) fn add(&mut self, other: &Prize) {
        self.xu = self.xu.saturating_add(other.xu);
        self.xu_khoa = self.xu_khoa.saturating_add(other.xu_khoa);
        self.items.extend(other.items.iter().copied());
    }

    /// Dòng quà ở BossReward của một quà đã bốc: Xu, Xu khóa (khi khác 0), rồi từng vật phẩm.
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
        random: Vec::new(),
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
    /// Quà của các hạng trong `top` không có dòng riêng ở `rank_rewards`.
    #[serde(default)]
    pub top_reward: Prize,
    /// Quà riêng từng hạng, từ hạng 1 (thay `top_reward`, không cộng). Không khai: mọi hạng nhận `top_reward`.
    /// docs/rules/boss.md#cấu-hình
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub rank_rewards: Vec<Prize>,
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

    /// Quà top của hạng `rank` (từ 1) trong một bậc; `None` khi hạng ngoài `top`.
    pub fn top_prize(&self, rank: usize) -> Option<&Prize> {
        let i = rank.checked_sub(1).filter(|&i| i < self.top as usize)?;
        Some(self.rank_rewards.get(i).unwrap_or(&self.top_reward))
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
        if b.rank_rewards.len() > b.top as usize {
            out.push(format!(
                "{at}: có quà riêng cho {} hạng nhưng chỉ {} người top nhận quà",
                b.rank_rewards.len(),
                b.top
            ));
        }
        let prizes = b
            .tiers
            .iter()
            .map(|t| &t.reward)
            .chain([&b.top_reward, &b.killer_reward])
            .chain(&b.rank_rewards);
        for p in prizes {
            // Trường hợp nhiều nhất: mỗi ô ngẫu nhiên ra món tiền lớn nhất của nó.
            let most = |c: Currency, fixed: u64| {
                p.random.iter().fold(fixed, |sum, d| {
                    let top = d
                        .picks
                        .iter()
                        .filter(|k| Currency::of_item(k.item) == Some(c));
                    sum.saturating_add(top.map(|k| k.max).max().unwrap_or(0))
                })
            };
            if most(Currency::Xu, p.xu) > XU_MAX || most(Currency::XuKhoa, p.xu_khoa) > XU_MAX {
                out.push(format!("{at}: quà quá {XU_MAX} Xu (Xu khóa)"));
            }
            if p.items.len() + p.random.len() > REWARD_ITEMS_MAX {
                out.push(format!(
                    "{at}: quà quá {REWARD_ITEMS_MAX} loại vật phẩm (kể cả ô ngẫu nhiên)"
                ));
            }
            for (i, d) in p.random.iter().enumerate() {
                draw_problems(cat, d, &format!("{at}: ô ngẫu nhiên {}", i + 1), out);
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

/// Một ô ngẫu nhiên: 1–`REWARD_ITEMS_MAX` món, có món tỉ lệ khác 0, món có thật (hay Xu, Xu khóa), số lượng trong khoảng,
/// tỉ lệ khoá trong thang và không đặt cho tiền.
fn draw_problems(cat: &Catalog, d: &PrizeDraw, at: &str, out: &mut Vec<String>) {
    if d.picks.is_empty() || d.picks.len() > REWARD_ITEMS_MAX {
        out.push(format!("{at}: cần từ 1 tới {REWARD_ITEMS_MAX} món"));
    }
    if !d.picks.is_empty() && d.picks.iter().all(|k| k.weight == 0) {
        out.push(format!("{at}: tỉ lệ các món đều bằng 0"));
    }
    for k in &d.picks {
        let money = Currency::of_item(k.item);
        if money == Some(Currency::Kim) {
            out.push(format!("{at}: quà boss thế giới không nhận Kim"));
        } else if money.is_none() && cat.item(k.item).is_none() {
            out.push(format!("{at}: vật phẩm {} không có", k.item));
        }
        let cap = k.qty_cap();
        if k.min == 0 || k.min > k.max || k.max > cap {
            out.push(format!(
                "{at}: vật phẩm {} số lượng cần 1 ≤ ít nhất ≤ nhiều nhất ≤ {cap}",
                k.item
            ));
        }
        if k.lock_rate.is_some_and(|l| l > LOCK_SCALE) {
            out.push(format!(
                "{at}: vật phẩm {} lock_rate 0–{LOCK_SCALE}",
                k.item
            ));
        }
        if money.is_some() && k.lock_rate.is_some() {
            out.push(format!("{at}: tiền không đặt lock_rate"));
        }
    }
}
