//! Gói client dựng sẵn và hàm đọc gói server, cho test và client thử (README.md, mục "Giao thức").

pub use crate::packets::auth::client::*;
pub use crate::packets::battle::client::*;
pub use crate::packets::character::client::*;
pub use crate::packets::ground::client::*;
pub use crate::packets::mail::client::*;
pub use crate::packets::map::client::*;
pub use crate::packets::market::client::*;
pub use crate::packets::players::client::*;
pub use crate::packets::quests::client::*;
pub use crate::packets::smith::client::*;
pub use game_protocol::{read_frame, write_frame};

pub mod daily {
    pub use crate::packets::daily::client::*;
}

pub mod boss {
    pub use crate::packets::boss::client::*;
}

pub mod craft {
    pub use crate::packets::craft::client::*;
}

pub mod gear {
    pub use crate::packets::gear::client::*;
}

pub mod pin_lock {
    pub use crate::packets::pin_lock::client::*;
}

/// App nguy hiểm (PackageCheck, PackageReport).
pub mod package_guard {
    pub use crate::packets::package_guard::client::*;
}

pub mod open {
    pub use crate::packets::open::client::*;
}

pub mod clan {
    pub use crate::packets::clan::client::*;
}

/// Tranh Bá Sứ Quân (giao thức 18).
pub mod clan_war {
    pub use crate::packets::clan_war::client::*;
}

/// Chi tiết sứ quân (lệnh 2) và ClanChat (giao thức 10).
pub mod clan_info {
    pub use crate::packets::clan_info::client::*;
}

pub mod arena {
    pub use crate::packets::arena::client::*;
}

pub mod auto {
    pub use crate::packets::auto::client::*;
}

pub mod snow {
    pub use crate::packets::snow::client::*;
}

pub mod spend {
    pub use crate::packets::spend::client::*;
}

pub mod topup {
    pub use crate::packets::topup::client::*;
}

pub mod lucky {
    pub use crate::packets::lucky::client::*;
}

pub mod ranking {
    pub use crate::packets::ranking::client::*;
}

pub mod welfare {
    pub use crate::packets::welfare::client::*;
}

pub mod mailsend {
    pub use crate::packets::mailsend::client::*;
}

pub mod friends {
    pub use crate::packets::friends::client::*;
}

pub mod giftcode {
    pub use crate::packets::giftcode::client::*;
}

pub mod social {
    pub use crate::packets::social::client::*;
}

/// Kiểm tra thiết bị (DeviceCheck, DeviceReport; docs/rules/device.md).
pub mod device {
    pub use crate::packets::device::client::*;
}

/// Đổi tên, Ngoại hình (docs/rules/profile.md#gói).
pub mod profile {
    pub use crate::packets::profile::client::*;
}

/// Mã giới thiệu (docs/rules/referral.md#gói).
pub mod referral {
    pub use crate::packets::referral::client::*;
}

/// Nút Nạp Kim trên HUD (DonateButton; docs/rules/donate.md#nút-nạp-kim-trong-game).
pub mod donate {
    pub use crate::packets::donate::client::*;
}

/// Xác minh Gmail lúc đăng nhập (docs/rules/verify.md).
pub mod verify {
    pub use crate::packets::verify::client::*;
}

/// Bảo mật tài khoản (docs/rules/security.md).
pub mod security {
    pub use crate::packets::security::client::*;
}

/// Thập Nhị Ải (docs/remake/thap-nhi-ai-plan.md).
pub mod trials {
    pub use crate::packets::trials::client::*;
}

/// Kho đồ (docs/rules/stash.md).
pub mod stash {
    pub use crate::packets::stash::client::*;
}

/// Sổ danh hiệu (giao thức 14).
pub mod titles {
    pub use crate::packets::titles::client::*;
}

pub mod zones {
    pub use crate::packets::zones::client::*;
}
