//! Chỉ số riêng của từng món trang bị: bốc theo khoảng của loại và bậc, nhân phẩm chất, cộng cường hoá.
//! Luật: docs/rules/items.md#chỉ-số-riêng-từng-món

mod config;

pub use config::*;

use crate::action::{CommonError, GameError};
use crate::data::{Catalog, EquipDef};
use crate::rng::Rng;

/// Một dòng chỉ số của món: phần gốc (đã nhân phẩm chất), phần cường hoá cộng thêm và phần bảo thạch + % sao
/// ([`item_lines`], docs/rules/smith.md#bảo-thạch).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Line {
    pub stat: Stat,
    pub base: u32,
    pub plus: u32,
    /// Bảo thạch đã khảm và phần % sao (của gốc, +N, đá, dòng món); 0 ở [`lines`].
    pub gem: u32,
}

impl Line {
    pub fn total(&self) -> u32 {
        self.base.saturating_add(self.plus).saturating_add(self.gem)
    }
}

pub fn value(eq: &EquipDef, s: Stat) -> u32 {
    match s {
        Stat::Power => eq.power,
        Stat::Agility => eq.agility,
        Stat::Inner => eq.inner,
        Stat::Vitality => eq.vitality,
        Stat::Attack => eq.attack,
        Stat::Defense => eq.defense,
        Stat::Hp => eq.hp,
        Stat::Accuracy => eq.accuracy,
        Stat::Evasion => eq.evasion,
        Stat::Crit => eq.crit,
        Stat::Absorb => eq.absorb,
        Stat::Pierce => eq.pierce,
        Stat::Block => eq.block,
        Stat::AttackPct => eq.attack_pct,
        Stat::HpPct => eq.hp_pct,
        Stat::ExpPct => eq.exp_pct,
        Stat::DefensePct => eq.defense_pct,
        Stat::NormalVsMob => eq.normal_vs_mob,
        Stat::SkillVsMob => eq.skill_vs_mob,
        Stat::Revive => eq.revive,
    }
}

/// Bậc của món: bậc lớn nhất trong bảng `kinds` không quá cấp món (1, 21, 51, 101).
pub fn tier(cat: &Catalog, eq: &EquipDef) -> u16 {
    cat.gear
        .kinds
        .iter()
        .filter(|k| k.slot == eq.slot && k.tier <= eq.level)
        .map(|k| k.tier)
        .max()
        .unwrap_or(eq.level)
}

pub fn kind<'a>(cat: &'a Catalog, eq: &EquipDef) -> Option<&'a GearKind> {
    let t = tier(cat, eq);
    cat.gear
        .kinds
        .iter()
        .find(|k| k.slot == eq.slot && k.tier == t)
}

/// Món bốc chỉ số được: cánh, cải trang (khi có bảng `[gear.wing]`, `[gear.costume]`), hay có dòng loại và bậc và không phải món chỉ số cố định
/// (nhẫn Luyện Ngục…).
pub fn rollable(cat: &Catalog, item_id: u32) -> bool {
    has_wing_lines(cat, item_id)
        || cat
            .item(item_id)
            .and_then(|i| i.equip.as_ref())
            .is_some_and(|eq| !eq.fixed && kind(cat, eq).is_some())
}

/// Bảng dòng % của món ô `slot`: cánh theo `[gear.wing]`, cải trang theo `[gear.costume]`; ô khác không có.
pub fn wing_rules(cat: &Catalog, slot: crate::data::EquipSlot) -> Option<&WingRules> {
    match slot {
        crate::data::EquipSlot::Wing => Some(&cat.gear.wing),
        crate::data::EquipSlot::Costume => Some(&cat.gear.costume),
        _ => None,
    }
}

/// Mã bốc của món (`BagItem::roll`…): 32 bit thấp là hạt bốc chỉ số, phần cao là số của bảng dòng lúc bốc
/// ([`WingRules::version`]; chỉ cánh, cải trang có, món khác 0). Món có từ trước khi có số bảng là 0: bảng đầu tiên.
pub fn roll_seed(roll: u64) -> u32 {
    roll as u32
}

/// Số của bảng dòng trong mã bốc.
pub fn table_version(roll: u64) -> u32 {
    (roll >> 32) as u32
}

