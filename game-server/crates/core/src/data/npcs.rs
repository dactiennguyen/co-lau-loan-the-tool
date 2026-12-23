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
    /// Lời của hộp thoại khi NPC không có việc nhiệm vụ (như `s2c/57` của game gốc). Mặc định "Xin chào".
    #[serde(default = "greeting")]
    pub text: String,
    /// Các nút của hộp thoại (`docs/rules/npc-menu.md`). Rỗng thì một nút OK.
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub menu: Vec<MenuRow>,
}

/// Một nút trong hộp thoại NPC. Có `menu` thì bấm vào mở menu con trong cùng hộp thoại; không có thì là việc của NPC
/// (cửa hàng, cửa sổ Pháp sư…).
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct MenuRow {
    /// Chữ trên nút; `\n` xuống dòng ("Nón Nam\n[Xu]").
    pub label: String,
    /// Lời của menu con; bỏ trống thì giữ lời của menu cha.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub text: Option<String>,
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub menu: Vec<MenuRow>,
}

/// Lời mặc định của NPC (game gốc: mọi NPC không có việc gì nói "Xin chào" với một nút OK).
pub const GREETING: &str = "Xin chào";

fn greeting() -> String {
    GREETING.to_string()
}

/// Số nút tối đa của một menu (mã dòng là `u8`).
pub const MENU_ROWS_MAX: usize = 20;
/// Số tầng menu con tối đa.
pub const MENU_DEPTH_MAX: usize = 4;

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
    /// Chỉ dùng với `kind = "map"` (mặc định); hai loại kia bỏ trống.
    #[serde(default)]
    pub to_map: u16,
    #[serde(default)]
    pub to_x: u16,
    #[serde(default)]
    pub to_y: u16,
    /// 0 là không cần. Cổng vào bản đồ có trên Bản đồ thế giới thì phải bằng `level` của dòng đó ([`WorldMapDef`]).
    #[serde(default)]
    pub min_level: u16,
    #[serde(default, skip_serializing_if = "PortalKind::is_map")]
    pub kind: PortalKind,
    /// Hình của cổng trên bản đồ, gửi trong gói Map (byte loại `jn.a` của bản ghi `s2c/11` game gốc).
    #[serde(default, skip_serializing_if = "PortalLook::is_sign")]
    pub look: PortalLook,
}

/// Hình của cổng (docs/app/events/06-map-mobs.md#qua-cổng): game gốc dựng `sqfu` (biển) cho loại 0, `sqii` (vòng xoáy 9206) cho
/// loại 1. Vòng xoáy không vào bằng phím hướng, chỉ bằng nút Vào.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(rename_all = "snake_case")]
pub enum PortalLook {
    /// Biển chỉ đường ở mép bản đồ (loại 0).
    #[default]
    Sign,
    /// Vòng xoáy đặt đúng ô cổng, tên vàng phía trên (loại 1): năm cổng ở M15, cổng ra của Luyện Ngục và Hang Bạch Hổ.
    Vortex,
}

impl PortalLook {
    pub fn is_sign(&self) -> bool {
        *self == PortalLook::Sign
    }

    /// Byte loại trong gói Map.
    pub fn code(self) -> u8 {
        match self {
            PortalLook::Sign => 0,
            PortalLook::Vortex => 1,
        }
    }
}

/// Loại cổng (docs/app/map-travel.md, game gốc MT1 03/12/2026).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(rename_all = "snake_case")]
pub enum PortalKind {
    /// Dẫn tới `to_map`; server kiểm cấp (`min_level`), nhiệm vụ và map chưa mở của bản đồ đến ([`WorldMapDef`]).
    #[default]
    Map,
    /// Biển "Bản đồ", "Trở Về", "Sơn Vi" (game gốc: cổng dẫn tới `"M99"`, server trả `s2c/13 ("M99", …)`): mở Bản đồ thế giới.
    WorldMap,
    /// Cổng không dẫn đi đâu (cổng ra của Luyện Ngục 5, 6): "Không thể chuyển khu vực".
    Closed,
}

impl PortalKind {
    pub fn is_map(&self) -> bool {
        *self == PortalKind::Map
    }
}

/// Bản đồ thế giới (như `s2c/11 "M99"` của game gốc, docs/app/map-travel.md): mỗi bản đồ một dòng, dòng = mã bản đồ − 1
/// (M1 dòng 0 … M25 dòng 24; bản làm lại thêm M30 dòng 29, M31 dòng 30, M26–M29 đóng giữ chỗ). Mọi bản đồ từ 1 tới mã lớn
/// nhất trong bảng phải có dòng.
#[derive(Debug, Clone, Default, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct WorldMapDef {
    /// Chỗ chân khi vào bằng Bản đồ thế giới, giống nhau ở mọi bản đồ; server thả xuống mặt đứng đầu tiên bên dưới.
    #[serde(default)]
    pub arrive_x: u16,
    #[serde(default)]
    pub arrive_y: u16,
    #[serde(default, rename = "region")]
    pub regions: Vec<RegionDef>,
}

