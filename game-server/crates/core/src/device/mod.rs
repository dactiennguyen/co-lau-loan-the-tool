//! Kiểm tra thiết bị (docs/rules/device.md): client tự kiểm root, jailbreak, giả lập, Frida, hook, debugger, công cụ
//! gian lận rồi gửi DeviceReport; server kiểm giới hạn (dữ liệu client gửi, không tin), lưu bản mới nhất của nhân vật và
//! mở cảnh báo `device_tamper` / `device_rooted`. Chỉ báo cho quản trị viên, không tự kick hay khoá tài khoản.

use serde_json::{json, Value};
use strum::EnumIter;

use crate::action::Msg;
use crate::alerts::{AlertRule, Found, Severity};
use crate::common::time::{DAY_MS, MINUTE_MS};

mod messages;
#[cfg(test)]
mod tests;

pub use messages::DeviceNotice;

/// Tối đa chừng này dòng bằng chứng trong một báo cáo; nhiều hơn là gói sai [project đặt].
pub const EVIDENCE_MAX: usize = 16;
/// Một dòng bằng chứng tối đa chừng này ký tự (dài hơn thì cắt) [project đặt].
pub const EVIDENCE_LEN: usize = 64;
/// Phiên bản app tối đa chừng này ký tự.
pub const VERSION_LEN: usize = 32;
/// Tên máy tối đa chừng này ký tự.
pub const MODEL_LEN: usize = 64;
/// Tên hệ điều hành tối đa chừng này ký tự.
pub const OS_LEN: usize = 64;
/// Mã máy: chừng này chữ số hex thường (128 bit đầu của SHA-256 client tính từ mã máy gốc; server không thấy mã gốc).
pub const DEVICE_ID_LEN: usize = 32;
/// Client kiểm lại mỗi chừng này giây (gửi trong DeviceCheck); chỉ gửi lại khi thấy cờ mới [project đặt].
pub const RECHECK_SECS: u16 = 300;
/// Hai báo cáo của một phiên cách nhau ít nhất chừng này; báo cáo sớm hơn bị bỏ, không trả lời [project đặt].
pub const REPORT_GAP_MS: u64 = MINUTE_MS;
/// Một phiên nhận tối đa chừng này báo cáo; sau đó bỏ [project đặt].
pub const REPORTS_PER_SESSION: u32 = 30;
/// Cảnh báo thiết bị đã bỏ qua còn được cập nhật (không mở cảnh báo mới) chừng này sau lần thấy cuối
/// (`AlertRule::span_ms`) [project đặt].
pub const ALERT_SPAN_MS: u64 = 7 * DAY_MS;

/// Một điều client thấy. Gói tin và database lưu bit `1 << id`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, PartialOrd, Ord, EnumIter)]
pub enum DeviceFlag {
    /// Android: có `su`, Magisk, KernelSU.
    Root,
    /// iOS: jailbreak (đường dẫn, ghi ngoài sandbox, scheme của Cydia/Sileo).
    Jailbreak,
    /// Máy ảo, giả lập (thuộc tính máy, file của giả lập).
    Emulator,
    /// Frida: thư viện trong tiến trình, luồng `gum-js-loop`, cổng 27042.
    Frida,
    /// Khung hook (Xposed, LSPosed, Substrate, ElleKit…) hay đầu hàm libc bị sửa.
    Hook,
    /// Có debugger gắn vào tiến trình.
    Debugger,
    /// Thư viện lạ nạp vào tiến trình (`DYLD_INSERT_LIBRARIES`, DLL trong thư mục tạm).
    InjectedLib,
    /// Tiến trình công cụ gian lận, debugger, bắt gói đang chạy (máy tính).
    CheatProcess,
    /// macOS tắt SIP.
    SipOff,
    /// Android: bản hệ điều hành build để debug (`ro.debuggable=1`, `test-keys`).
    SystemDebuggable,
    /// Lần kiểm trước chết giữa chừng (client thấy cờ chống crash còn đặt lúc mở app): phiên này client bỏ phần kiểm native,
    /// chỉ kiểm bằng file. Chỉ lưu, không cảnh báo.
    CheckCrashed,
}

