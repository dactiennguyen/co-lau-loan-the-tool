//! Cảnh báo bất thường (docs/rules/admin.md#cảnh-báo-bất-thường): luật, ngưỡng (`[alerts]` của world.toml, sửa lúc chạy
//! bằng khoá cấu hình `alerts`) và cách tính từ số database đã gom. Server quét định kỳ (`game_server::alerts`), mỗi
//! (luật, nhân vật) một cảnh báo đang mở, lần quét sau cập nhật bằng chứng thay vì thêm dòng.

use std::collections::BTreeMap;

use serde::{Deserialize, Serialize};
use serde_json::{json, Value};
use strum::EnumIter;

use crate::action::Msg;
use crate::data::Catalog;
use crate::history::ActionKind;
use crate::wallet::{MONEY_KIM, MONEY_XU, MONEY_XU_KHOA};

/// Một giờ, ms.
pub const HOUR_MS: u64 = 3_600_000;
/// Ghi chú của quản trị viên tối đa chừng này ký tự.
pub const NOTE_MAX: usize = 500;
/// Luật Chơi liền xét các trận trong chừng này gần nhất.
pub const NONSTOP_WINDOW_MS: u64 = 24 * HOUR_MS;
/// Một trận giữ tối đa chừng này lần đo nhịp tay (`Pace::of`).
pub const PACE_SAMPLES: usize = 500;
/// Quá chừng này lượt thì xác suất đuôi tính xấp xỉ chuẩn thay vì chính xác (`tail_at_least`).
pub const EXACT_MAX: u64 = 3_000;

/// Luật cảnh báo. Database lưu `code()`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, PartialOrd, Ord, EnumIter)]
pub enum AlertRule {
    /// Lãi Xu, Xu khóa, Kim trong một giờ hay một ngày quá ngưỡng (không kể quản trị viên, Chợ trời, thư).
    Money,
    /// Nhận Xu, Xu khóa, Kim qua Chợ trời và thư trong một ngày quá ngưỡng.
    Transfer,
    /// EXP mỗi giờ gấp nhiều lần người cùng nhóm cấp.
    ExpRate,
    /// Tỉ lệ thành công của việc có tỉ lệ (Nâng cấp, Luyện đá…) cao bất thường so với tỉ lệ đã dùng.
    Lucky,
    /// Tài khoản cùng IP mua bán, gửi thư cho nhau.
    SameIp,
    /// Đi nước trong trận nhanh hơn tay người (gửi gói thẳng), hay đều tới từng ms khi không bật tự động của game.
    FastActions,
    /// Trận bật tự động của game mà trung vị nhịp tay dưới `auto_fast_ms`: tự động của game chờ ≥ 1 s sau khi bàn nhận
    /// nước (`BattleFlowSpec.Auto.MoveMs`), nhanh hơn thế là client sửa hay công cụ tăng tốc.
    AutoFast,
    /// Nước, kỹ năng, bình tới server sớm hơn hoạt cảnh tối thiểu client phải diễn (`shown`): game thật chưa mở lượt thì
    /// chưa gửi được, nên đây là bot gửi gói thẳng hay client đã sửa bỏ hoạt cảnh.
    TooEarly,
    /// Đánh tay liên tục, khoảng nghỉ giữa hai trận (kết thúc trận trước tới bắt đầu trận sau) đều và ngắn như máy: người
    /// chơi thật thỉnh thoảng dừng lại (nhặt đồ, xem túi, đi chỗ khác) nên 10% lần nghỉ dài nhất thường trên 12 s.
    GapRegular,
    /// Đánh tay rất nhiều trận mà không có báo cáo thiết bị (DeviceReport) nào: game thật bản mới gửi mỗi lần vào game, bot
    /// gửi gói thẳng hay client sửa thì không. Client cũ cũng không gửi nên chỉ xét người đánh rất nhiều.
    NoDevice,
    /// Server chặn nhiều bước đi (quá tốc, sai luật đi): sửa tốc độ, dịch chuyển.
    MoveReject,
    /// Đánh tay liền nhiều giờ không nghỉ (không kể trận lúc bật tự động của game).
    NonStop,
    /// Client báo công cụ can thiệp: Frida, hook, debugger, thư viện lạ, công cụ gian lận (`crate::device`). Ghi ngay khi
    /// nhận DeviceReport, không qua lần quét.
    DeviceTamper,
    /// Client báo máy đã mở khoá: root, jailbreak, giả lập, tắt SIP (`crate::device`). Ghi ngay khi nhận DeviceReport.
    DeviceRooted,
}

impl AlertRule {
    pub fn code(self) -> &'static str {
        match self {
            Self::Money => "money",
            Self::Transfer => "transfer",
            Self::ExpRate => "exp_rate",
            Self::Lucky => "lucky",
            Self::SameIp => "same_ip",
            Self::FastActions => "fast_actions",
            Self::AutoFast => "auto_fast",
            Self::TooEarly => "too_early",
            Self::GapRegular => "gap_regular",
            Self::NoDevice => "no_device",
            Self::MoveReject => "move_reject",
            Self::NonStop => "nonstop",
            Self::DeviceTamper => "device_tamper",
            Self::DeviceRooted => "device_rooted",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        Self::all().find(|r| r.code() == s)
    }

    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }

    /// Khoảng mà bằng chứng của luật trải ra: cảnh báo đã bỏ qua còn được cập nhật (không mở cảnh báo mới) chừng này
    /// sau lần thấy cuối, vì lần quét sau vẫn thấy đúng những dòng đó.
    pub fn span_ms(self, r: &AlertRules) -> u64 {
        match self {
            Self::Money | Self::Transfer => 24 * HOUR_MS,
            Self::ExpRate => r.exp_window_minutes as u64 * 60_000,
            Self::Lucky => r.lucky_window_hours as u64 * HOUR_MS,
            Self::SameIp => r.same_ip_window_hours as u64 * HOUR_MS,
            Self::FastActions
            | Self::AutoFast
            | Self::TooEarly
            | Self::GapRegular
            | Self::NoDevice => r.fast_window_hours as u64 * HOUR_MS,
            Self::MoveReject => r.move_window_hours as u64 * HOUR_MS,
            Self::NonStop => NONSTOP_WINDOW_MS,
            Self::DeviceTamper | Self::DeviceRooted => crate::device::ALERT_SPAN_MS,
        }
    }
}

impl Msg for AlertRule {
    fn key(&self) -> &'static str {
        match self {
            Self::Money => "admin.text.alert_rule.money",
            Self::Transfer => "admin.text.alert_rule.transfer",
            Self::ExpRate => "admin.text.alert_rule.exp_rate",
            Self::Lucky => "admin.text.alert_rule.lucky",
            Self::SameIp => "admin.text.alert_rule.same_ip",
            Self::FastActions => "admin.text.alert_rule.fast_actions",
            Self::AutoFast => "admin.text.alert_rule.auto_fast",
            Self::TooEarly => "admin.text.alert_rule.too_early",
            Self::GapRegular => "admin.text.alert_rule.gap_regular",
            Self::NoDevice => "admin.text.alert_rule.no_device",
            Self::MoveReject => "admin.text.alert_rule.move_reject",
            Self::NonStop => "admin.text.alert_rule.nonstop",
            Self::DeviceTamper => "admin.text.alert_rule.device_tamper",
            Self::DeviceRooted => "admin.text.alert_rule.device_rooted",
        }
    }
}

/// Mức. Database lưu `level()` (1–3) để sắp xếp.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, PartialOrd, Ord, EnumIter)]
pub enum Severity {
    Low,
    Medium,
    High,
}

