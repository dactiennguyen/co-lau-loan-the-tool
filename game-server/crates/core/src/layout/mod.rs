//! Lưới ô của bản đồ (`data/maps/`), gửi cả lưới trong gói Map. Định dạng: docs/rules/movement.md#lưới-bản-đồ

mod files;

pub use files::DEFAULT_DIR;

use std::collections::HashMap;
use std::sync::Arc;

/// Đơn vị server.
pub const TILE: u32 = 32;
const MAGIC: &[u8; 4] = b"CLMP";
const HEADER: usize = 15;
/// Chừa cho phần đầu gói Map (tên, NPC, cổng) để cả gói không vượt `MAX_FRAME`.
const MAP_PACKET_ROOM: usize = 16 * 1024;
/// Bằng `MAX_FRAME` của game-protocol; server kiểm hai số bằng nhau.
pub const MAX_FRAME: u32 = 64 * 1024;

/// Ba lớp `rows × cols` byte theo hàng (hình, loại ô, lớp 3).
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

    /// Đơn vị server.
    pub fn size(&self) -> (u32, u32) {
        (self.cols as u32 * TILE, self.rows as u32 * TILE)
    }

    /// Đường quái sinh ở chân (x, y) đi qua lại: từ mép trái tới mép phải dãy ô mở liền nhau của lớp 3 trên hàng sinh
    /// (hàng ngay trên chân), đơn vị server. Ô ngoài lưới hay ô sinh bị chặn thì chỉ có (x, x).
    /// docs/app/mob-paths.md#luật
    pub fn mob_lane(&self, x: u16, y: u16) -> (u16, u16) {
        let (col, row) = (x as u32 / TILE, (y as u32 / TILE).wrapping_sub(1));
        let (cols, rows) = (self.cols as u32, self.rows as u32);
        let open = |c: u32| matches!(self.extra[(row * cols + c) as usize], MOB_OPEN | MOB_SPAWN);
        if y < TILE as u16 || row >= rows || col >= cols || !open(col) {
            return (x, x);
        }
        let mut left = col;
        while left > 0 && open(left - 1) {
            left -= 1;
        }
        let mut right = col;
        while right + 1 < cols && open(right + 1) {
            right += 1;
        }
        (
            (left * TILE) as u16,
            ((right + 1) * TILE).min(u16::MAX as u32) as u16,
        )
    }
}

/// Lớp 3: quái đi qua ô 0 và ô sinh 2 (`sqir.J()` xoá ô 2 trước khi quái đi), quay đầu ở ô khác.
const MOB_OPEN: u8 = 0;
const MOB_SPAWN: u8 = 2;

/// Bản đồ không có lưới thì gói Map không kèm lưới.
#[derive(Debug, Default, Clone)]
pub struct Layouts {
    pub(crate) by_map: HashMap<u16, Arc<MapLayout>>,
}

impl Layouts {
    pub fn get(&self, map: u16) -> Option<&MapLayout> {
        self.by_map.get(&map).map(Arc::as_ref)
    }

    pub fn len(&self) -> usize {
        self.by_map.len()
    }

    pub fn is_empty(&self) -> bool {
        self.by_map.is_empty()
    }

    pub fn maps(&self) -> Vec<u16> {
        let mut v: Vec<u16> = self.by_map.keys().copied().collect();
        v.sort_unstable();
        v
    }
}

#[cfg(test)]
mod tests;