/// Một dòng của Bản đồ thế giới.
#[derive(Debug, Clone, Default, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct RegionDef {
    pub map: u16,
    /// Cấp yêu cầu (hiện trên Bản đồ thế giới; cũng là `min_level` của mọi cổng vào bản đồ này).
    #[serde(default)]
    pub level: u16,
    /// Phải đã nhận nhiệm vụ này (đang làm hay đã xong) mới vào được, bằng cổng hay Bản đồ thế giới. 0 là không cần.
    #[serde(default)]
    pub quest: u32,
    /// Chưa mở: luôn khoá, vào thì "Khu vực này hiện tại chưa mở" (game gốc: M16 Thiên Môn, M17 Mẫu Sơn). Không cần có
    /// bản đồ trong `[[map]]`.
    #[serde(default)]
    pub closed: bool,
}

impl WorldMapDef {
    /// Dòng của bản đồ `map`.
    pub fn region(&self, map: u16) -> Option<&RegionDef> {
        self.regions.iter().find(|r| r.map == map)
    }

    /// Dòng thứ `row` (0 là M1).
    pub fn row(&self, row: u8) -> Option<&RegionDef> {
        self.region(row as u16 + 1)
    }

    /// Số dòng: mã bản đồ lớn nhất của bảng.
    pub fn rows(&self) -> usize {
        self.regions
            .iter()
            .map(|r| r.map as usize)
            .max()
            .unwrap_or(0)
    }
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
        let at = format!("NPC {}", n.id);
        long(out, &at, "tên", &n.name, NAME_MAX);
        long(out, &at, "text", &n.text, TEXT_MAX);
        check_menu(out, &at, &n.menu, 1);
    }
    for p in &cat.portals {
        long(out, &format!("cổng {}", p.id), "tên", &p.name, NAME_MAX);
    }
}

fn check_menu(out: &mut Vec<String>, at: &str, rows: &[MenuRow], depth: usize) {
    if depth > MENU_DEPTH_MAX {
        out.push(format!("{at}: menu quá {MENU_DEPTH_MAX} tầng"));
        return;
    }
    if rows.len() > MENU_ROWS_MAX {
        out.push(format!(
            "{at}: menu có {} nút, tối đa {MENU_ROWS_MAX}",
            rows.len()
        ));
    }
    for (i, r) in rows.iter().enumerate() {
        let here = format!("{at}, nút {i}");
        if r.label.trim().is_empty() {
            out.push(format!("{here}: chữ trên nút trống"));
        }
        long(out, &here, "label", &r.label, NAME_MAX);
        if let Some(t) = &r.text {
            long(out, &here, "text", t, TEXT_MAX);
        }
        check_menu(out, &here, &r.menu, depth + 1);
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
        if !p.kind.is_map() {
            continue;
        }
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
        match cat.world_map.region(p.to_map) {
            Some(r) if r.closed => out.push(format!(
                "{at}: dẫn tới bản đồ {} chưa mở trên Bản đồ thế giới",
                p.to_map
            )),
            Some(r) if r.level != p.min_level => out.push(format!(
                "{at}: min_level {} khác cấp {} của bản đồ {} trên Bản đồ thế giới",
                p.min_level, r.level, p.to_map
            )),
            _ => {}
        }
    }
    check_world_map(cat, out);
}

fn check_world_map(cat: &Catalog, out: &mut Vec<String>) {
    let wm = &cat.world_map;
    if wm.regions.is_empty() {
        return;
    }
    let max_level = cat.max_level();
    duplicates(
        out,
        "dòng Bản đồ thế giới của bản đồ",
        wm.regions.iter().map(|r| r.map as u32),
    );
    if wm.rows() > u8::MAX as usize {
        out.push(format!(
            "Bản đồ thế giới: {} dòng, tối đa {}",
            wm.rows(),
            u8::MAX
        ));
    }
    for map in 1..=wm.rows() as u16 {
        if wm.region(map).is_none() {
            out.push(format!("Bản đồ thế giới: thiếu dòng của bản đồ {map}"));
        }
    }
    for r in &wm.regions {
        let at = format!("Bản đồ thế giới, bản đồ {}", r.map);
        if r.map == 0 {
            out.push(format!("{at}: mã bản đồ từ 1"));
        }
        if r.level > max_level {
            out.push(format!("{at}: cấp {} quá cấp tối đa", r.level));
        }
        if r.quest != 0 && cat.quest(r.quest).is_none() {
            out.push(format!("{at}: nhiệm vụ {} không có", r.quest));
        }
        if !r.closed {
            place(
                cat,
                out,
                &format!("{at}, chỗ đến"),
                r.map,
                wm.arrive_x,
                wm.arrive_y,
            );
        }
    }
}
