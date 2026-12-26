//! `[site]` của `data/world.toml`: cài đặt trang web. Luật: docs/rules/site.md

use serde::{Deserialize, Serialize};

use crate::data::Catalog;

/// Số ký tự nhiều nhất của một link.
pub const URL_MAX: usize = 300;
/// Số ký tự nhiều nhất của tiêu đề hộp thông báo.
pub const NOTICE_TITLE_MAX: usize = 60;
/// Số ký tự nhiều nhất của lời trong hộp thông báo.
pub const NOTICE_MAX: usize = 300;
/// Số ký tự nhiều nhất của tên một mốc đếm ngược.
pub const COUNTDOWN_TITLE_MAX: usize = 30;
/// Giờ Việt Nam so với UTC, giây: giờ mở của mốc đếm ngược ghi theo giờ Việt Nam.
const VN_OFFSET_SECS: i64 = 7 * 3600;

/// Sửa lúc chạy bằng khoá `site` của trang quản trị (`tuning::SITE`). Không khai `[site]`: mọi thứ mở, chưa có link nào
/// (nút tải và ba kênh Zalo, Facebook, Telegram ghi "Sắp ra mắt"; TikTok thêm sau nên mặc định ẩn), không có thông báo, không
/// đếm ngược.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct SiteRules {
    /// Tắt: trang web ẩn Đăng nhập, `POST /account/login` từ chối. Phiên đã đăng nhập vẫn dùng được tới khi hết hạn.
    pub login: bool,
    /// Tắt: trang web ẩn Đăng ký, `POST /account/register` từ chối. Đăng ký trong game không theo công tắc này.
    pub register: bool,
    /// Tắt: trang web ẩn mọi nút tải game và mục Tải game.
    pub downloads: bool,
    /// Link tải Android. Trống: nút Android trên web ghi "Sắp ra mắt", không bấm được.
    pub android_url: String,
    /// Link tải iOS (TestFlight hay App Store). Trống: nút ghi "Sắp ra mắt".
    pub ios_url: String,
    /// Link tải bản Windows. Trống: nút ghi "Sắp ra mắt".
    pub pc_url: String,
    /// Link tải bản macOS. Trống: nút ghi "Sắp ra mắt".
    pub mac_url: String,
    /// Mở nút tải Android. Tắt: nút ghi "Sắp ra mắt" như khi chưa có link (link vẫn giữ, API trả link trống). Mặc định
    /// bật (ô thêm 26/12): bản `site` đã lưu trước đó không có ô này thì nút theo link như cũ.
    pub android_show: bool,
    /// Mở nút tải iOS, như `android_show`.
    pub ios_show: bool,
    /// Mở nút tải Windows, như `android_show`.
    pub pc_show: bool,
    /// Mở nút tải macOS, như `android_show`.
    pub mac_show: bool,
    /// Hiện nhóm Zalo ở thanh Cộng đồng ghim trên đầu trang web và các chỗ khác. Tắt: trang web không có kênh này.
    pub zalo_show: bool,
    /// Link nhóm Zalo. Trống: kênh vẫn hiện nhưng ghi "Sắp ra mắt", không bấm được.
    pub zalo_url: String,
    /// Hiện trang Facebook.
    pub facebook_show: bool,
    /// Link trang Facebook. Trống: ghi "Sắp ra mắt".
    pub facebook_url: String,
    /// Hiện kênh Telegram.
    pub telegram_show: bool,
    /// Link kênh hay nhóm Telegram. Trống: ghi "Sắp ra mắt".
    pub telegram_url: String,
    /// Hiện kênh TikTok. Mặc định tắt (kênh thêm 25/12): bản `site` đã lưu trước đó không có ô này thì kênh vẫn ẩn.
    pub tiktok_show: bool,
    /// Link kênh TikTok. Trống: ghi "Sắp ra mắt".
    pub tiktok_url: String,
    /// Hiện hộp thông báo (modal) mỗi lần người chơi vào trang chủ (cả khi tải lại trang).
    pub notice_show: bool,
    /// Tiêu đề lớn của hộp, ví dụ "OPEN BETA".
    pub notice_title: String,
    /// Lời dưới tiêu đề, một đoạn; trống được.
    pub notice_text: String,
    /// Nút chính của hộp mở link này. Trống: nút chính dẫn vào nhóm Zalo (khi nhóm đang hiện và có link), không thì chỉ
    /// có nút Đóng.
    pub notice_url: String,
    /// Hiện mốc đếm ngược thứ nhất ở đầu trang chủ (ví dụ Open Test). Tới giờ mở thì trang web tự ẩn mốc.
    pub countdown1_show: bool,
    /// Tên mốc, ví dụ "Open Test".
    pub countdown1_title: String,
    /// Giờ mở theo giờ Việt Nam, dạng `2026-12-27T12:00`; trống khi chưa đặt.
    pub countdown1_at: String,
    /// Mốc thứ hai (ví dụ Open Alpha), như mốc thứ nhất.
    pub countdown2_show: bool,
    pub countdown2_title: String,
    pub countdown2_at: String,
}