/// Loại cảnh báo của một cờ.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum DeviceKind {
    /// Máy đã mở khoá hệ thống (root, jailbreak, giả lập…): chỉ báo quản trị viên.
    Rooted,
    /// Công cụ can thiệp vào game (Frida, hook, debugger…): báo quản trị viên và nhắc người chơi một lần mỗi phiên.
    Tamper,
    /// Thông tin về chính lần kiểm (`CheckCrashed`): chỉ lưu vào báo cáo, không cảnh báo, không nhắc.
    Info,
}

impl DeviceFlag {
    pub fn id(self) -> u8 {
        self as u8
    }

    pub fn bit(self) -> u32 {
        1 << self.id()
    }

    pub fn code(self) -> &'static str {
        match self {
            Self::Root => "root",
            Self::Jailbreak => "jailbreak",
            Self::Emulator => "emulator",
            Self::Frida => "frida",
            Self::Hook => "hook",
            Self::Debugger => "debugger",
            Self::InjectedLib => "injected_lib",
            Self::CheatProcess => "cheat_process",
            Self::SipOff => "sip_off",
            Self::SystemDebuggable => "system_debuggable",
            Self::CheckCrashed => "check_crashed",
        }
    }

    pub fn kind(self) -> DeviceKind {
        match self {
            Self::Root
            | Self::Jailbreak
            | Self::Emulator
            | Self::SipOff
            | Self::SystemDebuggable => DeviceKind::Rooted,
            Self::Frida | Self::Hook | Self::Debugger | Self::InjectedLib | Self::CheatProcess => {
                DeviceKind::Tamper
            }
            Self::CheckCrashed => DeviceKind::Info,
        }
    }

    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }

    /// Mọi bit đã biết; bit khác client gửi bị bỏ.
    pub fn known() -> u32 {
        Self::all().fold(0, |m, f| m | f.bit())
    }

    /// Các cờ có trong `bits`, theo thứ tự mã.
    pub fn of(bits: u32) -> Vec<Self> {
        Self::all().filter(|f| bits & f.bit() != 0).collect()
    }

    /// Bit của mọi cờ thuộc `kind`.
    pub fn mask(kind: DeviceKind) -> u32 {
        Self::all()
            .filter(|f| f.kind() == kind)
            .fold(0, |m, f| m | f.bit())
    }
}

impl Msg for DeviceFlag {
    fn key(&self) -> &'static str {
        match self {
            Self::Root => "admin.text.device_flag.root",
            Self::Jailbreak => "admin.text.device_flag.jailbreak",
            Self::Emulator => "admin.text.device_flag.emulator",
            Self::Frida => "admin.text.device_flag.frida",
            Self::Hook => "admin.text.device_flag.hook",
            Self::Debugger => "admin.text.device_flag.debugger",
            Self::InjectedLib => "admin.text.device_flag.injected_lib",
            Self::CheatProcess => "admin.text.device_flag.cheat_process",
            Self::SipOff => "admin.text.device_flag.sip_off",
            Self::SystemDebuggable => "admin.text.device_flag.system_debuggable",
            Self::CheckCrashed => "admin.text.device_flag.check_crashed",
        }
    }
}

/// Nền tảng client. Gói tin và database lưu `id()`; mã lạ là `Unknown`.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Hash, EnumIter)]
pub enum Platform {
    #[default]
    Unknown,
    Android,
    Ios,
    Windows,
    MacOs,
    Linux,
}

impl Platform {
    pub fn id(self) -> u8 {
        self as u8
    }

    pub fn from_id(v: u8) -> Self {
        Self::all().find(|p| p.id() == v).unwrap_or(Self::Unknown)
    }

    pub fn code(self) -> &'static str {
        match self {
            Self::Unknown => "unknown",
            Self::Android => "android",
            Self::Ios => "ios",
            Self::Windows => "windows",
            Self::MacOs => "macos",
            Self::Linux => "linux",
        }
    }

    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }
}

impl Msg for Platform {
    fn key(&self) -> &'static str {
        match self {
            Self::Unknown => "admin.text.device_platform.unknown",
            Self::Android => "admin.text.device_platform.android",
            Self::Ios => "admin.text.device_platform.ios",
            Self::Windows => "admin.text.device_platform.windows",
            Self::MacOs => "admin.text.device_platform.macos",
            Self::Linux => "admin.text.device_platform.linux",
        }
    }
}

