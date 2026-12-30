//! Chế tạo ở Pháp sư: trang bị Bậc I–III (6 loại), cánh, Băng Kiếm. Luật: docs/rules/craft.md

mod config;
mod messages;

pub use config::*;
pub use messages::{CraftError, CraftNotice};

use crate::action::{CommonError, GameError, Outcome};
use crate::data::Catalog;
use crate::history::{Action, ActionItem, ActionKind, ActionResult, Spent};
use crate::items::{self, Grant};
use crate::model::{BagItem, Player};
use crate::npc_menu;
use crate::rng::Rng;
use crate::wallet::{self, amount_text, Currency};

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Crafted {
    pub id: u16,
    /// Luôn 1 (gói CraftResult giữ chỗ cho số lần).
    pub times: u16,
    pub successes: u16,
    /// Mã các món nhận được, mỗi mã một lần, theo thứ tự nhận.
    pub items: Vec<u32>,
    /// Dòng Lịch sử đập, mở.
    pub log: Action,
}

/// Loại món của Chế tạo trang bị: chữ trên nút của menu và đầu tên công thức ("Nhẫn Bậc I").
pub const GEAR_TYPES: [&str; 6] = ["Nón", "Áo", "Vũ khí", "Nhẫn", "Giày", "Dây chuyền"];

/// Công thức cần số ngẫu nhiên: tỉ lệ dưới 100%, ra trang bị ngẫu nhiên hay món cố định bốc chỉ số (`roll`).
pub fn random(c: &CraftDef) -> bool {
    c.rate < 100 || c.output.slot.is_some() || c.output.roll
}

pub fn def(cat: &Catalog, id: u16) -> Option<&CraftDef> {
    cat.crafts.iter().find(|c| c.id == id)
}

/// Bảng công thức (gói CraftList): phải đứng gần Pháp sư.
pub fn list<'a>(cat: &'a Catalog, p: &Player) -> Result<&'a [CraftDef], GameError> {
    crate::smith::near_smith(cat, p)?;
    Ok(&cat.crafts)
}

/// Nút của công thức có đang mở ở menu Pháp sư không (docs/rules/npc-menu.md#tắt-một-nút): Chế tạo cánh, Chế Băng Kiếm,
/// hay Chế tạo trang bị rồi loại món ("Nhẫn" của "Nhẫn Bậc I").
fn check_open(cat: &Catalog, c: &CraftDef) -> Result<(), CommonError> {
    let npc = cat.smith.npc;
    match c.group {
        GROUP_WINGS => npc_menu::check(cat, npc, "Chế tạo cánh"),
        GROUP_ICE_SWORD => npc_menu::check(cat, npc, "Chế Băng Kiếm"),
        _ => GEAR_TYPES
            .iter()
            .find(|t| c.name.strip_prefix(**t).is_some_and(|r| r.starts_with(' ')))
            .map_or(Ok(()), |t| npc_menu::check(cat, npc, t)),
    }
}

fn list_text(cat: &Catalog, items: &[(u32, u16)]) -> String {
    items
        .iter()
        .map(|&(id, q)| format!("{} {}", amount_text(q as u64), cat.item_name(id)))
        .collect::<Vec<_>>()
        .join(", ")
}

/// Đủ Xu cho phí một lần (công thức không phí: luôn đủ).
fn can_pay(p: &Player, c: &CraftDef) -> bool {
    wallet::balance(&p.character, Currency::Xu) >= c.xu
}

/// Đủ nguyên liệu (cộng mọi chồng trong túi) và phí cho một lần.
pub fn can_make(p: &Player, c: &CraftDef) -> bool {
    c.inputs
        .iter()
        .all(|&(id, q)| items::count(&p.bag, id) >= q as u32)
        && can_pay(p, c)
}

fn lacking(cat: &Catalog, p: &Player, c: &CraftDef) -> GameError {
    let general = || CraftError::Lacking {
        items: list_text(cat, &c.inputs),
        recipe: c.name.clone(),
    };
    match c.group {
        GROUP_GEAR => CraftError::LackGear,
        GROUP_ICE_SWORD => {
            // [Đo CR1] "Cần 20 Băng Tâm (đang có 2)"; thiếu Kim Thạch, Huyết Thạch thì câu chung (project đặt).
            // Tìm Băng Tâm theo mã: admin lưu `inputs` theo thứ tự nào cũng được.
            let Some(&(id, q)) = c.inputs.iter().find(|&&(id, _)| id == ICE_HEART) else {
                return general().into();
            };
            let have = items::count(&p.bag, id);
            if have < q as u32 {
                return CraftError::NeedMore {
                    need: q,
                    item: cat.item_name(id),
                    have,
                }
                .into();
            }
            general()
        }
        _ => general(),
    }
    .into()
}

