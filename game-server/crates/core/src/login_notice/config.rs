//! `[login_notice]` của `data/world.toml`: hộp thông báo ở màn Đăng nhập của game. Luật: docs/rules/login-notice.md

use serde::{Deserialize, Serialize};

use crate::data::Catalog;

/// Số ký tự nhiều nhất của tiêu đề hộp.
pub const TITLE_MAX: usize = 40;
/// Số ký tự nhiều nhất của lời trong hộp (tính cả dấu xuống dòng).
pub const TEXT_MAX: usize = 300;
/// Số dòng nhiều nhất của lời (hộp của game cao vừa chừng này dòng chữ cỡ 16).
pub const TEXT_LINES_MAX: usize = 8;

/// Sửa lúc chạy bằng khoá `login_notice` của trang quản trị (`tuning::LOGIN_NOTICE`). Không khai `[login_notice]`: tắt.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct LoginNoticeRules {
    /// Bật: game hiện hộp ở màn Đăng nhập. Tắt: server không gửi gì.
    pub show: bool,
    /// Tiêu đề của hộp; trống thì game ghi "Thông báo".
    pub title: String,
    /// Lời trong hộp, xuống dòng được (tối đa `TEXT_LINES_MAX` dòng). Bật mà trống lời thì không gửi.
    pub text: String,
}

impl LoginNoticeRules {
    /// Hộp đang hiện: tiêu đề và lời (đã bỏ khoảng trắng hai đầu, xuống dòng kiểu Windows về `\n`); `None` khi tắt hay
    /// chưa có lời.
    pub fn notice(&self) -> Option<(String, String)> {
        let text = self.text.replace("\r\n", "\n");
        let text = text.trim();
        (self.show && !text.is_empty()).then(|| (self.title.trim().to_string(), text.to_string()))
    }
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.login_notice;
    if r.title.chars().count() > TITLE_MAX {
        out.push(format!("login_notice: title tối đa {TITLE_MAX} ký tự"));
    }
    if r.title.chars().any(char::is_control) {
        out.push("login_notice: title không xuống dòng".into());
    }
    let text = r.text.replace("\r\n", "\n");
    if text.chars().count() > TEXT_MAX {
        out.push(format!("login_notice: text tối đa {TEXT_MAX} ký tự"));
    }
    if text.chars().any(|c| c.is_control() && c != '\n') {
        out.push("login_notice: text có ký tự điều khiển".into());
    }
    if text.trim().lines().count() > TEXT_LINES_MAX {
        out.push(format!("login_notice: text tối đa {TEXT_LINES_MAX} dòng"));
    }
    if r.show && text.trim().is_empty() {
        out.push("login_notice: bật thông báo cần có text".into());
    }
}
