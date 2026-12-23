//! Gói Khoá đồ (`docs/rules/pin-lock.md#gói`) [project đặt].

use game_core::data::Catalog;
use game_core::model::PinLock;
use game_core::pin_lock::{self, LockState};

use crate::prelude::*;

/// PinLock: `việc` vừa làm và kết quả (`None`: chỉ báo trạng thái). `email`: Gmail nhận mã đã che, rỗng khi không xin mã được.
pub(crate) fn state_body(
    cat: &Catalog,
    lock: Option<&PinLock>,
    at: (u64, &str),
    done: Option<(u8, bool, &str)>,
    mail: (&str, u64),
) -> Vec<u8> {
    let (now, device) = at;
    let (what, ok, text) = done.unwrap_or((0, true, ""));
    let (state, secs) = match pin_lock::state(lock, now, device) {
        LockState::Unset => (0, 0),
        LockState::Locked => (1, 0),
        // 0 giây khi đang mở: không tự khoá.
        LockState::Open { secs } => (2, secs.unwrap_or(0)),
    };
    let (left, blocked) = pin_lock::tries(lock, now);
    Writer::new()
        .u8(what)
        .u8(ok as u8)
        .str(text)
        .u8(state)
        .u32(secs.min(u32::MAX as u64) as u32)
        .u8(left as u8)
        .u32(blocked.min(u32::MAX as u64) as u32)
        .str(mail.0)
        .u16(mail.1.min(u16::MAX as u64) as u16)
        .u16(pin_lock::auto_minutes(cat, lock) as u16)
        .into_bytes()
}

/// Phía client, cho test và vector.
pub mod client {
    use crate::prelude::*;

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct StateInfo {
        pub what: u8,
        pub ok: bool,
        pub text: String,
        pub state: u8,
        pub open_secs: u32,
        pub tries: u8,
        pub blocked_secs: u32,
        pub email: String,
        pub resend_secs: u16,
        /// Số phút tự khoá sau khi nhập đúng mã; 0: không tự khoá.
        pub auto_minutes: u16,
    }

    pub fn state(payload: &[u8]) -> Option<StateInfo> {
        let mut rd = Reader::new(payload);
        let i = StateInfo {
            what: rd.u8()?,
            ok: rd.flag()?,
            text: rd.str()?,
            state: rd.u8()?,
            open_secs: rd.u32()?,
            tries: rd.u8()?,
            blocked_secs: rd.u32()?,
            email: rd.str()?,
            resend_secs: rd.u16()?,
            auto_minutes: rd.u16()?,
        };
        rd.done().then_some(i)
    }

    /// Một việc của PinLock với các chữ đi kèm.
    pub fn op(what: u8, texts: &[&str]) -> Vec<u8> {
        texts
            .iter()
            .fold(Writer::new().u8(what), |w, t| w.str(t))
            .into_bytes()
    }

    /// Chọn giờ tự khoá; 0 phút là tắt.
    pub fn auto(pin: &str, minutes: u16) -> Vec<u8> {
        Writer::new().u8(8).str(pin).u16(minutes).into_bytes()
    }
}
