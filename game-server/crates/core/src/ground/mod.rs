//! Đồ rơi trên đất: bốc đồ, kho đồ theo bản đồ (chỉ ở bộ nhớ), cộng món nhặt được. Luật: docs/rules/drops.md

use std::collections::{HashMap, VecDeque};

use crate::zones::Room;
use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::{Mutex, RwLock};

mod config;
mod expect;
mod messages;

pub use config::*;
pub use expect::*;
pub use messages::{GroundError, GroundNotice};

use crate::action::{GameError, Outcome};
use crate::data::{Catalog, MobDef};
use crate::items::{self, Grant};
use crate::model::Player;
use crate::rng::Rng;
use crate::wallet::{self, Currency};

/// Lý do món rời khỏi đất (gói GroundRemove).
pub const PICKED: u8 = 0;
pub const EXPIRED: u8 = 1;
pub const EVICTED: u8 = 2;

/// Tên dài nhất 100 ký tự: gói vẫn dưới 64 KB.
pub const PER_PACKET: usize = 100;
pub const ELEMENTS: [u8; 3] = [1, 2, 4];

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Drop {
    pub item_id: u32,
    pub qty: u32,
    pub element: u8,
    pub quality: u8,
    /// Mã bốc chỉ số của món (docs/rules/items.md#chỉ-số-riêng-từng-món); 0 là chỉ số cố định của bảng.
    pub roll: u64,
    /// Nhặt lên là món không khóa giao dịch (docs/rules/drops.md#không-khóa); tiền luôn `false`.
    pub unlocked: bool,
}

/// Phẩm chất trang bị của một dòng rơi: số cố định của dòng (`quality`) và phần riêng của nhóm trong rương
/// (`ChestGroup::qualities`, thay bảng phẩm chất theo cấp quái khi có).
#[derive(Debug, Clone, Copy)]
struct QualityRule<'a> {
    fixed: u8,
    own: Option<&'a [u32; 4]>,
}

impl QualityRule<'_> {
    /// Phẩm chất `q` của dòng, không có phần riêng: vẫn theo bảng phẩm chất theo cấp nếu có.
    const fn fixed(q: u8) -> Self {
        Self {
            fixed: q,
            own: None,
        }
    }
}

/// Một dòng rơi đã ra: bốc hệ, phẩm chất, chỉ số (`make_item`) rồi, nếu dòng có `unlocked` > 0 và món không phải tiền,
/// bốc thêm một số xem món có không khóa. `unlocked` = 0 thì không bốc thêm: chuỗi ngẫu nhiên y như trước khi có trường.
fn make(
    cat: &Catalog,
    item_id: u32,
    qty: u32,
    quality: QualityRule,
    unlocked: f64,
    mob_level: u16,
    rng: &mut Rng,
) -> Drop {
    let mut d = make_item(cat, item_id, qty, quality, mob_level, rng);
    d.unlocked =
        unlocked > 0.0 && Currency::of_item(item_id).is_none() && rng.next_f64() < unlocked;
    d
}

/// Trang bị: hệ ngẫu nhiên, phẩm chất theo phần riêng của nhóm (`quality.own`), không có thì `[[gear.drop_quality]]`
/// của cấp quái, không có bảng thì `quality.fixed`; mã bốc chỉ số mới nếu loại có khoảng trong `[gear]`.
fn make_item(
    cat: &Catalog,
    item_id: u32,
    qty: u32,
    quality: QualityRule,
    mob_level: u16,
    rng: &mut Rng,
) -> Drop {
    let equip = cat.item(item_id).is_some_and(|i| i.equip.is_some());
    if !equip {
        return Drop {
            item_id,
            qty,
            element: 0,
            quality: 0,
            roll: 0,
            unlocked: false,
        };
    }
    let element = ELEMENTS[rng.below(ELEMENTS.len())];
    let quality = crate::gear::drop_quality(cat, mob_level, quality.fixed, quality.own, rng);
    let roll = if crate::gear::rollable(cat, item_id) {
        crate::gear::stamp(cat, item_id, crate::gear::new_roll(rng))
    } else {
        0
    };
    Drop {
        item_id,
        qty,
        element,
        quality,
        roll,
        unlocked: false,
    }
}