/// Một báo cáo đã làm sạch (`DeviceReport::new`): cờ chỉ còn bit đã biết, chữ bỏ ký tự điều khiển và cắt theo giới hạn.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct DeviceReport {
    pub platform: Platform,
    /// Cờ thấy (`DeviceFlag::bit`).
    pub flags: u32,
    /// Cờ đã kiểm được (kiểm hỏng hay nền tảng không có thì không có bit: "chưa biết", không phải "sạch").
    pub checked: u32,
    pub app_version: String,
    pub model: String,
    /// Hệ điều hành và phiên bản (`Android OS 14 / API-34`, `iOS 17.5`).
    pub os: String,
    /// Mã máy đã băm (`device_id`); rỗng khi client không đọc được.
    pub device_id: String,
    /// Bằng chứng ngắn (`maps:frida-agent`, `port:27042`…), không trùng, tối đa `EVIDENCE_MAX` dòng.
    pub evidence: Vec<String>,
}

/// Mã máy client gửi: đúng `DEVICE_ID_LEN` chữ số hex (đổi về chữ thường); khác thì rỗng.
pub fn device_id(s: &str) -> String {
    let s = s.trim();
    if s.len() == DEVICE_ID_LEN && s.bytes().all(|b| b.is_ascii_hexdigit()) {
        s.to_ascii_lowercase()
    } else {
        String::new()
    }
}

/// Bỏ ký tự điều khiển, khoảng trắng hai đầu, cắt còn `max` ký tự.
pub fn clean(s: &str, max: usize) -> String {
    s.chars()
        .filter(|c| !c.is_control())
        .collect::<String>()
        .trim()
        .chars()
        .take(max)
        .collect()
}

impl DeviceReport {
    /// Làm sạch báo cáo vừa đọc từ gói. `None` khi có quá `EVIDENCE_MAX` dòng bằng chứng (client đúng không gửi thế).
    pub fn new(
        platform: u8,
        flags: u32,
        checked: u32,
        app_version: &str,
        model: &str,
        evidence: &[String],
    ) -> Option<Self> {
        if evidence.len() > EVIDENCE_MAX {
            return None;
        }
        let mut lines: Vec<String> = Vec::new();
        for e in evidence {
            let e = clean(e, EVIDENCE_LEN);
            if !e.is_empty() && !lines.contains(&e) {
                lines.push(e);
            }
        }
        let known = DeviceFlag::known();
        Some(Self {
            platform: Platform::from_id(platform),
            flags: flags & known,
            checked: (checked | flags) & known,
            app_version: clean(app_version, VERSION_LEN),
            model: clean(model, MODEL_LEN),
            os: String::new(),
            device_id: String::new(),
            evidence: lines,
        })
    }

    /// Thêm hệ điều hành và mã máy đã băm (làm sạch như `new`; mã máy sai dạng thành rỗng).
    pub fn with_machine(mut self, os: &str, id: &str) -> Self {
        self.os = clean(os, OS_LEN);
        self.device_id = device_id(id);
        self
    }

    /// Báo cáo không kèm kết quả kiểm (công tắc `device_checks` tắt, client chỉ gửi thông tin máy).
    pub fn scanned(&self) -> bool {
        self.checked != 0
    }

    /// Cờ thuộc `kind`.
    pub fn bits(&self, kind: DeviceKind) -> u32 {
        self.flags & DeviceFlag::mask(kind)
    }

    /// Có công cụ can thiệp: nhắc người chơi (một lần mỗi phiên).
    pub fn tampered(&self) -> bool {
        self.bits(DeviceKind::Tamper) != 0
    }

    /// Bằng chứng cảnh báo (trang quản trị đọc các trường này, docs/rules/admin.md#cảnh-báo-bất-thường).
    pub fn evidence_json(&self, at: u64) -> Value {
        json!({
            "platform": self.platform.code(),
            "flags": DeviceFlag::of(self.flags).iter().map(|f| f.code()).collect::<Vec<_>>(),
            "checked": DeviceFlag::of(self.checked).iter().map(|f| f.code()).collect::<Vec<_>>(),
            "appVersion": self.app_version,
            "model": self.model,
            "os": self.os,
            "deviceId": self.device_id,
            "evidence": self.evidence,
            "at": at,
        })
    }
}

/// Bản mới nhất đã lưu của một nhân vật.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct DeviceRecord {
    pub character_id: i64,
    pub report: DeviceReport,
    /// Lần đầu và lần cuối nhận báo cáo (ms Unix).
    pub first_at: u64,
    pub at: u64,
    /// Số báo cáo đã nhận.
    pub reports: u32,
}

