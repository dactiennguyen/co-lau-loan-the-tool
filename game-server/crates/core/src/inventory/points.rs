//! Điểm tiềm năng: cộng điểm, Tẩy Tủy Đan. docs/rules/characters.md

use super::{InventoryError, InventoryNotice};
use crate::action::{GameError, Outcome};
use crate::data::Catalog;
use crate::model::{Player, STATS};
use crate::stats;

/// Tẩy Tủy Đan: điểm đã cộng vào bốn tiềm năng về lại điểm chưa cộng; Thể Lực tự cộng theo cấp giữ nguyên.
/// Trả số điểm nhận lại. docs/rules/characters.md#tẩy-điểm
pub fn reset_points(cat: &Catalog, p: &mut Player) -> Result<u32, GameError> {
    let c = &mut p.character;
    let n: u32 = c.alloc.iter().map(|&v| v as u32).sum();
    if n == 0 {
        return Err(InventoryError::NoPointsSpent.into());
    }
    c.alloc = [0; 4];
    c.points = c.points.saturating_add(n);
    stats::clamp(cat, p);
    Ok(n)
}

pub fn add_points(
    p: &mut Player,
    stat: u8,
    count: u16,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let name = STATS.get(stat as usize).ok_or(InventoryError::NoSuchStat)?;
    if count == 0 {
        return Err(InventoryError::ZeroPoints.into());
    }
    let c = &mut p.character;
    if c.points < count as u32 {
        return Err(InventoryError::PointsLeft { left: c.points }.into());
    }
    let v = &mut c.alloc[stat as usize];
    // Cột database là SMALLINT.
    *v = v
        .checked_add(count)
        .filter(|&n| n <= i16::MAX as u16)
        .ok_or(InventoryError::StatMaxed)?;
    c.points -= count as u32;
    out.notices.push(InventoryNotice::PointsAdded {
        stat: name.to_string(),
        count: count as u32,
    });
    out.character_changed = true;
    Ok(())
}
