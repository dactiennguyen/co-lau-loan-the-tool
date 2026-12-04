//! Server TCP: mỗi kết nối một task đọc gói và một vòng chính (`router`); README.md, mục "Giao thức".

pub mod accounts;
pub mod catalog_cell;
pub mod characters;
pub mod client;
mod error;
pub mod events;
mod handlers;
pub mod history;
pub mod limits;
mod net;
mod packets;
mod prelude;
mod presence;
mod router;
mod session;
mod tasks;
mod text;

pub use catalog_cell::CatalogCell;
pub use error::{SessionError, SessionResult};
pub use net::{handle, serve, Incoming};
pub use presence::{PlayerInfo, Presence};
pub use session::{Shared, IDLE, MAX_LOGIN_FAILS, SERVER_NAME, WRITE_TIMEOUT};
pub use tasks::boss::Bosses;
pub use tasks::events::announce as announce_events;
pub use tasks::history::days as history_days;

/// Những gì bên trong server mà API quản trị (crate `game-admin`, `crates/admin/`) cần: đẩy thư mới cho người
/// online, tên boss, thả nhân vật xuống chỗ đứng được, câu đẩy ra. Đẩy ra và giữ chỗ là `Presence::kick`, `claim`.
pub mod admin_support {
    pub use crate::handlers::boss::names as boss_names;
    pub use crate::handlers::mail::push as push_mail;
    pub use crate::presence::{BUSY, KICK_ADMIN};
    pub use crate::session::land;
    pub use crate::tasks::map_boss::refresh as map_boss_refresh;
    pub use crate::tasks::map_boss::resend_mobs;

    /// Bản `[gear]` vừa đổi: mọi người online đọc lại nhân vật và nhận lại CharacterInfo, Equipment, Bag, Durability
    /// (chỉ số món, chỉ số nhân vật tính theo bản mới). Trả số người.
    pub fn resend_gear(shared: &crate::Shared) -> usize {
        shared.presence.refresh_all()
    }

    /// Bản `open` vừa đổi: mọi người online nhận lại bảng phí đập trứng, mở rương (client chỉ hỏi một lần lúc vào
    /// game). Trả số người.
    pub fn resend_open_fees(shared: &crate::Shared) -> usize {
        let body = crate::packets::open::fees_body(&shared.cat());
        shared
            .presence
            .send_everyone(game_protocol::s2c::OPEN_FEES, &body)
    }
}