/// Mã bốc của món `item_id` vừa bốc hạt `seed`: cánh, cải trang ghi kèm số của bảng dòng đang chạy, kể cả khi bảng đang
/// tắt dòng của món đó (món bốc theo `gear.kinds`, không lẫn với bảng cũ cùng số).
pub fn stamp(cat: &Catalog, item_id: u32, seed: u32) -> u64 {
    let slot = cat
        .item(item_id)
        .and_then(|i| i.equip.as_ref())
        .map(|e| e.slot);
    let version = match slot {
        Some(slot) if seed != 0 => wing_rules(cat, slot).map_or(0, |w| w.version),
        _ => 0,
    };
    (version as u64) << 32 | seed as u64
}

/// Bảng dòng % của món `item_id` (cánh, cải trang) khi bảng đó có dòng để bốc.
fn wing_table(cat: &Catalog, item_id: u32) -> Option<&WingRules> {
    let slot = cat.item(item_id)?.equip.as_ref()?.slot;
    wing_rules(cat, slot).filter(|w| w.lines_of(item_id).0 > 0)
}

/// Cánh hay cải trang có dòng chỉ số để bốc (bảng riêng của món, không có thì bảng chung).
pub fn has_wing_lines(cat: &Catalog, item_id: u32) -> bool {
    wing_table(cat, item_id).is_some()
}

/// Mã bốc cho món vừa vào túi hay có từ trước: cánh, cải trang mã 0 (nhận từ nguồn không bốc chỉ số, hay có từ trước khi cánh
/// có dòng) được bốc mới để có dòng; món chỉ số do công thức đặt chưa có hạt giống (chế khi công thức chưa có dòng
/// ngẫu nhiên) được bốc hạt khi công thức có dòng ngẫu nhiên, giữ hệ; món khác giữ nguyên.
pub fn ensure_roll(cat: &Catalog, item_id: u32, roll: u64) -> u64 {
    if roll == 0 && has_wing_lines(cat, item_id) {
        return stamp(cat, item_id, new_roll(&mut Rng::from_os()));
    }
    if let Some((NO_SEED, element)) = set_roll_parts(cat, roll) {
        if fixed_craft(cat, item_id).is_some_and(|c| c.output.has_random_lines()) {
            return new_seeded_roll(element, &mut Rng::from_os());
        }
    }
    roll
}

/// Các dòng của cánh, cải trang `item_id` mã `roll` ở +`plus` (docs/rules/items.md#cánh): `lines` dòng khác nhau bốc theo `weight`
/// trong bảng riêng của cánh (`items`), không có thì bảng chung; gốc
/// đều trong `min..=max`; mỗi cấp cộng `step` vào một dòng chưa chạm trần. Cùng một dãy số nên +n luôn là phần đầu
/// của +n+1. Bảng là bảng lúc món được bốc ([`WingRules::table_of`]). Bảng có `plus_percent` (cải trang): mỗi cấp mọi dòng tăng ngần đó % gốc, làm tròn trên tổng các cấp, không
/// trần. Mã 0: không dòng nào.
pub fn wing_lines(w: &WingRules, item_id: u32, roll: u64, plus: u8) -> Vec<Line> {
    if roll == 0 {
        return Vec::new();
    }
    let w = w.table_of(roll);
    let mut rng = Rng::new(roll_seed(roll) as u64);
    let (count, table) = w.lines_of(item_id);
    let mut pool: Vec<&WingLine> = table.iter().collect();
    let mut picked: Vec<(Line, u32)> = Vec::new();
    for _ in 0..count {
        let total: u64 = pool.iter().map(|r| r.weight as u64).sum();
        if total == 0 {
            break;
        }
        let mut left = rng.next_u64() % total;
        let i = pool
            .iter()
            .position(|r| {
                let hit = left < r.weight as u64;
                left = left.saturating_sub(r.weight as u64);
                hit
            })
            .unwrap_or(0);
        let r = pool.remove(i);
        // Bảng cũ (`former`) không qua kiểm lại khi khởi động: min > max không được làm server dừng.
        let (lo, hi) = (r.min.min(r.max), r.min.max(r.max));
        let base = lo + rng.below((hi - lo) as usize + 1) as u32;
        picked.push((
            Line {
                stat: r.stat,
                // `cap` chỉ là trần của cách cộng `step`.
                base: if w.plus_percent.is_some() {
                    base
                } else {
                    base.min(r.cap)
                },
                plus: 0,
                gem: 0,
            },
            r.cap,
        ));
    }
    if let Some(pct) = w.plus_percent {
        return picked
            .into_iter()
            .map(|(l, _)| Line {
                plus: percent_add(l.base, pct, plus),
                ..l
            })
            .collect();
    }
    let (lo, hi) = (w.step.0.min(w.step.1), w.step.0.max(w.step.1));
    for _ in 0..plus {
        let open: Vec<usize> = (0..picked.len())
            .filter(|&i| picked[i].0.total() < picked[i].1)
            .collect();
        if open.is_empty() {
            break;
        }
        let i = open[rng.below(open.len())];
        let add = lo + rng.below((hi - lo) as usize + 1) as u32;
        let (l, cap) = &mut picked[i];
        l.plus += add.min(*cap - l.total());
    }
    picked.into_iter().map(|(l, _)| l).collect()
}

