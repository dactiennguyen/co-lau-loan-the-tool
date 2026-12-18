//! Bảng `[ground]` và `[[drop_band]]` của `data/world.toml`. Luật: docs/rules/drops.md#cấu-hình

use std::borrow::Cow;
use std::collections::BTreeMap;

use crate::common::Quality;
use serde::{Deserialize, Serialize};

use crate::data::{Catalog, EquipSlot, MobDef};
use crate::wallet::Currency;

/// `[ground]`, sửa lúc chạy qua khoá cấu hình `ground` (docs/rules/admin.md#đồ-rơi-trên-đất). `Ground` đọc bản đang chạy
/// mỗi lần dùng (`Ground::set_rules`), trừ `xu_khoa_percent`: chỉ là mức gốc lúc server chưa có cấu hình sự kiện, sửa ở
/// trang Sự kiện (`tuning::pinned`).
#[derive(Debug, Clone, Copy, PartialEq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct GroundRules {
    pub protect_secs: u32,
    pub expire_secs: u32,
    /// Để giữ bộ nhớ; đủ thì món cũ nhất bị bỏ.
    pub max_per_map: u32,
    pub spacing: u16,
    /// Sự kiện Xu khóa: mỗi đống Xu khóa của quái nhân `xu_khoa_percent`% (game gốc 200 cho cả server từ 22/11 09:02).
    pub xu_khoa_percent: u32,
}

impl Default for GroundRules {
    fn default() -> Self {
        Self {
            protect_secs: 16,
            expire_secs: 600,
            max_per_map: 200,
            spacing: 32,
            xu_khoa_percent: 100,
        }
    }
}

/// `quality` chỉ áp cho trang bị. Món bốc đều trong `items`, hay (khi có `gear_level`) trong mọi trang bị thường của cấp
/// đó (`gear_of_level`, docs/rules/drops.md#trang-bị-theo-cấp); dùng một trong hai.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct DropRoll {
    pub chance: f64,
    /// Rỗng khi dòng dùng `gear_level`. Luôn ghi ra (cả khi rỗng) để JSON của dòng cũ giữ y như trước.
    #[serde(default)]
    pub items: Vec<u32>,
    /// Trang bị thường cấp này, tự theo bảng vật phẩm: thêm trang bị cấp đó vào world.toml là món đó tự vào dòng. Không có
    /// thì không ghi ra: JSON, TOML và dấu mặc định của dòng cũ giữ y như trước khi có trường.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub gear_level: Option<u16>,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
    #[serde(default = "one_u8")]
    pub quality: u8,
    /// Phần 0..1 số lần dòng này ra mà món không khóa giao dịch; 0 là luôn khóa. Tiền trong `items` luôn bỏ qua
    /// (docs/rules/drops.md#không-khóa).
    #[serde(default, skip_serializing_if = "is_zero")]
    pub unlocked: f64,
}

/// Để `serde` bỏ trường `unlocked` bằng 0 khi ghi: JSON, TOML và dấu mặc định của bản sửa giữ y như trước khi có trường.
pub(crate) fn is_zero(v: &f64) -> bool {
    *v == 0.0
}

/// `unlocked` của một dòng rơi: trong 0..1, và khác 0 chỉ khi dòng ra được món không phải tiền (`money`: chỉ có tiền).
pub(crate) fn check_unlocked(out: &mut Vec<String>, at: &str, unlocked: f64, money: bool) {
    if !(0.0..=1.0).contains(&unlocked) {
        out.push(format!("{at}: unlocked {unlocked} ngoài 0..1"));
    } else if unlocked > 0.0 && money {
        out.push(format!(
            "{at}: tiền không có khóa hay không khóa, unlocked phải là 0"
        ));
    }
}

impl DropRoll {
    /// Món bốc đều của dòng: `items`, hay trang bị thường cấp `gear_level` lấy từ bảng tính sẵn của catalog
    /// (`Catalog::refresh_gear_pools`, không tính lại mỗi lần bốc). Bảng chưa có cấp đó thì tính ngay.
    pub fn pool<'a>(&'a self, cat: &'a Catalog) -> Cow<'a, [u32]> {
        pool_of(cat, &self.items, self.gear_level, None)
    }
}