impl Severity {
    pub fn level(self) -> u8 {
        match self {
            Self::Low => 1,
            Self::Medium => 2,
            Self::High => 3,
        }
    }

    pub fn from_level(v: u8) -> Self {
        match v {
            0 | 1 => Self::Low,
            2 => Self::Medium,
            _ => Self::High,
        }
    }

    pub fn code(self) -> &'static str {
        match self {
            Self::Low => "low",
            Self::Medium => "medium",
            Self::High => "high",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        Self::all().find(|r| r.code() == s)
    }

    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }
}

impl Msg for Severity {
    fn key(&self) -> &'static str {
        match self {
            Self::Low => "admin.text.severity.low",
            Self::Medium => "admin.text.severity.medium",
            Self::High => "admin.text.severity.high",
        }
    }
}

/// Trạng thái quản trị viên đặt. Database lưu `code()`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, PartialOrd, Ord, EnumIter)]
pub enum AlertStatus {
    /// Mới (chưa ai xem), hay đã xem mà lần quét sau thấy mức cao hơn.
    New,
    Seen,
    /// Bỏ qua: lần quét sau vẫn cập nhật bằng chứng nhưng không đổi trạng thái, không tính vào số mới.
    Ignored,
}

impl AlertStatus {
    pub fn code(self) -> &'static str {
        match self {
            Self::New => "new",
            Self::Seen => "seen",
            Self::Ignored => "ignored",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        Self::all().find(|r| r.code() == s)
    }

    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }
}

impl Msg for AlertStatus {
    fn key(&self) -> &'static str {
        match self {
            Self::New => "admin.text.alert_status.new",
            Self::Seen => "admin.text.alert_status.seen",
            Self::Ignored => "admin.text.alert_status.ignored",
        }
    }
}

/// `[alerts]` của world.toml. Ngưỡng 0 là tắt kiểm đó. Mặc định là số project đặt (không có trong game gốc).
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields, default)]
pub struct AlertRules {
    /// Tắt thì task không quét (vẫn bấm Quét ngay được).
    pub enabled: bool,
    /// Task quét mỗi chừng này phút (1–1440).
    pub scan_minutes: u32,
    /// Vượt ngưỡng từ chừng này lần trở lên thì mức tăng một bậc.
    pub high_multiple: f64,
    /// Lãi trong 1 giờ / 24 giờ, không kể nguồn `admin`, `market`, `mail`, `mail_send`.
    pub xu_hour: u64,
    pub xu_day: u64,
    pub xu_khoa_hour: u64,
    pub xu_khoa_day: u64,
    pub kim_hour: u64,
    pub kim_day: u64,
    /// Nhận qua Chợ trời và thư (`market`, `mail`, `mail_send`) trong 24 giờ.
    pub transfer_xu_day: u64,
    pub transfer_xu_khoa_day: u64,
    pub transfer_kim_day: u64,
    /// EXP (trận thắng và EXP ngoài trận, không kể quản trị viên) trong chừng này phút gần nhất (10–1440).
    pub exp_window_minutes: u32,
    /// So với phân vị này (50–99) của người khác cùng nhóm cấp.
    pub exp_percentile: u32,
    /// Gấp chừng này lần phân vị thì báo.
    pub exp_multiple: f64,
    /// Cần ít nhất chừng này người khác trong nhóm cấp mới so.
    pub exp_min_sample: u32,
    /// Nhóm cấp rộng chừng này cấp (cấp 1–5, 6–10… với 5).
    pub exp_level_band: u32,
    /// Ít hơn chừng này EXP trong khoảng thì không xét.
    pub exp_min: u64,
    /// Việc có tỉ lệ (1–99%) trong chừng này giờ gần nhất.
    pub lucky_window_hours: u32,
    /// Cần ít nhất chừng này lần.
    pub lucky_min_rows: u32,
    /// Báo khi xác suất được từng ấy lần thành công trở lên (theo tỉ lệ đã dùng) nhỏ hơn số này.
    pub lucky_max_p: f64,
    /// Mua bán, gửi thư trong chừng này giờ gần nhất, giữa tài khoản đã đăng nhập cùng IP trong cùng khoảng.
    pub same_ip_window_hours: u32,
    /// Ít nhất chừng này lần mua bán, gửi thư giữa hai người.
    pub same_ip_min_trades: u32,
    /// IP không tính (máy chung, proxy).
    pub same_ip_ignore: Vec<String>,
    /// Nhịp tay trong trận (`battle_log`) trong chừng này giờ gần nhất (1–168).
    pub fast_window_hours: u32,
    /// Trận có trung vị nhịp tay (từ lúc tới lượt tới lúc server nhận nước) dưới chừng này ms là trận nhanh.
    pub fast_react_ms: u32,
    /// Trận tay (không bật tự động của game) có độ lệch chuẩn nhịp tay dưới chừng này ms là trận đều như máy.
    pub regular_sd_ms: u32,
    /// Chỉ xét trận có ít nhất chừng này lần đo (≥ 2).
    pub fast_min_actions: u32,
    /// Báo khi có ít nhất chừng này trận nhanh, hay chừng này trận đều.
    pub fast_min_battles: u32,
    /// Trận bật tự động của game có trung vị nhịp tay dưới chừng này ms là trận tự động nhanh hơn game (0–5000, 0 là
    /// tắt). Tự động của game không nhanh hơn 1000 ms: dưới 1000 không bao giờ bắt nhầm, trên đó bắt cả tăng tốc nhẹ
    /// nhưng có thể bắt nhầm máy, mạng rất nhanh (người chơi thường 2,7–3,5 s).
    pub auto_fast_ms: u32,
    /// Chỉ xét trận tự động có ít nhất chừng này lần đo (≥ 2).
    pub auto_fast_min_actions: u32,
    /// Báo khi có ít nhất chừng này trận tự động nhanh trong `fast_window_hours` giờ.
    pub auto_fast_min_battles: u32,
    /// Báo khi trong `fast_window_hours` giờ có từ chừng này nước (nước, kỹ năng, bình) tới sớm hơn hoạt cảnh tối thiểu
    /// (`shown`) quá `too_early_margin_ms`; 0 là tắt.
    pub too_early_min_moves: u32,
    /// Nước tới sớm hơn hoạt cảnh tối thiểu quá chừng này ms mới tính là sớm (0–5000): bù làm tròn tick của client.
    pub too_early_margin_ms: u32,
    /// Báo khi trong `fast_window_hours` giờ có từ chừng này lần nghỉ giữa hai trận tay (0–`GAP_MAX_MS`) mà 90% lần nghỉ (phân
    /// vị 90) ngắn hơn `gap_p90_ms`; 0 là tắt.
    pub gap_min_battles: u32,
    /// Phân vị 90 của khoảng nghỉ giữa hai trận tay dưới chừng này ms là đều như máy (1000–60000).
    pub gap_p90_ms: u32,
    /// Báo khi trong `fast_window_hours` giờ đánh tay từ chừng này trận mà không có báo cáo thiết bị nào từ
    /// `NO_DEVICE_LOOKBACK_MS` trước đầu khoảng; 0 là tắt.
    pub no_device_min_battles: u32,
    /// Bước đi bị server chặn (Nhật ký `move_reject`) trong chừng này giờ gần nhất (1–168).
    pub move_window_hours: u32,
    /// Báo khi bị chặn từ chừng này bước trở lên.
    pub move_min_rejects: u32,
    /// Báo khi nhịp Ping cho thấy đồng hồ của client chạy nhanh từ chừng này đoạn trở lên; 0 là tắt.
    pub move_min_clock: u32,
    /// Báo khi đánh tay liền từ chừng này giờ trở lên (1–24) trong 24 giờ gần nhất.
    pub nonstop_hours: u32,
    /// Nghỉ giữa hai trận tay quá chừng này phút (1–240) là hết một đoạn liền.
    pub nonstop_gap_minutes: u32,
    /// Kiểm tra thiết bị (`crate::device`, docs/rules/device.md): tắt thì DeviceCheck lúc vào game báo client không kiểm, và
    /// server bỏ DeviceReport (công tắc từ xa, không cần bản client mới). Không theo `enabled` (đó chỉ là lần quét).
    pub device_checks: bool,
}

