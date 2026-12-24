//! Việc chạy nền suốt đời server (`serve` khởi động): đồng hồ boss thế giới và boss bản đồ, dọn đồ trên đất, Chợ trời hết hạn, lịch
//! sự kiện, thông báo hẹn giờ, ghi lịch sử trận và đồ, mẫu số người online, trả quà Mốc tiêu Kim lúc hết đợt.

pub mod alerts;
pub mod announce;
pub(crate) mod boss;
pub mod events;
pub(crate) mod ground;
pub mod history;
pub(crate) mod map_boss;
pub(crate) mod market;
pub mod metrics;
pub mod snow;
pub mod spend;
pub mod topup;