/// Món bốc đều: `items`, trang bị thường cấp `gear_level`, hay các món của nhóm vật phẩm `item_group` (không có nhóm đó
/// thì rỗng). Dùng một trong ba.
fn pool_of<'a>(
    cat: &'a Catalog,
    items: &'a [u32],
    gear_level: Option<u16>,
    item_group: Option<&str>,
) -> Cow<'a, [u32]> {
    if let Some(key) = item_group {
        return match cat.item_groups.iter().find(|g| g.key == key) {
            Some(g) => Cow::Borrowed(&g.items),
            None => Cow::Borrowed(&[]),
        };
    }
    match gear_level {
        None => Cow::Borrowed(items),
        Some(l) => match cat.gear_pools.get(&l) {
            Some(v) => Cow::Borrowed(v),
            None => Cow::Owned(gear_of_level(cat, l)),
        },
    }
}

/// `[[item_group]]`: nhóm vật phẩm đặt tên (Nguyên liệu Bậc 1, Trứng thú…), để một nhóm trong rương rơi trỏ tới
/// (`ChestGroup::item_group`): sửa danh sách ở đây là mọi rương trỏ tới nhóm đổi theo (docs/rules/drops.md#nhóm-vật-phẩm).
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ItemGroup {
    /// Mã nhóm, không trùng (`nguyen_lieu_1`).
    pub key: String,
    pub name: String,
    /// Món bốc đều; mã lặp lại là món đó nhiều phần hơn.
    pub items: Vec<u32>,
}

/// Một món của nhóm trong rương có phần và số lượng riêng (`ChestGroup::entries`).
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ChestEntry {
    pub item: u32,
    /// Phần của món trong nhóm, ≥ 0 (so với tổng phần các món, không cần cộng thành 100).
    pub weight: f64,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
    /// Phần món ra không khóa, như `DropRoll::unlocked` (tiền: 0, chọn Xu hay Xu khóa bằng mã món).
    #[serde(default, skip_serializing_if = "is_zero")]
    pub unlocked: f64,
}

/// Một nhóm trong rương (docs/rules/drops.md#rương-rơi): rương ra thì bốc đúng một nhóm theo `weight` (so với tổng
/// `weight` các nhóm của rương), rồi một món trong nhóm như một dòng `DropRoll`. Món: `items`, `gear_level`,
/// `item_group` (bốc đều, số lượng `min..=max` của nhóm) hay `entries` (bốc theo phần của từng món, số lượng riêng từng
/// món), dùng một trong bốn.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ChestGroup {
    /// Tên hiện ở trang quản trị ("Đá", "Thuốc"); không ảnh hưởng cách bốc.
    #[serde(default, skip_serializing_if = "String::is_empty")]
    pub name: String,
    /// Phần của nhóm trong rương, ≥ 0 (không cần cộng thành 100).
    pub weight: f64,
    #[serde(default)]
    pub items: Vec<u32>,
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub gear_level: Option<u16>,
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub item_group: Option<String>,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
    #[serde(default = "one_u8")]
    pub quality: u8,
    /// Phần (trọng số) của Thường, Hiếm, Quý, Sử Thi khi nhóm ra trang bị (docs/rules/drops.md#phẩm-chất-riêng-của-nhóm):
    /// có thì thay `[[gear.drop_quality]]` của cấp quái và `quality`. Không có (mặc định): như trước, không ghi ra.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub qualities: Option<[u32; 4]>,
    /// Như `DropRoll::unlocked`.
    #[serde(default, skip_serializing_if = "is_zero")]
    pub unlocked: f64,
    /// Món có phần, số lượng và phần không khóa riêng; có thì không dùng `items`, `gear_level`, `item_group`, `min`,
    /// `max`, `unlocked` của nhóm. Rỗng thì
    /// không ghi ra: JSON, TOML và dấu mặc định của nhóm cũ giữ y như trước khi có trường.
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub entries: Vec<ChestEntry>,
}