impl Default for AlertRules {
    fn default() -> Self {
        Self {
            enabled: true,
            scan_minutes: 10,
            high_multiple: 3.0,
            xu_hour: 5_000_000,
            xu_day: 30_000_000,
            xu_khoa_hour: 2_000_000,
            xu_khoa_day: 10_000_000,
            kim_hour: 1_000,
            kim_day: 5_000,
            transfer_xu_day: 20_000_000,
            transfer_xu_khoa_day: 10_000_000,
            transfer_kim_day: 5_000,
            exp_window_minutes: 60,
            exp_percentile: 95,
            exp_multiple: 3.0,
            exp_min_sample: 10,
            exp_level_band: 5,
            exp_min: 1_000,
            lucky_window_hours: 168,
            lucky_min_rows: 20,
            lucky_max_p: 1e-4,
            same_ip_window_hours: 72,
            same_ip_min_trades: 1,
            same_ip_ignore: Vec::new(),
            fast_window_hours: 24,
            fast_react_ms: 300,
            regular_sd_ms: 25,
            fast_min_actions: 5,
            fast_min_battles: 10,
            auto_fast_ms: 900,
            auto_fast_min_actions: 3,
            auto_fast_min_battles: 10,
            too_early_min_moves: 300,
            too_early_margin_ms: 300,
            gap_min_battles: 500,
            gap_p90_ms: 11_000,
            no_device_min_battles: 1_000,
            move_window_hours: 1,
            move_min_rejects: 60,
            move_min_clock: 2,
            nonstop_hours: 8,
            nonstop_gap_minutes: 10,
            device_checks: true,
        }
    }
}

impl AlertRules {
    /// (món tiền, tên ngắn, ngưỡng 1 giờ, ngưỡng 24 giờ, ngưỡng chuyển 24 giờ).
    fn money(&self) -> [(u32, &'static str, u64, u64, u64); 3] {
        [
            (
                MONEY_XU,
                "xu",
                self.xu_hour,
                self.xu_day,
                self.transfer_xu_day,
            ),
            (
                MONEY_XU_KHOA,
                "xuKhoa",
                self.xu_khoa_hour,
                self.xu_khoa_day,
                self.transfer_xu_khoa_day,
            ),
            (
                MONEY_KIM,
                "kim",
                self.kim_hour,
                self.kim_day,
                self.transfer_kim_day,
            ),
        ]
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.alerts;
    if !(1..=1440).contains(&r.scan_minutes) {
        out.push("alerts: scan_minutes cần 1–1440".into());
    }
    if !(r.high_multiple.is_finite() && r.high_multiple >= 1.0) {
        out.push("alerts: high_multiple cần ≥ 1".into());
    }
    if !(10..=1440).contains(&r.exp_window_minutes) {
        out.push("alerts: exp_window_minutes cần 10–1440".into());
    }
    if !(50..=99).contains(&r.exp_percentile) {
        out.push("alerts: exp_percentile cần 50–99".into());
    }
    if !(r.exp_multiple.is_finite() && r.exp_multiple >= 1.0) {
        out.push("alerts: exp_multiple cần ≥ 1".into());
    }
    if r.exp_min_sample == 0 {
        out.push("alerts: exp_min_sample cần ≥ 1".into());
    }
    if r.exp_level_band == 0 {
        out.push("alerts: exp_level_band cần ≥ 1".into());
    }
    // Lịch sử chỉ giữ GAME_LOG_DAYS ngày (mặc định 60); quá 90 ngày thì quét đọc cả bảng mà không có thêm dòng.
    if !(1..=2160).contains(&r.lucky_window_hours) {
        out.push("alerts: lucky_window_hours cần 1–2160".into());
    }
    if r.lucky_min_rows == 0 {
        out.push("alerts: lucky_min_rows cần ≥ 1".into());
    }
    if !(r.lucky_max_p > 0.0 && r.lucky_max_p < 1.0) {
        out.push("alerts: lucky_max_p cần trong (0, 1)".into());
    }
    if !(1..=2160).contains(&r.same_ip_window_hours) {
        out.push("alerts: same_ip_window_hours cần 1–2160".into());
    }
    if r.same_ip_min_trades == 0 {
        out.push("alerts: same_ip_min_trades cần ≥ 1".into());
    }
    if r.same_ip_ignore.iter().any(|ip| ip.trim().is_empty()) {
        out.push("alerts: same_ip_ignore có IP rỗng".into());
    }
    if !(1..=168).contains(&r.fast_window_hours) {
        out.push("alerts: fast_window_hours cần 1–168".into());
    }
    if r.fast_min_actions < 2 {
        out.push("alerts: fast_min_actions cần ≥ 2".into());
    }
    if r.fast_min_battles == 0 {
        out.push("alerts: fast_min_battles cần ≥ 1".into());
    }
    if r.auto_fast_ms > 5_000 {
        out.push("alerts: auto_fast_ms cần 0–5000".into());
    }
    if r.auto_fast_min_actions < 2 {
        out.push("alerts: auto_fast_min_actions cần ≥ 2".into());
    }
    if r.auto_fast_min_battles == 0 {
        out.push("alerts: auto_fast_min_battles cần ≥ 1".into());
    }
    if r.too_early_margin_ms > 5_000 {
        out.push("alerts: too_early_margin_ms cần 0–5000".into());
    }
    if !(1_000..=GAP_MAX_MS as u32).contains(&r.gap_p90_ms) {
        out.push("alerts: gap_p90_ms cần 1000–60000".into());
    }
    if !(1..=168).contains(&r.move_window_hours) {
        out.push("alerts: move_window_hours cần 1–168".into());
    }
    if r.nonstop_hours > 24 {
        out.push("alerts: nonstop_hours cần 0–24".into());
    }
    if !(1..=240).contains(&r.nonstop_gap_minutes) {
        out.push("alerts: nonstop_gap_minutes cần 1–240".into());
    }
}

// ---------- Số database gom sẵn ----------

/// Tổng được trừ mất của một loại tiền theo nguồn, trong 1 giờ và 24 giờ gần nhất (`item_log`, không có nguồn `admin`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct MoneyNet {
    pub character_id: i64,
    /// 40 Xu, 41 Xu khóa, 42 Kim.
    pub item_id: u32,
    pub source: String,
    pub hour: i64,
    pub day: i64,
}

/// EXP nhận được trong khoảng (trận thắng + EXP ngoài trận, không kể quản trị viên) và cấp hiện tại.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ExpGain {
    pub character_id: i64,
    pub level: u16,
    pub exp: i64,
}

/// Số lần làm một việc có tỉ lệ `rate` (1–99%) và số lần thành công.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct RatedGroup {
    pub character_id: i64,
    pub kind: ActionKind,
    pub rate: u32,
    pub rows: u64,
    pub successes: u64,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord)]
