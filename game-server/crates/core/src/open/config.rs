//! `[[open]]` của `data/world.toml`: món đập hay mở được, phí, bảng quà. Luật: docs/rules/open.md#cấu-hình

use crate::common::Quality;
use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, EquipSlot};
use crate::items::LOCK_SCALE;
use crate::model::DAYS_MAX;
use crate::smith::{item_plus_cap, GEAR_PLUS_MAX, PLUS_MAX};
use crate::wallet::Currency;

const GIFTS_MAX: usize = 50;
/// Phí mở tối đa (như phí Pháp sư).
const FEE_MAX: u64 = 1_000_000_000;
const QTY_MAX: u32 = 999;
const MONEY_MAX: u32 = 1_000_000;
const POOLS_MAX: usize = 20;
const POOL_ITEMS_MAX: usize = 200;
/// Cấp nhân vật cao nhất một bảng được đòi.
const LEVEL_MAX: u16 = 1000;
/// Số món nhiều nhất của một hộp chọn món: cửa sổ chọn trong game xếp tới 3 hàng 5 ô (khung ngang cao 500).
pub const PICK_MAX: usize = 15;

fn one() -> u32 {
    1
}

/// Như phẩm chất mặc định của đồ rơi (`DropRoll::quality`, docs/rules/drops.md#bảng-đồ-rơi): 1 Hiếm.
fn rare() -> u8 {
    1
}

/// Một phần quà, chọn theo `weight`: hoặc `item` (hay tiền 40, 42) với số lượng bốc đều trong `min..=max`, hoặc `gear`
/// (một trang bị theo cấp, giới tính và hệ của nhân vật).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct OpenGift {
    pub weight: u32,
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub item: Option<u32>,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub gear: Option<GearGift>,
    /// Tỉ lệ quà ra khoá giao dịch, phần vạn ([`LOCK_SCALE`]: 10 000 luôn khoá, 0 không khoá, ở giữa thì bốc riêng từng
    /// món) [project đặt 10/12 theo yêu cầu người dùng]. Không có: luôn khoá như trước. Quà tiền (40, 42) vào ví, không có
    /// khoá.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub lock_rate: Option<u16>,
    /// Hạn dùng của món ra, tính bằng ngày từ lần mặc đầu; 0 là vĩnh viễn. Chỉ cải trang
    /// (docs/rules/items.md#hạn-cải-trang).
    #[serde(default, skip_serializing_if = "no_days")]
    pub days: u16,
}

fn no_days(days: &u16) -> bool {
    *days == 0
}

impl OpenGift {
    pub fn item(weight: u32, item: u32, min: u32, max: u32) -> Self {
        OpenGift {
            weight,
            item: Some(item),
            min,
            max,
            gear: None,
            lock_rate: None,
            days: 0,
        }
    }

    /// Món ra dùng được `days` ngày (0 là vĩnh viễn).
    pub fn for_days(self, days: u16) -> Self {
        OpenGift { days, ..self }
    }

    /// Phần vạn món ra khoá: `lock_rate`, không có thì luôn khoá.
    pub fn lock(&self) -> u16 {
        self.lock_rate.map_or(LOCK_SCALE, |l| l.min(LOCK_SCALE))
    }
}

/// Quà là một trang bị: chọn `pools` theo cấp nhân vật (dòng cuối có `min_level` ≤ cấp), lọc món đúng giới tính
/// (món không giới tính luôn được), bốc đều; món ra mang hệ của nhân vật, cường hoá `plus`, phẩm chất `quality`. `plus`
/// quá +16 chỉ trang bị cấp 151 nhận đủ; món khác ra ở trần của nó ([`GearGift::plus_of`]).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct GearGift {
    pub plus: u8,
    #[serde(default = "rare")]
    pub quality: u8,
    pub pools: Vec<GearPool>,
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct GearPool {
    /// Cấp nhân vật thấp nhất dùng bảng này.
    pub min_level: u16,
    pub items: Vec<u32>,
}

impl GearGift {
    /// Cấp + của món `id` khi ra từ quà này: `plus` tới +16 như trước (kể cả món cấp thấp, chủ game có thể đặt); phần quá
    /// +16 chỉ món có trần Pháp sư cao hơn (trang bị cấp 151) nhận, món khác ra +16.
    pub fn plus_of(&self, cat: &Catalog, id: u32) -> u8 {
        if self.plus <= GEAR_PLUS_MAX {
            return self.plus;
        }
        cat.item(id).map_or(GEAR_PLUS_MAX, |d| {
            self.plus
                .min(item_plus_cap(cat, d, LEVEL_MAX).max(GEAR_PLUS_MAX))
        })
    }