impl ChestGroup {
    /// Mọi món nhóm có thể ra (để biết nhóm chỉ ra tiền, chỉ ra đá…); `entries` thì mỗi món một lần.
    pub fn pool<'a>(&'a self, cat: &'a Catalog) -> Cow<'a, [u32]> {
        if !self.entries.is_empty() {
            return Cow::Owned(self.entries.iter().map(|e| e.item).collect());
        }
        pool_of(
            cat,
            &self.items,
            self.gear_level,
            self.item_group.as_deref(),
        )
    }

    /// Từng khả năng của nhóm và phần (cộng thành 1) của nó: `entries` theo phần, còn lại mỗi mã trong `pool` một
    /// phần bằng nhau với `min..=max`, `unlocked` của nhóm. Rỗng khi nhóm không ra được gì.
    pub fn outcomes(&self, cat: &Catalog) -> Vec<ChestOutcome> {
        if self.entries.is_empty() {
            let pool = self.pool(cat);
            let n = pool.len() as f64;
            return pool
                .iter()
                .map(|&item| ChestOutcome {
                    item,
                    min: self.min,
                    max: self.max,
                    unlocked: self.unlocked,
                    share: 1.0 / n,
                })
                .collect();
        }
        let total: f64 = self.entries.iter().map(|e| e.weight.max(0.0)).sum();
        if total <= 0.0 {
            return Vec::new();
        }
        self.entries
            .iter()
            .filter(|e| e.weight > 0.0)
            .map(|e| ChestOutcome {
                item: e.item,
                min: e.min,
                max: e.max,
                unlocked: e.unlocked,
                share: e.weight / total,
            })
            .collect()
    }
}

/// Một khả năng của nhóm trong rương (`ChestGroup::outcomes`).
#[derive(Debug, Clone, Copy, PartialEq)]
pub struct ChestOutcome {
    pub item: u32,
    pub min: u32,
    pub max: u32,
    pub unlocked: f64,
    /// Phần trong nhóm, các khả năng cộng thành 1.
    pub share: f64,
}

/// Một rương của nhóm cấp: mỗi trận thắng bốc `chance` (sau % sự kiện, % Luyện Ngục) một lần; ra thì rơi đúng một món
/// từ một nhóm `groups`. Các rương bốc độc lập, nên một trận rơi tối đa bằng số rương.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct DropChest {
    /// Tên hiện ở trang quản trị ("Rương đồ", "Rương tiền").
    #[serde(default, skip_serializing_if = "String::is_empty")]
    pub name: String,
    pub chance: f64,
    pub groups: Vec<ChestGroup>,
}

impl DropChest {
    /// Tổng phần các nhóm (bỏ phần âm).
    pub fn total_weight(&self) -> f64 {
        self.groups.iter().map(|g| g.weight.max(0.0)).sum()
    }
}

/// Ô mặc của trang bị rơi từ quái theo cấp: cánh và thú cưng không rơi theo bảng này.
const DROP_SLOTS: [EquipSlot; 6] = [
    EquipSlot::Hat,
    EquipSlot::Armor,
    EquipSlot::Weapon,
    EquipSlot::Ring,
    EquipSlot::Shoes,
    EquipSlot::Necklace,
];

/// Trang bị thường cấp `level`, mã tăng dần: món có `equip` cấp đó, ô nón/áo/vũ khí/nhẫn/giày/dây chuyền, bốc được chỉ số
/// (`gear::rollable`: không phải món chỉ số cố định như nhẫn Luyện Ngục, có dòng loại và bậc trong `[gear]`). Cùng luật với
/// `gearOfLevel` của trang quản trị (`admin/src/lib/dropGroups.ts`).
pub fn gear_of_level(cat: &Catalog, level: u16) -> Vec<u32> {
    let mut out: Vec<u32> = cat
        .items
        .iter()
        .filter(|i| {
            i.equip
                .as_ref()
                .is_some_and(|e| e.level == level && DROP_SLOTS.contains(&e.slot))
                && crate::gear::rollable(cat, i.id)
        })
        .map(|i| i.id)
        .collect();
    out.sort_unstable();
    out
}