pub enum TradeVia {
    /// Tin Chợ trời đã bán: `from` người bán, `to` người mua.
    Market,
    /// Thư người chơi gửi: `from` người gửi, `to` người nhận.
    Mail,
}

/// Mua bán, thư giữa hai nhân vật có tài khoản đã đăng nhập cùng IP (gom theo cặp, cách).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct IpTrade {
    pub from: i64,
    pub from_name: String,
    pub to: i64,
    pub to_name: String,
    pub via: TradeVia,
    pub count: u64,
    /// Tổng giá tin bán bằng Xu (Chợ trời).
    pub xu: u64,
    /// Tổng giá tin bán bằng Kim (Chợ trời; chủ game chọn 13/12): không cộng vào `xu`.
    pub kim: u64,
    /// Tổng số món (thư).
    pub items: u64,
    /// IP chung (đã bỏ `same_ip_ignore`), theo thứ tự chữ.
    pub ips: Vec<String>,
    pub last_at: u64,
}

/// Nhịp tay trong một trận: từ lúc tới lượt người chơi (server gửi xong gói cuối của lượt trước) tới lúc server nhận nước,
/// kỹ năng, bình, ms. Đo ở server nên client không sửa được.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Pace {
    /// Số lần đo.
    pub actions: u32,
    pub min_ms: u32,
    pub median_ms: u32,
    /// Độ lệch chuẩn.
    pub sd_ms: u32,
    /// Số lần tới sớm hơn hoạt cảnh tối thiểu (`shown`) quá `too_early_margin_ms` (migration 0065; dòng cũ là 0).
    pub early: u32,
    /// Lần sớm nhất: hoạt cảnh tối thiểu trừ nhịp tay, ms (0 khi không có lần sớm).
    pub early_gap_ms: u32,
}

impl Pace {
    /// `None` khi không có lần đo nào.
    pub fn of(ms: &[u32]) -> Option<Self> {
        if ms.is_empty() {
            return None;
        }
        let mut v = ms.to_vec();
        v.sort_unstable();
        let n = v.len();
        let median = if n % 2 == 1 {
            v[n / 2]
        } else {
            ((v[n / 2 - 1] as u64 + v[n / 2] as u64) / 2) as u32
        };
        let mean = v.iter().map(|&x| x as f64).sum::<f64>() / n as f64;
        let var = v.iter().map(|&x| (x as f64 - mean).powi(2)).sum::<f64>() / n as f64;
        Some(Self {
            actions: n.min(u32::MAX as usize) as u32,
            min_ms: v[0],
            median_ms: median,
            sd_ms: var.sqrt().round().min(u32::MAX as f64) as u32,
            early: 0,
            early_gap_ms: 0,
        })
    }

    /// Đếm lần tới sớm: `floors[i]` là hoạt cảnh tối thiểu (ms) của lần đo `ms[i]`; sớm khi `ms[i] + margin_ms < floors[i]`.
    pub fn with_early(mut self, ms: &[u32], floors: &[u32], margin_ms: u32) -> Self {
        for (&m, &f) in ms.iter().zip(floors) {
            if m.saturating_add(margin_ms) < f {
                self.early += 1;
                self.early_gap_ms = self.early_gap_ms.max(f - m);
            }
        }
        self
    }
}

/// Hoạt cảnh tối thiểu client phải diễn trước khi mở lượt cho người chơi, tính theo tick 40 ms của máy trạng thái trận
/// (`games/.../BattleFlowSpec.cs`, docs/rules/admin.md#cảnh-báo-bất-thường). Chỉ lấy phần chắc chắn có (mỗi đợt ăn quân
/// chỉ tính `ClearWait`, bỏ thời gian rơi, chờ sau kỹ năng, bình) nên số này luôn nhỏ hơn thời gian thật: client đếm
/// tick theo đồng hồ, chậm (máy yếu, về nền) thì bỏ tick chứ không bao giờ diễn nhanh hơn.
pub mod shown {
    /// Một tick (`BattleFlowSpec.TickMs`).
    pub const TICK_MS: u32 = 40;
    /// Nước của người chơi: ít nhất một đợt ăn quân (`ClearWait` 8).
    pub const PLAYER_MOVE: u32 = 8;
    /// Một nước quái: biển lượt quái (`TurnWaitMob` 15) + con trỏ lướt (`Mob.GlidePause` 20) + đổi chỗ (`SwapWait` 4) + một
    /// đợt ăn quân (`ClearWait` 8).
    pub const MOB_MOVE: u32 = 15 + 20 + 4 + 8;
    /// Một kỹ năng của quái: biển lượt quái (`TurnWaitMob` 15).
    pub const MOB_CAST: u32 = 15;
    /// Trả lượt về người chơi sau lượt quái: biển lượt (`TurnWaitPlayer` 5).
    pub const TURN_BACK: u32 = 5;
}

/// Nhịp tay của một nhân vật trong khoảng: các trường đầu chỉ tính trận có ít nhất `fast_min_actions` lần đo, các trường
/// `auto_*` tính trận bật tự động có ít nhất `auto_fast_min_actions` lần đo.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct PaceGroup {
    pub character_id: i64,
    /// Số trận đo được.
    pub battles: u64,
    /// Trận có trung vị dưới `fast_react_ms`.
    pub fast: u64,
    /// Trận tay có độ lệch chuẩn dưới `regular_sd_ms`.
    pub regular: u64,
    /// Trận bật tự động của game.
    pub auto: u64,
    /// Trung vị nhỏ nhất, trung bình các trung vị, lần nhanh nhất (ms).
    pub best_median_ms: u32,
    pub avg_median_ms: u32,
    pub min_ms: u32,
    pub last_at: u64,
    /// Trận bật tự động đo được (≥ `auto_fast_min_actions` lần đo).
    pub auto_battles: u64,
    /// Trận bật tự động có trung vị dưới `auto_fast_ms`.
    pub auto_fast: u64,
    /// Trung vị nhỏ nhất, trung bình các trung vị, lần nhanh nhất của các trận bật tự động (ms).
    pub auto_best_median_ms: u32,
    pub auto_avg_median_ms: u32,
    pub auto_min_ms: u32,
    /// Trận tự động nhanh gần nhất.
    pub auto_last_at: u64,
}

/// Nước tới sớm của một nhân vật trong khoảng (cột `early` của `battle_log`).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct EarlySum {
    pub character_id: i64,
    /// Trận có nước tới sớm.
    pub battles: u64,
    /// Lần đo nhịp tay của mọi trận đo được trong khoảng.
    pub moves: u64,
    /// Nước tới sớm.
    pub early: u64,
    /// Lần sớm nhất (hoạt cảnh tối thiểu trừ nhịp tay), ms.
    pub max_gap_ms: u32,
    /// Trận có nước sớm gần nhất.
    pub last_at: u64,
}

/// Khoảng nghỉ giữa hai trận tay liền nhau của một nhân vật (`gap_regular`), chỉ các lần nghỉ 0–`GAP_MAX_MS`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct GapStat {
    pub character_id: i64,
    /// Số lần nghỉ đã tính.
    pub gaps: u64,
    /// Phân vị 50 và 90 (rời rạc: giá trị nhỏ nhất mà từ đó trở xuống có ít nhất 50%, 90% số lần), ms.
    pub p50_ms: u32,
    pub p90_ms: u32,
    /// Trận tay gần nhất.
    pub last_at: u64,
}