/// Phần cộng của một dòng gốc `base` ở +`plus` khi mỗi cấp tăng `pct`% gốc, làm tròn.
fn percent_add(base: u32, pct: u32, plus: u8) -> u32 {
    let add = (base as u64 * pct as u64 * plus as u64 + 50) / 100;
    add.min(u32::MAX as u64) as u32
}

/// Cấp + có cộng gì cho món mã `roll` không: cánh, cải trang theo bảng có `plus_percent` 0 thì không.
pub fn plus_adds(cat: &Catalog, item_id: u32, roll: u64) -> bool {
    cat.item(item_id)
        .and_then(|i| wing_rules(cat, i.equip.as_ref()?.slot))
        .map(|w| w.table_of(roll))
        .is_none_or(|t| t.lines_of(item_id).0 == 0 || t.plus_percent != Some(0))
}

/// Mã bốc mới cho một món vừa sinh ra (khác 0, ngoài dải [`SET_ROLL`]).
pub fn new_roll(rng: &mut Rng) -> u32 {
    plain_roll(rng.next_u64() as u32)
}

/// Mã bốc thường từ số ngẫu nhiên `x`: khác 0, ngoài dải [`SET_ROLL`]. Số trong dải bỏ byte cao (không kẹp về một mã,
/// để các món đó không cùng dòng).
pub fn plain_roll(x: u32) -> u32 {
    if x >= SET_ROLL { x & !SET_ROLL } else { x }.max(1)
}

/// Dải mã bốc của món chế có chỉ số do công thức đặt (`[[craft]] output.slots`, `lines`; Băng Kiếm): byte cao
/// 0xFF, byte thấp là hệ của món, 16 bit giữa là hạt giống của dòng ngẫu nhiên. Hạt `0xFFFF` ([`FIXED_ROLL`]) là món
/// chưa có hạt (chế khi công thức chỉ có dòng cố định): [`ensure_roll`] bốc hạt cho nó khi công thức có dòng ngẫu nhiên.
pub const SET_ROLL: u32 = 0xFF00_0000;

/// Mã bốc chưa có hạt giống: `FIXED_ROLL | hệ`.
pub const FIXED_ROLL: u32 = 0xFFFF_FF00;

/// Hạt giống đánh dấu "chưa bốc" trong dải [`SET_ROLL`].
const NO_SEED: u16 = 0xFFFF;

/// Mã bốc chưa có hạt của món chỉ số do công thức đặt, hệ `element`.
pub fn fixed_roll(element: u8) -> u64 {
    (FIXED_ROLL | element as u32) as u64
}

/// Mã bốc hạt `seed` (dưới `0xFFFF`), hệ `element`.
pub fn seeded_roll(seed: u16, element: u8) -> u64 {
    (SET_ROLL | (seed.min(NO_SEED - 1) as u32) << 8 | element as u32) as u64
}

/// Mã bốc có hạt mới cho món hệ `element`.
pub fn new_seeded_roll(element: u8, rng: &mut Rng) -> u64 {
    seeded_roll(rng.below(NO_SEED as usize) as u16, element)
}

/// Hạt giống và hệ trong mã bốc dải [`SET_ROLL`]. Mã bốc thường cũ (Băng Kiếm chế trước khi có chỉ số cố định) rơi vào
/// dải này mà byte thấp không phải hệ có thật thì vẫn là mã thường.
fn set_roll_parts(cat: &Catalog, roll: u64) -> Option<(u16, u8)> {
    let roll = roll_seed(roll);
    let element = roll as u8;
    (roll & SET_ROLL == SET_ROLL && cat.element(element).is_some())
        .then_some(((roll >> 8) as u16, element))
}