/// Trang bị thường theo cấp, cho mọi cấp có ít nhất một món (`Catalog::gear_pools`).
pub(crate) fn gear_pools(cat: &Catalog) -> BTreeMap<u16, Vec<u32>> {
    let mut out: BTreeMap<u16, Vec<u32>> = BTreeMap::new();
    for i in &cat.items {
        let Some(e) = &i.equip else { continue };
        if DROP_SLOTS.contains(&e.slot) && crate::gear::rollable(cat, i.id) {
            out.entry(e.level).or_default().push(i.id);
        }
    }
    for v in out.values_mut() {
        v.sort_unstable();
    }
    out
}

fn one() -> u32 {
    1
}

fn one_u8() -> u8 {
    1
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct DropBand {
    pub min_level: u16,
    pub max_level: u16,
    /// Kiểu cũ: mỗi dòng bốc độc lập. Rỗng khi nhóm dùng `chests`. Luôn ghi ra để JSON của nhóm cũ giữ y như trước.
    #[serde(default)]
    pub rolls: Vec<DropRoll>,
    /// Kiểu rương (docs/rules/drops.md#rương-rơi): có rương thì không dùng `rolls`. Rỗng thì không ghi ra: JSON, TOML và
    /// dấu mặc định của nhóm cũ giữ y như trước khi có trường.
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub chests: Vec<DropChest>,
}

impl DropBand {
    /// Nhóm không bốc được gì (không dòng, không rương).
    pub fn is_empty(&self) -> bool {
        self.rolls.is_empty() && self.chests.is_empty()
    }
}

pub fn band(cat: &Catalog, level: u16) -> Option<&DropBand> {
    band_in(&cat.drop_bands, level)
}

fn band_in(bands: &[DropBand], level: u16) -> Option<&DropBand> {
    bands
        .iter()
        .find(|b| (b.min_level..=b.max_level).contains(&level))
}

/// Bậc rơi theo cấp của quái `mob`: quái Luyện Ngục chỉ dùng bảng riêng `[[luyen_nguc.drop_bands]]` (cấp không nằm trong
/// bậc nào thì không bốc), quái ngoài theo `[[drop_band]]` (docs/rules/luyen-nguc.md#bảng-rơi-riêng).
pub fn band_of<'a>(cat: &'a Catalog, mob: &MobDef) -> Option<&'a DropBand> {
    if crate::luyen_nguc::floor_mob(cat, mob.id) {
        band_in(&cat.luyen_nguc.drop_bands, mob.level)
    } else {
        band(cat, mob.level)
    }
}

const MONEY_MAX: u32 = 1_000_000;
const QTY_MAX: u32 = 999;
const ROLLS_MAX: usize = 20;
const CHESTS_MAX: usize = 5;
const ENTRIES_MAX: usize = 100;

/// Phần chọn món của một dòng rơi hay một nhóm trong rương, để kiểm chung.
struct Pick<'a> {
    items: &'a [u32],
    gear_level: Option<u16>,
    item_group: Option<&'a str>,
    min: u32,
    max: u32,
    quality: u8,
    unlocked: f64,
}