/// Trận tay của một nhân vật không có báo cáo thiết bị (`no_device`).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct NoDeviceSum {
    pub character_id: i64,
    /// Trận tay trong khoảng.
    pub battles: u64,
    /// Báo cáo thiết bị gần nhất (trước khoảng xét), 0 là chưa từng có.
    pub last_report_at: u64,
    /// Trận tay gần nhất.
    pub last_at: u64,
}

/// Nghỉ giữa hai trận lâu hơn chừng này ms là dừng chơi, không tính vào `gap_regular`.
pub const GAP_MAX_MS: u64 = 60_000;
/// `no_device`: báo cáo thiết bị từ chừng này ms trước đầu khoảng xét vẫn tính (phiên vào game trước khoảng).
pub const NO_DEVICE_LOOKBACK_MS: u64 = 24 * HOUR_MS;

/// Bước đi bị chặn của một nhân vật trong khoảng (Nhật ký `move_reject`), theo lý do.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct RejectSum {
    pub character_id: i64,
    pub count: u64,
    pub outside: u64,
    pub jump: u64,
    pub physics: u64,
    pub speed: u64,
    /// Trong `count`, số bước do mạng lag; dòng ghi trước khi có phân loại thì 0.
    pub lag: u64,
    /// Số đoạn đồng hồ của client chạy nhanh, và đoạn nhanh nhất (phần trăm giờ thật).
    pub clock: u64,
    pub clock_percent: u64,
    /// Các bản đồ, theo thứ tự số.
    pub maps: Vec<u16>,
    pub last_at: u64,
}

/// Đoạn đánh tay liền dài nhất của một nhân vật: các trận không bật tự động, cách nhau không quá `nonstop_gap_minutes`.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct PlayRun {
    pub character_id: i64,
    /// Lúc trận đầu bắt đầu, lúc trận cuối kết thúc (ms Unix).
    pub from: u64,
    pub to: u64,
    pub battles: u64,
}

/// Một (luật, nhân vật) vừa thấy.
#[derive(Debug, Clone, PartialEq)]
pub struct Found {
    pub rule: AlertRule,
    pub character_id: i64,
    pub severity: Severity,
    pub evidence: Value,
}

/// Một cảnh báo đã lưu.
#[derive(Debug, Clone, PartialEq)]
pub struct Alert {
    pub id: u64,
    pub rule: AlertRule,
    pub character_id: i64,
    /// Tên nhân vật lúc đọc (rỗng khi đã xoá).
    pub name: String,
    pub severity: Severity,
    pub status: AlertStatus,
    pub evidence: Value,
    pub first_seen: u64,
    pub last_seen: u64,
    /// Số lần quét thấy.
    pub hits: u32,
    pub note: String,
    pub updated_by: Option<String>,
    pub updated_at: Option<u64>,
}

/// Lần quét sau thấy lại (luật, nhân vật) của cảnh báo `a`: cập nhật cảnh báo đó (`true`) hay mở cảnh báo mới (`false`).
/// Mới, đã xem: luôn cập nhật (mỗi cặp một cảnh báo đang mở). Bỏ qua: cập nhật khi lần thấy cuối còn trong `span_ms`
/// (cùng những dòng bằng chứng), quá thì là lần mới.
pub fn continues(a_status: AlertStatus, a_last_seen: u64, now: u64, span_ms: u64) -> bool {
    match a_status {
        AlertStatus::New | AlertStatus::Seen => true,
        AlertStatus::Ignored => now.saturating_sub(a_last_seen) <= span_ms,
    }
}

/// Trạng thái sau khi cập nhật: đã xem mà mức tăng thì về Mới; bỏ qua giữ nguyên.
pub fn status_after(status: AlertStatus, before: Severity, after: Severity) -> AlertStatus {
    match status {
        AlertStatus::Seen if after > before => AlertStatus::New,
        s => s,
    }
}

fn bump(ratio: f64, high_multiple: f64, base: Severity) -> Severity {
    if ratio >= high_multiple {
        match base {
            Severity::Low => Severity::Medium,
            _ => Severity::High,
        }
    } else {
        base
    }
}

fn currency_of(item: u32) -> &'static str {
    match item {
        MONEY_XU => "xu",
        MONEY_XU_KHOA => "xuKhoa",
        _ => "kim",
    }
}

/// Nguồn chuyển giữa người chơi (luật Chuyển tiền); `admin` không vào luật nào.
pub fn is_transfer(source: &str) -> bool {
    matches!(source, "market" | "mail" | "mail_send" | "duel")
}

/// Lãi tiền (`Money`) và nhận qua Chợ trời, thư (`Transfer`).
pub fn money(r: &AlertRules, rows: &[MoneyNet]) -> Vec<Found> {
    // (nhân vật, chuyển?) → món tiền → (giờ, ngày, theo nguồn)
    type Sums = BTreeMap<u32, (i64, i64, Vec<(String, i64, i64)>)>;
    let mut by: BTreeMap<(i64, bool), Sums> = BTreeMap::new();
    for m in rows.iter().filter(|m| m.source != "admin") {
        let e = by
            .entry((m.character_id, is_transfer(&m.source)))
            .or_default()
            .entry(m.item_id)
            .or_default();
        e.0 += m.hour;
        e.1 += m.day;
        e.2.push((m.source.clone(), m.hour, m.day));
    }
    let mut out = Vec::new();
    for ((character_id, transfer), sums) in by {
        let mut windows = Vec::new();
        let mut sources = Vec::new();
        let mut ratio: f64 = 0.0;
        for (item, cur, hour_limit, day_limit, transfer_limit) in r.money() {
            let Some((hour, day, by_source)) = sums.get(&item) else {
                continue;
            };
            let checks: Vec<(u64, i64, u64)> = if transfer {
                vec![(24, *day, transfer_limit)]
            } else {
                vec![(1, *hour, hour_limit), (24, *day, day_limit)]
            };
            let mut hit = false;
            for (hours, net, limit) in checks {
                if limit > 0 && net > 0 && net as u64 >= limit {
                    hit = true;
                    ratio = ratio.max(net as f64 / limit as f64);
                    windows.push(json!({
                        "currency": cur, "item": item, "hours": hours, "net": net, "limit": limit,
                    }));
                }
            }
            if hit {
                let mut list = by_source.clone();
                list.sort_by_key(|(s, _, d)| (std::cmp::Reverse(*d), s.clone()));
                for (source, h, d) in list {
                    sources.push(json!({
                        "currency": currency_of(item), "source": source, "hour": h, "day": d,
                    }));
                }
            }
        }
        if windows.is_empty() {
            continue;
        }
        let (rule, base) = if transfer {
            (AlertRule::Transfer, Severity::Low)
        } else {
            (AlertRule::Money, Severity::Medium)
        };
        out.push(Found {
            rule,
            character_id,
            severity: bump(ratio, r.high_multiple, base),
            evidence: json!({ "windows": windows, "sources": sources }),
        });
    }
    out
}

/// Phân vị `pct` (nearest-rank) của `v` đã sắp tăng dần; `v` rỗng thì 0.
pub fn percentile(v: &[i64], pct: u32) -> i64 {
    if v.is_empty() {
        return 0;
    }
    let rank = ((pct as f64 / 100.0) * v.len() as f64).ceil() as usize;
    v[rank.clamp(1, v.len()) - 1]
}

