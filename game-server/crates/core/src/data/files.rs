//! Đọc `Catalog` từ file (server chạy với `--data`).

use super::Catalog;

impl Catalog {
    pub fn load(path: &str) -> Result<Self, String> {
        let text =
            std::fs::read_to_string(path).map_err(|e| format!("Không đọc được {path}: {e}"))?;
        Self::parse(&text).map_err(|e| format!("{path}:\n{e}"))
    }
}
