//! Server TCP: mỗi kết nối một task đọc gói và một vòng chính (`router`); README.md, mục "Giao thức".

pub mod accounts;
pub mod admin;
pub mod characters;
pub mod client;
pub mod events;
mod handlers;
pub mod limits;
mod net;
mod packets;
mod prelude;
mod presence;
mod router;
mod session;
mod tasks;

pub use net::{handle, serve, Incoming};
pub use presence::{PlayerInfo, Presence};
pub use session::{Shared, IDLE, MAX_LOGIN_FAILS, SERVER_NAME, WRITE_TIMEOUT};
pub use tasks::boss::Bosses;