/// Công thức cho món `item_id` chỉ số do công thức đặt (Băng Kiếm), nếu có.
fn fixed_craft(cat: &Catalog, item_id: u32) -> Option<&crate::craft::CraftDef> {
    cat.crafts
        .iter()
        .find(|c| c.output.item == item_id && c.output.roll && c.output.has_fixed_lines())
}

/// Các dòng của món `item_id` mã `roll` khi món là món ra của một công thức có chỉ số do công thức đặt, mã trong dải
/// [`SET_ROLL`]: các dòng của công thức theo thứ tự ([`crate::craft::CraftOutput::lines_for`]); món chưa có hạt giống
/// không có dòng ngẫu nhiên.
pub fn fixed_lines(cat: &Catalog, item_id: u32, roll: u64) -> Option<Vec<(Stat, u32)>> {
    let (seed, element) = set_roll_parts(cat, roll)?;
    let o = &fixed_craft(cat, item_id)?.output;
    Some(o.lines_for(element, (seed != NO_SEED).then_some(seed)))
}

/// Mã bốc cho một trang bị bốc được vừa sinh ra hệ `element` ngoài Chế tạo (admin thêm vào túi, gửi thư): món chỉ số do
/// công thức đặt có hệ thật thì mã theo hệ kèm hạt mới, như món chế ra; còn lại bốc mới.
pub fn roll_for(cat: &Catalog, item_id: u32, element: u8, rng: &mut Rng) -> u64 {
    if fixed_craft(cat, item_id).is_some() && cat.element(element).is_some() {
        new_seeded_roll(element, rng)
    } else {
        stamp(cat, item_id, new_roll(rng))
    }
}

/// Mã bốc sau khi Đổi hệ sang `element`: món chỉ số do công thức đặt đổi sang dòng theo hệ của hệ mới, giữ hạt giống
/// (dòng ngẫu nhiên giữ nguyên, trừ dòng trùng chỉ số của hệ mới); món khác giữ mã.
pub fn reelement_roll(cat: &Catalog, item_id: u32, roll: u64, element: u8) -> u64 {
    match set_roll_parts(cat, roll) {
        Some(_) if fixed_craft(cat, item_id).is_some() => roll & !0xFF | element as u64,
        _ => roll,
    }
}

fn scaled(cat: &Catalog, v: u32, quality: u8) -> u32 {
    let pct = cat.gear.quality_percent[(quality as usize).min(3)] as u64;
    // Không tràn khi bảng có số lớn (đã chặn ở `config::problems`, đây là chốt cuối).
    ((v as u64 * pct + 50) / 100).min(u32::MAX as u64) as u32
}

fn pick(r: &StatRange, rng: &mut Rng) -> u32 {
    r.min + rng.below((r.max - r.min) as usize + 1) as u32
}

/// Phần gốc của các dòng (chưa cường hoá). `roll` 0, món cố định hay không có dòng loại: chỉ số của bảng vật phẩm.
pub fn base_lines(cat: &Catalog, item_id: u32, roll: u64, quality: u8) -> Vec<(Stat, u32)> {
    let Some(eq) = cat.item(item_id).and_then(|i| i.equip.as_ref()) else {
        return Vec::new();
    };
    if let Some(lines) = fixed_lines(cat, item_id, roll) {
        return lines;
    }
    let k = (roll != 0 && !eq.fixed).then(|| kind(cat, eq)).flatten();
    let Some(k) = k else {
        return Stat::ALL
            .iter()
            .map(|&s| (s, value(eq, s)))
            .filter(|&(_, v)| v > 0)
            .collect();
    };
    let mut rng = Rng::new(roll_seed(roll) as u64);
    let mut out = vec![(k.main.stat, scaled(cat, pick(&k.main, &mut rng), quality))];
    let (always, mut pool): (Vec<&StatRange>, Vec<&StatRange>) = k
        .pool
        .iter()
        .filter(|r| r.stat != k.main.stat)
        .partition(|r| r.always);
    for r in always.iter().take(k.subs as usize) {
        out.push((r.stat, scaled(cat, pick(r, &mut rng), quality)));
    }
    for _ in always.len()..k.subs as usize {
        let total: u64 = pool.iter().map(|r| r.weight as u64).sum();
        if total == 0 {
            break;
        }
        let mut left = rng.next_u64() % total;
        let i = pool
            .iter()
            .position(|r| {
                let hit = left < r.weight as u64;
                left = left.saturating_sub(r.weight as u64);
                hit
            })
            .unwrap_or(0);
        let r = pool.remove(i);
        out.push((r.stat, scaled(cat, pick(r, &mut rng), quality)));
    }
    out
}

