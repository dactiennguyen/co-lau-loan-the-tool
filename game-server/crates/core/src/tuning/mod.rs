//! Bản sửa của quản trị viên cho một mục của `world.toml` (docs/rules/admin.md#cấu-hình): đồ rơi theo nhóm cấp quái,
//! đồ rơi riêng từng quái, tỉ lệ phẩm chất đồ rơi, cửa hàng, Đổi Lượng, boss bản đồ. `world.toml` là mặc định; một bản sửa thay
//! **cả mục**, không trộn từng ô. Kiểm bằng `Catalog::problems` như lúc khởi động.

use std::collections::BTreeMap;

mod export;
pub use export::{export, section, toml_of};

use serde_json::Value;

use crate::boss::MapBossDef;
use crate::data::{Catalog, Drop};
use crate::gear::QualityBand;
use crate::ground::DropBand;
use crate::shops::{ExchangeRules, ShopDef};

pub const DROP_BANDS: &str = "drop_bands";
pub const MOB_DROPS: &str = "mob_drops";
pub const DROP_QUALITY: &str = "drop_quality";
pub const SHOPS: &str = "shops";
pub const LUONG_EXCHANGE: &str = "luong_exchange";
pub const MAP_BOSSES: &str = "map_bosses";

/// Các mục sửa được, theo thứ tự áp dụng lúc khởi động.
pub const KEYS: [&str; 6] = [
    DROP_BANDS,
    MOB_DROPS,
    DROP_QUALITY,
    SHOPS,
    LUONG_EXCHANGE,
    MAP_BOSSES,
];

/// Đồ rơi thêm theo mã quái; quái không có trong bảng giữ `drops` của `world.toml`.
pub type MobDrops = BTreeMap<u32, Vec<Drop>>;

/// Một bản sửa đã đọc.
#[derive(Debug, Clone, PartialEq)]
pub enum Patch {
    DropBands(Vec<DropBand>),
    MobDrops(MobDrops),
    DropQuality(Vec<QualityBand>),
    Shops(Vec<ShopDef>),
    LuongExchange(ExchangeRules),
    MapBosses(Vec<MapBossDef>),
}

pub fn is_key(key: &str) -> bool {
    KEYS.contains(&key)
}

impl Patch {
    /// Đọc JSON của mục `key` (cùng dạng `GET` trả); sai kiểu thì câu báo có tên trường.
    pub fn from_json(key: &str, value: &Value) -> Result<Self, String> {
        fn read<T: serde::de::DeserializeOwned>(v: &Value) -> Result<T, String> {
            serde_json::from_value(v.clone()).map_err(|e| format!("Sai dạng: {e}"))
        }
        Ok(match key {
            DROP_BANDS => Self::DropBands(read(value)?),
            MOB_DROPS => {
                // JSON chỉ có khoá chữ: `{"7": [...]}`.
                let raw: BTreeMap<String, Vec<Drop>> = read(value)?;
                let mut out = MobDrops::new();
                for (k, v) in raw {
                    let id = k
                        .trim()
                        .parse::<u32>()
                        .map_err(|_| format!("Mã quái sai: {k}"))?;
                    out.insert(id, v);
                }
                Self::MobDrops(out)
            }
            DROP_QUALITY => Self::DropQuality(read(value)?),
            SHOPS => Self::Shops(read(value)?),
            LUONG_EXCHANGE => Self::LuongExchange(read(value)?),
            MAP_BOSSES => Self::MapBosses(read(value)?),
            _ => return Err(format!("Không có mục cấu hình {key}")),
        })
    }

