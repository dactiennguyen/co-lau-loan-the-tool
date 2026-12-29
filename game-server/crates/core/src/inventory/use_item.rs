//! Dùng vật phẩm trong túi ngoài trận: mở rộng túi, tẩy điểm, giờ tự động, Bình Kinh Nghiệm, x2 EXP, khoá EXP, hồi HP.
//! docs/rules/items.md

use super::{reset_points, reset_skills, InventoryError, InventoryNotice};
use crate::action::{CommonError, GameError, Outcome};
use crate::common::time::{hours_minutes, DAY_MS, HOUR_MS};
use crate::data::Catalog;
use crate::items;
use crate::model::{Character, Player};
use crate::stats;
use crate::{characters, wallet};

pub fn exp_x2_left(c: &Character, now: u64) -> u64 {
    c.exp_x2_until.saturating_sub(now)
}

/// ms còn khoá EXP (Ẩn Binh Phù); 0 là không khoá.
pub fn exp_lock_left(c: &Character, now: u64) -> u64 {
    c.exp_lock_until.saturating_sub(now)
}

/// Gỡ sớm khoá EXP: phần còn lại mất, không trả món. Vừa hết giờ đúng lúc bấm thì không có gì để gỡ, không báo lỗi.
pub fn end_exp_lock(p: &mut Player, now: u64, out: &mut Outcome) -> Result<(), GameError> {
    if exp_lock_left(&p.character, now) == 0 {
        return Ok(());
    }
    p.character.exp_lock_until = 0;
    out.notices.push(InventoryNotice::ExpUnlocked);
    out.effects_changed = true;
    out.character_changed = true;
    Ok(())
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
    apply(cat, p, slot, 1, now, out)
}

/// Dùng `count` món của chồng ở ô `slot` một lần (c2s UseMany, docs/rules/items.md#dùng-nhiều): hiệu ứng nhân `count`, một
/// thông báo dạng `*Many` ("Đã dùng N Tên món"). Chồng ít hơn thì dùng hết chồng; món không cộng dồn được ([`UseEffect::repeatable`]) mà xin
/// hơn 1 thì từ chối.
///
/// [`UseEffect::repeatable`]: crate::data::UseEffect::repeatable
pub fn use_many(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    count: u16,
    now: u64,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let def = cat.item(it.item_id).ok_or(CommonError::ItemGone)?;
    let mut times = count.clamp(1, it.qty.max(1));
    if times > 1 {
        match def.use_effect.as_ref() {
            Some(e) if e.repeatable() => {
                // Bình Kinh Nghiệm: chỉ lấy đủ bình để đầy thanh EXP cấp tối đa, như bấm từng bình rồi bị ExpFull.
                if e.exp > 0 {
                    times = times.min(potions_to_fill(cat, &p.character, e.exp));
                }
            }
            None if crate::titles::card(cat, it.item_id).is_none() => {
                return Err(InventoryError::NotUsable {
                    item: def.name.clone(),
                }
                .into());
            }
            _ => {
                return Err(InventoryError::OneAtATime {
                    item: def.name.clone(),
                }
                .into());
            }
        }
    }
    apply(cat, p, slot, times, now, out)
}

/// Số bình `exp` mỗi bình cần để đi từ chỗ đang đứng tới đầy thanh EXP ở cấp tối đa (ít nhất 1).
fn potions_to_fill(cat: &Catalog, c: &Character, exp: u64) -> u16 {
    let max = cat.max_level();
    let room = (c.level.min(max)..max)
        .map(|l| cat.exp_to_next(l))
        .fold(cat.exp_to_next(max), u64::saturating_add)
        .saturating_sub(c.exp);
    room.div_ceil(exp).clamp(1, u16::MAX as u64) as u16
}

