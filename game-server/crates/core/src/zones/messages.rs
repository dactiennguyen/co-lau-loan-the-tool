//! Lời của khu. Câu: `crates/i18n/locales/zones/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Đổi khu bị từ chối. Các câu này là [project] (game gốc chưa đo).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ZonesError {
    Full,
    Same,
    TooFast,
    NoSuchZone,
    /// Bản đồ không đổi khu được (Doanh Trại, ải: `[clan_camp] fixed_maps`).
    Fixed,
    /// Doanh Trại không còn khu trống cho sứ quân mới vào.
    CampFull,
    /// Chiến trường Tranh Bá hết chỗ ở mọi khu.
    WarFull,
    /// Sứ quân của mình đã đủ người ở mọi khu còn chỗ của chiến trường Tranh Bá.
    WarClanFull,
    /// Gói ZoneSwitch trước khi đăng nhập (server đóng kết nối).
    NotLoggedIn,
    /// Gói ZoneSwitch khi tài khoản chưa có nhân vật (server đóng kết nối).
    NoCharacter,
}

impl Msg for ZonesError {
    fn key(&self) -> &'static str {
        match self {
            Self::Full => "zones.full",
            Self::Same => "zones.same",
            Self::TooFast => "zones.too_fast",
            Self::NoSuchZone => "zones.no_such_zone",
            Self::Fixed => "zones.fixed",
            Self::CampFull => "zones.camp_full",
            Self::WarFull => "zones.war_full",
            Self::WarClanFull => "zones.war_clan_full",
            Self::NotLoggedIn => "zones.not_logged_in",
            Self::NoCharacter => "zones.no_character",
        }
    }
}
