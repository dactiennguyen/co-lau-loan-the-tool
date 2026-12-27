//! `[package_guard]` của `data/world.toml`: các nhóm app nguy hiểm của Android và iOS. Luật: docs/rules/package-guard.md

use std::net::IpAddr;

use serde::{Deserialize, Serialize};

use crate::data::Catalog;
use crate::device::Platform;

/// Số nhóm nhiều nhất của một nền tảng.
pub const GROUPS_MAX: usize = 20;
/// Số gói nhiều nhất của một nhóm.
pub const PACKAGES_MAX: usize = 50;
/// Số ký tự nhiều nhất của một tên gói Android (Android cho tới 255, gói thật ngắn hơn nhiều).
pub const PACKAGE_LEN: usize = 100;
/// Số ký tự nhiều nhất của một tên đường dẫn iOS.
pub const SCHEME_LEN: usize = 64;
/// Số ký tự nhiều nhất của tên nhóm (chỉ trang quản trị thấy).
pub const NAME_MAX: usize = 40;
/// Số ký tự nhiều nhất của lời nhắn (tính cả dấu xuống dòng).
pub const MESSAGE_MAX: usize = 200;
/// Số dòng nhiều nhất của lời nhắn.
pub const MESSAGE_LINES_MAX: usize = 6;
/// Số tên gói nhiều nhất trong một PackageReport; nhiều hơn là gói sai.
pub const REPORT_MAX: usize = 64;
/// Số byte nhiều nhất của danh sách một nền tảng trong PackageCheck (`check_bytes`); khung gói tin tối đa 64 KiB
/// (`protocol::MAX_FRAME`), mỗi phần đều trong giới hạn mà cộng lại vẫn có thể vượt.
pub const CHECK_BYTES_MAX: usize = 48 * 1024;
/// Một kết nối gửi quá chừng này PackageReport thì các báo cáo sau chỉ thay danh sách gói của kết nối (đăng nhập, vào game
/// vẫn so với danh sách mới nhất), không ghi `package_hits` lúc nhận nữa (client quét lại mỗi lần quay lại game).
pub const REPORTS_PER_CONN: u32 = 20;

/// Sửa lúc chạy bằng khoá `package_guard` của trang quản trị (`tuning::PACKAGE_GUARD`). Không khai `[package_guard]`: tắt,
/// không nhóm nào.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct PackageGuardRules {
    /// Công tắc chung. Tắt: server không gửi PackageCheck, bỏ mọi PackageReport, không chặn ai.
    pub enabled: bool,
    /// Nhóm của Android: `packages` là tên gói (`com.example.app`).
    pub android: Vec<PackageGroup>,
    /// Nhóm của iOS: `packages` là tên đường dẫn (`cydia` cho `cydia://`), chữ thường. iOS chỉ trả lời cho đường dẫn đã khai
    /// sẵn trong bản game (`LSApplicationQueriesSchemes`).
    pub ios: Vec<PackageGroup>,
}

/// Một nhóm gói cùng lời nhắn.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct PackageGroup {
    /// Tên nhóm, chỉ trang quản trị thấy.
    pub name: String,
    /// Cho vào game: game hiện lời nhắn có nút OK. Không: hộp không có nút, server từ chối đăng nhập và vào game.
    pub allow: bool,
    /// Lời nhắn game hiện khi máy có một gói của nhóm (xuống dòng được).
    pub message: String,
    pub packages: Vec<String>,
}

/// Một nhóm gửi trong PackageCheck.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct CheckGroup {
    pub message: String,
    pub allow: bool,
    pub packages: Vec<String>,
}

/// Một nhóm có gói khớp: tên nhóm, cho vào hay không, các gói khớp (theo thứ tự trong nhóm). Lưu trong `package_hits`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
pub struct HitGroup {
    pub name: String,
    pub allow: bool,
    pub packages: Vec<String>,
}