pub fn drops_allowed(cat: &Catalog, spawn: u32, mob: &MobDef, player_level: u16) -> bool {
    spawn != 0
        && cat.world_boss(spawn).is_none()
        && player_level as i32 - mob.level as i32 <= cat.battle.reward_max_gap as i32
}

/// `drops` riêng của quái trước, rồi từng lần bốc trong bậc của cấp quái.
pub fn roll(cat: &Catalog, mob: &MobDef, rng: &mut Rng) -> Vec<Drop> {
    roll_with(cat, mob, rng, Rates::of(cat))
}

/// Như `roll`, với hệ số của sự kiện đang chạy (server đổi được lúc chạy, docs/rules/admin.md#sự-kiện). Hệ số chỉ
/// đổi ngưỡng so, không đổi số lần bốc ngẫu nhiên.
pub fn roll_with(cat: &Catalog, mob: &MobDef, rng: &mut Rng, rates: Rates) -> Vec<Drop> {
    roll_stones(cat, mob, rng, rates, 0)
}

/// Như [`roll_with`], dòng bốc đá (mọi món của dòng là đá luyện, `stone > 0`) rơi ít nhất `stone_percent`% (quyền lợi giữ
/// châu "Đá rơi 25% (thường 20%)", docs/rules/clan.md#12-châu); 0 là như [`roll_with`]. Không đổi số lần bốc ngẫu nhiên.
pub fn roll_stones(
    cat: &Catalog,
    mob: &MobDef,
    rng: &mut Rng,
    rates: Rates,
    stone_percent: u32,
) -> Vec<Drop> {
    let mut out = Vec::new();
    if mob.drop_one {
        // "Không rơi gì" (`drop_none`) nằm sau mọi món: trọng số 0 thì tổng và món bốc ra y như trước khi có trường.
        let none = mob.drop_none.max(0.0);
        let total: f64 = mob.drops.iter().map(|d| d.chance.max(0.0)).sum::<f64>() + none;
        if total > 0.0 {
            let mut at = rng.next_f64() * total;
            let pick = mob
                .drops
                .iter()
                .find(|d| {
                    at -= d.chance.max(0.0);
                    at < 0.0
                })
                // Sai số làm tròn đẩy quá món cuối: chỉ khi không có phần "không rơi gì" mới lấy món cuối.
                .or_else(|| {
                    (none == 0.0)
                        .then(|| mob.drops.iter().rev().find(|d| d.chance > 0.0))
                        .flatten()
                });
            if let Some(d) = pick {
                out.push(make(
                    cat,
                    d.item,
                    d.qty as u32,
                    QualityRule::fixed(1),
                    d.unlocked,
                    mob.level,
                    rng,
                ));
            }
        }
        return out;
    }
    for d in &mob.drops {
        if rng.next_f64() < rates.chance(d.chance, d.item == crate::wallet::MONEY_XU_KHOA) {
            out.push(make(
                cat,
                d.item,
                d.qty as u32,
                QualityRule::fixed(1),
                d.unlocked,
                mob.level,
                rng,
            ));
        }
    }
    // Quái Luyện Ngục: % riêng cho bảng cấp, 0 là không bốc; bảng riêng nếu có (docs/rules/luyen-nguc.md#đồ-rơi).
    let band_pct = crate::luyen_nguc::band_drop_percent(cat, mob.id);
    if let Some(b) = band_of(cat, mob).filter(|_| band_pct > 0) {
        for r in &b.rolls {
            // `items`, hay trang bị thường cấp `gear_level` tính sẵn: dòng cũ bốc y như trước (cùng danh sách, cùng số ngẫu nhiên).
            let pool = r.pool(cat);
            let only_xk = pool.iter().all(|&i| i == crate::wallet::MONEY_XU_KHOA);
            let stones = stone_percent > 0
                && pool
                    .iter()
                    .all(|&i| cat.item(i).is_some_and(|it| it.stone > 0));
            let base = if stones {
                r.chance.max(stone_percent.min(100) as f64 / 100.0)
            } else {
                r.chance
            };
            let chance = crate::luyen_nguc::scale_chance(rates.chance(base, only_xk), band_pct);
            if pool.is_empty() || rng.next_f64() >= chance {
                continue;
            }
            let item = pool[rng.below(pool.len())];
            let span = r.max.saturating_sub(r.min) as usize + 1;
            let mut qty = r.min + rng.below(span) as u32;
            if item == crate::wallet::MONEY_XU_KHOA {
                qty = rates.xu_khoa(qty);
            }
            let quality = QualityRule::fixed(r.quality);
            out.push(make(cat, item, qty, quality, r.unlocked, mob.level, rng));
        }
        // Kiểu rương: mỗi rương một số để biết có ra không, ra thì một số chọn nhóm, rồi món và số lượng như dòng.
        for c in &b.chests {
            let odds = chest_odds(cat, c, rates, band_pct, stone_percent);
            if odds.shares.is_empty() || rng.next_f64() >= odds.chance {
                continue;
            }
            let mut at = rng.next_f64();
            let g = c
                .groups
                .iter()
                .zip(&odds.shares)
                .find(|(_, &w)| {
                    at -= w;
                    at < 0.0
                })
                // Sai số làm tròn đẩy quá nhóm cuối: lấy nhóm cuối có phần.
                .or_else(|| {
                    c.groups
                        .iter()
                        .zip(&odds.shares)
                        .rev()
                        .find(|(_, &w)| w > 0.0)
                })
                .map(|(g, _)| g);
            let Some(g) = g else { continue };
            // `items`/`gear_level`/`item_group`: một món đều trong danh sách; `entries`: một món theo phần của nó.
            let (item, min, max, unlocked) = if g.entries.is_empty() {
                let pool = g.pool(cat);
                if pool.is_empty() {
                    continue;
                }
                (pool[rng.below(pool.len())], g.min, g.max, g.unlocked)
            } else {
                let outs = g.outcomes(cat);
                let Some(&last) = outs.last() else { continue };
                let mut at = rng.next_f64();
                let o = outs
                    .iter()
                    .find(|o| {
                        at -= o.share;
                        at < 0.0
                    })
                    .copied()
                    .unwrap_or(last);
                (o.item, o.min, o.max, o.unlocked)
            };
            let span = max.saturating_sub(min) as usize + 1;
            let mut qty = min + rng.below(span) as u32;
            if item == crate::wallet::MONEY_XU_KHOA {
                qty = rates.xu_khoa(qty);
            }
            let quality = QualityRule {
                fixed: g.quality,
                own: g.qualities.as_ref(),
            };
            out.push(make(cat, item, qty, quality, unlocked, mob.level, rng));
        }
    }
    out
}

