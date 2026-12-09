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
        match self.gear_level {
            None => Cow::Borrowed(&self.items),
            Some(l) => match cat.gear_pools.get(&l) {
                Some(v) => Cow::Borrowed(v),
                None => Cow::Owned(gear_of_level(cat, l)),
            },
        }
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
    pub rolls: Vec<DropRoll>,
}

pub fn band(cat: &Catalog, level: u16) -> Option<&DropBand> {
    band_in(&cat.drop_bands, level)
}

fn band_in(bands: &[DropBand], level: u16) -> Option<&DropBand> {
    bands
        .iter()
        .find(|b| (b.min_level..=b.max_level).contains(&level))
}

/// Bậc rơi theo cấp của quái `mob`: quái Luyện Ngục dùng bảng riêng `[[luyen_nguc.drop_bands]]` khi bảng đó có ít nhất
/// một bậc (cấp không nằm trong bậc nào thì không bốc), còn lại theo `[[drop_band]]`
/// (docs/rules/luyen-nguc.md#bảng-rơi-riêng).
pub fn band_of<'a>(cat: &'a Catalog, mob: &MobDef) -> Option<&'a DropBand> {
    if crate::luyen_nguc::own_bands(cat, mob.id) {
        band_in(&cat.luyen_nguc.drop_bands, mob.level)
    } else {
        band(cat, mob.level)
    }
}

const MONEY_MAX: u32 = 1_000_000;
const QTY_MAX: u32 = 999;
const ROLLS_MAX: usize = 20;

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
        for r in &b.rolls {
            if !(0.0..=1.0).contains(&r.chance) {
                out.push(format!("{at}: chance {} ngoài 0..1", r.chance));
            }
            if let Some(level) = r.gear_level {
                // Trang bị theo cấp: không kèm `items`; cấp phải có trang bị thường (tính lại, không dùng bảng tính sẵn).
                if !r.items.is_empty() {
                    out.push(format!(
                        "{at}: items và gear_level không dùng cùng lúc (gear_level {level})"
                    ));
                }
                if gear_of_level(cat, level).is_empty() {
                    out.push(format!(
                        "{at}: gear_level {level}: không có trang bị thường nào cấp {level}"
                    ));
                }
                check_unlocked(out, &at, r.unlocked, false);
                if !Quality::is_valid_id(r.quality) {
                    out.push(format!("{at}: phẩm chất {} ngoài 0..=3", r.quality));
                }
                if r.min == 0 || r.min > r.max || r.max > QTY_MAX {
                    out.push(format!(
                        "{at}: trang bị cấp {level} cần 1 ≤ min ≤ max ≤ {QTY_MAX}"
                    ));
                }
                continue;
            }
            if r.items.is_empty() {
                out.push(format!("{at}: lần bốc không có món nào (items)"));
            }
            let money = r.items.iter().all(|&i| Currency::of_item(i).is_some());
            check_unlocked(out, &at, r.unlocked, money && !r.items.is_empty());
            if !Quality::is_valid_id(r.quality) {
                out.push(format!("{at}: phẩm chất {} ngoài 0..=3", r.quality));
            }
            for &id in &r.items {
                let most = if Currency::of_item(id).is_some() {
                    MONEY_MAX
                } else if cat.item(id).is_some() {
                    QTY_MAX
                } else {
                    out.push(format!("{at}: vật phẩm {id} không có"));
                    continue;
                };
                if r.min == 0 || r.min > r.max || r.max > most {
                    out.push(format!("{at}: vật phẩm {id} cần 1 ≤ min ≤ max ≤ {most}"));
                }
            }
        }
    }
}