    /// Bảng của nhân vật cấp `level`; `None` khi thấp hơn mọi bảng.
    pub fn pool(&self, level: u16) -> Option<&GearPool> {
        self.pools.iter().rev().find(|p| p.min_level <= level)
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct OpenDef {
    pub item: u32,
    pub fee: u64,
    /// 0 Xu, 2 Kim (như loại tiền trong gói tin).
    pub currency: u8,
    /// Cấp nhân vật thấp nhất được mở (cấp mặc của món ở game gốc); 0 là không đòi.
    #[serde(default)]
    pub level: u16,
    /// Người chơi chọn loại trang bị (nón, áo, vũ khí…) rồi mới bốc trong loại đó (`super::choose`); hộp có đúng một quà
    /// `gear`.
    #[serde(default, skip_serializing_if = "std::ops::Not::not")]
    pub choose: bool,
    /// Người chơi chọn đúng một quà trong bảng (thú cưng, cánh…) rồi nhận quà đó (`super::pick_item`); mọi quà là món
    /// (`item`, không tiền, không `gear`), không lặp mã, `weight` bỏ qua.
    #[serde(default, skip_serializing_if = "std::ops::Not::not")]
    pub pick: bool,
    pub gifts: Vec<OpenGift>,
}

impl OpenDef {
    pub fn currency(&self) -> Currency {
        Currency::from_u8(self.currency).unwrap_or(Currency::Xu)
    }

    pub fn total_weight(&self) -> u64 {
        self.view().total_weight()
    }

    pub fn view(&self) -> OpenBox<'_> {
        OpenBox {
            fee: self.fee,
            currency: self.currency(),
            level: self.level,
            choose: self.choose,
            pick: self.pick,
            gifts: &self.gifts,
        }
    }
}

/// Điều kiện và bảng quà của một món mở được, dù khai ở `[[open]]` hay ở công thức hộp của Sự kiện Noel (`super::def`).
#[derive(Debug, Clone, Copy)]
pub struct OpenBox<'a> {
    pub fee: u64,
    pub currency: Currency,
    pub level: u16,
    pub choose: bool,
    pub pick: bool,
    pub gifts: &'a [OpenGift],
}

impl OpenBox<'_> {
    pub fn total_weight(&self) -> u64 {
        self.gifts.iter().map(|g| g.weight as u64).sum()
    }
}

/// Món mặc được của giới tính `gender` (0 nam, 1 nữ): món không giới tính hay đúng giới tính.
pub fn fits_gender(cat: &Catalog, item: u32, gender: u8) -> bool {
    cat.item(item)
        .and_then(|i| i.equip.as_ref())
        .is_some_and(|e| e.gender.is_none_or(|g| g == gender))
}

