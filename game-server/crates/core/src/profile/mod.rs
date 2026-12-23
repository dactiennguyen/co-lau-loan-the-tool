//! Đổi tên và Ngoại hình (docs/rules/profile.md): hai dòng nhóm "Nhân vật" của menu ba gạch, như game gốc
//! 1.2.0/1.2.1, trả bằng Kim, Xu hay Xu khóa [project đặt: giá, loại tiền, tắt bật]. Luật thuần ở đây; tên trùng do
//! database chặn (chỉ mục `characters_name`), gói và cập nhật người khác thấy: `game_server::handlers::profile`.

mod config;
mod messages;

pub use config::*;
pub use messages::{ProfileError, ProfileNotice};

use crate::action::{GameError, Outcome};
use crate::characters::{self, OptionRow};
use crate::data::Catalog;
use crate::model::{Appearance, Player};
use crate::wallet::{self, Currency};

/// Việc của gói Profile (c2s 340).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Action {
    /// Hỏi giá, bật tắt (trả ProfileInfo).
    Info = 0,
    Rename = 1,
    Look = 2,
}

impl Action {
    pub fn from_id(id: u8) -> Option<Self> {
        Some(match id {
            0 => Self::Info,
            1 => Self::Rename,
            2 => Self::Look,
            _ => return None,
        })
    }

    pub fn id(self) -> u8 {
        self as u8
    }
}

/// Các hàng của `Appearance` người chơi được đổi ở Ngoại hình, theo thứ tự trong gói: khuôn mặt, kiểu tóc, màu da, màu tóc.
/// Giới tính và hệ giữ nguyên.
pub const LOOK_ROWS: [OptionRow; 4] = [
    OptionRow::Face,
    OptionRow::Hair,
    OptionRow::Skin,
    OptionRow::HairColour,
];

/// Ngoại hình mới: `current` với bốn hàng của [`LOOK_ROWS`] thay bằng `look`.
pub fn with_look(current: &Appearance, look: [u8; 4]) -> Appearance {
    let mut a = *current;
    for (row, v) in LOOK_ROWS.iter().zip(look) {
        a[*row as usize] = v;
    }
    a
}

/// Đổi tên thành `new_name` (cùng luật tên của màn tạo nhân vật, `characters::check_name`) và trừ `rename_price` theo
/// `rename_currency`. Trả loại tiền và số đã trừ. Tên đã có người dùng thì database từ chối lúc ghi, cả việc không thành
/// (không trừ tiền).
pub fn rename(
    cat: &Catalog,
    p: &mut Player,
    new_name: &str,
    out: &mut Outcome,
) -> Result<(Currency, u64), GameError> {
    let r = &cat.profile;
    if !r.rename_enabled {
        return Err(ProfileError::RenameOff.into());
    }
    if let Some(e) = characters::check_name(new_name) {
        return Err(e.into());
    }
    let name = characters::normalize_name(new_name);
    // Chỉ đổi chữ hoa, thường ("abcde" thành "Abcde") vẫn là đổi.
    if name == p.character.name {
        return Err(ProfileError::SameName.into());
    }
    let (currency, price) = (r.rename_currency(), r.rename_price as u64);
    wallet::pay(&mut p.character, currency, price)?;
    p.character.name = name.clone();
    out.character_changed = true;
    out.notices.push(ProfileNotice::Renamed { name });
    Ok((currency, price))
}

/// Đổi khuôn mặt, kiểu tóc, màu da, màu tóc thành `look` (thứ tự của [`LOOK_ROWS`]) và trừ `look_price` theo
/// `look_currency`. Trả loại tiền và số đã trừ.
pub fn change_look(
    cat: &Catalog,
    p: &mut Player,
    look: [u8; 4],
    out: &mut Outcome,
) -> Result<(Currency, u64), GameError> {
    let r = &cat.profile;
    if !r.look_enabled {
        return Err(ProfileError::LookOff.into());
    }
    let next = with_look(&p.character.appearance, look);
    if let Some(e) = characters::check_appearance(&next) {
        return Err(e.into());
    }
    if next == p.character.appearance {
        return Err(ProfileError::SameLook.into());
    }
    let (currency, price) = (r.look_currency(), r.look_price as u64);
    wallet::pay(&mut p.character, currency, price)?;
    p.character.appearance = next;
    out.character_changed = true;
    out.notices.push(ProfileNotice::Looked);
    Ok((currency, price))
}

#[cfg(test)]
mod tests;
