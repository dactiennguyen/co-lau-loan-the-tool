//! Bản đồ, NPC, cổng và chỗ xuất hiện của nhân vật mới.

use serde::{Deserialize, Serialize};

use super::*;

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct MapDef {
    pub id: u16,
    pub name: String,
    /// Toạ độ hợp lệ là `0..width`, `0..height`.
    pub width: u16,
    pub height: u16,
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct NpcDef {
    pub id: u32,
    pub name: String,
    pub map: u16,
    pub x: u16,
    pub y: u16,
    /// Có thì NPC là cửa hàng, cũng mua lại đồ của người chơi.
    #[serde(default)]
    pub shop: Vec<u32>,
}

#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct PortalDef {
    pub id: u32,
    pub name: String,
    pub map: u16,
    pub x: u16,
    pub y: u16,
    pub to_map: u16,
    pub to_x: u16,
    pub to_y: u16,
    /// 0 là không cần.
    #[serde(default)]
    pub min_level: u16,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Start {
    pub map: u16,
    pub x: u16,
    pub y: u16,
}

pub(crate) fn check_map_names(cat: &Catalog, out: &mut Vec<String>) {
    for m in &cat.maps {
        if m.width < TILE || m.height < TILE {
            out.push(format!("bản đồ {}: nhỏ hơn một ô ({TILE} × {TILE})", m.id));
        }
        long(out, &format!("bản đồ {}", m.id), "tên", &m.name, NAME_MAX);
    }
    for n in &cat.npcs {
        long(out, &format!("NPC {}", n.id), "tên", &n.name, NAME_MAX);
    }
    for p in &cat.portals {
        long(out, &format!("cổng {}", p.id), "tên", &p.name, NAME_MAX);
    }
}

pub(crate) fn check_places(cat: &Catalog, out: &mut Vec<String>) {
    let max_level = cat.max_level();
    let s = cat.start;
    place(cat, out, "start", s.map, s.x, s.y);
    for n in &cat.npcs {
        place(cat, out, &format!("NPC {}", n.id), n.map, n.x, n.y);
    }
    for p in &cat.portals {
        let at = format!("cổng {}", p.id);
        place(cat, out, &at, p.map, p.x, p.y);
        place(
            cat,
            out,
            &format!("{at}, chỗ đến"),
            p.to_map,
            p.to_x,
            p.to_y,
        );
        if p.min_level > max_level {
            out.push(format!("{at}: min_level {} quá cấp tối đa", p.min_level));
        }
    }
}
