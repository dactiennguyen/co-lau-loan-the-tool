//! Lời gửi cho người chơi: dịch enum lời của core bằng `game_i18n` (docs/rules/i18n.md). Client chưa gửi ngôn ngữ nên
//! mọi kết nối dùng `game_i18n::DEFAULT_LOCALE`; khi có ngôn ngữ theo kết nối, chỉ đổi hàm này.

use game_core::action::{Msg, Translate};
use game_core::data::Catalog;

pub(crate) fn tr<M: Msg + ?Sized>(msg: &M) -> String {
    game_i18n::vi(msg)
}

/// `tr` cho hàm của core, storage phải ghi chữ vào database (thư Hệ Thống).
pub(crate) fn translate() -> Translate<'static> {
    fn any(msg: &dyn Msg) -> String {
        tr(msg)
    }
    &any
}

/// Tên món trong gói, kể cả hai loại tiền (món 40, 42): `game_i18n::item_name`.
pub(crate) fn item_name(cat: &Catalog, id: u32) -> String {
    game_i18n::item_name(game_i18n::DEFAULT_LOCALE, cat, id)
}
