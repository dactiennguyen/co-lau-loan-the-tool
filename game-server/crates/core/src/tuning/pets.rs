//! Dòng chỉ số gốc của thú cưng (khoá `pets`, docs/rules/admin.md#thú-cưng): mỗi loài thú (món ô `pet` của `world.toml`)
//! một bộ dòng mặc định, không tăng theo +N. Chỉ sửa số, không thêm, bớt loài thú (client vẽ thú theo mã hình). Dòng Khai
//! Linh sửa ở khoá `smith` (`spirit`).

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, EquipDef, EquipSlot};
use crate::gear::{self, Stat};

/// Số dòng gốc tối đa một thú: gói bản ghi món chỉ gửi 10 dòng. Khai Linh thêm đúng 3 dòng (`smith::SPIRIT_LINES`), nhưng
/// thú Khai Linh kiểu cũ còn tới 7 dòng khác nhau (7 chỉ số của `[smith.spirit] pool`, không gộp với dòng gốc) tới lần
/// Khai Linh kế tiếp, nên 3 + 7 = 10; quá thì dòng cuối không hiện trong bảng thông tin.
pub const PET_LINES_MAX: usize = 3;
/// Dòng % (hấp thu, cản đòn, % sinh lực…) tối đa 100: quá 100% không có nghĩa (hấp thu 100% là không mất máu).
pub const PET_PERCENT_MAX: u32 = 100;
/// Dòng số thẳng (cường lực, sinh lực…) tối đa, như khoảng chỉ số của `[gear]`.
pub const PET_VALUE_MAX: u32 = 1_000_000;

/// Một dòng gốc của thú: chỉ số và số (với dòng % là số %).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct PetLine {
    pub stat: Stat,
    pub value: u32,
}

/// Các dòng gốc của một loài thú (`id` là mã món), theo thứ tự `Stat::ALL` như bản ghi món gửi.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct PetStats {
    pub id: u32,
    pub lines: Vec<PetLine>,
}

impl PetStats {
    pub fn of(id: u32, eq: &EquipDef) -> Self {
        PetStats {
            id,
            lines: Stat::ALL
                .iter()
                .map(|&stat| PetLine {
                    stat,
                    value: gear::value(eq, stat),
                })
                .filter(|l| l.value > 0)
                .collect(),
        }
    }

    /// Ghi các dòng vào `eq`: chỉ số không có trong `lines` về 0.
    fn put(&self, eq: &mut EquipDef) {
        for s in Stat::ALL {
            *gear::value_mut(eq, s) = 0;
        }
        for l in &self.lines {
            *gear::value_mut(eq, l.stat) = l.value;
        }
    }

    /// Lỗi của các dòng: số dòng, chỉ số trùng, số ngoài khoảng.
    fn problems(&self, out: &mut Vec<String>) {
        let id = self.id;
        if self.lines.is_empty() || self.lines.len() > PET_LINES_MAX {
            out.push(format!("pets: thú {id} cần 1–{PET_LINES_MAX} dòng"));
        }
        for (i, l) in self.lines.iter().enumerate() {
            if self.lines[..i].iter().any(|x| x.stat == l.stat) {
                out.push(format!("pets: thú {id} có hai dòng {}", stat_name(l.stat)));
            }
            let max = if l.stat.percent() {
                PET_PERCENT_MAX
            } else {
                PET_VALUE_MAX
            };
            if l.value == 0 || l.value > max {
                out.push(format!(
                    "pets: thú {id} dòng {} cần 1–{max}",
                    stat_name(l.stat)
                ));
            }
        }
    }
}

fn stat_name(s: Stat) -> String {
    serde_json::to_value(s)
        .ok()
        .and_then(|v| v.as_str().map(str::to_string))
        .unwrap_or_default()
}

fn pet_equip(cat: &Catalog, id: u32) -> Option<&EquipDef> {
    cat.item(id)
        .and_then(|i| i.equip.as_ref())
        .filter(|e| e.slot == EquipSlot::Pet)
}