/// Phần cường hoá cộng vào một dòng ở +`plus`: số cố định của bảng `[[gear.plus]]` theo bậc và chỉ số (không theo
/// chỉ số gốc), nhân phẩm chất như phần gốc; cấp vượt bảng thì nối tiếp bước cuối; không có bảng cho chỉ số đó thì 20%
/// chỉ số gốc mỗi cấp (luật cũ của server).
pub fn plus_add(cat: &Catalog, tier: u16, stat: Stat, base: u32, plus: u8, quality: u8) -> u32 {
    if plus == 0 || base == 0 {
        return 0;
    }
    let n = plus as usize;
    if let Some(row) = cat
        .gear
        .plus
        .iter()
        .find(|p| p.tier == tier && p.stat == stat)
    {
        let len = row.add.len();
        let add = if n <= len {
            row.add[n - 1]
        } else {
            let last = row.add[len - 1];
            let step = if len >= 2 {
                last - row.add[len - 2]
            } else {
                last
            };
            last.saturating_add(step.saturating_mul((n - len) as u32))
        };
        return scaled(cat, add, quality);
    }
    crate::stats::plus_stat(base, plus) - base
}

/// Mọi dòng của một món: gốc theo `roll` và phẩm chất, cộng cường hoá theo +`plus`.
pub fn lines(cat: &Catalog, item_id: u32, roll: u64, quality: u8, plus: u8) -> Vec<Line> {
    let Some(eq) = cat.item(item_id).and_then(|i| i.equip.as_ref()) else {
        return Vec::new();
    };
    // Thú cưng: dòng mặc định không tăng theo +N; mỗi lần Khai Linh thêm % một chỉ số (docs/rules/smith.md#linh-thú).
    if eq.slot == crate::data::EquipSlot::Pet {
        let mut out: Vec<Line> = base_lines(cat, item_id, roll, quality)
            .into_iter()
            .map(|(stat, base)| Line {
                stat,
                base,
                plus: 0,
                gem: 0,
            })
            .collect();
        out.extend(crate::smith::spirit_lines(cat, item_id, roll_seed(roll)));
        return out;
    }
    if let Some(w) = wing_rules(cat, eq.slot).filter(|w| w.table_of(roll).lines_of(item_id).0 > 0) {
        return wing_lines(w, item_id, roll, plus);
    }
    let t = tier(cat, eq);
    base_lines(cat, item_id, roll, quality)
        .into_iter()
        .map(|(stat, base)| Line {
            stat,
            base,
            plus: plus_add(cat, t, stat, base, plus, quality),
            gem: 0,
        })
        .collect()
}

/// Mọi dòng của một món có lỗ, đá, sao (docs/rules/smith.md#bảo-thạch): [`lines`], thêm chỉ số đá (gộp vào dòng cùng
/// chỉ số, không có thì thêm dòng), rồi nhân `(100 + % sao) / 100` cả dòng, làm tròn xuống. Phần đá và phần sao nằm ở
/// `gem`. Kích hệ, thưởng đúng hệ không tính ở đây.
pub fn item_lines(
    cat: &Catalog,
    item_id: u32,
    roll: u64,
    quality: u8,
    plus: u8,
    gems: &crate::model::Gems,
) -> Vec<Line> {
    let mut out = lines(cat, item_id, roll, quality, plus);
    // Món không có dòng gốc vẫn được cộng đá (thêm dòng); chỉ món không phải trang bị mới bỏ qua.
    let gear = cat.item(item_id).is_some_and(|i| i.equip.is_some());
    if gems.is_none() || !gear {
        return out;
    }
    for (stat, v) in crate::smith::gem_lines(cat, gems) {
        match out.iter_mut().find(|l| l.stat == stat) {
            Some(l) => l.gem = l.gem.saturating_add(v),
            None => out.push(Line {
                stat,
                base: 0,
                plus: 0,
                gem: v,
            }),
        }
    }
    let pct = cat.smith.gem().star_percent(gems.stars) as u64;
    if pct > 0 {
        for l in &mut out {
            let t = l.total() as u64;
            let up = (t * (100 + pct) / 100 - t).min(u32::MAX as u64) as u32;
            l.gem = l.gem.saturating_add(up);
        }
    }
    out
}

