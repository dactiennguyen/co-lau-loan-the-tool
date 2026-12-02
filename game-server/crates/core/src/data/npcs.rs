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
    /// Góc trên-trái ô của NPC như bản ghi `s2c/11` của game gốc (ô 32 × 32). Chỗ chân là [`NpcDef::feet`].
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
    /// Góc trên-trái ô của cổng như bản ghi `s2c/11` (ô 32 × 32). Chỗ chân là [`PortalDef::feet`]. `to_x`, `to_y` là
    /// chỗ chân của nhân vật sau khi qua cổng.
    pub x: u16,
    pub y: u16,
    pub to_map: u16,
    pub to_x: u16,
    pub to_y: u16,
    /// 0 là không cần.
    #[serde(default)]
    pub min_level: u16,
}

/// Chỗ chân của một ô từ góc trên-trái: giữa đáy ô. Game gốc đặt NPC theo bản ghi `s2c/11` (góc ô, rộng = cao = 32)
/// sao cho chân ở `(x + 16, y + 32)` (docs/app/map-entities.md). Gói Map gửi chỗ chân, client đặt hình theo chân; khoảng
/// cách nói chuyện và qua cổng cũng đo từ chân nhân vật tới chân NPC, chân cổng.
pub fn cell_feet(x: u16, y: u16) -> (u16, u16) {
    (x.saturating_add(TILE / 2), y.saturating_add(TILE))
}

impl NpcDef {
    pub fn feet(&self) -> (u16, u16) {
        cell_feet(self.x, self.y)
    }

    /// Chỗ `(x, y)` (chân nhân vật) có trong `range` quanh chân NPC không.
    pub fn reaches(&self, x: u16, y: u16, range: u32) -> bool {
        let (fx, fy) = self.feet();
        near(x, y, fx, fy, range)
    }
}

impl PortalDef {
    pub fn feet(&self) -> (u16, u16) {
        cell_feet(self.x, self.y)
    }

    /// Chỗ `(x, y)` (chân nhân vật) có trong `range` quanh chân cổng không.
    pub fn reaches(&self, x: u16, y: u16, range: u32) -> bool {
        let (fx, fy) = self.feet();
        near(x, y, fx, fy, range)
    }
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