fn locked_count(bag: &[BagItem], ids: &[u32]) -> u32 {
    bag.iter()
        .filter(|b| b.locked && ids.contains(&b.item_id))
        .map(|b| b.qty as u32)
        .sum()
}

/// Trang bị ngẫu nhiên của ô và cấp món ra, đúng giới tính nhân vật [Đoán].
fn pick_gear(cat: &Catalog, p: &Player, c: &CraftDef, rng: &mut Rng) -> Option<u32> {
    let slot = c.output.slot?;
    let gender = p.character.appearance[0];
    if let Some(item) = pick_listed(cat, c, gender, rng) {
        return Some(item);
    }
    let pool: Vec<u32> = cat
        .items
        .iter()
        .filter(|i| {
            i.equip.as_ref().is_some_and(|e| {
                e.slot == slot
                    && e.level == c.output.level
                    && !e.fixed
                    && e.gender.is_none_or(|g| g == gender)
            }) && !own_recipe(cat, i.id)
        })
        .map(|i| i.id)
        .collect();
    (!pool.is_empty()).then(|| pool[rng.below(pool.len())])
}

/// Bốc trong `output.items` theo trọng số, chỉ các món đúng giới tính hay món chung có trọng số > 0. `None` khi danh sách
/// trống hay không còn món nào hợp (khi đó bốc đều như cũ, [`pick_gear`]).
fn pick_listed(cat: &Catalog, c: &CraftDef, gender: u8, rng: &mut Rng) -> Option<u32> {
    let fits: Vec<(u32, u32)> = c
        .output
        .items
        .iter()
        .filter(|&&(id, w)| {
            w > 0
                && cat
                    .item(id)
                    .and_then(|i| i.equip.as_ref())
                    .is_some_and(|e| e.gender.is_none_or(|g| g == gender))
        })
        .map(|&(id, w)| (id, w as u32))
        .collect();
    let total: u32 = fits.iter().map(|&(_, w)| w).sum();
    if total == 0 {
        return None;
    }
    let r = rng.below(total as usize) as u32;
    let mut acc = 0;
    fits.iter()
        .find(|&&(_, w)| {
            acc += w;
            r < acc
        })
        .map(|&(id, _)| id)
}

/// Món có công thức riêng (Băng Kiếm) không ra từ công thức trang bị ngẫu nhiên [project đặt 05/12 theo yêu cầu người dùng].
fn own_recipe(cat: &Catalog, item: u32) -> bool {
    cat.crafts
        .iter()
        .any(|c| c.output.slot.is_none() && c.output.item == item)
}

/// Một trang bị chế ra: hệ ngẫu nhiên (hay hệ nhân vật, `own_element`), mã bốc chỉ số riêng (món bốc được; món chỉ số
/// do công thức đặt thì mã theo hệ kèm hạt giống dòng ngẫu nhiên), phẩm chất bốc theo [`CraftDef::quality_odds`].
fn rolled_gear(
    cat: &Catalog,
    c: &CraftDef,
    item: u32,
    own: u8,
    locked: bool,
    rng: &mut Rng,
) -> Grant {
    // Nhân vật chưa có hệ thật (hệ 0) thì bốc hệ như cũ.
    let element = if c.output.own_element && c.output.slot.is_none() && cat.element(own).is_some() {
        own
    } else {
        crate::ground::ELEMENTS[rng.below(crate::ground::ELEMENTS.len())]
    };
    let roll = if c.output.slot.is_none() && c.output.has_fixed_lines() {
        crate::gear::new_seeded_roll(element, rng)
    } else if crate::gear::rollable(cat, item) {
        crate::gear::stamp(cat, item, crate::gear::new_roll(rng))
    } else {
        0
    };
    Grant {
        locked,
        element,
        quality: roll_quality(&c.quality_odds(), rng),
        roll,
        ..Grant::new(item, 1)
    }
}

/// Bốc phẩm chất theo trọng số `odds`. Chỉ lấy số ngẫu nhiên khi có hơn một phẩm chất. Xét từ phẩm cao xuống: số `r` (dưới
/// tổng trọng số) nhỏ hơn trọng số Sử Thi thì Sử Thi, rồi tới Quý..., nên bản cũ "Quý + 10% Sử Thi" (trọng số 90, 10) bốc
/// y như trước (`r` < 10 của 100).
fn roll_quality(odds: &[u16; QUALITIES], rng: &mut Rng) -> u8 {
    let ids: Vec<usize> = (0..QUALITIES).rev().filter(|&q| odds[q] > 0).collect();
    match ids.as_slice() {
        [] => 0,
        [one] => *one as u8,
        _ => {
            let total: u32 = ids.iter().map(|&q| odds[q] as u32).sum();
            let r = rng.below(total as usize) as u32;
            let mut acc = 0u32;
            for &q in &ids {
                acc += odds[q] as u32;
                if r < acc {
                    return q as u8;
                }
            }
            ids[ids.len() - 1] as u8
        }
    }
}