/// EXP mỗi giờ gấp `exp_multiple` lần phân vị `exp_percentile` của **những người khác** cùng nhóm cấp (bỏ chính người
/// đó, nên một người vượt hẳn không tự kéo phân vị lên), khi nhóm có ít nhất `exp_min_sample` người khác.
pub fn exp_rate(r: &AlertRules, rows: &[ExpGain]) -> Vec<Found> {
    let band = r.exp_level_band.max(1) as u16;
    let mut groups: BTreeMap<u16, Vec<&ExpGain>> = BTreeMap::new();
    for g in rows.iter().filter(|g| g.exp > 0) {
        groups
            .entry(g.level.saturating_sub(1) / band)
            .or_default()
            .push(g);
    }
    let hours = r.exp_window_minutes.max(1) as f64 / 60.0;
    let mut out = Vec::new();
    for (b, list) in groups {
        let mut sorted: Vec<i64> = list.iter().map(|g| g.exp).collect();
        sorted.sort_unstable();
        for g in &list {
            if (g.exp as u64) < r.exp_min || sorted.len() - 1 < r.exp_min_sample as usize {
                continue;
            }
            // Bỏ một bản của chính người đó.
            let mut others = sorted.clone();
            if let Ok(i) = others.binary_search(&g.exp) {
                others.remove(i);
            }
            let p = percentile(&others, r.exp_percentile);
            if p <= 0 {
                continue;
            }
            let ratio = g.exp as f64 / p as f64;
            if ratio < r.exp_multiple {
                continue;
            }
            let lo = b * band + 1;
            out.push(Found {
                rule: AlertRule::ExpRate,
                character_id: g.character_id,
                severity: bump(ratio / r.exp_multiple, r.high_multiple, Severity::Medium),
                evidence: json!({
                    "windowMinutes": r.exp_window_minutes,
                    "exp": g.exp,
                    "perHour": (g.exp as f64 / hours).round() as i64,
                    "level": g.level,
                    "levelFrom": lo,
                    "levelTo": lo + band - 1,
                    "percentile": r.exp_percentile,
                    "percentileExp": p,
                    "ratio": (ratio * 100.0).round() / 100.0,
                    "multiple": r.exp_multiple,
                    "sample": others.len(),
                }),
            });
        }
    }
    out
}

/// erfc xấp xỉ (Numerical Recipes `erfcc`, sai số tương đối < 1,2·10⁻⁷).
fn erfc(x: f64) -> f64 {
    let z = x.abs();
    let t = 1.0 / (1.0 + 0.5 * z);
    let r = t
        * (-z * z - 1.265_512_23
            + t * (1.000_023_68
                + t * (0.374_091_96
                    + t * (0.096_784_18
                        + t * (-0.186_288_06
                            + t * (0.278_868_07
                                + t * (-1.135_203_98
                                    + t * (1.488_515_87
                                        + t * (-0.822_152_23 + t * 0.170_872_77)))))))))
            .exp();
    if x >= 0.0 {
        r
    } else {
        2.0 - r
    }
}

/// Xác suất được ít nhất `k` lần thành công khi mỗi nhóm `(n, p)` làm `n` lần với tỉ lệ `p` (Poisson-nhị thức). Tới
/// `EXACT_MAX` lượt tính chính xác (quy hoạch động), nhiều hơn thì xấp xỉ chuẩn có hiệu chỉnh liên tục.
pub fn tail_at_least(groups: &[(u64, f64)], k: u64) -> f64 {
    let n: u64 = groups.iter().map(|g| g.0).sum();
    if k == 0 {
        return 1.0;
    }
    if k > n {
        return 0.0;
    }
    if n <= EXACT_MAX {
        let mut dp = vec![0.0f64; n as usize + 1];
        dp[0] = 1.0;
        let mut done = 0usize;
        for &(cnt, p) in groups {
            for _ in 0..cnt {
                done += 1;
                for j in (1..=done).rev() {
                    dp[j] = dp[j] * (1.0 - p) + dp[j - 1] * p;
                }
                dp[0] *= 1.0 - p;
            }
        }
        return dp[k as usize..].iter().sum::<f64>().clamp(0.0, 1.0);
    }
    let mean: f64 = groups.iter().map(|&(c, p)| c as f64 * p).sum();
    let var: f64 = groups.iter().map(|&(c, p)| c as f64 * p * (1.0 - p)).sum();
    if var <= 0.0 {
        return if (k as f64) <= mean { 1.0 } else { 0.0 };
    }
    let z = (k as f64 - 0.5 - mean) / var.sqrt();
    0.5 * erfc(z / std::f64::consts::SQRT_2)
}

/// Thành công nhiều bất thường: ít nhất `lucky_min_rows` lần, z ≥ 3 và xác suất được từng ấy lần trở lên nhỏ hơn
/// `lucky_max_p`. Mức Cao khi xác suất nhỏ hơn `lucky_max_p / 1000`.
pub fn lucky(r: &AlertRules, rows: &[RatedGroup]) -> Vec<Found> {
    let mut by: BTreeMap<i64, Vec<&RatedGroup>> = BTreeMap::new();
    for g in rows
        .iter()
        .filter(|g| (1..100).contains(&g.rate) && g.rows > 0)
    {
        by.entry(g.character_id).or_default().push(g);
    }
    let mut out = Vec::new();
    for (character_id, list) in by {
        let n: u64 = list.iter().map(|g| g.rows).sum();
        if n < r.lucky_min_rows as u64 {
            continue;
        }
        let k: u64 = list.iter().map(|g| g.successes.min(g.rows)).sum();
        let groups: Vec<(u64, f64)> = list
            .iter()
            .map(|g| (g.rows, g.rate as f64 / 100.0))
            .collect();
        let mean: f64 = groups.iter().map(|&(c, p)| c as f64 * p).sum();
        let var: f64 = groups.iter().map(|&(c, p)| c as f64 * p * (1.0 - p)).sum();
        let z = if var > 0.0 {
            (k as f64 - mean) / var.sqrt()
        } else {
            0.0
        };
        if z < 3.0 {
            continue;
        }
        let p = tail_at_least(&groups, k);
        if p >= r.lucky_max_p {
            continue;
        }
        let mut kinds: BTreeMap<ActionKind, (u64, u64, f64)> = BTreeMap::new();
        for g in &list {
            let e = kinds.entry(g.kind).or_default();
            e.0 += g.rows;
            e.1 += g.successes.min(g.rows);
            e.2 += g.rows as f64 * g.rate as f64 / 100.0;
        }
        let by_kind: Vec<Value> = kinds
            .into_iter()
            .map(|(kind, (rows, successes, expected))| {
                json!({
                    "kind": kind.code(), "rows": rows, "successes": successes,
                    "expected": (expected * 10.0).round() / 10.0,
                })
            })
            .collect();
        out.push(Found {
            rule: AlertRule::Lucky,
            character_id,
            severity: if p < r.lucky_max_p / 1000.0 {
                Severity::High
            } else {
                Severity::Medium
            },
            evidence: json!({
                "hours": r.lucky_window_hours,
                "rows": n,
                "successes": k,
                "expected": (mean * 10.0).round() / 10.0,
                "z": (z * 100.0).round() / 100.0,
                "p": p,
                "byKind": by_kind,
            }),
        });
    }
    out
}