    pub fn key(&self) -> &'static str {
        match self {
            Self::DropBands(_) => DROP_BANDS,
            Self::MobDrops(_) => MOB_DROPS,
            Self::DropQuality(_) => DROP_QUALITY,
            Self::Shops(_) => SHOPS,
            Self::LuongExchange(_) => LUONG_EXCHANGE,
            Self::MapBosses(_) => MAP_BOSSES,
        }
    }

    pub fn to_json(&self) -> Value {
        let v = match self {
            Self::DropBands(b) => serde_json::to_value(b),
            Self::MobDrops(m) => serde_json::to_value(m),
            Self::DropQuality(q) => serde_json::to_value(q),
            Self::Shops(s) => serde_json::to_value(s),
            Self::LuongExchange(e) => serde_json::to_value(e),
            Self::MapBosses(b) => serde_json::to_value(b),
        };
        v.unwrap_or(Value::Null)
    }

    /// Thay mục này của `cat`. `default` là `world.toml` (quái không có trong `mob_drops` lấy lại `drops` gốc).
    /// Lỗi khi bản sửa nhắc tới quái không có; phần còn lại kiểm bằng `Catalog::problems` sau khi thay.
    pub fn apply(&self, cat: &mut Catalog, default: &Catalog) -> Result<(), Vec<String>> {
        match self {
            Self::DropBands(b) => cat.drop_bands = b.clone(),
            Self::MobDrops(m) => {
                let unknown: Vec<String> = m
                    .keys()
                    .filter(|id| cat.mob(**id).is_none())
                    .map(|id| format!("mob_drops: quái {id} không có"))
                    .collect();
                if !unknown.is_empty() {
                    return Err(unknown);
                }
                for mob in &mut cat.mobs {
                    mob.drops = match m.get(&mob.id) {
                        Some(d) => d.clone(),
                        None => default
                            .mob(mob.id)
                            .map(|d| d.drops.clone())
                            .unwrap_or_default(),
                    };
                }
            }
            Self::DropQuality(q) => cat.gear.drop_quality = q.clone(),
            Self::Shops(s) => cat.shops = s.clone(),
            Self::LuongExchange(e) => cat.luong_exchange = e.clone(),
            Self::MapBosses(b) => cat.map_bosses = b.clone(),
        }
        Ok(())
    }

    /// Mục `key` như đang có trong `cat`. `mob_drops` chỉ gồm các quái có đồ rơi khác `default`.
    pub fn current(key: &str, cat: &Catalog, default: &Catalog) -> Option<Self> {
        Some(match key {
            DROP_BANDS => Self::DropBands(cat.drop_bands.clone()),
            MOB_DROPS => Self::MobDrops(
                cat.mobs
                    .iter()
                    .filter(|m| default.mob(m.id).is_none_or(|d| d.drops != m.drops))
                    .map(|m| (m.id, m.drops.clone()))
                    .collect(),
            ),
            DROP_QUALITY => Self::DropQuality(cat.gear.drop_quality.clone()),
            SHOPS => Self::Shops(cat.shops.clone()),
            LUONG_EXCHANGE => Self::LuongExchange(cat.luong_exchange.clone()),
            MAP_BOSSES => Self::MapBosses(cat.map_bosses.clone()),
            _ => return None,
        })
    }
}

/// `cat` thay mục của `patch`, đã kiểm. Lỗi là danh sách câu báo (không đổi gì).
pub fn patched(cat: &Catalog, default: &Catalog, patch: &Patch) -> Result<Catalog, Vec<String>> {
    let mut next = cat.clone();
    patch.apply(&mut next, default)?;
    let problems = next.problems();
    if problems.is_empty() {
        Ok(next)
    } else {
        Err(problems)
    }
}

/// `cat` với mục `key` về như `default`.
pub fn reset(cat: &Catalog, default: &Catalog, key: &str) -> Option<Catalog> {
    let patch = Patch::current(key, default, default)?;
    let mut next = cat.clone();
    patch.apply(&mut next, default).ok()?;
    Some(next)
}

