//! Khung gói, `Reader`/`Writer`, opcode; bố cục: README.md (mục "Giao thức") và `docs/rules/protocol.md`.

mod codec;
mod frame;
mod opcodes;

pub use codec::{Reader, Writer};
#[cfg(feature = "io")]
pub use frame::{read_frame, write_frame};
pub use frame::{Frame, FrameError};
pub use opcodes::{c2s, s2c};

/// 2: NpcSay có các nút của hộp thoại, thêm NpcChoose (`docs/rules/npc-menu.md`).
/// 3: mọi bản ghi món (Bag, BagSlots, Equipment, thư, Chợ trời, đồ trên đất, Pháp sư) có thêm chỉ số món ở cuối, mã
/// chỉ số theo bảng `it0` của game gốc (`docs/rules/items.md#chỉ-số-trong-bản-ghi-món`).
/// 4: mỗi cổng trong gói Map có thêm `u8` hình (0 biển, 1 vòng xoáy) để client vẽ cổng Luyện Ngục, Hang Bạch Hổ.
/// 5: Khiêu chiến tự do ở Đấu Trường: DuelInvite, DuelAnswer (c2s 220, 221), DuelInvited, DuelRefused, DuelStart (s2c 220–222)
/// (`docs/rules/arena.md`); Xem thông tin, Chặn chat, Báo cáo người chơi khác (230–232, `docs/rules/social.md`).
pub const PROTOCOL_VERSION: u16 = 5;
/// Độ dài N lớn nhất của một gói (opcode + dữ liệu), byte.
pub const MAX_FRAME: u32 = 64 * 1024;

#[cfg(test)]
mod tests;