/// Kiểm món, số lượng, phẩm chất, phần không khóa của một dòng rơi hay một nhóm trong rương.
fn check_pick(cat: &Catalog, at: &str, p: Pick, out: &mut Vec<String>) {
    if !Quality::is_valid_id(p.quality) {
        out.push(format!("{at}: phẩm chất {} ngoài 0..=3", p.quality));
    }
    if let (Some(level), false) = (p.gear_level, p.items.is_empty()) {
        out.push(format!(
            "{at}: items và gear_level không dùng cùng lúc (gear_level {level})"
        ));
    }
    if p.item_group.is_some() && (!p.items.is_empty() || p.gear_level.is_some()) {
        out.push(format!(
            "{at}: item_group không dùng cùng items hay gear_level"
        ));
    }
    if let Some(key) = p.item_group {
        match cat.item_groups.iter().find(|g| g.key == key) {
            None => out.push(format!("{at}: không có nhóm vật phẩm {key}")),
            Some(g) => {
                let money = g.items.iter().all(|&i| Currency::of_item(i).is_some());
                check_unlocked(out, at, p.unlocked, money);
                let most = if money { MONEY_MAX } else { QTY_MAX };
                if p.min == 0 || p.min > p.max || p.max > most {
                    out.push(format!("{at}: nhóm {key} cần 1 ≤ min ≤ max ≤ {most}"));
                }
            }
        }
        return;
    }
    if let Some(level) = p.gear_level {
        // Trang bị theo cấp: cấp phải có trang bị thường (tính lại, không dùng bảng tính sẵn).
        if gear_of_level(cat, level).is_empty() {
            out.push(format!(
                "{at}: gear_level {level}: không có trang bị thường nào cấp {level}"
            ));
        }
        check_unlocked(out, at, p.unlocked, false);
        if p.min == 0 || p.min > p.max || p.max > QTY_MAX {
            out.push(format!(
                "{at}: trang bị cấp {level} cần 1 ≤ min ≤ max ≤ {QTY_MAX}"
            ));
        }
        return;
    }
    if p.items.is_empty() {
        out.push(format!("{at}: lần bốc không có món nào (items)"));
    }
    let money = p.items.iter().all(|&i| Currency::of_item(i).is_some());
    check_unlocked(out, at, p.unlocked, money && !p.items.is_empty());
    for &id in p.items {
        let most = if Currency::of_item(id).is_some() {
            MONEY_MAX
        } else if cat.item(id).is_some() {
            QTY_MAX
        } else {
            out.push(format!("{at}: vật phẩm {id} không có"));
            continue;
        };
        if p.min == 0 || p.min > p.max || p.max > most {
            out.push(format!("{at}: vật phẩm {id} cần 1 ≤ min ≤ max ≤ {most}"));
        }
    }
}

/// Kiểm nhóm trong rương dùng `entries`: không kèm `items`, `gear_level`, `item_group`; tối đa `ENTRIES_MAX` món, mỗi
/// món một lần; phần
/// ≥ 0, tổng > 0; món phải có, số lượng như dòng; phẩm chất và `unlocked` như dòng.
fn check_entries(cat: &Catalog, at: &str, g: &ChestGroup, out: &mut Vec<String>) {
    if !g.items.is_empty() || g.gear_level.is_some() || g.item_group.is_some() {
        out.push(format!(
            "{at}: entries không dùng cùng items, gear_level hay item_group"
        ));
    }
    if g.entries.len() > ENTRIES_MAX {
        out.push(format!("{at}: nhóm quá {ENTRIES_MAX} món"));
    }
    if !Quality::is_valid_id(g.quality) {
        out.push(format!("{at}: phẩm chất {} ngoài 0..=3", g.quality));
    }
    if g.entries
        .iter()
        .any(|e| !e.weight.is_finite() || e.weight < 0.0)
    {
        out.push(format!("{at}: weight của món phải ≥ 0"));
    } else if g.entries.iter().map(|e| e.weight).sum::<f64>() <= 0.0 {
        out.push(format!("{at}: tổng weight các món phải > 0"));
    }
    if g.unlocked != 0.0 {
        out.push(format!("{at}: nhóm có entries thì đặt unlocked ở từng món"));
    }
    let mut seen = std::collections::HashSet::new();
    if g.entries.iter().any(|e| !seen.insert(e.item)) {
        out.push(format!("{at}: một món chỉ ghi một lần trong entries"));
    }
    for e in &g.entries {
        check_unlocked(out, at, e.unlocked, Currency::of_item(e.item).is_some());
        let most = if Currency::of_item(e.item).is_some() {
            MONEY_MAX
        } else if cat.item(e.item).is_some() {
            QTY_MAX
        } else {
            out.push(format!("{at}: vật phẩm {} không có", e.item));
            continue;
        };
        if e.min == 0 || e.min > e.max || e.max > most {
            out.push(format!(
                "{at}: vật phẩm {} cần 1 ≤ min ≤ max ≤ {most}",
                e.item
            ));
        }
    }
}

