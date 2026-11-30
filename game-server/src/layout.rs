//! Lưới ô của bản đồ (`data/maps/`): hình vẽ, loại ô, và ảnh tileset, ảnh nền mà client dùng để vẽ.
//!
//! Server gửi cả lưới trong gói Map (README.md), như gói `s2c/11` của game gốc: client chỉ giữ ảnh, không giữ dữ liệu
//! bản đồ. File `data/maps/<mã gốc>.bin` xuất từ các gói `s2c/11` đã bắt bằng `npm run export:maps` (mã gốc M1, M4…);
//! `data/maps/maps.toml` nói bản đồ nào của `world.toml` dùng lưới nào.
//!
//! File `.bin`, big-endian: `"CLMP"`, `u8` phiên bản 1, `u16` tileset, `u16` nền xa, `u16` nền gần, `u16` số hàng,
//! `u16` số cột, rồi ba lớp, mỗi lớp `hàng × cột` byte theo hàng từ trên xuống, mỗi byte một ô 32 đơn vị:
//! hình (mã n là ô n − 1 của ảnh tileset, 0 là trống), loại ô (mã nhiều nhất là không khí), lớp 3 (chưa rõ nghĩa).
//! Xem docs/app/events/06-map-mobs.md#vẽ-bản-đồ.

use std::collections::HashMap;
use std::path::Path;
use std::sync::Arc;

use serde::Deserialize;

use crate::protocol::{Writer, MAX_FRAME};

/// Cỡ một ô theo đơn vị toạ độ của server.
pub const TILE: u32 = 32;
const MAGIC: &[u8; 4] = b"CLMP";
const HEADER: usize = 15;
/// Chỗ chừa cho phần đầu gói Map (tên, NPC, cổng) để cả gói không vượt MAX_FRAME.
const MAP_PACKET_ROOM: usize = 16 * 1024;

/// Thư mục `data/maps` của mã nguồn.
pub const DEFAULT_DIR: &str = concat!(env!("CARGO_MANIFEST_DIR"), "/data/maps");

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct MapLayout {
    pub tileset: u16,
    pub far: u16,
    pub near: u16,
    pub rows: u16,
    pub cols: u16,
    pub tiles: Vec<u8>,
    pub types: Vec<u8>,
    pub extra: Vec<u8>,
}

impl MapLayout {
    pub fn parse(bytes: &[u8]) -> Result<Self, String> {
        if bytes.len() < HEADER || &bytes[..4] != MAGIC {
            return Err("không phải file lưới bản đồ (thiếu \"CLMP\")".into());
        }
        if bytes[4] != 1 {
            return Err(format!("phiên bản {} chưa biết", bytes[4]));
        }
        let u16_at = |i: usize| u16::from_be_bytes([bytes[i], bytes[i + 1]]);
        let (rows, cols) = (u16_at(11), u16_at(13));
        let n = rows as usize * cols as usize;
        if n == 0 {
            return Err("lưới rỗng".into());
        }
        if bytes.len() != HEADER + 3 * n {
            return Err(format!(
                "{rows} × {cols} ô cần {} byte, file có {}",
                HEADER + 3 * n,
                bytes.len()
            ));
        }
        if 3 * n + MAP_PACKET_ROOM > MAX_FRAME as usize {
            return Err(format!("{rows} × {cols} ô quá lớn cho một gói Map"));
        }
        let layer = |k: usize| bytes[HEADER + k * n..HEADER + (k + 1) * n].to_vec();
        Ok(Self {
            tileset: u16_at(5),
            far: u16_at(7),
            near: u16_at(9),
            rows,
            cols,
            tiles: layer(0),
            types: layer(1),
            extra: layer(2),
        })
    }

    /// Rộng, cao theo đơn vị server.
    pub fn size(&self) -> (u32, u32) {
        (self.cols as u32 * TILE, self.rows as u32 * TILE)
    }

    /// Phần lưới trong gói Map: tileset, hai nền, số hàng, số cột, rồi ba lớp.
    pub fn write(&self, w: Writer) -> Writer {
        w.u16(self.tileset)
            .u16(self.far)
            .u16(self.near)
            .u16(self.rows)
            .u16(self.cols)
            .raw(&self.tiles)
            .raw(&self.types)
            .raw(&self.extra)
    }
}

/// `data/maps/maps.toml`: `[maps]` mã bản đồ của world.toml = tên file lưới (không có `.bin`).
#[derive(Deserialize)]
#[serde(deny_unknown_fields)]
struct Index {
    maps: HashMap<String, String>,
}

/// Lưới của các bản đồ có trong `maps.toml`. Bản đồ không có lưới thì gói Map không kèm lưới.
#[derive(Debug, Default, Clone)]
pub struct Layouts {
    by_map: HashMap<u16, Arc<MapLayout>>,
}

