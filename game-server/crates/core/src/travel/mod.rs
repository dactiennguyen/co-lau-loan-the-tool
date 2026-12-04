//! Đổi bản đồ: qua cổng, Bản đồ thế giới; khoá theo cấp, theo nhiệm vụ, map chưa mở, cổng bị chặn.
//! Luật: docs/rules/movement.md#khoá-bản-đồ. Số đo của game gốc: docs/app/map-travel.md.
//! Hàm chỉ đổi `Player` và `Outcome`; server chạy chúng trong `Store::update_player` (một transaction).

use crate::action::Outcome;
use crate::data::{Catalog, PortalKind, PORTAL_RANGE};
use crate::model::Player;
use crate::quests;

/// Lời từ chối, đúng từng byte chữ của `s2c/1256` game gốc (captures MT1, HB1, MP1–MP3, B6).
pub const CLOSED: &str = "Khu vực này hiện tại chưa mở";
pub const QUEST: &str = "Bạn cần hoàn thành nhiệm vụ trước khi tới đây";
pub const BLOCKED: &str = "Không thể chuyển khu vực";

/// "Bạn phải đạt cấp 130 mới vào được Cổ Phong": tên là tên bản đồ đến.
pub fn level_text(level: u16, map_name: &str) -> String {
    format!("Bạn phải đạt cấp {level} mới vào được {map_name}")
}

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

/// Thứ tự kiểm như game gốc: chưa mở, rồi cấp, rồi nhiệm vụ (S3 cấp 79 nhận lời cấp 80 của Tam Khê dù chưa tới nhiệm vụ;
/// MP1 cấp 98 nhận lời cấp 100 của Nguyệt Đàm; HB1 nhận "chưa mở" ở M16, M17). `level` là cấp phải đạt: `min_level` của
/// cổng khi đi bằng cổng, cấp của dòng khi đi bằng Bản đồ thế giới (dữ liệu bắt hai số bằng nhau).
fn refusal(cat: &Catalog, p: &Player, map: u16, level: u16) -> Option<String> {
    let region = cat.world_map.region(map);
    if region.is_some_and(|r| r.closed) {
        return Some(CLOSED.to_string());
    }
    if p.character.level < level {
        return Some(level_text(level, &cat.map_name(map)));
    }
    if region.is_some_and(|r| !has_quest(p, r.quest)) {
        return Some(QUEST.to_string());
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
) -> Result<Passage, String> {
    let portal = cat
        .portal(id)
        .ok_or_else(|| format!("Không có cổng {id}"))?;
    let c = &p.character;
    if portal.map != c.map || !portal.reaches(c.x, c.y, PORTAL_RANGE) {
        return Err(format!("Hãy lại gần {} để đi qua", portal.name));
    }
    match portal.kind {
        PortalKind::WorldMap => return Ok(Passage::WorldMap),
        PortalKind::Closed => return Err(BLOCKED.to_string()),
        PortalKind::Map => {}
    }
    if let Some(e) = refusal(cat, p, portal.to_map, portal.min_level) {
        return Err(e);
    }
    quests::entered_map(cat, p, portal.to_map, portal.to_x, portal.to_y, out);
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
) -> Result<(), String> {
    let wm = &cat.world_map;
    let region = wm.row(row).ok_or_else(|| BLOCKED.to_string())?;
    if let Some(e) = refusal(cat, p, region.map, region.level) {
        return Err(e);
    }
    if cat.map(region.map).is_none() {
        return Err(CLOSED.to_string());
    }
    quests::entered_map(cat, p, region.map, wm.arrive_x, wm.arrive_y, out);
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
