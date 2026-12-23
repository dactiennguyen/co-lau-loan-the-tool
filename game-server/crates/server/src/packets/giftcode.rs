//! Gói Mã quà tặng (README.md, bảng giao thức; như `c2s/1223`, `s2c/1223` của game gốc).

use crate::prelude::*;

/// GiftCodeResult: `u8 được (1) / không (0), str lời`.
pub(crate) fn result_body(ok: bool, text: &str) -> Vec<u8> {
    Writer::new().u8(ok as u8).str(text).into_bytes()
}

pub mod client {
    use super::*;

    pub fn gift_code(code: &str) -> Vec<u8> {
        Writer::new().str(code).into_bytes()
    }

    pub fn gift_code_result(payload: &[u8]) -> Option<(bool, String)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u8()? == 1, rd.str()?);
        rd.done().then_some(v)
    }
}
