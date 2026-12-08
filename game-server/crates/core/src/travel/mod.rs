//! Đổi bản đồ: qua cổng, Bản đồ thế giới; khoá theo cấp, theo nhiệm vụ, map chưa mở, cổng bị chặn.
//! Luật: docs/rules/movement.md#khoá-bản-đồ. Số đo của game gốc: docs/app/map-travel.md.
//! Hàm chỉ đổi `Player` và `Outcome`; server chạy chúng trong `Store::update_player` (một transaction).

use crate::action::{GameError, Outcome};
use crate::data::{Catalog, PortalKind, PORTAL_RANGE};
use crate::events::{self, GameEvent};
use crate::model::Player;

mod messages;
pub use messages::TravelError;

/// Kết quả một lần qua cổng được.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Passage {
    /// Đã sang bản đồ mới (`Outcome` có thay đổi nhiệm vụ nếu bước Đến xong).
    Moved,
    /// Biển dẫn tới Bản đồ thế giới: không đổi chỗ, server gửi WorldMap để client mở bảng.
    WorldMap,
}

/// Nhân vật đã nhận nhiệm vụ `quest` (đang làm hay đã xong). Nhiệm vụ chính nối nhau, nên đây cũng là "nhiệm vụ chính
/// đang làm có mã ≥ `quest`".
pub fn has_quest(p: &Player, quest: u32) -> bool {
    quest == 0 || p.quests.iter().any(|s| s.quest_id == quest)
}

/// Nhân vật vào được bản đồ thuộc một vùng của Bản đồ thế giới không (vùng mở, đủ cấp của vùng, đã nhận nhiệm vụ mở vùng),
/// cùng luật với [`use_portal`] và [`enter_region`]. Bản đồ không thuộc vùng nào: không.
pub fn can_enter(cat: &Catalog, p: &Player, map: u16) -> bool {
    cat.world_map
        .region(map)
        .is_some_and(|r| refusal(cat, p, map, r.level).is_none())
}

/// Thứ tự kiểm như game gốc: chưa mở, rồi cấp, rồi nhiệm vụ (S3 cấp 79 nhận lời cấp 80 của Tam Khê dù chưa tới nhiệm vụ;
/// MP1 cấp 98 nhận lời cấp 100 của Nguyệt Đàm; HB1 nhận "chưa mở" ở M16, M17). `level` là cấp phải đạt: `min_level` của
/// cổng khi đi bằng cổng, cấp của dòng khi đi bằng Bản đồ thế giới (dữ liệu bắt hai số bằng nhau).
fn refusal(cat: &Catalog, p: &Player, map: u16, level: u16) -> Option<TravelError> {
    let region = cat.world_map.region(map);
    if region.is_some_and(|r| r.closed) {
        return Some(TravelError::Closed);
    }
    if p.character.level < level {
        return Some(TravelError::Level {
            level,
            map: cat.map_name(map),
        });
    }
    if region.is_some_and(|r| !has_quest(p, r.quest)) {
        return Some(TravelError::Quest);
    }
    None
}

/// Dòng `row` của Bản đồ thế giới có khoá với nhân vật này không (cờ khoá của `s2c/11 "M99"`): khoá khi chưa mở, thiếu
/// cấp hay thiếu nhiệm vụ. Khớp mọi gói "M99" đã bắt (13 gói, 8 nhân vật, docs/app/map-travel.md#map-nào-khoá-khoá-thế-nào).
pub fn row_locked(cat: &Catalog, p: &Player, row: u8) -> bool {
    match cat.world_map.row(row) {
        None => true,
        Some(r) => refusal(cat, p, r.map, r.level).is_some(),
    }
}

/// Các dòng của Bản đồ thế giới: `(cấp, khoá)`.
pub fn rows(cat: &Catalog, p: &Player) -> Vec<(u16, bool)> {
    (0..cat.world_map.rows().min(u8::MAX as usize))
        .map(|row| {
            let level = cat.world_map.row(row as u8).map_or(0, |r| r.level);
            (level, row_locked(cat, p, row as u8))
        })
        .collect()
}

/// Dòng của bản đồ đang đứng, nếu bản đồ có trên Bản đồ thế giới.
pub fn current_row(cat: &Catalog, p: &Player) -> Option<u8> {
    let map = p.character.map;
    cat.world_map
        .region(map)
        .and_then(|r| u8::try_from(r.map.checked_sub(1)?).ok())
}

/// Qua cổng `id` (UsePortal, như `c2s/13 (map, mã cổng)` của game gốc): phải đứng trong 2 ô quanh cổng.
pub fn use_portal(
    cat: &Catalog,
    p: &mut Player,
    id: u32,
    out: &mut Outcome,
) -> Result<Passage, GameError> {
    let portal = cat.portal(id).ok_or(TravelError::NoPortal { id })?;
    let c = &p.character;
    if portal.map != c.map || !portal.reaches(c.x, c.y, PORTAL_RANGE) {
        return Err(TravelError::ComeCloser {
            portal: portal.name.clone(),
        }
        .into());
    }
    match portal.kind {
        PortalKind::WorldMap => return Ok(Passage::WorldMap),
        PortalKind::Closed => return Err(TravelError::Blocked.into()),
        PortalKind::Map => {}
    }
    if let Some(e) = refusal(cat, p, portal.to_map, portal.min_level) {
        return Err(e.into());
    }
    let entered = GameEvent::MapEntered {
        map: portal.to_map,
        x: portal.to_x,
        y: portal.to_y,
    };
    events::apply(cat, p, &entered, out);
    arrived(cat, p, out);
    Ok(Passage::Moved)
}

/// Vào thành trên Bản đồ thế giới (EnterRegion, như `c2s/13 ("M99", dòng)` của game gốc): từ bất cứ đâu tới chỗ đến chung
/// của mọi bản đồ ([`crate::data::WorldMapDef`]), kể cả bản đồ đang đứng.
pub fn enter_region(
    cat: &Catalog,
    p: &mut Player,
    row: u8,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let wm = &cat.world_map;
    let region = wm.row(row).ok_or(TravelError::Blocked)?;
    if let Some(e) = refusal(cat, p, region.map, region.level) {
        return Err(e.into());
    }
    if cat.map(region.map).is_none() {
        return Err(TravelError::Closed.into());
    }
    let entered = GameEvent::MapEntered {
        map: region.map,
        x: wm.arrive_x,
        y: wm.arrive_y,
    };
    events::apply(cat, p, &entered, out);
    arrived(cat, p, out);
    Ok(())
}

/// Vừa tới tầng Luyện Ngục mà chưa đeo nhẫn đủ tầng: game gốc báo ngay lúc vào (`s2c/1256`, LN1, HB1).
fn arrived(cat: &Catalog, p: &Player, out: &mut Outcome) {
    if let Some(n) = crate::luyen_nguc::arrival_notice(cat, p, p.character.map) {
        out.notices.push(n);
    }
}

#[cfg(test)]
mod tests;