/// Kết quả so báo cáo của client với cấu hình đang dùng.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Verdict {
    pub groups: Vec<HitGroup>,
    /// Có nhóm khớp không cho vào game.
    pub blocked: bool,
    /// Lời nhắn của các nhóm khớp không cho vào game, cách nhau một dòng trống (câu từ chối đăng nhập).
    pub refusal: String,
}

impl Verdict {
    /// Có nhóm nào khớp.
    pub fn found(&self) -> bool {
        !self.groups.is_empty()
    }
}

fn message_of(s: &str) -> String {
    s.replace("\r\n", "\n").trim().to_string()
}

impl PackageGuardRules {
    /// Nhóm của nền tảng; nền tảng khác Android, iOS: không nhóm nào.
    pub fn groups(&self, platform: Platform) -> &[PackageGroup] {
        match platform {
            Platform::Android => &self.android,
            Platform::Ios => &self.ios,
            _ => &[],
        }
    }

    /// Danh sách gửi trong PackageCheck: chỉ nhóm có gói, lời nhắn đã bỏ khoảng trắng hai đầu. `None` khi tắt hay nền tảng
    /// không có nhóm nào có gói (server không gửi gì).
    pub fn check(&self, platform: Platform) -> Option<Vec<CheckGroup>> {
        if !self.enabled {
            return None;
        }
        let groups: Vec<CheckGroup> = self
            .groups(platform)
            .iter()
            .filter(|g| !g.packages.is_empty())
            .map(|g| CheckGroup {
                message: message_of(&g.message),
                allow: g.allow,
                packages: g.packages.clone(),
            })
            .collect();
        (!groups.is_empty()).then_some(groups)
    }

    /// Số byte của danh sách nền tảng trong PackageCheck (bật hay tắt đều tính):
    /// `u8 n, n × (u16 + lời nhắn, u8 cho vào, u8 m, m × (u16 + gói))`.
    pub fn check_bytes(&self, platform: Platform) -> usize {
        1 + self
            .groups(platform)
            .iter()
            .filter(|g| !g.packages.is_empty())
            .map(|g| {
                2 + message_of(&g.message).len()
                    + 2
                    + g.packages.iter().map(|p| 2 + p.len()).sum::<usize>()
            })
            .sum::<usize>()
    }

    /// So các gói client báo là có trong máy với nhóm của nền tảng (cấu hình lúc nhận báo cáo, không phải lúc gửi
    /// PackageCheck): gói không thuộc nhóm nào bị bỏ. iOS so không phân biệt hoa thường. Tắt: không khớp gì.
    pub fn judge(&self, platform: Platform, found: &[String]) -> Verdict {
        let mut v = Verdict::default();
        if !self.enabled {
            return v;
        }
        let ios = platform == Platform::Ios;
        let same = |a: &str, b: &str| {
            if ios {
                a.eq_ignore_ascii_case(b)
            } else {
                a == b
            }
        };
        let mut refusal = Vec::new();
        for g in self.groups(platform) {
            let packages: Vec<String> = g
                .packages
                .iter()
                .filter(|p| found.iter().any(|f| same(f, p)))
                .cloned()
                .collect();
            if packages.is_empty() {
                continue;
            }
            if !g.allow {
                v.blocked = true;
                let m = message_of(&g.message);
                if !m.is_empty() && !refusal.contains(&m) {
                    refusal.push(m);
                }
            }
            v.groups.push(HitGroup {
                name: g.name.trim().to_string(),
                allow: g.allow,
                packages,
            });
        }
        v.refusal = refusal.join("\n\n");
        v
    }
}

/// Khoá của một máy trong `package_hits`: mã máy đã băm, hay `ip:<IP>` khi client không có mã máy.
pub fn device_key(device_id: &str, ip: IpAddr) -> String {
    if device_id.is_empty() {
        format!("ip:{ip}")
    } else {
        device_id.to_string()
    }
}

/// Tên gói Android hợp lệ: ít nhất hai đoạn cách nhau bằng dấu chấm, mỗi đoạn có chữ cái, chữ số, gạch dưới.
pub fn valid_android(p: &str) -> bool {
    p.len() <= PACKAGE_LEN
        && p.split('.').count() >= 2
        && p.split('.')
            .all(|s| !s.is_empty() && s.chars().all(|c| c.is_ascii_alphanumeric() || c == '_'))
}

