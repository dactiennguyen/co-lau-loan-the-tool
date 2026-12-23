//! Gói Bảo mật (`docs/rules/security.md#gói`) [project đặt].

use crate::prelude::*;
use game_core::recover::CODE_DIGITS;

/// Trạng thái Gmail của tài khoản trong gói Security.
#[derive(Default)]
pub(crate) struct Gmail {
    /// Đã che; rỗng khi tài khoản không có Gmail.
    pub(crate) email: String,
    pub(crate) verified: bool,
    /// Đang nhận xác minh: công tắc bật và Gửi email chạy.
    pub(crate) open: bool,
    pub(crate) has_code: bool,
    pub(crate) wait: u64,
}

/// Security: `việc` vừa làm và kết quả (`None`: chỉ báo trạng thái), rồi trạng thái Gmail.
pub(crate) fn state_body(done: Option<(u8, bool, &str)>, g: &Gmail) -> Vec<u8> {
    let (what, ok, text) = done.unwrap_or((0, true, ""));
    Writer::new()
        .u8(what)
        .u8(ok as u8)
        .str(text)
        .str(&g.email)
        .u8(g.verified as u8)
        .u8(g.open as u8)
        .u8(CODE_DIGITS as u8)
        .u8(g.has_code as u8)
        .u16(g.wait.min(u16::MAX.into()) as u16)
        .into_bytes()
}

/// Phía client, cho test và vector.
pub mod client {
    use crate::prelude::*;

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct SecurityInfo {
        pub what: u8,
        pub ok: bool,
        pub text: String,
        pub email: String,
        pub verified: bool,
        pub open: bool,
        pub digits: u8,
        pub has_code: bool,
        pub wait: u16,
    }

    pub fn state(payload: &[u8]) -> Option<SecurityInfo> {
        let mut rd = Reader::new(payload);
        let i = SecurityInfo {
            what: rd.u8()?,
            ok: rd.flag()?,
            text: rd.str()?,
            email: rd.str()?,
            verified: rd.flag()?,
            open: rd.flag()?,
            digits: rd.u8()?,
            has_code: rd.flag()?,
            wait: rd.u16()?,
        };
        rd.done().then_some(i)
    }

    /// Một việc của Security với các chữ đi kèm.
    pub fn op(what: u8, texts: &[&str]) -> Vec<u8> {
        texts
            .iter()
            .fold(Writer::new().u8(what), |w, t| w.str(t))
            .into_bytes()
    }
}
