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
/// 6: Xem trận ở Đấu Trường: WatchList, WatchStart, WatchLeave (c2s 222–224), WatchList, WatchMatch, WatchStart (s2c 223–225)
/// (`docs/rules/arena.md#xem-trận`); PlayerInfo (c2s) có thêm byte nguồn (menu hay Bảng xếp hạng), PlayerInfo (s2c) có thêm
/// độ bền và thưởng đúng hệ, bộ cùng hệ của đồ đang mặc ở cuối (`docs/rules/social.md#xem-thông-tin`).
/// 7: BattleTurn, BattleCast có thêm `u8` "đối thủ của bên đi vừa hồi sinh" trước khối hai bên; BattleBlow thêm `u8` "người
/// chơi vừa hồi sinh" ở cuối: client hiện chữ "Hồi sinh" (`docs/rules/battle.md#hồi-sinh`).
/// 8: Đấu Trường xếp hạng: ArenaStatus, ArenaLeaveQueue, ArenaSignup (c2s 240–242), ArenaStatus, ArenaMatchFound (s2c 240–241); mỗi trận
/// của WatchList và WatchMatch có thêm `u8 xếp hạng, u8 bậc` ở cuối; BXH Đấu Trường là tab 7–10 của RankingTabs,
/// RankingList (`docs/rules/arena.md#đấu-trường-xếp-hạng`).
/// 9: Sứ quân: Clan (c2s 250), Clan, ClanTags (s2c 250–251); Chat có kênh 3 (sứ quân) (`docs/rules/clan.md`).
pub const PROTOCOL_VERSION: u16 = 9;
/// Độ dài N lớn nhất của một gói (opcode + dữ liệu), byte.
pub const MAX_FRAME: u32 = 64 * 1024;

#[cfg(test)]
mod tests;