/// Tên đường dẫn iOS hợp lệ (RFC 3986, chữ thường): chữ cái đầu, sau đó chữ cái, chữ số, `+`, `-`, `.`.
pub fn valid_scheme(p: &str) -> bool {
    let mut chars = p.chars();
    p.len() <= SCHEME_LEN
        && chars.next().is_some_and(|c| c.is_ascii_lowercase())
        && chars.all(|c| c.is_ascii_lowercase() || c.is_ascii_digit() || "+-.".contains(c))
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.package_guard;
    for (platform, kind, groups, valid) in [
        (
            "android",
            Platform::Android,
            &r.android,
            valid_android as fn(&str) -> bool,
        ),
        ("ios", Platform::Ios, &r.ios, valid_scheme),
    ] {
        if groups.len() > GROUPS_MAX {
            out.push(format!(
                "package_guard.{platform}: tối đa {GROUPS_MAX} nhóm"
            ));
        }
        let bytes = r.check_bytes(kind);
        if bytes > CHECK_BYTES_MAX {
            out.push(format!(
                "package_guard.{platform}: danh sách dài {bytes} byte, tối đa {CHECK_BYTES_MAX}: bớt gói hay lời nhắn"
            ));
        }
        for (i, g) in groups.iter().enumerate() {
            let at = format!("package_guard.{platform}[{}]", i + 1);
            let name = g.name.trim();
            if name.is_empty() {
                out.push(format!("{at}: cần tên nhóm"));
            }
            if name.chars().count() > NAME_MAX || name.chars().any(char::is_control) {
                out.push(format!("{at}: tên nhóm tối đa {NAME_MAX} ký tự, một dòng"));
            }
            if !name.is_empty() && groups[..i].iter().any(|o| o.name.trim() == name) {
                out.push(format!("{at}: tên nhóm \"{name}\" trùng"));
            }
            let message = message_of(&g.message);
            if message.is_empty() {
                out.push(format!("{at}: cần lời nhắn"));
            }
            if message.chars().count() > MESSAGE_MAX {
                out.push(format!("{at}: lời nhắn tối đa {MESSAGE_MAX} ký tự"));
            }
            if message.lines().count() > MESSAGE_LINES_MAX {
                out.push(format!("{at}: lời nhắn tối đa {MESSAGE_LINES_MAX} dòng"));
            }
            if message.chars().any(|c| c.is_control() && c != '\n') {
                out.push(format!("{at}: lời nhắn có ký tự điều khiển"));
            }
            if g.packages.len() > PACKAGES_MAX {
                out.push(format!("{at}: tối đa {PACKAGES_MAX} gói"));
            }
            for (k, p) in g.packages.iter().enumerate() {
                if !valid(p) {
                    out.push(format!("{at}: gói \"{p}\" sai dạng"));
                } else if g.packages[..k].contains(p) {
                    out.push(format!("{at}: gói \"{p}\" trùng"));
                }
            }
        }
    }
}

/// Một máy có gói khớp (bảng `package_hits`, mỗi máy một dòng), như trang quản trị xem.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct PackageHit {
    /// `device_key`: mã máy đã băm, hay `ip:<IP>`.
    pub device_key: String,
    pub platform: Platform,
    pub model: String,
    pub os: String,
    pub device_id: String,
    /// IP của lần gần nhất.
    pub ip: String,
    /// Tài khoản gần nhất đăng nhập (đúng mật khẩu hay mã ghi nhớ) trên máy khi có gói khớp; rỗng khi chưa ai đăng nhập.
    pub username: String,
    /// Các nhóm khớp ở lần gần nhất.
    pub groups: Vec<HitGroup>,
    /// Lần gần nhất có nhóm không cho vào game.
    pub blocked: bool,
    pub first_at: u64,
    pub at: u64,
    /// Số kết nối đã thấy gói khớp trên máy này.
    pub hits: u32,
}