/// Ô của chỉ số `s` trong `eq` (để ghi), như [`value`] để đọc.
pub fn value_mut(eq: &mut EquipDef, s: Stat) -> &mut u32 {
    match s {
        Stat::Power => &mut eq.power,
        Stat::Agility => &mut eq.agility,
        Stat::Inner => &mut eq.inner,
        Stat::Vitality => &mut eq.vitality,
        Stat::Attack => &mut eq.attack,
        Stat::Defense => &mut eq.defense,
        Stat::Hp => &mut eq.hp,
        Stat::Accuracy => &mut eq.accuracy,
        Stat::Evasion => &mut eq.evasion,
        Stat::Crit => &mut eq.crit,
        Stat::Absorb => &mut eq.absorb,
        Stat::Pierce => &mut eq.pierce,
        Stat::Block => &mut eq.block,
        Stat::AttackPct => &mut eq.attack_pct,
        Stat::HpPct => &mut eq.hp_pct,
        Stat::ExpPct => &mut eq.exp_pct,
        Stat::DefensePct => &mut eq.defense_pct,
        Stat::NormalVsMob => &mut eq.normal_vs_mob,
        Stat::SkillVsMob => &mut eq.skill_vs_mob,
        Stat::Revive => &mut eq.revive,
    }
}

/// Cộng các dòng vào một `EquipDef` (chỉ dùng phần chỉ số).
pub fn add_into(sum: &mut EquipDef, lines: &[Line]) {
    for l in lines {
        let f = value_mut(sum, l.stat);
        *f = f.saturating_add(l.total());
    }
}

/// Phẩm chất của một món rơi: theo `own` (phần riêng của nhóm trong rương) nếu có, không thì `[[gear.drop_quality]]`
/// của quái cấp `mob_level`, không có bảng thì `fallback` (phẩm chất của dòng rơi).
pub fn drop_quality(
    cat: &Catalog,
    mob_level: u16,
    fallback: u8,
    own: Option<&[u32; 4]>,
    rng: &mut Rng,
) -> u8 {
    let band = || {
        cat.gear
            .drop_quality
            .iter()
            .rev()
            .find(|b| b.level <= mob_level)
            .map(|b| &b.weights)
    };
    let Some(weights) = own.or_else(band) else {
        return fallback;
    };
    let total: u64 = weights.iter().map(|&w| w as u64).sum();
    let mut left = rng.next_u64() % total.max(1);
    for (q, &w) in weights.iter().enumerate() {
        if left < w as u64 {
            return q as u8;
        }
        left -= w as u64;
    }
    fallback
}

/// % thưởng "Đúng hệ nhân vật" của một món phẩm chất `quality` (chưa xét hệ).
pub fn element_match_percent(cat: &Catalog, quality: u8) -> u32 {
    cat.gear.element_match_percent[(quality as usize).min(3)]
}

/// Phần cộng thêm của thưởng đúng hệ cho các dòng của một món: `pct`% tổng mỗi dòng, làm tròn.
pub fn match_bonus(lines: &[Line], pct: u32) -> Vec<Line> {
    lines
        .iter()
        .map(|l| Line {
            stat: l.stat,
            base: ((l.total() as u64 * pct as u64 + 50) / 100) as u32,
            plus: 0,
            gem: 0,
        })
        .filter(|l| l.base > 0)
        .collect()
}

/// Món có phần hệ (đúng hệ, bộ cùng hệ): sáu ô Nón, Áo, Vũ khí, Nhẫn, Giày, Dây chuyền. Game gốc chỉ vẽ phần hệ cho
/// loại mẫu 0, 1, 2, 3, 8, 9 (`sqc.a(sqr)` 0x1e84058, docs/app/inventory.md mục "Dòng bộ đồ"): thú cưng, cánh, cải trang
/// không tính.
pub fn has_element_part(cat: &Catalog, item_id: u32) -> bool {
    cat.item(item_id)
        .and_then(|i| i.equip.as_ref())
        .is_some_and(|e| {
            !matches!(
                e.slot,
                crate::data::EquipSlot::Pet
                    | crate::data::EquipSlot::Wing
                    | crate::data::EquipSlot::Costume
            )
        })
}

/// Món phẩm chất `quality` có kích bộ cùng hệ không (`active_quality`): được đếm vào bộ, có dòng bộ cùng hệ. Thưởng đúng hệ
/// không xét ngưỡng này, chỉ theo `element_match_percent` (chủ game đặt 07/12: Quý cũng +5%).
pub fn activates(cat: &Catalog, quality: u8) -> bool {
    quality >= cat.gear.active_quality
}