/// Mọi loài thú của `cat`, theo thứ tự món trong `world.toml`.
pub fn current(cat: &Catalog) -> Vec<PetStats> {
    cat.items
        .iter()
        .filter_map(|i| {
            i.equip
                .as_ref()
                .filter(|e| e.slot == EquipSlot::Pet)
                .map(|e| PetStats::of(i.id, e))
        })
        .collect()
}

/// Thay dòng gốc của thú trong `cat`: thú có trong `list` lấy dòng của bản sửa, thú không có lấy lại của `default`. Lỗi
/// khi nhắc tới món không phải thú (của `default`), một thú hai dòng, hay dòng sai.
pub(super) fn put(
    list: &[PetStats],
    cat: &mut Catalog,
    default: &Catalog,
) -> Result<(), Vec<String>> {
    let mut bad = super::repeated("pets: thú", list.iter().map(|p| p.id));
    for p in list {
        if pet_equip(default, p.id).is_none() {
            bad.push(format!(
                "pets: món {} không phải thú cưng (không thêm được thú)",
                p.id
            ));
        }
        p.problems(&mut bad);
    }
    if !bad.is_empty() {
        return Err(bad);
    }
    for item in &mut cat.items {
        let Some(eq) = item.equip.as_mut().filter(|e| e.slot == EquipSlot::Pet) else {
            continue;
        };
        match list.iter().find(|p| p.id == item.id) {
            Some(p) => p.put(eq),
            None => {
                if let Some(d) = pet_equip(default, item.id) {
                    PetStats::of(item.id, d).put(eq);
                }
            }
        }
    }
    Ok(())
}

/// Thú có dòng gốc khác `default`: thú người chơi đang có (kể cả đang đeo) đổi theo ngay.
pub(super) fn warnings(next: &Catalog, default: &Catalog) -> Vec<String> {
    current(next)
        .into_iter()
        .filter(|p| pet_equip(default, p.id).is_some_and(|d| PetStats::of(p.id, d) != *p))
        .map(|p| {
            format!(
                "pets: thú {} {} khác mặc định: thú người chơi đang có (kể cả thú đang đeo) đổi dòng gốc theo ngay",
                p.id,
                next.item_name(p.id)
            )
        })
        .collect()
}

/// TOML để chép vào `world.toml`: dòng `equip = {...}` của từng thú khác mặc định (thay cả dòng `equip` của `[[item]]` đó).
pub(super) fn toml_of(list: &[PetStats], cat: &Catalog, default: &Catalog) -> String {
    let mut out = String::new();
    for p in list {
        let (Some(eq), Some(d)) = (pet_equip(cat, p.id), pet_equip(default, p.id)) else {
            continue;
        };
        if PetStats::of(p.id, d) == *p {
            continue;
        }
        out.push_str(&format!(
            "# [[item]] id = {} ({})\n{}\n\n",
            p.id,
            cat.item_name(p.id),
            equip_line(eq)
        ));
    }
    out
}

/// `equip = { ... }` của một thú, cùng cách viết với `world.toml`.
fn equip_line(eq: &EquipDef) -> String {
    let mut parts = vec![
        "slot = \"pet\"".to_string(),
        format!("level = {}", eq.level),
        format!("pet = {}", eq.pet),
    ];
    if eq.graphic != 0 {
        parts.push(format!("graphic = {}", eq.graphic));
    }
    if let Some(g) = eq.gender {
        parts.push(format!("gender = {g}"));
    }
    for l in PetStats::of(0, eq).lines {
        parts.push(format!("{} = {}", stat_name(l.stat), l.value));
    }
    if eq.fixed {
        parts.push("fixed = true".into());
    }
    parts.push(format!("durability = {}", eq.durability));
    if eq.hammers != crate::data::DEFAULT_HAMMERS {
        parts.push(format!("hammers = {}", eq.hammers));
    }
    format!("equip = {{ {} }}", parts.join(", "))
}