/// Tỉ lệ ra của một rương và phần (cộng thành 1) của từng nhóm, đã tính % sự kiện, % Luyện Ngục và quyền lợi "Đá rơi
/// ít nhất `stone_percent`%".
#[derive(Debug, Clone, PartialEq)]
pub struct ChestOdds {
    pub chance: f64,
    /// Cùng thứ tự `DropChest::groups`; rỗng khi tổng phần bằng 0 (rương không ra gì).
    pub shares: Vec<f64>,
}

/// Như [`roll_stones`]: rương chỉ có Xu khóa không nhân % sự kiện (đã có `xu_khoa_percent`); rương có cả nhóm chỉ Xu
/// khóa và nhóm khác thì % sự kiện chỉ nhân phần trận ra các nhóm khác. Có `stone_percent` mà
/// xác suất ra đá của rương (tỉ lệ rương × phần các nhóm đá, trước % sự kiện và % Luyện Ngục, như dòng) thấp hơn, thì
/// tăng phần đá tới đúng mức đó, các nhóm khác giữ xác suất cũ mỗi trận (tỉ lệ rương tăng theo, tối đa 100%: khi chạm
/// trần thì các nhóm khác giảm đều); rồi mới nhân % sự kiện và % Luyện Ngục.
pub fn chest_odds(
    cat: &Catalog,
    c: &DropChest,
    rates: Rates,
    band_pct: u32,
    stone_percent: u32,
) -> ChestOdds {
    let total = c.total_weight();
    if total <= 0.0 {
        return ChestOdds {
            chance: 0.0,
            shares: Vec::new(),
        };
    }
    let mut shares: Vec<f64> = c.groups.iter().map(|g| g.weight.max(0.0) / total).collect();
    let mut chance = c.chance;
    // Quyền lợi đá trước % sự kiện và % Luyện Ngục, như dòng (`max(chance, stone_percent)` rồi mới nhân).
    if stone_percent > 0 {
        let stone: Vec<bool> = c
            .groups
            .iter()
            .map(|g| {
                let pool = g.pool(cat);
                !pool.is_empty()
                    && pool
                        .iter()
                        .all(|&i| cat.item(i).is_some_and(|it| it.stone > 0))
            })
            .collect();
        let stone_share: f64 = shares
            .iter()
            .zip(&stone)
            .filter(|(_, &s)| s)
            .map(|(w, _)| w)
            .sum();
        let want = stone_percent.min(100) as f64 / 100.0;
        if stone_share > 0.0 && chance * stone_share < want {
            let others = chance * (1.0 - stone_share);
            let next = (want + others).min(1.0);
            let stone_target = want.min(next) / next;
            let other_target = 1.0 - stone_target;
            for (w, &s) in shares.iter_mut().zip(&stone) {
                *w = if s {
                    *w / stone_share * stone_target
                } else if stone_share < 1.0 {
                    *w / (1.0 - stone_share) * other_target
                } else {
                    0.0
                };
            }
            chance = next;
        }
    }
    // Nhóm chỉ Xu khóa (có món, mọi món là Xu khóa).
    let xk: Vec<bool> = c
        .groups
        .iter()
        .map(|g| {
            let pool = g.pool(cat);
            !pool.is_empty() && pool.iter().all(|&i| i == crate::wallet::MONEY_XU_KHOA)
        })
        .collect();
    let only_xk = c
        .groups
        .iter()
        .zip(&xk)
        .filter(|(g, _)| g.weight > 0.0)
        .all(|(_, &x)| x);
    let xk_share: f64 = shares
        .iter()
        .zip(&xk)
        .filter(|(_, &x)| x)
        .map(|(w, _)| w)
        .sum();
    let base = if !only_xk && xk_share > 0.0 && chance > 0.0 && rates.drop_percent != 100 {
        // Rương có cả nhóm chỉ Xu khóa và nhóm khác: % sự kiện chỉ nhân phần trận ra các nhóm khác, nhóm Xu khóa giữ
        // xác suất mỗi trận (như dòng chỉ có Xu khóa); chạm 100% thì các nhóm khác nhường.
        let p_xk = chance * xk_share;
        let total = (p_xk + rates.chance(chance * (1.0 - xk_share), false)).min(1.0);
        let other = (total - p_xk) / (1.0 - xk_share);
        for (w, &x) in shares.iter_mut().zip(&xk) {
            *w *= if x { chance } else { other } / total;
        }
        total
    } else {
        rates.chance(chance, only_xk)
    };
    let chance = crate::luyen_nguc::scale_chance(base, band_pct);
    ChestOdds { chance, shares }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct GroundItem {
    /// Không trùng trong một lần chạy server.
    pub id: u64,
    pub item_id: u32,
    pub qty: u32,
    pub x: u16,
    pub y: u16,
    pub element: u8,
    pub quality: u8,
    /// Mã bốc chỉ số của món (docs/rules/items.md#chỉ-số-riêng-từng-món); 0 là chỉ số cố định của bảng.
    pub roll: u64,
    /// Nhặt lên là món không khóa giao dịch (docs/rules/drops.md#không-khóa). Không có trong gói đồ trên đất: client
    /// thấy cờ khóa ở BagSlots sau khi nhặt.
    pub unlocked: bool,
    pub owner: i64,
    /// ms Unix, theo đồng hồ của `Ground`.
    pub dropped_at: u64,
}

#[derive(Debug, Default)]
pub struct Placed {
    pub added: Vec<GroundItem>,
    pub removed: Vec<(u64, u8)>,
}

/// Một `Mutex` (không giữ qua `.await`); đồng hồ là giờ hệ thống cộng `skew` (test tua bằng `advance`).
pub struct Ground {
    /// `[ground]` đang chạy: server đặt lại sau khi nạp bản sửa đã lưu và mỗi lần admin lưu khoá `ground`
    /// (`set_rules`); mọi phép tính đọc lại mỗi lần dùng.
    rules: RwLock<GroundRules>,
    maps: Mutex<HashMap<Room, VecDeque<GroundItem>>>,
    next_id: AtomicU64,
    skew_ms: AtomicU64,
}

impl Ground {
    pub fn new(rules: GroundRules) -> Self {
        Self {
            rules: RwLock::new(rules),
            maps: Mutex::new(HashMap::new()),
            next_id: AtomicU64::new(1),
            skew_ms: AtomicU64::new(0),
        }
    }

    pub fn rules(&self) -> GroundRules {
        *self.rules.read().unwrap_or_else(|e| e.into_inner())
    }

    /// Luật mới cho lần dùng sau: hạn, thời gian giữ của món **đã nằm trên đất** cũng tính theo số mới (từ lúc rơi), số
    /// đống tối đa áp ở lần rơi sau.
    pub fn set_rules(&self, rules: GroundRules) {
        *self.rules.write().unwrap_or_else(|e| e.into_inner()) = rules;
    }

    fn lock(&self) -> std::sync::MutexGuard<'_, HashMap<Room, VecDeque<GroundItem>>> {
        self.maps.lock().unwrap_or_else(|e| e.into_inner())
    }

    pub fn now(&self) -> u64 {
        crate::common::time::now_ms() + self.skew_ms.load(Ordering::Relaxed)
    }

    pub fn advance(&self, ms: u64) {
        self.skew_ms.fetch_add(ms, Ordering::Relaxed);
    }

    fn expired_by(rules: &GroundRules, it: &GroundItem, now: u64) -> bool {
        now >= it.dropped_at + rules.expire_secs as u64 * 1000
    }

    fn expired(&self, it: &GroundItem, now: u64) -> bool {
        Self::expired_by(&self.rules(), it, now)
    }

    pub fn protect_left(&self, it: &GroundItem, now: u64) -> u64 {
        (it.dropped_at + self.rules().protect_secs as u64 * 1000).saturating_sub(now)
    }

    pub fn expires_in(&self, it: &GroundItem, now: u64) -> u64 {
        (it.dropped_at + self.rules().expire_secs as u64 * 1000).saturating_sub(now)
    }

    pub fn place(
        &self,
        room: Room,
        owner: i64,
        (x, y): (u16, u16),
        max_x: u16,
        drops: &[Drop],
    ) -> Placed {
        let now = self.now();
        let rules = self.rules();
        let mut out = Placed::default();
        let mut maps = self.lock();
        let list = maps.entry(room).or_default();
        list.retain(|it| {
            let gone = Self::expired_by(&rules, it, now);
            if gone {
                out.removed.push((it.id, EXPIRED));
            }
            !gone
        });
        for (i, d) in drops.iter().enumerate() {
            let dx = (rules.spacing as u32 * i as u32).min(u16::MAX as u32) as u16;
            let it = GroundItem {
                id: self.next_id.fetch_add(1, Ordering::Relaxed),
                item_id: d.item_id,
                qty: d.qty,
                x: x.saturating_add(dx).min(max_x),
                y,
                element: d.element,
                quality: d.quality,
                roll: d.roll,
                unlocked: d.unlocked,
                owner,
                dropped_at: now,
            };
            list.push_back(it);
            out.added.push(it);
        }
        while list.len() > rules.max_per_map as usize {
            if let Some(old) = list.pop_front() {
                out.removed.push((old.id, EVICTED));
                out.added.retain(|a| a.id != old.id);
            }
        }
        out
    }

    /// Cũ trước.
    pub fn list(&self, room: Room) -> Vec<GroundItem> {
        let now = self.now();
        let rules = self.rules();
        self.lock().get(&room).map_or_else(Vec::new, |l| {
            l.iter()
                .filter(|it| !Self::expired_by(&rules, it, now))
                .copied()
                .collect()
        })
    }

    /// Lấy ra khỏi đất dưới khoá: hai người cùng nhặt thì chỉ một người được.
    pub fn take(&self, room: Room, id: u64, who: i64) -> Result<GroundItem, GroundError> {
        let now = self.now();
        let mut maps = self.lock();
        let list = maps.get_mut(&room).ok_or(GroundError::Gone)?;
        let i = list
            .iter()
            .position(|it| it.id == id && !self.expired(it, now))
            .ok_or(GroundError::Gone)?;
        if list[i].owner != who && self.protect_left(&list[i], now) > 0 {
            return Err(GroundError::NotYours);
        }
        Ok(list.remove(i).expect("vừa tìm thấy"))
    }

    /// Đã hết hạn thì không trả và trả `false` (người gọi báo món đã mất).
    pub fn put_back(&self, room: Room, it: GroundItem) -> bool {
        if self.expired(&it, self.now()) {
            return false;
        }
        let mut maps = self.lock();
        let list = maps.entry(room).or_default();
        let at = list
            .iter()
            .position(|o| o.dropped_at > it.dropped_at)
            .unwrap_or(list.len());
        list.insert(at, it);
        true
    }

    pub fn sweep(&self) -> Vec<(Room, u64)> {
        let now = self.now();
        let rules = self.rules();
        let mut out = Vec::new();
        let mut maps = self.lock();
        for (&room, list) in maps.iter_mut() {
            list.retain(|it| {
                let gone = Self::expired_by(&rules, it, now);
                if gone {
                    out.push((room, it.id));
                }
                !gone
            });
        }
        maps.retain(|_, l| !l.is_empty());
        out
    }
}

