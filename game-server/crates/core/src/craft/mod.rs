//! Chế tạo ở Pháp sư: trang bị Bậc I–III, cánh, Băng Kiếm, đổi Băng Tâm lấy Bình Huyết Linh. Luật: docs/rules/craft.md

mod config;

pub use config::*;

use crate::data::Catalog;
use crate::items::{self, Grant};
use crate::model::Player;
use crate::quests::Outcome;
use crate::rng::Rng;
use crate::wallet::{self, amount_text, Currency};

pub const NO_RECIPE: &str = "Không có công thức này";
/// Game gốc, `s2c/0` khi thiếu nguyên liệu hay Xu ở cửa sổ Chế tạo trang bị [Đo O1, phần sau dấu … chưa đọc được].
pub const LACK_GEAR: &str = "Cần chọn đủ 2 loại nguyên liệu và Xu";
/// Đổi tối đa một lần gói (Đổi hết).
pub const REPEAT_MAX: u16 = 999;

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Crafted {
    pub id: u16,
    pub times: u16,
    pub successes: u16,
    /// Mã các món nhận được, mỗi mã một lần (Đổi hết 999 lần vẫn một mục), theo thứ tự nhận.
    pub items: Vec<u32>,
}

/// Công thức cần số ngẫu nhiên: tỉ lệ dưới 100% hay ra trang bị ngẫu nhiên.
pub fn random(c: &CraftDef) -> bool {
    c.rate < 100 || c.output.slot.is_some()
}

pub fn def(cat: &Catalog, id: u16) -> Option<&CraftDef> {
    cat.crafts.iter().find(|c| c.id == id)
}

/// Bảng công thức (gói CraftList): phải đứng gần Pháp sư.
pub fn list<'a>(cat: &'a Catalog, p: &Player) -> Result<&'a [CraftDef], String> {
    crate::smith::at_smith(cat, p)?;
    Ok(&cat.crafts)
}

fn list_text(cat: &Catalog, items: &[(u32, u16)], times: u32) -> String {
    items
        .iter()
        .map(|&(id, q)| {
            format!(
                "{} {}",
                amount_text(q as u64 * times as u64),
                cat.item_name(id)
            )
        })
        .collect::<Vec<_>>()
        .join(", ")
}

/// Số lần làm được với nguyên liệu và Xu đang có.
pub fn affordable(p: &Player, c: &CraftDef) -> u32 {
    let by_items = c
        .inputs
        .iter()
        .map(|&(id, q)| items::count(&p.bag, id) / q as u32)
        .min()
        .unwrap_or(0);
    let by_xu = match c.xu {
        0 => u32::MAX,
        fee => (wallet::balance(&p.character, Currency::Xu) / fee).min(u32::MAX as u64) as u32,
    };
    by_items.min(by_xu)
}

fn lacking(cat: &Catalog, c: &CraftDef) -> String {
    if c.repeat {
        let (id, q) = c.inputs[0];
        return format!(
            "Cần {q} {} để đổi {} {}",
            cat.item_name(id),
            c.output.qty,
            cat.item_name(c.output.item)
        );
    }
    if c.inputs.len() == 2 && c.xu > 0 {
        return LACK_GEAR.into();
    }
    format!("Cần {} để chế tạo {}", list_text(cat, &c.inputs, 1), c.name)
}

/// Trang bị ngẫu nhiên của ô và cấp món ra, đúng giới tính nhân vật [Đoán].
fn pick_gear(cat: &Catalog, p: &Player, c: &CraftDef, rng: &mut Rng) -> Option<u32> {
    let slot = c.output.slot?;
    let gender = p.character.appearance[0];
    let pool: Vec<u32> = cat
        .items
        .iter()
        .filter(|i| {
            i.equip.as_ref().is_some_and(|e| {
                e.slot == slot
                    && e.level == c.output.level
                    && !e.fixed
                    && e.gender.is_none_or(|g| g == gender)
            })
        })
        .map(|i| i.id)
        .collect();
    (!pool.is_empty()).then(|| pool[rng.below(pool.len())])
}

