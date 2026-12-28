//! Số EXP của Bình Kinh Nghiệm (khoá `exp_potions`, docs/rules/admin.md#bình-kinh-nghiệm): món có `use.exp` trong
//! `world.toml`. Chỉ sửa số, không thêm bình mới (client vẽ món theo bảng vật phẩm của nó).

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, UseEffect};

/// Số EXP một bình tối đa: hơn EXP từ cấp 1 lên cấp tối đa của bảng EXP mặc định một chút; cao hơn chỉ là gõ nhầm.
pub const EXP_POTION_MAX: u64 = 100_000_000_000;

/// Một bình (`id` là mã món) và số EXP người chơi nhận khi dùng.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ExpPotion {
    pub id: u32,
    pub exp: u64,
}

fn potion(cat: &Catalog, id: u32) -> Option<&UseEffect> {
    cat.item(id)
        .and_then(|i| i.use_effect.as_ref())
        .filter(|u| u.exp > 0)
}

/// Mọi bình của `cat`, theo thứ tự món trong `world.toml`.
pub fn current(cat: &Catalog) -> Vec<ExpPotion> {
    cat.items
        .iter()
        .filter_map(|i| {
            i.use_effect
                .as_ref()
                .filter(|u| u.exp > 0)
                .map(|u| ExpPotion {
                    id: i.id,
                    exp: u.exp,
                })
        })
        .collect()
}

/// Thay số EXP của bình trong `cat`: bình có trong `list` lấy số của bản sửa, bình không có lấy lại của `default`. Lỗi
/// khi nhắc tới món không phải bình (của `default`), một bình hai lần, hay số ngoài 1..=`EXP_POTION_MAX`.
pub(super) fn put(
    list: &[ExpPotion],
    cat: &mut Catalog,
    default: &Catalog,
) -> Result<(), Vec<String>> {
    let mut bad = super::repeated("exp_potions: bình", list.iter().map(|p| p.id));
    for p in list {
        if potion(default, p.id).is_none() {
            bad.push(format!(
                "exp_potions: món {} không phải Bình Kinh Nghiệm (không thêm được bình)",
                p.id
            ));
        }
        if p.exp == 0 || p.exp > EXP_POTION_MAX {
            bad.push(format!(
                "exp_potions: bình {} cần 1–{EXP_POTION_MAX} EXP",
                p.id
            ));
        }
    }
    if !bad.is_empty() {
        return Err(bad);
    }
    for item in &mut cat.items {
        let Some(u) = item.use_effect.as_mut().filter(|u| u.exp > 0) else {
            continue;
        };
        u.exp = match list.iter().find(|p| p.id == item.id) {
            Some(p) => p.exp,
            None => potion(default, item.id).map_or(u.exp, |d| d.exp),
        };
    }
    Ok(())
}

/// TOML để chép vào `world.toml`: dòng `use = {...}` của từng bình khác mặc định.
pub(super) fn toml_of(list: &[ExpPotion], cat: &Catalog, default: &Catalog) -> String {
    let mut out = String::new();
    for p in list {
        if potion(default, p.id).is_some_and(|d| d.exp == p.exp) || potion(cat, p.id).is_none() {
            continue;
        }
        out.push_str(&format!(
            "# [[item]] id = {} ({})\nuse = {{ exp = {} }}\n\n",
            p.id,
            cat.item_name(p.id),
            p.exp
        ));
    }
    out
}
