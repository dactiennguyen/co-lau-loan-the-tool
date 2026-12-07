//! Gói bản đồ (README.md, bảng giao thức).

use crate::prelude::*;

pub(crate) fn position_body(x: u16, y: u16) -> Vec<u8> {
    Writer::new().u16(x).u16(y).into_bytes()
}

pub(crate) fn map_body(cat: &Catalog, layouts: &Layouts, c: &Character) -> Vec<u8> {
    let (name, width, height) = cat.map(c.map).map_or((String::new(), 0, 0), |m| {
        (m.name.clone(), m.width, m.height)
    });
    let npcs: Vec<_> = cat.npcs.iter().filter(|n| n.map == c.map).collect();
    let portals: Vec<_> = cat.portals.iter().filter(|p| p.map == c.map).collect();
    let mut w = Writer::new()
        .u16(c.map)
        .str(&name)
        .u16(width)
        .u16(height)
        .u16(c.x)
        .u16(c.y)
        .u16(npcs.len() as u16);
    // Chỗ chân, không phải góc ô của world.toml: client đặt hình NPC, cổng theo chân như game gốc.
    for n in npcs {
        let (x, y) = n.feet();
        w = w.u32(n.id).str(&n.name).u16(x).u16(y);
    }
    w = w.u16(portals.len() as u16);
    // Byte cuối là hình của cổng (0 biển, 1 vòng xoáy), như byte loại của bản ghi `s2c/11` game gốc.
    for p in portals {
        let (x, y) = p.feet();
        w = w.u32(p.id).str(&p.name).u16(x).u16(y).u8(p.look.code());
    }
    match layouts.get(c.map) {
        Some(layout) => write_layout(w.u8(1), layout).into_bytes(),
        None => w.u8(0).into_bytes(),
    }
}

/// WorldMap (như `s2c/11 "M99"` của game gốc, docs/rules/movement.md#bản-đồ-thế-giới): `u8 mở (1: client mở bảng, sau biển
/// "Bản đồ"; 0: trả lời WorldMap), u8 dòng đang đứng (255: bản đồ không có trên Bản đồ thế giới), u8 n, n × {u16 cấp, u8 khoá}`.
pub(crate) fn world_map_body(cat: &Catalog, p: &Player, open: bool) -> Vec<u8> {
    let rows = game_core::travel::rows(cat, p);
    rows.iter()
        .fold(
            Writer::new()
                .u8(open as u8)
                .u8(game_core::travel::current_row(cat, p).unwrap_or(u8::MAX))
                .u8(rows.len() as u8),
            |w, &(level, locked)| w.u16(level).u8(locked as u8),
        )
        .into_bytes()
}

/// MapGraph (như `s2c/1274` của game gốc, `sqg.a` 0x1a75264; docs/app/quest-pathfind.md#qua-cổng-sang-bản-đồ-khác): cạnh
/// `u16 n, n × {u16 bản đồ đi, u32 mã cổng, u16 bản đồ đến}` theo đúng thứ tự `[[portal]]` (BFS của client chọn theo thứ tự
/// gói khi bằng số chặng), chỉ cổng `kind = "map"` (biển thường và vòng xoáy; bỏ biển "Bản đồ" và cổng đóng như đồ thị của
/// game gốc không có biển Bản đồ thế giới, không có lối ra M22/M23); cấp `u16 m, m × {u16 bản đồ, u16 cấp}` theo các dòng
/// Bản đồ thế giới chưa đóng (`sqf.d(map)`: dòng đầu khớp, không có thì 0).
///
/// Riêng từng nhân vật (bản làm lại, 07/12): bản đồ còn khoá theo nhiệm vụ mốc với `player` (`travel::has_quest`) gửi cấp
/// [`QUEST_LOCKED_LEVEL`], nên BFS của client (chỉ xét cấp) không đi qua cổng server sẽ chặn "Bạn cần hoàn thành nhiệm vụ
/// trước khi tới đây". Nhân vật cấp 115 ở nhiệm vụ 37 tìm đường Tiên Cốc → Rìa Hồng Giang đã đi qua Nguyệt Đàm (nhiệm vụ 46)
/// thay vì Cửu Phong. Nhiệm vụ đổi thì gửi lại (`send_outcome`, `handlers::gear`).
pub(crate) fn map_graph_body(cat: &Catalog, player: &Player) -> Vec<u8> {
    let edges: Vec<_> = cat.portals.iter().filter(|p| p.kind.is_map()).collect();
    let levels: Vec<_> = cat.world_map.regions.iter().filter(|r| !r.closed).collect();
    let w = edges
        .iter()
        .fold(Writer::new().u16(edges.len() as u16), |w, p| {
            w.u16(p.map).u32(p.id).u16(p.to_map)
        });
    levels
        .iter()
        .fold(w.u16(levels.len() as u16), |w, r| {
            let level = if game_core::travel::has_quest(player, r.quest) {
                r.level
            } else {
                QUEST_LOCKED_LEVEL
            };
            w.u16(r.map).u16(level)
        })
        .into_bytes()
}

/// Cấp gửi trong MapGraph cho bản đồ còn khoá theo nhiệm vụ: không nhân vật nào đạt, BFS của client bỏ bản đồ đó.
pub(crate) const QUEST_LOCKED_LEVEL: u16 = u16::MAX;

