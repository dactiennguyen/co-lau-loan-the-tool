//! Đọc lưới bản đồ từ thư mục (`maps.toml` và các file `.bin`).

use std::collections::HashMap;
use std::path::Path;
use std::sync::Arc;

use serde::Deserialize;

use super::{Layouts, MapLayout};

pub const DEFAULT_DIR: &str = concat!(env!("CARGO_MANIFEST_DIR"), "/../../data/maps");

/// `[maps]` mã bản đồ của world.toml = tên file lưới (không có `.bin`).
#[derive(Deserialize)]
#[serde(deny_unknown_fields)]
struct Index {
    maps: HashMap<String, String>,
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

    pub fn builtin() -> Self {
        Self::load(DEFAULT_DIR).expect("data/maps đi kèm phải hợp lệ (có test kiểm tra)")
    }
}