/// Cảnh báo (không chặn) cho bản sửa mục `key`, chỉ xét các dòng cửa hàng khác `world.toml`:
/// - giá dưới 50% hay trên 200% giá mặc định của cùng ô;
/// - bán bằng Xu khóa rẻ hơn mức thấp nhất của `world.toml` so với giá Xu của chính món đó (game gốc vốn bán bằng Xu
///   khóa rẻ hơn Xu một chút, nên so với tỉ lệ thấp nhất có sẵn).
pub fn warnings(key: &str, next: &Catalog, default: &Catalog) -> Vec<String> {
    use crate::shops::ShopRowDef;
    use crate::wallet::Currency;
    if key != SHOPS {
        return Vec::new();
    }
    let currency = |s: &ShopDef, r: &ShopRowDef| r.currency.unwrap_or(s.currency);
    let min_price = |cat: &Catalog, item: u32, c: Currency| {
        cat.shops
            .iter()
            .flat_map(|o| o.rows.iter().map(move |x| (o, x)))
            .filter(|(o, x)| x.item == item && currency(o, x) == c as u8)
            .map(|(_, x)| x.price)
            .min()
    };
    // Tỉ lệ Xu khóa / Xu thấp nhất trong world.toml.
    let floor = default
        .shops
        .iter()
        .flat_map(|o| o.rows.iter().map(move |x| (o, x)))
        .filter(|(o, x)| currency(o, x) == Currency::XuKhoa as u8)
        .filter_map(|(_, x)| {
            min_price(default, x.item, Currency::Xu).map(|xu| x.price as f64 / xu as f64)
        })
        .fold(f64::INFINITY, f64::min);
    let mut out = Vec::new();
    for s in &next.shops {
        let old_shop = default.shops.iter().find(|d| d.id == s.id);
        for r in &s.rows {
            let old =
                old_shop.and_then(|d| d.rows.iter().find(|x| x.slot == r.slot).map(|x| (d, x)));
            if old.is_some_and(|(d, x)| x == r && currency(d, x) == currency(s, r)) {
                continue;
            }
            let at = format!(
                "{} (cửa hàng {}), ô {} {}",
                s.name,
                s.id,
                r.slot,
                next.item_name(r.item)
            );
            if let Some((_, x)) =
                old.filter(|(d, x)| x.item == r.item && currency(d, x) == currency(s, r))
            {
                if r.price * 2 < x.price || r.price > x.price * 2 {
                    let pct = (r.price as f64 / x.price as f64 * 100.0).round();
                    out.push(format!(
                        "{at}: giá {} bằng {pct}% giá mặc định {}",
                        r.price, x.price
                    ));
                }
            }
            if currency(s, r) == Currency::XuKhoa as u8 && floor.is_finite() {
                if let Some(xu) = min_price(next, r.item, Currency::Xu) {
                    if (r.price as f64) < xu as f64 * floor {
                        out.push(format!(
                            "{at}: giá Xu khóa {} rẻ hơn mức thấp nhất của world.toml ({:.0}% giá Xu {})",
                            r.price,
                            floor * 100.0,
                            xu
                        ));
                    }
                }
            }
        }
    }
    out
}

/// Một chỗ khác giữa hai bản: `path` như `shops[id=3].rows[slot=2].price`.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
pub struct Change {
    pub path: String,
    /// `None` là dòng mới thêm.
    pub before: Option<Value>,
    /// `None` là dòng bị bỏ.
    pub after: Option<Value>,
}

/// Các ô khác nhau giữa hai JSON cùng dạng. Mảng các object có `id`, `slot`, `spawn`, `level` hay `min_level` thì so theo
/// trường đó (thêm, bớt một dòng không làm các dòng sau thành "đổi"); mảng khác so theo vị trí.
pub fn diff(before: &Value, after: &Value) -> Vec<Change> {
    let (mut a, mut b) = (BTreeMap::new(), BTreeMap::new());
    flatten("", before, &mut a);
    flatten("", after, &mut b);
    let mut out = Vec::new();
    for (path, va) in &a {
        match b.get(path) {
            Some(vb) if vb == va => {}
            vb => out.push(Change {
                path: path.clone(),
                before: Some(va.clone()),
                after: vb.cloned(),
            }),
        }
    }
    for (path, vb) in &b {
        if !a.contains_key(path) {
            out.push(Change {
                path: path.clone(),
                before: None,
                after: Some(vb.clone()),
            });
        }
    }
    out.sort_by(|x, y| x.path.cmp(&y.path));
    out
}

const ID_FIELDS: [&str; 5] = ["id", "slot", "spawn", "level", "min_level"];

fn flatten(prefix: &str, v: &Value, out: &mut BTreeMap<String, Value>) {
    let join = |k: &str| {
        if prefix.is_empty() {
            k.to_string()
        } else {
            format!("{prefix}.{k}")
        }
    };
    match v {
        Value::Object(m) => {
            for (k, x) in m {
                flatten(&join(k), x, out);
            }
        }
        Value::Array(items) if items.iter().all(|x| !x.is_object() && !x.is_array()) => {
            // Mảng số (danh sách món, trọng số): một ô.
            out.insert(prefix.to_string(), v.clone());
        }
        Value::Array(items) => {
            let field = ID_FIELDS.into_iter().find(|f| {
                let keys: Vec<&Value> = items.iter().filter_map(|x| x.get(*f)).collect();
                keys.len() == items.len() && {
                    let mut seen: Vec<String> = keys.iter().map(|k| k.to_string()).collect();
                    seen.sort();
                    seen.dedup();
                    seen.len() == items.len()
                }
            });
            for (i, x) in items.iter().enumerate() {
                let tag = match field.and_then(|f| x.get(f).map(|k| (f, k))) {
                    Some((f, k)) => format!("{prefix}[{f}={k}]"),
                    None => format!("{prefix}[{i}]"),
                };
                flatten(&tag, x, out);
            }
        }
        _ => {
            out.insert(prefix.to_string(), v.clone());
        }
    }
}

#[cfg(test)]
mod tests;
