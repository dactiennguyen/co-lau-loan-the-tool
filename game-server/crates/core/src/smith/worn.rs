//! Cánh, cải trang đang mặc ở tab Hành trang của Pháp sư (chủ game 29/12; game gốc phải cởi ra): Nâng cấp [Thường],
//! [Cẩn thận], Tự chọn đá và Tẩy cánh, cải trang nhận món đang mặc, không phải cởi ra. Gói tin giữ nguyên: ô món vẫn là `u8`,
//! ô túi luôn dưới `items::BAG_MAX`, nên món đang mặc lấy mã `WORN_BASE + chỉ số ô trang bị`. App cũ không gửi các mã này.
//! Luật: docs/rules/smith.md#đồ-đang-mặc.

use super::{gear_at, SmithError};
use crate::action::{CommonError, GameError, Outcome};
use crate::data::{Catalog, EquipSlot, ItemDef};
use crate::items;
use crate::model::{BagItem, Player};
use crate::stats;

/// Mã ô của món đang mặc: `WORN_BASE + EquipSlot::index()`.
pub const WORN_BASE: u8 = 200;
const _: () = assert!(WORN_BASE >= items::BAG_MAX);

/// Ô trang bị Pháp sư nhận khi đang mặc. Vũ khí, áo... vẫn phải cởi ra; thú cưng không nâng ở Pháp sư.
pub const WORN_TAKES: [EquipSlot; 2] = [EquipSlot::Wing, EquipSlot::Costume];

/// Mã ô app gửi cho món đang mặc ở ô `slot`.
pub fn worn_code(slot: EquipSlot) -> u8 {
    WORN_BASE + slot.index()
}

/// Chỉ số ô trang bị của mã `code`; `None`: ô túi.
fn worn_index(code: u8) -> Option<u8> {
    code.checked_sub(WORN_BASE)
}

/// Như `gear_at`, nhận thêm mã của cánh, cải trang đang mặc. Món trả về mang ô là `code`.
pub(super) fn gear_or_worn_at<'a>(
    cat: &'a Catalog,
    p: &Player,
    code: u8,
) -> Result<(BagItem, &'a ItemDef), GameError> {
    let Some(i) = worn_index(code) else {
        return gear_at(cat, p, code);
    };
    let b = piece_at(p, code).ok_or(CommonError::SlotEmpty)?;
    let def = cat
        .item(b.item_id)
        .filter(|d| {
            d.equip
                .as_ref()
                .is_some_and(|q| q.slot.index() == i && WORN_TAKES.contains(&q.slot))
        })
        .ok_or(SmithError::NotSuitable)?;
    Ok((b, def))
}

/// Món ô `code`: ô túi, hay món đang mặc ở ô trang bị của mã (chưa xét loại món), mang ô là `code`.
pub(super) fn piece_at(p: &Player, code: u8) -> Option<BagItem> {
    match worn_index(code) {
        None => items::at(&p.bag, code),
        Some(i) => p
            .equipment
            .iter()
            .find(|e| e.slot == i)
            .map(|e| BagItem::unequipped(code, e)),
    }
}

/// Món ô `code` (ô túi, hay cánh, cải trang đang mặc) cho bảng xem trước cấp sau.
pub(crate) fn upgrade_piece<'a>(
    cat: &'a Catalog,
    p: &Player,
    code: u8,
) -> Option<(BagItem, &'a ItemDef)> {
    match worn_index(code) {
        None => {
            let b = items::at(&p.bag, code)?;
            Some((b, cat.item(b.item_id)?))
        }
        Some(_) => gear_or_worn_at(cat, p, code).ok(),
    }
}

/// Ghi cấp +, khoá, mã bốc của món Pháp sư vừa đổi về chỗ của nó: ô túi, hay ô trang bị (chỉ số nhân vật đổi theo).
pub(super) fn put_back(
    cat: &Catalog,
    p: &mut Player,
    b: &BagItem,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let Some(i) = worn_index(b.slot) else {
        let it = p
            .bag
            .iter_mut()
            .find(|x| x.slot == b.slot)
            .ok_or(CommonError::SlotEmpty)?;
        (it.plus, it.locked, it.roll) = (b.plus, b.locked, b.roll);
        out.bag_changed = true;
        return Ok(());
    };
    let e = p
        .equipment
        .iter_mut()
        .find(|e| e.slot == i)
        .ok_or(CommonError::SlotEmpty)?;
    (e.plus, e.locked, e.roll) = (b.plus, b.locked, b.roll);
    // Tẩy có thể bớt dòng Máu, Nội lực: máu đang có không vượt mức mới.
    stats::clamp(cat, p);
    out.equipment_changed = true;
    out.character_changed = true;
    Ok(())
}