/// Bộ cùng hệ của một bậc: số món đang mặc **cùng hệ nhân vật** (hệ ≥ 1), có phần hệ, còn độ bền, phẩm chất
/// ≥ `min_quality` và kích hệ (`active_quality`). Game gốc đếm món có `w == hệ nhân vật` (`sqc.a(sqr, w, h)` 0x1e848ec), không đếm theo hệ của món
/// đang xem: đồ khác hệ nhân vật không bao giờ thành bộ.
pub fn set_count(cat: &Catalog, p: &crate::model::Player, min_quality: u8) -> u8 {
    let element = p.character.element;
    if element == 0 {
        return 0;
    }
    p.equipment
        .iter()
        .filter(|e| {
            e.element == element
                && e.quality >= min_quality
                && activates(cat, e.quality)
                && has_element_part(cat, e.item_id)
                && !crate::items::broken(cat, e.item_id, e.durability)
        })
        .count() as u8
}

/// Bậc bộ cùng hệ cao nhất đang đạt (bộ của hệ nhân vật) và hệ đó.
pub fn active_set<'a>(cat: &'a Catalog, p: &crate::model::Player) -> Option<(u8, &'a SetTier)> {
    cat.gear
        .sets
        .iter()
        .rev()
        .find(|t| set_count(cat, p, t.min_quality) >= t.need)
        .map(|t| (p.character.element, t))
}

/// % tấn công, % HP của bộ cùng hệ: cộng mọi bậc đã đạt (đủ 6 món = bậc 4 + "thêm" bậc 6, như game gốc).
pub fn set_percent(cat: &Catalog, p: &crate::model::Player) -> (u32, u32) {
    cat.gear
        .sets
        .iter()
        .filter(|t| set_count(cat, p, t.min_quality) >= t.need)
        .fold((0, 0), |(a, h), t| (a + t.attack_percent, h + t.hp_percent))
}

/// Một bậc bộ cùng hệ mà món tính vào (gói GearBonus).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct BonusTier {
    pub need: u8,
    pub attack_percent: u32,
    pub hp_percent: u32,
    /// Số món đang mặc cùng hệ nhân vật, đủ phẩm chất của bậc.
    pub count: u8,
}

/// Thưởng của một món cho cửa sổ chi tiết (gói GearBonus).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Bonus {
    pub place: u8,
    pub slot: u8,
    pub element: u8,
    /// % đúng hệ của món (theo phẩm chất).
    pub match_percent: u32,
    /// Món cùng hệ với nhân vật (có cộng `match_percent` khi mặc). Không xét độ bền: món mặc đã hỏng vẫn báo
    /// `true` dù `stats::gear` bỏ qua nó; `set_active` cũng vậy.
    pub match_active: bool,
    /// Bậc bộ thấp nhất món này tính vào (`need` 0: không tính vào bậc nào).
    pub set_need: u8,
    pub set_attack_percent: u32,
    pub set_hp_percent: u32,
    /// Số món đang mặc cùng hệ nhân vật, tính theo bậc đó.
    pub set_count: u8,
    /// Món cùng hệ nhân vật, thuộc bộ, và bộ của hệ nhân vật đang chạy.
    pub set_active: bool,
    /// Mọi bậc món này tính vào, theo thứ tự `[[gear.sets]]` (bậc đầu là `set_need`).
    pub tiers: Vec<BonusTier>,
    /// `need` của bậc đang chạy khi món cùng hệ nhân vật và tính vào bậc đó; 0: không.
    pub active_need: u8,
}

