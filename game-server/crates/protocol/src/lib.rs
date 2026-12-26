//! Khung gói, `Reader`/`Writer`, opcode; bố cục: README.md (mục "Giao thức") và `docs/rules/protocol.md`.

mod codec;
mod frame;
mod opcodes;

pub use codec::{Reader, Writer};
#[cfg(feature = "io")]
pub use frame::{read_frame, write_frame};
pub use frame::{Frame, FrameError};
pub use opcodes::{c2s, s2c};

/// Số giao thức của bố cục gói hiện tại. Đặt lại về 1 ngày 26/12/2026, trước khi mở game: mọi thay đổi bố cục của các số
/// 2–21 lúc làm (ghi trong `docs/rules/*.md`, git log) đều gộp vào giao thức 1. Bản game chào bằng một số cũ 2–21
/// (`RETIRED_PROTOCOLS`) bị báo cập nhật như bản cũ. Đổi byte của một gói cũ thì tăng số này và `MIN_PROTOCOL_VERSION`;
/// chỉ thêm gói mới thì tăng số này, tính năng mới hỏi `Conn::protocol` trước khi gửi gói lạ.
pub const PROTOCOL_VERSION: u16 = 1;
/// Client từ số này hiểu gói Refused (s2c 254); client cũ hơn chỉ nhận Notice như trước.
pub const REFUSED_PROTOCOL: u16 = 1;
/// Giao thức đầu tiên có các gói ghi nhớ máy (c2s LoginToken, RememberDevice, ForgetDevice; s2c LoginToken): phiên chào
/// bằng số nhỏ hơn không nhận và không gửi được các gói đó (`docs/rules/remember.md`).
pub const LOGIN_TOKEN_PROTOCOL: u16 = 1;
/// Số giao thức cũ nhất server còn nhận trong Hello (bố cục gói của các số từ đây tới `PROTOCOL_VERSION` không đổi byte; tính
/// năng mới hỏi `Conn::protocol` trước khi gửi gói lạ).
pub const MIN_PROTOCOL_VERSION: u16 = 1;
/// Các số giao thức đã dùng trước khi đặt lại về 1 (26/12/2026): bản game chào bằng chúng là bản cũ, server báo cập nhật.
/// Server xét khoảng `MIN_PROTOCOL_VERSION..=PROTOCOL_VERSION` trước, nên khi số mới trùng một số trong khoảng này vẫn nhận.
pub const RETIRED_PROTOCOLS: std::ops::RangeInclusive<u16> = 2..=21;
/// Độ dài N lớn nhất của một gói (opcode + dữ liệu), byte.
pub const MAX_FRAME: u32 = 64 * 1024;

#[cfg(test)]
mod tests;