pub(crate) fn write_layout(w: Writer, l: &MapLayout) -> Writer {
    w.u16(l.tileset)
        .u16(l.far)
        .u16(l.near)
        .u16(l.rows)
        .u16(l.cols)
        .raw(&l.tiles)
        .raw(&l.types)
        .raw(&l.extra)
}

pub mod client {
    use super::*;

    pub fn talk(npc: u32) -> Vec<u8> {
        npc.to_be_bytes().to_vec()
    }

    /// NpcChoose: bấm nút `row` của hộp thoại NPC `npc`.
    pub fn choose(npc: u32, row: u8) -> Vec<u8> {
        Writer::new().u32(npc).u8(row).into_bytes()
    }

    /// Move bản cũ: chỉ vị trí (server coi đi ngang là chạy, không thì đứng).
    pub fn move_to(x: u16, y: u16) -> Vec<u8> {
        Writer::new().u16(x).u16(y).into_bytes()
    }

    /// Move: vị trí chân, trạng thái (`movement::state`), hướng nhìn (0 trái, 1 phải).
    pub fn move_as(x: u16, y: u16, state: u8, facing: u8) -> Vec<u8> {
        Writer::new()
            .u16(x)
            .u16(y)
            .u8(state)
            .u8(facing)
            .into_bytes()
    }

    pub fn portal(id: u32) -> Vec<u8> {
        id.to_be_bytes().to_vec()
    }

    /// EnterRegion: vào thành ở dòng `row` của Bản đồ thế giới.
    pub fn enter_region(row: u8) -> Vec<u8> {
        vec![row]
    }

    /// MapGraph đã giải: cạnh `(bản đồ đi, mã cổng, bản đồ đến)`, cấp `(bản đồ, cấp)`.
    pub type MapGraph = (Vec<(u16, u32, u16)>, Vec<(u16, u16)>);

    pub fn map_graph(payload: &[u8]) -> Option<MapGraph> {
        let mut rd = Reader::new(payload);
        let edges = (0..rd.u16()?)
            .map(|_| Some((rd.u16()?, rd.u32()?, rd.u16()?)))
            .collect::<Option<Vec<_>>>()?;
        let levels = (0..rd.u16()?)
            .map(|_| Some((rd.u16()?, rd.u16()?)))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((edges, levels))
    }

    /// WorldMap đã giải: mở bảng, dòng đang đứng (255 không có), `(cấp, khoá)` từng dòng.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct WorldMapInfo {
        pub open: bool,
        pub current: u8,
        pub rows: Vec<(u16, bool)>,
    }

    pub fn world_map(payload: &[u8]) -> Option<WorldMapInfo> {
        let mut rd = Reader::new(payload);
        let open = rd.u8()? == 1;
        let current = rd.u8()?;
        let n = rd.u8()?;
        let rows = (0..n)
            .map(|_| Some((rd.u16()?, rd.u8()? == 1)))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(WorldMapInfo {
            open,
            current,
            rows,
        })
    }

    /// Một NPC hoặc cổng trong gói Map: `(mã, tên, x, y)`.
    pub type Spot = (u32, String, u16, u16);

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MapInfo {
        pub id: u16,
        pub name: String,
        pub width: u16,
        pub height: u16,
        pub x: u16,
        pub y: u16,
        pub npcs: Vec<Spot>,
        pub portals: Vec<Spot>,
        /// Mã các cổng vẽ thành vòng xoáy (byte hình = 1).
        pub vortices: Vec<u32>,
        /// Lưới ô, nếu bản đồ có trong `data/maps/maps.toml`.
        pub layout: Option<game_core::layout::MapLayout>,
    }

    pub fn map(payload: &[u8]) -> Option<MapInfo> {
        let mut rd = Reader::new(payload);
        let (id, name, width, height) = (rd.u16()?, rd.str()?, rd.u16()?, rd.u16()?);
        let (x, y) = (rd.u16()?, rd.u16()?);
        let npcs = (0..rd.u16()?)
            .map(|_| Some((rd.u32()?, rd.str()?, rd.u16()?, rd.u16()?)))
            .collect::<Option<Vec<Spot>>>()?;
        let (mut portals, mut vortices) = (Vec::new(), Vec::new());
        for _ in 0..rd.u16()? {
            let spot: Spot = (rd.u32()?, rd.str()?, rd.u16()?, rd.u16()?);
            match rd.u8()? {
                0 => {}
                1 => vortices.push(spot.0),
                _ => return None,
            }
            portals.push(spot);
        }
        let layout = match rd.u8()? {
            0 => None,
            1 => {
                let (tileset, far, near, rows, cols) =
                    (rd.u16()?, rd.u16()?, rd.u16()?, rd.u16()?, rd.u16()?);
                let n = rows as usize * cols as usize;
                Some(game_core::layout::MapLayout {
                    tileset,
                    far,
                    near,
                    rows,
                    cols,
                    tiles: rd.raw(n)?,
                    types: rd.raw(n)?,
                    extra: rd.raw(n)?,
                })
            }
            _ => return None,
        };
        rd.done().then_some(MapInfo {
            id,
            name,
            width,
            height,
            x,
            y,
            npcs,
            portals,
            vortices,
            layout,
        })
    }

    /// Position: vị trí server giữ, khi Move bị từ chối.
    pub fn position(payload: &[u8]) -> Option<(u16, u16)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u16()?, rd.u16()?);
        rd.done().then_some(v)
    }
}

#[cfg(test)]
mod tests;