pub fn bonus(cat: &Catalog, p: &crate::model::Player, d: &Detail) -> Bonus {
    let part = has_element_part(cat, d.item_id);
    let same = d.element >= 1 && d.element == p.character.element;
    // Đúng hệ nhân vật: theo `element_match_percent` của phẩm chất (Quý, Sử Thi +5%; chủ game đặt 07/12), không xét
    // `active_quality`. Dòng sáng khi món cùng hệ nhân vật.
    let pct = if part {
        element_match_percent(cat, d.quality)
    } else {
        0
    };
    // Món phẩm chất dưới `active_quality` không kích bộ: không gửi dòng bộ cùng hệ nào (chủ game chọn 06/12: không kích
    // thì không hiện, thay cho dòng xám).
    let equip = part && activates(cat, d.quality);
    // Món cùng hệ nhân vật: chỉ khi đó món mới góp vào bộ (dòng bộ của món khác hệ luôn tắt, như game gốc).
    let lit = equip && same;
    // Món không phải trang bị hay phẩm chất dưới mọi bậc: không thuộc bộ nào.
    let tier = cat
        .gear
        .sets
        .iter()
        .find(|t| d.quality >= t.min_quality)
        .filter(|_| equip);
    let tiers: Vec<&SetTier> = if equip {
        cat.gear
            .sets
            .iter()
            .filter(|t| d.quality >= t.min_quality)
            .collect()
    } else {
        Vec::new()
    };
    Bonus {
        place: d.place,
        slot: d.slot,
        element: d.element,
        match_percent: pct,
        match_active: pct > 0 && same,
        set_need: tier.map_or(0, |t| t.need),
        set_attack_percent: tier.map_or(0, |t| t.attack_percent),
        set_hp_percent: tier.map_or(0, |t| t.hp_percent),
        set_count: tier.map_or(0, |t| set_count(cat, p, t.min_quality)),
        set_active: tier.is_some() && lit && active_set(cat, p).is_some(),
        tiers: tiers
            .iter()
            .map(|t| BonusTier {
                need: t.need,
                attack_percent: t.attack_percent,
                hp_percent: t.hp_percent,
                count: set_count(cat, p, t.min_quality),
            })
            .collect(),
        active_need: active_set(cat, p)
            .filter(|(_, t)| lit && d.quality >= t.min_quality)
            .map_or(0, |(_, t)| t.need),
    }
}

pub const WORN: u8 = 0;
pub const BAG: u8 = 1;
/// Kho đồ (docs/rules/stash.md).
pub const STASH: u8 = 2;

/// Một món đang mặc, trong túi hay trong kho, kèm mọi dòng chỉ số (gói ItemDetail).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Detail {
    pub place: u8,
    pub slot: u8,
    pub item_id: u32,
    pub quality: u8,
    pub plus: u8,
    pub element: u8,
    pub tier: u16,
    pub lines: Vec<Line>,
}

/// `place` 0 đang mặc (ô trang bị), 1 túi, 2 kho. Món không phải trang bị: không có dòng nào.
pub fn detail(
    cat: &Catalog,
    p: &crate::model::Player,
    place: u8,
    slot: u8,
) -> Result<Detail, GameError> {
    let (item_id, quality, plus, element, roll, gems) = match place {
        WORN => p
            .equipment
            .iter()
            .find(|e| e.slot == slot)
            .map(|e| (e.item_id, e.quality, e.plus, e.element, e.roll, e.gems)),
        _ => crate::items::at(if place == STASH { &p.stash } else { &p.bag }, slot)
            .map(|b| (b.item_id, b.quality, b.plus, b.element, b.roll, b.gems)),
    }
    .ok_or(CommonError::SlotEmpty)?;
    let tier = cat
        .item(item_id)
        .and_then(|i| i.equip.as_ref())
        .map_or(0, |eq| tier(cat, eq));
    Ok(Detail {
        place,
        slot,
        item_id,
        quality,
        plus,
        element,
        tier,
        lines: item_lines(cat, item_id, roll, quality, plus, &gems),
    })
}

/// Chỉ số món ở ô túi `slot` (hay cánh, cải trang đang mặc: `smith::worn_code`) sau lần nâng kế tiếp (như `s2c/1258` của
/// game gốc: cửa sổ Nâng cấp hiện bản ghi cấp sau do server gửi). `None`: không đứng gần Pháp sư, ô trống, không phải
/// trang bị, nhẫn Luyện Ngục, hay đã tới trần cường hoá của bậc. Món đang mặc vẫn ghi `place` là túi, `slot` là mã app gửi.
pub fn upgrade_preview(cat: &Catalog, p: &crate::model::Player, slot: u8) -> Option<Detail> {
    crate::smith::near_smith(cat, p).ok()?;
    let (b, def) = crate::smith::upgrade_piece(cat, p, slot)?;
    let eq = def.equip.as_ref()?;
    if !crate::smith::upgradable(cat, b.item_id, b.roll)
        || b.plus >= crate::smith::item_plus_cap(cat, def, p.character.level)
    {
        return None;
    }
    let plus = b.plus + 1;
    Some(Detail {
        place: BAG,
        slot,
        item_id: b.item_id,
        quality: b.quality,
        plus,
        element: b.element,
        tier: tier(cat, eq),
        lines: item_lines(cat, b.item_id, b.roll, b.quality, plus, &b.gems),
    })
}

#[cfg(test)]
mod tests;
