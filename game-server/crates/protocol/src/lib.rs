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
pub const PROTOCOL_VERSION: u16 = 2;
/// Độ dài N lớn nhất của một gói (opcode + dữ liệu), byte.
pub const MAX_FRAME: u32 = 64 * 1024;

#[cfg(test)]
mod tests;