/// Mã nhóm vật phẩm dài tối đa (chữ thường không dấu, số, `_`).
pub const ITEM_GROUP_KEY_MAX: usize = 40;
/// Số nhóm vật phẩm tối đa.
pub const ITEM_GROUPS_MAX: usize = 200;
/// Số món (kể cả mã lặp lại) tối đa trong một nhóm vật phẩm.
pub const ITEM_GROUP_ITEMS_MAX: usize = 100;

/// Mọi chỗ trỏ tới nhóm vật phẩm: mã nhóm → các chỗ (`drop_band 21–30 rương 1`, `luyen_nguc.drop_bands …`), theo thứ tự
/// bảng. Gồm bảng rơi theo cấp chung và bảng riêng của Luyện Ngục (đang chạy, đã lấy bảng world.toml khi bản sửa để trống).
pub fn item_group_uses(cat: &Catalog) -> BTreeMap<String, Vec<String>> {
    let mut out: BTreeMap<String, Vec<String>> = BTreeMap::new();
    for (name, list) in [
        ("drop_band", &cat.drop_bands),
        ("luyen_nguc.drop_bands", &cat.luyen_nguc.drop_bands),
    ] {
        for b in list {
            for (ci, c) in b.chests.iter().enumerate() {
                for g in &c.groups {
                    if let Some(key) = &g.item_group {
                        let at = format!("{name} {}–{} rương {}", b.min_level, b.max_level, ci + 1);
                        let places = out.entry(key.clone()).or_default();
                        if !places.contains(&at) {
                            places.push(at);
                        }
                    }
                }
            }
        }
    }
    out
}