impl Default for SiteRules {
    fn default() -> Self {
        SiteRules {
            login: true,
            register: true,
            downloads: true,
            android_url: String::new(),
            ios_url: String::new(),
            pc_url: String::new(),
            mac_url: String::new(),
            android_show: true,
            ios_show: true,
            pc_show: true,
            mac_show: true,
            zalo_show: true,
            zalo_url: String::new(),
            facebook_show: true,
            facebook_url: String::new(),
            telegram_show: true,
            telegram_url: String::new(),
            tiktok_show: false,
            tiktok_url: String::new(),
            notice_show: false,
            notice_title: String::new(),
            notice_text: String::new(),
            notice_url: String::new(),
            countdown1_show: false,
            countdown1_title: String::new(),
            countdown1_at: String::new(),
            countdown2_show: false,
            countdown2_title: String::new(),
            countdown2_at: String::new(),
        }
    }
}

impl SiteRules {
    /// Hộp thông báo đang hiện: tiêu đề và lời (đã bỏ khoảng trắng hai đầu); `None` khi tắt hay chưa có tiêu đề.
    pub fn notice(&self) -> Option<(&str, &str)> {
        let title = self.notice_title.trim();
        (self.notice_show && !title.is_empty()).then_some((title, self.notice_text.trim()))
    }

    /// Link tải trang web dùng cho từng nền tảng (Android, iOS, Windows, macOS): nền tảng đang tắt thì trống (nút ghi "Sắp
    /// ra mắt"), không thì đúng link đã đặt.
    pub fn download_urls(&self) -> [&str; 4] {
        fn shown(show: bool, url: &str) -> &str {
            if show {
                url
            } else {
                ""
            }
        }
        [
            shown(self.android_show, &self.android_url),
            shown(self.ios_show, &self.ios_url),
            shown(self.pc_show, &self.pc_url),
            shown(self.mac_show, &self.mac_url),
        ]
    }