fn gear_problems(cat: &Catalog, at: &str, o: &OpenDef, g: &GearGift, out: &mut Vec<String>) {
    if g.plus > PLUS_MAX {
        out.push(format!("{at}: gear plus {} ngoài 0..={PLUS_MAX}", g.plus));
    } else if g.plus > GEAR_PLUS_MAX
        && !g.pools.iter().flat_map(|p| &p.items).any(|&id| {
            cat.item(id)
                .is_some_and(|d| item_plus_cap(cat, d, LEVEL_MAX) >= g.plus)
        })
    {
        out.push(format!(
            "{at}: gear plus {}: không món nào trong bảng lên được tới đó (quá +{GEAR_PLUS_MAX} chỉ có trang bị cấp 151)",
            g.plus
        ));
    }
    if !Quality::is_valid_id(g.quality) {
        out.push(format!("{at}: gear quality {} ngoài 0..=3", g.quality));
    }
    if g.pools.is_empty() || g.pools.len() > POOLS_MAX {
        out.push(format!("{at}: gear cần 1–{POOLS_MAX} bảng"));
    }
    if g.pools.windows(2).any(|w| w[0].min_level >= w[1].min_level) {
        out.push(format!("{at}: gear pools phải xếp min_level tăng dần"));
    }
    if let Some(first) = g.pools.first() {
        if first.min_level > o.level.max(1) {
            out.push(format!(
                "{at}: bảng gear đầu cần min_level ≤ level của món ({}), đang {}",
                o.level.max(1),
                first.min_level
            ));
        }
    }
    for p in &g.pools {
        let pat = format!("{at}: gear min_level {}", p.min_level);
        if p.items.is_empty() || p.items.len() > POOL_ITEMS_MAX {
            out.push(format!("{pat}: cần 1–{POOL_ITEMS_MAX} món"));
        }
        if p.min_level > LEVEL_MAX {
            out.push(format!("{pat}: min_level quá {LEVEL_MAX}"));
        }
        for &id in &p.items {
            let Some(eq) = cat.item(id).and_then(|i| i.equip.as_ref()) else {
                out.push(format!("{pat}: món {id} không có hay không phải trang bị"));
                continue;
            };
            if matches!(
                eq.slot,
                EquipSlot::Pet | EquipSlot::Wing | EquipSlot::Costume
            ) {
                out.push(format!("{pat}: món {id} là thú cưng, cánh hay cải trang"));
            }
            if eq.level > p.min_level {
                out.push(format!(
                    "{pat}: món {id} cấp mặc {} cao hơn min_level",
                    eq.level
                ));
            }
        }
        for gender in [0, 1] {
            if !p.items.iter().any(|&id| fits_gender(cat, id, gender)) {
                out.push(format!("{pat}: không có món nào cho giới tính {gender}"));
            }
        }
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = HashSet::new();
    for o in &cat.opens {
        if !seen.insert(o.item) {
            out.push(format!("open {}: khai hai lần", o.item));
        }
        def_problems(cat, o, out);
    }
}

/// Một quà hiếm để so % ra với `world.toml`: món là hộp mở được (trứng, rương), Đá cấp ≥ `RARE_STONE`, hay trang bị Sử
/// Thi.
#[derive(Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord)]
enum Rare {
    Item(u32),
    EpicGear,
}

/// Đá từ cấp này là quà hiếm.
const RARE_STONE: u8 = 5;
/// % ra của một quà hiếm tăng quá bấy nhiêu lần so với mặc định thì cảnh báo.
const RARE_JUMP: f64 = 3.0;

fn rare_shares(cat: &Catalog, o: &OpenDef) -> std::collections::BTreeMap<Rare, f64> {
    let total = o.total_weight() as f64;
    let mut out = std::collections::BTreeMap::new();
    if total == 0.0 {
        return out;
    }
    for g in &o.gifts {
        let key = match (g.item, &g.gear) {
            (Some(id), _)
                if cat.opens.iter().any(|x| x.item == id)
                    || cat.item(id).is_some_and(|i| i.stone >= RARE_STONE) =>
            {
                Rare::Item(id)
            }
            (None, Some(gear)) if gear.quality == Quality::Epic.id() => Rare::EpicGear,
            _ => continue,
        };
        *out.entry(key).or_insert(0.0) += g.weight as f64 * 100.0 / total;
    }
    out
}

/// Giá trị một đơn vị quà tính bằng Xu: Xu tính thẳng, Kim theo Đổi Kim (`xu / kim`); món theo giá cửa
/// hàng mua lại (`sell`), không có thì giá rẻ nhất ở cửa hàng NPC (Kim đổi ra Xu như trên). `None`: món chưa có giá
/// nào (đá, nguyên liệu, trứng…), kỳ vọng không tính được món đó.
pub fn unit_value(cat: &Catalog, item: u32) -> Option<f64> {
    match Currency::of_item(item) {
        Some(Currency::Kim) => Some(kim_value(cat)),
        Some(_) => Some(1.0),
        None => {
            let sell = cat.item(item).map_or(0, |i| i.sell);
            if sell > 0 {
                return Some(sell as f64);
            }
            // Cửa hàng trả bằng vật phẩm (Lôi Đài) không có giá Xu.
            cat.shops
                .iter()
                .filter(|s| s.pay_item == 0)
                .flat_map(|s| s.rows.iter().map(move |r| (s, r)))
                .filter(|(_, r)| r.item == item && r.price > 0)
                .map(
                    |(s, r)| match Currency::from_u8(r.currency.unwrap_or(s.currency)) {
                        Some(Currency::Kim) => r.price as f64 * kim_value(cat),
                        _ => r.price as f64,
                    },
                )
                .filter(|v| *v > 0.0)
                .min_by(|a, b| a.total_cmp(b))
        }
    }
}

fn kim_value(cat: &Catalog) -> f64 {
    let e = &cat.kim_exchange;
    if e.kim > 0 {
        e.xu as f64 / e.kim as f64
    } else {
        0.0
    }
}

/// Kỳ vọng mỗi lần mở, tính bằng Xu: Σ % ra × số lượng trung bình × giá một đơn vị (`unit_value`). Quà trang bị tính
/// theo giá trung bình của các món mẫu trong bảng của cấp `level` của hộp (chưa tính +, phẩm chất). `true` là ước: có
/// quà trang bị, hay có món chưa có giá (tính 0, nên kỳ vọng thật cao hơn). Hộp chọn món (`pick`): người chơi luôn lấy
/// quà đáng giá nhất, nên là giá trị của quà đó chứ không phải trung bình.
pub fn expected_value(cat: &Catalog, o: &OpenDef) -> (f64, bool) {
    let total = o.total_weight() as f64;
    if total == 0.0 {
        return (0.0, false);
    }
    let mut ev = 0.0;
    let mut rough = false;
    let mut value = |id: u32| {
        unit_value(cat, id).unwrap_or_else(|| {
            rough = true;
            0.0
        })
    };
    if o.pick {
        // Hộp chọn món chỉ có quà item (`pick_problems`).
        let best = o
            .gifts
            .iter()
            .filter_map(|g| g.item.map(|id| (g.min + g.max) as f64 / 2.0 * value(id)))
            .fold(0.0, f64::max);
        return (best, rough);
    }
    for g in &o.gifts {
        let share = g.weight as f64 / total;
        match (g.item, &g.gear) {
            (Some(id), _) => ev += share * (g.min + g.max) as f64 / 2.0 * value(id),
            (None, Some(gear)) => {
                if let Some(p) = gear.pool(o.level.max(1)).or(gear.pools.first()) {
                    if !p.items.is_empty() {
                        let sum: f64 = p.items.iter().map(|&id| value(id)).sum();
                        ev += share * sum / p.items.len() as f64;
                    }
                }
            }
            (None, None) => {}
        }
    }
    let gear = o.gifts.iter().any(|g| g.gear.is_some());
    (ev, rough || gear)
}

/// Cảnh báo (không chặn) cho bản sửa `[[open]]`, chỉ xét hộp khác `world.toml`:
/// - % ra của một quà hiếm (hộp mở được, Đá cấp ≥ 5, trang bị Sử Thi) tăng quá 3 lần so với mặc định, hay quà hiếm mới;
/// - kỳ vọng mỗi lần mở (`expected_value`; hộp chọn món: quà đáng giá nhất) cao hơn phí. Hộp chọn món không xét % ra.
pub fn warnings(next: &Catalog, default: &Catalog) -> Vec<String> {
    table_warnings(next, &next.opens, default, &default.opens)
}

/// Như [`warnings`] cho các hộp `boxes` của `next`, so với `olds` của `default` (cả hộp của sự kiện).
pub(crate) fn table_warnings(
    next: &Catalog,
    boxes: &[OpenDef],
    default: &Catalog,
    olds: &[OpenDef],
) -> Vec<String> {
    let mut out = Vec::new();
    for o in boxes {
        let old = olds.iter().find(|d| d.item == o.item);
        if old == Some(o) {
            continue;
        }
        let at = format!("{} ({})", next.item_name(o.item), o.item);
        let before = old.map(|d| rare_shares(default, d)).unwrap_or_default();
        // Hộp chọn món không bốc ngẫu nhiên: % ra không có nghĩa, chỉ xét quà đáng giá nhất với phí (bên dưới).
        let shares = if o.pick {
            Default::default()
        } else {
            rare_shares(next, o)
        };
        for (key, pct) in shares {
            let name = match key {
                Rare::Item(id) => next.item_name(id),
                Rare::EpicGear => "trang bị Sử Thi".to_string(),
            };
            match before.get(&key) {
                Some(&was) if pct > was * RARE_JUMP => out.push(format!(
                    "{at}: % ra của {name} {pct:.2}% gấp {:.1} lần mặc định {was:.2}%",
                    pct / was
                )),
                Some(_) => {}
                None => out.push(format!(
                    "{at}: quà hiếm {name} ra {pct:.2}%, mặc định không có"
                )),
            }
        }
        let fee = match o.currency() {
            Currency::Kim => o.fee as f64 * kim_value(next),
            _ => o.fee as f64,
        };
        let (ev, rough) = expected_value(next, o);
        if o.fee > 0 && ev > fee {
            let what = if o.pick {
                "quà đáng giá nhất người chơi chọn được"
            } else {
                "kỳ vọng mỗi lần mở"
            };
            out.push(format!(
                "{at}: {what} {}{ev:.0} Xu (theo giá mua lại hay giá cửa hàng) cao hơn phí {fee:.0} Xu",
                if rough { "ước " } else { "" },
            ));
        }
    }
    out
}

/// Bảng mặc định ([`defaults`]) dùng được với dữ liệu `cat`: bỏ bảng có món, quà hay trang bị không có trong dữ liệu.
pub fn usable_defaults(cat: &Catalog) -> Vec<OpenDef> {
    defaults()
        .into_iter()
        .filter(|o| {
            let mut p = Vec::new();
            def_problems(cat, o, &mut p);
            p.is_empty()
        })
        .collect()
}

pub(crate) fn def_problems(cat: &Catalog, o: &OpenDef, out: &mut Vec<String>) {
    let at = format!("open {}", o.item);
    if cat.item(o.item).is_none() {
        out.push(format!("{at}: vật phẩm không có"));
    }
    if Currency::from_u8(o.currency).is_none() {
        out.push(format!(
            "{at}: currency {} phải là {}",
            o.currency,
            Currency::CODES
        ));
    }
    if o.fee > FEE_MAX {
        out.push(format!("{at}: phí quá {FEE_MAX}"));
    }
    if o.level > LEVEL_MAX {
        out.push(format!("{at}: level quá {LEVEL_MAX}"));
    }
    if o.gifts.is_empty() || o.gifts.len() > GIFTS_MAX || o.total_weight() == 0 {
        out.push(format!("{at}: cần 1–{GIFTS_MAX} phần quà, tổng weight > 0"));
    }
    if o.choose && !matches!(o.gifts.as_slice(), [g] if g.gear.is_some()) {
        out.push(format!("{at}: hộp chọn loại đồ cần đúng một phần quà gear"));
    }
    if o.pick {
        pick_problems(&at, o, out);
    }
    for (i, g) in o.gifts.iter().enumerate() {
        if g.weight == 0 {
            out.push(format!("{at}: phần quà {} cần weight > 0", i + 1));
        }
        if g.lock_rate.is_some_and(|l| l > LOCK_SCALE) {
            out.push(format!("{at}: phần quà {} lock_rate 0–{LOCK_SCALE}", i + 1));
        }
        if g.lock_rate.is_some() && g.item.and_then(Currency::of_item).is_some() {
            out.push(format!(
                "{at}: phần quà {} là tiền (vào ví), bỏ lock_rate",
                i + 1
            ));
        }
        if g.days > DAYS_MAX {
            out.push(format!("{at}: phần quà {} days 0–{DAYS_MAX}", i + 1));
        }
        if g.days > 0 && !g.item.is_some_and(|id| crate::costume::can_expire(cat, id)) {
            out.push(format!(
                "{at}: phần quà {} không phải cải trang, bỏ days",
                i + 1
            ));
        }
        match (g.item, &g.gear) {
            (Some(item), None) => {
                // Món: tối đa một chồng (quà vào đúng một ô); tiền: tới `MONEY_MAX`.
                let most = if Currency::of_item(item).is_some() {
                    MONEY_MAX
                } else if cat.item(item).is_some() {
                    QTY_MAX.min(cat.stack(item) as u32)
                } else {
                    out.push(format!("{at}: quà {item} không có"));
                    continue;
                };
                if g.min == 0 || g.min > g.max || g.max > most {
                    out.push(format!("{at}: quà {item} cần 1 ≤ min ≤ max ≤ {most}"));
                }
            }
            (None, Some(gear)) => {
                if g.min != 1 || g.max != 1 {
                    out.push(format!("{at}: quà gear luôn 1 món, bỏ min, max"));
                }
                gear_problems(cat, &at, o, gear, out);
            }
            _ => out.push(format!("{at}: mỗi phần quà cần đúng một trong item, gear")),
        }
    }
}

/// Hộp chọn món: không cùng lúc chọn loại đồ, tới [`PICK_MAX`] quà, quà nào cũng là món (không tiền, không `gear`), không lặp.
fn pick_problems(at: &str, o: &OpenDef, out: &mut Vec<String>) {
    if o.choose {
        out.push(format!("{at}: chọn món và chọn loại đồ không bật cùng lúc"));
    }
    if o.gifts.len() > PICK_MAX {
        out.push(format!("{at}: hộp chọn món tối đa {PICK_MAX} quà"));
    }
    let mut seen = HashSet::new();
    for (i, g) in o.gifts.iter().enumerate() {
        match g.item {
            Some(id) if Currency::of_item(id).is_some() => out.push(format!(
                "{at}: hộp chọn món không cho tiền (phần quà {})",
                i + 1
            )),
            Some(id) if !seen.insert(id) => out.push(format!("{at}: hộp chọn món lặp quà {id}")),
            Some(_) => {}
            None => out.push(format!(
                "{at}: hộp chọn món chỉ có quà item (phần quà {})",
                i + 1
            )),
        }
    }
}

/// Bảng mặc định trong code: dùng khi `world.toml` không khai `[[open]]` nào (bỏ bảng có món không có trong dữ liệu).
/// Cùng các hộp, cùng thứ tự với `[[open]]` của `data/world.toml`; từ 12/12 world.toml theo admin production nên 10003,
/// 10004, 5, 17, 744, 745 có số của chủ game (test `the_builtin_world_uses_the_code_tables`). Trứng Gà, Linh Điểu đo; trứng
/// khác, Bình Huyết Linh, các rương suy luận 04/12 (docs/rules/open.md#bảng-suy-luận).
pub fn defaults() -> Vec<OpenDef> {
    let item = OpenGift::item;
    let gear = |plus: u8, pools: Vec<(u16, Vec<u32>)>| OpenGift {
        weight: 1,
        item: None,
        min: 1,
        max: 1,
        gear: Some(GearGift {
            plus,
            quality: rare(),
            pools: pools
                .into_iter()
                .map(|(min_level, items)| GearPool { min_level, items })
                .collect(),
        }),
        lock_rate: None,
        days: 0,
    };
    // Ba bộ cải trang ngang nhau cho mỗi cặp (phần, số ngày dùng; 0 là vĩnh viễn).
    let costumes = |terms: &[(u32, u16)]| {
        terms
            .iter()
            .flat_map(|&(weight, days)| {
                [799, 800, 801].map(|id| item(weight, id, 1, 1).for_days(days))
            })
            .collect()
    };
    let def = |item: u32, fee: u64, currency: u8, level: u16, gifts: Vec<OpenGift>| OpenDef {
        item,
        fee,
        currency,
        level,
        choose: false,
        pick: false,
        gifts,
    };
    let chooser = |item: u32, level: u16, plus: u8, items: Vec<u32>| OpenDef {
        choose: true,
        ..def(item, 0, 0, level, vec![gear(plus, vec![(level, items)])])
    };
    let picker = |id: u32, items: &[u32]| OpenDef {
        pick: true,
        ..def(
            id,
            0,
            0,
            0,
            items.iter().map(|&i| item(1, i, 1, 1)).collect(),
        )
    };
    vec![
        // Trứng Gà
        def(
            10003,
            500,
            0,
            0,
            vec![
                item(634, 40, 250, 400), // Xu
                item(166, 10002, 1, 1),  // Búa Sửa Chữa
                item(59, 10001, 1, 1),   // Kim Đan Dược
                item(51, 0, 1, 1),       // Hoàn Linh Dược
                item(46, 413, 1, 1),     // Đá cấp 3
                item(20, 9, 1, 1),       // Kim Thạch
                item(9, 10, 1, 1),       // Huyết Thạch
                item(8, 21, 1, 1),       // Băng Tâm
                item(7, 10004, 1, 1),    // Trứng Linh Điểu
            ],
        ),
        // Trứng Linh Điểu
        def(
            10004,
            2000,
            0,
            0,
            vec![
                item(562, 40, 1302, 2195), // Xu
                item(107, 10002, 4, 4),    // Búa Sửa Chữa
                item(83, 10002, 3, 3),     // Búa Sửa Chữa
                item(66, 0, 2, 2),         // Hoàn Linh Dược
                item(50, 0, 3, 3),         // Hoàn Linh Dược
                item(33, 414, 1, 1),       // Đá cấp 4
                item(33, 10001, 3, 3),     // Kim Đan Dược
                item(33, 10001, 2, 2),     // Kim Đan Dược
                item(17, 9, 2, 2),         // Kim Thạch
                item(8, 9, 1, 1),          // Kim Thạch
                item(8, 21, 1, 1),         // Băng Tâm
            ],
        ),
        // Trứng Thần Ưng
        def(
            5,
            5000,
            0,
            0,
            vec![
                item(620, 416, 1, 2),   // Đá cấp 6
                item(100, 10002, 5, 6), // Búa Sửa Chữa
                item(80, 0, 3, 4),      // Hoàn Linh Dược
                item(80, 10001, 3, 4),  // Kim Đan Dược
                item(55, 9, 2, 3),      // Kim Thạch
                item(30, 10, 1, 2),     // Huyết Thạch
                item(20, 21, 1, 2),     // Băng Tâm
                item(15, 417, 1, 1),    // Đá cấp 7
            ],
        ),
        // Trứng Phượng Hoàng
        def(
            6,
            15000,
            0,
            0,
            vec![
                item(550, 416, 2, 5),   // Đá cấp 6
                item(180, 417, 1, 1),   // Đá cấp 7
                item(70, 10002, 8, 10), // Búa Sửa Chữa
                item(50, 0, 5, 6),      // Hoàn Linh Dược
                item(50, 10001, 5, 6),  // Kim Đan Dược
                item(40, 9, 3, 5),      // Kim Thạch
                item(30, 10, 2, 3),     // Huyết Thạch
                item(20, 21, 3, 4),     // Băng Tâm
                item(10, 418, 1, 1),    // Đá cấp 8
            ],
        ),
        // Trứng Thần Long
        def(
            12,
            35000,
            0,
            0,
            vec![
                item(550, 417, 2, 3), // Đá cấp 7
                item(150, 416, 4, 6), // Đá cấp 6
                item(80, 9, 5, 8),    // Kim Thạch
                item(60, 10, 3, 5),   // Huyết Thạch
                item(60, 21, 4, 6),   // Băng Tâm
                item(40, 13, 1, 1),   // Lông Vũ
                item(40, 14, 1, 1),   // Vuốt Quỷ
                item(20, 418, 1, 1),  // Đá cấp 8
            ],
        ),
        // Bình Huyết Linh (Đầy)
        def(
            17,
            0,
            0,
            0,
            vec![
                item(40, 9, 15, 30),  // Kim Thạch
                item(40, 10, 15, 30), // Huyết Thạch
                item(10, 13, 1, 1),   // Lông Vũ
                item(10, 14, 1, 1),   // Vuốt Quỷ
            ],
        ),
        // Rương nguyên liệu hiếm
        def(
            642,
            0,
            0,
            0,
            vec![
                item(50, 13, 1, 1), // Lông Vũ
                item(50, 14, 1, 1), // Vuốt Quỷ
            ],
        ),
        // Rương Đá Nâng Cấp
        def(
            730,
            0,
            0,
            0,
            vec![
                item(70, 416, 1, 1), // Đá cấp 6
                item(25, 417, 1, 1), // Đá cấp 7
                item(5, 418, 1, 1),  // Đá cấp 8
            ],
        ),
        // Lam Thiết Bảo Rương
        def(
            720,
            0,
            0,
            51,
            vec![gear(
                12,
                vec![
                    (
                        51,
                        vec![
                            60, 63, 69, 72, 75, 78, 111, 114, 120, 123, 127, 130, 175, 178, 179,
                            187, 188, 226, 227, 229, 238, 239, 277, 278, 283, 286, 287, 299, 302,
                            548, 555, 560, 565, 574, 581, 354, 357, 363, 366, 369, 372, 682, 683,
                            684, 685, 686, 687, 688, 689, 690, 691, 706, 707, 708, 709, 710, 711,
                        ],
                    ),
                    (
                        101,
                        vec![
                            84, 87, 90, 93, 138, 141, 144, 183, 186, 189, 192, 240, 243, 282, 288,
                            294, 297, 300, 303, 381, 384, 387, 390, 692, 693, 694, 695, 697, 698,
                            712, 713, 714, 715,
                        ],
                    ),
                ],
            )],
        ),
        // Tử Kim Bảo Rương
        def(
            721,
            0,
            0,
            101,
            vec![gear(
                14,
                vec![(
                    101,
                    vec![
                        84, 87, 90, 93, 138, 141, 144, 183, 186, 189, 192, 240, 243, 282, 288, 294,
                        297, 300, 303, 381, 384, 387, 390, 692, 693, 694, 695, 697, 698, 712, 713,
                        714, 715,
                    ],
                )],
            )],
        ),
        // Xích Long Bảo Rương
        def(
            722,
            0,
            0,
            101,
            vec![gear(
                16,
                vec![(
                    101,
                    vec![
                        84, 87, 90, 93, 138, 141, 144, 183, 186, 189, 192, 240, 243, 282, 288, 294,
                        297, 300, 303, 381, 384, 387, 390, 692, 693, 694, 695, 697, 698, 712, 713,
                        714, 715,
                    ],
                )],
            )],
        ),
        // Rương Thú Cưng, Rương Thần Thú (project đặt 11/12): mặc định Thú cưng Slime 100%, admin đổi ở Mở hộp
        def(744, 0, 0, 0, vec![item(1, 423, 1, 1)]),
        def(745, 0, 0, 0, vec![item(1, 423, 1, 1)]),
        // Rương Phi Vũ (Cánh Tiên / Cánh Quỷ), Rương Thiên Dực (Phượng Hoàng / Thanh Long / Tinh Hà), project đặt 11/12
        def(746, 0, 0, 0, vec![item(1, 393, 1, 1), item(1, 396, 1, 1)]),
        def(
            747,
            0,
            0,
            0,
            vec![item(1, 734, 1, 1), item(1, 735, 1, 1), item(1, 736, 1, 1)],
        ),
        // Rương Cải Trang, Rương Thiên Diện (project đặt 16/12): ba bộ ngang nhau. Thường 60% dùng 7 ngày, 30% 30 ngày,
        // 10% vĩnh viễn; quý luôn vĩnh viễn
        def(802, 0, 0, 0, costumes(&[(6, 7), (3, 30), (1, 0)])),
        def(803, 0, 0, 0, costumes(&[(1, 0)])),
        // Ngân Phượng, Hoàng Kim, Huyền Lôi, Thiên Long Bảo Rương (project đặt 18/12): đồ cấp 151 +17 … +20
        def(825, 0, 0, 151, vec![gear(17, vec![(151, gear_151())])]),
        def(826, 0, 0, 151, vec![gear(18, vec![(151, gear_151())])]),
        def(827, 0, 0, 151, vec![gear(19, vec![(151, gear_151())])]),
        def(828, 0, 0, 151, vec![gear(20, vec![(151, gear_151())])]),
        // Hộp Như Ý (project đặt): người chơi chọn loại đồ. +14, +16 đồ cấp 101; +18, +20 đồ cấp 151
        chooser(837, 101, 14, gear_101()),
        chooser(838, 101, 16, gear_101()),
        chooser(839, 151, 18, gear_151()),
        chooser(840, 151, 20, gear_151()),
        // Hộp Như Ý Thú Cưng, Thần Thú, Phi Vũ, Thiên Dực (project đặt 27/12): người chơi chọn đúng con, đúng cánh
        picker(915, &[423, 424, 425]),
        picker(916, &[627, 630, 733, 798, 833, 834, 835, 836]),
        picker(917, &[393, 396]),
        picker(918, &[734, 735, 736, 841, 842]),
    ]
}

/// Đủ 4 bộ cấp 101 của hai giới tính (không nhẫn Luyện Ngục 408), theo ô.
fn gear_101() -> Vec<u32> {
    vec![
        84, 87, 90, 93, 135, 138, 141, 144, // nón
        183, 186, 189, 192, 234, 237, 240, 243, // áo
        282, 288, 294, 297, 300, 303, // vũ khí
        381, 384, 387, 390, // nhẫn
        692, 693, 694, 695, 696, 697, 698, 699, // giày
        712, 713, 714, 715, // dây chuyền
    ]
}

/// 6 vũ khí và 48 món 6 bộ cấp 151 (không nhẫn Luyện Ngục 748/749).
fn gear_151() -> Vec<u32> {
    (738..=743).chain(750..=797).collect()
}
