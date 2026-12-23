//! Lời của Kiểm tra thiết bị (docs/rules/device.md). Câu: `crates/i18n/locales/device/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Thông báo cho người chơi [project đặt, chủ game chọn]: chung chung, không nói thấy gì.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum DeviceNotice {
    /// Thấy công cụ can thiệp (Frida, hook, debugger, công cụ gian lận); một lần mỗi phiên.
    Tampered,
}

impl Msg for DeviceNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Tampered => "device.tampered",
        }
    }
}
