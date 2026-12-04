//! Kỹ năng: học, Tẩy Kinh Đan. docs/rules/characters.md

use super::{InventoryError, InventoryNotice};
use crate::action::{GameError, Outcome};
use crate::data::Catalog;
use crate::model::Player;

/// Tẩy Kinh Đan: mọi kỹ năng về cấp 0, trả lại đủ điểm đã tốn cho từng cấp đã học. Kỹ năng không còn trong dữ
/// liệu thì giữ nguyên (không biết đã tốn bao nhiêu). docs/rules/characters.md#tẩy-điểm
pub fn reset_skills(cat: &Catalog, p: &mut Player) -> Result<u32, GameError> {
    let mut n: u32 = 0;
    let mut any = false;
    p.skills.retain(|s| {
        let Some(k) = cat.skill(s.skill_id) else {
            return true;
        };
        any = true;
        n = (1..=s.level).fold(n, |n, l| n.saturating_add(k.points.at(l)));
        false
    });
    if !any {
        return Err(InventoryError::NoSkillsLearned.into());
    }
    let c = &mut p.character;
    c.skill_points = c.skill_points.saturating_add(n);
    Ok(n)
}

/// docs/rules/characters.md#kỹ-năng-học
pub fn learn_skill(
    cat: &Catalog,
    p: &mut Player,
    skill_id: u32,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let k = cat
        .skill(skill_id)
        .ok_or(InventoryError::NoSuchSkill { skill: skill_id })?;
    let c = &mut p.character;
    if !k.fits(c.element) {
        return Err(InventoryError::WrongElement {
            skill: k.name.clone(),
        }
        .into());
    }
    let level_of = |id: u32| {
        p.skills
            .iter()
            .find(|s| s.skill_id == id)
            .map_or(0, |s| s.level)
    };
    if let Some(r) = k.requires.and_then(|r| cat.skill(r)) {
        if level_of(r.id) == 0 {
            return Err(InventoryError::LearnFirst {
                skill: r.name.clone(),
            }
            .into());
        }
    }
    let now = level_of(skill_id);
    if now >= k.max_level {
        return Err(InventoryError::SkillMaxed {
            skill: k.name.clone(),
        }
        .into());
    }
    let next = now + 1;
    let need = k.level.at(next);
    if c.level < need {
        return Err(InventoryError::LevelToLearn {
            need: need as u32,
            skill: k.name.clone(),
            next: next as u32,
        }
        .into());
    }
    let cost = k.points.at(next);
    if c.skill_points < cost {
        return Err(InventoryError::SkillPoints {
            cost,
            have: c.skill_points,
        }
        .into());
    }
    c.skill_points -= cost;
    match p.skills.iter_mut().find(|s| s.skill_id == skill_id) {
        Some(s) => s.level = next,
        None => {
            p.skills.push(crate::model::SkillLevel {
                skill_id,
                level: next,
            });
            p.skills.sort_by_key(|s| s.skill_id);
        }
    }
    out.notices.push(InventoryNotice::SkillLearned {
        skill: k.name.clone(),
        level: next as u32,
    });
    out.skills_changed = true;
    out.character_changed = true;
    Ok(())
}