pub fn received(cat: &Catalog, item_id: u32, qty: u32) -> GroundNotice {
    if let Some(currency) = Currency::of_item(item_id) {
        return GroundNotice::ReceivedMoney {
            amount: wallet::amount_text(qty as u64),
            currency,
        };
    }
    let item = cat.item_name(item_id);
    if qty > 1 {
        GroundNotice::ReceivedMany { qty, item }
    } else {
        GroundNotice::Received { item }
    }
}

/// Túi không đủ chỗ thì `GroundError::BagFull`; người gọi trả món về đất.
pub fn grant(
    cat: &Catalog,
    p: &mut Player,
    it: &GroundItem,
    out: &mut Outcome,
) -> Result<(), GameError> {
    grant_with(cat, p, it, 0, out)
}

/// Như [`grant`], thêm `extra` tiền khi món là tiền (Lương thảo của sứ quân: Xu khóa thêm). Sự kiện nhặt Xu khóa (nhiệm vụ
/// ngày) chỉ tính số gốc `it.qty`; lời báo ghi số đã nhận.
pub fn grant_with(
    cat: &Catalog,
    p: &mut Player,
    it: &GroundItem,
    extra: u32,
    out: &mut Outcome,
) -> Result<(), GameError> {
    if let Some(cur) = Currency::of_item(it.item_id) {
        let total = it.qty as u64 + extra as u64;
        if !wallet::fits(&p.character, cur, total) {
            return Err(wallet::over_cap(cur).into());
        }
        wallet::gain(&mut p.character, cur, total);
        out.character_changed = true;
        if cur == Currency::XuKhoa {
            let picked = crate::events::GameEvent::XuKhoaPicked {
                amount: it.qty as u64,
            };
            crate::events::apply(cat, p, &picked, out);
        }
        out.notices
            .push(received(cat, it.item_id, total.min(u32::MAX as u64) as u32));
    } else {
        let qty = it.qty.min(u16::MAX as u32) as u16;
        let g = Grant {
            element: it.element,
            quality: it.quality,
            roll: it.roll,
            ..if it.unlocked {
                Grant::new(it.item_id, qty)
            } else {
                Grant::locked(it.item_id, qty)
            }
        };
        if !items::give(cat, p, &[g]) {
            return Err(GroundError::BagFull.into());
        }
        out.bag_changed = true;
        out.notices.push(received(cat, it.item_id, it.qty));
    }
    Ok(())
}

#[cfg(test)]
mod tests;
#[cfg(test)]
mod tests_chest;
#[cfg(test)]
mod tests_gear;