    /// Hai mốc đếm ngược, kèm tiền tố tên trường: (tiền tố, bật, tên, giờ mở).
    fn countdown_slots(&self) -> [(&'static str, bool, &str, &str); 2] {
        [
            (
                "countdown1",
                self.countdown1_show,
                &self.countdown1_title,
                &self.countdown1_at,
            ),
            (
                "countdown2",
                self.countdown2_show,
                &self.countdown2_title,
                &self.countdown2_at,
            ),
        ]
    }

    /// Mốc đếm ngược đang bật, có tên và giờ mở đọc được: (tên đã bỏ khoảng trắng hai đầu, giờ mở tính bằng giây Unix),
    /// theo giờ mở tăng dần. Mốc đã qua giờ vẫn có: trang web so với giờ máy người xem rồi tự ẩn.
    pub fn countdowns(&self) -> Vec<(&str, i64)> {
        let mut out: Vec<(&str, i64)> = self
            .countdown_slots()
            .into_iter()
            .filter(|(_, show, ..)| *show)
            .filter_map(|(_, _, title, at)| Some((title.trim(), vn_time_to_unix(at)?)))
            .filter(|(title, _)| !title.is_empty())
            .collect();
        out.sort_by_key(|&(_, at)| at);
        out
    }

    /// Các link, kèm tên trường trong `[site]`.
    fn urls(&self) -> [(&'static str, &str); 9] {
        [
            ("android_url", &self.android_url),
            ("ios_url", &self.ios_url),
            ("pc_url", &self.pc_url),
            ("mac_url", &self.mac_url),
            ("zalo_url", &self.zalo_url),
            ("facebook_url", &self.facebook_url),
            ("telegram_url", &self.telegram_url),
            ("tiktok_url", &self.tiktok_url),
            ("notice_url", &self.notice_url),
        ]
    }
}

/// Link trang web hiện được: trống, hay `https://` có tên máy, không khoảng trắng, không ký tự điều khiển, không quá
/// `URL_MAX` ký tự. Trang web đặt link vào `href`, nên chỉ nhận `https` (không `javascript:`, `data:`…).
pub fn url_problem(url: &str) -> Option<String> {
    if url.is_empty() {
        return None;
    }
    if url.chars().count() > URL_MAX {
        return Some(format!("dài quá {URL_MAX} ký tự"));
    }
    if url.chars().any(|c| c.is_whitespace() || c.is_control()) {
        return Some("không được có khoảng trắng".into());
    }
    let Some(rest) = url.strip_prefix("https://") else {
        return Some("phải bắt đầu bằng https://".into());
    };
    let host = rest.split(['/', '?', '#']).next().unwrap_or("");
    if host.is_empty() || host.contains(['"', '\'', '<', '>', '\\', '@']) {
        return Some("thiếu tên trang sau https://".into());
    }
    if url.contains(['"', '<', '>', '\\']) {
        return Some("có ký tự không dùng được trong link".into());
    }
    None
}

/// Giờ Việt Nam dạng `YYYY-MM-DDTHH:MM` (như ô `datetime-local` của trình duyệt) ra giây Unix; sai dạng hay ngày không có
/// (31/02, 24:00) thì `None`.
pub fn vn_time_to_unix(s: &str) -> Option<i64> {
    let b = s.as_bytes();
    if b.len() != 16 || b[4] != b'-' || b[7] != b'-' || b[10] != b'T' || b[13] != b':' {
        return None;
    }
    let num = |r: std::ops::Range<usize>| -> Option<i64> {
        let part = s.get(r)?;
        if !part.bytes().all(|c| c.is_ascii_digit()) {
            return None;
        }
        part.parse().ok()
    };
    let (y, m, d, h, min) = (
        num(0..4)?,
        num(5..7)?,
        num(8..10)?,
        num(11..13)?,
        num(14..16)?,
    );
    let leap = (y % 4 == 0 && y % 100 != 0) || y % 400 == 0;
    let days_in = match m {
        1 | 3 | 5 | 7 | 8 | 10 | 12 => 31,
        4 | 6 | 9 | 11 => 30,
        2 if leap => 29,
        2 => 28,
        _ => return None,
    };
    if y < 2000 || d < 1 || d > days_in || h > 23 || min > 59 {
        return None;
    }
    // Số ngày từ 1/1/1970 (thuật toán days_from_civil của Howard Hinnant).
    let (yy, mm) = if m <= 2 { (y - 1, m + 9) } else { (y, m - 3) };
    let era = yy.div_euclid(400);
    let yoe = yy - era * 400;
    let doy = (153 * mm + 2) / 5 + d - 1;
    let doe = yoe * 365 + yoe / 4 - yoe / 100 + doy;
    let days = era * 146_097 + doe - 719_468;
    Some(days * 86_400 + h * 3600 + min * 60 - VN_OFFSET_SECS)
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.site;
    for (name, url) in r.urls() {
        if let Some(why) = url_problem(url) {
            out.push(format!("site: {name} {why}"));
        }
    }
    for (name, text, max) in [
        ("notice_title", &r.notice_title, NOTICE_TITLE_MAX),
        ("notice_text", &r.notice_text, NOTICE_MAX),
    ] {
        if text.chars().count() > max {
            out.push(format!("site: {name} tối đa {max} ký tự"));
        }
        if text.chars().any(|c| c.is_control()) {
            out.push(format!("site: {name} không xuống dòng"));
        }
    }
    if r.notice_show && r.notice_title.trim().is_empty() {
        out.push("site: bật thông báo cần có notice_title".into());
    }
    for (name, show, title, at) in r.countdown_slots() {
        if title.chars().count() > COUNTDOWN_TITLE_MAX {
            out.push(format!(
                "site: {name}_title tối đa {COUNTDOWN_TITLE_MAX} ký tự"
            ));
        }
        if title.chars().any(|c| c.is_control()) {
            out.push(format!("site: {name}_title không xuống dòng"));
        }
        if !at.is_empty() && vn_time_to_unix(at).is_none() {
            out.push(format!("site: {name}_at phải có dạng 2026-12-27T12:00"));
        }
        if show && title.trim().is_empty() {
            out.push(format!("site: bật {name} cần có {name}_title"));
        }
        if show && at.is_empty() {
            out.push(format!("site: bật {name} cần có {name}_at"));
        }
    }
}