impl Layouts {
    pub fn load(dir: impl AsRef<Path>) -> Result<Self, String> {
        let dir = dir.as_ref();
        let index_path = dir.join("maps.toml");
        let text = std::fs::read_to_string(&index_path)
            .map_err(|e| format!("{}: {e}", index_path.display()))?;
        let index: Index =
            toml::from_str(&text).map_err(|e| format!("{}: {e}", index_path.display()))?;
        let mut by_map = HashMap::new();
        for (id, file) in index.maps {
            let map: u16 = id
                .parse()
                .map_err(|_| format!("maps.toml: mã bản đồ \"{id}\" không phải số"))?;
            if file.contains(['/', '\\']) || file.starts_with('.') {
                return Err(format!("maps.toml: tên file \"{file}\" không hợp lệ"));
            }
            let path = dir.join(format!("{file}.bin"));
            let bytes = std::fs::read(&path).map_err(|e| format!("{}: {e}", path.display()))?;
            let layout =
                MapLayout::parse(&bytes).map_err(|e| format!("{}: {e}", path.display()))?;
            by_map.insert(map, Arc::new(layout));
        }
        Ok(Self { by_map })
    }

    /// Lưới đi kèm mã nguồn (`data/maps`).
    pub fn builtin() -> Self {
        Self::load(DEFAULT_DIR).expect("data/maps đi kèm phải hợp lệ (có test kiểm tra)")
    }

    pub fn get(&self, map: u16) -> Option<&MapLayout> {
        self.by_map.get(&map).map(Arc::as_ref)
    }

    pub fn len(&self) -> usize {
        self.by_map.len()
    }

    pub fn is_empty(&self) -> bool {
        self.by_map.is_empty()
    }

    /// Mã các bản đồ có lưới, tăng dần.
    pub fn maps(&self) -> Vec<u16> {
        let mut v: Vec<u16> = self.by_map.keys().copied().collect();
        v.sort_unstable();
        v
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn builtin_layouts_load_and_m1_is_the_village() {
        let all = Layouts::builtin();
        assert!(!all.is_empty());
        let bytes = std::fs::read(format!("{DEFAULT_DIR}/M1.bin")).unwrap();
        let m1 = MapLayout::parse(&bytes).unwrap();
        assert_eq!(
            (m1.tileset, m1.far, m1.near, m1.rows, m1.cols),
            (1, 10019, 10020, 23, 156)
        );
        assert_eq!(m1.size(), (4992, 736));
        assert_eq!(m1.tiles.iter().max(), Some(&140));
        // Hàng 21 là mặt đất (mã 7) ở mép trái.
        assert_eq!(m1.tiles[21 * 156], 7);
    }

    /// Mỗi bản đồ thật có lưới thì lưới đúng cỡ bản đồ trong `world.toml` (server chỉ kiểm đi lại khi khớp cỡ). M6 Tân
    /// Trạch chưa bắt được gói s2c/11 nên chưa có lưới.
    #[test]
    fn real_maps_have_layouts_of_their_size() {
        let cat = crate::world::Catalog::builtin();
        let all = Layouts::builtin();
        let mut missing = Vec::new();
        for m in &cat.maps {
            match all.get(m.id) {
                Some(l) => assert_eq!(
                    l.size(),
                    (m.width as u32, m.height as u32),
                    "lưới của bản đồ {} {}",
                    m.id,
                    m.name
                ),
                None => missing.push(m.id),
            }
        }
        assert_eq!(missing, [6]);
    }

    #[test]
    fn every_exported_layout_parses() {
        for entry in std::fs::read_dir(DEFAULT_DIR).unwrap() {
            let path = entry.unwrap().path();
            if path.extension().is_some_and(|e| e == "bin") {
                MapLayout::parse(&std::fs::read(&path).unwrap())
                    .unwrap_or_else(|e| panic!("{}: {e}", path.display()));
            }
        }
    }

    #[test]
    fn broken_files_are_refused() {
        assert!(MapLayout::parse(b"NOPE").is_err());
        let mut ok = b"CLMP\x01".to_vec();
        ok.extend([0, 1, 0, 2, 0, 3, 0, 1, 0, 2]);
        ok.extend([1, 2, 15, 15, 0, 0]);
        let layout = MapLayout::parse(&ok).unwrap();
        assert_eq!(
            (layout.rows, layout.cols, layout.tiles.clone()),
            (1, 2, vec![1, 2])
        );
        assert!(MapLayout::parse(&ok[..ok.len() - 1]).is_err(), "thiếu byte");
        let mut v2 = ok.clone();
        v2[4] = 2;
        assert!(MapLayout::parse(&v2).is_err(), "phiên bản lạ");
    }

    #[test]
    fn layout_is_written_after_its_header() {
        let layout = MapLayout {
            tileset: 1,
            far: 10019,
            near: 10020,
            rows: 1,
            cols: 2,
            tiles: vec![7, 0],
            types: vec![27, 15],
            extra: vec![1, 1],
        };
        let bytes = layout.write(Writer::new()).into_bytes();
        assert_eq!(
            bytes,
            [0, 1, 0x27, 0x23, 0x27, 0x24, 0, 1, 0, 2, 7, 0, 27, 15, 1, 1]
        );
    }
}