/// Dùng `times` món ở ô `slot`; `times` > 1 chỉ khi hiệu ứng cộng dồn được (`use_many` đã kiểm).
fn apply(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    times: u16,
    now: u64,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let def = cat.item(it.item_id).ok_or(CommonError::ItemGone)?;
    let (item, count) = (def.name.clone(), times);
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
        return consume(p, slot, times, out);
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
        return consume(p, slot, times, out);
    }
    if effect.reset_points {
        let n = reset_points(cat, p)?;
        out.notices.push(InventoryNotice::PointsReset {
            item: def.name.clone(),
            points: n,
        });
        out.character_changed = true;
        return consume(p, slot, times, out);
    }
    if effect.reset_skills {
        let n = reset_skills(cat, p)?;
        out.notices.push(InventoryNotice::SkillsReset {
            item: def.name.clone(),
            points: n,
        });
        out.character_changed = true;
        out.skills_changed = true;
        return consume(p, slot, times, out);
    }
    if effect.auto_minutes > 0 {
        crate::auto::add_minutes(
            &mut p.welfare.auto,
            effect.auto_minutes.saturating_mul(times as u32),
        );
        // Không tính giờ (`[auto].unlimited`): báo giờ Bùa để dành, không phải số "không giới hạn".
        let left = if cat.auto.unlimited {
            p.welfare.auto.bought_ms
        } else {
            crate::auto::left(&cat.auto, &p.welfare.auto, now)
        };
        let left = crate::auto::clock_text(left);
        out.notices.push(if count > 1 {
            InventoryNotice::AutoTimeMany { item, count, left }
        } else {
            InventoryNotice::AutoTime { item, left }
        });
        out.auto_changed = true;
        return consume(p, slot, times, out);
    }
    if effect.exp > 0 {
        // Cấp tối đa và thanh EXP đã đầy thì bình mất trắng: từ chối, giữ bình. Ẩn Binh Phù không chặn (phù chỉ bỏ EXP khi
        // đánh), x2 EXP và sự kiện không nhân (docs/rules/items.md#bình-kinh-nghiệm).
        let c = &mut p.character;
        if c.level >= cat.max_level() && c.exp >= cat.exp_to_next(c.level) {
            return Err(InventoryError::ExpFull.into());
        }
        let (level, exp) = (c.level, c.exp);
        let up = characters::gain_exp(c, effect.exp.saturating_mul(times as u64), cat);
        // Số thật sự nhận: ở cấp tối đa phần vượt thanh EXP bị bỏ, chữ báo không ghi cả bình.
        let gained = (level..c.level)
            .map(|l| cat.exp_to_next(l))
            .sum::<u64>()
            .saturating_add(c.exp)
            .saturating_sub(exp);
        let exp = wallet::amount_text(gained);
        out.notices.push(if count > 1 {
            InventoryNotice::ExpGainedMany { item, count, exp }
        } else {
            InventoryNotice::ExpGained { item, exp }
        });
        if up > 0 {
            out.notices
                .push(crate::action::CommonNotice::LevelUp { level: c.level });
        }
        out.character_changed = true;
        return consume(p, slot, times, out);
    }
    if effect.exp_lock_days > 0 {
        let c = &mut p.character;
        c.exp_lock_until = c.exp_lock_until.max(now).saturating_add(
            (effect.exp_lock_days as u64)
                .saturating_mul(times as u64)
                .saturating_mul(DAY_MS),
        );
        let left = exp_lock_left(c, now);
        let (days, hours) = (left / DAY_MS, left % DAY_MS / HOUR_MS);
        out.notices.push(if count > 1 {
            InventoryNotice::ExpLockedMany {
                item,
                count,
                days,
                hours,
            }
        } else {
            InventoryNotice::ExpLocked { item, days, hours }
        });
        out.effects_changed = true;
        out.character_changed = true;
        return consume(p, slot, times, out);
    }
    let mut used = false;
    if effect.exp_hours > 0 {
        let c = &mut p.character;
        c.exp_x2_until = c.exp_x2_until.max(now).saturating_add(
            (effect.exp_hours as u64)
                .saturating_mul(times as u64)
                .saturating_mul(HOUR_MS),
        );
        let (hours, minutes) = hours_minutes(exp_x2_left(c, now));
        out.notices.push(if count > 1 {
            InventoryNotice::ExpX2Many {
                item,
                count,
                hours,
                minutes,
            }
        } else {
            InventoryNotice::ExpX2 {
                item,
                hours,
                minutes,
            }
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
    consume(p, slot, times, out)
}

fn consume(p: &mut Player, slot: u8, times: u16, out: &mut Outcome) -> Result<(), GameError> {
    items::take_at(&mut p.bag, slot, times);
    out.bag_changed = true;
    Ok(())
}
