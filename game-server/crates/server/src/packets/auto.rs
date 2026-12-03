//! Gói Tự động (README.md, bảng giao thức; như `c2s/1276` và `s2c/1276` của game gốc, `docs/rules/auto.md`).

use game_core::auto::Status;

use crate::prelude::*;

/// AutoStatus: `u8 loại (0 mở, 1 bắt đầu, 2 dừng, 100 server tự gửi), u8 mã (0 được), str lời, u8 đang chạy,
/// u64 còn lại ms, u64 đã dùng miễn phí hôm nay ms, u64 hạn miễn phí mỗi ngày ms, u16 cấp mở`.
pub(crate) fn status_body(kind: u8, code: u8, text: &str, st: &Status) -> Vec<u8> {
    Writer::new()
        .u8(kind)
        .u8(code)
        .str(text)
        .u8(st.running as u8)
        .u64(st.left_ms)
        .u64(st.free_used_ms)
        .u64(st.free_max_ms)
        .u16(st.level)
        .into_bytes()
}

pub mod client {
    use super::*;

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct AutoStatus {
        pub kind: u8,
        pub code: u8,
        pub text: String,
        pub status: Status,
    }

    /// Mở cửa sổ: `u8 0`.
    pub fn open() -> Vec<u8> {
        vec![game_core::auto::OPEN]
    }

    /// Bắt đầu: `u8 1, u16 n, n × u32 mã loại quái, u8 cờ` (bit 0 có kỹ năng tự dùng, bit 1 dùng bình máu).
    pub fn start(mobs: &[u32], flags: u8) -> Vec<u8> {
        let w = Writer::new()
            .u8(game_core::auto::START)
            .u16(mobs.len() as u16);
        mobs.iter().fold(w, |w, &m| w.u32(m)).u8(flags).into_bytes()
    }

    /// Dừng: `u8 2, u8 lý do` (0 bấm Dừng hay tạm dừng, 1 dừng có lời báo, 2 bấm "Tự chơi" trong trận).
    pub fn stop(why: u8) -> Vec<u8> {
        vec![game_core::auto::STOP, why]
    }

    pub fn auto_status(payload: &[u8]) -> Option<AutoStatus> {
        let mut rd = Reader::new(payload);
        let (kind, code, text) = (rd.u8()?, rd.u8()?, rd.str()?);
        let status = Status {
            running: rd.u8()? != 0,
            left_ms: rd.u64()?,
            free_used_ms: rd.u64()?,
            free_max_ms: rd.u64()?,
            level: rd.u16()?,
        };
        rd.done().then_some(AutoStatus {
            kind,
            code,
            text,
            status,
        })
    }
}
