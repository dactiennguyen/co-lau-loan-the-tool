//! Việc chạy nền suốt đời server (`serve` khởi động): đồng hồ boss thế giới và boss bản đồ, dọn đồ trên đất, Chợ trời hết hạn, lịch
//! sự kiện, ghi lịch sử trận và đồ.

pub(crate) mod boss;
pub mod events;
pub(crate) mod ground;
pub mod history;
pub(crate) mod map_boss;
pub(crate) mod market;