/// Cùng IP mua bán, gửi thư: mỗi bên của cặp một cảnh báo, bằng chứng là các người cùng IP đã giao dịch. Mức Cao khi
/// tổng từ 5 lần, tổng giá Chợ trời bằng Xu từ `transfer_xu_day` hay bằng Kim từ `transfer_kim_day` trở lên (Kim chuyển qua
/// đồ rác giá cao giữa nick phụ và nick chính).
pub fn same_ip(r: &AlertRules, rows: &[IpTrade]) -> Vec<Found> {
    // nhân vật → người kia → (tên, ips, chợ, giá, thư, món, lần cuối)
    #[derive(Default)]
    struct P {
        name: String,
        ips: Vec<String>,
        market: u64,
        market_xu: u64,
        market_kim: u64,
        mails: u64,
        mail_items: u64,
        last_at: u64,
    }
    let mut by: BTreeMap<i64, BTreeMap<i64, P>> = BTreeMap::new();
    for t in rows.iter().filter(|t| t.from != t.to) {
        for (me, other, other_name) in [(t.from, t.to, &t.to_name), (t.to, t.from, &t.from_name)] {
            let p = by.entry(me).or_default().entry(other).or_default();
            p.name.clone_from(other_name);
            for ip in &t.ips {
                if !p.ips.contains(ip) {
                    p.ips.push(ip.clone());
                }
            }
            match t.via {
                TradeVia::Market => {
                    p.market += t.count;
                    p.market_xu += t.xu;
                    p.market_kim += t.kim;
                }
                TradeVia::Mail => {
                    p.mails += t.count;
                    p.mail_items += t.items;
                }
            }
            p.last_at = p.last_at.max(t.last_at);
        }
    }
    let mut out = Vec::new();
    for (character_id, partners) in by {
        let partners: Vec<(i64, P)> = partners
            .into_iter()
            .filter(|(_, p)| p.market + p.mails >= r.same_ip_min_trades as u64)
            .collect();
        if partners.is_empty() {
            continue;
        }
        let trades: u64 = partners.iter().map(|(_, p)| p.market + p.mails).sum();
        let xu: u64 = partners.iter().map(|(_, p)| p.market_xu).sum();
        let kim: u64 = partners.iter().map(|(_, p)| p.market_kim).sum();
        let high = trades >= 5
            || (r.transfer_xu_day > 0 && xu >= r.transfer_xu_day)
            || (r.transfer_kim_day > 0 && kim >= r.transfer_kim_day);
        let list: Vec<Value> = partners
            .into_iter()
            .map(|(id, mut p)| {
                p.ips.sort();
                json!({
                    "characterId": id, "name": p.name, "ips": p.ips, "market": p.market,
                    "marketXu": p.market_xu, "marketKim": p.market_kim, "mails": p.mails, "mailItems": p.mail_items, "lastAt": p.last_at,
                })
            })
            .collect();
        out.push(Found {
            rule: AlertRule::SameIp,
            character_id,
            severity: if high {
                Severity::High
            } else {
                Severity::Medium
            },
            evidence: json!({
                "hours": r.same_ip_window_hours, "trades": trades, "marketXu": xu, "marketKim": kim,
                "partners": list,
            }),
        });
    }
    out
}

/// Đi nước nhanh hơn tay người: ít nhất `fast_min_battles` trận có trung vị nhịp tay dưới `fast_react_ms`, hay ít nhất
/// từng ấy trận tay đều như máy (độ lệch chuẩn dưới `regular_sd_ms`). Tự động của game chờ ≥ 1 s sau khi bàn nhận nước
/// (`BattleFlowSpec.Auto`), nên không rơi vào ngưỡng nhanh; trận bật tự động không xét đều.
pub fn fast_actions(r: &AlertRules, rows: &[PaceGroup]) -> Vec<Found> {
    let min = r.fast_min_battles.max(1) as u64;
    let mut out = Vec::new();
    for g in rows {
        let fast = if r.fast_react_ms > 0 { g.fast } else { 0 };
        let regular = if r.regular_sd_ms > 0 { g.regular } else { 0 };
        let worst = fast.max(regular);
        if worst < min {
            continue;
        }
        out.push(Found {
            rule: AlertRule::FastActions,
            character_id: g.character_id,
            severity: bump(worst as f64 / min as f64, r.high_multiple, Severity::Medium),
            evidence: json!({
                "hours": r.fast_window_hours,
                "battles": g.battles,
                "fast": g.fast,
                "regular": g.regular,
                "auto": g.auto,
                "fastMs": r.fast_react_ms,
                "regularSdMs": r.regular_sd_ms,
                "minBattles": r.fast_min_battles,
                "minActions": r.fast_min_actions,
                "bestMedianMs": g.best_median_ms,
                "avgMedianMs": g.avg_median_ms,
                "minMs": g.min_ms,
                "lastAt": g.last_at,
            }),
        });
    }
    out
}

/// Tự động nhanh hơn game: ít nhất `auto_fast_min_battles` trận bật tự động của game có trung vị nhịp tay dưới
/// `auto_fast_ms` (0 là tắt). Tự động của game chờ ≥ 1 s sau khi bàn nhận nước nên không thể vào ngưỡng; mức Cao.
pub fn auto_fast(r: &AlertRules, rows: &[PaceGroup]) -> Vec<Found> {
    if r.auto_fast_ms == 0 {
        return Vec::new();
    }
    let min = r.auto_fast_min_battles.max(1) as u64;
    rows.iter()
        .filter(|g| g.auto_fast >= min)
        .map(|g| Found {
            rule: AlertRule::AutoFast,
            character_id: g.character_id,
            severity: Severity::High,
            evidence: json!({
                "hours": r.fast_window_hours,
                "battles": g.auto_battles,
                "fast": g.auto_fast,
                "fastMs": r.auto_fast_ms,
                "minBattles": r.auto_fast_min_battles,
                "minActions": r.auto_fast_min_actions,
                "bestMedianMs": g.auto_best_median_ms,
                "avgMedianMs": g.auto_avg_median_ms,
                "minMs": g.auto_min_ms,
                "lastAt": g.auto_last_at,
            }),
        })
        .collect()
}

/// Nước tới sớm hơn hoạt cảnh tối thiểu: từ `too_early_min_moves` nước trở lên trong `fast_window_hours` giờ (0 là tắt).
/// Game thật không gửi được nước trước khi diễn xong nên không bắt nhầm người chơi thật; mức Cao.
pub fn too_early(r: &AlertRules, rows: &[EarlySum]) -> Vec<Found> {
    if r.too_early_min_moves == 0 {
        return Vec::new();
    }
    rows.iter()
        .filter(|g| g.early >= r.too_early_min_moves as u64)
        .map(|g| Found {
            rule: AlertRule::TooEarly,
            character_id: g.character_id,
            severity: Severity::High,
            evidence: json!({
                "hours": r.fast_window_hours,
                "battles": g.battles,
                "moves": g.moves,
                "early": g.early,
                "minMoves": r.too_early_min_moves,
                "marginMs": r.too_early_margin_ms,
                "maxGapMs": g.max_gap_ms,
                "lastAt": g.last_at,
            }),
        })
        .collect()
}

/// Nghỉ giữa các trận tay đều như máy: từ `gap_min_battles` lần nghỉ trở lên trong `fast_window_hours` giờ mà phân vị 90
/// dưới `gap_p90_ms` (0 là tắt). Mức Vừa; Cao khi phân vị 90 ngắn hơn ngưỡng `high_multiple` lần trở lên.
pub fn gap_regular(r: &AlertRules, rows: &[GapStat]) -> Vec<Found> {
    if r.gap_min_battles == 0 {
        return Vec::new();
    }
    rows.iter()
        .filter(|g| g.gaps >= r.gap_min_battles as u64 && g.p90_ms < r.gap_p90_ms)
        .map(|g| Found {
            rule: AlertRule::GapRegular,
            character_id: g.character_id,
            severity: bump(
                r.gap_p90_ms as f64 / g.p90_ms.max(1) as f64,
                r.high_multiple,
                Severity::Medium,
            ),
            evidence: json!({
                "hours": r.fast_window_hours,
                "gaps": g.gaps,
                "p50Ms": g.p50_ms,
                "p90Ms": g.p90_ms,
                "maxP90Ms": r.gap_p90_ms,
                "minGaps": r.gap_min_battles,
                "lastAt": g.last_at,
            }),
        })
        .collect()
}

