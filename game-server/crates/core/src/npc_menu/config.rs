//! `[npc_menu]` của `data/world.toml`: nút hộp thoại NPC đang tắt. Luật: docs/rules/npc-menu.md#tắt-một-nút

use serde::{Deserialize, Serialize};

use crate::data::{long, Catalog, NAME_MAX};

/// Số nút tắt được nhiều nhất.
pub const OFF_MAX: usize = 200;

/// Sửa lúc chạy bằng khoá `npc_menu` của trang quản trị (`tuning::NPC_MENU`); có tác dụng từ lần nói chuyện sau.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct NpcMenuRules {
    pub off: Vec<OffRow>,
}

/// Một nút đang tắt, nhận theo chữ để đổi chỗ nút trong menu không làm lệch. Tắt nút có menu con là tắt cả các nút con. Chữ
/// không có trong menu của NPC thì không ẩn gì (bản sửa đã lưu không hỏng khi menu đổi), nhưng [`super::open`] vẫn từ
/// chối việc mang chữ đó.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct OffRow {
    pub npc: u32,
    /// Chữ trên nút (`MenuRow::label`), xuống dòng viết là `\n` hay dấu cách đều được.
    pub label: String,
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let off = &cat.npc_menu.off;
    if off.len() > OFF_MAX {
        out.push(format!("npc_menu: tắt tối đa {OFF_MAX} nút"));
    }
    for (i, o) in off.iter().enumerate() {
        let at = format!("npc_menu: off {i}");
        if o.label.trim().is_empty() {
            out.push(format!("{at}: chữ trên nút trống"));
        }
        long(out, &at, "label", &o.label, NAME_MAX);
    }
}
