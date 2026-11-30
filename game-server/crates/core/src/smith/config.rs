//! Bảng `[smith]` của `data/world.toml` và chỗ sai của bùa, Chuyển hoá trong vật phẩm. Luật: docs/rules/smith.md#dữ-liệu

use serde::Deserialize;

use super::PLUS_MAX;
use crate::data::Catalog;

/// `npc` 0 thì không có Pháp sư.
#[derive(Debug, Clone, Default, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct SmithRules {
    pub npc: u32,
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let s = &cat.smith;
    if s.npc != 0 && cat.npc(s.npc).is_none() {
        out.push(format!("smith: NPC {} không có", s.npc));
    }
    for it in &cat.items {
        let at = format!("vật phẩm {}", it.id);
        for (what, v) in [("charm", it.charm), ("transmute", it.transmute)] {
            if v > PLUS_MAX {
                out.push(format!("{at}: {what} phải trong 0..={PLUS_MAX}"));
            }
            if v > 0 && (it.equip.is_some() || it.use_effect.is_some() || it.stone > 0) {
                out.push(format!("{at}: {what} không đi cùng equip, use, stone"));
            }
        }
        if it.charm > 0 && it.transmute > 0 {
            out.push(format!("{at}: không thể vừa là bùa vừa là Chuyển hoá"));
        }
    }
}