/// Đánh tay từ `no_device_min_battles` trận trở lên trong `fast_window_hours` giờ mà không có báo cáo thiết bị (0 là tắt).
/// Mức Vừa (client cũ cũng không gửi); Cao khi số trận gấp `high_multiple` lần ngưỡng.
pub fn no_device(r: &AlertRules, rows: &[NoDeviceSum]) -> Vec<Found> {
    if r.no_device_min_battles == 0 {
        return Vec::new();
    }
    let min = r.no_device_min_battles as u64;
    rows.iter()
        .filter(|g| g.battles >= min)
        .map(|g| Found {
            rule: AlertRule::NoDevice,
            character_id: g.character_id,
            severity: bump(
                g.battles as f64 / min as f64,
                r.high_multiple,
                Severity::Medium,
            ),
            evidence: json!({
                "hours": r.fast_window_hours,
                "battles": g.battles,
                "minBattles": r.no_device_min_battles,
                "lastReportAt": g.last_report_at,
                "lastAt": g.last_at,
            }),
        })
        .collect()
}

/// Khoảng nghỉ giữa các trận tay `(nhân vật, lúc bắt đầu, lúc kết thúc)` (bản bộ nhớ; Postgres gom trong câu SQL cùng
/// cách): xếp theo (bắt đầu, kết thúc), nghỉ = bắt đầu trận này − kết thúc trận liền trước, chỉ giữ 0–`max_ms`; trả nhân
/// vật có từ `min_gaps` lần nghỉ. `last_at` là trận kết thúc muộn nhất.
pub fn gap_stats(battles: &[(i64, u64, u64)], max_ms: u64, min_gaps: u64) -> Vec<GapStat> {
    let mut by: BTreeMap<i64, Vec<(u64, u64)>> = BTreeMap::new();
    for &(c, from, to) in battles {
        by.entry(c).or_default().push((from, to));
    }
    let mut out = Vec::new();
    for (character_id, mut list) in by {
        list.sort_unstable();
        let mut gaps: Vec<u64> = list
            .windows(2)
            .filter_map(|w| w[1].0.checked_sub(w[0].1))
            .filter(|&g| g <= max_ms)
            .collect();
        if (gaps.len() as u64) < min_gaps.max(1) {
            continue;
        }
        gaps.sort_unstable();
        out.push(GapStat {
            character_id,
            gaps: gaps.len() as u64,
            p50_ms: percentile_disc(&gaps, 0.5) as u32,
            p90_ms: percentile_disc(&gaps, 0.9) as u32,
            last_at: list.iter().map(|&(_, to)| to).max().unwrap_or(0),
        });
    }
    out
}

/// Phân vị rời rạc như `percentile_disc` của Postgres: phần tử đầu tiên (đã xếp tăng) mà phần tích luỹ ≥ `p`.
pub fn percentile_disc(sorted: &[u64], p: f64) -> u64 {
    if sorted.is_empty() {
        return 0;
    }
    let i = ((p * sorted.len() as f64).ceil() as usize).clamp(1, sorted.len()) - 1;
    sorted[i]
}

/// Trong `move_window_hours` giờ: bị chặn từ `move_min_rejects` bước trở lên sau khi bỏ các bước do mạng lag, hay đồng hồ
/// của client chạy nhanh từ `move_min_clock` đoạn trở lên (ngưỡng 0 là tắt kiểm đó).
pub fn move_reject(r: &AlertRules, rows: &[RejectSum]) -> Vec<Found> {
    let times = |n: u64, min: u32| match min {
        0 => 0.0,
        min => n as f64 / min as f64,
    };
    rows.iter()
        .filter_map(|g| {
            let suspect = g.count.saturating_sub(g.lag);
            let times = times(suspect, r.move_min_rejects).max(times(g.clock, r.move_min_clock));
            (times >= 1.0).then(|| Found {
                rule: AlertRule::MoveReject,
                character_id: g.character_id,
                severity: bump(times, r.high_multiple, Severity::Medium),
                evidence: json!({
                    "hours": r.move_window_hours,
                    "count": g.count,
                    "suspect": suspect,
                    "lag": g.lag,
                    "min": r.move_min_rejects,
                    "clock": g.clock,
                    "clockPercent": g.clock_percent,
                    "minClock": r.move_min_clock,
                    "outside": g.outside,
                    "jump": g.jump,
                    "physics": g.physics,
                    "speed": g.speed,
                    "maps": g.maps,
                    "lastAt": g.last_at,
                }),
            })
        })
        .collect()
}

/// Đánh tay liền từ `nonstop_hours` giờ trở lên trong 24 giờ gần nhất (0 là tắt). Mức Thấp: người chơi thật cũng có thể
/// chơi lâu, quản trị viên xem thêm các luật khác.
pub fn nonstop(r: &AlertRules, rows: &[PlayRun]) -> Vec<Found> {
    if r.nonstop_hours == 0 {
        return Vec::new();
    }
    let min = r.nonstop_hours as u64 * HOUR_MS;
    rows.iter()
        .filter(|g| g.to.saturating_sub(g.from) >= min)
        .map(|g| {
            let ms = g.to - g.from;
            Found {
                rule: AlertRule::NonStop,
                character_id: g.character_id,
                severity: bump(ms as f64 / min as f64, r.high_multiple, Severity::Low),
                evidence: json!({
                    "from": g.from,
                    "to": g.to,
                    "hours": (ms as f64 / HOUR_MS as f64 * 10.0).round() / 10.0,
                    "battles": g.battles,
                    "minHours": r.nonstop_hours,
                    "gapMinutes": r.nonstop_gap_minutes,
                }),
            }
        })
        .collect()
}

/// Đoạn đánh liền dài nhất của mỗi nhân vật từ các trận `(nhân vật, lúc bắt đầu, lúc kết thúc)` (bản bộ nhớ; Postgres
/// gom trong câu SQL cùng cách): hai trận cách nhau (kết thúc trận trước tới bắt đầu trận sau) quá `gap_ms` thì tách đoạn.
pub fn play_runs(battles: &[(i64, u64, u64)], gap_ms: u64) -> Vec<PlayRun> {
    let mut by: BTreeMap<i64, Vec<(u64, u64)>> = BTreeMap::new();
    for &(c, from, to) in battles {
        by.entry(c).or_default().push((from, to));
    }
    let mut out = Vec::new();
    for (character_id, mut list) in by {
        list.sort_unstable();
        let mut best: Option<PlayRun> = None;
        let mut cur: Option<PlayRun> = None;
        for (from, to) in list {
            cur = match cur {
                Some(mut c) if from <= c.to.saturating_add(gap_ms) => {
                    c.to = c.to.max(to);
                    c.battles += 1;
                    Some(c)
                }
                _ => Some(PlayRun {
                    character_id,
                    from,
                    to,
                    battles: 1,
                }),
            };
            let c = cur.as_ref().unwrap();
            if best.as_ref().is_none_or(|b| c.to - c.from > b.to - b.from) {
                best = cur.clone();
            }
        }
        out.extend(best);
    }
    out
}

#[cfg(test)]
mod tests;
