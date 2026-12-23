//! Gói xác minh Gmail (docs/rules/verify.md#giao-thức) [project đặt]: EmailVerify (s2c 263), EmailVerifySend (c2s 263),
//! EmailVerifyCode (c2s 264), EmailVerifyResult (s2c 264). Đi trước khi vào game.

use crate::prelude::*;
use game_core::recover::CODE_DIGITS;

/// Việc mà EmailVerifyResult trả lời.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
#[repr(u8)]
pub enum VerifyStep {
    Send = 1,
    Code = 2,
}

/// EmailVerify: `u8 bắt buộc, str Gmail lúc đăng ký đã che (trống: không có), u8 số chữ số của mã, u8 còn mã đã gửi, u16 giây chờ gửi lại`.
pub(crate) fn ask_body(required: bool, email: &str, has_code: bool, wait: u64) -> Vec<u8> {
    Writer::new()
        .u8(required as u8)
        .str(email)
        .u8(CODE_DIGITS as u8)
        .u8(has_code as u8)
        .u16(wait.min(u16::MAX.into()) as u16)
        .into_bytes()
}

/// EmailVerifyResult: `u8 việc (1 gửi mã, 2 nhập mã), u8 được, str câu báo, u16 giây chờ gửi lại`.
pub(crate) fn result_body(step: VerifyStep, ok: bool, text: &str, wait: u64) -> Vec<u8> {
    Writer::new()
        .u8(step as u8)
        .u8(ok as u8)
        .str(text)
        .u16(wait.min(u16::MAX.into()) as u16)
        .into_bytes()
}

pub mod client {
    use super::*;

    pub fn code(code: &str) -> Vec<u8> {
        Writer::new().str(code).into_bytes()
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Ask {
        pub required: bool,
        pub email: String,
        pub digits: u8,
        pub has_code: bool,
        pub wait: u16,
    }

    pub fn ask(payload: &[u8]) -> Option<Ask> {
        let mut rd = Reader::new(payload);
        let a = Ask {
            required: rd.flag()?,
            email: rd.str()?,
            digits: rd.u8()?,
            has_code: rd.flag()?,
            wait: rd.u16()?,
        };
        rd.done().then_some(a)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Answer {
        pub step: u8,
        pub ok: bool,
        pub text: String,
        pub wait: u16,
    }

    pub fn answer(payload: &[u8]) -> Option<Answer> {
        let mut rd = Reader::new(payload);
        let a = Answer {
            step: rd.u8()?,
            ok: rd.flag()?,
            text: rd.str()?,
            wait: rd.u16()?,
        };
        rd.done().then_some(a)
    }
}