/// Kiểm `[[item_group]]`: mã không trùng, không rỗng, chỉ chữ thường không dấu, số, `_` (tối đa `ITEM_GROUP_KEY_MAX`); tên
/// không rỗng; có 1–`ITEM_GROUP_ITEMS_MAX` món, món phải có; tối đa `ITEM_GROUPS_MAX` nhóm.
pub(crate) fn item_groups_problems(cat: &Catalog, out: &mut Vec<String>) {
    if cat.item_groups.len() > ITEM_GROUPS_MAX {
        out.push(format!("item_group: tối đa {ITEM_GROUPS_MAX} nhóm"));
    }
    let mut seen = std::collections::HashSet::new();
    for g in &cat.item_groups {
        let at = format!("item_group {}", g.key);
        if g.key.is_empty() || !seen.insert(g.key.as_str()) {
            out.push(format!("{at}: mã nhóm rỗng hay trùng"));
        }
        if g.key.len() > ITEM_GROUP_KEY_MAX
            || !g
                .key
                .bytes()
                .all(|b| b.is_ascii_lowercase() || b.is_ascii_digit() || b == b'_')
        {
            out.push(format!(
                "{at}: mã chỉ gồm chữ thường không dấu, số, dấu _ (tối đa {ITEM_GROUP_KEY_MAX} ký tự)"
            ));
        }
        if g.name.trim().is_empty() {
            out.push(format!("{at}: tên nhóm rỗng"));
        }
        crate::data::long(out, &at, "tên", &g.name, crate::data::NAME_MAX);
        if g.items.is_empty() {
            out.push(format!("{at}: không có món nào"));
        }
        if g.items.len() > ITEM_GROUP_ITEMS_MAX {
            out.push(format!("{at}: tối đa {ITEM_GROUP_ITEMS_MAX} món"));
        }
        for &id in &g.items {
            if Currency::of_item(id).is_none() && cat.item(id).is_none() {
                out.push(format!("{at}: vật phẩm {id} không có"));
            }
        }
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let g = &cat.ground;
    if !(1..=86_400).contains(&g.expire_secs) || g.protect_secs > g.expire_secs {
        out.push(
            "ground: expire_secs phải từ 1 tới 86400, protect_secs không quá expire_secs".into(),
        );
    }
    if !(1..=1000).contains(&g.max_per_map) || g.spacing > 1000 {
        out.push("ground: max_per_map phải từ 1 tới 1000, spacing tối đa 1000".into());
    }
    item_groups_problems(cat, out);
    bands_problems(cat, &cat.drop_bands, "drop_band", out);
    if !(1..=1_000).contains(&cat.ground.xu_khoa_percent) {
        out.push("ground: xu_khoa_percent cần 1–1000".into());
    }
}

/// Kiểm một bảng rơi theo cấp; `name` là tên bảng trong câu báo lỗi (`drop_band`, `luyen_nguc.drop_bands`).
pub(crate) fn bands_problems(cat: &Catalog, list: &[DropBand], name: &str, out: &mut Vec<String>) {
    let mut bands: Vec<&DropBand> = list.iter().collect();
    bands.sort_by_key(|b| b.min_level);
    for w in bands.windows(2) {
        if w[1].min_level <= w[0].max_level {
            out.push(format!(
                "{name} {}–{} chồng lên {}–{}",
                w[1].min_level, w[1].max_level, w[0].min_level, w[0].max_level
            ));
        }
    }
    for b in list {
        let at = format!("{name} {}–{}", b.min_level, b.max_level);
        if b.min_level == 0 || b.min_level > b.max_level {
            out.push(format!("{at}: cần 1 ≤ min_level ≤ max_level"));
        }
        if b.rolls.len() > ROLLS_MAX {
            out.push(format!("{at}: quá {ROLLS_MAX} lần bốc"));
        }
        if !b.rolls.is_empty() && !b.chests.is_empty() {
            out.push(format!("{at}: rolls và chests không dùng cùng lúc"));
        }
        for r in &b.rolls {
            if !(0.0..=1.0).contains(&r.chance) {
                out.push(format!("{at}: chance {} ngoài 0..1", r.chance));
            }
            check_pick(
                cat,
                &at,
                Pick {
                    items: &r.items,
                    gear_level: r.gear_level,
                    item_group: None,
                    min: r.min,
                    max: r.max,
                    quality: r.quality,
                    unlocked: r.unlocked,
                },
                out,
            );
        }
        if b.chests.len() > CHESTS_MAX {
            out.push(format!("{at}: quá {CHESTS_MAX} rương"));
        }
        for (ci, c) in b.chests.iter().enumerate() {
            let at = format!("{at} rương {}", ci + 1);
            if !(0.0..=1.0).contains(&c.chance) {
                out.push(format!("{at}: chance {} ngoài 0..1", c.chance));
            }
            if c.groups.is_empty() || c.groups.len() > ROLLS_MAX {
                out.push(format!("{at}: cần 1–{ROLLS_MAX} nhóm"));
            }
            if c.groups
                .iter()
                .any(|g| !g.weight.is_finite() || g.weight < 0.0)
            {
                out.push(format!("{at}: weight của nhóm phải ≥ 0"));
            } else if !c.groups.is_empty() && c.total_weight() <= 0.0 {
                out.push(format!("{at}: tổng weight các nhóm phải > 0"));
            }
            for g in &c.groups {
                if g.qualities
                    .is_some_and(|w| w.iter().map(|&x| x as u64).sum::<u64>() == 0)
                {
                    out.push(format!("{at}: qualities cần tổng phần > 0"));
                }
                if !g.entries.is_empty() {
                    check_entries(cat, &at, g, out);
                    continue;
                }
                check_pick(
                    cat,
                    &at,
                    Pick {
                        items: &g.items,
                        gear_level: g.gear_level,
                        item_group: g.item_group.as_deref(),
                        min: g.min,
                        max: g.max,
                        quality: g.quality,
                        unlocked: g.unlocked,
                    },
                    out,
                );
            }
        }
    }
}