/// Chế một lần (`times` phải là 1): trả phí, bốc tỉ lệ; thành công thì mất `inputs` và nhận món, thất bại thì mất
/// `fail_lose` (hay `inputs`). Nguyên liệu lấy bản khoá trước (`items::remove`). Món ra khoá theo `lock_rate` (`locked`),
/// hay khi lấy phải bản khoá của `lock_from`. Thiếu chỗ cho món ra thì không làm gì.
pub fn craft(
    cat: &Catalog,
    p: &mut Player,
    id: u16,
    times: u16,
    seed: u64,
    out: &mut Outcome,
) -> Result<Crafted, GameError> {
    crate::smith::near_smith(cat, p)?;
    let c = def(cat, id).ok_or(CraftError::NoRecipe)?;
    check_open(cat, c)?;
    if p.character.level < c.level {
        return Err(CraftError::LevelToCraft {
            level: c.level,
            recipe: c.name.clone(),
        }
        .into());
    }
    if times != 1 {
        return Err(CraftError::NoRecipe.into());
    }
    if !can_make(p, c) {
        return Err(lacking(cat, p, c));
    }
    let mut rng = Rng::new(seed);
    let roll = rng.below(100) as u32;
    let ok = roll < c.rate as u32;
    let take = if ok || c.fail_lose.is_empty() {
        &c.inputs
    } else {
        &c.fail_lose
    };
    let locked_before = locked_count(&p.bag, &c.lock_from);
    let mut materials = Vec::new();
    for &(item, q) in take {
        match items::remove_taken(&mut p.bag, item, q as u32) {
            // Ghi đủ thuộc tính (đá, sao, +, khoá) của món đã lấy để admin khôi phục đúng món.
            Some(parts) => materials.extend(parts.iter().map(|b| ActionItem::of_bag(b, b.qty))),
            None => return Err(lacking(cat, p, c)),
        }
    }
    let used_locked = locked_count(&p.bag, &c.lock_from) < locked_before;
    if c.xu > 0 {
        wallet::pay(&mut p.character, Currency::Xu, c.xu)?;
    }
    let forced = used_locked;
    // Chỉ bốc khi tỉ lệ khoá lưng chừng và thành công, để công thức luôn khoá / không khoá giữ nguyên chuỗi số ngẫu nhiên.
    let locked = forced
        || match c.lock_odds() {
            0 => false,
            LOCK_SCALE => true,
            r => ok && (rng.below(LOCK_SCALE as usize) as u16) < r,
        };
    let mut made = Crafted {
        id,
        times: 1,
        successes: 0,
        items: Vec::new(),
        log: Action {
            result: if ok {
                ActionResult::Success
            } else {
                ActionResult::Failed
            },
            quality: c.quality,
            rate: Some(c.rate as u32),
            // Công thức 100% không bốc (hạt giống 0): không ghi số.
            roll: random(c).then_some(roll).filter(|_| c.rate < 100),
            spent: Spent::of(Currency::Xu, c.xu),
            materials,
            recipe: Some(id),
            ..Action::new(ActionKind::Craft, c.output.item)
        },
    };
    if ok {
        let own = p.character.element;
        let g = match c.output.slot {
            Some(_) => {
                let item = pick_gear(cat, p, c, &mut rng).ok_or(CraftError::NoRecipe)?;
                rolled_gear(cat, c, item, own, locked, &mut rng)
            }
            None if c.output.roll => rolled_gear(cat, c, c.output.item, own, locked, &mut rng),
            None => Grant {
                locked,
                ..Grant::new(c.output.item, c.output.qty)
            },
        };
        if !items::give(cat, p, std::slice::from_ref(&g)) {
            return Err(crate::ground::GroundError::BagFull.into());
        }
        let item = cat.item_name(g.item_id);
        out.notices.push(match g.qty {
            1 => CraftNotice::Received { item },
            qty => CraftNotice::ReceivedMany { qty, item },
        });
        made.successes = 1;
        made.items.push(g.item_id);
        made.log.item = g.item_id;
        made.log.quality = g.quality;
        made.log.element_after = g.element;
        made.log.received.push(ActionItem::of_grant(&g));
    } else {
        out.notices.push(CraftNotice::Failed {
            recipe: c.name.clone(),
            lost: list_text(cat, take),
        });
    }
    out.bag_changed = true;
    out.character_changed |= c.xu > 0;
    Ok(made)
}

#[cfg(test)]
mod tests;