/// `times` 0 là làm hết số lần đủ nguyên liệu (chỉ công thức `repeat`). Mỗi lần: trả phí, bốc tỉ lệ; thành công thì
/// mất `inputs` và nhận món, thất bại thì mất `fail_lose` (hay `inputs`). Thiếu chỗ cho món ra thì không làm gì.
pub fn craft(
    cat: &Catalog,
    p: &mut Player,
    id: u16,
    times: u16,
    seed: u64,
    out: &mut Outcome,
) -> Result<Crafted, String> {
    crate::smith::at_smith(cat, p)?;
    let c = def(cat, id).ok_or(NO_RECIPE)?;
    if p.character.level < c.level {
        return Err(format!(
            "Cần đạt cấp {} mới chế tạo được {}",
            c.level, c.name
        ));
    }
    if !c.repeat && times != 1 {
        return Err(NO_RECIPE.into());
    }
    let can = affordable(p, c).min(REPEAT_MAX as u32) as u16;
    let times = if times == 0 {
        can
    } else {
        times.min(REPEAT_MAX)
    };
    if times == 0 || can < times {
        return Err(lacking(cat, c));
    }
    let mut rng = Rng::new(seed);
    let mut made = Crafted {
        id,
        times,
        successes: 0,
        items: Vec::new(),
    };
    let mut grants = Vec::new();
    for _ in 0..times {
        let ok = rng.below(100) < c.rate as usize;
        let take = if ok || c.fail_lose.is_empty() {
            &c.inputs
        } else {
            &c.fail_lose
        };
        for &(item, q) in take {
            if !items::remove(&mut p.bag, item, q as u32) {
                return Err(lacking(cat, c));
            }
        }
        if c.xu > 0 {
            wallet::pay(&mut p.character, Currency::Xu, c.xu).map_err(|_| lacking(cat, c))?;
        }
        if !ok {
            continue;
        }
        made.successes += 1;
        let g = match c.output.slot {
            Some(_) => {
                let item = pick_gear(cat, p, c, &mut rng).ok_or(NO_RECIPE)?;
                Grant {
                    locked: c.locked,
                    element: crate::ground::ELEMENTS[rng.below(crate::ground::ELEMENTS.len())],
                    quality: c.quality,
                    roll: if crate::gear::rollable(cat, item) {
                        crate::gear::new_roll(&mut rng)
                    } else {
                        0
                    },
                    ..Grant::new(item, 1)
                }
            }
            None => Grant {
                locked: c.locked,
                ..Grant::new(c.output.item, c.output.qty)
            },
        };
        if !made.items.contains(&g.item_id) {
            made.items.push(g.item_id);
        }
        grants.push(g);
    }
    if !items::add_grants(cat, &mut p.bag, &grants) {
        return Err(crate::ground::BAG_FULL.into());
    }
    if c.repeat && made.successes > 0 {
        out.notices.push(format!(
            "Đã đổi {} lấy {} {}",
            list_text(cat, &c.inputs, made.successes as u32),
            made.successes as u32 * c.output.qty as u32,
            cat.item_name(c.output.item)
        ));
    } else {
        for g in &grants {
            let name = cat.item_name(g.item_id);
            out.notices.push(match g.qty {
                1 => format!("Bạn vừa nhận được {name}"),
                q => format!("Bạn vừa nhận được {q} {name}"),
            });
        }
    }
    let failed = (times - made.successes) as u32;
    if failed > 0 {
        let lost = if c.fail_lose.is_empty() {
            &c.inputs
        } else {
            &c.fail_lose
        };
        out.notices.push(format!(
            "Chế tạo {} thất bại, mất {}",
            c.name,
            list_text(cat, lost, failed)
        ));
    }
    out.bag_changed = true;
    out.character_changed |= c.xu > 0;
    Ok(made)
}

#[cfg(test)]
mod tests;
