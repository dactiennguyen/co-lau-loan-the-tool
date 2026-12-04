//! Lời gửi cho người chơi: dịch enum lời của core bằng `game_i18n` (docs/rules/i18n.md). Client chưa gửi ngôn ngữ nên
//! mọi kết nối dùng `game_i18n::DEFAULT_LOCALE`; khi có ngôn ngữ theo kết nối, chỉ đổi hàm này.

use game_core::action::Msg;

pub(crate) fn tr<M: Msg + ?Sized>(msg: &M) -> String {
    game_i18n::vi(msg)
}
