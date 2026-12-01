//! "Xuất TOML" (docs/rules/admin.md#xuất-toml): các mục đang khác `world.toml` in thành TOML để chép vào repo khi muốn
//! giữ lâu dài. Mỗi mục thay **cả mục** cùng tên trong `world.toml`; `mob_drops` in dòng `drops = [...]` cho từng
//! `[[mob]]` cần sửa.

use serde::Serialize;

use super::{Patch, KEYS, MOB_DROPS};
use crate::data::Catalog;

/// Tên mục trong `world.toml` của mỗi `key`.
pub fn section(key: &str) -> &'static str {
    match key {
        super::DROP_BANDS => "[[drop_band]]",
        super::MOB_DROPS => "drops của [[mob]]",
        super::DROP_QUALITY => "[[gear.drop_quality]]",
        super::SHOPS => "[[shop]]",
        super::LUONG_EXCHANGE => "[luong_exchange]",
        super::MAP_BOSSES => "[[map_boss]]",
        _ => "",
    }
}

fn table<T: Serialize>(name: &str, v: &T) -> Result<String, String> {
    let mut m = toml::Table::new();
    m.insert(
        name.into(),
        toml::Value::try_from(v).map_err(|e| e.to_string())?,
    );
    toml::to_string(&m).map_err(|e| e.to_string())
}

/// TOML của một mục như đang có trong `cat`.
pub fn toml_of(key: &str, cat: &Catalog, default: &Catalog) -> Result<String, String> {
    let Some(p) = Patch::current(key, cat, default) else {
        return Err(format!("Không có mục cấu hình {key}"));
    };
    match &p {
        Patch::DropBands(b) => table("drop_band", b),
        Patch::DropQuality(q) => {
            let mut gear = toml::Table::new();
            gear.insert(
                "drop_quality".into(),
                toml::Value::try_from(q).map_err(|e| e.to_string())?,
            );
            table("gear", &gear)
        }
        Patch::Shops(s) => table("shop", s),
        Patch::LuongExchange(e) => table("luong_exchange", e),
        Patch::MapBosses(b) => table("map_boss", b),
        Patch::MobDrops(m) => {
            let mut out = String::new();
            for (id, drops) in m {
                let name = cat.mob(*id).map_or("", |x| x.name.as_str());
                let v = toml::Value::try_from(drops).map_err(|e| e.to_string())?;
                out.push_str(&format!("# [[mob]] id = {id} ({name})\ndrops = {v}\n\n"));
            }
            Ok(out)
        }
    }
}

/// Mọi mục đang khác `world.toml`, kèm chú thích mục nào thay mục nào. Không có thì một dòng chú thích.
pub fn export(cat: &Catalog, default: &Catalog) -> Result<String, String> {
    let mut out = String::new();
    for key in KEYS {
        let (Some(a), Some(b)) = (
            Patch::current(key, cat, default),
            Patch::current(key, default, default),
        ) else {
            continue;
        };
        if a == b {
            continue;
        }
        let body = toml_of(key, cat, default)?;
        if key == MOB_DROPS && body.is_empty() {
            continue;
        }
        out.push_str(&format!(
            "# ===== {key}: thay {} trong world.toml =====\n{body}\n",
            section(key)
        ));
    }
    if out.is_empty() {
        out.push_str("# Không có mục nào khác world.toml.\n");
    }
    Ok(out)
}
