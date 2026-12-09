//! Dùng vật phẩm trong túi ngoài trận: mở rộng túi, tẩy điểm, giờ tự động, x2 EXP, hồi HP. docs/rules/items.md

use super::{reset_points, reset_skills, InventoryError, InventoryNotice};
use crate::action::{CommonError, GameError, Outcome};
use crate::common::time::{hours_minutes, HOUR_MS};
use crate::data::Catalog;
use crate::items;
use crate::model::{Character, Player};
use crate::stats;

pub fn exp_x2_left(c: &Character, now: u64) -> u64 {
    c.exp_x2_until.saturating_sub(now)
}

pub fn use_item(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    out: &mut Outcome,
) -> Result<(), GameError> {
    use_item_at(cat, p, slot, crate::common::time::now_ms(), out)
}

/// Bình chỉ có nội lực bị từ chối: nội lực không giữ qua trận (`server::fight::use_item`).
pub fn use_item_at(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    now: u64,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let def = cat.item(it.item_id).ok_or(CommonError::ItemGone)?;
    if let Some(card) = crate::titles::card(cat, it.item_id) {
        let got = crate::titles::grant(p, card, now);
        let (item, title) = (def.name.clone(), cat.item_name(card.title));
        let days = crate::titles::days_until(got.until, now);
        out.notices
            .push(if got.before != 0 && got.before != card.title {
                InventoryNotice::TitleSwitched {
                    item,
                    before: cat.item_name(got.before),
                    title,
                    days,
                }
            } else {
                InventoryNotice::TitleWorn { item, title, days }
            });
        out.character_changed = true;
        out.titles_changed = true;
        return consume(p, slot, out);
    }
    let effect = def.use_effect.as_ref().ok_or(InventoryError::NotUsable {
        item: def.name.clone(),
    })?;
    if effect.bag_level > 0 {
        let before = items::capacity(&p.character);
        let cap = items::expand(&mut p.character, effect.bag_level)?;
        out.notices.push(InventoryNotice::BagExpanded {
            item: def.name.clone(),
            added: (cap - before) as u32,
            cap: cap as u32,
            max: items::BAG_MAX as u32,
        });
        out.character_changed = true;
        return consume(p, slot, out);
    }
    if effect.reset_points {
        let n = reset_points(cat, p)?;
        out.notices.push(InventoryNotice::PointsReset {
            item: def.name.clone(),
            points: n,
        });
        out.character_changed = true;
        return consume(p, slot, out);
    }
    if effect.reset_skills {
        let n = reset_skills(cat, p)?;
        out.notices.push(InventoryNotice::SkillsReset {
            item: def.name.clone(),
            points: n,
        });
        out.character_changed = true;
        out.skills_changed = true;
        return consume(p, slot, out);
    }
    if effect.auto_minutes > 0 {
        crate::auto::add_minutes(&mut p.welfare.auto, effect.auto_minutes);
        // Không tính giờ (`[auto].unlimited`): báo giờ Bùa để dành, không phải số "không giới hạn".
        let left = if cat.auto.unlimited {
            p.welfare.auto.bought_ms
        } else {
            crate::auto::left(&cat.auto, &p.welfare.auto, now)
        };
        out.notices.push(InventoryNotice::AutoTime {
            item: def.name.clone(),
            left: crate::auto::clock_text(left),
        });
        out.auto_changed = true;
        return consume(p, slot, out);
    }
    let mut used = false;
    if effect.exp_hours > 0 {
        let c = &mut p.character;
        c.exp_x2_until = c
            .exp_x2_until
            .max(now)
            .saturating_add(effect.exp_hours as u64 * HOUR_MS);
        let (hours, minutes) = hours_minutes(exp_x2_left(c, now));
        out.notices.push(InventoryNotice::ExpX2 {
            item: def.name.clone(),
            hours,
            minutes,
        });
        out.effects_changed = true;
        out.character_changed = true;
        used = true;
    }
    if effect.heals() {
        let st = stats::of(cat, p);
        let c = &mut p.character;
        let hp = effect.heal(st.max_hp).min(st.max_hp.saturating_sub(c.hp));
        if hp > 0 {
            c.hp += hp;
            out.notices.push(InventoryNotice::Healed {
                item: def.name.clone(),
                hp,
            });
            out.character_changed = true;
            used = true;
        } else if !used {
            return Err(InventoryError::HpFull.into());
        }
    }
    if !used {
        return Err(InventoryError::BattleOnly {
            item: def.name.clone(),
        }
        .into());
    }
    consume(p, slot, out)
}

fn consume(p: &mut Player, slot: u8, out: &mut Outcome) -> Result<(), GameError> {
    items::take_at(&mut p.bag, slot, 1);
    out.bag_changed = true;
    Ok(())
}