/// Giới hạn trong một phiên (một kết nối vào game): nhịp gửi, cảnh báo đã ghi, đã nhắc người chơi chưa.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Guard {
    last_at: Option<u64>,
    accepted: u32,
    /// Bit đã ghi cảnh báo trong phiên này.
    alerted: u32,
    warned: bool,
    identified: bool,
}

/// Việc server làm với một báo cáo đã nhận.
#[derive(Debug, Clone, PartialEq)]
pub struct Verdict {
    /// Cảnh báo cần ghi (`AlertStore::alert_record` với `ALERT_SPAN_MS`); rỗng khi phiên đã ghi đủ các cờ này.
    pub alerts: Vec<Found>,
    /// Nhắc người chơi `DeviceNotice::Tampered` (lần đầu trong phiên thấy công cụ can thiệp).
    pub warn: bool,
}

impl Guard {
    /// Nhận báo cáo lúc `now` không: lần đầu luôn nhận; sau đó cách lần nhận trước ít nhất `REPORT_GAP_MS` và chưa quá
    /// `REPORTS_PER_SESSION` lần.
    pub fn admit(&mut self, now: u64) -> bool {
        if self.accepted >= REPORTS_PER_SESSION {
            return false;
        }
        if self
            .last_at
            .is_some_and(|t| now.saturating_sub(t) < REPORT_GAP_MS)
        {
            return false;
        }
        self.last_at = Some(now);
        self.accepted += 1;
        true
    }

    /// Báo cáo đầu tiên của phiên: ghi thông tin máy vào dòng đăng nhập (`LoginUpdate::Device`). Chỉ đúng một lần mỗi phiên,
    /// kể cả khi công tắc kiểm tắt hay báo cáo bị `admit` bỏ.
    pub fn identify(&mut self) -> bool {
        !std::mem::replace(&mut self.identified, true)
    }

    /// Cảnh báo và lời nhắc cho báo cáo `r` của nhân vật `character_id`: mỗi loại một cảnh báo khi có cờ chưa ghi trong
    /// phiên (cùng loại, cùng cờ thì không ghi lại); nhắc người chơi một lần mỗi phiên.
    pub fn judge(&mut self, character_id: i64, r: &DeviceReport, now: u64) -> Verdict {
        let mut alerts = Vec::new();
        for (kind, rule) in [
            (DeviceKind::Tamper, AlertRule::DeviceTamper),
            (DeviceKind::Rooted, AlertRule::DeviceRooted),
        ] {
            let bits = r.bits(kind);
            if bits & !self.alerted == 0 {
                continue;
            }
            self.alerted |= bits;
            alerts.push(Found {
                rule,
                character_id,
                severity: severity(kind, bits),
                evidence: r.evidence_json(now),
            });
        }
        let warn = r.tampered() && !self.warned;
        self.warned |= warn;
        Verdict { alerts, warn }
    }

    /// Ghi cảnh báo `rule` của báo cáo `r` vào database bị lỗi: bỏ đánh dấu các cờ của loại đó để báo cáo sau còn cố ghi lại
    /// (cùng cờ trong `ALERT_SPAN_MS` thì `alert_record` gộp vào cảnh báo cũ, không thành hai dòng).
    pub fn alert_failed(&mut self, r: &DeviceReport, rule: AlertRule) {
        let kind = match rule {
            AlertRule::DeviceTamper => DeviceKind::Tamper,
            AlertRule::DeviceRooted => DeviceKind::Rooted,
            _ => return,
        };
        self.alerted &= !r.bits(kind);
    }
}

/// Mức: Frida, hook, thư viện lạ là Cao; debugger, công cụ gian lận là Vừa; máy mở khoá là Thấp (nhiều người chơi thật
/// dùng máy root hay giả lập).
pub fn severity(kind: DeviceKind, bits: u32) -> Severity {
    match kind {
        DeviceKind::Rooted | DeviceKind::Info => Severity::Low,
        DeviceKind::Tamper => {
            let high =
                DeviceFlag::Frida.bit() | DeviceFlag::Hook.bit() | DeviceFlag::InjectedLib.bit();
            if bits & high != 0 {
                Severity::High
            } else {
                Severity::Medium
            }
        }
    }
}
