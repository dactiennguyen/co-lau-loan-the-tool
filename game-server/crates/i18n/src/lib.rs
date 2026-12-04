//! Lời hiển thị theo ngôn ngữ (docs/rules/i18n.md). Core chỉ tạo enum có khoá ([`Msg`]); server và admin gọi [`tr`].
//!
//! File: `locales/<nghiệp vụ>/<ngôn ngữ>.toml`, tên thư mục trùng `docs/rules/<nghiệp vụ>.md`, mọi khoá trong file bắt
//! đầu bằng tên thư mục. Ngôn ngữ mặc định và dự phòng: tiếng Việt. File được nhúng vào binary lúc build.

use game_core::action::{Msg, Translate};
use game_core::common::Quality;
use game_core::data::Catalog;
use game_core::wallet::Currency;

rust_i18n::i18n!("locales", fallback = "vi");

/// Ngôn ngữ của mọi lời hiện nay (client chưa gửi ngôn ngữ, docs/rules/i18n.md#thêm-ngôn-ngữ).
pub const DEFAULT_LOCALE: &str = "vi";

/// Câu của `msg` ở `locale`; thiếu câu ở `locale` thì lấy tiếng Việt.
pub fn tr<M: Msg + ?Sized>(locale: &str, msg: &M) -> String {
    let text = rust_i18n::t!(msg.key(), locale = locale);
    let mut args = msg.args();
    // Tham số là lời khác: dịch cùng ngôn ngữ trước.
    args.extend(
        msg.nested()
            .into_iter()
            .map(|(name, m)| (name, tr(locale, m.as_ref()))),
    );
    if args.is_empty() {
        return text.into_owned();
    }
    let (keys, values): (Vec<&str>, Vec<String>) = args.into_iter().unzip();
    rust_i18n::replace_patterns(&text, &keys, &values)
}

/// `tr` ở ngôn ngữ mặc định.
pub fn vi<M: Msg + ?Sized>(msg: &M) -> String {
    tr(DEFAULT_LOCALE, msg)
}

/// `vi` dạng `Translate` cho hàm của core, storage phải ghi chữ vào database (thư Hệ Thống admin gửi).
pub fn translate_vi() -> Translate<'static> {
    fn any(msg: &dyn Msg) -> String {
        vi(msg)
    }
    &any
}

/// Tên món như người chơi thấy (đồ rơi, đồ trên đất, lật thẻ): món 40 Xu, 41 Xu khóa, 42 Lượng (`wallet::MONEY_*`) là
/// tên tiền `names.currency.*`, món khác là tên trong world.toml.
pub fn item_name(locale: &str, cat: &Catalog, id: u32) -> String {
    match Currency::of_item(id) {
        Some(c) => tr(locale, &c),
        None => cat.item_name(id),
    }
}

/// Tên phẩm chất theo mã (admin); mã lạ là `names.quality.unknown`.
pub fn quality_name(locale: &str, id: u8) -> String {
    struct Unknown;
    impl Msg for Unknown {
        fn key(&self) -> &'static str {
            "names.quality.unknown"
        }
    }
    match Quality::from_id(id) {
        Some(q) => tr(locale, &q),
        None => tr(locale, &Unknown),
    }
}

#[cfg(test)]
mod tests;
